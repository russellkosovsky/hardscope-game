using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>Everything about the secret in one start: levers and blast door, the whole way, everything wrong, the three small ones, and whether each thing can be reached and seen. -hsMap ZM_WhiteHouse; -hsParts ZmQuest,ZmSmallSecrets: only these; ZmFinale (the last fight alone) only when it is named.</summary>
    public class ZmQuestSuite : Scenario
    {
        public override IEnumerator Run(ScenarioRunner t)
        {
            var only = ScenarioRunner.Arg("-hsParts", ""); foreach (var s in new Scenario[] { new ZmLevers(), new ZmQuestPlaces(), new ZmQuest(), new ZmQuestWrong(), new ZmSmallSecrets(), new ZmFinale() })
            {
                if (only == "" ? s is ZmFinale : System.Array.IndexOf(only.Split(','), s.GetType().Name) < 0) continue;
                t.Log("=== " + s.GetType().Name); ZmSecret.Asleep = true; GameSession.Config = s.Config; Time.timeScale = 1f; yield return SceneManager.LoadSceneAsync(GameSession.Config.scene); yield return null; yield return s.Run(t);
            }
        }
    }
}
