using UnityEngine;

namespace Hardscope
{
    /// <summary>The Ember, under the ammunition: a lantern in a ring that fills while it gathers heat, and its key as soon as it is ready. Only there when the player has it.</summary>
    public class EmberPart : HudPart
    {
        readonly RectTransform _root; readonly LanternMark _lamp; readonly Shape _ring; readonly KeyHint _key; float _shown = -1f, _readyAt = -9f;
        public EmberPart(RectTransform parent)
        {
            _root = Ui.Rect(parent, "Ember", Ui.BottomRight, new Vector2(-Style.Margin, 64), new Vector2(74, 74), Ui.BottomRight); var back = Ui.Ring(_root, "Back", Style.Ink.A(0.6f), 6); back.Place(Ui.Center, Vector2.zero, new Vector2(72, 72), Ui.Center); _ring = Ui.Ring(_root, "Heat", Style.Amber, 4); _ring.Place(Ui.Center, Vector2.zero, new Vector2(70, 70), Ui.Center);
            _lamp = new LanternMark(_root, Ui.Center, Vector2.zero, 44, Style.Bone); _key = new KeyHint(_root, 30); _key.Rect.Place(Ui.Left, new Vector2(-12, 0), new Vector2(30, 30), Ui.Right); _root.Show(false);
        }
        public override void Clear() { _shown = -1f; _root.Show(false); }
        public override void Tick(float dt)
        {
            var e = HudState.Ember; var has = HudState.Zombies && e >= 0f; _root.Show(has); if (!has) { _shown = -1f; return; } var ready = e >= 1f; if (ready && _shown < 1f) _readyAt = Time.time;
            if (e != _shown) { _shown = e; _ring.Length = Mathf.PI * 2 * e; _ring.color = ready ? Style.Gold : Style.Bone.A(0.7f); _lamp.Light(ready ? 1f : e * 0.5f); _lamp.Tint(ready ? Style.Gold : Style.Bone.A(0.65f)); _key.Rect.Show(ready); if (ready) _key.Set("tactical"); }
            var s = Mathf.LerpUnclamped(1.5f, 1f, Ease.Back((Time.time - _readyAt) / 0.3f)); _lamp.Root.localScale = new Vector3(s, s, 1);
        }
    }
}
