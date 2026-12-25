using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Everyone whose work is in the game, with licences and links, from the list the asset tools keep. Sharing the game requires this page.</summary>
    public class CreditsScreen : MenuScreen
    {
        ScrollList _list; float _speed;
        protected override void Build()
        {
            Header("Credits"); _list = ScrollList.Make(Root, "List"); ((RectTransform)_list.transform).Fill(M, 118, M - 14, 176); var file = Resources.Load<TextAsset>("Credits"); var y = 10f; float third = 0;
            void Line(string s, float size, Color c, Face f, float gap) { var t = Ui.Text(_list.Content, "Line", s, size, c, f, TextAlignmentOptions.TopLeft); t.textWrappingMode = TextWrappingModes.Normal; var r = t.rectTransform; r.anchorMin = new Vector2(0, 1); r.anchorMax = Vector2.one; r.pivot = Ui.TopLeft; r.offsetMin = new Vector2(0, 0); r.offsetMax = new Vector2(-40, 0); var h = t.GetPreferredValues(s, third, 0).y; r.anchoredPosition = new Vector2(0, -y); r.sizeDelta = new Vector2(-40, h); y += h + gap; }
            Canvas.ForceUpdateCanvases(); third = Mathf.Max(800, ((RectTransform)_list.transform).rect.width - 70); if (!file) { Line("The list of credits is missing from this build.", 26, Style.Foe, Face.Text, 0); return; }
            // "# heading", "@ author", then one line per work.
            foreach (var raw in file.text.Split('\n')) { var s = raw.TrimEnd(); if (s.Length == 0) continue; if (s[0] == '#') { y += 28; Line(s.Substring(2), 38, Style.Paper, Face.Display, 8); } else if (s[0] == '@') { y += 10; Line(s.Substring(2), 25, Style.Amber, Face.Text, 3); } else Line(s, 20, Style.Steel, Face.Text, 3); }
            _list.Height = y + 60; First = Root.GetComponentInChildren<MenuEntry>();
        }
        protected override void OnShow() => _list.Top();
        /// <summary>Without a pointer: hold up or down, and it picks up speed.</summary>
        public override void Tick(float dt) { var y = Host.Stick.y; if (Mathf.Abs(y) < 0.4f) { _speed = 300; return; } _speed = Mathf.Min(_speed + 1400 * dt, 6000); _list.Offset -= Mathf.Sign(y) * _speed * dt; }
    }
}
