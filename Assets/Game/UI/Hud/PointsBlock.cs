using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Zombies points above the tally. What comes in stands in a column to the right of them, the newest at the bottom; the same gain again in quick
    /// succession adds up in its line, so a machine gun counts up instead of piling tens on top of each other. What is spent flies off upwards.
    /// </summary>
    public class PointsBlock : HudPart
    {
        class Fly { public TextMeshProUGUI T; public float Born = -9, Y, Pop; public int Each, Sum; }
        const int N = 6; const float Stay = 0.9f, Together = 0.4f, Row = 33;
        readonly Fly[] _gains = new Fly[N], _spent = new Fly[3]; readonly RectTransform _root; readonly TextMeshProUGUI _total; int _shown = -1, _newest, _nextSpent; float _value, _pop, _wide = 100;
        public PointsBlock(RectTransform parent)
        {
            _root = Ui.Rect(parent, "Points", Ui.BottomLeft, new Vector2(Style.Margin, 146), new Vector2(420, 56)); _total = Ui.Text(_root, "Total", "", 54, Style.Bone, Face.Numerals, TextAlignmentOptions.CaplineLeft, true, true); _total.Place(Ui.Left, Vector2.zero, new Vector2(300, 54), Ui.Left);
            for (var i = 0; i < _gains.Length; i++) _gains[i] = Line(); for (var i = 0; i < _spent.Length; i++) _spent[i] = Line();
        }
        Fly Line() { var f = new Fly { T = Ui.Text(_root, "Fly", "", 30, Style.Bone, Face.Numerals, TextAlignmentOptions.CaplineLeft, true) }; f.T.Place(Ui.Left, Vector2.zero, new Vector2(140, 30), Ui.Left); f.T.enabled = false; return f; }
        public override void Listen() => GameEvents.ScoreAwarded += OnScore;
        public override void Unlisten() => GameEvents.ScoreAwarded -= OnScore;
        public override void Clear() { _shown = -1; _value = HudState.Points; foreach (var f in _gains) f.Born = -9; foreach (var f in _spent) f.Born = -9; }
        void OnScore(ScoreEvent e)
        {
            if (!HudState.Zombies || e.Actor != Local.Actor || e.Points == 0) return; Fly f;
            if (e.Points < 0) { f = _spent[_nextSpent]; _nextSpent = (_nextSpent + 1) % _spent.Length; f.Sum = -e.Points; f.T.fontSize = Size(f.Sum); f.T.SetText("−{0}", f.Sum); }
            else
            {
                f = _gains[_newest]; if (f.Each != e.Points || Time.time - f.Born > Together) { f = _gains[_newest = (_newest + 1) % N]; f.Each = e.Points; f.Sum = 0; f.Y = 0; f.T.fontSize = Size(e.Points); }
                f.Sum += e.Points; f.T.SetText("+{0}", f.Sum); f.Pop = _pop = 1;
            }
            f.Born = Time.time;
        }
        static float Size(int points) => points >= 50 ? 38 : 30;
        public override void Tick(float dt)
        {
            _root.Show(HudState.Zombies); if (!HudState.Zombies) return; _value = Mathf.Abs(HudState.Points - _value) < 1 ? HudState.Points : Smooth.Damp(_value, HudState.Points, 0.035f, dt); var v = Mathf.RoundToInt(_value);
            if (v != _shown) { if (Digits(v) != Digits(_shown)) _wide = Digits(v) * 24 + 26; _shown = v; _total.SetText("{0}", v); } _pop = Mathf.MoveTowards(_pop, 0, dt / 0.12f); var s = 1 + 0.07f * _pop; _total.rectTransform.localScale = new Vector3(s, s, 1);
            for (var k = 0; k < N; k++) // from the newest up
            {
                var f = _gains[(_newest - k + N) % N]; var a = (Time.time - f.Born) / Stay; f.T.enabled = a < 1; if (a >= 1) continue;
                f.Y = Smooth.Damp(f.Y, k * Row, 0.035f, dt); f.Pop = Mathf.MoveTowards(f.Pop, 0, dt / 0.13f); var g = 1 + 0.2f * f.Pop * f.Pop; f.T.rectTransform.localScale = new Vector3(g, g, 1); f.T.rectTransform.anchoredPosition = new Vector2(_wide + 16, f.Y); f.T.color = Style.Amber.A(1 - Ease.Ramp(a, 0.55f, 1));
            }
            foreach (var f in _spent) { var a = (Time.time - f.Born) / Stay; f.T.enabled = a < 1; if (a >= 1) continue; f.T.rectTransform.anchoredPosition = new Vector2(_wide * 0.3f, 34 + 46 * Ease.Out(a)); f.T.color = Style.Blood.A(1 - Ease.Ramp(a, 0.55f, 1)); }
        }
        static int Digits(int v) { var n = 1; while (v >= 10) { v /= 10; n++; } return n; }
    }
}
