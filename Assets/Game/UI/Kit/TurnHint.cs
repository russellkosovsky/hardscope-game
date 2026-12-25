using UnityEngine;

namespace Hardscope
{
    /// <summary>The two keys that turn from tab to tab. Shown only while keys or a gamepad drive the menu: a pointer presses the tab itself.</summary>
    public class TurnHint
    {
        readonly RectTransform _root; readonly KeyHint _a, _b;
        public TurnHint(Transform parent, Vector2 at) { _root = Ui.Rect(parent, "Turn", Ui.TopLeft, at, new Vector2(100, 28)); _a = new KeyHint(_root, 28); _b = new KeyHint(_root, 28); _a.Tint(Style.Steel); _b.Tint(Style.Steel); Tick(); }
        public void Hide() => _root.Show(false);
        public void Tick() { var on = MenuEntry.ByKeys || InputHints.Device == Device.Gamepad; _root.Show(on); if (!on) return; if (_a.Set("menu_previous") | _b.Set("menu_next")) _b.Rect.anchoredPosition = new Vector2(_a.Width + 8, 0); }
    }
}
