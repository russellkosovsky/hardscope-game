using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// A player's way into a night by the pointer alone: title, Zombies, the card of the White House, Start, the loading card, standing in the Entrance Hall with a gun that shoots; pause, leave, the same night again, then Blackridge.
    /// Every picture is drawn at the size of the owner's screen, and the clock is the real one: how long each loading card stands, how long at most without a new picture or without its line moving.
    ///   python3 -I Tools/wayin.py [--profile beta1 | new] [--warm] [--maps ridge,house]      starts the finished game with an empty shader cache of its own, --warm: a second start, --maps: these nights in this order
    /// </summary>
    public class WayIn : Scenario
    {
        const string House = "ZM_WhiteHouse", Ridge = "ZM_Blackridge";
        ScenarioRunner _t; Mouse _m; Keyboard _k; Vector2 _at; int _shots, _pictures; float _lastPicture, _longest; MenuHost H => MenuHost.I; static float Now => Time.realtimeSinceStartup;

        /// <summary>-hsProfile file: starts with these saved settings, read the way the game reads a saved profile. The player's own are never touched.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Profile() { if (ScenarioRunner.Arg("-scenario") == nameof(WayIn) && ScenarioRunner.Arg("-hsProfile") is { } f) JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(GameSettings.From(File.ReadAllText(f))), GameSettings.Data); }

        // Without a window Unity takes the screen for 640 x 480 and no press outside of that reaches the interface: so the menus are that small while the hand is in them, in the shape of the owner's screen, and full size for a picture, behind the loading card and in the night.
        int _wide, _high, _small; void Small() => StandInScreen.Size(_small, Mathf.RoundToInt(_small * (float)_high / _wide)); void Full() => StandInScreen.Size(_wide, _high);
        void Look(string name) { File.WriteAllBytes(Path.Combine(_t.OutDir, name + ".jpg"), StandInScreen.Look(1728)); _t.Log("picture " + name); }
        IEnumerator Page(string name) { Full(); for (var i = 0; i < 4; i++) yield return null; Look(name); Small(); for (var i = 0; i < 3; i++) yield return null; }
        void Picture() { _longest = Mathf.Max(_longest, Now - _lastPicture); _lastPicture = Now; _pictures++; }
        static IEnumerator Wait(float s) { for (var end = Now + s; Now < end;) yield return null; }
        IEnumerator Until(Func<bool> done, float seconds, string what) { var from = Now; while (!done() && Now - from < seconds) yield return null; _t.Expect(done(), $"{what} ({Now - from:0.0} s)"); }

        // ---- the hand
        void Mouse(Vector2 at, bool down = false, Vector2 delta = default) { _at = at; var s = new MouseState { position = at, delta = delta }; InputSystem.QueueStateEvent(_m, down ? s.WithButton(MouseButton.Left) : s); }
        static Vector2 Middle(RectTransform r) { var c = new Vector3[4]; r.GetWorldCorners(c); return (c[0] + c[2]) / 2; }
        IEnumerator Click(RectTransform r, string what)
        {
            if (!r || !r.gameObject.activeInHierarchy) { _t.Fail("nothing to press: " + what); yield break; }
            var to = Middle(r); var from = _at; for (var i = 1; i <= 8; i++) { Mouse(Vector2.Lerp(from, to, i / 8f), false, (to - from) / 8f); yield return null; } yield return Wait(0.12f); Mouse(to, true); yield return Wait(0.07f); Mouse(to); yield return null; yield return null;
        }
        IEnumerator Key(Key k) { InputSystem.QueueStateEvent(_k, new KeyboardState(k)); yield return Wait(0.08f); InputSystem.QueueStateEvent(_k, new KeyboardState()); yield return null; yield return null; }
        RectTransform Named(string n) => H.Top == null ? null : MenuGallery.Find(H.Top, n);

        /// <summary>What a press meets anywhere on this thing: the thing itself, or something that lies over it.</summary>
        void Covered(RectTransform r, string what)
        {
            var c = new Vector3[4]; r.GetWorldCorners(c); var es = EventSystem.current; var hits = new List<RaycastResult>(); var mine = 0; var all = 0; var others = new HashSet<string>();
            for (var x = 1; x < 12; x++) for (var y = 1; y < 12; y++) { var p = new Vector2(Mathf.Lerp(c[0].x, c[2].x, x / 12f), Mathf.Lerp(c[0].y, c[2].y, y / 12f)); all++; hits.Clear(); es.RaycastAll(new PointerEventData(es) { position = p }, hits); var top = hits.Count > 0 ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) : null; if (top == r.gameObject) mine++; else others.Add(hits.Count == 0 ? "nothing" : hits[0].gameObject.name); }
            _t.Expect(mine == all, $"{what} takes a press on {mine} of {all} places{(others.Count > 0 ? ", else " + string.Join(", ", others) : "")}; it lies at {c[0].x:0},{c[0].y:0} to {c[2].x:0},{c[2].y:0} of {Screen.width} x {Screen.height}");
        }

        // ---- the loading card, by the real clock
        IEnumerator Follow(string what)
        {
            var click = Now; Full(); _pictures = 0; _longest = 0; _lastPicture = click; _t.Expect(LoadingCard.Up, what + ": the card is up in the moment of the press"); var last = -1f; var moved = click; var still = 0f; var stillAt = 0f; var line = new List<string>(); var shown = 0; var said = false; float loaded = 0; void Loaded(Scene s, LoadSceneMode m) => loaded = Now; SceneManager.sceneLoaded += Loaded;
            while (LoadingCard.Up && Now - click < 180)
            {
                var p = LoadingCard.Progress; if (Mathf.Abs(p - last) > 0.002f) { if (Now - moved > still) { still = Now - moved; stillAt = last; } moved = Now; if (line.Count == 0 || p - last > 0.02f) line.Add($"{Now - click:0.0}s {p:0.00}"); last = p; }
                if (shown == 0 && Now - click > 0.6f || shown == 1 && Now - click > 3f || shown == 2 && Now - click > 8f) { shown++; Look($"{what}_card{shown}"); }
                if (!said) foreach (var x in Resources.FindObjectsOfTypeAll<TMPro.TextMeshProUGUI>()) if (x.name == "Tip" && x.text.StartsWith("Preparing")) { said = true; line.Add($"{Now - click:0.0}s says \"{x.text}\""); }
                yield return null;
            }
            SceneManager.sceneLoaded -= Loaded; if (Now - moved > still) { still = Now - moved; stillAt = last; }
            _t.Log($"LOAD {what}: the card stood {Now - click:0.0} s (the map was in after {loaded - click:0.0} s), {_pictures} pictures meanwhile, at most {_longest:0.0} s without a new one; its line stood still for {still:0.0} s at most, at {stillAt:0.00}; {string.Join(", ", line)}"); _t.Expect(!LoadingCard.Up, what + ": the card goes away");
        }

        /// <summary>Really there: a living player with a gun, who shoots and looks round with the same hand.</summary>
        IEnumerator Stands(string what, string scene)
        {
            _t.Expect(SceneManager.GetActiveScene().name == scene, $"{what}: we are in {SceneManager.GetActiveScene().name}"); yield return Until(() => Match.Current is { Phase: MatchPhase.Playing } && Local.Actor && Local.Actor.IsAlive, 20, what + ": the night begins"); if (!Local.Actor) yield break; yield return Wait(0.3f); Look(what + "_first"); yield return Wait(2.2f); Look(what + "_stands"); var me = Local.Actor; var floor = MapMarker.Find(MarkerType.ZmPlayerSpawn).Min(s => Vector3.Distance(s.transform.position, me.transform.position));
            _t.Expect(floor < 1.5f, $"{what}: stands {floor:0.0} m from where one starts, at {me.transform.position:0.0}"); _t.Expect(HudState.Visible && !UiState.MenuOpen, what + ": HUD up, no page open"); var gun = Local.Player.CurrentWeapon; _t.Expect(gun, $"{what}: {(gun ? gun.displayName : "nothing")} in hand");
            // Presses until something goes off: the first press may still be in the moment the gun comes up.
            _shots = 0; for (var i = 0; i < 4 && _shots == 0; i++) { Mouse(_at, true); yield return Wait(0.12f); if (i == 0) Look(what + "_fires"); Mouse(_at); yield return Wait(0.35f); } _t.Expect(_shots > 0, $"{what}: a press fires ({_shots} shots)");
            var was = me.AimDirection; for (var i = 0; i < 30; i++) { Mouse(_at, false, new Vector2(12, 0)); yield return null; } Mouse(_at); yield return Wait(0.2f); _t.Expect(Vector3.Angle(was, me.AimDirection) > 5, $"{what}: the hand turns the view ({Vector3.Angle(was, me.AimDirection):0} degrees)");
        }

        IEnumerator Leave(string what)
        {
            yield return Key(UnityEngine.InputSystem.Key.Escape); yield return Wait(0.5f); _t.Expect(H.Showing<PauseMenu>() && Time.timeScale == 0, what + ": Esc pauses"); Small(); yield return Page(what + "_pause"); yield return Click(Named("Leave"), "Leave"); yield return Wait(0.3f); yield return Click(Named("Yes"), "Yes"); yield return Follow(what + "_home"); yield return Until(() => H.Showing<MainMenu>(), 5, what + ": back in the main menu"); Small(); yield return Wait(0.6f);
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; t.Expect(StandInScreen.On, "every picture is drawn (-hsScreen)"); if (!StandInScreen.On) yield break; StandInScreen.After += Picture; GameEvents.ShotFired += e => { if (e.Shooter == Local.Actor) _shots++; };
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputHints.Forced = Device.Trackpad; LoadingCard.Install(); foreach (var d in InputSystem.devices.Where(d => d is UnityEngine.InputSystem.Mouse or Keyboard).ToList()) InputSystem.DisableDevice(d); // nobody else's hand in this run
            _m = InputSystem.AddDevice<Mouse>("TestPointer"); _m.MakeCurrent(); _k = InputSystem.AddDevice<Keyboard>("TestKeys"); _k.MakeCurrent(); var size = ScenarioRunner.Arg("-hsScreen").Split('x'); (_wide, _high, _small) = (int.Parse(size[0]), int.Parse(size[1]), Mathf.Min(Screen.width, Screen.height * int.Parse(size[0]) / int.Parse(size[1]))); var s = GameSettings.Data;
            t.Log($"tier {QualitySettings.names[QualitySettings.GetQualityLevel()]}, screen {Screen.width} x {Screen.height}, HUD {s.hudScale:0.00}, best round on Blackridge {s.zmBestRound}, introduction {(s.trackpadIntroDone ? "done" : "not done")}, {s.classes.Count} classes; {Now:0.0} s after the start");
            yield return Until(() => H && H.Showing<MainMenu>(), 30, "the title"); yield return Wait(1.6f); Small(); yield return Page("1_title"); _t.Log($"the menus: canvas {H.Canvas.pixelRect.size:0}, laid out for {H.Canvas.renderingDisplaySize:0}"); _at = Middle(H.Top.Root); yield return Click(H.Top.Root, "the title"); yield return Wait(0.7f);
            if (H.Showing<IntroOffer>()) { t.Log("the offer of the first launch"); yield return Page("1_offer"); yield return Click(Named("Not now"), "Not now"); yield return Wait(0.6f); } t.Expect(H.Showing<MainMenu>(), "the main menu"); yield return Page("2_menu");
            foreach (var what in ScenarioRunner.Arg("-hsMaps", "house,house_again,ridge").Split(','))
            { var map = what.StartsWith("ridge") ? Ridge : House;
                yield return Click(Named("Zombies"), "Zombies"); yield return Wait(0.7f); t.Expect(H.Showing<ZombiesScreen>(), "the Zombies page"); yield return Page(what + "_page"); var page = H.Page<ZombiesScreen>(); var fresh = MenuGallery.Find(page, "New"); t.Log($"{what}: the page begins with {page.Chosen}; called new: {(fresh && fresh.gameObject.activeInHierarchy ? fresh.parent.name : "none")}"); t.Expect(page.Chosen == House, $"{what}: it opens on the White House, never played or played last"); var card = Named(map); t.Expect(card, "a card for " + map); if (!card) yield break; if (what != "ridge") { Covered(card, "the card"); Covered(Named("Start"), "Start"); }
                if (page.Chosen != map) { yield return Click(card, map); yield return Wait(0.3f); t.Expect(page.Chosen == map && H.Showing<ZombiesScreen>(), $"a press on the card chooses {map} and does not start it"); yield return Page(what + "_picked"); }
                // The first night by a second press on the card itself, the others by the button.
                yield return what == "house" ? Click(card, map + " again") : Click(Named("Start"), "Start"); yield return Follow(what); yield return Stands(what, map); if (what == "house") { yield return Until(() => ZombiesHere() > 0, 40, "the first of the dead are here"); yield return Wait(3); Look("house_dead"); } yield return Leave(what);
            }
            StandInScreen.After -= Picture; t.Log($"{Now:0} s after the start");
        }
        static int ZombiesHere() => Actor.All.Count(a => a.Team == Team.Undead && a.IsAlive);
    }
}
