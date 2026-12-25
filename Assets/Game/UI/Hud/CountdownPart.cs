using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The seconds before a match: a large figure inside a ring that empties once per second.</summary>
    public class CountdownPart : HudPart
    {
        readonly RectTransform _root; readonly TextMeshProUGUI _n, _mode; readonly Shape _ring, _back; int _shown = -1;
        public CountdownPart(RectTransform parent)
        {
            _root = Ui.Rect(parent, "Countdown", Ui.Center, new Vector2(0, 60), new Vector2(220, 220), Ui.Center); Ui.Shade(_root, "Ground", 0.45f, Ui.Center, new Vector2(0, -14), new Vector2(270, 230)); _back = Ui.Ring(_root, "Back", Style.Paper.A(0.25f), 2); _back.Fill(); _ring = Ui.Ring(_root, "Ring", Style.Amber, 6); _ring.Fill(-2, -2, -2, -2); _n = Ui.Text(_root, "N", "", 130, Style.Paper, Face.Numerals, TextAlignmentOptions.Capline, true); _n.Fill(); _mode = Ui.Text(_root, "Mode", "", 28, Style.Paper, Face.Display, TextAlignmentOptions.Capline, true); _mode.Place(Ui.Bottom, new Vector2(0, -44), new Vector2(600, 30)); _root.Show(false);
        }
        public override void Clear() => _shown = -1;
        public override void Tick(float dt)
        {
            var m = Match.Current; var on = m is { Phase: MatchPhase.Warmup } && HudState.Alive && m.TimeLeft > 0 && m.TimeLeft <= 10 && !HudState.Zombies; _root.Show(on); if (!on) { _shown = -1; return; }
            var s = Mathf.CeilToInt(m.TimeLeft); if (s != _shown) { if (_shown < 0) _mode.text = Ui.Voice(m.ModeName); _shown = s; _n.SetText("{0}", s); } var f = s - m.TimeLeft; _ring.Length = Mathf.PI * 2 * (1 - f); var k = 1 + 0.35f * (1 - Ease.Out(f / 0.18f)); _n.rectTransform.localScale = new Vector3(k, k, 1);
        }
    }
}
