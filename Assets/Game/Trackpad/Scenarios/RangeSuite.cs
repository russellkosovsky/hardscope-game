using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Everything the range can prove, in one run: the drawings, the quickscope figures, the introduction from start to finish and the drill. After "--" on the command line, -hsOnly Wall,Pictures runs only the parts with these words in their names.</summary>
    public class RangeSuite : Scenario
    {
        public override string Scene => "Practice_Range";
        public override IEnumerator Run(ScenarioRunner t)
        {
            var only = ScenarioRunner.Arg("-hsOnly", "").Split(','); bool Wanted(string part) => System.Array.Exists(only, part.Contains);
            foreach (var s in new Scenario[] { new TriggerTrials(), new WallTrials(), new RangeMeasure(), new IntroMouse(), new IntroPlaythrough(), new DrillRun(), new PadPictures() }) { if (!Wanted(s.GetType().Name)) continue; t.Log("---- " + s.GetType().Name); yield return s.Run(t); foreach (var d in Object.FindObjectsByType<HandDriver>(FindObjectsInactive.Exclude)) Object.Destroy(d.gameObject); yield return null; }
            if (Wanted("MenuCalibration")) { yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(GameSession.MenuScene); yield return new WaitForSeconds(0.5f); t.Log("---- MenuCalibration"); yield return new MenuCalibration().Run(t); }
            t.Log("summary line of the last run on the range: " + (TrackpadService.Instance.LastSummary ?? "none"));
        }
    }
}
