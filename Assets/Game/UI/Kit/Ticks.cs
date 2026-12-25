using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>
    /// The mil scale: evenly spaced marks with every fifth and tenth longer, like the hash marks in a scope. It is the interface's one signature, used wherever something is counted:
    /// rounds in the magazine, kills towards a streak, steps of a setting. Spacing is whole pixels so it never shimmers.
    /// </summary>
    public class Ticks : MaskableGraphic
    {
        int _count = 10, _lit = 10, _was = -1; float _width = 2, _long = 1f, _short = 0.62f; bool _fromRight, _growDown; int _five = 5; Color _off = new(1, 1, 1, 0.22f); float _spacing, _rim;
        /// <summary>Distance between marks in units after pixel rounding.</summary>
        public float Step { get; private set; } = 1;
        /// <summary>Real things per mark: 1, or 2 and up when they would not fit.</summary>
        public int PerMark { get; private set; } = 1;
        public Color Off { get => _off; set { if (_off == value) return; _off = value; SetVerticesDirty(); } }
        /// <summary>Darkness of a thin rim around every mark, for scales that stand over the world.</summary>
        public float Rim { get => _rim; set { _rim = value; SetVerticesDirty(); } }
        public float MarkWidth { get => _width; set { _width = value; SetVerticesDirty(); } }
        /// <summary>Heights of the major and minor marks, as a share of the rect.</summary>
        public void Shape01(float major, float minor, int every = 5) { _long = major; _short = minor; _five = every; SetVerticesDirty(); }
        /// <summary>Counts from the right edge leftwards (the last round is the one nearest the edge).</summary>
        public bool FromRight { get => _fromRight; set { _fromRight = value; SetVerticesDirty(); } }
        public bool GrowDown { get => _growDown; set { _growDown = value; SetVerticesDirty(); } }
        /// <summary>Fixed spacing in units. 0 fits the marks to the rect.</summary>
        public float Spacing { get => _spacing; set { _spacing = value; SetVerticesDirty(); } }
        /// <summary>The spacing that marks asked for this many units apart will really have.</summary>
        public static float Snap(float spacing, float px) => Mathf.Max(2, Mathf.Floor(spacing * px)) / px;
        /// <summary>was: what to compare with. Marks gained turn green, marks lost turn red. -1 = nothing.</summary>
        public void Set(int count, int lit, int was = -1) { if (count == _count && lit == _lit && was == _was) return; _count = count; _lit = lit; _was = was; SetVerticesDirty(); }
        Color Of(int i) => i < _lit ? _was >= 0 && i >= _was ? Style.Gain.A(color.a) : color : i < _was ? Style.Foe.A(color.a) : _off;

        public override Material defaultMaterial => UiTheme.I ? UiTheme.I.shape : base.defaultMaterial;
        public override Texture mainTexture => Texture2D.whiteTexture;
        float _builtAt; void LateUpdate() { if (canvas && !Mathf.Approximately(_builtAt, canvas.scaleFactor)) SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (_count <= 0) return; var r = rectTransform.rect; var px = canvas ? canvas.scaleFactor : 1f; _builtAt = px; PerMark = 1; var n = _count; float step;
            while (true) { step = _spacing > 0 ? _spacing * px : Mathf.Min(r.width * px / Mathf.Max(1, n), 14 * px); if (step >= 2.6f || _spacing > 0 || n <= 1) break; PerMark++; n = Mathf.CeilToInt(_count / (float)PerMark); }
            step = Mathf.Max(2, Mathf.Floor(step)); var w = Mathf.Clamp(Mathf.Round(_width * px), 1, Mathf.Max(1, step - Mathf.Max(1, Mathf.Round(px)))) / px; step /= px; Step = step;
            var rim = _rim * color.a; for (var pass = rim > 0 ? 0 : 1; pass < 2; pass++) for (var i = 0; i < n; i++) // all rims first, or one would darken the mark beside it
            {
                var major = _five > 0 && (i + 1) % _five == 0; var h = r.height * (major ? _long : _short); var x = _fromRight ? r.xMax - w * 0.5f - i * step : r.xMin + w * 0.5f + i * step; var y = _growDown ? r.yMax - h * 0.5f : r.yMin + h * 0.5f;
                if (pass == 0) Shape.Snapped(vh, new Vector2(x, y), new Vector2(w, h) + Vector2.one * (2 * Shape.Pixel(canvas)), new Color(0, 0, 0, rim)); else Shape.Snapped(vh, new Vector2(x, y), new Vector2(w, h), Of(i * PerMark));
            }
        }
    }
}
