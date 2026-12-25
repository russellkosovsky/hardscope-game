using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>One of the four small places under a gun in the class editor. Shows what is on it, a plus while there is nothing, and hardly anything when this gun takes nothing there.</summary>
    public class GearCell
    {
        public readonly MenuEntry Item; readonly TextMeshProUGUI _label; readonly Image _icon; readonly RawImage _paint; readonly Shape _post; readonly RectTransform _plus; readonly Shape _new;
        public GearCell(Transform parent, string name, string label, Vector2 at, Vector2 size, Action click, Action focused)
        {
            var r = Ui.Rect(parent, name, Ui.TopLeft, at, size); var plate = Ui.Box(r, "Plate", Style.Ink.A(0.5f), 3); plate.Fill(); _post = Ui.Line(r, "Post", Style.Amber); _post.Place(Ui.BottomLeft, Vector2.zero, new Vector2(size.x, 5));
            _label = Ui.Text(r, "Slot", label, 16, Style.Steel, Face.Text, TextAlignmentOptions.Capline); _label.Place(Ui.Top, new Vector2(0, -8), new Vector2(size.x, 18));
            _icon = Ui.Add<Image>(r, "Icon", Style.Paper); _icon.preserveAspect = true; _icon.Place(Ui.Top, new Vector2(0, -28), new Vector2(30, 30)); _paint = Ui.Add<RawImage>(r, "Paint", Color.white); _paint.Place(Ui.Top, new Vector2(0, -31), new Vector2(52, 24));
            _plus = Ui.Rect(r, "Plus", Ui.Top, new Vector2(0, -36), new Vector2(14, 14)); Ui.Line(_plus, "Across", Style.Faint).Place(Ui.Center, Vector2.zero, new Vector2(14, 2)); Ui.Line(_plus, "Down", Style.Faint).Place(Ui.Center, Vector2.zero, new Vector2(2, 14));
            _new = Ui.Mark(r, Ui.TopRight, new Vector2(-9, -11)); _new.enabled = false;
            Item = MenuEntry.Make(r, click); Item.Focused = () => { plate.color = Style.Paper.A(0.2f); focused(); }; Item.Blurred = () => plate.color = Style.Ink.A(0.5f);
        }
        public void Show(bool fits, Sprite icon, Texture paint, string words, bool open)
        {
            Item.interactable = fits; Open(open); _icon.SetSprite(icon); _paint.texture = paint; _paint.enabled = paint; _plus.Show(fits && !icon && !paint); Item.Help = words;
        }
        public bool New { set => _new.enabled = value; }
        /// <summary>Whether its list is the one beside it.</summary>
        public void Open(bool on) { _post.enabled = on; _label.color = !Item.interactable ? Style.Faint.A(0.45f) : on ? Style.Paper : Style.Steel; }
    }
}
