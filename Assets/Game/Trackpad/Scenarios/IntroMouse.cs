using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hardscope
{
    /// <summary>The introduction and a stretch of the drill for somebody without a trackpad: a simulated mouse and keyboard, no hand on any pad. Checks that only the lessons a mouse has are taught.</summary>
    public class IntroMouse : Scenario
    {
        public override string Scene => "Practice_Range";
        Mouse _mouse; Keyboard _keys; bool _aim, _fire;
        void Keys(params Key[] down) => InputSystem.QueueStateEvent(_keys, new KeyboardState(down));
        /// <summary>One frame of a steady hand on a mouse: part of the way to the target, buttons as asked.</summary>
        void Send(Transform target, float share)
        {
            var delta = Vector2.zero; if (target && Local.View) { var off = HandDriver.Offset(target.position); delta = Vector2.ClampMagnitude(off * share, 9f) * (HudState.Zoom / (0.022f * GameSettings.Data.sensitivity)); }
            var s = new MouseState { delta = delta }; if (_aim) s = s.WithButton(MouseButton.Right); if (_fire) s = s.WithButton(MouseButton.Left); InputSystem.QueueStateEvent(_mouse, s);
        }
        static float Off(Transform t) => t && Local.View ? HandDriver.Offset(t.position).magnitude : 99;

        public override IEnumerator Run(ScenarioRunner t)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            HandDriver.FactorySettings(); TrackpadService.Instance.Connect(null); t.Expect(!Trackpad.Active, "no trackpad in this run"); _mouse = InputSystem.AddDevice<Mouse>(); _keys = InputSystem.AddDevice<Keyboard>(); var m = RangeMaster.Current; t.Expect(m && m.Player != null, "range has a player"); if (!m) yield break;
            yield return new WaitForSeconds(0.4f); m.Coach.Begin(); var seen = new List<Lesson>(); var limit = Time.time + 140; var clicked = 0f; var laneAt = 0f;
            while (m.Coach.Running && Time.time < limit)
            {
                var l = m.Coach.Current.Value; if (seen.Count == 0 || seen[^1] != l) { seen.Add(l); t.Log($"{m.Coach.Seconds,5:0.0} s  {l}"); _aim = _fire = false; clicked = Time.time; laneAt = Time.time; Keys(); if (l is Lesson.Look or Lesson.Fire) { yield return new WaitForSeconds(0.3f); t.Shot("mouse_" + l.ToString().ToLowerInvariant()); } }
                Transform target = m.Hud.Mark; var share = 0.14f; var click = false;
                switch (l)
                {
                    case Lesson.Aim: _aim = true; break;
                    case Lesson.Fire: target = m.Coach.gong.transform.GetChild(0); _aim = true; click = Off(target) < 0.35f && HudState.AdsProgress > 0.9f; break;
                    case Lesson.Track: target = m.Coach.mover.transform.GetChild(0); share = 0.3f; _aim = true; _fire = Off(target) < 1.1f && HudState.AdsProgress > 0.7f; break;
                    case Lesson.Quickscope: target = m.Coach.popup.IsAlive ? m.Coach.popup.chest : null; _aim = target && Off(target) < 4; click = target && Off(target) < 0.4f && HudState.AdsProgress > 0.8f; break;
                    case Lesson.SlideShot:
                        var since = Time.time - laneAt; if (since < 1f) Keys(Key.W); else if (since < 1.25f) Keys(Key.W, Key.C); else if (since < 1.35f) Keys(Key.W, Key.Space); else Keys(); target = m.Coach.last.IsAlive ? m.Coach.last.chest : null; _aim = target && since > 1.3f && Off(target) < 6; click = target && Off(target) < 0.4f && HudState.AdsProgress > 0.8f; break;
                }
                if (l != Lesson.Track) { if (click && Time.time - clicked > 1.3f) { _fire = true; clicked = Time.time; } else if (Time.time - clicked > 0.08f) _fire = false; }
                Send(target, share); yield return null;
            }
            _aim = _fire = false; Send(null, 0); Keys(); t.Expect(!m.Coach.Running, "the introduction can be finished with a mouse"); t.Expect(m.Coach.Seconds < 100, $"it takes {m.Coach.Seconds:0} s"); t.Expect(!seen.Contains(Lesson.Flick) && !seen.Contains(Lesson.Edge) && !seen.Contains(Lesson.Press) && !seen.Contains(Lesson.Choose), "no lesson that needs a pad"); t.Expect(seen.Contains(Lesson.Quickscope) && seen.Contains(Lesson.SlideShot), "but all the shooting");
            yield return new WaitForSeconds(0.5f); m.Drill.Begin(); var until = Time.time + 24; clicked = 0; while (Time.time < until) { RangeDummy up = null; foreach (var p in m.Drill.popups) if (p.IsAlive) up = p; var chest = up ? up.chest : null; _aim = chest && Off(chest) < 5; if (chest && Off(chest) < 0.4f && HudState.AdsProgress > 0.8f && Time.time - clicked > 1.3f) { _fire = true; clicked = Time.time; } else if (Time.time - clicked > 0.08f) _fire = false; Send(chest, 0.16f); yield return null; }
            t.Log($"drill with a mouse, {24} s: {m.Drill.Kills} kills, {m.Drill.Quickscopes} quickscopes, accuracy {m.Drill.Accuracy * 100:0}%"); t.Expect(m.Drill.Kills >= 5, "the drill works with a mouse"); m.Drill.Stop(); _aim = _fire = false; Send(null, 0); yield return null; InputSystem.RemoveDevice(_mouse); InputSystem.RemoveDevice(_keys);
        }
    }
}
