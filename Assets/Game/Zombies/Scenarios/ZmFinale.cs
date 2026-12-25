using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// The finale alone, as often as wanted: the six steps before it are taken as done, he stands in the walled-in room, walks up the forgotten stair and fights the General with a person's hands, the horde about. One FINALE line a fight, and every line of words with its second.
    /// -hsKnows 0,1 (has he read the newspaper?)  -hsHands new,average,good  -hsRuns 1  -hsRound 14  -hsGuns ak+,carbine+  -hsTonics secondwind,ironhide,quickhands,hairtrigger  -hsMost 600  -hsShots 1: a picture every three seconds.
    /// -hsOath 1: first the oath, with the same hands, up to four tries (one OATH line each); -hsOath only: nothing after it.
    /// -hsLook 1: no fight, only pictures of what he does and what the fountain does, from where a person stands.
    /// </summary>
    public class ZmFinale : SecretRun
    {
        protected override bool OnFoot => true;
        public override IEnumerator Run(ScenarioRunner t)
        {
            if (ScenarioRunner.Arg("-hsLook", "0") == "1") { yield return Show(t); yield break; } var many = new Dictionary<string, List<Fight>>(); var n = 0; var runs = int.Parse(ScenarioRunner.Arg("-hsRuns", "1"));
            foreach (var hands in ScenarioRunner.Arg("-hsHands", "average").Split(',')) foreach (var knows in ScenarioRunner.Arg("-hsKnows", "0").Split(','))
            {
                var key = $"{hands} hands, {(knows == "1" ? "knows" : "knows nothing")}"; many[key] = new List<Fight>();
                for (var r = 0; r < runs; r++) { if (n++ > 0) { ZmSecret.Asleep = true; GameSession.Config = Config; ZmSecret.Seed = Seed + n; Time.timeScale = 1f; yield return SceneManager.LoadSceneAsync(GameSession.Config.scene); yield return null; } yield return One(t, hands, knows == "1", key, n); if (Me) many[key].Add(Last); }
            }
            foreach (var k in many) { var won = k.Value.Where(f => f.Won).ToList(); t.Log($"FINALES\t{k.Key}\twon {won.Count} of {k.Value.Count}\tseconds {string.Join(", ", k.Value.Select(f => (f.Won ? "" : "not in ") + f.Seconds.ToString("0")))}"); }
        }

        /// <summary>Everything about the finale once, slowly, for somebody who looks at it: nothing here is a test of the fight.</summary>
        IEnumerator Show(ScenarioRunner t)
        {
            yield return Before(t); if (!Me) yield break; var p = S.Part<GeneralPart>(); Me.Invulnerable = true; Hands.Calm = true; Quiet(true); var water = p.Fountain.At; var far = p.Fountain.Radius; Me.Teleport(QuestBoss.Reachable(M, water + new Vector3(3f, 0, far + 6f)), 200f);
            IEnumerator Eye(string name, System.Func<Vector3> at, float wait = 0.7f) { var end = Time.time + wait; Hands.Errand = Me.transform.position; while (Time.time < end) { Hands.LookAt = at(); Sweep(); yield return null; } T.AtFrameEnd(() => T.Shot(name)); yield return null; yield return null; }
            yield return Eye("a_house", () => water + new Vector3(-9f, 7f, 40f), 1.5f); yield return Until(() => p.General != null, 20f, "he comes"); if (p.General == null) yield break; Vector3 Him() => p.General.At + Vector3.up * 1.4f; yield return Eye("b_comes", Him, 1.2f); yield return Eye("c_walks", Him, 4f); var v = p.Valves.FirstOrDefault(x => x.Works); while (!v) { yield return null; v = p.Valves.FirstOrDefault(x => x.Works); }
            Me.Teleport(QuestBoss.Reachable(M, v.transform.position + v.transform.forward * 5f + v.transform.right), 0f); yield return Eye("d_valve_far", () => v.transform.position + Vector3.up * 0.8f, 0.9f); Me.Teleport(QuestBoss.Reachable(M, v.transform.position + v.transform.forward * 1.5f), 0f); yield return Eye("d_valve_near", () => v.transform.position + Vector3.up * 0.8f, 0.9f);
            // Over there from him, so that he comes past the basin.
            for (var turn = 0; turn < 2; turn++)
            {
                var end = Time.time + 40f; while (Time.time < end && (p.General == null || !p.General.CoatOn || (p.General.At - water).magnitude > far + GeneralPart.Splash - 0.4f || !p.Valves.Any(x => x.Works))) { if (p.General != null) { var off = p.General.At - water; off.y = 0f; if (Vector3.Distance(Me.transform.position, p.General.At) < 4.5f || (Me.transform.position - water).magnitude > far + 7f) Me.Teleport(QuestBoss.Reachable(M, water - off.normalized * (far + 5f)), 0f); Hands.Errand = Me.transform.position; Hands.LookAt = Him(); } Sweep(); yield return null; }
                yield return Eye($"e{turn}_steams", Him, 0.2f); var w = p.Valves.First(x => x.Works); w.ApplyDamage(new DamageInfo { Amount = 20, Attacker = Me, ShotId = Ballistics.NextShotId(), Type = DamageType.Bullet }); foreach (var s in new[] { 0.15f, 0.35f, 0.6f, 1f, 2f }) yield return Eye($"f{turn}_water_{s:0.00}", () => Vector3.Lerp(Him(), water + Vector3.up * 1.5f, 0.35f), s); while (!p.General.CoatOn) { Hands.LookAt = Him(); yield return null; } yield return Eye($"g{turn}_again", Him, 0.4f);
            }
            var past = Time.time + 150f; var flag = false; var open = false; while (p.General != null && p.General.Part < 3 && Time.time < past)
            {
                if (p.General.CoatOn) { p.General.Douse(8f); open = !p.General.CoatOn; } Wound(0.05f); if (p.General.Part == 2 && !flag && p.Up.Count > 0) { flag = true; var s = p.Up[0].transform.position; yield return Eye("h_standard", () => s + Vector3.up * 1.4f, 1.5f); } if ((p.General.At - Me.transform.position).magnitude < 4f) Me.Teleport(QuestBoss.Reachable(M, water + (Me.transform.position - p.General.At).normalized * (far + 6f)), 0f); Hands.LookAt = Him(); yield return Wait(0.3f);
            }
            foreach (var s in new[] { 0.6f, 1.2f, 1.6f, 2f, 3f }) yield return Eye($"i_burnt_{s:0.0}", Him, s); var last = Time.time + 90f; while (!S.State.AllDone && Time.time < last) { Wound(0.05f); Hands.LookAt = p.General != null ? Him() : water; yield return Wait(0.3f); } for (var i = 0; i < 6; i++) yield return Eye($"j_after_{i}", () => water + new Vector3(-9f, 6f, 40f), 2.2f);
        }
        void Wound(float share) { foreach (var a in Actor.All.ToArray()) if (a is ZmBoss && a.IsAlive) Kill(a, a.MaxHealth * share); }

        IEnumerator One(ScenarioRunner t, string hands, bool knows, string key, int n)
        {
            yield return Before(t); if (!Me) yield break; Random.InitState(Seed * 31 + n); NightHands.Like(Hands, hands); var shots = ScenarioRunner.Arg("-hsShots", "0") == "1"; var part = S.Part<GeneralPart>(); Hands.Calm = false; Falls = Refills = 0; Quiet(false); if (!S.State.Done(SecretStep.Oath)) { yield return Swear(S.Part<OathPart>(), 4); if (!S.State.Done(SecretStep.Oath)) yield break; T.Log($"the oath cost {Falls} falls, {Refills} fillings"); Falls = Refills = 0; if (ScenarioRunner.Arg("-hsOath") == "only") { Last = new Fight { Won = true, Seconds = S.Part<OathPart>().Tries }; yield break; } }
            yield return Go(part.Fountain.Point(0, 0, part.Fountain.Radius + 3f), part.Fountain.At + Vector3.up, 60f); T.Expect(ZmEra.At == ZmEra.Era.Then, "outside it is 1814"); yield return Until(() => part.General != null, 40f, "the General comes"); if (part.General == null) yield break;
            if (shots) S.StartCoroutine(Film(n)); yield return Duel(part, knows, float.Parse(ScenarioRunner.Arg("-hsMost", "600"))); var f = Last;
            T.Log($"FINALE\t{key}\tround {M.Round}\t{f.Seconds:0} s\t{(f.Won ? "won" : "NOT WON")}\tfirst water {f.FirstWater:0} s\tbursts {f.Bursts}, wet {f.Soaked}\tstandards {f.Pulled}/{f.Planted}\tblows of his {f.Blows}, least health {f.Least:0}, down {Said.Count(s => s == "BACK ON YOUR FEET")}, falls {Falls}\tfilled up {Refills}\t{f.Parts}\trunning, target, aiming, firing, reloading, empty {string.Join(", ", Hands.Spent.Select(x => x.ToString("0")))}"); T.Expect(f.Won, $"{key}: the General falls ({f.Seconds:0} s)"); if (f.Won) yield return Reward();
        }

        /// <summary>The six steps before it are done, he stands in the walled-in room with what one has by then.</summary>
        IEnumerator Before(ScenarioRunner t)
        {
            yield return Begin(t); if (!Me) yield break; Hands.Calm = true;
            yield return To(int.Parse(ScenarioRunner.Arg("-hsRound", "14"))); foreach (var g in M.Gates.ToList()) g.Open(Me.transform.position); M.TurnPowerOn(); ZmBlastDoor.OpenNow(); yield return Wait(1f);
            var oath = ScenarioRunner.Arg("-hsOath", "0") != "0"; foreach (var p in S.Parts) { if (p.Step == SecretStep.General || oath && p.Step == SecretStep.Oath) break; p.Solve(); var end = Time.time + 6f; while (!S.State.Done(p.Step) && Time.time < end) yield return null; } T.Expect(S.State.Open(oath ? SecretStep.Oath : SecretStep.General), $"{S.State.DoneCount} steps lie behind him"); if (oath) yield return Wait(8f);
            Me.Teleport(QuestBoss.Reachable(M, S.Mark("oathstone").Point(1.4f, 0, 1.6f)), 180f); yield return Wait(3.5f); Arm(ScenarioRunner.Arg("-hsGuns", "ak+,carbine+"), ScenarioRunner.Arg("-hsTonics", "secondwind,ironhide,quickhands,hairtrigger").Split(','));
        }
        IEnumerator Film(int n) { var i = 0; while (S && !S.State.AllDone && Me) { T.AtFrameEnd(() => T.Shot($"f{n}_{i++:000}")); yield return new WaitForSeconds(3f); } for (var k = 0; k < 6 && Me; k++) { T.AtFrameEnd(() => T.Shot($"f{n}_{i++:000}_after")); yield return new WaitForSeconds(2.5f); } }
    }
}
