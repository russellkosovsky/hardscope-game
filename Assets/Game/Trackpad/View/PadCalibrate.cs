using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardscope
{
    /// <summary>
    /// "Calibrate press", about fifteen seconds: rest the fingers, look around, fire five times the way you like to. From that come the resting force, the press point and the release point
    /// (and for Squeeze the aim point), shown on a live bar and tried on a target at once. Saves them as the Custom firmness.
    /// </summary>
    public class PadCalibrate : MonoBehaviour
    {
        public enum Phase { Rest, Look, Fire, Try }
        public Phase Now { get; private set; } public float FirePoint { get; private set; } public float ReleasePoint { get; private set; }
        static PadCalibrate _open; Action _closed; PadArt _art; TextMeshProUGUI _title, _line, _small; readonly CalibrationMaths _maths = new(); float _left, _flash, _time, _full = 160; int _hits; readonly List<(Vector2 at, float age)> _holes = new(); int _wasFirmness; bool _saved, _wasFiring; Vector2 _aimed; bool _inMenu;

        public static bool IsOpen => _open;
        public static void Open(Action closed) => Show(closed);
        public static PadCalibrate Show(Action closed)
        {
            if (_open) _open.Close(); var c = PadUi.Canvas("PressCalibration", 82); var me = _open = c.gameObject.AddComponent<PadCalibrate>(); me._closed = closed; me.Build(c.transform); return me;
        }
        void Close() { var done = _closed; _closed = null; if (_open == this) _open = null; if (!_saved) Apply(false); Destroy(gameObject); done?.Invoke(); }

        void Build(Transform root)
        {
            _inMenu = UiState.MenuOpen || Local.Player == null; _wasFirmness = GameSettings.Data.trackpadFirmness; var shade = PadUi.Fill(PadUi.Rect(root, "Shade", Vector2.zero, Vector2.zero, Vector2.zero)).gameObject.AddComponent<PadArt>(); shade.raycastTarget = true; shade.Draw = (p, s) => p.Box(s * 0.5f, s + Vector2.one * 8, 0, PadPen.Ink);
            var mid = new Vector2(0.5f, 0.5f); _title = PadUi.Text(root, "Title", mid, new Vector2(0, 330), new Vector2(1100, 60), 46, PadPen.Paper, TextAlignmentOptions.Center, FontStyles.Bold); PadUi.Heading(_title, 56); _line = PadUi.Text(root, "Line", mid, new Vector2(0, 268), new Vector2(1000, 70), 27, PadPen.Paper, TextAlignmentOptions.Center);
            _art = PadUi.Art(root, "Art", mid, new Vector2(0, -40), new Vector2(1100, 460), Draw); _small = PadUi.Text(root, "Small", mid, new Vector2(0, -330), new Vector2(1000, 60), 21, PadPen.Steel, TextAlignmentOptions.Center); Go(Phase.Rest);
        }

        void Go(Phase p)
        {
            Now = p; _left = p switch { Phase.Rest => 2.5f, Phase.Look => 4f, _ => 0 }; _flash = 1; if (p != Phase.Rest) { Trackpad.Haptic(HapticKind.Tick); Services.Audio.Play2D(Cues.UiConfirm, 0.7f); } if (p == Phase.Rest) _maths.Clear();
            (_title.text, _line.text) = p switch
            {
                Phase.Rest => ("Rest your fingers", "Put your fingers on the pad the way you hold them in a match. Do not press."),
                Phase.Look => ("Look around", "Move as if you were aiming. Still no pressing."),
                Phase.Fire => ("Fire five times", "Press the way you like to. Light or firm, slow or fast: this decides the trigger."),
                _ => ("Try it", GameSettings.Data.trackpadScheme == TrackpadScheme.Squeeze ? "Press lightly to raise the sights, deeper to fire. The first line aims, the second fires." : "Shoot the target. The bright line is where the trigger breaks, the faint one where it lets go.")
            };
            _small.text = p == Phase.Try ? "Enter keeps it    1 lighter    2 firmer    R starts over    Backspace goes back to how it was" : "Backspace cancels";
        }

        void Update()
        {
            var s = TrackpadService.Instance; var k = Keyboard.current; var dt = PadUi.Delta; _time += dt; _flash = Mathf.MoveTowards(_flash, 0, dt * 2.5f); _art.Redraw();
            if (k != null && (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) || s?.Reader == null || !_inMenu && UiState.MenuOpen || Gamepad.current is { } g && g.buttonEast.wasPressedThisFrame) { Close(); return; }
            var a = s.Aim; var top = _maths.Read(a.Fingers, dt);
            switch (Now)
            {
                case Phase.Rest: if (top != null) _left -= dt; else _maths.Clear(); if (_left <= 0) { _maths.EndRest(); Go(Phase.Look); } break;
                case Phase.Look: if (top != null) _left -= dt; if (_left <= 0) { _maths.EndLook(); Go(Phase.Fire); } break;
                case Phase.Fire: if (_maths.Presses != _hits) { _hits = _maths.Presses; _flash = 1; Trackpad.Haptic(HapticKind.UiClick); Services.Audio.Play2D(Cues.UiClick); } if (_maths.Presses >= 5) { _maths.Solve(); _hits = 0; Use(_maths.Fire, _maths.Release); Go(Phase.Try); } break;
                case Phase.Try:
                    var firing = a.Trigger.Stage >= (a.Trigger.Squeeze ? 2 : 1); if (firing && !_wasFiring) { _holes.Add((_aimed, 0)); if (_holes.Count > 12) _holes.RemoveAt(0); _hits++; Trackpad.Haptic(HapticKind.ShotHeavy); } _wasFiring = firing;
                    if (k == null) break; if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) { Apply(true); Close(); } else if (k.digit1Key.wasPressedThisFrame) Use(FirePoint * 0.87f, ReleasePoint * 0.87f); else if (k.digit2Key.wasPressedThisFrame) Use(FirePoint * 1.15f, ReleasePoint * 1.15f); else if (k.rKey.wasPressedThisFrame) { _hits = 0; _holes.Clear(); Go(Phase.Rest); } break;
            }
            if (top != null) { _aimed += top.Velocity * (dt * 0.9f); } _aimed = Vector2.ClampMagnitude(Vector2.Lerp(_aimed, Vector2.zero, dt * 0.6f), 120);
        }

        /// <summary>Takes effect at once, so the bar and the trigger under the finger are the real ones.</summary>
        void Use(float fire, float release)
        {
            FirePoint = Mathf.Clamp(fire, _maths.Least, 400); ReleasePoint = Mathf.Min(release, FirePoint * 0.8f); var t = TrackpadService.Instance.Aim.Trigger; t.Firmness = 4; t.CustomFire = FirePoint; t.CustomRelease = ReleasePoint; t.AimFirmness = 4; t.CustomAim = Mathf.Max(_maths.Least * 0.8f, FirePoint * 0.45f); t.CustomAimRelease = t.CustomAim * 0.55f; t.UsualRest = _maths.Rest; t.HandGives = Mathf.Max(_maths.Lightest, FirePoint * 1.1f); _full = Mathf.Max(_maths.Peak * 1.25f, FirePoint * 1.6f);
        }
        void Apply(bool keep)
        {
            var d = GameSettings.Data; if (keep) { d.trackpadFireForce = FirePoint; d.trackpadReleaseForce = ReleasePoint; var t = TrackpadService.Instance.Aim.Trigger; d.trackpadAimForce = t.CustomAim; d.trackpadAimReleaseForce = t.CustomAimRelease; d.trackpadRestForce = _maths.Rest; d.trackpadPressForce = Mathf.Max(_maths.Lightest, FirePoint * 1.1f); d.trackpadFirmness = 4; d.trackpadAimFirmness = 4; _saved = true; PadLog.Write($"calibrated: rest {_maths.Rest:0}, wander {_maths.Wander:0}, usual peak {_maths.Peak:0}, fires at {FirePoint:0}, lets go at {ReleasePoint:0}"); }
            else d.trackpadFirmness = _wasFirmness; GameSettings.Save();
        }

        void Draw(PadPen p, Vector2 s)
        {
            var a = TrackpadService.Instance?.Aim; if (a == null) return; const float barH = 46; var bar = new Vector2(s.x * 0.5f, 44); var w = s.x - 80; var x0 = bar.x - w / 2; float X(float force) => x0 + Mathf.Clamp01(force / _full) * w; var over = Mathf.Max(0, _maths.Now - _maths.Rest); if (Now is Phase.Try) over = a.Trigger.Over;
            p.Box(bar, new Vector2(w + 8, barH + 8), 8, PadPen.Glass, 1.5f, PadPen.Fade(PadPen.Paper, 0.4f)); var hot = false; if (over > 0.5f) { var x = X(over); hot = Now == Phase.Try && a.Trigger.Stage > 0; p.Box(new Vector2((x0 + x) / 2, bar.y), new Vector2(Mathf.Max(6, x - x0), barH), 5, hot ? PadPen.Amber : PadPen.Paper); }
            if (Now >= Phase.Fire) p.Box(new Vector2((x0 + X(_maths.Wander)) / 2, bar.y), new Vector2(Mathf.Max(2, X(_maths.Wander) - x0), barH), 3, PadPen.Fade(PadPen.Faint, 0.35f));
            if (Now == Phase.Try) { void Mark(float at, Color c, float wide) => p.Line(new Vector2(X(at), bar.y - 38), new Vector2(X(at), bar.y + 38), wide, c); Mark(a.Trigger.FireRelease, hot ? PadPen.Fade(PadPen.Ink, 0.6f) : PadPen.Fade(PadPen.Paper, 0.55f), 2); Mark(FirePoint, hot ? PadPen.Ink : PadPen.Amber, 4); if (a.Trigger.Squeeze) Mark(a.Trigger.AimPoint, PadPen.Paper, 4); foreach (var peak in _maths.Peaks) p.Disc(new Vector2(X(peak), bar.y + 46), 4, PadPen.Fade(PadPen.Steel, 0.8f)); }
            var mid = new Vector2(s.x * 0.5f, 290);
            switch (Now)
            {
                case Phase.Rest: case Phase.Look: { var total = Now == Phase.Rest ? 2.5f : 4f; var done = Mathf.Clamp01(1 - _left / total); var low = mid - new Vector2(0, 112); p.Box(low, new Vector2(560, 5), 2.5f, PadPen.Fade(PadPen.Paper, 0.2f)); if (done > 0.01f) p.Box(low - new Vector2(280 * (1 - done), 0), new Vector2(560 * done, 5), 2.5f, PadPen.Amber); PadLesson.Draw(p.At(mid - new Vector2(280, 86)), new Vector2(560, 172), Now == Phase.Rest ? Lesson.Aim : Lesson.Look, HandDevice.Pad, Now == Phase.Rest ? 1.2f : _time); break; }
                case Phase.Fire: for (var i = 0; i < 5; i++) { var c = mid + new Vector2((i - 2) * 92, 0); var done = i < _maths.Presses; p.Disc(c, 30 + (i == _maths.Presses - 1 ? 14 * _flash : 0), done ? PadPen.Amber : Color.clear, 3, done ? PadPen.Amber : PadPen.Fade(PadPen.Paper, 0.5f)); } break;
                case Phase.Try:
                    for (var i = 0; i < 5; i++) p.Disc(mid, 150 - i * 30, i % 2 == 0 ? PadPen.Paper : PadPen.Glass); p.Disc(mid, 12, PadPen.Amber); for (var i = 0; i < _holes.Count; i++) { p.Disc(mid + _holes[i].at, 9, PadPen.Ink, 2.5f, PadPen.Foe); }
                    var at = mid + _aimed; var gap = a.AimHeld ? 6 : 16; foreach (var d in PadPen.Cross) p.Line(at + d * gap, at + d * (gap + 16), 3.5f, a.Stage > 0 ? PadPen.Amber : PadPen.Foe); break;
            }
        }
    }

    /// <summary>The sums behind the calibration, apart from the screen so they can be tested: resting force, how far it wanders while aiming, and the peaks of real presses.</summary>
    public sealed class CalibrationMaths
    {
        public float Now { get; private set; } public float Rest { get; private set; } = ForceTrigger.DefaultRest; public float Wander { get; private set; } = 8; public float Fire { get; private set; } public float Release { get; private set; } public float Peak { get; private set; } = 100;
        /// <summary>The lightest of the five: what this hand gives without trying.</summary>
        public float Lightest { get; private set; }
        /// <summary>Nothing below this can be told from aiming.</summary>
        public float Least => Mathf.Max(ForceTrigger.LeastPoint, Wander * 1.35f + 4f);
        public readonly List<float> Peaks = new(); public int Presses => Peaks.Count; readonly List<float> _samples = new(2048); int _stage; float _top; bool _up, _falling; int _pointer = -1; readonly int[] _id = new int[16]; readonly float[] _steady = new float[16];

        /// <summary>
        /// Takes this frame's force from the right finger and returns that finger, or null with an empty pad. A parked thumb is often the heaviest contact of all, so weight alone does not choose:
        /// first the pointing finger counts, and once it is about pressing, whichever rises most above its own steady weight.
        /// </summary>
        public Finger Read(Finger[] fingers, float dt)
        {
            Finger pick = null; var most = float.MinValue;
            for (var i = 0; i < fingers.Length; i++)
            {
                var f = fingers[i]; if (!f.Live || f.Palm) continue; if (_stage < 2) { if (pick == null || f.Looks && (!pick.Looks || f.Travel > pick.Travel)) pick = f; continue; }
                if (_id[i] != f.Id || f.Age < 12) { _id[i] = f.Id; _steady[i] = f.Id == _pointer ? Rest : f.Pressure; } var over = f.Pressure - _steady[i]; if (over < Wander * 0.8f) _steady[i] = Mathf.Lerp(_steady[i], f.Pressure, dt / 0.4f); if (over > most) { most = over; pick = f; }
            }
            if (pick == null) return null; Now = _stage < 2 ? pick.Pressure : most + Rest; if (_stage < 2) { _pointer = pick.Id; if (_samples.Count < 2000) _samples.Add(pick.Pressure); } else Watch(most); return pick;
        }
        /// <summary>A press goes up past the wandering and comes back down by half.</summary>
        void Watch(float over)
        {
            var start = Mathf.Max(Wander * 1.15f + 3f, 9f); if (over < start * 0.8f) _falling = false; if (!_up) { if (over > start && !_falling) { _up = true; _top = over; } return; }
            _top = Mathf.Max(_top, over); if (over >= _top * 0.5f) return; _up = false; _falling = true; if (Peaks.Count < 5) Peaks.Add(_top);
        }
        public void Clear() { _samples.Clear(); Peaks.Clear(); _stage = 0; _up = _falling = false; _top = 0; _pointer = -1; Array.Clear(_id, 0, _id.Length); }
        float At(float share) { if (_samples.Count == 0) return 0; _samples.Sort(); return _samples[Mathf.Clamp((int)(_samples.Count * share), 0, _samples.Count - 1)]; }
        public void EndRest() { Rest = At(0.5f); _samples.Clear(); _stage = 1; }
        public void EndLook() { var mid = At(0.5f); Wander = Mathf.Clamp(At(0.985f) - mid, 3f, 60f); Rest = Mathf.Lerp(Rest, mid, 0.5f); _samples.Clear(); _stage = 2; }
        /// <summary>The trigger breaks a little over halfway up the lighter presses, never inside the wandering.</summary>
        public void Solve() { var p = new List<float>(Peaks); p.Sort(); Peak = p[p.Count / 2]; Lightest = p[0]; Fire = Mathf.Max(Least, Mathf.Min(Peak * 0.55f, p[0] * 0.75f)); Release = Mathf.Max(Wander * 0.7f, Fire * 0.55f); }
    }
}
