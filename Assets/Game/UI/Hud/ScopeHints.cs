using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Under the scope: breath left while steadying, and for the first few times a reminder of what the hand can do.</summary>
    public class ScopeHints : HudPart
    {
        readonly RectTransform _root, _hint; readonly CanvasGroup _hintFade, _barFade; readonly Shape _bar, _back; readonly KeyHint _k1, _k2; readonly TextMeshProUGUI _t1, _t2; int _times; bool _was; float _since, _w = -1; int _version = -1; bool _zoom;
        public ScopeHints(RectTransform parent)
        {
            _root = Ui.Rect(parent, "Scope", Ui.Bottom, new Vector2(0, 74), new Vector2(600, 70)); var b = Ui.Rect(_root, "Breath", Ui.Top, Vector2.zero, new Vector2(180, 5)); _barFade = b.Fader(); _back = Ui.Line(b, "Back", Style.Paper.A(0.35f)).Rimmed(); _back.Fill(); _bar = Ui.Line(b, "Left", Style.Paper); _bar.Place(Ui.Center, Vector2.zero, new Vector2(180, 5));
            _hint = Ui.Rect(_root, "Hint", Ui.Bottom, Vector2.zero, new Vector2(600, 32)); _hintFade = _hint.Fader(); _k1 = new KeyHint(_hint, 30, null, true); _t1 = Ui.Text(_hint, "Steady", "Hold to steady", 20, Style.Paper, Face.Text, TextAlignmentOptions.CaplineLeft, true); _k2 = new KeyHint(_hint, 30, null, true); _t2 = Ui.Text(_hint, "Zoom", "Spread to zoom", 20, Style.Paper, Face.Text, TextAlignmentOptions.CaplineLeft, true);
        }
        public override void Tick(float dt)
        {
            var on = HudState.ScopeOverlay && HudState.Alive; if (on && !_was) { _times++; _since = 0; } _was = on; _since += dt; _root.Show(on); if (!on) return;
            var b = Mathf.Clamp01(HudState.BreathLeft); if (Mathf.Abs(b - _w) > 0.004f) { _w = b; _bar.rectTransform.sizeDelta = new Vector2(180 * b, 5); _bar.color = b < 0.25f ? Style.Amber : Style.Paper; } _barFade.Alpha(Mathf.MoveTowards(_barFade.alpha, b < 0.995f ? 1 : 0, dt / 0.2f));
            _hintFade.Alpha(_times > 5 ? 0 : Ease.Ramp(_since, 0.7f, 1.0f)); var zoom = HudState.Weapon && HudState.Weapon.adsZoom2 > 0;
            if (_version != InputHints.Version || zoom != _zoom || _k1.Width == 0)
            {
                _version = InputHints.Version; _zoom = zoom; _k1.Set("sprint"); _k2.Set("zoom"); _t2.text = InputHints.Device == Device.Trackpad ? "Spread to zoom" : "Zoom"; _k2.Rect.Show(zoom); _t2.enabled = zoom; float a = _t1.GetPreferredValues().x, c = _t2.GetPreferredValues().x, total = _k1.Width + 12 + a + (zoom ? 40 + _k2.Width + 12 + c : 0), x = 300 - total / 2;
                _k1.Rect.anchoredPosition = new Vector2(x, 0); x += _k1.Width + 12; _t1.Place(Ui.Left, new Vector2(x, 0), new Vector2(a, 24), Ui.Left); x += a + 40; _k2.Rect.anchoredPosition = new Vector2(x, 0); x += _k2.Width + 12; _t2.Place(Ui.Left, new Vector2(x, 0), new Vector2(c, 24), Ui.Left);
            }
        }
    }
}
