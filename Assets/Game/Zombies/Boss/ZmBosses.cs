using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// Who of the three is here. The secret calls one with Summon; by themselves they come where the map has ZmBoss markers: round 7 the Butler, 12 the Gardener, then every fifth round one of them by turns, from 27 on both, each time with one more trick (BossRules.Due, ZmBoss.Visit). Seven seconds before that the house knows it: Nears.
    /// While one is here the round does not end and fewer others come (ZombiesMode asks Holds and Every). Writes HudState.Boss and BossBeside; music follows that by itself.
    /// </summary>
    public class ZmBosses : MonoBehaviour
    {
        /// <summary>The one who is here, or null. Two at once: the first of them; Everybody has both. Go through it backwards when you hurt them: who falls leaves it.</summary>
        public static ZmBoss Here => Everybody.Count > 0 ? Everybody[0] : null;
        public static readonly List<ZmBoss> Everybody = new(2);
        public static ZmBosses Of { get; private set; }
        /// <summary>The secret has other plans just now: nobody comes by himself.</summary>
        public static bool Quiet;
        /// <summary>Somebody will step in at this place in so many seconds: chandeliers swing, a bell rings in the walls. Only for those who come by themselves.</summary>
        public static event System.Action<UndeadKind, Vector3, float> Nears;
        public const float Notice = 7f;
        static readonly (string id, int n)[] Needs = { ("boss/root_stirs", 24), ("boss/root_breaks", 24), ("boss/tray_hit", 4), ("boss/glint", 1), ("boss/coat_hit", 6), ("boss/brand_ground", 3) };
        struct Coming { public UndeadKind Kind; public MapMarker At; public float Enters; public int Told; }
        ZombiesMode _mode; readonly List<ZmBoss> _made = new(3); readonly List<MapMarker> _marks = new(); readonly List<Coming> _coming = new(2); readonly Dictionary<ZmBoss, float> _leaves = new(2); int _round, _butlers, _gardeners; float _emptyAt;

        /// <summary>The round must not end: one is here, or on his way.</summary>
        public bool Holds => Everybody.Count > 0 || _coming.Count > 0;
        /// <summary>At least so many seconds between two of the others.</summary>
        public float Every => Everybody.Count > 0 ? BossRules.OthersEvery : 0f;

        void Awake() { Of = this; Quiet = false; Everybody.Clear(); _mode = GetComponent<ZombiesMode>(); _marks.AddRange(MapMarker.Find(MarkerType.ZmBoss)); }
        /// <summary>Makes them while the map still loads.</summary>
        void Start() { foreach (var m in _marks) if (Named(m.id, out var k)) Make(k); if (_marks.Count > 0) foreach (var (id, n) in Needs) Services.Vfx.Prepare(id, n); }
        void OnDestroy() { for (var i = Everybody.Count - 1; i >= 0; i--) if (Everybody[i]) Everybody[i].Leave(); if (Of == this) { Of = null; Everybody.Clear(); } }

        static bool Named(string id, out UndeadKind kind) { kind = id?.ToLowerInvariant() switch { "butler" => UndeadKind.Butler, "gardener" => UndeadKind.Gardener, "general" => UndeadKind.General, _ => UndeadKind.Walker }; return kind != UndeadKind.Walker; }
        static string Id(UndeadKind k) => k == UndeadKind.Butler ? "butler" : k == UndeadKind.Gardener ? "gardener" : "general";

        ZmBoss Make(UndeadKind kind)
        {
            foreach (var made in _made) if (made.Kind == kind) return made;
            var go = new GameObject(kind.ToString()) { layer = Layers.Actor }; go.SetActive(false); go.transform.SetParent(_mode.WorldRoot, false); ZmBoss b = kind switch { UndeadKind.Butler => go.AddComponent<ZmButler>(), UndeadKind.Gardener => go.AddComponent<ZmGardener>(), _ => go.AddComponent<ZmGeneral>() };
            var own = Resources.Load<GameObject>("Undead_" + kind); var prefab = own ? own : Resources.Load<GameObject>("Undead_Brute"); UndeadVisual v;
            if (prefab) { v = Instantiate(prefab, go.transform, false).GetComponent<UndeadVisual>(); if (!own) v.transform.localScale = Vector3.one * 1.08f; } else { var s = new GameObject("StandIn").AddComponent<StandInUndead>(); s.transform.SetParent(go.transform, false); s.Build(UndeadKind.Brute, ZmArt.Tinted(new Color(0.3f, 0.3f, 0.34f))); v = s; }
            b.Setup(_mode, kind, v); go.SetActive(true); go.SetActive(false); _made.Add(b); return b;
        }

        /// <summary>Calls one in at this place. Null when there is one already, or the night is over. health: what he had when he was last withdrawn, 0 = whole. visit: how many tricks he knows (1 to 3).</summary>
        public static ZmBoss Summon(string id, Vector3 at, Quaternion facing, float health = 0f, int visit = 1) => Everybody.Count == 0 && Named(id, out var kind) ? Enter(kind, at, facing, health, visit, 1f) : null;
        /// <summary>The same beside one who is here already: from round 27 on they come in pairs.</summary>
        public static ZmBoss Beside(string id, Vector3 at, Quaternion facing, int visit = 3) => Named(id, out var kind) ? Enter(kind, at, facing, 0f, visit, BossRules.Together) : null;
        static ZmBoss Enter(UndeadKind kind, Vector3 at, Quaternion facing, float health, int visit, float share)
        {
            if (!Of || Of._mode.Phase != MatchPhase.Playing) return null; foreach (var other in Everybody) if (other.Kind == kind) return null;
            Of.Apart(ref at, ref facing); var b = Of.Make(kind); if (b.gameObject.activeSelf) b.gameObject.SetActive(false); Everybody.Add(b); b.gameObject.SetActive(true); b.Gone += Of.OnGone; Of.Room(); b.Begin(at, facing, BossRules.Health(kind, Of._mode.Round) * share, health, visit); return b;
        }
        /// <summary>At the marker with this id that is nearest to the hero.</summary>
        public static ZmBoss SummonAtMarker(string id, int visit = 1) { var m = Of ? Of.Nearest(id, false) : null; return m ? Summon(id, m.transform.position, m.transform.rotation, 0f, visit) : null; }

        /// <summary>Nobody comes up inside the hero, out of a hearth he has just lit for example: there he sees a black coat and nobody. If he stands on the very spot, it is another one near him in the same room, rather where he looks.</summary>
        void Apart(ref Vector3 at, ref Quaternion facing)
        {
            const float least = 2.6f; var hero = _mode.Hero.transform.position; var to = at - hero; if (Mathf.Abs(to.y) > 2f || new Vector2(to.x, to.z).magnitude > least) return; var look = _mode.Hero.AimDirection; look.y = 0f; look = look.sqrMagnitude > 0.01f ? look.normalized : Vector3.forward; var best = float.MinValue; var from = at;
            for (var i = 0; i < 24; i++)
            {
                var way = Quaternion.AngleAxis(i * 30f, Vector3.up) * look; if (!NavMesh.SamplePosition(hero + way * (i < 12 ? 4.2f : 3.2f), out var h, 0.8f, NavMesh.AllAreas) || Mathf.Abs(h.position.y - hero.y) > 1.2f || NavMesh.Raycast(h.position, _mode.HeroGround, out _, NavMesh.AllAreas)) continue; var d = h.position - hero; d.y = 0f; if (d.magnitude < least) continue;
                var score = Vector3.Dot(way, look) * 3f - Vector3.Distance(h.position, from) * 0.5f + (ZombieActor.Clear(h.position, 1.6f, _mode.Hero.BodyCenter) ? 5f : 0f); if (score > best) { best = score; at = h.position; facing = Quaternion.LookRotation(-d); }
            }
        }

        /// <summary>How many of the others may be about.</summary>
        void Room() { var u = _mode.Undead; if (u == null) return; u.Specials = Everybody.Count == 0; u.Limit = Everybody.Count == 0 ? int.MaxValue : BossRules.Others; }

        /// <summary>Who has fallen stays in the bar for a moment, at zero.</summary>
        void OnGone(ZmBoss b)
        {
            var i = Everybody.IndexOf(b); if (i < 0) return; ref var bar = ref (i == 0 ? ref HudState.Boss : ref HudState.BossBeside); if (b.Slain) { bar.Health = bar.Shield = 0f; _emptyAt = Time.time + 0.4f; } else { _emptyAt = 0f; if (Everybody.Count == 1) HudState.Boss = default; }
            Everybody.RemoveAt(i); _leaves.Remove(b); Room();
        }

        MapMarker Nearest(string id, bool open)
        {
            MapMarker best = null; var d = float.MaxValue;
            foreach (var m in _marks)
            {
                if (!m || !string.Equals(m.id, id, System.StringComparison.OrdinalIgnoreCase) || open && (m.zone == "oath" || !_mode.Zones.IsOpen(m.zone))) continue;      // the oath is the secret's
                var s = (m.transform.position - _mode.HeroGround).magnitude; if (s < 5f) s += 20f; if (s < d) { d = s; best = m; }      // not right on top of them
            }
            return best;
        }

        void Update()
        {
            var dt = Time.deltaTime; var now = Time.time; if (dt <= 0f || !_mode || !_mode.Hero) return; if (_mode.Round != _round) { _round = _mode.Round; NewRound(now); }
            for (var i = _coming.Count - 1; i >= 0; i--)
            {
                var c = _coming[i]; if (Quiet || _mode.Phase != MatchPhase.Playing) { _coming.RemoveAt(i); continue; }
                // The secret has called somebody meanwhile. If it is he himself, this was his visit; else, before they come in pairs, he waits until the other one is gone, and the house warns anew.
                if (Everybody.Count > 0 && _round < BossRules.Both) { if (Here.Kind == c.Kind) _coming.RemoveAt(i); else { c.Enters = now + Notice + 5f; c.Told = 0; _coming[i] = c; } continue; }
                if (c.Told == 0 && now >= c.Enters - Notice) { c.Told = 1; c.At = Nearest(Id(c.Kind), true); _coming[i] = c; if (c.At) Tell(c); }
                if (c.Told == 1 && now >= c.Enters - Notice + 3f) { c.Told = 2; _coming[i] = c; if (c.At) Services.Audio.Play2D(c.Kind == UndeadKind.Butler ? WhCues.ButlerNear : WhCues.GardenerNear); }
                if (now < c.Enters) continue; _coming.RemoveAt(i); if (!c.At) continue;
                var b = Enter(c.Kind, c.At.transform.position, c.At.transform.rotation, 0f, c.Kind == UndeadKind.Butler ? ++_butlers : ++_gardeners, _round >= BossRules.Both ? BossRules.Together : 1f); if (b) _leaves[b] = now + BossRules.Patience;
            }
            foreach (var b in _made) if (b.gameObject.activeSelf) { b.Tick(dt, now); if (_leaves.TryGetValue(b, out var until) && now > until && b.State == ZmBoss.Mind.Fighting && b.Doing == 0) b.Withdraw(); }
            if (_mode.Phase == MatchPhase.Ended) HudState.Boss = HudState.BossBeside = default; else if (now >= _emptyAt) { HudState.Boss = Everybody.Count > 0 ? Bar(Everybody[0]) : default; HudState.BossBeside = Everybody.Count > 1 ? Bar(Everybody[1]) : default; }
        }
        static HudState.BossBar Bar(ZmBoss b) => new() { Name = b.DisplayName, Health = b.Health, MaxHealth = b.MaxHealth, Shield = b.Shield, Marks = b.Marks };

        /// <summary>Ambience and music sink away, the light too; three seconds later one hears far off in the house who it is.</summary>
        void Tell(in Coming c) { var at = c.At.transform.position; Nears?.Invoke(c.Kind, at, Notice); _mode.Gloom.Sink(0.4f, 0.55f, 1.2f, 1.6f, 2.5f); HouseMood.Hold(4f); Services.Audio.Play2D(WhCues.Dread); }

        /// <summary>Whoever has no open ground sends the other one.</summary>
        void NewRound(float now)
        {
            _coming.Clear(); if (_marks.Count == 0 || _mode.HoundRound || Quiet) return; var (butler, gardener) = BossRules.Due(_round); if (!butler && !gardener) return;
            var house = Nearest("butler", true); var garden = Nearest("gardener", true); if (gardener && !garden) { gardener = false; butler = true; } if (butler && !house) { butler = false; gardener = garden; }
            var enters = now + Random.Range(15f, 21f) + (_round == _mode.Numbers.bossFrom ? _mode.Numbers.firstBossLater : 0f); if (butler) _coming.Add(new Coming { Kind = UndeadKind.Butler, Enters = enters }); if (gardener) _coming.Add(new Coming { Kind = UndeadKind.Gardener, Enters = enters + (butler ? 6f : 0f) });
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { Everybody.Clear(); Of = null; Quiet = false; Nears = null; }
    }
}
