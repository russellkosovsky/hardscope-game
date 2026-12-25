using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The instrument at the gun rack: the last two seconds of the finger's force as a moving line, with the press and release points of the gun in hand drawn across it, every shot marked,
    /// and below it what the pad was told to play. Shown near the gun rack while nothing else is going on, and only on a pad that measures force.
    /// </summary>
    public class TriggerGauge : MonoBehaviour
    {
        const float W = 620, H = 372, Span = 2f, Left = 112; const int Samples = 256;
        readonly float[] _force = new float[Samples], _when = new float[Samples]; int _n; readonly List<(float at, float force)> _shots = new(); readonly List<(float at, HapticKind kind, float strength)> _notes = new(); readonly List<(float at, float strength, float seconds)> _shakes = new();
        CanvasGroup _fade; PadArt _art; TextMeshProUGUI _title, _line, _played, _points, _yours, _broke; WeaponDef _shown; float _next; HapticsEcho _echo; string _last = ""; float _shownPoint; bool _let = true;
        /// <summary>For scenarios.</summary>
        public bool Showing => _fade.alpha > 0.5f;

        void Awake()
        {
            var c = PadUi.Canvas("TriggerGauge", 29, transform); var card = PadUi.Rect(c.transform, "Card", new Vector2(0, 0), new Vector2(44, 150), new Vector2(W, H)); _fade = card.gameObject.AddComponent<CanvasGroup>(); _fade.alpha = 0;
            _art = PadUi.Fill(PadUi.Rect(card, "Art", Vector2.zero, Vector2.zero, Vector2.zero)).gameObject.AddComponent<PadArt>(); _art.raycastTarget = false; _art.Draw = Draw;
            _title = PadUi.Text(card, "Gun", new Vector2(0, 1), new Vector2(24, -18), new Vector2(W - 48, 36), 28, PadPen.Paper, TextAlignmentOptions.TopLeft, FontStyles.Bold); _points = PadUi.Text(card, "Points", new Vector2(1, 1), new Vector2(-24, -24), new Vector2(300, 28), 19, PadPen.Amber, TextAlignmentOptions.TopRight); _points.richText = true; _yours = PadUi.Text(card, "Yours", Vector2.zero, Vector2.zero, new Vector2(76, 20), 15, PadPen.Paper, TextAlignmentOptions.Right, FontStyles.Normal, "your press");
            _line = PadUi.Text(card, "Feel", new Vector2(0, 1), new Vector2(24, -54), new Vector2(W - 48, 28), 19, PadPen.Steel); _played = PadUi.Text(card, "Played", new Vector2(0, 0), new Vector2(24, 14), new Vector2(W - 48, 26), 18, PadPen.Steel); _broke = PadUi.Text(card, "Broke", new Vector2(1, 0), new Vector2(-24, 14), new Vector2(400, 26), 18, PadPen.Steel, TextAlignmentOptions.TopRight);
        }
        void OnEnable() => GameEvents.ShotFired += OnShot;
        void OnDisable() { GameEvents.ShotFired -= OnShot; if (_echo != null) { _echo.Played -= OnPlayed; _echo.Shook -= OnShook; _echo.Remove(); _echo = null; } }
        void OnShot(ShotEvent e)
        {
            if (!e.Shooter || e.Shooter != Local.Actor || TrackpadService.Instance?.Aim.Trigger is not { } t) return; _shots.Add((Time.time, t.Over)); if (!_let) return;
            // A fast press is caught on its way up: without a word about it, a shot below the line looks like a mistake.
            _let = false; _broke.text = $"Last press fired at {t.Over:0}{(t.Over < t.FirePoint - 2 ? ": quick ones fire early" : "")}";
        }
        void OnPlayed(HapticKind k, float s) { _notes.Add((Time.time, k, s)); _last = Name(k); }
        void OnShook(RumbleLane l, float s, float seconds) => _shakes.Add((Time.time, s, seconds));

        void Update()
        {
            if (_echo == null && (_echo = HapticsEcho.Insert()) != null) { _echo.Played += OnPlayed; _echo.Shook += OnShook; }
            var s = TrackpadService.Instance; var m = RangeMaster.Current; var a = s?.Aim; var me = Local.Actor; var here = a != null && Trackpad.Active && a.Trigger.Healthy && me && m && !m.Coach.Running && !m.Drill.Running && !UiState.MenuOpen && !PadCalibrate.IsOpen && !HudState.ScopeOverlay && me.transform.position.z < -2.6f && Mathf.Abs(me.transform.position.x) < 14f;
            _fade.alpha = Mathf.MoveTowards(_fade.alpha, here ? 1 : 0, PadUi.Delta * 6); if (a == null || _fade.alpha <= 0) return;
            if (a.Trigger.Over < a.Trigger.FireRelease) _let = true; _force[_n % Samples] = a.Trigger.Over; _when[_n % Samples] = Time.time; _n++; Forget(Time.time - Span); _art.Redraw();
            var gun = Local.Player?.CurrentWeapon; if (Time.time < _next && gun == _shown) return; _next = Time.time + 0.15f; var t = a.Trigger;
            if (gun != _shown || Mathf.Abs(t.FirePoint - _shownPoint) > 0.5f) { if (gun != _shown) _broke.text = ""; _shown = gun; _shownPoint = t.FirePoint; PadUi.Heading(_title, 34); _title.text = gun ? gun.displayName : "No gun"; _points.text = $"fires at {t.FirePoint:0}    <color=#A7AEAC>resets at {t.FireRelease:0}</color>"; Beside(t); _line.text = gun ? $"Trigger {(GameSettings.Data.trackpadWeaponTriggers ? Pull(gun.triggerWeight) : "the same for every gun (setting)")}     kick {gun.hapticKick * 100:0}%{(gun.hapticTail > 0.02f ? $", rings {gun.hapticTail:0.00} s" : "")}" : ""; }
            _played.text = _echo == null ? "The pad's motor is off" : _last.Length == 0 ? "The pad has played nothing yet" : "Pad: " + _last;
        }
        /// <summary>Names the mark of the player's own point, in the margin where no curve runs through it.</summary>
        void Beside(ForceTrigger t) => _yours.rectTransform.anchoredPosition = new Vector2(24, Height(t, t.BasePoint) - 10);
        const float Bottom = 108, Top = H - 92; static float Full(ForceTrigger t) => Mathf.Max(t.FirePoint * 1.9f, 60f); static float Height(ForceTrigger t, float force) => Mathf.Lerp(Bottom, Top, Mathf.Clamp01(force / Full(t)));
        /// <summary>All three lists are in order of time.</summary>
        void Forget(float old) { while (_shots.Count > 0 && _shots[0].at < old) _shots.RemoveAt(0); while (_notes.Count > 0 && _notes[0].at < old) _notes.RemoveAt(0); while (_shakes.Count > 0 && _shakes[0].at + _shakes[0].seconds < old) _shakes.RemoveAt(0); }
        static string Pull(float w) => w < 0.9f ? $"light, {w:0.0#} of your press" : w > 1.1f ? $"heavy, {w:0.0#} of your press" : "normal";
        static string Name(HapticKind k) => k switch { HapticKind.ShotHeavy => "heavy shot", HapticKind.HitHead => "headshot", HapticKind.DryFire => "dry fire", HapticKind.ScopeIn => "scope in", HapticKind.TriggerBreak => "trigger break", HapticKind.TriggerReset => "trigger reset", HapticKind.MeleeHit => "melee hit", HapticKind.HurtHeavy => "badly hurt", HapticKind.PinPull => "pin pulled", _ => k.ToString().ToLowerInvariant() };

        void Draw(PadPen p, Vector2 s)
        {
            p.Box(s * 0.5f, s, 6, PadPen.Fade(PadPen.Ink, 0.985f)); var a = TrackpadService.Instance?.Aim; if (a == null) return; var t = a.Trigger; float x0 = Left, x1 = s.x - 24, y0 = Bottom, y1 = Top; var full = Full(t); var now = Time.time;
            float X(float at) => Mathf.Lerp(x1, x0, (now - at) / Span); float Y(float force) => Mathf.Lerp(y0, y1, Mathf.Clamp01(force / full));
            p.Box(new Vector2((x0 + x1) / 2, (y0 + y1) / 2), new Vector2(x1 - x0, y1 - y0 + 8), 3, PadPen.Fade(PadPen.Glass, 0.8f)); p.Line(new Vector2(x0, Y(t.FireRelease)), new Vector2(x1, Y(t.FireRelease)), 1.5f, PadPen.Fade(PadPen.Paper, 0.4f)); p.Line(new Vector2(x0 - 9, Y(t.BasePoint)), new Vector2(x0, Y(t.BasePoint)), 3, PadPen.Paper); p.Line(new Vector2(x0, Y(t.FirePoint)), new Vector2(x1, Y(t.FirePoint)), 2.5f, PadPen.Amber);
            if (t.Squeeze) p.Line(new Vector2(x0, Y(t.AimPoint)), new Vector2(x1, Y(t.AimPoint)), 1.5f, PadPen.Fade(PadPen.Good, 0.8f));
            for (var i = Mathf.Max(1, _n - Samples + 1); i < _n; i++) { var j = i % Samples; var k = (i - 1) % Samples; if (now - _when[k] > Span) continue; p.Line(new Vector2(X(_when[k]), Y(_force[k])), new Vector2(X(_when[j]), Y(_force[j])), 3, PadPen.Paper); }
            foreach (var (at, force) in _shots) if (now - at < Span) p.Disc(new Vector2(X(at), Y(force)), 6, PadPen.Amber, 2, PadPen.Ink);
            // What the pad played: bars for moments, a falling wedge for shakes.
            const float b0 = 50, b1 = 96; p.Line(new Vector2(x0, b0), new Vector2(x1, b0), 1, PadPen.Fade(PadPen.Paper, 0.3f));
            foreach (var (at, strength, seconds) in _shakes) { var from = Mathf.Max(x0, X(at)); for (var q = 0; q < 8; q++) { var u = q / 8f; var xa = X(at + seconds * u); if (xa < x0 || xa > x1) continue; var xb = Mathf.Min(x1, X(at + seconds * (u + 0.125f))); p.Box(new Vector2((xa + xb) / 2, b0 + (b1 - b0) * strength * (1 - u) * 0.5f), new Vector2(Mathf.Max(1, xb - xa), (b1 - b0) * strength * (1 - u)), 0, PadPen.Fade(PadPen.Foe, 0.5f)); } }
            foreach (var (at, kind, strength) in _notes) { var shot = kind is HapticKind.Shot or HapticKind.ShotHeavy; var h = (b1 - b0) * Mathf.Clamp01(strength * (shot ? 0.45f + 0.55f * (_shown ? _shown.hapticKick : 0.4f) : kind is HapticKind.TriggerBreak or HapticKind.TriggerReset or HapticKind.Tick ? 0.3f : 0.6f)); var x = X(at); if (x < x0) continue; p.Line(new Vector2(x, b0), new Vector2(x, b0 + h), 4, shot ? PadPen.Amber : PadPen.Paper); }
        }
    }
}
