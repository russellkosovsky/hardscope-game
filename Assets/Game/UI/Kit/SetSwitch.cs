using System;
using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>"Default" and "Custom" beside the title of a page: which five of the player's classes it shows.</summary>
    public class SetSwitch
    {
        static readonly string[] Names = { "Default", "Custom" }; public readonly MenuEntry[] Items = new MenuEntry[2]; readonly TextMeshProUGUI[] _texts = new TextMeshProUGUI[2]; readonly Shape[] _posts = new Shape[2]; readonly RectTransform _root; int _on;
        public SetSwitch(Transform page, Vector2 at, Action<int> pick)
        {
            _root = Ui.Rect(page, "Sets", Ui.TopLeft, at, new Vector2(280, 50));
            for (var i = 0; i < 2; i++) { var k = i; var r = Ui.Rect(_root, Names[i], Ui.TopLeft, new Vector2(i * 136, 0), new Vector2(130, 50)); _texts[i] = Ui.Text(r, "Set", Names[i], 25, Style.Steel); _texts[i].Fill(4); _posts[i] = Ui.Line(r, "Line", Style.Paper); _posts[i].Place(Ui.BottomLeft, new Vector2(4, 4), new Vector2(110, 3)); var m = Items[i] = MenuEntry.Make(r, () => pick(k)); m.Focused = m.Blurred = Paint; }
        }
        public void Show(bool on) => _root.Show(on);
        public void Set(int on) { _on = on; Paint(); }
        void Paint() { for (var i = 0; i < 2; i++) { _posts[i].enabled = i == _on; _texts[i].color = i == _on || Items[i].HasFocus ? Style.Paper : Style.Steel; } }
    }
}
