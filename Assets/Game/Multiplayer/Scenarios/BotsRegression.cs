using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// Everything the bots and multiplayer modules promise, in one editor session: coming and going through the menu, quitting mid-replay, every sight in a replay, the real player's match, killstreaks, the Gun Game ladder, every mode on both maps, navigation and aim numbers.
    /// -hsRun "ReviewMatch,BotsAim" runs a list of your own instead, from any module, which saves a Unity start for each.
    /// </summary>
    public class BotsRegression : Scenario
    {
        const string Everything = "ComeAndGo,QuitMidReplay,KillCamSights,PlayerInMatch,StreakShow,GunGameWalk,AllModes,BotsNav,BotsNavOutpost,BotsAim,BotsGarbage";
        public override IEnumerator Run(ScenarioRunner t)
        {
            foreach (var name in (ScenarioRunner.Arg("-hsRun") ?? Everything).Split(','))
            {
                var type = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } }).FirstOrDefault(x => x.Name == name.Trim() && typeof(Scenario).IsAssignableFrom(x) && !x.IsAbstract); if (type == null) { t.Fail("no scenario called " + name); continue; }
                var s = (Scenario)Activator.CreateInstance(type); var before = t.Failures; t.Log("===== " + type.Name); MatchBootstrap.Off = s.Config == null && s is not MatchSuite and not ComeAndGo; if (s.Config != null) GameSession.Config = s.Config;
                var scene = s.Config?.scene ?? s.Scene; if (scene != null && !Application.CanStreamedLevelBeLoaded(scene)) { t.Fail($"{type.Name} needs {scene}, which the finished game does not have: run it in the editor"); continue; }
                if (scene != null) { GameSession.Config.scene = scene; yield return SceneManager.LoadSceneAsync(scene); yield return null; }
                yield return s.Run(t); Time.timeScale = 1f; t.Log($"===== {type.Name}: {(t.Failures == before ? "all good" : t.Failures - before + " FAILURES")}");
            }
            MatchBootstrap.Off = false;
        }
    }
}
