using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The range's own overlay: the lesson card, a ring around the thing to look at, and the drill's clock. Sits under the menus.</summary>
    public class RangeHud : MonoBehaviour
    {
        const float CardW = 640, CardH = 400; RectTransform _card, _drill; CanvasGroup _cardFade, _drillFade; PadArt _picture, _marks, _plate, _dots; TextMeshProUGUI _title, _line, _skip, _clock, _score; Canvas _canvas;
        Lesson _lesson; HandDevice _device; float _time, _flash; int _step, _steps, _shown = -1, _seconds = -1; bool _cardOn; float _progress; Vector2? _follow;
        public Transform Mark; public bool ShowCard => _cardOn;

        void Awake()
        {
            _canvas = PadUi.Canvas("RangeHud", 30, transform); var root = _canvas.transform;
            _marks = PadUi.Art(root, "Marks", Vector2.zero, Vector2.zero, Vector2.zero, DrawMark); PadUi.Fill(_marks.rectTransform);
            _card = PadUi.Rect(root, "Card", new Vector2(0, 0.5f), new Vector2(44, 40), new Vector2(CardW, CardH), new Vector2(0, 0.5f)); _cardFade = _card.gameObject.AddComponent<CanvasGroup>(); _cardFade.alpha = 0;
            _plate = PadUi.Art(_card, "Plate", Vector2.zero, Vector2.zero, Vector2.zero, (p, s) => { p.Box(s * 0.5f, s, 6, PadPen.Ink); if (_flash > 0) p.Box(s * 0.5f, s, 6, Color.clear, 3, PadPen.Fade(PadPen.Amber, _flash)); }); PadUi.Fill(_plate.rectTransform);
            _picture = PadUi.Art(_card, "Picture", new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(CardW - 52, 184), (p, s) => PadLesson.Draw(p, s, _lesson, _device, _time, follow: _follow));
            _title = PadUi.Text(_card, "Title", new Vector2(0, 1), new Vector2(28, -228), new Vector2(CardW - 56, 40), 32, PadPen.Paper, TextAlignmentOptions.TopLeft, FontStyles.Bold); _line = PadUi.Text(_card, "Line", new Vector2(0, 1), new Vector2(28, -272), new Vector2(CardW - 56, 74), 25, PadPen.Paper);
            _dots = PadUi.Art(_card, "Steps", new Vector2(0, 0), new Vector2(28, 22), new Vector2(260, 12), DrawSteps); _skip = PadUi.Text(_card, "Skip", new Vector2(1, 0), new Vector2(-26, 18), new Vector2(330, 24), 18, PadPen.Steel, TextAlignmentOptions.BottomRight);
            _drill = PadUi.Rect(root, "Drill", new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(500, 122)); _drillFade = _drill.gameObject.AddComponent<CanvasGroup>(); _drillFade.alpha = 0; PadUi.Fill(PadUi.Art(_drill, "Plate", Vector2.zero, Vector2.zero, Vector2.zero, (p, s) => p.Box(s * 0.5f, s, 6, PadPen.Fade(PadPen.Ink, 0.96f))).rectTransform); _clock = PadUi.Text(_drill, "Clock", new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(400, 64), 56, PadPen.Paper, TextAlignmentOptions.Top, FontStyles.Bold); _score = PadUi.Text(_drill, "Score", new Vector2(0.5f, 1), new Vector2(0, -82), new Vector2(480, 30), 22, PadPen.Paper, TextAlignmentOptions.Top);
        }

        public void Show(Lesson lesson, HandDevice device, string title, string line, int step, int steps, string skip) { _lesson = lesson; _device = device; _time = 0; PadUi.Heading(_title, 38); _title.text = title; _line.text = line; _step = step; _steps = steps; _skip.text = skip; _cardOn = true; _progress = 0; _follow = null; _dots.Redraw(); }
        public void Say(string line) => _line.text = line;
        /// <summary>The picture shows the real finger from now on, given in shares of the pad.</summary>
        public void Follow(Vector2 finger) => _follow = finger;
        /// <summary>0 to 1: how much of this step is done.</summary>
        public void Progress(float p) { if (Mathf.Abs(p - _progress) < 0.004f) return; _progress = p; _dots.Redraw(); }
        public void Flash() => _flash = 1; public void Hide() { _cardOn = false; Mark = null; }

        void Update()
        {
            var dt = PadUi.Delta; var quiet = UiState.MenuOpen || PadCalibrate.IsOpen; _cardFade.alpha = Mathf.MoveTowards(_cardFade.alpha, _cardOn && !quiet ? HudState.ScopeOverlay ? 0.35f : 1 : 0, dt * 6); if (_cardFade.alpha > 0) { _time += dt; _picture.Redraw(); if (_flash > 0) { _flash = Mathf.Max(0, _flash - dt * 1.6f); _plate.Redraw(); } }
            _marks.enabled = Mark && !quiet; if (Mark) _marks.Redraw(); var m = RangeMaster.Current; var d = m ? m.Drill : null; _drillFade.alpha = Mathf.MoveTowards(_drillFade.alpha, d && d.Running && !quiet ? 1 : 0, dt * 5); if (!d || !d.Running) return;
            var s = d.Countdown > 0 ? -100 - Mathf.CeilToInt(d.Countdown) : Mathf.CeilToInt(d.Left); if (s != _seconds) { _seconds = s; PadUi.Heading(_clock, 64); _clock.text = s < -99 ? (-100 - s).ToString() : s.ToString(); _clock.color = s is >= 0 and <= 10 ? PadPen.Amber : PadPen.Paper; }
            var v = d.Countdown > 0 ? -2 : d.Version; if (v != _shown) { _shown = v; _score.text = v == -2 ? "Quickscope each dummy as it pops up" : PracticeDrill.Named(d.Quickscopes) + (d.Shots > 0 ? $"    {d.Accuracy * 100:0}% accuracy" : "") + (d.LastSeconds > 0 ? $"    last {d.LastSeconds:0.00} s" : ""); }
        }

        void DrawSteps(PadPen p, Vector2 s) { const float w = 20, gap = 6; for (var i = 0; i < _steps; i++) { var c = new Vector2(w * 0.5f + i * (w + gap), 5); p.Box(c, new Vector2(w, 4), 2, i < _step ? PadPen.Paper : PadPen.Fade(PadPen.Paper, 0.25f)); if (i == _step && _progress > 0) p.Box(c - new Vector2(w * (1 - _progress) * 0.5f, 0), new Vector2(w * _progress, 4), 2, PadPen.Amber); } }
        /// <summary>A ring on the mark, or an arrow at the rim of the screen pointing the shorter way round.</summary>
        void DrawMark(PadPen p, Vector2 s)
        {
            var cam = Local.View; if (!Mark || !cam) return; var v = cam.WorldToViewportPoint(Mark.position); var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5); var at = new Vector2(v.x * s.x, v.y * s.y);
            if (v.z > 0 && v.x is > 0.03f and < 0.97f && v.y is > 0.03f and < 0.97f) { p.Disc(at, 30 + 5 * pulse, Color.clear, 2.6f, PadPen.Fade(PadPen.Amber, 0.95f)); return; }
            var local = cam.transform.InverseTransformPoint(Mark.position); var side = local.x >= 0 ? 1 : -1; var from = new Vector2(s.x * 0.5f + side * (s.x * 0.5f - 130), s.y * 0.5f); p.Arrow(from, from + new Vector2(side * (62 + 14 * pulse), 0), 7, PadPen.Amber);
        }
    }
}
