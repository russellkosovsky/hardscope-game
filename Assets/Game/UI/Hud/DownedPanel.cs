using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Knocked down in Zombies. With Second Wind: the seconds until you are back on your feet. With friends and without it: how long they have, who is helping and how far that is; and when nobody came, that the next round brings you back.</summary>
    public class DownedPanel : HudPart
    {
        readonly RectTransform _root, _cross; readonly CanvasGroup _fade; readonly TextMeshProUGUI _title, _n, _why; readonly Medal _badge; readonly Shape _ring; int _shown = -1, _kind = -1; float _full; string _by;
        public DownedPanel(RectTransform parent)
        {
            _root = Ui.Rect(parent, "Downed", Ui.Center, new Vector2(0, -210), new Vector2(420, 130), Ui.Center); _fade = _root.Fader(); _fade.alpha = 0; Ui.Shade(_root, "Ground", 0.5f, Ui.Center, Vector2.zero, new Vector2(420, 170)); _title = Ui.Text(_root, "Title", "You are down", 46, Style.Bone, Face.Display, TextAlignmentOptions.Capline, true, true); _title.Place(Ui.Top, new Vector2(0, 0), new Vector2(500, 50)); _badge = Ui.Add<Medal>(_root, "Badge", Color.white); _badge.Sprite = IconSet.Get("perk_secondwind"); _badge.Place(Ui.Bottom, new Vector2(-104, 0), new Vector2(54, 54)); _ring = Ui.Ring(_root, "Ring", Style.Bone, 4); _ring.Place(Ui.Bottom, new Vector2(-104, -8), new Vector2(70, 70));
            _cross = Ui.Rect(_root, "Help", Ui.Bottom, new Vector2(-104, 0), new Vector2(54, 54)); MatesPart.Cross(_cross, 28, 9, Style.Bone); _cross.Show(false);
            _n = Ui.Text(_root, "Left", "", 25, Style.Bone, Face.Text, TextAlignmentOptions.CaplineLeft, true); _n.Place(Ui.Bottom, new Vector2(-54, 14), new Vector2(320, 28), Ui.BottomLeft);
            _why = Ui.Text(_root, "Why", "", 22, Style.Bone, Face.Text, TextAlignmentOptions.Capline, true); _why.Place(Ui.Bottom, new Vector2(0, -34), new Vector2(620, 26), Ui.Center);
        }
        public override void Tick(float dt)
        {
            var d = HudState.DownedLeft; var kind = HudState.Out ? 2 : HudState.NeedsHelp ? 1 : 0; var on = d > 0 || kind > 0; _fade.Alpha(Mathf.MoveTowards(_fade.alpha, on ? 1 : 0, dt / 0.15f)); if (!on) { _full = 0; return; }
            if (kind != _kind) { _kind = kind; _shown = -1; _by = null; _title.text = kind == 2 ? "You are out" : "You are down"; _badge.Show(kind == 0); _cross.Show(kind == 1); _ring.Show(kind < 2); _n.Show(kind < 2); _why.rectTransform.anchoredPosition = new Vector2(0, kind == 2 ? 44 : -34); }
            if (kind == 2) { var with = HudState.Watched ?? ""; if (_shown != -3 || with != _by) { _shown = -3; _by = with; _why.text = (with == "" ? "" : "Watching " + Together.Name(with) + ". ") + "You are back when the next round begins"; } return; } if (d > _full) { _full = d; _why.text = HudState.Fate ?? ""; } var helped = kind == 1 && HudState.Lifted > 0; _ring.color = helped ? Style.Gain : kind == 1 ? Style.Foe : Style.Bone; _ring.Length = Mathf.PI * 2 * (kind == 0 ? 1 - d / _full : helped ? Mathf.Clamp01(HudState.Lifted) : d / Mathf.Max(0.1f, _full));
            if (helped) { var by = HudState.Helper ?? ""; if (_shown != -2 || by != _by) { _shown = -2; _by = by; _n.text = by == "" ? "A friend is helping you up" : Together.Name(by) + " is helping you up"; } return; }
            var s = Mathf.CeilToInt(d); if (s != _shown) { _shown = s; _n.SetText(kind == 1 ? "A friend can help for {0} s" : "Second Wind in {0}", s); }
        }
    }
}
