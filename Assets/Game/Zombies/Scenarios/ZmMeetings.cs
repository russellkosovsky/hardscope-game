using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// What a first meeting with each special kind costs a person: the real player with a plain carbine and average hands on the trackpad (NightHands, who know nothing of anybody's weakness), five ordinary dead of that round and one special one, again and again; and the same without him.
    /// Knocked out counts as the whole health and the meeting ends there. -hsMeetings 6 (each), -hsHands new | average | good.
    /// </summary>
    public class ZmMeetings : Scenario
    {
        public override MatchConfig Config { get { ZombiesMode.TestNumbers = ZmSpecials.Sheet("Detail"); ZombiesMode.HeroFactory = null; return new MatchConfig { mode = GameMode.Zombies, scene = "ZM_Blackridge" }; } }

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Hero, 20, "mode running"); var m = ZombiesMode.Current; var me = m.Hero as PlayerActor; if (!me) { t.Fail("no real player"); yield break; }
            m.StopAllCoroutines(); m.Undead.ClearAll(); m.Undead.Pending = 0; foreach (var g in m.Gates.ToList()) g.Open(me.transform.position); m.TurnPowerOn(); m.Player.GiveWeapon(WeaponCatalog.Get("carbine")); yield return new WaitForSeconds(9f);
            var hands = new NightHands { Hold = "carbine", Knife = false }; switch (ScenarioRunner.Arg("-hsHands", "average")) { case "new": hands.React = 0.5f; hands.Wobble = 2.3f; hands.Settle = 0.18f; hands.Heads = 0.2f; hands.Clicks = 3.8f; break; case "good": hands.React = 0.26f; hands.Wobble = 0.9f; hands.Settle = 0.09f; hands.Heads = 0.7f; hands.Clicks = 6.5f; break; } me.Source = hands;
            var lost = new Dictionary<string, float>(); var fallen = false; var real = me.DamageFilter; me.DamageFilter = (a, d) => { if (fallen) return 0f; var take = Mathf.Min(d.Amount, a.Health); var who = d.Attacker is ZombieActor z ? z.Kind.ToString() : d.Type is DamageType.Gas or DamageType.Explosion ? "Burster" : "?"; lost[who] = lost.GetValueOrDefault(who) + take; if (take < a.Health) return take; fallen = true; return 0f; };
            NavMesh.SamplePosition(new Vector3(4.4f, 0, 7.6f), out var spot, 2f, NavMesh.AllAreas); var times = int.Parse(ScenarioRunner.Arg("-hsMeetings", "6")); var plain = new Dictionary<int, float>();
            foreach (var (kind, round) in new[] { (UndeadKind.Walker, 6), (UndeadKind.Detail, 6), (UndeadKind.Walker, 7), (UndeadKind.Burster, 7), (UndeadKind.Walker, 8), (UndeadKind.Wailer, 8) })
            {
                Random.InitState(11); typeof(ZombiesMode).GetProperty("Round").SetValue(m, round); var total = 0f; var his = 0f; var downs = 0; var length = 0f; var left = 0; var screams = 0; var met = 0; var way = new NavMeshPath(); var grid = m.GetComponent<ZmPowerGrid>();
                for (var i = 0; i < times; i++)
                {
                    m.Undead.ClearAll(); m.Gas.Clear(); m.Undead.Pending = 0; hands.Forget(); m.Player.Teleport(spot.position + Vector3.up * 0.05f, i * 70f); m.Player.RefillAmmo(true); me.ResetHealth(ZmRules.PlayerHealth); lost.Clear(); fallen = false; yield return new WaitForSeconds(1f);
                    var foes = new List<ZombieActor>(); for (var k = 0; k < 5; k++) Come(UndeadKind.Walker, 14f + k * 2f); if (kind != UndeadKind.Walker) Come(kind, 16f); var start = Time.time; var was = false; var close = false;
                    while (Time.time < start + 75f && !fallen && foes.Any(z => z.IsAlive)) { if (grid.Dark && !was) screams++; close |= foes.Any(z => z.Kind == kind && z.IsAlive && z.Inside && (z.transform.position - me.transform.position).magnitude < 6f); was = grid.Dark; yield return null; }
                    yield return new WaitForSeconds(kind == UndeadKind.Burster && !fallen ? 2f : 0.2f); length += Time.time - start; total += fallen ? ZmRules.PlayerHealth : lost.Values.Sum(); his += lost.GetValueOrDefault(kind.ToString()); if (fallen) downs++; if (close || kind != UndeadKind.Walker && foes.Any(z => z.Kind == kind && !z.IsAlive)) met++; left += foes.Count(z => z.IsAlive);
                    void Come(UndeadKind k, float far)
                    {
                        var z = m.Undead.Spawn(k, m.HealthOf(k), m.GaitOf(k)); if (!z) { t.Fail("no " + k); return; } var at = spot.position; for (var n = 0; n < 40; n++) { var d = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * far; if (NavMesh.SamplePosition(spot.position + d, out var h, 2f, NavMesh.AllAreas) && (h.position - spot.position).magnitude > 9f && NavMesh.CalculatePath(h.position, spot.position, NavMesh.AllAreas, way) && way.status == NavMeshPathStatus.PathComplete && Long(way) < far * 1.5f) { at = h.position; break; } }
                        z.HuntFrom(at); foes.Add(z);
                    }
                }
                total /= times; his /= times; if (kind == UndeadKind.Walker) { plain[round] = total; t.Log($"round {round}, five ordinary ones: {total:0} of 150 health lost on average, {downs} of {times} knocked out, {length / times:0} s, {left} left standing"); continue; }
                t.Log($"round {round}, the same and a {kind}: {total:0} lost, {his:0} of it by the {kind} himself, {downs} of {times} knocked out, {length / times:0} s, he came near or fell in {met}, {left} left standing{(kind == UndeadKind.Wailer ? $", {screams} screams" : "")}"); t.Expect(his < 75f, $"a first {kind} takes less than half the health of somebody who does not know him ({his:0})");
            }
            m.Undead.ClearAll(); me.DamageFilter = real;
        }
        static float Long(NavMeshPath p) { var c = p.corners; var l = 0f; for (var i = 1; i < c.Length; i++) l += Vector3.Distance(c[i - 1], c[i]); return l; }
    }
}
