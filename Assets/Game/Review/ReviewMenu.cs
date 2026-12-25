using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hardscope
{
    /// <summary>Regressions found by reading the menus.</summary>
    public class ReviewMenu : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        /// <summary>Devices made by a test are read although no window has the focus.</summary>
        public static void Listen()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        }
        public override IEnumerator Run(ScenarioRunner t)
        {
            Listen(); InputHints.Forced = Device.Trackpad; /* settings show the pad only to a hand that uses one */ var keys = InputSystem.AddDevice<Keyboard>(); keys.MakeCurrent(); GameSettings.Data.trackpadIntroDone = true;
            IEnumerator Tap(Key k) { InputSystem.QueueStateEvent(keys, new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return null; yield return null; }
            yield return new WaitForSecondsRealtime(0.5f); var h = MenuHost.I; h.Page<MainMenu>().Begin(); yield return null; h.Open<SettingsScreen>(); yield return null; yield return null;

            // Esc belongs to the page that is open on top, not to the one that waits behind it.
            var row = Object.FindObjectsByType<MenuEntry>(FindObjectsInactive.Exclude).FirstOrDefault(m => m.name == "Trackpad check"); t.Expect(row && row.Click != null, "Settings offers the trackpad check"); if (row && row.Click != null)
            {
                row.Click(); yield return null; yield return null; t.Expect(Object.FindAnyObjectByType<PadCheck>(), "it opens"); yield return Tap(Key.Escape);
                t.Expect(!Object.FindAnyObjectByType<PadCheck>() && h.Showing<SettingsScreen>() && h.Page<SettingsScreen>().Root.gameObject.activeSelf && !h.Page<MainMenu>().Root.gameObject.activeSelf, $"Esc closes the check and leaves Settings open (showing {h.Top?.GetType().Name})");
            }
            yield return Tap(Key.Escape); t.Expect(h.Showing<MainMenu>() && !h.Page<SettingsScreen>().Root.gameObject.activeSelf, $"the next Esc goes back to the main menu (showing {h.Top?.GetType().Name})"); InputSystem.RemoveDevice(keys); InputHints.Forced = null;
        }
    }
}
