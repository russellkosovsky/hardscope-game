using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Top centre, below the camera notch: both scores and the clock on one small dark plate that is read on any ground. Along its foot each side's line grows towards the middle; the middle is the score limit. What the limit is, the announcement at the start says.</summary>
    public class ScoreBar : HudPart
    {
        const float Wide = 252, High = 44, Half = Wide / 2; readonly RectTransform _root; readonly TextMeshProUGUI _time, _a, _b; readonly Shape _lineA, _lineB; int _sec = -1, _sa = -1, _sb = -1; float _fa, _fb, _next, _pulse; Color _ca, _cb;
        public ScoreBar(RectTransform parent)
        {
            _root = Ui.Rect(parent, "Score", Ui.Top, new Vector2(0, -Style.Margin), new Vector2(Wide, High)); Ui.Box(_root, "Plate", Style.Ink.A(0.86f), 3).Fill();
            _time = Ui.Text(_root, "Clock", "", 25, Style.Paper, Face.Numerals, TextAlignmentOptions.Capline); _time.Place(Ui.Center, new Vector2(0, 2), new Vector2(90, 26));
            _a = Ui.Text(_root, "Ours", "", 34, Style.Friend, Face.Numerals, TextAlignmentOptions.Capline); _a.Place(Ui.Center, new Vector2(-84, 2), new Vector2(80, 34)); _b = Ui.Text(_root, "Theirs", "", 34, Style.Foe, Face.Numerals, TextAlignmentOptions.Capline); _b.Place(Ui.Center, new Vector2(84, 2), new Vector2(80, 34));
            _lineA = Ui.Line(_root, "LineA", Style.Friend); _lineA.Place(Ui.BottomLeft, Vector2.zero, new Vector2(0, 3)); _lineB = Ui.Line(_root, "LineB", Style.Foe); _lineB.Place(Ui.BottomRight, Vector2.zero, new Vector2(0, 3)); Clear();
        }
        /// <summary>The lines too: they stood at the end of the last match until somebody scored.</summary>
        public override void Clear() { _sec = _sa = _sb = -1; _fa = _fb = _next = 0; Draw(_lineA, 0); Draw(_lineB, 0); }
        public override void Tick(float dt)
        {
            var m = Match.Current; var on = m != null && m.Mode != GameMode.Zombies && m.Phase is MatchPhase.Playing or MatchPhase.Warmup; _root.Show(on); if (!on) return;
            var timed = m.Phase == MatchPhase.Playing && GameSession.Config.timeLimit > 0; var left = Mathf.Max(0, m.TimeLeft); var t = timed ? Mathf.CeilToInt(left) : -2; // a match without a limit has no clock, not one that stands at zero
            if (t != _sec) { _sec = t; if (t < 0) _time.text = "–"; else _time.SetText("{0}:{1:00}", t / 60, t % 60); _time.color = t is >= 0 and <= 30 ? Style.Amber : Style.Paper; }
            var beat = t is > 0 and <= 10 ? 1 - Ease.Out((t - left) / 0.3f) : 0; if (beat != _pulse) { _pulse = beat; var s = 1 + 0.22f * beat; _time.rectTransform.localScale = new Vector3(s, s, 1); } // the last ten seconds are counted
            var limit = Mathf.Max(1, m.ScoreLimit);
            if (Time.time >= _next || Time.time < _next - 1)
            {
                _next = Time.time + 0.15f; int a, b; Color ca;
                if (m.Mode is GameMode.FreeForAll or GameMode.GunGame) { a = m.ScoreOf(Team.Alpha); b = m.ScoreOf(Team.Bravo); ca = Style.Amber; } // you against the best of the rest
                else { var me = Local.Actor; var mine = me && me.Team != Team.None ? me.Team : Team.Alpha; a = m.ScoreOf(mine); b = m.ScoreOf(mine == Team.Alpha ? Team.Bravo : Team.Alpha); ca = Style.Friend; }
                if (a != _sa) { _sa = a; _a.SetText("{0}", a); } if (b != _sb) { _sb = b; _b.SetText("{0}", b); } if (ca != _ca) { _ca = ca; _a.color = _lineA.color = ca; }
            }
            Grow(ref _fa, _sa / (float)limit, _lineA, dt); Grow(ref _fb, _sb / (float)limit, _lineB, dt);
        }
        static void Grow(ref float f, float to, Shape s, float dt) { to = Mathf.Clamp01(to); if (f == to) return; f = Smooth.Damp(f, to, 0.07f, dt); if (Mathf.Abs(f - to) < 0.002f) f = to; Draw(s, f); }
        static void Draw(Shape s, float f) { s.rectTransform.sizeDelta = new Vector2(Half * f, 3); s.enabled = f > 0.004f; }
    }
}
