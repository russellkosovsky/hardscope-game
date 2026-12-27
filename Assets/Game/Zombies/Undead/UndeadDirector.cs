using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Owns every undead: pools bodies, picks where they come from, spreads path-finding over frames and keeps the choir from shouting over itself.</summary>
    public sealed class UndeadDirector
    {
        public const string TickMarkerName = "Zombies.Undead"; static readonly Unity.Profiling.ProfilerMarker TickMarker = new(TickMarkerName);
        const int MaxCorpses = 14, PathsPerFrame = 3;
        public readonly List<ZombieActor> Alive = new(32);
        /// <summary>Still to come this round, including stragglers that were pulled back.</summary>
        public int Pending;
        public int Requeued { get; private set; }
        public float LongestStuck { get; private set; }
        public int BodyCount { get; private set; }
        /// <summary>So many of the next ones come from the far end of what is in reach.</summary>
        public int Far;

        /// <summary>Nobody of the round comes meanwhile; it goes on where it stopped. Spawn and Call still work.</summary>
        public bool Hold;
        /// <summary>At most so many of the round at once while a boss is about; the map's own number counts when it is smaller.</summary>
        public int Limit = int.MaxValue;
        public int Cap => Mathf.Min(Limit, _mode.Crowded(_mode.Numbers.AtOnce(_mode.Round)));
        /// <summary>False: the round brings only ordinary ones.</summary>
        public bool Specials = true;
        /// <summary>An event's choice among the ways in, for the round's own; null = all. When none of its ways is free, nobody comes for the moment.</summary>
        public System.Predicate<ZmSpawnPoint> Way;
        /// <summary>They speak so many times as often.</summary>
        public float Loud = 1f;
        /// <summary>He has struck at what lures him.</summary>
        public System.Action<ZombieActor, Transform> LureStruck;

        const int Kinds = (int)UndeadKind.Wailer + 1;
        readonly ZombiesMode _mode; readonly Transform _root; readonly GameObject[] _prefabs = new GameObject[Kinds]; readonly Stack<ZombieActor>[] _free = new Stack<ZombieActor>[Kinds];
        struct Order { public UndeadKind Kind; public int Left; public string Zone; public Transform Lure; } readonly List<Order> _orders = new(); float _nextOrder, _nextWail; bool _calling;
        readonly List<ZombieActor> _corpses = new(32); readonly List<ZmSpawnPoint> _candidates = new(64); Material _standIn;
        int _paths, _seed; readonly int[] _measured = new int[4]; float _nextVoice, _nextStrike, _nextLeap; ZmSpawnPoint _lastPoint; readonly UnityEngine.AI.NavMeshPath _way = new(); readonly Vector3[] _corners = new Vector3[64];

        public UndeadDirector(ZombiesMode mode)
        {
            _mode = mode; _root = new GameObject("Undead").transform; _root.SetParent(mode.transform); _seed = Random.Range(1, 100000);
            for (var i = 0; i < Kinds; i++) { _free[i] = new Stack<ZombieActor>(); if (i < 3 || mode.Numbers.Has((UndeadKind)i)) Load((UndeadKind)i); }
        }

        /// <summary>Builds the bodies a full house needs while the map is still loading, so none has to be made in the middle of a fight. Each is switched on once, because only then does it set itself up.</summary>
        public void Warm()
        {
            for (var k = 0; k < Kinds; k++) if (k < 3 || _mode.Numbers.Has((UndeadKind)k)) for (var i = 0; i < Ready[k]; i++) { var z = Create((UndeadKind)k); z.gameObject.SetActive(true); if (k == 0 && i < _mode.Numbers.areas.Length) z.Visual.Randomize(i, _mode.Numbers.areas[i].clothes); Store(z); }
            if (_mode.Numbers.Has(UndeadKind.Burster)) { Services.Vfx.Prepare("zm/burst", 2); Services.Vfx.Prepare("zm/gas", 3); }
            Services.Vfx.Prepare("zm/nuke", 1); Services.Vfx.Prepare("zm/ash", 16);
        }
        static readonly int[] Ready = { 32, 5, 1, 3, 4, 3 };
        /// <summary>A build older than the body of a special kind shows a walker.</summary>
        void Load(UndeadKind k) { _prefabs[(int)k] = Resources.Load<GameObject>("Undead_" + k); if (!_prefabs[(int)k] && k > UndeadKind.Brute) _prefabs[(int)k] = _prefabs[0]; }

        ZombieActor Create(UndeadKind kind)
        {
            var go = new GameObject(kind.ToString()); go.SetActive(false); go.transform.SetParent(_root, false); go.layer = Layers.Actor; BodyCount++; if (!_prefabs[(int)kind]) Load(kind);
            var z = go.AddComponent<ZombieActor>(); UndeadVisual visual;
            if (_prefabs[(int)kind]) visual = Object.Instantiate(_prefabs[(int)kind], go.transform, false).GetComponent<UndeadVisual>();
            else
            {
                if (!_standIn) _standIn = ZmArt.Tinted(new Color(0.32f, 0.36f, 0.28f));
                var s = new GameObject("StandIn").AddComponent<StandInUndead>(); s.transform.SetParent(go.transform, false); s.Build(kind, _standIn); visual = s;
            }
            z.Setup(_mode, this, kind, visual); return z;
        }

        ZombieActor Take(UndeadKind kind)
        {
            var f = _free[(int)kind]; if (f.Count > 0) return f.Pop();
            for (var i = 0; i < _corpses.Count; i++) if (_corpses[i].Kind == kind && _corpses.Count > MaxCorpses) { var c = _corpses[i]; Store(c); _corpses.RemoveAt(i); return _free[(int)kind].Pop(); }
            return Create(kind);
        }
        void Store(ZombieActor z) { z.gameObject.SetActive(false); _free[(int)z.Kind].Push(z); }

        /// <summary>Brings one undead into the world at the best point for it. Returns null when no point is free.</summary>
        public ZombieActor Spawn(UndeadKind kind, float health, UndeadGait gait, string zone = null)
        {
            var p = (zone == null ? null : Choose(kind, zone)) ?? Choose(kind); if (p == null) return null;
            _lastPoint = p; var z = Take(kind); z.gameObject.SetActive(true); Alive.Add(z); z.Begin(p, health, gait, _seed++); _mode.Wire?.Born(z, p); return z;
        }

        /// <summary>So many are after this one.</summary>
        public int After(ZmPerson who) { var n = 0; foreach (var z in Alive) if (z.Prey == who) n++; return n; }
        /// <summary>For whom the next one comes: of those on their feet whoever has the fewest after them. Alone always the one there is.</summary>
        ZmPerson Next()
        {
            if (!_mode.Together) return _mode.Me; ZmPerson best = null; var least = int.MaxValue;
            foreach (var p in _mode.People) if (p.Up && After(p) is var n && n < least) { least = n; best = p; }
            return best ?? _mode.Me;
        }
        /// <summary>Somebody has left the night: whoever was after them looks for another.</summary>
        public void Forget(ZmPerson who) { foreach (var z in Alive) if (z.Prey == who) z.Turn(_mode.Nearest(z.transform.position)); foreach (var p in _mode.SpawnPoints) if (p.For == who) p.For = null; }

        /// <summary>As many are here as the game can show: whoever is called now has to wait.</summary>
        public bool Full => Alive.Count >= _mode.Crowded(_mode.Numbers.maxAlive);
        /// <summary>One steps in at a place of the caller's own (the doorway of a waiter). Nothing breaks open for him, no window is kept waiting, and it need not be a point of the map.</summary>
        public ZombieActor Enter(ZmSpawnPoint at, UndeadKind kind, float health, UndeadGait gait) { var z = Take(kind); z.gameObject.SetActive(true); Alive.Add(z); z.Begin(at, health, gait, _seed++); _mode.Wire?.Born(z, at); return z; }
        /// <summary>Guest: the host has let one in. It is only the body; NetZombies moves it.</summary>
        public ZombieActor Puppet(UndeadKind kind) { var z = Take(kind); z.gameObject.SetActive(true); Alive.Add(z); return z; }
        public void PuppetGone(ZombieActor z) { if (Alive.Remove(z)) { z.Leave(); Store(z); } }

        /// <summary>So many extra ones on top of the round, one after another as there is room; the round waits for them. zone: out of this part of the map if it is open and has a way in for them, else from the nearest. lure: what they go for.</summary>
        public void Call(UndeadKind kind, int count, string zone = null, Transform lure = null) { if (count > 0) _orders.Add(new Order { Kind = kind, Left = count, Zone = zone, Lure = lure }); }
        /// <summary>Nobody goes for this any more (null: for nothing at all), neither who is here nor who has been called and is still to come: from now on they hunt like the others.</summary>
        public void Unlure(Transform lure = null) { foreach (var z in Alive) if (!lure || z.Lure == lure) z.Lure = null; for (var i = 0; i < _orders.Count; i++) { var o = _orders[i]; if (lure && o.Lure != lure) continue; o.Lure = null; _orders[i] = o; } }
        /// <summary>Called and not here yet.</summary>
        public int Called { get { var n = 0; foreach (var o in _orders) n += o.Left; return n; } }
        void Answer(float now)
        {
            if (_orders.Count == 0 || now < _nextOrder || Full) return;
            var o = _orders[0]; _calling = true; var z = Spawn(o.Kind, _mode.HealthOf(o.Kind), _mode.GaitOf(o.Kind), o.Zone); _calling = false; _nextOrder = now + (z ? 0.45f : 0.2f); if (!z) { _orders.RemoveAt(0); _orders.Add(o); return; }      // no room for this one: the next order may have some
            z.Extra = true; z.Lure = o.Lure; if (--o.Left > 0) _orders[0] = o; else _orders.RemoveAt(0);
        }

        /// <summary>Others who are here or still to come, so that she need not do it all herself.</summary>
        public int Company(ZombieActor but) { var n = Pending + Called; foreach (var z in Alive) if (z != but && z.Kind != UndeadKind.Wailer) n++; return n; }

        /// <summary>One who only walks in must not appear before the player's eyes.</summary>
        bool Unseen(ZmSpawnPoint p)
        {
            if (_mode.Together) foreach (var f in _mode.People) if (!f.Mine && f.Actor && !Unseen(p, f.Actor.EyePosition, f.Actor.AimDirection)) return false;
            var view = Local.View; return !view || Unseen(p, view.transform.position, view.transform.forward);
        }
        static bool Unseen(ZmSpawnPoint p, Vector3 eye, Vector3 look)
        {
            var chest = p.At.position + Vector3.up * 1.2f; var to = chest - eye; if (to.sqrMagnitude < 25f) return false;
            return Vector3.Dot(to.normalized, look) < 0.35f || Physics.Linecast(eye, chest, Layers.SightMask, QueryTriggerInteraction.Ignore) && Physics.Linecast(eye, chest + Vector3.up * 0.6f, Layers.SightMask, QueryTriggerInteraction.Ignore);
        }

        ZmSpawnPoint Choose(UndeadKind kind, string zone = null)
        {
            _candidates.Clear(); if (_mode.Hero == null) return null; var whom = Next(); var nr = Mathf.Max(0, _mode.People.IndexOf(whom));
            foreach (var p in _mode.SpawnPoints)
            {
                if (!p.Takes(kind) || Way != null && !_calling && !Way(p) || zone != null && p.Zone != zone || !_mode.Zones.IsOpen(p.Zone) || p.Busy || p.Window == null && _mode.Beside(p.Position, 4f) || p.Only != 0 && !Unseen(p)) continue;
                p.For = whom; p.Score = p.WalkTo(nr) + (p == _lastPoint ? 9f : 0f) + p.Crowd * 4f + (kind == UndeadKind.Brute && p.Hounds ? 15f : 0f); _candidates.Add(p);
            }
            if (_candidates.Count == 0) return null;
            var doors = false; if (kind > UndeadKind.Brute) { foreach (var p in _candidates) doors |= p.Only != 0 && p.WalkTo(nr) < 45f; if (doors) for (var i = _candidates.Count - 1; i >= 0; i--) if (_candidates[i].Only == 0) _candidates.RemoveAt(i); }
            _candidates.Sort(ByScore); var reach = Mathf.Max(24f, _candidates[0].Score * 1.5f); var n = 0; while (n < _candidates.Count && n < 7 && _candidates[n].Score <= reach) n++;
            if (kind >= UndeadKind.Brute) n = Mathf.Min(n, 2); // slow as it is, it would be minutes late from further away
            if (Far > 0 && kind == UndeadKind.Walker) { Far--; n = 0; while (n < _candidates.Count && _candidates[n].Score <= 45f) n++; return _candidates[Random.Range(n / 2, Mathf.Max(1, n))]; }
            // Two rolls, keep the nearer: pressure comes from close by without always using the same window.
            return _candidates[Mathf.Min(Random.Range(0, Mathf.Max(1, n)), Random.Range(0, Mathf.Max(1, n)))];
        }
        /// <summary>One way in per frame: how far the dead would really walk from there. A window right above the player can be a long way round, and a corner nothing leads out of must never be used.</summary>
        void Measure()
        {
            if (_mode.Together) for (var i = 0; i < _mode.People.Count; i++) Measure(i, _mode.People[i].Ground); else Measure(0, _mode.HeroGround);
        }
        void Measure(int nr, Vector3 ground)
        {
            for (var i = 0; i < _mode.SpawnPoints.Count; i++)
            {
                var k0 = _measured[nr & 3] = (_measured[nr & 3] + 1) % _mode.SpawnPoints.Count; var p = _mode.SpawnPoints[k0]; if (!_mode.Zones.IsOpen(p.Zone)) continue;
                var way = 0f; var whole = UnityEngine.AI.NavMesh.SamplePosition(p.Inside, out var from, 1.5f, UnityEngine.AI.NavMesh.AllAreas) && UnityEngine.AI.NavMesh.CalculatePath(from.position, ground, UnityEngine.AI.NavMesh.AllAreas, _way) && _way.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                if (whole) { var n = _way.GetCornersNonAlloc(_corners); for (var k = 1; k < n; k++) way += Vector3.Distance(_corners[k - 1], _corners[k]); }
                p.Measured(nr, whole ? way : ZmSpawnPoint.NoWay + Vector3.Distance(p.Inside, ground)); return;
            }
        }
        static readonly System.Comparison<ZmSpawnPoint> ByScore = (a, b) => a.Score.CompareTo(b.Score);

        public void Tick(float dt, float now)
        {
            using var _ = TickMarker.Auto(); if (_mode.Wire is NetZombies { Host: false }) { Bury(now); return; } _paths = PathsPerFrame; Measure(); Answer(now);
            for (var i = Alive.Count - 1; i >= 0; i--) { var z = Alive[i]; z.Tick(dt, now); LongestStuck = Mathf.Max(LongestStuck, z.StuckFor); }
            Spread(dt); Bury(now);
        }
        void Bury(float now)
        {
            for (var i = _corpses.Count - 1; i >= 0; i--) if (now > _corpses[i].ClearAt) { Store(_corpses[i]); _corpses.RemoveAt(i); }
        }

        public void OnDeath(ZombieActor z)
        {
            Alive.Remove(z); _corpses.Add(z); if (_corpses.Count <= MaxCorpses || z.Ashes) return;
            // Too many bodies on the floor: take away the oldest one nobody is looking at.
            var pick = _corpses[0]; var view = Local.View;
            if (view) foreach (var c in _corpses) { if (c.Ashes) continue; var to = c.transform.position - view.transform.position; if (to.sqrMagnitude < 900f && Vector3.Dot(to.normalized, view.transform.forward) > 0.4f) continue; pick = c; break; }
            pick.ClearAt = Mathf.Min(pick.ClearAt, Time.time);
        }

        /// <summary>For tests: told about every zombie that is pulled back, before it goes.</summary>
        public System.Action<ZombieActor> Lost;
        /// <summary>Pulls a lost zombie out of the world and owes the round another one.</summary>
        public void Requeue(ZombieActor z) { Lost?.Invoke(z); Alive.Remove(z); _mode.Wire?.Gone(z); if (z.Extra) Call(z.Kind, 1, null, z.Lure); else Pending++; z.Leave(); Store(z); Requeued++; }

        /// <summary>Bodies that stand in the same spot ease apart, a few centimetres a frame.</summary>
        void Spread(float dt)
        {
            for (var i = 0; i < Alive.Count; i++)
                for (var j = i + 1; j < Alive.Count; j++)
                {
                    var a = Alive[i]; var b = Alive[j]; if (!a.OnFoot || !b.OnFoot) continue;
                    var d = a.transform.position - b.transform.position; if (Mathf.Abs(d.y) > 1f) continue; d.y = 0; var room = (a.Girth + b.Girth) * 0.85f; var m = d.sqrMagnitude; if (m >= room * room) continue;
                    m = Mathf.Sqrt(m); d = m < 0.01f ? a.transform.right : d / m; var push = d * Mathf.Min((room - m) * 0.5f, dt * 1.1f); a.Nudge(push); b.Nudge(-push);
                }
        }

        public bool TakePath() => _paths-- > 0;
        /// <summary>A horde lands its blows one after another, never all in one frame.</summary>
        public bool TakeStrike(float now) { if (now < _nextStrike) return false; _nextStrike = now + _mode.Numbers.strikeGap; return true; }
        /// <summary>The same for hounds, asked before they leap: two at once in front of the player's face are none.</summary>
        public bool TakeLeap(float now) { if (now < _nextLeap) return false; _nextLeap = now + 0.16f; return true; }
        /// <summary>One scream at a time, and never two on each other's heels.</summary>
        public bool TakeWail(float now) { if (now < _nextWail) return false; _nextWail = now + 5f; return true; }
        public bool TakeVoice(float now, float gap) { if (now < _nextVoice) return false; _nextVoice = now + gap / Loud; return true; }

        public void ClearAll() { for (var i = Alive.Count - 1; i >= 0; i--) { var z = Alive[i]; _mode.Wire?.Gone(z); z.Leave(); Store(z); } Alive.Clear(); _orders.Clear(); }
        public void ResetStats() { LongestStuck = 0; Requeued = 0; }
    }

    /// <summary>One way in: a window, a patch of soft ground, or a lightning strike.</summary>
    public sealed class ZmSpawnPoint
    {
        /// <summary>Walk of a point from which the player cannot be reached: far behind every other, but better than nobody when none has a way.</summary>
        public const float NoWay = 1000f;
        public string Zone; public ZmBarrier Window; public Transform At; public ZmBreach Breach; public bool Hounds; public int Only; public float Score, ReadyAt;
        readonly float[] _walk = { NoWay, NoWay, NoWay, NoWay };
        /// <summary>Metres the dead really walk from here to the person of this number in ZombiesMode.People.</summary>
        public float WalkTo(int nr) => _walk[nr & 3];
        public void Measured(int nr, float way) => _walk[nr & 3] = way;
        /// <summary>To whoever is nearest by the way.</summary>
        public float Walk { get { var n = _walk[0]; for (var i = 1; i < _walk.Length; i++) n = Mathf.Min(n, _walk[i]); return n; } }
        /// <summary>For whom the next one comes in here.</summary>
        public ZmPerson For;
        public Vector3 Position => Window ? Window.transform.position : At.position;
        /// <summary>Where one that came in stands: the floor behind the window, or the point itself.</summary>
        public Vector3 Inside => Window ? Window.JustInside : At.position;
        public int Crowd => Window ? Window.Waiting : 0;
        public bool Busy => Window ? Window.Waiting >= 7 : Time.time < ReadyAt;
        /// <summary>A door or a dark corner only the special ones walk in from: "detail,burster" as bits. Nobody digs himself out there.</summary>
        public static int Read(string kinds) { var bits = 0; foreach (var s in ZmZones.Split(kinds)) if (System.Enum.TryParse<UndeadKind>(s, true, out var k)) bits |= 1 << (int)k; return bits; }
        public bool Takes(UndeadKind k) => Only != 0 ? (Only & 1 << (int)k) != 0 : k switch { UndeadKind.Hound => Hounds, UndeadKind.Brute => !Window, _ => !Hounds };
    }
}
