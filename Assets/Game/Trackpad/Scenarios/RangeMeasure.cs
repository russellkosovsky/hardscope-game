using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The scripted player quickscopes in the real game: real rifle, real scope timing, real ballistics, dummies on the range. Prints the figures by assist level.</summary>
    public class RangeMeasure : Scenario
    {
        public override string Scene => "Practice_Range";
        public override IEnumerator Run(ScenarioRunner t)
        {
            HandDriver.FactorySettings(); var m = RangeMaster.Current; t.Expect(m && m.Player != null, "range has a player"); if (!m) yield break; var data = GameSettings.Data; var assist = data.trackpadAssist; yield return new WaitForSeconds(0.5f); var d = HandDriver.Attach(5); var rifle = WeaponCatalog.Get("longbow"); if (m.Player.CurrentWeapon != rifle) m.Player.GiveWeapon(rifle); yield return new WaitForSeconds(1f);
            foreach (var level in new[] { 0, 1, 2 })
            {
                data.trackpadAssist = level; var r = new System.Random(4); int kills = 0, shots = 0, quick = 0, rounds = 24; var times = new List<float>(); var over = new List<float>(); void Shot(ShotEvent e) { if (e.Shooter != Local.Actor) return; shots++; if ((e.Flags & ShotFlags.QuickScope) != 0) quick++; } GameEvents.ShotFired += Shot;
                for (var i = 0; i < rounds; i++)
                {
                    m.Player.RefillAmmo(true); var dummy = m.Drill.popups[r.Next(m.Drill.popups.Length)]; var to = dummy.chest.position - Local.View.transform.position; var yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; var side = r.Next(2) * 2 - 1; m.Player.Teleport(m.start.position, yaw - side * Mathf.Lerp(5, 25, (float)r.NextDouble())); yield return new WaitForSeconds(0.3f);
                    dummy.Raise(); yield return new WaitForSeconds(0.15f); var start = Time.time; var far = 0f; d.Hand.LiftAll(); d.Man = new Marksman(d.Hand, TrackpadService.Instance.Aim, r.Next(1000)); d.Man.Begin(d.Hand.Now); d.Target = () => dummy.chest; while (Time.time - start < 2.5f && !d.Man.Idle) { far = Mathf.Max(far, -side * HandDriver.Offset(dummy.chest.position).x); yield return null; }
                    if (!dummy.IsAlive) { kills++; times.Add(Time.time - start); } over.Add(far); d.Target = null; dummy.Lower(); yield return new WaitForSeconds(1.0f); if (level == 2 && i == 3) t.Shot("range_scoped");
                }
                GameEvents.ShotFired -= Shot; times.Sort(); t.Log($"assist {level}: killed {kills}/{rounds}, shots {shots}, counted as quickscopes {quick}, median time {(times.Count > 0 ? times[times.Count / 2] : 0):0.00} s, overshoot {over.Average():0.0} deg"); if (level == 2) { t.Expect(shots >= rounds - 2, "the press fires the rifle"); t.Expect(quick >= shots * 0.8f, "shots count as quickscopes"); t.Expect(kills >= rounds * 0.4f, "standard help lands at least 40%"); }
            }
            data.trackpadAssist = assist;
        }
    }
}
