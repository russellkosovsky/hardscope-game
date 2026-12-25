using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Announcements: a short line right under the score, clear of whatever is being aimed at, between two reticle posts that close in from the sides. Only the result of a match takes the stage.</summary>
    public class Banner : HudPart
    {
        readonly RectTransform _root; readonly CanvasGroup _fade; readonly TextMeshProUGUI _title, _worn, _sub; readonly Shape _pl, _pr, _hl, _hr, _ground; readonly Queue<AnnounceEvent> _queue = new(); float _t = 99, _hold, _least, _half; bool _big;
        public Banner(RectTransform parent)
        {
            _root = Ui.Rect(parent, "Banner"); _fade = _root.Fader(); _fade.alpha = 0; _ground = Ui.Shade(_root, "Ground", 0.6f, Ui.Center, Vector2.zero, new Vector2(300, 100)); // for a result; the small lines have a hard contour instead
            _title = Ui.Text(_root, "Title", "", 52, Style.Paper, Face.Display, TextAlignmentOptions.Capline, true); _worn = Ui.Text(_root, "WornTitle", "", 66, Style.Bone, Face.Display, TextAlignmentOptions.Capline, true, true); _sub = Ui.Text(_root, "Line", "", 23, Style.Paper, Face.Text, TextAlignmentOptions.Capline, true); _title.Contour(0.55f); _worn.Contour(0.55f); _sub.Contour(0.5f);
            _hl = Ui.Line(_root, "HairL", Style.Paper.A(0.6f)).Rimmed(0.35f); _hr = Ui.Line(_root, "HairR", Style.Paper.A(0.6f)).Rimmed(0.35f); _pl = Ui.Line(_root, "PostL", Style.Amber).Rimmed(); _pr = Ui.Line(_root, "PostR", Style.Amber).Rimmed();
        }
        public override void Listen() => GameEvents.Announced += OnAnnounce;
        public override void Unlisten() => GameEvents.Announced -= OnAnnounce;
        public override void Clear() { _queue.Clear(); _t = 99; _fade.alpha = 0; }
        void OnAnnounce(AnnounceEvent e)
        {
            if (string.IsNullOrEmpty(e.Title)) return; if (e.Kind == AnnounceKind.Round && Ui.Id(e.Title).StartsWith("round")) return; // the tally tells that story
            if (Seconds(e)) { _queue.Clear(); _queue.Enqueue(e); _hold = -1; return; } // a countdown must never queue
            if (_queue.Count > 2) _queue.Dequeue(); _queue.Enqueue(e); if (_t < _hold - 0.35f) _hold = Mathf.Max(_t + 0.35f, _least); // the next one waits until this one could be read
        }
        static bool Seconds(AnnounceEvent e) => char.IsDigit(e.Title[0]) && e.Title.Length < 3;

        /// <summary>Lays the line out: small under the score, or large in the upper third for a result.</summary>
        void Lay(AnnounceEvent e)
        {
            var zm = HudState.Zombies; _big = e.Kind is AnnounceKind.Victory or AnnounceKind.Defeat || e.Title == Match.Current?.ResultTitle; var t = zm ? _worn : _title; _worn.enabled = zm; _title.enabled = !zm;
            if (_big) _root.Place(Ui.Center, new Vector2(0, 276), new Vector2(900, 110), Ui.Center); else _root.Place(Ui.Top, new Vector2(0, zm ? -78 : Match.Current == null ? -176 : -134), new Vector2(900, 60), Ui.Center); // nothing above it in Zombies, the score in a match, the drill's card on the range
            t.fontSize = _big ? zm ? 66 : 52 : Seconds(e) ? 46 : zm ? 42 : 34; t.Place(Ui.Center, Vector2.zero, new Vector2(900, 56)); _sub.fontSize = _big ? 23 : 20; _sub.Place(Ui.Center, new Vector2(0, _big ? -46 : Seconds(e) ? -38 : zm ? -35 : -30), new Vector2(900, 26));
            t.text = Ui.Voice(e.Title); t.color = zm ? e.Kind == AnnounceKind.Round || e.Kind == AnnounceKind.Bad ? Style.Blood : Style.Bone : Style.Paper; _sub.text = Ui.Voice(e.Subtitle) ?? "";
            _half = t.GetPreferredValues().x * 0.5f + (_big ? 28 : 16); _ground.enabled = _hl.enabled = _hr.enabled = _big; if (_big) _ground.Cast(Ui.Center, new Vector2(0, -18), new Vector2(Mathf.Max(_half, _sub.GetPreferredValues().x * 0.5f) + 140, 130));
            _pl.color = _pr.color = e.Kind switch { AnnounceKind.Bad or AnnounceKind.Defeat => zm ? Style.Blood : Style.Foe, AnnounceKind.Round => Style.Blood, AnnounceKind.Info => zm ? Style.Bone : Style.Paper, _ => zm ? Style.Bone : Style.Amber };
        }
        public override void Tick(float dt)
        {
            if (HudState.Zombies && !_big && _root.anchoredPosition.y != -78 - BossPlate.Room) _root.anchoredPosition = new Vector2(0, -78 - BossPlate.Room); _t += dt; if (_queue.Count > 0 && _t >= _hold + 0.2f) { var e = _queue.Dequeue(); Lay(e); _t = 0; _hold = _big ? 2.8f : e.Seconds > 0f ? e.Seconds : e.Kind == AnnounceKind.Info ? 1.8f : 2.2f; _least = e.Seconds > 0f ? 0.8f * e.Seconds : 0.9f; }
            var a = Ease.Ramp(_t, 0, 0.10f) * (1 - Ease.Ramp(_t, _hold, _hold + 0.2f)); _fade.Alpha(a); if (a <= 0 || _t > 0.5f) return;
            var k = 1 - Ease.Out(_t / 0.22f); var d = _half + (_big ? 150 : 60) * k; var hair = _big ? 70 : 0; var post = _big ? new Vector2(90, 7) : new Vector2(30, 5);
            if (_big) { _hl.Place(Ui.Center, new Vector2(-d, 0), new Vector2(hair, 1.6f), Ui.Right); _hr.Place(Ui.Center, new Vector2(d, 0), new Vector2(hair, 1.6f), Ui.Left); } _pl.Place(Ui.Center, new Vector2(-d - hair, 0), post, Ui.Right); _pr.Place(Ui.Center, new Vector2(d + hair, 0), post, Ui.Left);
        }
    }
}
