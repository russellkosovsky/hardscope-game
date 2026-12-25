using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>Bottom left: the rewards for kills in a row, each over a line that fills on the way to it. Not there most of the time: a kill brings it up for a moment, it stays while the next reward is one kill away, and a reward that is ready waits there with the key that calls it.</summary>
    public class StreakScale : HudPart
    {
        class Slot { public RectTransform Root; public CanvasGroup Fade; public Image Icon; public TextMeshProUGUI Need; public KeyHint Key; public Shape Bar; public string Id; public int Needed; public bool Ready; public float Pop, Full; }
        const float Step = 60f, Line = 42f, IconSize = 38f, Told = 3.2f; static readonly string[] Keys = { "streak1", "streak2", "streak3", "streak4" };
        readonly RectTransform _root; readonly CanvasGroup _shade; readonly List<Slot> _slots = new(); int _kills = -1, _count; float _until = -99;
        public StreakScale(RectTransform parent)
        {
            _root = Ui.Rect(parent, "Streak", Ui.BottomLeft, new Vector2(Style.Margin, Style.Margin), new Vector2(240, 80)); var shade = Ui.Rect(_root, "Shade", Ui.BottomLeft, Vector2.zero, Vector2.zero); _shade = shade.Fader(); _shade.alpha = 0; Ui.Shade(shade, "Ground", 0.6f, Ui.BottomLeft, new Vector2(60, 0), new Vector2(330, 170));
        }
        public override void Clear() { _count = 0; _kills = -1; _until = -99; foreach (var v in _slots) v.Fade.alpha = 0; _shade.alpha = 0; }

        public override void Tick(float dt)
        {
            var s = HudState.Streaks; var on = s.Count > 0 && !HudState.Zombies; _root.Show(on); if (!on) { _count = 0; return; } if (s.Count != _count || Moved(s)) Layout(s);
            if (HudState.StreakKills != _kills) { if (_kills >= 0 && HudState.StreakKills > _kills) _until = Time.time + Told; _kills = HudState.StreakKills; }
            var from = 0; var next = 999; foreach (var x in s) if (x.Needed <= _kills) from = Mathf.Max(from, x.Needed); else next = Mathf.Min(next, x.Needed); var up = HudState.Alive && (Time.time < _until || _kills > 0 && next - _kills == 1); var any = false;
            for (var i = 0; i < _slots.Count && i < s.Count; i++)
            {
                var v = _slots[i]; if (v.Ready != s[i].Ready) { v.Ready = s[i].Ready; if (v.Ready) { v.Pop = 1; _until = Time.time + Told; } Paint(v); } if (v.Ready) v.Key.Set(Keys[Mathf.Min(i, 3)]);
                if (v.Pop > 0) { v.Pop = Mathf.MoveTowards(v.Pop, 0, dt / 0.35f); var k = 1 + 0.5f * Ease.In(v.Pop); v.Icon.rectTransform.localScale = new Vector3(k, k, 1); }
                var show = up || v.Ready && HudState.Alive; any |= show; v.Fade.Alpha(Mathf.MoveTowards(v.Fade.alpha, show ? 1 : 0, dt / (show ? 0.12f : 0.4f)));
                var full = v.Ready || v.Needed <= _kills ? 1 : v.Needed == next ? Mathf.Clamp01((_kills - from) / (float)(next - from)) : 0; if (full != v.Full) { v.Full = Mathf.Abs(full - v.Full) < 0.01f ? full : Smooth.Damp(v.Full, full, 0.05f, dt); v.Bar.rectTransform.sizeDelta = new Vector2(Line * v.Full, 4); v.Bar.enabled = v.Full > 0.01f; }
            }
            _shade.Alpha(Mathf.MoveTowards(_shade.alpha, any ? 1 : 0, dt / (any ? 0.12f : 0.4f)));
        }
        bool Moved(List<HudState.StreakSlot> s) { for (var i = 0; i < s.Count; i++) if (_slots[i].Needed != s[i].Needed || _slots[i].Id != s[i].Id) return true; return false; }
        void Layout(List<HudState.StreakSlot> s)
        {
            _count = s.Count;
            while (_slots.Count < s.Count)
            {
                var v = new Slot { Root = Ui.Rect(_root, "Reward", Ui.BottomLeft, new Vector2(_slots.Count * Step, 0), new Vector2(Line, 80)) }; v.Fade = v.Root.Fader(); v.Fade.alpha = 0; v.Icon = Ui.Icon(v.Root, "Icon", null, Style.Paper).Edge(); v.Icon.Place(Ui.Bottom, new Vector2(0, 12), new Vector2(IconSize, IconSize));
                var back = Ui.Line(v.Root, "Back", Style.Paper.A(0.35f)).Rimmed(); back.Place(Ui.BottomLeft, Vector2.zero, new Vector2(Line, 4)); v.Bar = Ui.Line(v.Root, "Way", Style.Amber); v.Bar.Place(Ui.BottomLeft, Vector2.zero, new Vector2(0, 4)); v.Bar.enabled = false;
                v.Need = Ui.Text(v.Root, "Need", "", 18, Style.Paper, Face.Text, TextAlignmentOptions.Capline, true); v.Need.Place(Ui.Bottom, new Vector2(0, 56), new Vector2(40, 18)); v.Key = new KeyHint(v.Root, 24); v.Key.Rect.Place(Ui.Bottom, new Vector2(0, 55), new Vector2(24, 24), Ui.Bottom); _slots.Add(v);
            }
            for (var i = 0; i < _slots.Count; i++) { var v = _slots[i]; v.Root.Show(i < s.Count); if (i >= s.Count) continue; v.Id = s[i].Id; v.Needed = s[i].Needed; v.Ready = s[i].Ready; v.Icon.SetIcon(Ui.Id(v.Id)); v.Need.SetText("{0}", v.Needed); Paint(v); }
        }
        static void Paint(Slot v) { v.Icon.color = v.Ready ? Style.Amber : Style.Paper; v.Key.Rect.Show(v.Ready); v.Need.enabled = !v.Ready; }
    }
}
