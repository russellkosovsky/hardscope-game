using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A full sixty second drill by the scripted hand; checks the score that ends up on the board.</summary>
    public class DrillRun : Scenario
    {
        public override string Scene => "Practice_Range";
        public override IEnumerator Run(ScenarioRunner t)
        {
            HandDriver.FactorySettings(); var m = RangeMaster.Current; t.Expect(m && m.Player != null, "range has a player"); if (!m) yield break; m.Player.Teleport(m.start.position, 0); var d = HandDriver.Attach(21); var best = PracticeDrill.BestQuickscopes; var kills = 0; void Fell(RangeDummy r, KillInfo k) => kills++; RangeDummy.Fell += Fell; m.Drill.Begin(); yield return new WaitForSeconds(1.5f); t.Shot("drill_countdown");
            while (m.Drill.Running) { RangeDummy up = null; foreach (var p in m.Drill.popups) if (p.IsAlive) up = p; if (!up) { yield return null; continue; } d.Man = new Marksman(d.Hand, TrackpadService.Instance.Aim, Random.Range(1, 999)); d.Man.Begin(d.Hand.Now); d.Target = () => up.chest; var end = Time.time + 2.4f; while (Time.time < end && !d.Man.Idle && m.Drill.Running) yield return null; d.Target = null; d.Hand.Release(); yield return new WaitForSeconds(0.1f); d.Hand.LiftAll(); d.Hand.Script = null; yield return new WaitForSeconds(0.5f); if (m.Drill.Left is < 32 and > 28) t.Shot("drill"); }
            RangeDummy.Fell -= Fell; t.Log($"drill: {m.Drill.Quickscopes} quickscopes, {m.Drill.Kills} kills, accuracy {m.Drill.Accuracy * 100:0}%, {m.Drill.Reaction:0.00} s each, best was {best}, is {PracticeDrill.BestQuickscopes}"); t.Expect(m.Drill.Kills == kills && kills > 3, "kills are counted"); t.Expect(PracticeDrill.BestQuickscopes >= m.Drill.Quickscopes, "the best is kept");
            yield return new WaitForSeconds(0.4f); t.Shot("drill_done");
        }
    }
}
