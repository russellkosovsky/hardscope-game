using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The boss who is here, under the top edge: his name, and below it his health on one long dark plate. What a blow has just taken stays pale for a moment and then runs after it. Notches show where he changes. The bright line on top is what protects him; while it is out he is open.
    /// It grows from the middle when he comes, and burns out when he has fallen.
    /// </summary>
    public class BossPlate : HudPart
    {
        const float Wide = 620, High = 12, Pad = 3, ShieldHigh = 4, Comes = 0.55f, Fills = 0.9f, Leaves = 0.7f; const int Most = 4;
        /// <summary>How far the announcements must stand below their usual place: a plate, or two, are above them, also while they fade.</summary>
        public static float Room => _there[1] ? 134 : _there[0] ? 72 : 0;
        static readonly bool[] _there = new bool[2]; static string _second; readonly int _row;
        readonly RectTransform _root, _bar; readonly CanvasGroup _fade; readonly TextMeshProUGUI _name; readonly Shape _plate, _rest, _fill, _shield, _shieldBack, _flash; readonly Shape[] _notch = new Shape[Most];
        string _shown; float _health = 1, _late = 1, _wait, _guard, _t, _gone = 9, _hit, _broke; bool _armed; float[] _marks; float _wFill = -1, _wRest = -1, _wShield = -1, _wPlate = -1;

        /// <summary>row 0: the boss; row 1, below it: the one who comes beside him.</summary>
        public BossPlate(RectTransform parent, int row)
        {
            _row = row; _root = Ui.Rect(parent, "Boss", Ui.Top, new Vector2(0, -Style.Margin + 6 - 62 * row), new Vector2(Wide, 62)); _fade = _root.Fader(); _fade.alpha = 0;
            _name = Ui.Text(_root, "Name", "", 34, Style.Bone, Face.Display, TextAlignmentOptions.Capline, true, true); _name.Contour(0.5f); _name.Place(Ui.Top, Vector2.zero, new Vector2(Wide, 34));
            _bar = Ui.Rect(_root, "Bar", Ui.Bottom, Vector2.zero, new Vector2(Wide, High + 2 * Pad)); _plate = Ui.Box(_bar, "Plate", Style.Ink.A(0.86f), 3); _plate.Place(Ui.Center, Vector2.zero, new Vector2(Wide, High + 2 * Pad));
            _rest = Ui.Line(_bar, "Lost", Style.Bone.A(0.75f)); _fill = Ui.Line(_bar, "Health", Style.Blood); foreach (var s in new[] { _rest, _fill }) s.Place(Ui.Left, new Vector2(Pad, 0), new Vector2(0, High), Ui.Left);
            _flash = Ui.Line(_bar, "Hit", Style.Paper.A(0)); _flash.Place(Ui.Left, new Vector2(Pad, 0), new Vector2(0, High), Ui.Left);
            for (var i = 0; i < Most; i++) { _notch[i] = Ui.Line(_bar, "Mark", Style.Ink); _notch[i].Place(Ui.Left, Vector2.zero, new Vector2(3, High), Ui.Center); }
            _shieldBack = Ui.Line(_bar, "ShieldBack", Style.Ink.A(0.6f)); _shieldBack.Place(Ui.Top, new Vector2(0, ShieldHigh + 2), new Vector2(Wide, ShieldHigh)); _shield = Ui.Line(_bar, "Shield", Style.Paper); _shield.Place(Ui.Top, new Vector2(0, ShieldHigh + 2), new Vector2(0, ShieldHigh)); _root.Show(false);
        }
        public override void Clear() { _shown = null; if (_row == 1) _second = null; _gone = 9; _fade.alpha = 0; _root.Show(false); _there[_row] = false; }

        public override void Tick(float dt)
        {
            var b = _row == 0 ? HudState.Boss : HudState.BossBeside; var here = HudState.Zombies && b.Name != null && b.MaxHealth > 0;
            if (here && (b.Name != _shown || _gone < 9)) Come(b);
            if (_row == 1 && !here && _shown != null && _shown == HudState.Boss.Name) { Clear(); return; }      // the first has fallen, this one has moved up into his place
            if (!here && _shown != null && _gone >= 9) _gone = 0;
            if (_shown == null) return;
            _t += dt; if (here) Read(b); else { _gone += dt; if (_gone > Leaves + 0.5f) { Clear(); return; } }

            var grown = Ease.Out(_t / Comes); var full = Ease.InOut((_t - Comes * 0.6f) / Fills); var room = Wide - 2 * Pad;
            _wait -= dt; if (_wait <= 0f && _late > _health) _late = Mathf.Max(_health, _late - dt * Mathf.Max(0.18f, (_late - _health) * 2.2f)); _hit = Mathf.MoveTowards(_hit, 0, dt / 0.18f); _broke = Mathf.MoveTowards(_broke, 0, dt / 0.5f);
            Width(_plate, ref _wPlate, Wide * grown, High + 2 * Pad); Width(_fill, ref _wFill, room * Mathf.Min(full, _health), High); Width(_rest, ref _wRest, room * Mathf.Min(full, _late), High);
            if (_flash.color.a > 0f || _hit > 0f) { _flash.rectTransform.sizeDelta = new Vector2(_wFill, High); _flash.Alpha(0.35f * _hit); }
            var s = _armed ? Wide * grown * _guard : 0f; Width(_shield, ref _wShield, s, ShieldHigh); _shield.color = Color.Lerp(Style.Paper, Style.Amber, _broke); _shieldBack.enabled = _armed; _shieldBack.Alpha(0.6f * full * (_broke > 0f ? 1f : 0.8f));
            for (var i = 0; i < Most; i++) { var on = _marks != null && i < _marks.Length && full >= 1f; _notch[i].enabled = on; if (on) _notch[i].color = _marks[i] < _health ? Style.Ink : Style.Bone.A(0.4f); }
            _name.Alpha(Ease.Ramp(_t, 0.1f, 0.6f)); _fade.Alpha(_gone < 9 ? 1 - Ease.Ramp(_gone, 0.5f, 0.5f + Leaves) : Ease.Ramp(_t, 0, 0.15f)); _there[_row] = true;
        }

        void Come(in HudState.BossBar b)
        {
            _shown = b.Name; _gone = 9; _t = _row == 0 && _second == b.Name ? Comes + Fills : 0; if (_row == 1) _second = _shown; _health = _late = b.Health / b.MaxHealth; _armed = false; _guard = 0; _hit = _broke = 0; _marks = b.Marks; _name.text = Ui.Voice(b.Name) is { Length: > 4 } n && n.StartsWith("The ") ? "The " + char.ToUpperInvariant(n[4]) + n.Substring(5) : b.Name; _fill.color = Style.Blood; _root.Show(true);
            for (var i = 0; i < Most; i++) if (_marks != null && i < _marks.Length) _notch[i].rectTransform.anchoredPosition = new Vector2(Pad + (Wide - 2 * Pad) * _marks[i], 0);
        }
        void Read(in HudState.BossBar b)
        {
            var h = Mathf.Clamp01(b.Health / b.MaxHealth); if (h < _health - 0.0005f) { if (_late <= _health + 0.001f) _late = _health; _wait = 0.45f; _hit = 1; } else if (h > _late) _late = h; _health = h;
            var g = Mathf.Clamp01(b.Shield); if (g > 0f) _armed = true; if (g <= 0f && _guard > 0f) _broke = 1; _guard = g;
        }
        static void Width(Shape s, ref float was, float w, float h) { if (Mathf.Abs(was - w) < 0.05f) return; was = w; s.rectTransform.sizeDelta = new Vector2(w, h); s.enabled = w > 0.3f; }
    }
}
