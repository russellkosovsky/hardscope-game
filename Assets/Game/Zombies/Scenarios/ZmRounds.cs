using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Plays rounds 1 to 12 with a hero who cannot die, and checks how many came, how tough they were, how they moved and that none got lost.</summary>
    public class ZmRounds : Scenario
    {
        protected virtual string Map => "Dev_Zombies"; protected virtual int Last => 12;
        public override MatchConfig Config => ZmKit.Match(Map);
        /// <summary>Where the hero wanders next, and what it opens before a round.</summary>
        protected virtual Vector3 Somewhere(ZombiesMode mode) => new(Random.Range(-6f, 6f), 0, Random.Range(-4f, 4f));
        protected virtual void Open(ZombiesMode mode, int round) { }

        public override IEnumerator Run(ScenarioRunner t)
        {
            var until = Time.time + 5; while ((!ZmKit.Mode || ZmKit.Mode.Phase != MatchPhase.Playing) && Time.time < until) yield return null;
            var mode = ZmKit.Mode; t.Expect(mode, "mode started by itself"); if (!mode) yield break;
            var hero = ZmKit.Hero; hero.Invulnerable = true; hero.Fight = true; var kills = new Dictionary<UndeadKind, int>(); var gaits = new Dictionary<UndeadGait, int>(); var health = 0f; var peak = 0; var seen = new HashSet<(ZombieActor, float)>(); var dropped = 0; var asked = 0;
            // Whom somebody called on top (a boss his waiters, a quest its guards) is not part of what the round owes.
            void Killed(KillInfo k) { if (k.Victim is ZombieActor { Extra: true }) asked++; else if (k.Victim is ZombieActor z) { kills.TryGetValue(z.Kind, out var n); kills[z.Kind] = n + 1; } }
            var lost = new List<string>(); mode.Undead.Lost = z => lost.Add($"{z.Kind} {z.Gait} at {z.transform.position:0.0}, stuck {z.StuckFor:0.0} s, hero at {hero.transform.position:0.0}");
            GameEvents.ActorKilled += Killed; t.Expect(mode.Points == 500, "starts with 500 points"); t.Expect(hero.MaxHealth == 150, "150 health"); t.Expect(hero.HasWeapon("p9"), "has the P9");
            var bruteless = 0; var houndless = 0; for (var r = 1; r <= Last; r++)
            {
                yield return t.Until(() => mode.Round == r, 25, $"round {r} began"); if (mode.Round != r) break;
                Open(mode, r); lost.Clear(); kills.Clear(); gaits.Clear(); seen.Clear(); peak = 0; var start = Time.time; var hounds = mode.HoundRound; hero.Power = Mathf.Max(1f, mode.Numbers.Health(r) / 220f); var owed = 0; asked = 0; var boss = ""; var hit = 0f; var what = ""; var wander = 0f; var shot = false; var worst = 0f; var requeued = 0; health = 0; var crowd = false; var length = 0f;
                while (mode.Round == r)
                {
                    // Every other late round the hero holds fire until the house is full, so a real crowd forms around them.
                    if (hounds) hero.Fight = Time.time - start > 14f; else if (r >= 6 && r % 2 == 0) { if (mode.Undead.Alive.Count >= Mathf.Min(ZmRules.MaxAlive, ZmRules.Count(r)) || Time.time - start > 70f) crowd = true; hero.Fight = crowd; if (!crowd && mode.Undead.Alive.Count > 15 && Time.time - start > 30f && !shot) { shot = true; ZmKit.Watch(t, $"round{r:00}_crowd", hero.transform.position); } }
                    if (owed == 0 && !hounds && mode.Undead.Pending > 0) { owed = mode.Undead.Pending + mode.Undead.Alive.Count; what = mode.Events.Now?.Id ?? ""; }
                    // This hero knows only the dead. Half a minute into the round a boss goes the way of the others.
                    if (ZmBosses.Here is { } b0 && b0) { boss = b0.DisplayName; if (Time.time - start > 30f && Time.time > hit) { hit = Time.time + 0.1f; foreach (var x in ZmBosses.Everybody.ToArray()) if (x.IsAlive) x.ApplyDamage(new DamageInfo { Amount = x.MaxHealth * 0.2f, Type = DamageType.Explosion, Zone = HitZone.Chest, Point = x.BodyCenter, Direction = Vector3.forward, Normal = Vector3.back, Attacker = hero }); } }
                    peak = Mathf.Max(peak, mode.Undead.Alive.Count); if (mode.Undead.Alive.Count > 0) length = Time.time - start; worst = Mathf.Max(worst, mode.Undead.LongestStuck); requeued = mode.Undead.Requeued;
                    foreach (var z in mode.Undead.Alive) if (z.Kind == UndeadKind.Walker && seen.Add((z, z.MaxHealth))) { health = z.MaxHealth; gaits.TryGetValue(z.Gait, out var g); gaits[z.Gait] = g + 1; }
                    if (Time.time > wander) { wander = Time.time + 6f; hero.WalkTo(Somewhere(mode)); }
                    if (!shot && hounds && Time.time - start > 12f) { shot = true; foreach (var z in mode.Undead.Alive) t.Log($"   hound {z.State} {Vector3.Distance(z.transform.position, hero.transform.position):0.0} m away"); ZmKit.Watch(t, $"round{r:00}_hounds", hero.transform.position); }
                    if (!shot && !hounds && mode.Undead.Alive.Count >= 5 && Time.time - start > 6f) { shot = true; ZmKit.Watch(t, $"round{r:00}", hero.transform.position); }
                    if (Time.time - start > 240f) { t.Fail($"round {r} did not end: {mode.Undead.Pending} pending, {mode.Undead.Alive.Count} alive"); foreach (var z in mode.Undead.Alive) t.Log($"   {z.name} {z.State} {z.Gait} at {z.transform.position} stuck {z.StuckFor:0.0}"); mode.Undead.ClearAll(); mode.Undead.Pending = 0; break; }
                    yield return null;
                }
                kills.TryGetValue(UndeadKind.Walker, out var w); kills.TryGetValue(UndeadKind.Hound, out var h); kills.TryGetValue(UndeadKind.Brute, out var b); var mix = ""; foreach (var (g, n) in gaits) mix += $" {g} {n}";
                t.Log($"round {r}{(hounds ? " HOUNDS" : "")}{(what == "" ? "" : " " + what.ToUpperInvariant())}{(boss == "" ? "" : ", " + boss)}: {w} undead, {h} hounds, {b} brutes in {length:0}s, peak alive {peak}, health {health:0}, gaits{mix}, longest stuck {worst:0.0}s, pulled back {requeued}, points {mode.Points}, shots {hero.Shots}");
                foreach (var l in lost) t.Log("   pulled back: " + l);
                if (hounds) { t.Expect(h >= 6, $"round {r} had its hounds"); t.Expect(mode.PowerUps.Live.Count > 0 || mode.PowerUps.Collected > dropped, "last hound left a resupply"); }
                else { var came = kills.Values.Sum() - b; var special = string.Join(", ", kills.Where(k => k.Key is not (UndeadKind.Walker or UndeadKind.Brute)).Select(k => $"{k.Value} {k.Key}")); var asks = Mathf.RoundToInt(mode.Numbers.Count(r) * mode.Numbers.Share(r)); if (what == "" && boss == "" && mode.Slot != ZmSlot.Boss) t.Expect(owed == asks, $"round {r} asks for {asks} ({owed}){(mode.Numbers.Share(r) < 1f ? ", fewer after a boss" : "")}"); t.Expect(came == owed, $"round {r} had {owed} undead{(special == "" ? "" : ", among them " + special)}{(asked > 0 ? $", and {asked} called on top" : "")}{(came == owed ? "" : $" (it had {came})")}"); t.Expect(Mathf.Abs(health - mode.Numbers.Health(r)) < 1f, $"round {r} health {mode.Numbers.Health(r):0}"); }
                if (mode.Numbers.HasRhythm && mode.Numbers.SlotOf(r) == ZmSlot.Boss) t.Expect(boss != "", $"round {r} brings a boss");
                houndless = hounds ? 0 : houndless + 1; if (!hounds) bruteless = b > 0 ? 0 : bruteless + 1; t.Expect(houndless <= (mode.Numbers.HasRhythm ? 9 : 5), $"hounds at least every sixth round ({houndless} without)"); t.Expect(mode.Numbers.firstBrute == 0 || r < mode.Numbers.firstBrute ? b == 0 : bruteless <= 4, $"Brutes when they should come ({b}, {bruteless} rounds without)");
                t.Expect(peak <= mode.Numbers.maxAlive + 4, "never more than the cap"); t.Expect(worst < 10f, "nobody stuck for 10 s"); dropped = mode.PowerUps.Collected;
            }
            mode.Undead.Lost = null; GameEvents.ActorKilled -= Killed; t.Log($"bodies made: {mode.Undead.BodyCount}");
        }
    }
}
