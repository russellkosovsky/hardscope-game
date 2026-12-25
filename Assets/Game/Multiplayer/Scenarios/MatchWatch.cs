using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Watches a running match from outside and measures what the brief promises: nobody stuck, fair spawns, no instant kills, sane scores.</summary>
    public class MatchWatch : MonoBehaviour
    {
        sealed class Seat { public float LastShot = -9f; public bool Alive, Stuck; public int Hits, Burst; }
        readonly Dictionary<BotActor, Seat> _seats = new(); readonly Dictionary<Goal, float> _time = new(); readonly Dictionary<string, int> _guns = new();
        public int Stuck, Spawns, BadSpawns, Kills, QuickKills, Unstuck, Jumps, SniperKills, Quickscopes, Headshots; public float ShortestSight = 99f, Closest = 999f; public readonly List<string> Notes = new(); float _sprint, _alive, _dist, _ms, _snipers, _perched; int _frames, _sniperDeaths; readonly int[] _shots = new int[2], _hits = new int[2]; readonly List<float> _ttk = new(), _range = new();
        /// <summary>
        /// Modes with sides: out of sight and 12 m away at the end of the frame, with room for bad luck: about one enemy in 150 takes the step that opens a gap in that very frame (looked at one by one in Gun Game, where it is worst).
        /// One match is too short to tell more; a suite of them allows one spawn in a hundred. Where everybody is an enemy the rule is SpawnWatch's: nobody nearer than 8 m, and at most three in a hundred with an enemy's clear line within 30 m.
        /// </summary>
        public bool FairSpawns => Sides ? BadSpawns <= ((MultiplayerMatch)Match.Current).Spawns.Forced + 2 + Spawns / 50 : Lives.Fair;
        /// <summary>Lives that began in an enemy's face, by the rule of the mode, and how many began at all.</summary>
        public (int Bad, int All) Faced => Sides ? (BadSpawns, Spawns) : (Lives.Bad, Lives.Lives.Count);
        static bool Sides => ((MultiplayerMatch)Match.Current).Rules.Teams;

        /// <summary>Share of bullets that hit somebody: the first two of a burst, and the rest. Snipers fire no bursts and do not count.</summary>
        public float FirstHits => _hits[0] / Mathf.Max(1f, _shots[0]); public float LaterHits => _hits[1] / Mathf.Max(1f, _shots[1]);

        /// <summary>Who stands about, where and for how long. Eight seconds without a reason and without leaving a circle of one metre count as stuck.</summary>
        public StillWatch Still { get; private set; }
        /// <summary>Every life that begins: who sees it, who is near, how soon it is over.</summary>
        public SpawnWatch Lives { get; private set; }
        void Awake() { Still = gameObject.AddComponent<StillWatch>(); Lives = gameObject.AddComponent<SpawnWatch>(); }
        void OnEnable() { GameEvents.ActorKilled += OnKill; GameEvents.ShotFired += OnShot; }
        void OnDisable() { GameEvents.ActorKilled -= OnKill; GameEvents.ShotFired -= OnShot; }
        void OnShot(ShotEvent e)
        {
            if (e.Shooter is not BotActor b || !_seats.TryGetValue(b, out var s) || !e.Weapon) return; var hit = b.Gun.ShotsHit > s.Hits; s.Hits = b.Gun.ShotsHit; var now = Time.time;
            s.Burst = now - s.LastShot > Mathf.Max(0.22f, e.Weapon.ShotInterval * 1.6f) ? 0 : s.Burst + 1; s.LastShot = now; if (e.Weapon.IsSniper || e.Weapon.pellets > 1) return; var k = s.Burst < 2 ? 0 : 1; _shots[k]++; if (hit) _hits[k]++;
        }
        void OnKill(KillInfo k)
        {
            Kills++; if (k.Victim is BotActor { Persona: { Style: BotStyle.Sniper } }) _sniperDeaths++; if (k.Final.Weapon) { _guns.TryGetValue(k.Final.Weapon.id, out var n); _guns[k.Final.Weapon.id] = n + 1; }
            if (k.Headshot) Headshots++; if ((k.Final.Flags & ShotFlags.QuickScope) != 0) Quickscopes++; if (k.Final.Type == DamageType.Bullet) _range.Add(k.Final.Distance);
            if (k.Killer is not BotActor b || k.Final.Type != DamageType.Bullet || Streaks.Owns(k.Final.Weapon)) return; if (k.Final.Weapon.IsSniper) SniperKills++;
            var c = b.Senses.Contacts.FirstOrDefault(x => x.Actor == k.Victim); if (c == null || !c.Visible) return; var t = Time.time - c.VisibleSince; ShortestSight = Mathf.Min(ShortestSight, t); _ttk.Add(t); if (t < b.Skill.firstDamage - 0.01f) { QuickKills++; if (Notes.Count < 20) Notes.Add($"fast kill {t * 1000:0} ms by {b}"); }
        }
        void LateUpdate()
        {
            var match = Match.Current; if (match == null) return; var now = Time.time; _frames++; if (BotWorld.Exists) _ms += BotWorld.Instance.TickMs;
            foreach (var b in BotWorld.Instance.Bots)
            {
                if (!_seats.TryGetValue(b, out var s)) _seats[b] = s = new Seat();
                if (b.IsAlive && !s.Alive) { s.Alive = true; if (match.Phase == MatchPhase.Playing) Born(b); }
                if (!b.IsAlive) { s.Alive = false; continue; } if (match.Phase != MatchPhase.Playing || b.Frozen) continue;
                var dt = Time.deltaTime; _alive += dt; if (b.Persona.Style == BotStyle.Sniper) { _snipers += dt; if (b.Brain.Goal == Goal.Perch && b.Motor.Arrived) _perched += dt; } if (b.Motor.Sprinting) _sprint += dt; _dist += new Vector2(b.Velocity.x, b.Velocity.z).magnitude * dt; _time.TryGetValue(b.Brain.Goal, out var g); _time[b.Brain.Goal] = g + dt;
                var stuck = Still.Stay(b) > 8f; if (stuck && !s.Stuck) { Stuck++; Notes.Add($"stuck {b.name} {b.Brain}"); } s.Stuck = stuck;
            }
        }
        void Born(BotActor b)
        {
            Spawns++; var near = 999f; foreach (var a in Actor.All) if (a.IsAlive && a is not AirTarget && b.IsHostileTo(a)) near = Mathf.Min(near, Vector3.Distance(a.transform.position, b.transform.position)); Closest = Mathf.Min(Closest, near);
            var seen = SpawnDirector.InSight(b.transform.position, b); if (near < SpawnDirector.MinDistance || seen) { BadSpawns++; if (Notes.Count < 20) Notes.Add($"bad spawn {b.transform.position} nearest {near:0.0} seen {seen}"); }
        }
        public void Report(ScenarioRunner t, bool names = true)
        {
            foreach (var b in BotWorld.Instance.Bots) Unstuck += b.Motor.Unstuck; var match = (MultiplayerMatch)Match.Current;
            t.Log($"{match.ModeName}: {match.ResultTitle} {match.ScoreOf(Team.Alpha)}-{match.ScoreOf(Team.Bravo)}, {Kills} kills, {Headshots} headshots, {SniperKills} sniper ({SniperKills / Mathf.Max(1f, Kills):P0}), {Quickscopes} quickscoped; spawns {Spawns}, bad {BadSpawns}, forced {match.Spawns.Forced}, closest {Closest:0.0} m");
            t.Log($"stuck {Stuck}, unstuck nudges {Unstuck}, shortest sight-to-kill {ShortestSight * 1000:0} ms, median {Mid(_ttk) * 1000:0} ms, median range {Mid(_range):0} m, bots {_ms / Mathf.Max(1, _frames):0.00} ms/frame, sprinting {_sprint / _alive:P0}, average speed {_dist / _alive:0.0} m/s");
            t.Log($"stood about in the open for over 2 s {Still.Stops.Count} times in {Still.Minutes:0} minutes of life, over 4 s {Still.Over(4f)} times, longest {Still.Longest:0.0} s"); foreach (var x in Still.Stops.Where(x => x.Seconds > 4f).Take(6)) t.Log("  stood " + x);
            t.Log($"bursts: the first two bullets hit {FirstHits:P0}, the rest {LaterHits:P0}; snipers: {SniperKills} kills, {_sniperDeaths} deaths, {SniperKills / Mathf.Max(0.01f, _snipers / 60f):0.00} kills a minute alive, {_perched / Mathf.Max(0.01f, _snipers):P0} of it on a perch");
            t.Log("time spent: " + string.Join(", ", _time.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value / _alive:P0}"))); t.Log("kills by: " + string.Join(", ", _guns.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}")));
            t.Log("medals: " + string.Join(", ", match.Medals.Given.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}")) + $"; streaks used {string.Join("/", match.Streaks.Used)}");
            if (names) foreach (var a in match.Everyone.OrderByDescending(a => a.Stats.Score)) t.Log($"  {a.Team,-6}{a.DisplayName,-18}{(a is BotActor b ? $"{b.Persona.Style,-10}{b.Loadout?.primary,-9}acc {(b.Gun.ShotsFired > 0 ? (float)b.Gun.ShotsHit / b.Gun.ShotsFired : 0):P0} " : "")}{a.Stats.Kills}-{a.Stats.Deaths}-{a.Stats.Assists} score {a.Stats.Score} best {a.Stats.BestStreak}");
            foreach (var n in Notes.Take(20)) t.Log("  note: " + n); Lives.Report(t, match.ModeName);
        }
        static float Mid(List<float> l) { if (l.Count == 0) return 0; l.Sort(); return l[l.Count / 2]; }
    }
}
