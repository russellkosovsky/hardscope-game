using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>Do attachments change the game? The same bots-only matches with and without them, seat for seat, on two maps in turn. -hsPairs 10, -hsLevel Regular, -hsMixed 1: one side with parts against the other without, sides swapped.</summary>
    public class GearBalance : Scenario
    {
        sealed class Sum { public readonly List<float> Length = new(), Alpha = new(), Bravo = new(), Ttk = new(), Sight = new(); public int Shots, Kills; }
        readonly Sum[] _sums = { new(), new() }; readonly Dictionary<(Actor, Actor), (float First, float Last)> _hits = new(); Sum _now; bool _on;

        void Shot(ShotEvent e) { if (_on && e.Shooter is BotActor && !Streaks.Owns(e.Weapon)) _now.Shots++; }
        void Hit(DamageEvent e) { if (!_on || e.Info.Type != DamageType.Bullet || !e.Info.Attacker) return; var k = (e.Info.Attacker, e.Victim); var now = Time.time; _hits[k] = (_hits.TryGetValue(k, out var h) && now - h.Last < 3f ? h.First : now, now); }
        void Kill(KillInfo k)
        {
            if (!_on || k.Final.Type != DamageType.Bullet || k.Killer is not BotActor b || Streaks.Owns(k.Final.Weapon)) return; _now.Kills++; _now.Ttk.Add(_hits.TryGetValue((b, k.Victim), out var h) ? Time.time - h.First : 0f); _hits.Remove((b, k.Victim));
            if (b.Senses.Contacts.FirstOrDefault(x => x.Actor == k.Victim) is { Visible: true } c) _now.Sight.Add(Time.time - c.VisibleSince);
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            var pairs = int.Parse(ScenarioRunner.Arg("-hsPairs", "10")); var level = System.Enum.Parse<BotDifficulty>(ScenarioRunner.Arg("-hsLevel", "Regular")); var mixed = ScenarioRunner.Arg("-hsMixed") != null; int with = 0, without = 0; GameEvents.ShotFired += Shot; GameEvents.ActorDamaged += Hit; GameEvents.ActorKilled += Kill;
            for (var i = 0; i < pairs; i++) for (var k = 0; k < 2; k++)
            {
                var bare = k == i % 2; BotKit.Bare = bare && !mixed; var map = i % 2 == 0 ? "MP_Drydock" : "MP_Outpost"; GameSession.Config = new MatchConfig { scene = map, friendlyBots = 6, enemyBots = 6, difficulty = level, scoreLimit = 75, timeLimit = 900f, spectate = true, seed = 101 + i };
                yield return SceneManager.LoadSceneAsync(map); yield return null; var m = MultiplayerMatch.Current; if (!m) { t.Fail("no match on " + map); yield break; } _now = _sums[bare ? 1 : 0]; _hits.Clear(); var length = 0f; var strip = bare ? Team.Alpha : Team.Bravo;
                while (m.Phase != MatchPhase.Playing) yield return null; if (mixed) foreach (var b in BotWorld.Instance.Bots) if (b.Team == strip) { b.Loadout.primaryGear = new GunSetup(); b.Loadout.secondaryGear = new GunSetup(); b.Gun.Equip(Arsenal.Get(b.Loadout.primary), Arsenal.Get(b.Loadout.secondary)); }
                while (m.Phase == MatchPhase.Playing) { _on = !m.Rules.Decided && m.TimeLeft > 0f; if (_on) length = 900f - m.TimeLeft; yield return null; }
                _on = false; int a = m.ScoreOf(Team.Alpha), z = m.ScoreOf(Team.Bravo); _now.Length.Add(length); _now.Alpha.Add(a); _now.Bravo.Add(z); if (strip == Team.Alpha) { without += a; with += z; } else { with += a; without += z; }
                t.Log($"{i + 1}{(mixed ? $", {strip} bare" : bare ? " bare" : " with parts")}, {map}: {a}-{z} in {length / 60f:0.0} min, {BotWorld.Instance.Bots.Count(b => !b.Loadout.primaryGear.Bare || !b.Loadout.secondaryGear.Bare)} of 12 with parts");
            }
            GameEvents.ShotFired -= Shot; GameEvents.ActorDamaged -= Hit; GameEvents.ActorKilled -= Kill; BotKit.Bare = false; if (mixed) { t.Log($"side with parts {with}, side without {without}: {(float)with / without:0.00}"); t.Expect((float)with / without is > 0.9f and < 1.1f, "parts are no advantage of more than 10 %"); yield break; }
            t.Log($"| {level}, {pairs} matches each | with parts | bare | difference |"); t.Log("|---|---|---|---|"); Row(t, "First hit to kill, ms", s => s.Ttk, 1000f); Row(t, "First sight to kill, ms", s => s.Sight, 1000f); Row(t, "Shots per kill", s => new List<float> { (float)s.Shots / s.Kills }); Row(t, "Length, min", s => s.Length, 1f / 60f); Row(t, "Points Alpha", s => s.Alpha); Row(t, "Points Bravo", s => s.Bravo); Row(t, "Points of both", s => s.Alpha.Zip(s.Bravo, (a, b) => a + b).ToList());
        }
        /// <summary>One line of the table; the plus-minus is what chance alone does to the difference (one standard error).</summary>
        void Row(ScenarioRunner t, string what, System.Func<Sum, List<float>> of, float scale = 1f)
        {
            List<float> a = of(_sums[0]), b = of(_sums[1]); float x = a.Average(), y = b.Average(), d = x / y - 1f; float Var(List<float> l, float mid) => l.Count < 2 ? 0f : l.Sum(v => (v - mid) * (v - mid)) / (l.Count - 1) / l.Count; var se = Mathf.Sqrt(Var(a, x) + Var(b, y)) / y;
            t.Log($"| {what} | {x * scale:0.0} | {y * scale:0.0} | {d * 100f:+0.0;-0.0} %{(se > 0f ? $" (chance ±{se * 100f:0.0})" : "")} |"); t.Expect(Mathf.Abs(d) <= 0.1f, $"{what} within 10 %");
        }
    }
}
