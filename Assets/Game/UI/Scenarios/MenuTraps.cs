using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>Every trap the menus have fallen into once, with the real modules: leaving and restarting at bad moments, one Esc that two screens see, things left over from the last match.</summary>
    public class MenuTraps : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        Keyboard _k;
        IEnumerator Press(Key key) { InputSystem.QueueStateEvent(_k, new KeyboardState(key)); yield return null; yield return null; InputSystem.QueueStateEvent(_k, new KeyboardState()); yield return null; yield return null; }
        static MatchConfig Config(GameMode mode, int limit) => new() { mode = mode, scene = "MP_Drydock", friendlyBots = 3, enemyBots = 3, scoreLimit = limit, timeLimit = 600 };

        public override IEnumerator Run(ScenarioRunner t)
        {
            LoadingCard.Install(); InputHints.Forced = Device.Trackpad; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; _k = InputSystem.AddDevice<Keyboard>("TestKeys"); _k.MakeCurrent(); var h = MenuHost.I; h.Page<MainMenu>().Begin(); yield return MenuGallery.Wait(0.3f); if (h.Showing<IntroOffer>()) h.Back();

            // A Domination match left alive, then another mode: the flags are gone, the picker still opens.
            GameSession.Start(Config(GameMode.Domination, 200)); yield return MenuGallery.Loaded(); yield return t.Until(() => h.Showing<ClassPicker>(), 10, "class picker opens"); MenuGallery.Press(); yield return t.Until(() => Match.Current.Phase == MatchPhase.Playing, 12, "Domination starts"); yield return new WaitForSeconds(2); t.Expect(MenuHost.PlayerAlive, "the player is alive when they walk out"); GameEvents.RaiseMedal(Local.Actor, "headshot", "HEADSHOT", 50); yield return null; t.Expect(ScorePops.Earned.Count > 0, "a medal was earned");
            GameSession.ToMenu(); yield return MenuGallery.Loaded(); GameSession.Start(Config(GameMode.TeamDeathmatch, 75)); yield return MenuGallery.Loaded(); yield return t.Until(() => h.Showing<ClassPicker>(), 5, "the picker opens after a match that was left alive"); t.Expect(ScorePops.Earned.Count == 0, "the medals of the last match are forgotten");

            // Esc on the picker pauses for real, and comes back to the picker.
            yield return Press(Key.Escape); t.Expect(h.Showing<PauseMenu>() && Time.timeScale == 0, "Esc on the picker pauses the match"); var left = Match.Current.TimeLeft; yield return MenuGallery.Wait(1.5f); t.Expect(Mathf.Approximately(Match.Current.TimeLeft, left) && Match.Current.Phase == MatchPhase.Loading, "and the match waits"); yield return Press(Key.Escape); t.Expect(h.Showing<ClassPicker>() && Time.timeScale == 1, "Esc again returns to the picker, time runs"); MenuGallery.Press(); yield return t.Until(() => Match.Current.Phase == MatchPhase.Playing, 12, "the match starts after all"); yield return new WaitForSeconds(1);

            // The scoreboard follows its binding, whatever key that is.
            InputSystem.QueueStateEvent(_k, new KeyboardState(Key.Tab)); yield return null; yield return null; yield return null; t.Expect(UiRoot.I.Board.Open, "Tab shows the scoreboard"); InputSystem.QueueStateEvent(_k, new KeyboardState()); yield return new WaitForSeconds(0.4f); t.Expect(!UiRoot.I.Board.Open, "and letting go hides it");
            if (Bindings.Current != null) { bool? bound = null; Bindings.Current.StartRebind("scoreboard", false, ok => bound = ok); yield return null; yield return Press(Key.CapsLock); t.Expect(bound == true, $"scoreboard rebound to {Bindings.Current.KeyName("scoreboard", false)}"); InputSystem.QueueStateEvent(_k, new KeyboardState(Key.CapsLock)); yield return null; yield return null; yield return null; t.Expect(UiRoot.I.Board.Open, "the new key shows the scoreboard"); InputSystem.QueueStateEvent(_k, new KeyboardState()); Bindings.Current.ResetAll(); yield return new WaitForSeconds(0.4f); }

            // Pause in the slow motion of the last kill, then start again: the next match runs at full speed.
            Time.timeScale = 0.35f; yield return Press(Key.Escape); t.Expect(h.Showing<PauseMenu>() && Time.timeScale == 0, "paused during slow motion"); yield return Press(Key.Escape); t.Expect(Mathf.Approximately(Time.timeScale, 0.35f), "resuming returns to the slow motion"); yield return Press(Key.Escape); GameSession.Restart(); yield return MenuGallery.Loaded(); t.Expect(Time.timeScale == 1, $"a restart from the pause runs at full speed ({Time.timeScale})"); GameSession.ToMenu(); yield return MenuGallery.Loaded();

            // One Esc closes the check, not the page under it, whichever of the two sees the key first.
            foreach (var early in new[] { true, false })
            {
                Action done = null; MenuHooks.TrackpadCheck = d => done = d; h.Open<SettingsScreen>(); yield return MenuGallery.Wait(0.3f); var row = h.Top.Root.GetComponentsInChildren<MenuEntry>().First(e => e.name == "Trackpad check"); row.Focus(); yield return null; MenuGallery.Press(); yield return null; t.Expect(done != null && !h.Top.Root.gameObject.activeSelf, "the check opens and the page steps aside");
                void Early() { if (done != null && _k.escapeKey.wasPressedThisFrame) { var d = done; done = null; d(); } } if (early) InputSystem.onAfterUpdate += Early; InputSystem.QueueStateEvent(_k, new KeyboardState(Key.Escape)); yield return null; if (!early && done != null) { done(); done = null; } yield return null; InputSystem.QueueStateEvent(_k, new KeyboardState()); yield return null; yield return null; if (early) InputSystem.onAfterUpdate -= Early;
                t.Expect(done == null && h.Showing<SettingsScreen>() && h.Top.Root.gameObject.activeSelf, $"Esc closes only the check ({(early ? "check first" : "menu first")})"); var sel = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject; t.Expect(sel && sel.name == "Trackpad check", "and the focus is back on its row"); yield return Press(Key.Escape); t.Expect(h.Showing<MainMenu>(), "the next Esc leaves Settings");
            }

            // Zombies: a record is a record only when it is beaten.
            GameSettings.Data.zmBestRound = 4; Play.Zombies("ZM_Blackridge"); yield return MenuGallery.Loaded(); yield return t.Until(() => HudState.Round >= 1, 20, "Zombies starts"); t.Expect(ScorePops.Earned.Count == 0, "no medals carried into Zombies"); yield return null; HudState.Round = 4; t.Expect(!Ended(h).Contains("new best"), "equalling the record is not a new best"); h.CloseAll(); HudState.Round = 5; t.Expect(Ended(h).Contains("new best"), "beating it is"); h.CloseAll(); GameSession.ToMenu(); yield return MenuGallery.Loaded(); InputSystem.RemoveDevice(_k);
        }
        static string Ended(MenuHost h) => string.Join(" ", h.Open<EndScreen>().Root.GetComponentsInChildren<TextMeshProUGUI>().Select(x => x.text));
    }

    /// <summary>Main menu to the firing range, pause, and back.</summary>
    public class RangeFlow : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        public override IEnumerator Run(ScenarioRunner t)
        {
            LoadingCard.Install(); InputHints.Forced = Device.Trackpad; var h = MenuHost.I; yield return MenuGallery.Wait(0.3f); h.Page<MainMenu>().Begin(); yield return MenuGallery.Wait(0.5f); if (h.Showing<IntroOffer>()) h.Back(); yield return MenuGallery.Wait(0.5f); t.Expect(h.Top.Root.GetComponentsInChildren<MenuEntry>().Any(e => e.name == "Firing range"), "the main menu lists the firing range"); t.Shot("g2_menu"); t.Shot("g2_menu_1280", w: 1280, h: 800);
            Play.Range(); yield return MenuGallery.Loaded(); yield return new WaitForSeconds(3); t.Log($"match on the range: {(Match.Current == null ? "none" : Match.Current.ModeName)}, HUD {HudState.Visible}"); t.Shot("g3_range"); if (h.Top is ClassPicker) { t.Fail("the range asks for a class"); h.CloseAll(); } h.Open<PauseMenu>(); yield return MenuGallery.Wait(0.5f); t.Shot("g4_pause"); h.Back(); yield return new WaitForSeconds(0.3f); GameSession.ToMenu(); yield return MenuGallery.Loaded(); t.Expect(h.Showing<MainMenu>(), "back in the menu");
        }
    }
}
