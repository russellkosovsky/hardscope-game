using System;
using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Setting rows: a label, a control on the right, and one plain line of help shown while the row has the focus.</summary>
    public static class Rows
    {
        public const float H = 64;
        public class Row { public RectTransform Root; public MenuEntry Item; public TextMeshProUGUI Label; public Action Refresh; public RectTransform Side; }

        public static Row Base(Transform parent, float y, string label, string help, Action<string> showHelp, float side = 0.46f)
        {
            var r = Ui.Rect(parent, label); r.anchorMin = new Vector2(0, 1); r.anchorMax = Vector2.one; r.pivot = Ui.TopLeft; r.anchoredPosition = new Vector2(0, -y); r.sizeDelta = new Vector2(-14, H - 4); var plate = Ui.Box(r, "Plate", Style.Paper.A(0f), 3); plate.Fill(); var post = Ui.Line(r, "Post", Style.Amber); post.Place(Ui.Left, Vector2.zero, new Vector2(0, H - 4), Ui.Left); var hair = Ui.Line(r, "Hair", Style.Paper.A(0.12f)); hair.Place(Ui.BottomLeft, new Vector2(0, -2), new Vector2(0, 1.2f)); hair.rectTransform.anchorMax = Ui.BottomRight;
            var t = Ui.Text(r, "Label", label, 25, Style.Paper, Face.Text, TextAlignmentOptions.CaplineLeft); t.Fill(24); var s = Ui.Rect(r, "Side"); s.anchorMin = new Vector2(side, 0); s.anchorMax = Vector2.one; s.offsetMin = Vector2.zero; s.offsetMax = new Vector2(-16, 0);
            var m = MenuEntry.Make(r); m.Help = help; m.Focused = () => { plate.color = Style.Paper.A(0.10f); post.rectTransform.sizeDelta = new Vector2(7, H - 4); showHelp?.Invoke(help); var list = r.GetComponentInParent<ScrollList>(); if (list && MenuEntry.ByKeys) list.Reveal(r); }; m.Blurred = () => { plate.color = Style.Paper.A(0f); post.rectTransform.sizeDelta = new Vector2(0, H - 4); }; return new Row { Root = r, Item = m, Label = t, Side = s };
        }

        /// <summary>Two to five options side by side; press the one you want. Left and right step through them.</summary>
        public static Row Options(Transform parent, float y, string label, string help, string[] names, Func<int> get, Action<int> set, Action<string> showHelp)
        {
            var row = Base(parent, y, label, help, showHelp); var n = names.Length; var cells = new Shape[n]; var texts = new TextMeshProUGUI[n]; var hover = -1;
            void Paint() { var v = get(); for (var i = 0; i < n; i++) { var on = i == v; cells[i].color = on ? Style.Paper : i == hover ? Style.Paper.A(0.22f) : Style.Ink.A(0.45f); texts[i].color = on ? Style.Ink : i == hover ? Style.Paper : Style.Steel; } }
            for (var i = 0; i < n; i++)
            {
                var k = i; var c = Ui.Rect(row.Side, names[i]); c.anchorMin = new Vector2(i / (float)n, 0.5f); c.anchorMax = new Vector2((i + 1) / (float)n, 0.5f); c.offsetMin = new Vector2(2, -22); c.offsetMax = new Vector2(-2, 22); cells[i] = Ui.Box(c, "Cell", Color.clear, 2); cells[i].Fill(); texts[i] = Ui.Text(c, "Name", names[i], 21, Style.Steel, Face.Text, TextAlignmentOptions.Capline); texts[i].Fill();
                Tap.Make(c, () => { if (get() == k) return; set(k); row.Item.Tick(); Paint(); }, h => { hover = h ? k : hover == k ? -1 : hover; Paint(); });
            }
            row.Item.Adjust = right => { var v = Mathf.Clamp(get() + (right ? 1 : -1), 0, n - 1); if (v != get()) { set(v); Paint(); } return true; }; row.Item.Click = () => { set((get() + 1) % n); Paint(); }; row.Refresh = Paint; Paint(); return row;
        }
        public static Row Toggle(Transform parent, float y, string label, string help, Func<bool> get, Action<bool> set, Action<string> showHelp) => Options(parent, y, label, help, new[] { "Off", "On" }, () => get() ? 1 : 0, v => set(v == 1), showHelp);

        /// <summary>A mil scale with one mark per step. Press anywhere on it, or the step buttons at its ends; nothing has to be dragged.</summary>
        public static Row Scale(Transform parent, float y, string label, string help, float min, float max, float step, Func<float> get, Action<float> set, Func<float, string> show, Action<string> showHelp)
        {
            var row = Base(parent, y, label, help, showHelp); var steps = Mathf.RoundToInt((max - min) / step); var marks = Mathf.Min(steps, 40); var s = row.Side; var value = Ui.Text(s, "Value", "", 26, Style.Paper, Face.Text, TextAlignmentOptions.CaplineRight); value.Place(Ui.Right, Vector2.zero, new Vector2(110, 30));
            var bar = Ui.Rect(s, "Bar"); bar.anchorMin = new Vector2(0, 0); bar.anchorMax = Vector2.one; bar.offsetMin = new Vector2(56, 0); bar.offsetMax = new Vector2(-178, 0); var ticks = Ui.Add<Ticks>(bar, "Marks", Style.Paper); ticks.Off = Style.Paper.A(0.25f); ticks.MarkWidth = 2.4f; ticks.Shape01(1, 0.6f, 5); ticks.rectTransform.anchorMin = new Vector2(0, 0.5f); ticks.rectTransform.anchorMax = new Vector2(1, 0.5f); ticks.rectTransform.offsetMin = new Vector2(0, -11); ticks.rectTransform.offsetMax = new Vector2(0, 11); var fit = bar.gameObject.AddComponent<ScaleFit>(); var caret = Ui.Line(bar, "Caret", Style.Amber); caret.Place(Ui.Left, Vector2.zero, new Vector2(5, 38), Ui.Center); fit.Ticks = ticks; fit.Count = marks; fit.Caret = caret.rectTransform;
            void Paint() { var v = get(); var f = Mathf.InverseLerp(min, max, v); fit.Value = f; value.text = show != null ? show(v) : v.ToString("0.##"); }
            void To(float v) { v = Mathf.Clamp(min + Mathf.Round((v - min) / step) * step, min, max); if (Mathf.Abs(v - get()) < step * 0.25f) return; set(v); Paint(); Services.Audio.Play2D(Cues.UiHover, 0.8f); Trackpad.Haptic(HapticKind.UiHover); }
            Tap.Make(bar, null).At = f => To(Mathf.Lerp(min, max, f)); StepButton(s, "−", Ui.Left, 0, () => To(get() - step)); StepButton(s, "+", Ui.Right, -122, () => To(get() + step));
            row.Item.Adjust = right => { To(get() + (right ? step : -step)); return true; }; row.Refresh = Paint; Paint(); return row;
        }
        static void StepButton(Transform parent, string sign, Vector2 anchor, float x, Action click)
        {
            var r = Ui.Rect(parent, sign, anchor, new Vector2(x, 0), new Vector2(46, 46)); var b = Ui.Box(r, "Plate", Style.Ink.A(0.45f), 3, 1.4f, Style.Paper.A(0.22f)); b.Fill(); var h = Ui.Line(r, "Bar", Style.Paper); h.Place(Ui.Center, Vector2.zero, new Vector2(16, 2.6f)); if (sign == "+") { var v = Ui.Line(r, "Bar2", Style.Paper); v.Place(Ui.Center, Vector2.zero, new Vector2(2.6f, 16)); } Tap.Make(r, click, on => b.color = on ? Style.Paper.A(0.24f) : Style.Ink.A(0.45f));
        }
        public static Row Action(Transform parent, float y, string label, string help, string button, Action click, Action<string> showHelp)
        {
            var row = Base(parent, y, label, help, showHelp); var r = Ui.Rect(row.Side, "Button", Ui.Right, Vector2.zero, new Vector2(250, 46)); var b = Ui.Box(r, "Plate", Style.Ink.A(0.45f), 3, 1.4f, Style.Paper.A(0.35f)); b.Fill(); var t = Ui.Text(r, "Label", button, 22, Style.Paper, Face.Text, TextAlignmentOptions.Capline); t.Fill(); Tap.Make(r, () => { row.Item.Tick(); click(); }, on => b.color = on ? Style.Paper.A(0.24f) : Style.Ink.A(0.45f)); row.Item.Click = click; return row;
        }
    }
}
