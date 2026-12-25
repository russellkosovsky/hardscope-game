using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardscope
{
    /// <summary>
    /// "Trackpad check": what the game sees of the hand, live. Opens from Settings, and with F8 in development builds. Reads the engine, changes nothing.
    /// </summary>
    public class PadCheck : MonoBehaviour
    {
        static PadCheck _open; Action _closed; PadArt _pad; TextMeshProUGUI _facts, _verdict; float _next; readonly Vector2[] _trail = new Vector2[48]; int _trailAt, _trailOf; bool _quiet;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Hook() { MenuHooks.TrackpadCheck = done => Open(done); if (Debug.isDebugBuild) DontDestroyOnLoad(new GameObject("PadCheckKey", typeof(PadCheckKey))); }

        /// <summary>overGame: a small see-through version that leaves the game playable.</summary>
        public static PadCheck Open(Action closed, bool overGame = false)
        {
            if (_open) _open.Close(); var c = PadUi.Canvas("TrackpadCheck", 80); _open = c.gameObject.AddComponent<PadCheck>(); _open._closed = closed; _open._quiet = overGame; _open.Build(c.transform); return _open;
        }
        public static bool Toggle() { if (_open) { _open.Close(); return false; } Open(null, true); return true; }
        void Close() { var done = _closed; _closed = null; if (_open == this) _open = null; Destroy(gameObject); done?.Invoke(); }

        void Build(Transform root)
        {
            var w = _quiet ? 520f : 1100f; var a = Aspect(); var box = PadUi.Rect(root, "Panel", _quiet ? new Vector2(1, 0.5f) : new Vector2(0.5f, 0.5f), _quiet ? new Vector2(-24, 0) : Vector2.zero, new Vector2(w, w / a + (_quiet ? 236 : 280)));
            if (!_quiet) { var shade = PadUi.Fill(PadUi.Rect(root, "Shade", Vector2.zero, Vector2.zero, Vector2.zero)).gameObject.AddComponent<PadArt>(); shade.raycastTarget = true; shade.Draw = (p, s) => p.Box(s * 0.5f, s + Vector2.one * 8, 0, PadPen.Fade(PadPen.Ink, 0.988f)); shade.transform.SetAsFirstSibling(); }
            var plate = PadUi.Fill(PadUi.Rect(box, "Plate", Vector2.zero, Vector2.zero, Vector2.zero)).gameObject.AddComponent<PadArt>(); plate.raycastTarget = false; if (_quiet) plate.Draw = (p, s) => p.Box(s * 0.5f, s, 6, PadPen.Fade(PadPen.Ink, 0.96f));
            var m = _quiet ? 16f : 0f; _pad = PadUi.Art(box, "Pad", new Vector2(0.5f, 1), new Vector2(0, -m), new Vector2(w - m * 2, (w - m * 2) / a), DrawPad);
            var top = -(w - m * 2) / a - m - 18; _verdict = PadUi.Text(box, "Verdict", new Vector2(0, 1), new Vector2(m, top), new Vector2(w - m * 2, 40), _quiet ? 20 : 30, PadPen.Paper); _facts = PadUi.Text(box, "Facts", new Vector2(0, 1), new Vector2(m, top - (_quiet ? 32 : 50)), new Vector2(w - m * 2, 200), _quiet ? 15 : 21, PadPen.Steel); _facts.lineSpacing = 8;
        }
        static float Aspect() { var s = TrackpadService.Instance; return s is { Source: not null } ? s.Aim.Width / s.Aim.Height : 1.6f; }

        void Update()
        {
            if (!_quiet && (Keyboard.current is { } k && (k.escapeKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) || Gamepad.current is { } g && g.buttonEast.wasPressedThisFrame)) { Close(); return; }
            _pad.Redraw(); if (Time.unscaledTime < _next) return; _next = Time.unscaledTime + 0.2f; Words();
        }

        void Words()
        {
            var s = TrackpadService.Instance; var r = s?.Reader;
            if (r == null) { _verdict.text = "No trackpad here"; _facts.text = "The game is using the mouse or a gamepad.\n" + (_quiet ? "" : "Esc closes"); return; }
            var a = s.Aim; var n = 0; foreach (var f in a.Fingers) if (f.Live) n++;
            _verdict.text = !s.Available ? "The trackpad is switched off in Settings, or gone" : !r.PadInUse ? "A mouse is in use. Touch the pad to come back" : a.FireHeld ? "Firing" : a.GlideRate > 0 ? "Edge glide" : a.CoastRate != 0 ? "Coasting" : a.AimHeld ? "Aiming" : n == 0 ? "Put a finger on the pad" : a.LookFingers > 0 ? "Looking" : "A thumb or a palm: ignored"; _verdict.color = a.FireHeld ? PadPen.Amber : PadPen.Paper;
            _facts.text = _quiet ? Numbers(s, r, a) : Plain(a);
        }
        /// <summary>For the player: what the drawing means.</summary>
        static string Plain(AimEngine a) => (a.HasPositions ? "White is a finger, gray a thumb, red a palm. Only fingers count." : "The game sees only the pointer here, not your fingers.") + "\n"
            + (a.Trigger.Healthy ? "The ring fills as you press. At the white mark a shot goes off." : "The game cannot feel how hard you press, so a shot goes off when the pad clicks.") + "\n" + (Haptics.Current is { Available: true } ? "The game can make the pad vibrate." : "The game cannot make the pad vibrate.") + "\nEsc closes";
        /// <summary>For whoever works on it.</summary>
        static string Numbers(TrackpadService s, PadReader r, AimEngine a)
        {
            var native = s.Source as NativePad; var i = native?.Status ?? default;
            return $"Source {Name(r.Backend)}     {r.TouchRate:0} touches a second     age when used {r.TouchAge * 1000:0.0} ms, worst {r.LongestAgeMs} ms\nPad {a.Width:0} x {a.Height:0} mm     finger {a.FingerSpeed:0} mm/s, {a.Gain(a.FingerSpeed):0.0} degrees per mm     system click {r.Stage}\n{Trigger(a.Trigger)}\n"
                + (native != null ? $"Mouse attached: {(i.MouseAttached > 0 ? "yes" : "no")}     rejected {i.FramesRejected}, dropped {i.FramesDropped}     vibration {(Haptics.Current is { Available: true } ? "ready" : "not available")}, Mac click {(s.ClickSilenced ? "off" : "on")}\n" : "Scripted hand\n") + "F8 closes";
        }
        static string Trigger(ForceTrigger f) => f.Healthy ? $"Trigger: force {f.Over:0} above rest, fires at {f.FirePoint:0}, lets go at {f.FireRelease:0}{(f.Squeeze ? $", aims at {f.AimPoint:0}" : "")}     the pad itself clicks near {f.ClickForce:0}{(f.Learned == 0 ? " (assumed)" : "")}" : "Trigger: the system's click (no usable force)";
        static string Name(TouchBackend b) => b switch { TouchBackend.Multitouch => "fingers (MultitouchSupport)", TouchBackend.NsTouch => "fingers (AppKit)", TouchBackend.Pointer => "pointer and scroll events", _ => "none" };

        void DrawPad(PadPen pen, Vector2 size)
        {
            var s = TrackpadService.Instance; if (s?.Reader == null) { pen.Box(size * 0.5f, size, 22, PadPen.Fade(PadPen.Glass, 0.6f), 2, PadPen.Faint); return; }
            var a = s.Aim; var u = size.x / a.Width; Vector2 On(Vector2 mm) => mm * u; pen.Box(size * 0.5f, size, 5 * u, PadPen.Glass, 0.35f * u, PadPen.Faint);
            var edge = a.K.EdgeZone * u; var line = PadPen.Fade(PadPen.Paper, 0.22f);
            if (a.HasPositions)
            {
                var hot = a.GlideRate > 0; foreach (var side in new[] { 0, 1 }) pen.Box(new Vector2(side == 0 ? edge * 0.5f : size.x - edge * 0.5f, size.y * 0.5f), new Vector2(edge * 0.8f, size.y * 0.9f), edge * 0.3f, PadPen.Fade(PadPen.Amber, a.EdgeGlide ? hot && (Leader(a).x > a.Width / 2) == (side == 1) ? 0.55f : 0.12f : 0.03f));
                var thumb = a.Height * a.K.ThumbZone * u; for (var x = edge * 1.6f; x < size.x - edge * 1.6f; x += 3 * u) pen.Line(new Vector2(x, thumb), new Vector2(x + 1.5f * u, thumb), 0.3f * u, line);
            }
            Finger lead = null; foreach (var f in a.Fingers) if (f.Looks && (lead == null || f.Speed * (f.Id == _trailOf ? 3 : 1) > lead.Speed * (lead.Id == _trailOf ? 3 : 1))) lead = f; if (lead != null) { if (lead.Id != _trailOf) { _trailOf = lead.Id; _trailAt = 0; } _trail[_trailAt++ % 48] = lead.Raw; for (var k = 1; k < Mathf.Min(47, _trailAt); k++) { var p = _trail[(_trailAt - k) % 48]; var q = _trail[(_trailAt - k - 1 + 48) % 48]; if ((p - q).magnitude < 25) pen.Line(On(p), On(q), 1.1f * u * (1 - k / 48f), PadPen.Fade(PadPen.Amber, 0.5f * (1 - k / 48f))); } } else _trailAt = 0;
            foreach (var f in a.Fingers)
            {
                if (!f.Live) continue; var c = f.Palm ? PadPen.Foe : f.Thumb ? PadPen.Faint : PadPen.Paper; var r = new Vector2(f.Major > 0 ? f.Major : 8, f.Minor > 0 ? f.Minor : 8) * 0.5f * u; pen.Oval(On(f.Raw), r, 0, PadPen.Fade(c, 0.85f)); pen.Disc(On(f.Raw), Mathf.Max(r.x, r.y) + 1.6f * u, Color.clear, 0.35f * u, PadPen.Fade(c, 0.6f));
                if (f.Speed > 10) pen.Line(On(f.Raw), On(f.Raw + f.Velocity * 0.05f), 0.5f * u, PadPen.Amber); var full = a.Trigger.FirePoint * 1.6f; var force = Mathf.Clamp01(f.Over / full); var ring = Mathf.Max(r.x, r.y) + 3.4f * u; if (f.Palm || !a.Trigger.Healthy) continue;
                // The force as a ring that fills up, with a notch where the trigger breaks.
                pen.Arc(On(f.Raw), ring, 1.1f * u, 0, 360, PadPen.Fade(PadPen.Paper, 0.12f)); if (force > 0.02f) pen.Arc(On(f.Raw), ring, 1.1f * u, 0, 360 * force, a.Stage > 0 && f.Over > a.Trigger.FireRelease ? PadPen.Amber : PadPen.Steel); pen.Arc(On(f.Raw), ring, 2.4f * u, 222, 228, PadPen.Fade(PadPen.Paper, 0.8f));
            }
            // Click stage: two lamps, lower right.
            for (var k = 1; k <= 2; k++) pen.Disc(new Vector2(size.x - edge * 1.4f - (2 - k) * 5 * u, 5 * u), 1.7f * u, a.Stage >= k ? PadPen.Amber : Color.clear, 0.3f * u, PadPen.Fade(PadPen.Paper, 0.5f));
        }
        static Vector2 Leader(AimEngine a) { var best = Vector2.zero; foreach (var f in a.Fingers) if (f.Looks && (f.Raw.x < a.K.EdgeZone || f.Raw.x > a.Width - a.K.EdgeZone)) best = f.Raw; return best; }
    }
}
