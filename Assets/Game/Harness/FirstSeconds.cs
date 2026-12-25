using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What the player sees in the first seconds after a map has loaded: pictures at 0.05, 0.3, 0.6, 1, 2, 3 and 5 seconds, taken the way the window shows them. Anything that pops in later is a fault. Run with --scene MP_Outpost.</summary>
    public class FirstSeconds : Scenario
    {
        public override MatchConfig Config => new() { scene = ScenarioRunner.Arg("-hsScene", "MP_Outpost"), mode = ScenarioRunner.Arg("-hsScene", "MP_Outpost").StartsWith("ZM") ? GameMode.Zombies : GameMode.TeamDeathmatch };
        public override IEnumerator Run(ScenarioRunner t)
        {
            var from = Time.time; Match.Current?.RequestSpawn(new Loadout()); var k = 0;
            foreach (var at in new[] { 0.05f, 0.3f, 0.6f, 1f, 2f, 3f, 5f })
            {
                while (Time.time - from < at) yield return null; yield return new WaitForEndOfFrame(); var sun = RenderSettings.sun;
                t.Log($"{at:0.00} s: view {(Local.View ? Local.View.name : "none")}, quality {QualitySettings.GetQualityLevel()}, sun {(sun ? sun.name + " " + sun.shadows + " strength " + sun.shadowStrength : "none")}, shadow distance {(UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset ? UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset.shadowDistance : -1)}"); t.Shot($"t{k}_a"); t.Shot($"t{k++}_b"); // without a window nothing is drawn between two pictures: a shows what the very first picture lacks, b what a window would show
            }
        }
    }
}
