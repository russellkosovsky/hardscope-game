using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The round in brushed strokes, bottom left in Zombies. A new one is painted large and slowly in the middle of the screen, stroke by stroke, stands there for a moment and goes down to its place, where the old one has faded.
    /// When hounds announce the round themselves, the old marks blaze in the corner and one more is brushed on.
    /// </summary>
    public class RoundTally : HudPart
    {
        const float H = 104, Before = 0.45f, Stands = 0.75f, Goes = 0.85f, Big = 1.75f; readonly RectTransform _root; readonly TallyMarks _marks; readonly TextMeshProUGUI _word; int _round, _stroke; float _t = 99, _paint = 1; bool _grand; Vector2 _screen;
        /// <summary>Right edge of the marks, for the perks beside them.</summary>
        public static float Width { get; private set; }
        public RoundTally(RectTransform parent)
        {
            _root = Ui.Rect(parent, "Round", Ui.BottomLeft, new Vector2(Style.Margin, 26), new Vector2(360, H)); _marks = Ui.Add<TallyMarks>(_root, "Marks", Style.Blood); _marks.Fill();
            _word = Ui.Text(parent, "Word", "Round", 46, Style.Bone, Face.Display, TextAlignmentOptions.Capline, true, true); _word.Place(Ui.Center, new Vector2(0, 236), new Vector2(400, 50)); _word.Alpha(0);
        }
        public override void Clear() { _round = 0; _t = 99; _marks.Value = 0; _marks.Sweep = 1; _grand = false; }
        public override void Tick(float dt)
        {
            var on = HudState.Zombies; _root.Show(on); _word.enabled = on && _grand && _t < 6; if (!on) return;
            if (HudState.Round != _round) { var joined = _round == 0 && HudState.Round > 1; _grand = HudState.Round > 0 && !HudState.QuietRound && !joined; _round = HudState.Round; _t = joined ? 9 : 0; _stroke = 0; }
            _t += dt; if (_grand) Painted(); else Brushed(); Width = _marks.Width;
        }

        /// <summary>In the middle, from the first stroke to the last.</summary>
        void Painted()
        {
            if (_t < Before && _marks.Value != _round) { var c = Style.Blood; c.a *= 1f - Ease.Ramp(_t, 0, Before); _marks.color = c; return; }
            _marks.Value = _round; _marks.Progress = 1; var n = _marks.Strokes; _paint = Mathf.Clamp(0.55f + 0.24f * n, 1f, 2.1f); var t = _t - Before; _marks.Sweep = t / _paint; if (_stroke < n && t >= (n < 2 ? 0f : _stroke * _paint * (1f - Mathf.Max(1f / n, 0.24f)) / (n - 1))) { _stroke++; if (Local.Actor) GameEvents.RaiseMoment(WorldMoment.RoundStroke, Local.Actor.transform.position); }
            var gone = Ease.InOut((t - _paint - Stands) / Goes); var k = 1f - gone; var scale = 1f + (Big + 0.12f * Mathf.Clamp01(t / (_paint + Stands))) * k; _marks.color = Color.Lerp(Style.Blood, Color.black, 0.38f * k); _marks.Fresh = 0.25f * k + 0.6f * gone * (1f - Ease.Ramp(t, _paint + Stands + Goes, _paint + Stands + Goes + 2f));
            _root.localScale = Vector3.one * scale; _root.anchoredPosition = Vector2.Lerp(new Vector2(Style.Margin, 26), new Vector2(_screen.x * 0.5f - _marks.Width * scale * 0.5f, _screen.y * 0.5f - H * scale * 0.42f), k); _word.Alpha(0.85f * Ease.Ramp(t, 0f, 0.7f) * (1f - Ease.Ramp(t, _paint + Stands * 0.4f, _paint + Stands)));
        }

        /// <summary>In the corner: three blazes, then the new stroke.</summary>
        void Brushed()
        {
            const float start = 1.7f; _root.localScale = Vector3.one; _root.anchoredPosition = new Vector2(Style.Margin, 26); _marks.Sweep = 1; _word.Alpha(0);
            if (_t < start) { var pulse = 0.5f - 0.5f * Mathf.Cos(_t / start * Mathf.PI * 6); _marks.color = Color.Lerp(Style.Blood, Style.Paper, pulse * Ease.Ramp(_t, 0, 0.2f)); return; }
            _marks.Value = _round; _marks.Progress = Ease.InOut(_t - start); _marks.Fresh = 1 - Ease.Ramp(_t, start + 1f, start + 3.2f); _marks.color = Style.Blood;
        }
        public override void Track(Camera cam, Vector2 screen) => _screen = screen;
    }
}
