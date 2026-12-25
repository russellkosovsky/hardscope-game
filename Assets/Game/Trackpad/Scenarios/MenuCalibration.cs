using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hardscope
{
    /// <summary>Main menu, Settings, Trackpad, "Calibrate": the real page opens the real calibration, the scripted hand goes through it, and the page comes back with the result.</summary>
    public class MenuCalibration : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        static GameObject Entry(string text) => Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude).Where(x => x.isActiveAndEnabled && x.text == text).Select(x => ExecuteEvents.GetEventHandler<ISubmitHandler>(x.gameObject)).LastOrDefault(x => x);
        static bool Press(string text) { var e = Entry(text); if (!e) return false; ExecuteEvents.Execute(e, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler); return true; }
        static IEnumerator W(float s) { yield return new WaitForSecondsRealtime(0); yield return new WaitForSeconds(s); }

        public override IEnumerator Run(ScenarioRunner t)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            HandDriver.FactorySettings(); var data = GameSettings.Data; data.trackpadIntroDone = true; var keys = InputSystem.AddDevice<Keyboard>(); IEnumerator Tap(Key k) { InputSystem.QueueStateEvent(keys, new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return W(0.4f); }
            var d = HandDriver.Attach(61); yield return W(0.8f); t.Expect(MenuHooks.TrackpadCalibrate != null && MenuHooks.TrackpadForce != null, "hooks are there for a pad with force"); yield return Tap(Key.Enter); yield return W(0.6f); if (!Entry("Settings")) yield return Tap(Key.Enter); t.Expect(Press("Settings"), "Settings opens"); yield return W(0.8f); t.Expect(Entry("Calibrate"), "the Trackpad page has the Calibrate row"); if (!Entry("Calibrate")) { t.Shot("menu_problem"); yield break; }
            var h = d.Hand; var a = h.Land(new Vector2(78, 55)); yield return W(0.5f); h.Press(a, 20); yield return W(0.3f); var bar = MenuHooks.TrackpadForce(); t.Expect(bar.x > 0.08f && bar.y > bar.x, $"live bar follows the finger ({bar.x:0.00}, fires at {bar.y:0.00})"); t.Shot("menu_trackpad"); h.Release(); yield return W(0.3f);
            Press("Calibrate"); yield return W(0.4f); t.Expect(PadCalibrate.IsOpen, "the row opens the calibration"); h.Land(new Vector2(100, 58)); yield return W(3f); var t0 = h.Now; h.Script = x => h.Place(a, new Vector2(78 + 16 * Mathf.Sin((float)(x - t0) * 3), 55)); yield return W(4.3f); h.Script = null; for (var i = 0; i < 6; i++) { h.Press(a, 95); yield return W(0.18f); h.Release(); yield return W(0.35f); }
            h.Press(a, 95); yield return W(0.2f); t.Shot("menu_calibrate"); h.Release(); yield return W(0.3f); yield return Tap(Key.Enter); t.Expect(!PadCalibrate.IsOpen, "Enter keeps it and closes"); yield return W(0.4f); t.Expect(Entry("Calibrate"), "the page is back"); t.Expect(data.trackpadFirmness == 4 && data.trackpadFireForce is > 30 and < 80, $"firmness is Custom, fires at {data.trackpadFireForce:0}, lets go at {data.trackpadReleaseForce:0}, lightest press {data.trackpadPressForce:0}"); t.Shot("menu_after"); h.LiftAll(); InputSystem.RemoveDevice(keys); yield return null;
        }
    }
}
