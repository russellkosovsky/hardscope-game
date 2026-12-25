using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Hardscope
{
    /// <summary>Every menu page, in the real menu scene.  python3 -I Tools/u.py play MenuGallery .swarm/menu</summary>
    public class MenuGallery : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        public override IEnumerator Run(ScenarioRunner t)
        {
            InputHints.Forced = Device.Trackpad; GameSettings.Data.xp = 5200; GameSettings.Data.zmBestRound = 17; GameSettings.Data.zmBestScore = 31840; GameSettings.Data.zmSecrets.Add("ZM_WhiteHouse"); var h = MenuHost.I; yield return new WaitForSecondsRealtime(0.2f); yield return Wait(1.5f); t.Expect(h.Showing<MainMenu>(), "main menu opens with the scene"); t.Shot("01_title");
            h.Page<MainMenu>().Begin(); yield return Wait(0.8f); t.Expect(h.Showing<IntroOffer>() || !Play.CanLoad(MenuHooks.PracticeScene), "first launch offers the introduction before anything else"); if (!h.Showing<IntroOffer>()) h.Open<IntroOffer>(); yield return Wait(1f); t.Shot("02_intro"); h.Back(); yield return Wait(0.6f); Move(MoveDirection.Down); Move(MoveDirection.Down); yield return Wait(0.6f); t.Shot("03_main"); t.Shot("03_main_1280", w: 1280, h: 800); t.Shot("03_main_4k", w: 3456, h: 2234);
            h.Open<PlayScreen>(); yield return Wait(0.6f); t.Shot("04_play"); t.Shot("04_play_1280", w: 1280, h: 800); t.Shot("04_play_2560", w: 2560, h: 1440); h.Back(); h.Open<ZombiesScreen>(); yield return Wait(0.6f); t.Shot("05_zombies"); h.Back();
            h.Open<ClassEditor>(); yield return Wait(1.6f); t.Shot("06_class"); Move(MoveDirection.Down); yield return Wait(1f); t.Shot("06b_secondary"); Classes.Select(0); h.Back(); h.Open<ClassEditor>(); yield return Wait(1.2f); t.Shot("06c_1440", w: 1440, h: 900); for (var i = 0; i < 3; i++) Move(MoveDirection.Down); yield return Wait(0.6f); t.Shot("06d_perk"); h.Back();
            var calibrated = 0; Haptics.SystemClick ??= new PretendClick(); MenuHooks.TrackpadForce = () => new Vector2(0.31f, 0.45f); MenuHooks.TrackpadCalibrate = done => { calibrated++; GameSettings.Data.trackpadFirmness = 4; GameSettings.Data.trackpadFireForce = 1; done(); }; GameSettings.Data.trackpadFireForce = 0; GameSettings.Data.trackpadFirmness = 2; h.Open<SettingsScreen>(); yield return Wait(1.7f); t.Expect(h.Top.Root.GetComponentsInChildren<Shape>().Count(x => x.name == "Picked" && x.enabled) == 1, "exactly one scheme card is marked"); t.Shot("07_trackpad");
            foreach (var x in h.Top.Root.GetComponentsInChildren<Tap>()) if (x.name == "Custom") { x.Click(); break; } yield return Wait(0.3f); t.Expect(calibrated == 1 && GameSettings.Data.trackpadFirmness == 4, "Custom without a calibration opens it, and the page comes back"); t.Expect(h.Showing<SettingsScreen>() && h.Top.Root.gameObject.activeSelf, "settings page is back"); t.Shot("07b_custom"); GameSettings.Data.trackpadScheme = TrackpadScheme.Squeeze; h.Page<SettingsScreen>().Go("Trackpad", true); h.Page<SettingsScreen>().ScrollTo(330); yield return Wait(0.4f); t.Shot("07c_squeeze"); t.Shot("07c_squeeze_1280", w: 1280, h: 800); t.Shot("07c_squeeze_3456", w: 3456, h: 2234); InputHints.Forced = Device.Mouse; yield return Wait(0.4f); h.Page<SettingsScreen>().ScrollTo(330); yield return Wait(0.3f); t.Shot("07d_mouse"); t.Expect(!h.Top.Root.GetComponentsInChildren<Transform>().First(x => x.name == "Trigger click").GetComponent<CanvasGroup>().interactable, "the feel group is out of reach on a mouse"); InputHints.Forced = Device.Trackpad; yield return Wait(0.3f); GameSettings.Data.trackpadScheme = TrackpadScheme.TwoFinger; t.Shot("07_trackpad_1280", w: 1280, h: 800); foreach (var p in new[] { "Mouse", "Gamepad", "Keys", "Game", "Picture", "Sound" }) { h.Page<SettingsScreen>().Go(p); yield return Wait(0.4f); t.Shot("08_" + p.ToLowerInvariant()); } h.Back(); h.Open<CreditsScreen>(); yield return Wait(0.6f); t.Shot("09_credits"); h.Back(); t.Expect(h.Showing<MainMenu>(), "Back returns to the main menu");
        }
        public class PretendClick : ISystemClick { public bool Supported => true; public bool Silenced { get; private set; } public void Want(bool silent) => Silenced = silent; }
        /// <summary>A part of a page by the name of its object.</summary>
        public static RectTransform Find(MenuScreen s, string name) => s.Root.GetComponentsInChildren<RectTransform>().FirstOrDefault(r => r.name == name);
        /// <summary>Until the loading card is gone. Without the card the next scene is there two frames after it was asked for.</summary>
        public static IEnumerator Loaded() { yield return null; yield return null; while (LoadingCard.Up) yield return null; yield return null; }
        public static IEnumerator Wait(float s) { for (var f = 0f; f < s; f += UiTime.Delta) yield return null; }
        public static void Move(MoveDirection d) { var es = EventSystem.current; var go = es.currentSelectedGameObject; if (go) ExecuteEvents.Execute(go, new AxisEventData(es) { moveDir = d, moveVector = d == MoveDirection.Down ? Vector2.down : d == MoveDirection.Up ? Vector2.up : d == MoveDirection.Left ? Vector2.left : Vector2.right }, ExecuteEvents.moveHandler); }
        public static void Press() { var es = EventSystem.current; if (es.currentSelectedGameObject) ExecuteEvents.Execute(es.currentSelectedGameObject, new BaseEventData(es), ExecuteEvents.submitHandler); }
    }

    /// <summary>The pages that open over a match, with a pretend one.</summary>
    public class OverlayGallery : Scenario
    {
        public override string Scene => Stand.Scene;
        public override IEnumerator Run(ScenarioRunner t)
        {
            var g = new FakeGame(Stand.Cam()); var h = MenuHost.I; Classes.Select(0); EndScreen.Watch(); foreach (var (id, n) in new[] { ("quickscope", "Quickscope"), ("quickscope", "Quickscope"), ("headshot", "Headshot"), ("multi3", "Triple kill"), ("noscope", "No-Scope"), ("wallbang", "Wallbang"), ("streak5", "Hot streak"), ("collateral", "Collateral"), ("firstblood", "First blood") }) GameEvents.RaiseMedal(g.Actor, id, n, 50);
            g.Phase = MatchPhase.Loading; g.TimeLeft = 18; HudState.Alive = false; yield return MenuGallery.Wait(0.8f); t.Expect(h.Showing<ClassPicker>(), "class picker opens before the match"); t.Expect(UiState.MenuOpen, "player input is blocked"); t.Shot("10_class_pick"); MenuGallery.Move(MoveDirection.Right); MenuGallery.Press(); yield return MenuGallery.Wait(0.3f); t.Expect(g.Spawned != null && g.Spawned.primary == Classes.Get(1).primary, "pressing a class deploys it"); g.Phase = MatchPhase.Playing; HudState.Alive = true; yield return MenuGallery.Wait(0.3f); t.Expect(h.Top == null && !UiState.MenuOpen, "picker closes");
            UiRoot.I.Board.Forced = true; yield return MenuGallery.Wait(0.4f); t.Shot("11_scoreboard"); g.Mode = GameMode.Domination; yield return MenuGallery.Wait(0.4f); t.Shot("11b_domination"); g.Mode = GameMode.TeamDeathmatch; UiRoot.I.Board.Forced = false; yield return MenuGallery.Wait(0.3f);
            h.Open<PauseMenu>(); h.Pause(true); yield return MenuGallery.Wait(0.5f); t.Expect(Time.timeScale == 0, "pause stops time"); t.Shot("12_pause"); h.Back(); t.Expect(Time.timeScale > 0 && h.Top == null, "resume restarts time");
            GameSettings.Data.xp += 2350; g.Phase = MatchPhase.Ended; yield return MenuGallery.Wait(2.6f); t.Expect(h.Showing<EndScreen>(), "end screen opens"); t.Shot("13_victory"); t.Shot("13_victory_1280", w: 1280, h: 800); g.Phase = MatchPhase.Playing; h.CloseAll(); g.ResultTitle = "DEFEAT"; g.Phase = MatchPhase.Ended; yield return MenuGallery.Wait(2f); t.Shot("13b_defeat");
            h.CloseAll(); GameSession.Config = new MatchConfig { mode = GameMode.Zombies, scene = "ZM_Blackridge" }; g.Mode = GameMode.Zombies; HudState.Zombies = true; HudState.Round = 9; g.ResultTitle = "YOU SURVIVED 9 ROUNDS"; GameSettings.Data.zmBestRound = 9; g.Actors.RemoveRange(1, 11); yield return MenuGallery.Wait(2.6f); t.Shot("14_game_over"); HudState.Clear();
        }
    }
}
