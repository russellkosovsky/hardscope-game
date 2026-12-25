using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>Every interface scenario in one editor run, each from a clean start; one that throws does not stop the others.
    ///   python3 -I Tools/u.py play InterfaceSuite .swarm/suite --seconds 900 --timeout 3000 [-- -hsOnly Reach,EveryHand]</summary>
    public class InterfaceSuite : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        protected virtual Scenario[] Parts => new Scenario[] { new MenuTraps(), new Reach(), new EveryHand(), new ClassGear(), new ClassOwn(), new LoadingFlow(), new RangeFlow(), new HudCost(), new PointerFlow(), new ReportFlow(), new OverlayGallery(), new MenuGallery(), new TogetherGallery(), new TogetherOver(), new TogetherFlow(), new HudGallery(), new HudOnSand() };

        public override IEnumerator Run(ScenarioRunner t)
        {
            // The match modules leave a map alone while the session still holds its first, untouched config.
            var config = GameSession.Config; var online = Online.Current; var (check, calibrate, force, click) = (MenuHooks.TrackpadCheck, MenuHooks.TrackpadCalibrate, MenuHooks.TrackpadForce, Haptics.SystemClick); var summary = new List<string>(); var only = ScenarioRunner.Arg("-hsOnly", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in Parts)
            {
                var name = part.GetType().Name; if (only.Length > 0 && Array.IndexOf(only, name) < 0) continue; var before = t.Failures; t.Log($"---- {name}");
                foreach (var d in InputSystem.devices.Where(d => d.name.StartsWith("Test")).ToList()) InputSystem.RemoveDevice(d); // left behind by a part that broke off
                GameSession.Config = config; (MenuHooks.TrackpadCheck, MenuHooks.TrackpadCalibrate, MenuHooks.TrackpadForce, Haptics.SystemClick) = (check, calibrate, force, click); InputHints.Forced = null; Time.timeScale = 1; UiRoot.I.Board.Forced = false; MenuHost.I.CloseAll(); MenuHost.I.Page<MainMenu>().Forget(); MenuHost.I.Page<SettingsScreen>().Forget(); Local.Player = null; Local.View = null; Match.Current = null; Online.Current = online; HudState.Clear(); JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new SettingsData()), GameSettings.Data); GameSettings.Save();
                yield return SceneManager.LoadSceneAsync(part.Scene); yield return null; yield return null; yield return Guard(part.Run(t), t, name); summary.Add($"{name}: {(t.Failures == before ? "ok" : t.Failures - before + " failed")}");
            }
            foreach (var s in summary) t.Log("suite " + s);
        }
        static IEnumerator Guard(IEnumerator run, ScenarioRunner t, string name)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(run);
            while (stack.Count > 0)
            {
                object cur; try { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } cur = stack.Peek().Current; } catch (Exception e) { Debug.LogException(e); t.Fail($"{name} threw {e.Message}"); yield break; }
                if (cur is IEnumerator nested) stack.Push(nested); else yield return cur;
            }
        }
    }
}
