using System;
using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Short moves as film strips, to judge timing and weight rather than poses.</summary>
    public class MotionStrips : Scenario
    {
        public override string Scene => "Dev_Range";
        ScenarioRunner _t;
        IEnumerator Strip(string name, int shots, int every, Action<int> act = null)
        {
            for (var k = 0; k < shots; k++) { act?.Invoke(k); for (var f = 0; f < every; f++) yield return null; _t.Shot($"{name}_{k:00}", null, 864, 540); }
        }
        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; GameSettings.Data.autoSprint = false; var p = ScriptedInput.Enter(out var h, new Vector3(-6, 0, 2), 0, new Loadout { primary = "longbow", secondary = "carbine" }); yield return new WaitForSeconds(1.5f);
            yield return Strip("quickscope", 16, 3, k => { h.Ads = k < 5; h.Fire = k == 3; }); yield return Strip("bolt", 12, 4); h.Rest(); yield return new WaitForSeconds(1f);
            h.Slot = 2; yield return new WaitForSeconds(1.2f); p.Teleport(new Vector3(0, 0, -20), 0); h.Move = Vector2.up; h.Sprint = true; yield return new WaitForSeconds(0.5f); yield return Strip("sprint", 12, 4); yield return Strip("slide", 16, 4, k => h.Crouch = k < 2); h.Rest();
            p.Teleport(new Vector3(11.4f, 0, 17), 0); h.Move = Vector2.up; h.Sprint = true; yield return new WaitForSeconds(0.36f); yield return Strip("vault", 12, 3, k => h.Jump = k < 2); h.Rest(); p.Teleport(new Vector3(18.2f, 0, 20.2f), 0); h.Move = Vector2.up; yield return Strip("mantle", 12, 4, k => h.Jump = k < 2); h.Rest();
            p.Teleport(new Vector3(-6, 0, 2), 0); yield return new WaitForSeconds(0.6f); h.Fire = true; yield return Strip("auto", 8, 2); h.Rest(); yield return new WaitForSeconds(0.5f); h.Reload = true; yield return Strip("reload", 16, 8); h.Rest(); yield return Strip("melee", 12, 3, k => h.Melee = k == 0); yield return new WaitForSeconds(0.5f);
            p.Teleport(new Vector3(-13, 0, 25.2f), 0); yield return new WaitForSeconds(0.3f); GameSettings.Data.autoSprint = true;
        }
    }
}
