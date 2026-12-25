using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>A map as a picture with its name on it. Takes whatever size it is given; the picture fills it, with its middle in the part that the words leave free.</summary>
    public class MapCard
    {
        public readonly RectTransform Root; public readonly MenuEntry Item; readonly Shape _frame, _mark, _new; readonly string _scene; bool _picked;
        public MapCard(Transform parent, MapEntry map, Action click)
        {
            _scene = map.scene; Root = Ui.Rect(parent, map.scene); Ui.Box(Root, "Back", new Color(0.09f, 0.10f, 0.105f)).Fill();
            if (map.preview) { var clip = Ui.Fill(Ui.Rect(Root, "Clip")); clip.gameObject.AddComponent<RectMask2D>(); var free = Ui.Fill(Ui.Rect(clip, "Free"), 0, 0, 0, -60); var i = Ui.Add<Image>(free, "Picture", Color.white); i.sprite = map.preview; i.Place(Ui.Center, Vector2.zero, Vector2.zero); var f = i.gameObject.AddComponent<AspectRatioFitter>(); f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; f.aspectRatio = Play.Shape(map.preview); }
            const float caption = 100; // the words stand on calm ground, however bright the picture
            var calm = Ui.Line(Root, "Calm", Style.Ink.A(0.94f)); calm.Fill(); calm.rectTransform.anchorMax = new Vector2(1, 0); calm.rectTransform.offsetMax = new Vector2(0, caption); var g = Ui.Gradient(Root, "Shade", Style.Ink.A(0.94f), Style.Ink.A(0), true); g.Fill(); g.rectTransform.anchorMax = new Vector2(1, 0); g.rectTransform.offsetMin = new Vector2(0, caption); g.rectTransform.offsetMax = new Vector2(0, caption + 70);
            var n = Ui.Text(Root, "Name", map.displayName, 34, Style.Paper, Face.Display); n.Fill(18, 62, 12); n.rectTransform.anchorMax = new Vector2(1, 0); n.rectTransform.offsetMax = new Vector2(-12, 98);
            var d = Ui.Text(Root, "Line", map.description, 19, Style.Steel, Face.Text, TextAlignmentOptions.TopLeft); d.textWrappingMode = TextWrappingModes.Normal; d.overflowMode = TextOverflowModes.Ellipsis; d.rectTransform.anchorMin = Vector2.zero; d.rectTransform.anchorMax = new Vector2(1, 0); d.rectTransform.offsetMin = new Vector2(18, 8); d.rectTransform.offsetMax = new Vector2(-12, 58);
            if (map.zombies && GameSettings.Data.zmSecrets.Contains(map.scene)) new LanternMark(Root, Ui.BottomRight, new Vector2(-34, 78), 48, Style.Gold);   // its secret is solved
            _new = Ui.Box(Root, "New", Style.Amber); _new.Place(Ui.TopLeft, new Vector2(18, -18), new Vector2(78, 34)); var word = Ui.Text(_new.transform, "Word", "NEW", 22, Style.Ink, Face.Display, TextAlignmentOptions.Capline); word.Fill(); Fresh();
            _frame = Ui.Box(Root, "Frame", Color.clear, 0, 2, Style.Paper.A(0.25f)); _frame.Fill(); _mark = Ui.Line(Root, "Picked", Style.Amber); _mark.rectTransform.anchorMin = Ui.BottomLeft; _mark.rectTransform.anchorMax = Ui.BottomRight; _mark.rectTransform.pivot = Ui.Bottom; _mark.rectTransform.offsetMin = Vector2.zero; _mark.rectTransform.offsetMax = new Vector2(0, 6); _mark.enabled = false; Item = MenuEntry.Make(Root, click); Item.Focused = Paint; Item.Blurred = Paint;
        }
        /// <summary>Says "NEW" as long as nobody has played it on this Mac. Pages call it whenever they open.</summary>
        public void Fresh() => _new.gameObject.SetActive(Play.IsNew(_scene));
        public bool Picked { set { _picked = value; Paint(); } }
        void Paint() { _mark.enabled = _picked; _frame.Border = Item.HasFocus ? 3 : 2; _frame.Second = Item.HasFocus ? Style.Paper : Style.Paper.A(0.25f); }
    }
}
