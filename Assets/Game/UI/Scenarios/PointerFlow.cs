using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hardscope
{
    /// <summary>The menus by pointer alone, through the real input path: point, press, scroll.</summary>
    public class PointerFlow : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        Mouse _m; Vector2 _at;
        IEnumerator Point(RectTransform r, float x = 0.5f, float y = 0.5f) { var c = new Vector3[4]; r.GetWorldCorners(c); _at = Vector2.Lerp(Vector2.Lerp(c[0], c[3], x), Vector2.Lerp(c[1], c[2], x), y); InputSystem.QueueStateEvent(_m, new MouseState { position = _at, delta = new Vector2(3, 0) }); yield return null; yield return null; }
        IEnumerator Click(RectTransform r, float x = 0.5f, float y = 0.5f) { yield return Point(r, x, y); InputSystem.QueueStateEvent(_m, new MouseState { position = _at }.WithButton(MouseButton.Left)); yield return null; yield return null; InputSystem.QueueStateEvent(_m, new MouseState { position = _at }); yield return null; yield return null; }
        public override IEnumerator Run(ScenarioRunner t)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; InputHints.Forced = Device.Trackpad; _m = InputSystem.AddDevice<Mouse>("TestPointer"); _m.MakeCurrent(); var h = MenuHost.I; h.Page<MainMenu>().Begin(); yield return MenuGallery.Wait(0.5f); if (h.Showing<IntroOffer>()) { h.Back(); yield return MenuGallery.Wait(0.3f); }
            yield return Point(MenuGallery.Find(h.Top, "Settings")); t.Expect(MenuGallery.Find(h.Top, "Settings").GetComponent<MenuEntry>().HasFocus, "pointing gives focus"); yield return Click(MenuGallery.Find(h.Top, "Settings")); yield return MenuGallery.Wait(0.4f); t.Expect(h.Showing<SettingsScreen>(), "a press opens the page"); if (!h.Showing<SettingsScreen>()) yield break;
            GameSettings.Data.trackpadScheme = TrackpadScheme.TwoFinger; yield return Click(MenuGallery.Find(h.Top, "Squeeze")); t.Expect(GameSettings.Data.trackpadScheme == TrackpadScheme.Squeeze, "a scheme card is chosen by one press"); GameSettings.Data.trackpadScheme = TrackpadScheme.TwoFinger;
            h.Top.Root.GetComponentInChildren<ScrollList>().Reveal(MenuGallery.Find(h.Top, "Speed")); yield return MenuGallery.Wait(0.6f); var bar = MenuGallery.Find(h.Top, "Speed").GetComponentsInChildren<RectTransform>().First(r => r.name == "Bar"); yield return Click(bar, 0.75f); t.Expect(GameSettings.Data.trackpadSpeed is > 1.8f and < 2.1f, $"pressing a scale at three quarters sets it there ({GameSettings.Data.trackpadSpeed:0.00})"); yield return Click(MenuGallery.Find(h.Top, "Speed").GetComponentsInChildren<RectTransform>().First(r => r.name == "−")); t.Expect(GameSettings.Data.trackpadSpeed < 1.95f, "the minus button steps down"); GameSettings.Data.trackpadSpeed = 1;
            var list = h.Top.Root.GetComponentInChildren<ScrollList>(); yield return Point((RectTransform)list.transform); for (var i = 0; i < 12; i++) { InputSystem.QueueStateEvent(_m, new MouseState { position = _at, scroll = new Vector2(0, -2.3f) }); yield return null; } InputSystem.QueueStateEvent(_m, new MouseState { position = _at }); yield return MenuGallery.Wait(0.3f); var y = list.Content.anchoredPosition.y; t.Expect(y > 120, $"two-finger scroll moves the list ({y:0} units for 12 small steps)"); t.Shot("scrolled");
            for (var i = 0; i < 80; i++) { InputSystem.QueueStateEvent(_m, new MouseState { position = _at, scroll = new Vector2(0, -6.5f) }); yield return null; } InputSystem.QueueStateEvent(_m, new MouseState { position = _at }); yield return MenuGallery.Wait(0.6f); var end = list.Content.anchoredPosition.y; var max = list.Content.rect.height - ((RectTransform)list.transform).rect.height; t.Expect(Mathf.Abs(end - max) < 2, $"and settles exactly at the end ({end:0} of {max:0})"); yield return Click(MenuGallery.Find(h.Top, "Back")); yield return MenuGallery.Wait(0.3f); t.Expect(h.Showing<MainMenu>(), "Back by pointer"); GameSettings.Save(); InputSystem.RemoveDevice(_m);
        }
    }
}
