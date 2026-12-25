using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>At the trigger wall with every gun in turn: finds the lightest press that fires it, checks that it stays under what the hand gives, and photographs the gauge.</summary>
    public class WallTrials : Scenario
    {
        public override string Scene => "Practice_Range";
        public override IEnumerator Run(ScenarioRunner t)
        {
            HandDriver.FactorySettings(); var m = RangeMaster.Current; t.Expect(m && m.Player != null, "range has a player"); if (!m) yield break; var d = HandDriver.Attach(51); var h = d.Hand; h.ClickAt = 9999; var data = GameSettings.Data; (data.trackpadScheme, data.trackpadFirmness) = (TrackpadScheme.TwoFinger, 2); GameSettings.Save();
            m.Player.Teleport(new Vector3(8.7f, 0.1f, -3.2f), 180); yield return new WaitForSeconds(0.3f); var f = h.Land(new Vector2(78, 55)); yield return new WaitForSeconds(0.4f); var trigger = TrackpadService.Instance.Aim.Trigger; var shots = 0; void Shot(ShotEvent e) { if (e.Shooter == Local.Actor) shots++; } GameEvents.ShotFired += Shot; var rows = new List<(string id, float weight, float need)>();
            var all = WeaponCatalog.Instance.weapons.Where(w => w && w.id != "knife").ToArray(); var plain = all.All(w => Mathf.Approximately(w.triggerWeight, all[0].triggerWeight)); if (plain) t.Log("every gun still has the same trigger weight: trying copies from 0.75 to 1.5"); var index = 0;
            foreach (var gun in all)
            {
                var w = gun; if (plain) { w = Object.Instantiate(gun); w.triggerWeight = Mathf.Lerp(0.75f, 1.5f, index++ / (all.Length - 1f)); }
                m.Player.GiveWeapon(w); m.Player.RefillAmmo(true); yield return new WaitForSeconds(1.3f); var need = 0f; var before = shots; var presses = 0; for (var force = trigger.FirePoint * 0.7f; force < 160 && need == 0; force += 3) { m.Player.RefillAmmo(true); before = shots; h.PressTime = 0.07f; h.Press(f, force); presses++; yield return new WaitForSeconds(0.16f); if (TrackpadService.Instance.FireHeld) need = force; h.Release(); yield return new WaitForSeconds(0.25f); }
                yield return new WaitForSeconds(0.9f); rows.Add((w.id, w.triggerWeight, need)); t.Expect(need > 0 && need <= trigger.ClickForce * 1.25f + 4, $"{w.id}: weight {w.triggerWeight:0.00}, fires from {need:0} above rest"); if (w.id is "longbow" or "r357" or "smg9") { h.Press(f, trigger.FirePoint * 1.4f); yield return new WaitForSeconds(0.3f); h.Release(); yield return new WaitForSeconds(0.35f); t.Expect(m.Gauge.Showing, "gauge is up at the wall"); t.Shot("wall_" + w.id); yield return new WaitForSeconds(1f); }
            }
            GameEvents.ShotFired -= Shot; var sorted = rows.OrderBy(r => r.weight).ToArray(); var ordered = true; for (var i = 1; i < sorted.Length; i++) if (sorted[i].weight > sorted[i - 1].weight + 0.12f && sorted[i].need < sorted[i - 1].need) ordered = false; t.Expect(ordered, "heavier triggers need more force"); h.LiftAll(); yield return null;
        }
    }
}
