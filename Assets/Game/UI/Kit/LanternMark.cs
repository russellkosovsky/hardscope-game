using UnityEngine;

namespace Hardscope
{
    /// <summary>A small lantern made of plain shapes: golden on the card of a map whose secret is solved, and on the HUD as the sign of the Ember.</summary>
    public class LanternMark
    {
        public readonly RectTransform Root; readonly Shape[] _metal; readonly Shape _flame, _core;
        public LanternMark(Transform parent, Vector2 corner, Vector2 at, float height, Color metal)
        {
            var u = height / 100f; Root = Ui.Rect(parent, "Lantern", corner, at, new Vector2(64, 100) * u, Ui.Center); Shape Bar(string n, float x, float y, float w, float h, float r = 0) { var s = Ui.Box(Root, n, metal, r * u); s.Place(Ui.Bottom, new Vector2(x, y) * u, new Vector2(w, h) * u, Ui.Center); return s; }
            var ring = Ui.Ring(Root, "Ring", metal, 5 * u); ring.Place(Ui.Bottom, new Vector2(0, 88) * u, new Vector2(24, 24) * u, Ui.Center);
            _metal = new[] { ring, Bar("Cap", 0, 74, 26, 9, 3), Bar("Roof", 0, 66, 46, 7, 2), Bar("Left", -19, 38, 5, 52), Bar("Right", 19, 38, 5, 52), Bar("Foot", 0, 8, 52, 9, 2) };
            _flame = Bar("Flame", 0, 32, 17, 28, 8.5f); _core = Bar("Core", 0, 28, 8, 14, 4); Light(1f);
        }
        /// <summary>0 cold, 1 burning.</summary>
        public void Light(float k) { _flame.color = Color.Lerp(new Color(0.35f, 0.16f, 0.08f, 0.8f), new Color(1f, 0.56f, 0.14f), k); _core.color = new Color(1f, 0.93f, 0.7f, k); }
        public void Tint(Color c) { foreach (var s in _metal) if (s.color != c) s.color = c; }
    }
}
