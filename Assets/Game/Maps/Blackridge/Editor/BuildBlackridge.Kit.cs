using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace Hardscope.EditorTools
{
    /// <summary>Joinery, glazing, ironwork and turned shapes. Walls remember their openings, so skirtings, casings, sills and windows find them by themselves.</summary>
    public static partial class BuildBlackridge
    {
        // ---- small parts are gathered per room and material, then drawn as one mesh each
        static readonly Dictionary<Material, List<(Vector3, Vector3, Quaternion)>> _parts = new(); static readonly Dictionary<Material, List<Vector3>> _tris = new();
        static void Part(Material m, Vector3 c, Vector3 s, Quaternion? q = null) { if (!_parts.TryGetValue(m, out var l)) _parts[m] = l = new(); l.Add((c, s, q ?? Quaternion.identity)); }
        static void Part(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => Part(m, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0)));
        static void Tri(Material m, Vector3 a, Vector3 b, Vector3 c) { if (!_tris.TryGetValue(m, out var l)) _tris[m] = l = new(); l.AddRange(new[] { a, b, c, a, c, b }); }
        /// <summary>Emits what has been gathered. Call at the end of each room. lm 0 = lit by probes, which is right for mouldings: their thousands of tiny charts would eat more lightmap than the walls behind them.</summary>
        static void Flush(string name, bool collide = false, float chamfer = 0.005f, float lm = 0)
        {
            foreach (var (m, l) in _parts) k.Boxes($"{name}_{m.name[2..]}", l, m, chamfer, collide, lm); _parts.Clear();
            foreach (var (m, l) in _tris) { var g = k.Custom($"{name}_{m.name[2..]}", l, m, false); g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic); g.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes; } _tris.Clear();
        }

        // ---- walls that remember
        class Side { public bool AlongX; public float At, A, B, Y, H, T; public Material Plus, Minus; public Opening[] O; }
        static readonly List<Side> _walls = new();
        static void Remember(bool alongX, float at, float a, float b, float y, float h, float t, Material plus, Material minus, Opening[] o) => _walls.Add(new Side { AlongX = alongX, At = at, A = a, B = b, Y = y, H = h, T = t, Plus = plus, Minus = minus, O = o.ToArray() });
        static Vector3 On(bool alongX, float along, float y, float across) => alongX ? new Vector3(along, y, across) : new Vector3(across, y, along);
        static void PartOn(Material m, bool alongX, float a0, float a1, float y0, float y1, float c0, float c1) { if (alongX) Part(m, a0, a1, y0, y1, c0, c1); else Part(m, c0, c1, y0, y1, a0, a1); }

        /// <summary>Skirting and cornice round the inside of a rectangular room, broken at every opening in the walls around it.</summary>
        static void Trim(float x0, float x1, float z0, float z1, float y, float ceil, Material skirting, float high, Material cornice, float cove = 0.1f)
        {
            foreach (var (ax, at, a, b, dir) in new[] { (true, z0, x0, x1, 1f), (true, z1, x0, x1, -1f), (false, x0, z0, z1, 1f), (false, x1, z0, z1, -1f) })
            {
                var gaps = _walls.Where(w => w.AlongX == ax && Mathf.Abs(w.At - at) < w.T / 2 + 0.06f && w.Y < y + 1 && w.Y + w.H > y + 1).ToList();
                void Run(float y0, float y1, float thick, Material m) { var cuts = new List<(float, float)>(); foreach (var w in gaps) foreach (var o in w.O) if (w.Y + o.Y < y1 - 0.01f && w.Y + o.Y + o.H > y0 + 0.01f) cuts.Add((o.X - 0.1f, o.X + o.W + 0.1f)); var s = a; foreach (var (c0, c1) in cuts.Where(c => c.Item2 > a && c.Item1 < b).OrderBy(c => c.Item1)) { if (c0 > s + 0.03f) PartOn(m, ax, s, c0, y0, y1, at, at + dir * thick); s = Mathf.Max(s, c1); } if (b > s + 0.03f) PartOn(m, ax, s, b, y0, y1, at, at + dir * thick); }
                if (skirting) { Run(y, y + high, 0.022f, skirting); Run(y + high, y + high + 0.025f, 0.03f, skirting); }
                if (cornice) { Run(ceil - cove, ceil, cove * 0.55f, cornice); Run(ceil - cove * 0.45f, ceil, cove, cornice); }
            }
        }

        /// <summary>Linings, architraves and sills for every opening remembered since the last call, stone outside and painted wood inside.</summary>
        static void Casings(Material wood)
        {
            foreach (var w in _walls) foreach (var o in w.O)
                {
                    float a0 = o.X, a1 = o.X + o.W, y0 = w.Y + o.Y, y1 = y0 + o.H, h = w.T / 2; var door = o.Y < 0.05f; var tall = Mathf.Abs(o.Y + o.H - w.H) < 0.02f; const float l = 0.02f;
                    PartOn(wood, w.AlongX, a0, a0 + l, y0, y1, w.At - h - 0.004f, w.At + h + 0.004f); PartOn(wood, w.AlongX, a1 - l, a1, y0, y1, w.At - h - 0.004f, w.At + h + 0.004f); if (!tall) PartOn(wood, w.AlongX, a0, a1, y1 - l, y1, w.At - h - 0.004f, w.At + h + 0.004f);
                    foreach (var s in new[] { 1, -1 })
                    {
                        var m = s > 0 ? w.Plus : w.Minus; var f = w.At + s * h; var outside = m == mBrick; var c = outside ? mStone : wood; var width = outside ? 0.16f : 0.11f; var deep = outside ? 0.035f : 0.028f;
                        if (m == mBoiler) { if (!tall) PartOn(mStone, w.AlongX, a0 - 0.2f, a1 + 0.2f, y1, y1 + 0.24f, f, f + s * 0.02f); continue; }
                        PartOn(c, w.AlongX, a0 - width, a0 + 0.004f, y0, y1, f, f + s * deep); PartOn(c, w.AlongX, a1 - 0.004f, a1 + width, y0, y1, f, f + s * deep); if (!tall) PartOn(c, w.AlongX, a0 - width - (outside ? 0.06f : 0.02f), a1 + width + (outside ? 0.06f : 0.02f), y1, y1 + (outside ? 0.24f : 0.13f), f, f + s * (deep + 0.012f));
                        if (!door) PartOn(c, w.AlongX, a0 - width - 0.03f, a1 + width + 0.03f, y0 - 0.07f, y0 + 0.012f, w.At, f + s * (outside ? 0.1f : 0.06f));
                    }
                }
        }

        /// <summary>A sash window: frame, glazing bars, dirty glass with panes gone or in shards, iron bars on the outside.</summary>
        static void Window(bool alongX, float at, float centre, float y, float w, float h, int cols, int rows, float outward, int seed, float broken = 0.4f, bool bars = true)
        {
            var r = new Random(seed); float a0 = centre - w / 2 + 0.02f, a1 = centre + w / 2 - 0.02f, y1 = y + h - 0.02f, y0 = y + 0.012f; const float f = 0.055f; var mid = (y0 + y1) / 2; var c = at + outward * 0.05f;
            void P(float p0, float p1, float q0, float q1, float d, float off = 0) => PartOn(mSash, alongX, p0, p1, q0, q1, c + off - d / 2, c + off + d / 2);
            P(a0, a0 + f, y0, y1, 0.06f); P(a1 - f, a1, y0, y1, 0.06f); P(a0, a1, y0, y0 + 0.07f, 0.06f); P(a0, a1, y1 - f, y1, 0.06f); P(a0, a1, mid - 0.028f, mid + 0.028f, 0.075f);
            float gw = (a1 - a0 - 2 * f) / cols, gh = (y1 - y0 - f - 0.07f) / rows; for (var i = 1; i < cols; i++) if (r.NextDouble() > 0.06) P(a0 + f + gw * i - 0.011f, a0 + f + gw * i + 0.011f, y0 + 0.07f, y1 - f, 0.034f); for (var j = 1; j < rows; j++) if (Mathf.Abs(y0 + 0.07f + gh * j - mid) > 0.06f) P(a0 + f, a1 - f, y0 + 0.07f + gh * j - 0.011f, y0 + 0.07f + gh * j + 0.011f, 0.034f);
            for (var i = 0; i < cols; i++) for (var j = 0; j < rows; j++)
                {
                    float u0 = a0 + f + gw * i, u1 = u0 + gw, v0 = y0 + 0.07f + gh * j, v1 = v0 + gh; Vector3 V(float u, float v) => On(alongX, Mathf.Lerp(u0, u1, u), Mathf.Lerp(v0, v1, v), c); if (r.NextDouble() > broken) { _whole?.Add(new[] { V(0, 0), V(0, 1), V(1, 1), V(1, 0) }); Tri(mGlass, V(0, 0), V(0, 1), V(1, 1)); Tri(mGlass, V(0, 0), V(1, 1), V(1, 0)); continue; }
                    // Shards left in the putty: corner pieces with a jagged hole between them.
                    float R(float lo, float hi) => lo + (float)r.NextDouble() * (hi - lo); if (r.NextDouble() < 0.35) continue;
                    foreach (var (cx, cy, dx, dy) in new[] { (0f, 0f, 1f, 1f), (1f, 0f, -1f, 1f), (0f, 1f, 1f, -1f), (1f, 1f, -1f, -1f) }) if (r.NextDouble() < 0.72) { float p = R(0.25f, 0.8f), q = R(0.2f, 0.75f), e = R(0.12f, 0.3f), g = R(0.12f, 0.3f); Tri(mGlass, V(cx, cy), V(cx + dx * p, cy), V(cx + dx * e, cy + dy * g)); Tri(mGlass, V(cx, cy), V(cx + dx * e, cy + dy * g), V(cx, cy + dy * q)); }
                }
            if (!bars) return; var o = at + outward * 0.17f; for (var x = a0 + 0.1f; x < a1 - 0.03f; x += 0.125f) PartOn(mIron, alongX, x - 0.008f, x + 0.008f, y0, y1, o - 0.008f, o + 0.008f); foreach (var q in new[] { 0.25f, 0.75f }) PartOn(mIron, alongX, a0, a1, Mathf.Lerp(y0, y1, q) - 0.004f, Mathf.Lerp(y0, y1, q) + 0.014f, o - 0.012f, o + 0.012f);
        }

        /// <summary>Boards nailed across an opening from one side, uneven on purpose.</summary>
        static void Boarded(bool alongX, float face, float centre, float y, float w, float h, int n, int seed) { var r = new Random(seed); for (var i = 0; i < n; i++) { var c = On(alongX, centre + (float)(r.NextDouble() - 0.5) * 0.08f, y + h * (i + 0.5f) / n + (float)(r.NextDouble() - 0.5) * 0.05f, face + (i % 2) * 0.012f * Mathf.Sign(face)); var tilt = (float)(r.NextDouble() - 0.5) * 11; Part(mPlank, c, new Vector3(w + 0.22f + (float)r.NextDouble() * 0.2f, 0.13f + (float)r.NextDouble() * 0.05f, 0.024f), Quaternion.Euler(0, alongX ? 0 : 90, 0) * Quaternion.Euler(0, 0, tilt)); } }

        /// <summary>Turned shape: profile points are (radius, height). Smooth, with metre UVs, a lightmap channel and an optional collider.</summary>
        static GameObject Lathe(string name, Vector3 at, Material m, SurfaceType? collide, int sides, params Vector2[] profile) => Lathe(name, at, Quaternion.identity, m, collide, sides, profile);
        static GameObject Lathe(string name, Vector3 at, Quaternion rot, Material m, SurfaceType? collide, int sides, params Vector2[] profile)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var run = 0f;
            for (var i = 0; i < profile.Length - 1; i++)
            {
                Vector2 a = profile[i], b = profile[i + 1], d = b - a; if (d.sqrMagnitude < 1e-8f) continue; var nn = new Vector2(d.y, -d.x).normalized; var s = v.Count; var len = d.magnitude; var rad = Mathf.Max(a.x, b.x);
                Vector2 Soft(int j) { if (j < 0 || j >= profile.Length - 1) return nn; var e = profile[j + 1] - profile[j]; var m2 = new Vector2(e.y, -e.x).normalized; return Vector2.Dot(m2, nn) > 0.75f ? (m2 + nn).normalized : nn; } var na = Soft(i - 1); var nb = Soft(i + 1);
                for (var k2 = 0; k2 <= sides; k2++) { var q = k2 * Mathf.PI * 2 / sides; var c = new Vector3(Mathf.Cos(q), 0, Mathf.Sin(q)); v.Add(rot * (c * a.x + Vector3.up * a.y)); v.Add(rot * (c * b.x + Vector3.up * b.y)); n.Add(rot * (c * na.x + Vector3.up * na.y)); n.Add(rot * (c * nb.x + Vector3.up * nb.y)); uv.Add(new Vector2(q * rad, run)); uv.Add(new Vector2(q * rad, run + len)); }
                for (var k2 = 0; k2 < sides; k2++) { var p = s + k2 * 2; t.AddRange(new[] { p, p + 1, p + 3, p, p + 3, p + 2 }); } run += len;
            }
            var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds(); Unwrapping.GenerateSecondaryUVSet(mesh); return k.Raw(name, mesh, new[] { m }, at, collide, 0.6f);
        }
        static Vector2 P2(float r, float y) => new(r, y);

        /// <summary>Iron railing along points: top rail, bottom rail, uprights every 'gap' metres, newels at the ends.</summary>
        static void Railing(string n, float height, float gap, Material m, params Vector3[] pts)
        {
            var runs = new List<Vector3[]> { pts.Select(p => p + Vector3.up * height).ToArray(), pts.Select(p => p + Vector3.up * 0.12f).ToArray() }; k.Pipes(n + "_Rail", 0.02f, m, false, 8, runs.ToArray());
            var bars = new List<(Vector3, Vector3, Quaternion)>(); for (var i = 0; i < pts.Length - 1; i++) { var c = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(pts[i], pts[i + 1]) / gap)); for (var j = 0; j <= c; j++) { var p = Vector3.Lerp(pts[i], pts[i + 1], j / (float)c); var post = j == 0 || j == c; bars.Add((p + Vector3.up * height / 2, new Vector3(post ? 0.035f : 0.014f, height, post ? 0.035f : 0.014f), Quaternion.identity)); } }
            k.Boxes(n + "_Bars", bars, m, 0, false, 0.3f);
        }

        // ---- props
        static GameObject P(string name, float x, float y, float z, float yaw = 0, float scale = 1, bool collide = true) => k.Prop(name, new Vector3(x, y, z), yaw, scale, collide);
        /// <summary>A prop that has been knocked over or leans: full rotation, resting height worked out from its bounds.</summary>
        static GameObject Tipped(string name, float x, float y, float z, Vector3 euler, float scale = 1, bool collide = true) { var g = k.Prop(name, new Vector3(x, y, z), Quaternion.Euler(euler), scale, collide); if (!g) return null; var b = new Bounds(g.transform.position, Vector3.zero); foreach (var r in g.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); g.transform.position += Vector3.up * (y - b.min.y - 0.01f); return g; }
        static float Rnd(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
    }
}
