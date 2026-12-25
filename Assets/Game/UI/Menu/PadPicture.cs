using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>A trackpad seen from above with fingers on it, acting out one aiming scheme: look, aim, fire. Still pictures show the moment of the shot.</summary>
    public class PadPicture : MonoBehaviour
    {
        class Finger { public RectTransform Root; public Shape Body, Nail, R1, R2; public CanvasGroup Fade; }
        TrackpadScheme _scheme; Finger _a, _b; Shape _key; TextMeshProUGUI _keyText, _word; RectTransform _pad; float _t = Still, _s; public bool Playing; const float Loop = 3.4f, Still = 1.72f;

        public static PadPicture Make(Transform parent, TrackpadScheme scheme, Vector2 size)
        {
            var r = Ui.Rect(parent, "Pad"); r.sizeDelta = size; var p = r.gameObject.AddComponent<PadPicture>(); p._scheme = scheme; p._s = size.x / 240f; var s = p._s;
            var glass = Ui.Box(r, "Glass", new Color(0.21f, 0.225f, 0.23f, 1), 11 * s, 1.6f, Style.Paper.A(0.5f)); glass.Fill(); p._pad = Ui.Fill(Ui.Rect(r, "Clip"), 1, 1, 1, 1); p._pad.gameObject.AddComponent<RectMask2D>(); p._a = p.Make("Index"); p._b = p.Make("Middle");
            p._key = Ui.Box(r, "Key", Style.Ink.A(0.9f), 7 * s, 2, Style.Paper); p._key.Place(Ui.TopLeft, new Vector2(14, -14) * s, Vector2.one * 40 * s); p._keyText = Ui.Text(p._key.transform, "Letter", "", 21 * s, Style.Paper, Face.Text, TextAlignmentOptions.Capline); p._keyText.Fill(); p._key.Show(scheme == TrackpadScheme.KeyAim);
            p._word = Ui.Text(r, "Word", "", 20 * s, Style.Amber, Face.Text, TextAlignmentOptions.CaplineRight); p._word.Place(Ui.TopRight, new Vector2(-14, -13) * s, new Vector2(100, 22) * s); p.Pose(Still); return p;
        }
        Finger Make(string name)
        {
            var f = new Finger { Root = Ui.Rect(_pad, name, Ui.Center, Vector2.zero, Vector2.zero, Ui.Center) }; f.Fade = f.Root.Fader(); f.R1 = Ui.Ring(f.Root, "Press", Style.Amber, 4 * _s); f.R2 = Ui.Ring(f.Root, "Deep", Style.Amber, 4 * _s);
            f.Body = Ui.Box(f.Root, "Body", Style.Paper, 16 * _s); f.Body.Place(Ui.Center, new Vector2(0, 15 * _s), new Vector2(32, 190) * _s, Ui.Top); f.Nail = Ui.Box(f.Root, "Nail", Color.clear, 9 * _s, 1.8f * _s, Style.Ink.A(0.45f)); f.Nail.Place(Ui.Center, new Vector2(0, 11 * _s), new Vector2(20, 25) * _s, Ui.Top); return f;
        }
        void Update()
        {
            if (!Playing) { if (_t != Still) { _t = Still; Pose(_t); } return; } _t = (_t + UiTime.Delta) % Loop; Pose(_t);
        }
        void OnEnable() => _t = Still;

        /// <summary>0-0.9 look around, 0.9 aim, 1.6 fire, 2.3 let go.</summary>
        void Pose(float t)
        {
            var look = Ease.InOut(t / 0.9f); var x = Mathf.Lerp(-46, 6, look) - 52 * Ease.InOut((t - 2.7f) / 0.7f); var aim = Ease.Ramp(t, 0.95f, 1.10f) * (1 - Ease.Ramp(t, 2.3f, 2.45f)); var fire = t is > 1.6f and < 2.2f ? 1 - Ease.Out((t - 1.6f) / 0.6f) * 0.75f : 0; var press = t is > 1.6f and < 2.15f; var aiming = aim > 0.5f;
            var two = _scheme is TrackpadScheme.TwoFinger or TrackpadScheme.Toggle; var tap = _scheme == TrackpadScheme.Toggle; var down = tap ? t is > 0.95f and < 1.25f or > 2.3f and < 2.55f : aiming; _a.Root.anchoredPosition = new Vector2(x - (two ? 14 : 0), -8) * _s; _b.Root.Show(two); if (two) { _b.Root.anchoredPosition = new Vector2(x + 30, 8 + (down ? 0 : 12)) * _s; _b.Fade.alpha = down ? 1 : 0.28f; }
            Ring(_a.R1, press ? 58 : 0, fire + 0.2f, Style.Amber); Ring(_a.R2, press ? 80 : 0, fire * 0.7f, Style.Amber); Ring(_b.R2, 0, 0, Style.Paper); Ring(_b.R1, down && !press ? 58 : 0, 0.9f, Style.Paper);
            if (_scheme == TrackpadScheme.Squeeze) { Ring(_a.R1, aiming ? 58 : 0, 0.9f, press ? Style.Amber : Style.Paper); Ring(_a.R2, press ? 82 : 0, fire + 0.2f, Style.Amber); }
            if (_scheme == TrackpadScheme.KeyAim) { _key.color = aiming ? Style.Paper : Style.Ink.A(0.9f); _keyText.color = aiming ? Style.Ink : Style.Paper; var k = InputHints.Key("aimkey"); if (_keyText.text != k) { _keyText.text = k; _key.rectTransform.sizeDelta = new Vector2(k.Length > 2 ? 26 + 11 * k.Length : 40, 40) * _s; } }
            var word = press ? "Fire" : aiming ? "Aim" : t < 0.9f ? "Look" : ""; if (_word.text != word) _word.text = word; _word.color = press ? Style.Amber : Style.Paper;
        }
        void Ring(Shape r, float size, float a, Color c) { r.enabled = size > 0; if (size <= 0) return; r.Place(Ui.Center, Vector2.zero, Vector2.one * size * _s, Ui.Center); r.color = c.A(Mathf.Clamp01(a)); }
    }
}
