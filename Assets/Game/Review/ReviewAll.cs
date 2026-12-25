using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>All review regressions in one launch of Unity.</summary>
    public class ReviewAll : Scenario
    {
        public override string Scene => ReviewRange.Ground;
        public override IEnumerator Run(ScenarioRunner t)
        {
            t.Log("---- range"); yield return new ReviewRange().Run(t);
            // What the flamethrower leaves behind is one of the findings: it must not spoil the parts that follow.
            typeof(SpecialFire).GetMethod("Reset", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            t.Log("---- throws"); yield return Load(() => SceneManager.LoadScene(ReviewRange.Ground)); yield return new ReviewThrows().Run(t);
            t.Log("---- match"); yield return Go(new ReviewMatch(), t); t.Log("---- deaths"); yield return Go(new ReviewDeaths(), t); t.Log("---- zombies"); yield return Go(new ReviewZombies(), t);
            t.Log("---- menu"); yield return Load(GameSession.ToMenu); yield return new ReviewMenu().Run(t);
            t.Log("---- reuse"); yield return Go(new ReviewReuse(), t);   // last: it ends by quitting the game's services
            t.Log("---- log"); var said = Lines("Only custom filters can be played"); t.Expect(said == 0, $"no sound source is started without a sound ({said} warnings in the log)");
        }
        /// <summary>How often Unity itself complained in this run's log, which no scenario would notice. -1 = no log.</summary>
        static int Lines(string about)
        {
            var path = Application.consoleLogPath; if (string.IsNullOrEmpty(path) || !File.Exists(path)) return -1; using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite); using var read = new StreamReader(file);
            var n = 0; while (read.ReadLine() is { } line) if (line.Contains(about)) n++; return n;
        }
        static IEnumerator Go(Scenario s, ScenarioRunner t) { yield return Load(() => GameSession.Start(s.Config)); yield return s.Run(t); }
        /// <summary>Until the new scene is there, whether it comes at once or behind the loading picture.</summary>
        public static IEnumerator Load(Action go) { var there = false; void On(Scene s, LoadSceneMode m) => there = true; SceneManager.sceneLoaded += On; go(); while (!there) yield return null; SceneManager.sceneLoaded -= On; yield return null; yield return null; }
    }
}
