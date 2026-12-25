using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Starts the game, waits until the menu has every GPU program ready and quits. Tools/warmup.py uses it, once per quality tier, to see which shader texts the engine hands to Metal.</summary>
    public class WarmupOnly : Scenario
    {
        public override IEnumerator Run(ScenarioRunner t)
        {
            var end = Time.realtimeSinceStartup + 240; while (!ShaderWarmup.Ready && Time.realtimeSinceStartup < end) yield return null; t.Expect(ShaderWarmup.Ready, $"every program ready after {Time.realtimeSinceStartup:0.0} s on {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
        }
    }
}
