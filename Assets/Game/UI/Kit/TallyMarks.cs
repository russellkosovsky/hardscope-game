using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>The zombies round counter: strokes in fives up to ten, brushed figures after that. Progress draws the newest mark on.</summary>
    public class TallyMarks : MaskableGraphic
    {
        int _value; float _progress = 1, _fresh, _sweep = 1;
        public int Value { get => _value; set { if (_value == value) return; _value = value; SetVerticesDirty(); } }
        public float Progress { get => _progress; set { if (Mathf.Approximately(_progress, value)) return; _progress = value; SetVerticesDirty(); } }
        public float Fresh { get => _fresh; set { if (Mathf.Approximately(_fresh, value)) return; _fresh = value; SetVerticesDirty(); } }
        /// <summary>Below 1 the whole number is being painted, stroke after stroke.</summary>
        public float Sweep { get => _sweep; set { if (Mathf.Approximately(_sweep, value)) return; _sweep = value; SetVerticesDirty(); } }
        /// <summary>How many strokes (or figures) the number has, and how far one of them is while the whole is painted: they overlap a little.</summary>
        public int Strokes => _value > 10 ? Digits(_value) : _value;
        float Painted(int i) { if (_sweep >= 1f) return 1f; var n = Strokes; var each = Mathf.Max(1f / n, 0.24f); return Mathf.Clamp01((_sweep - (n < 2 ? 0f : i * (1f - each) / (n - 1))) / each); }
        /// <summary>Where the marks end, in units from the left edge.</summary>
        public float Width { get { var h = rectTransform.rect.height; if (_value > 10) return h * 0.66f * Digits(_value); var g = (_value - 1) / 5; var k = _value - g * 5; return _value <= 0 ? 0 : g * h * 1.04f + (k >= 5 ? h * 0.98f : 0.22f * h * k + 0.08f * h); } }
        static int Digits(int v) => v < 100 ? 2 : v < 1000 ? 3 : 4;
        public override Material defaultMaterial => UiTheme.I ? UiTheme.I.tally : base.defaultMaterial;
        public override Texture mainTexture => UiTheme.I ? UiTheme.I.strokes : Texture2D.blackTexture;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (_value <= 0) return; var r = rectTransform.rect; var h = r.height;
            if (_value > 10)
            {
                var n = Digits(_value); var v = _value; for (var i = n - 1; i >= 0; i--, v /= 10) Cell(vh, v % 10, new Rect(r.x - h * 0.1f + i * h * 0.66f, r.y - h * 0.1f, h * 1.2f, h * 1.2f), Mathf.Clamp01(_progress * n - i) * Painted(i), _fresh);
                return;
            }
            for (var i = 0; i < _value; i++)
            {
                var g = i / 5; var k = i % 5; var last = i == _value - 1; var x = r.x + g * h * 1.04f; var p = (last ? _progress : 1) * Painted(i); var f = last ? _fresh : 0;
                if (k < 4) Cell(vh, 10 + (k + g * 2) % 4, new Rect(x + h * (0.22f * k - 0.42f), r.y - h * (0.10f + 0.02f * ((k * 7 + g * 3) % 3)), h * 1.2f, h * 1.2f), p, f);
                else Cell(vh, 14, new Rect(x - h * 0.08f, r.y - h * 0.02f, h * 1.06f, h * 1.06f), p, f);
            }
        }
        void Cell(VertexHelper vh, int cell, Rect r, float shown, float fresh)
        {
            if (shown <= 0) return; var u = cell % 4 * 0.25f; var w = 0.75f - cell / 4 * 0.25f; var n = vh.currentVertCount;
            for (var i = 0; i < 4; i++) { var x = i > 1 ? 1f : 0f; var y = i == 1 || i == 2 ? 1f : 0f; var v = UIVertex.simpleVert; v.color = color; v.position = new Vector2(r.x + r.width * x, r.y + r.height * y); v.uv0 = new Vector2(u + 0.25f * (x * 0.996f + 0.002f), w + 0.25f * (y * 0.996f + 0.002f)); v.uv1 = new Vector4(shown, fresh, 0, 0); vh.AddVert(v); }
            vh.AddTriangle(n, n + 1, n + 2); vh.AddTriangle(n + 2, n + 3, n);
        }
    }
}
