using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Knocked down in Zombies with Second Wind: the seconds until you are back on your feet.</summary>
    public class DownedPanel : HudPart
    {
        readonly RectTransform _root; readonly CanvasGroup _fade; readonly TextMeshProUGUI _n, _why; readonly Shape _ring; int _shown = -1; float _full;
        public DownedPanel(RectTransform parent)
        {
            _root = Ui.Rect(parent, "Downed", Ui.Center, new Vector2(0, -210), new Vector2(420, 130), Ui.Center); _fade = _root.Fader(); _fade.alpha = 0; Ui.Shade(_root, "Ground", 0.5f, Ui.Center, Vector2.zero, new Vector2(420, 170)); var t = Ui.Text(_root, "Title", "You are down", 46, Style.Bone, Face.Display, TextAlignmentOptions.Capline, true, true); t.Place(Ui.Top, new Vector2(0, 0), new Vector2(500, 50)); var b = Ui.Add<Medal>(_root, "Badge", Color.white); b.Sprite = IconSet.Get("perk_secondwind"); b.Place(Ui.Bottom, new Vector2(-104, 0), new Vector2(54, 54)); _ring = Ui.Ring(_root, "Ring", Style.Bone, 4); _ring.Place(Ui.Bottom, new Vector2(-104, -8), new Vector2(70, 70));
            _n = Ui.Text(_root, "Left", "", 25, Style.Bone, Face.Text, TextAlignmentOptions.CaplineLeft, true); _n.Place(Ui.Bottom, new Vector2(-54, 14), new Vector2(320, 28), Ui.BottomLeft);
            _why = Ui.Text(_root, "Why", "", 22, Style.Bone, Face.Text, TextAlignmentOptions.Capline, true); _why.Place(Ui.Bottom, new Vector2(0, -34), new Vector2(620, 26), Ui.Center);
        }
        public override void Tick(float dt)
        {
            var d = HudState.DownedLeft; _fade.Alpha(Mathf.MoveTowards(_fade.alpha, d > 0 ? 1 : 0, dt / 0.15f)); if (d <= 0) { _full = 0; return; } if (d > _full) { _full = d; _why.text = HudState.Fate ?? ""; } _ring.Length = Mathf.PI * 2 * (1 - d / _full); var s = Mathf.CeilToInt(d); if (s != _shown) { _shown = s; _n.SetText("Second Wind in {0}", s); }
        }
    }
}
