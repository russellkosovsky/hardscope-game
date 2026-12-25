using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// Everything that tries to break a night of the White House, in one start: what once went wrong (ZmQuestBreaks), places where a boss cannot get at anybody (ZmBossReach), and the monkey (ZmMonkey).
    /// -hsMap ZM_WhiteHouse; -hsRun ZmQuestBreaks,ZmQuestSuite,ZmSuite: any zombies scenarios one after the other, so that whoever waits for a place in the queue waits only once. Their own arguments besides.
    /// </summary>
    public class ZmBreakSuite : Scenario
    {
        public override IEnumerator Run(ScenarioRunner t)
        {
            foreach (var name in ScenarioRunner.Arg("-hsRun", "ZmQuestBreaks,ZmBossReach,ZmMonkey").Split(','))
            {
                var type = GetType().Assembly.GetType("Hardscope." + name); if (type == null) { t.Fail("no scenario called " + name); continue; }
                var s = (Scenario)Activator.CreateInstance(type); t.Log("=== " + name); Time.timeScale = 1f; if (s.Config is { } night) { GameSession.Config = night; yield return SceneManager.LoadSceneAsync(night.scene); yield return null; } yield return s.Run(t);
            }
        }
    }
}
