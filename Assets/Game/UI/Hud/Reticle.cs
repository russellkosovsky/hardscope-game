using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    public enum HitKind { None, Body, Head, Kill, HeadKill }

    /// <summary>Crosshair and hitmarker in one small mesh at the centre of the screen, on whole pixels.</summary>
    public class Reticle : MaskableGraphic
    {
        float _gap = -1, _alpha, _hit; Color _c = Color.white; HitKind _kind; bool _outline; bool _dirty;
        public override Material defaultMaterial => UiTheme.I ? UiTheme.I.shape : base.defaultMaterial;
        public override Texture mainTexture => Texture2D.whiteTexture;

        /// <summary>How long a hit marker can be seen.</summary>
        const float Last = 0.5f;
        /// <summary>hitAge in seconds since the last hit; anything over half a second means none.</summary>
        public void Set(float gap, float alpha, Color c, bool outline, HitKind kind, float hitAge)
        {
            if (Mathf.Abs(gap - _gap) < 0.25f && Mathf.Abs(alpha - _alpha) < 0.01f && c == _c && outline == _outline && (hitAge > Last && _hit > Last || Mathf.Approximately(hitAge, _hit)) && kind == _kind) return;
            _gap = gap; _alpha = alpha; _c = c; _outline = outline; _kind = kind; _hit = hitAge; SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var px = canvas ? canvas.scaleFactor : 1; float R(float u) => Mathf.Max(1, Mathf.Round(u * px)) / px;
            if (_alpha > 0.01f)
            {
                var w = R(2.6f); var len = R(12f); var g = Mathf.Round(_gap * px) / px + len * 0.5f; var o = R(1f) * 2; var dark = new Color(0, 0, 0, 0.6f * _alpha); var c = _c.A(_alpha);
                for (var pass = _outline ? 0 : 1; pass < 2; pass++)
                    for (var i = 0; i < 4; i++) { var v = i < 2; var s = i % 2 == 0 ? 1 : -1; var p = v ? new Vector2(0, g * s) : new Vector2(g * s, 0); var size = v ? new Vector2(w, len) : new Vector2(len, w); Shape.Snapped(vh, p, pass == 0 ? size + Vector2.one * o : size, pass == 0 ? dark : c); }
            }
            if (_kind == HitKind.None || _hit > Last) return; if (_kind == HitKind.HeadKill) { Crown(vh); return; }
            // Body: a thin white tick. Head: the same in gold, a little larger. Kill: heavy and red, thrown outwards.
            var kill = _kind == HitKind.Kill; var head = _kind == HitKind.Head; var hold = kill ? 0.16f : 0.08f; var fade = kill ? 0.18f : 0.07f; var a = 1 - Ease.Ramp(_hit, hold, hold + fade); if (a <= 0) return;
            var pop = 1 + (kill ? 0.75f : 0.45f) * (1 - Ease.Out(_hit / 0.07f)); var near = (kill ? 10f : 8f) * pop; var l = (kill ? 15f : head ? 13f : 11f) * Mathf.Lerp(1, pop, 0.5f); var t = kill ? 3.4f : head ? 2.8f : 2.2f; var col = (kill ? Style.Foe : head ? Style.Gold : Color.white).A(a);
            for (var i = 0; i < 4; i++) Stroke(vh, i, near, near + l, t, col, 0.45f * a);
        }
        /// <summary>A kill by headshot has a sign of its own: four times the line of the scope, a post that thins to a hair, in gold. It snaps shut on the spot in a tenth of a second, rings once and is gone after half a second.</summary>
        void Crown(VertexHelper vh)
        {
            var open = 1 - Ease.Out(_hit / 0.10f); var a = 1 - Ease.InOut(Ease.Ramp(_hit, 0.28f, Last)); var r = 30 * open + 5 * Ease.In(Ease.Ramp(_hit, 0.28f, Last)); var c = Color.Lerp(Color.white, Style.Gold, Ease.Ramp(_hit, 0.03f, 0.12f)).A(a);
            var ring = Ease.Ramp(_hit, 0.05f, 0.26f); if (ring > 0 && ring < 1) Shape.Arc(vh, Vector2.zero, Mathf.Lerp(24, 54, Ease.Out(ring)), 2.2f, Style.Gold.A(0.75f * (1 - ring)));
            for (var i = 0; i < 4; i++) { Stroke(vh, i, r + 7, r + 20, 2.2f, c, 0.45f * a); Stroke(vh, i, r + 16, r + 24, 3.8f, c, 0.4f * a); Stroke(vh, i, r + 20, r + 36, 5.8f, c, 0.5f * a); }
        }
        static void Stroke(VertexHelper vh, int i, float from, float to, float thick, Color c, float rim)
        {
            var d = new Vector2(i < 2 ? 1 : -1, i % 2 == 0 ? 1 : -1) * 0.70710678f; var mid = d * ((from + to) * 0.5f); Shape.Box(vh, mid, new Vector2(to - from + 2.4f, thick + 2.4f), new Color(0, 0, 0, rim), 1, axis: d); Shape.Box(vh, mid, new Vector2(to - from, thick), c, 0.8f, axis: d);
        }
    }
}
