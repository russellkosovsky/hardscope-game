using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>One vector shape: box (rounded, bordered, soft), arc or ring, snapped line, or gradient. All shapes share a material and batch.</summary>
    public class Shape : MaskableGraphic
    {
        public enum Kind { Box = 0, Arc = 1, Snapped = 2, Gradient = 3 }
        [SerializeField] Kind _kind; [SerializeField] float _radius, _border, _soft, _thickness = 2, _start, _length = 7, _fade, _rim; [SerializeField] Color _second = Color.clear; [SerializeField] bool _vertical;

        public Kind Type { get => _kind; set { if (_kind == value) return; _kind = value; SetVerticesDirty(); } }
        public float Radius { get => _radius; set => Set(ref _radius, value); }
        public float Border { get => _border; set => Set(ref _border, value); }
        /// <summary>Fades the edge inwards over this many units: soft plates behind text.</summary>
        public float Soft { get => _soft; set => Set(ref _soft, value); }
        public float Thickness { get => _thickness; set => Set(ref _thickness, value); }
        /// <summary>Arc start in radians, clockwise from the top.</summary>
        public float Start { get => _start; set => Set(ref _start, value); }
        /// <summary>Arc length in radians. 2 pi or more is a full ring.</summary>
        public float Length { get => _length; set => Set(ref _length, value); }
        public float Fade { get => _fade; set => Set(ref _fade, value); }
        /// <summary>Darkness of a thin rim around a line, so that it still shows over sand and sky.</summary>
        public float Rim { get => _rim; set => Set(ref _rim, value); }
        public bool Vertical { get => _vertical; set { if (_vertical == value) return; _vertical = value; SetVerticesDirty(); } }
        /// <summary>Border colour, or the far end of a gradient (right, or top when Vertical).</summary>
        public Color Second { get => _second; set { if (_second == value) return; _second = value; SetVerticesDirty(); } }
        void Set(ref float f, float v) { if (Mathf.Approximately(f, v)) return; f = v; SetVerticesDirty(); }

        public override Material defaultMaterial => UiTheme.I ? UiTheme.I.shape : base.defaultMaterial;
        public override Texture mainTexture => Texture2D.whiteTexture;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var r = GetPixelAdjustedRect(); if (color.a <= 0 && _second.a <= 0) return;
            if (_rim > 0 && _kind == Kind.Snapped) Snapped(vh, r.center, r.size + Vector2.one * (2 * Pixel(canvas)), new Color(0, 0, 0, _rim * color.a));
            var p = new Vector4(_kind == Kind.Arc ? _thickness : _kind == Kind.Gradient ? _vertical ? 1 : 0 : _radius, _border, (int)_kind, _soft);
            Quad(vh, r.center, r.size * 0.5f, color, p, _second, new Vector3(_start, _length, _fade));
        }

        /// <summary>About one unit, in whole pixels.</summary>
        public static float Pixel(Canvas c) { var s = c ? c.scaleFactor : 1; return Mathf.Max(1, Mathf.Round(s)) / s; }

        static readonly UIVertex[] Q = new UIVertex[4];
        /// <summary>Adds one shape to any mesh that uses the shape material. axis turns the quad (cos, sin).</summary>
        public static void Quad(VertexHelper vh, Vector2 centre, Vector2 half, Color c, Vector4 param, Color second, Vector3 arc, Vector2? axis = null)
        {
            var pad = param.z == 2 || param.z == 3 ? 0f : 1.5f; var ax = axis ?? new Vector2(1, 0); var ay = new Vector2(-ax.y, ax.x); var flat = c; flat.a = 1; var lin = second.linear; var uv3 = new Vector4(arc.x, arc.y, arc.z, c.a);
            for (var i = 0; i < 4; i++)
            {
                var s = new Vector2(i == 0 || i == 1 ? -1 : 1, i == 0 || i == 3 ? -1 : 1); var o = new Vector2(s.x * (half.x + pad), s.y * (half.y + pad)); var v = UIVertex.simpleVert;
                v.position = centre + ax * o.x + ay * o.y; v.color = flat; v.uv0 = new Vector4(o.x, o.y, half.x, half.y); v.uv1 = param; v.uv2 = lin; v.uv3 = uv3; Q[i] = v;
            }
            var n = vh.currentVertCount; for (var i = 0; i < 4; i++) vh.AddVert(Q[i]); vh.AddTriangle(n, n + 1, n + 2); vh.AddTriangle(n + 2, n + 3, n);
        }
        public static void Snapped(VertexHelper vh, Vector2 centre, Vector2 size, Color c) => Quad(vh, centre, size * 0.5f, c, new Vector4(0, 0, 2, 0), Color.clear, Vector3.zero);
        public static void Box(VertexHelper vh, Vector2 centre, Vector2 size, Color c, float radius = 0, float border = 0, Color edge = default, Vector2? axis = null) => Quad(vh, centre, size * 0.5f, c, new Vector4(radius, border, 0, 0), edge, Vector3.zero, axis);
        public static void Arc(VertexHelper vh, Vector2 centre, float radius, float thickness, Color c, float start = 0, float length = 7, float fade = 0) => Quad(vh, centre, Vector2.one * (radius + thickness * 0.5f), c, new Vector4(thickness, 0, 1, 0), Color.clear, new Vector3(start, length, fade));
    }
}
