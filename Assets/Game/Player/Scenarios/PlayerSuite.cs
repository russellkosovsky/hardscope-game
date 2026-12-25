using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>Everything the player module promises, in one editor session: one place in the queue instead of five. The last two leave their synthetic hand on the pad.</summary>
    public class PlayerSuite : Scenario
    {
        public override string Scene => "Dev_Range";
        public override IEnumerator Run(ScenarioRunner t)
        {
            foreach (var s in new Scenario[] { new PlayerRegressions(), new PlayerChecks(), new SpecialChecks(), new GarbageHunt(), new ForgePlay(), new PadPlay() })
            {
                var name = s.GetType().Name; var before = t.Failures; yield return SceneManager.LoadSceneAsync(s.Scene); yield return null; var (frame, clock) = (Time.frameCount, Time.realtimeSinceStartup);
                yield return s.Run(t); t.Log($"---- {name}: {(t.Failures == before ? "clean" : t.Failures - before + " failures")}, {Time.frameCount - frame} frames in {Time.realtimeSinceStartup - clock:0} s");
            }
        }
    }
}
