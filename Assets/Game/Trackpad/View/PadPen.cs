using System;
using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>Draws smooth-edged shapes into a canvas mesh: units are the rect's, origin its lower-left corner. One draw call for a whole picture.</summary>
    public readonly struct PadPen
    {
        readonly VertexHelper _v; readonly Vector2 _origin, _fadeAt, _fadeBy; readonly float _soft, _alpha;
        public static readonly Color Paper = Hex(0xECE9E1), Steel = Hex(0xA7AEAC), Faint = Hex(0x747B7A), Ink = Hex(0x0B0E0F), Glass = Hex(0x2B3032), Amber = Hex(0xF2A52E), Foe = Hex(0xEE5A42), Good = Hex(0x9CC98B);
        public static readonly Vector2[] Cross = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        static Color Hex(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
        public static Color Fade(Color c, float a) { c.a *= a; return c; }

        public PadPen(VertexHelper v, Vector2 origin, float soft, float alpha = 1f, Vector2 fadeAt = default, Vector2 fadeBy = default) { _v = v; _origin = origin; _soft = soft; _alpha = alpha; _fadeAt = fadeAt; _fadeBy = fadeBy; }
        public PadPen At(Vector2 offset, float alpha = 1f) => new(_v, _origin + offset, _soft, _alpha * alpha);
        /// <summary>A pen whose shapes are whole at 'from' and gone at 'to'.</summary>
        public PadPen Dissolving(Vector2 from, Vector2 to) { var way = to - from; return new(_v, _origin, _soft, _alpha, from, way / Mathf.Max(0.01f, way.sqrMagnitude)); }
        int Vert(Vector2 p, Color c) { c.a *= _alpha * (1f - Mathf.Clamp01(Vector2.Dot(p - _fadeAt, _fadeBy))); _v.AddVert(_origin + p, c, Vector4.zero); return _v.currentVertCount - 1; }
        void Tri(int a, int b, int c) => _v.AddTriangle(a, b, c);

        // The outline being drawn: points, and the way each moves when the shape grows. Shared, because drawing happens on the main thread one shape at a time and must not make garbage.
        static readonly Vector2[] Edge = new Vector2[72], Out = new Vector2[72];
        void Ring(int n, float inner, float outer, Color ci, Color co)
        {
            var start = _v.currentVertCount; for (var i = 0; i <= n; i++) { var k = i % n; Vert(Edge[k] + Out[k] * inner, ci); Vert(Edge[k] + Out[k] * outer, co); }
            for (var i = 0; i < n; i++) { var a = start + i * 2; Tri(a, a + 1, a + 3); Tri(a, a + 3, a + 2); }
        }
        void Closed(int n, Vector2 centre, Color fill, float stroke, Color line)
        {
            if (fill.a > 0f)
            {
                var c = Vert(centre, fill); var s = _v.currentVertCount; for (var i = 0; i <= n; i++) Vert(Edge[i % n] - Out[i % n] * (_soft * 0.5f), fill); for (var i = 0; i < n; i++) Tri(c, s + i, s + i + 1);
                Ring(n, -_soft * 0.5f, _soft * 0.5f, fill, Fade(fill, 0f));
            }
            if (stroke <= 0f || line.a <= 0f) return; var none = Fade(line, 0f);
            Ring(n, -stroke - _soft * 0.5f, -stroke + _soft * 0.5f, none, line); Ring(n, -stroke + _soft * 0.5f, -_soft * 0.5f, line, line); Ring(n, -_soft * 0.5f, _soft * 0.5f, line, none);
        }
        public void Box(Vector2 centre, Vector2 size, float radius, Color fill, float stroke = 0, Color line = default, float tilt = 0)
        {
            var h = size * 0.5f; radius = Mathf.Min(radius, Mathf.Min(h.x, h.y)); const int k = 7; var q = Mathf.Abs(tilt) > 0.01f ? Quaternion.Euler(0, 0, tilt) : Quaternion.identity;
            for (var i = 0; i < k * 4; i++)
            {
                var corner = i / k; var a = (corner * 90f + i % k * 90f / (k - 1)) * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); var cx = corner is 0 or 3 ? 1 : -1; var cy = corner is 0 or 1 ? 1 : -1;
                Edge[i] = centre + (Vector2)(q * (new Vector2(cx * (h.x - radius), cy * (h.y - radius)) + d * radius)); Out[i] = q * d;
            }
            Closed(k * 4, centre, fill, stroke, line);
        }
        public void Disc(Vector2 centre, float radius, Color fill, float stroke = 0, Color line = default) => Oval(centre, new Vector2(radius, radius), 0, fill, stroke, line);
        public void Oval(Vector2 centre, Vector2 radii, float tilt, Color fill, float stroke = 0, Color line = default)
        {
            var q = Quaternion.Euler(0, 0, tilt); var n = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(radii.x, radii.y) * 1.2f), 16, 64);
            for (var i = 0; i < n; i++) { var a = i * Mathf.PI * 2 / n; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); Edge[i] = centre + (Vector2)(q * new Vector2(d.x * radii.x, d.y * radii.y)); Out[i] = q * d; }
            Closed(n, centre, fill, stroke, line);
        }
        /// <summary>Degrees, clockwise from straight up. fade: the tail thins out to nothing.</summary>
        public void Arc(Vector2 centre, float radius, float width, float from, float to, Color c, bool fade = false)
        {
            if (Mathf.Abs(to - from) < 0.5f) return; var n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(to - from) / 6f), 2, 64); var last = -1; var w = width * 0.5f; Span<float> r = stackalloc float[] { radius - w - _soft * 0.5f, radius - w + _soft * 0.5f, radius + w - _soft * 0.5f, radius + w + _soft * 0.5f };
            for (var i = 0; i <= n; i++)
            {
                var u = i / (float)n; var a = Mathf.Lerp(from, to, u) * Mathf.Deg2Rad; var d = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); var k = fade ? Fade(c, u) : c; var none = Fade(k, 0); var v = Vert(centre + d * r[0], none); Vert(centre + d * r[1], k); Vert(centre + d * r[2], k); Vert(centre + d * r[3], none);
                if (last >= 0) for (var j = 0; j < 3; j++) { Tri(last + j, last + j + 1, v + j + 1); Tri(last + j, v + j + 1, v + j); } last = v;
            }
        }
        public void Line(Vector2 a, Vector2 b, float width, Color ca, Color cb)
        {
            var d = b - a; if (d.sqrMagnitude < 0.01f) return; var n = new Vector2(-d.y, d.x).normalized; var w = width * 0.5f; Span<float> o = stackalloc float[] { -w - _soft * 0.5f, -w + _soft * 0.5f, w - _soft * 0.5f, w + _soft * 0.5f }; var s = _v.currentVertCount;
            for (var j = 0; j < 4; j++) { var edge = j is 0 or 3; Vert(a + n * o[j], edge ? Fade(ca, 0) : ca); Vert(b + n * o[j], edge ? Fade(cb, 0) : cb); } for (var j = 0; j < 3; j++) { var k = s + j * 2; Tri(k, k + 1, k + 3); Tri(k, k + 3, k + 2); }
        }
        public void Line(Vector2 a, Vector2 b, float width, Color c) => Line(a, b, width, c, c);
        public void Arrow(Vector2 a, Vector2 b, float width, Color c) { var d = (b - a).normalized; var n = new Vector2(-d.y, d.x); Line(a, b, width, Fade(c, 0.15f), c); Line(b, b - d * width * 3.2f + n * width * 2.6f, width, c); Line(b, b - d * width * 3.2f - n * width * 2.6f, width, c); }
    }
}
