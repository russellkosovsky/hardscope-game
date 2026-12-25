using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>What all bots share: the update loop, everyone's recent positions, gunfire they can hear, call-outs between team-mates, and the good spots of the map.</summary>
    [DefaultExecutionOrder(50)]
    public class BotWorld : MonoBehaviour
    {
        struct Call { public Actor From, Enemy; public Vector3 At; public float Due; }
        struct Heat { public Vector3 At; public float Time; public Actor Victim, Killer; }

        static BotWorld _i;
        public static bool Exists => _i;
        public static BotWorld Instance => _i ? _i : _i = new GameObject("BotWorld").AddComponent<BotWorld>();

        public readonly List<BotActor> Bots = new(16);
        public readonly List<Spot> Lanes = new(), Covers = new(), Perches = new();
        /// <summary>Where a sniper would stand: the marked perches, and every piece of cover that looks down a long lane.</summary>
        public readonly List<Spot> Overlooks = new();
        /// <summary>Average milliseconds per frame spent on every bot together, over the last couple of seconds.</summary>
        public float TickMs { get; private set; }
        readonly Dictionary<Actor, Track> _tracks = new(); readonly List<Call> _calls = new(32); readonly Dictionary<(Team, Actor), float> _called = new(); readonly Heat[] _heat = new Heat[24]; int _heatHead;
        readonly Vector3[] _front = new Vector3[4]; readonly bool[] _hasFront = new bool[4]; float _nextFront; readonly Stopwatch _watch = new();

        void Awake()
        {
            _i = this; GameEvents.ShotFired += OnShot; GameEvents.Noise += OnNoise; GameEvents.ActorKilled += OnKilled; Throwables.Flashed += OnFlash; NavLinks.Build(); Collect();
        }
        void OnDestroy()
        {
            GameEvents.ShotFired -= OnShot; GameEvents.Noise -= OnNoise; GameEvents.ActorKilled -= OnKilled; Throwables.Flashed -= OnFlash; NavLinks.Clear(); BodyPool.Clear(); if (_i == this) _i = null;
        }

        void Collect()
        {
            foreach (var m in MapMarker.Find(MarkerType.Lane)) Add(Lanes, m); foreach (var m in MapMarker.Find(MarkerType.Cover)) Add(Covers, m); foreach (var m in MapMarker.Find(MarkerType.Snipe)) Add(Perches, m);
            foreach (var list in new[] { Perches, Covers }) foreach (var p in list)
            {
                foreach (var l in Lanes) if ((l.Position - p.Position).sqrMagnitude is > 200f and < 9000f && BotSenses.Clear(p.Position + Vector3.up * 1.5f, l.Position + Vector3.up * 1.2f)) p.Views.Add(l.Position);
                var far = 0; foreach (var v in p.Views) if ((v - p.Position).sqrMagnitude > 400f) far++; if (list == Perches || far >= 5) Overlooks.Add(p);
            }
            // A map without enough lanes still needs places to go: spread some over the walkable ground.
            if (Lanes.Count >= 10) return;
            var area = MapInfo.Current ? MapInfo.Current.playArea : new Bounds(Vector3.zero, Vector3.one * 60);
            for (var n = 0; n < 300 && Lanes.Count < 26; n++)
            {
                var p = new Vector3(Random.Range(area.min.x, area.max.x), Random.Range(Mathf.Max(area.min.y, -1f), Mathf.Min(area.max.y, 6f)), Random.Range(area.min.z, area.max.z));
                if (!NavMesh.SamplePosition(p, out var h, 3f, NavMesh.AllAreas) || Crowded(h.position) || !Reachable(h.position)) continue;
                Lanes.Add(new Spot { Position = h.position, Forward = Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward, Id = "" });
            }
        }
        bool Crowded(Vector3 p) { foreach (var l in Lanes) if ((l.Position - p).sqrMagnitude < 64f) return true; return false; }
        bool Reachable(Vector3 p) { if (Lanes.Count == 0) return true; var path = new NavMeshPath(); return NavMesh.CalculatePath(Lanes[0].Position, p, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete; }
        static void Add(List<Spot> list, MapMarker m) { if (NavMesh.SamplePosition(m.transform.position, out var h, 1.5f, NavMesh.AllAreas)) list.Add(new Spot { Position = h.position, Forward = m.transform.forward, Id = m.id ?? "" }); }

        void Update()
        {
            _watch.Restart(); var now = Time.time; var dt = Time.deltaTime; var all = Actor.All;
            for (var i = 0; i < all.Count; i++) if (!all[i].IsAlive) _shown.Remove(all[i]); else { TrackOf(all[i]).Add(now); if (!_shown.ContainsKey(all[i])) Show(all[i]); }
            for (var i = _calls.Count - 1; i >= 0; i--) if (now >= _calls[i].Due) { Deliver(_calls[i], now); _calls.RemoveAt(i); }
            if (now >= _nextFront) { _nextFront = now + 4f; Scout(); }
            for (var i = 0; i < Bots.Count; i++) if (!Bots[i].Frozen) Bots[i].Tick(now, dt); else Bots[i].Idle(now, dt);
            BodyPool.Tick(now); TickMs = Mathf.Lerp((float)_watch.Elapsed.TotalMilliseconds, TickMs, 0.992f);
        }

        void LateUpdate() { var me = Local.Actor; var cam = Local.View; if (me && cam) ScopeGlint.Show(Actor.All, me, cam, transform, Time.time); }

        public Track TrackOf(Actor a) { if (!_tracks.TryGetValue(a, out var t)) _tracks[a] = t = new Track { Actor = a }; return t; }

        // ---------------------------------------------------------------- sound and voice
        void OnShot(ShotEvent e) { var now = Time.time; if (!e.Shooter) return; if (Radar.LeavesDot(e)) Show(e.Shooter); for (var i = 0; i < Bots.Count; i++) { var b = Bots[i]; if (b.IsAlive && b.IsHostileTo(e.Shooter)) b.Senses.OnShot(e, now); } }
        void OnNoise(NoiseEvent e)
        {
            var now = Time.time; if (!e.Source) return; var own = (e.Source.transform.position - e.Position).sqrMagnitude < 16f;
            for (var i = 0; i < Bots.Count; i++)
            {
                var b = Bots[i]; if (!b.IsAlive) continue; var d = Vector3.Distance(b.transform.position, e.Position); if (d > e.Radius * b.Skill.hearing) continue;
                if (!own) { if (d < 9f) b.Senses.Stress = Mathf.Min(1f, b.Senses.Stress + 0.4f); } // a blast, not a person
                else if (b.IsHostileTo(e.Source)) b.Senses.Hear(e.Source, e.Position, Mathf.Clamp(d * 0.12f, 0.5f, 6f), now);
            }
        }
        void OnFlash(Vector3 at, float radius, Actor by)
        {
            var now = Time.time;
            foreach (var b in Bots)
            {
                if (!b.IsAlive || b != by && by && !b.IsHostileTo(by)) continue; var to = at - b.EyePosition; var d = to.magnitude; if (d > radius || !BotSenses.Clear(b.EyePosition, at + Vector3.up * 0.2f)) continue;
                var facing = Mathf.InverseLerp(-0.4f, 0.7f, Vector3.Dot(b.Aim.Direction, to.normalized)); b.Senses.BlindUntil = now + Mathf.Lerp(0.6f, 3.2f, facing) * (1f - d / radius * 0.6f); b.Senses.Stress = 1f;
            }
        }
        /// <summary>"Contact, by the containers!" Team-mates nearby hear about it a moment later, roughly.</summary>
        public void CallOut(BotActor from, Actor enemy)
        {
            if (from.Team == Team.None) return; var now = Time.time; var key = (from.Team, enemy); if (_called.TryGetValue(key, out var last) && now - last < 2.5f) return;
            _called[key] = now; Show(enemy); _calls.Add(new Call { From = from, Enemy = enemy, At = enemy.transform.position, Due = now + Random.Range(0.6f, 1.4f) });
        }
        /// <summary>A call takes a moment to say, and the dead do not finish theirs.</summary>
        void Deliver(in Call c, float now) { if (!c.From || !c.From.IsAlive || !c.Enemy || !c.Enemy.IsAlive) return; foreach (var b in Bots) if (b.IsAlive && b != c.From && b.Team == c.From.Team && (b.transform.position - c.From.transform.position).sqrMagnitude < 2500f) b.Senses.Hear(c.Enemy, c.At, 3f, now); }
        /// <summary>Radar for the bots of one team: a rough fix on every enemy.</summary>
        public void Reveal(Actor owner)
        {
            var now = Time.time;
            foreach (var a in Actor.All) if (a.IsAlive && owner.IsHostileTo(a) && !OffRadar(a)) Show(a);
            foreach (var b in Bots) { if (!b.IsAlive || b != owner && b.IsHostileTo(owner)) continue; foreach (var a in Actor.All) if (a.IsAlive && b.IsHostileTo(a) && !OffRadar(a)) b.Senses.Hear(a, a.transform.position, 2f, now); }
        }

        static bool OffRadar(Actor a) => a.OffRadar || (a is BotActor b ? b.Loadout?.perks.Contains("ghost") ?? false : a.IsLocalPlayer && Local.Player is { Modifiers: { Ghost: true } });   // not GameSession.Loadout: that may be the class of the next life

        // ---------------------------------------------------------------- the lie of the land
        void OnKilled(KillInfo k) { if (!k.Victim) return; _heat[_heatHead] = new Heat { At = k.Victim.transform.position, Time = Time.time, Victim = k.Victim, Killer = k.Killer }; _heatHead = (_heatHead + 1) % _heat.Length; }
        /// <summary>0 = quiet, 1 or more = people have been dying here in the last half minute.</summary>
        public float HeatAt(Vector3 p, float radius) { var s = 0f; var now = Time.time; foreach (var h in _heat) if (h.Victim && now - h.Time < 30f) s += Mathf.Clamp01(1f - Vector3.Distance(h.At, p) / radius) * (1f - (now - h.Time) / 30f); return s; }
        /// <summary>Where the last fight was, for bots that hear nothing and want one.</summary>
        public bool LastFight(out Vector3 at) { var h = _heat[(_heatHead + _heat.Length - 1) % _heat.Length]; at = h.At; return h.Victim && Time.time - h.Time < 25f; }

        /// <summary>Where everybody last gave themselves away: the spawn, a loud shot, a call-out, a recon sweep. Whoever stays quiet and unseen stays there in the other side's mind.</summary>
        readonly Dictionary<Actor, Vector3> _shown = new(); void Show(Actor a) => _shown[a] = a.transform.position;
        /// <summary>A rough idea of where the other side is, the kind a player gets from spawns, noise and the flow of the match. Refreshed every few seconds, several metres off.</summary>
        void Scout()
        {
            for (var t = 1; t <= 2; t++)
            {
                var sum = Vector3.zero; var n = 0; foreach (var a in Actor.All) if (a.IsAlive && a.Team != Team.None && (int)a.Team != t && a is not AirTarget && _shown.TryGetValue(a, out var p)) { sum += p; n++; }
                if (n == 0) continue; var r = Random.insideUnitCircle * 7f; var at = sum / n + new Vector3(r.x, 0, r.y); _front[t] = _hasFront[t] ? Vector3.Lerp(_front[t], at, 0.6f) : at; _hasFront[t] = true;
            }
        }
        public bool Front(Team team, out Vector3 at) { var i = (int)team; at = i is 1 or 2 ? _front[i] : Vector3.zero; return i is 1 or 2 && _hasFront[i]; }

        /// <summary>How many friends are already at or heading for a place.</summary>
        public int FriendsAt(BotActor me, Vector3 p, float radius)
        {
            var n = 0; foreach (var b in Bots) if (b != me && b.IsAlive && !b.IsHostileTo(me) && ((b.Brain.Destination - p).sqrMagnitude < radius * radius || (b.transform.position - p).sqrMagnitude < radius * radius)) n++; return n;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { _i = null; BodyPool.Clear(); }
    }

    /// <summary>A place worth standing: a lane node, a piece of cover or a sniper's perch. Forward is the way to look.</summary>
    public class Spot { public Vector3 Position, Forward; public string Id; public BotActor User; public float UsedAt = -99f; /// <summary>For a perch: the places of the map where people walk that can be seen from it.</summary>
        public readonly List<Vector3> Views = new(); public bool FreeFor(BotActor b) => !User || User == b || !User.IsAlive; }
}
