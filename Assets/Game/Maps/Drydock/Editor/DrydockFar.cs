using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Hardscope.EditorTools.DrydockLayout;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// The world beyond the walls. Up to 170 m real models (silos, sheds, cranes, stacks). From 300 m on one mesh with one shader (Shaders/Far.shader): town, port and bridge across the water, sheds and flats inland, hills behind.
    /// The mist of the look swallows the lowest 40 m out there, so only what stands taller has an outline.
    /// </summary>
    public static partial class BuildDrydock
    {
        /// <summary>The numbers are the kinds in Far.shader.</summary>
        enum Look { Flats, Offices, Brick, Shed, Roof, Steel, Concrete, Tank, Hill, Hull, Stack, House }

        sealed class FarMesh
        {
            readonly List<Vector3> _v = new(), _n = new(); readonly List<Vector4> _m = new(); readonly List<Color32> _c = new(); readonly List<int> _t = new();
            public Matrix4x4 At = Matrix4x4.identity; public int Seed; public float Tone = 0.7f, Share; /// <summary>For the materials of the map instead of Far.shader: white vertices, tangents.</summary>
            public bool Plain; public int Triangles => _t.Count / 3;
            int Vert(Vector3 p, Vector3 n, Vector4 m, Look k) { _v.Add(At.MultiplyPoint3x4(p)); _n.Add(At.MultiplyVector(n).normalized); _m.Add(m); _c.Add(Plain ? new Color32(255, 255, 255, 255) : new Color32((byte)k, (byte)Seed, (byte)(Share * 255), (byte)(Tone * 255))); return _v.Count - 1; }
            /// <summary>Corners seen from outside: lower left, upper left, upper right, lower right. picture: the part of an atlas to lay on it.</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Look k, Rect? picture = null)
            {
                var n = Vector3.Cross(b - a, d - a).normalized; var r = (d - a).normalized; var u = Vector3.Cross(r, n); float w = (d - a).magnitude, h = Mathf.Max(Vector3.Dot(b - a, u), Vector3.Dot(c - a, u)); Vector4 M(Vector3 p) => new(Vector3.Dot(p - a, r), Vector3.Dot(p - a, u), w, h); int i;
                if (picture is { } q) { i = Vert(a, n, new(q.xMin, q.yMin), k); Vert(b, n, new(q.xMin, q.yMax), k); Vert(c, n, new(q.xMax, q.yMax), k); Vert(d, n, new(q.xMax, q.yMin), k); } else { i = Vert(a, n, M(a), k); Vert(b, n, M(b), k); Vert(c, n, M(c), k); Vert(d, n, M(d), k); }
                _t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            void Walls(Vector3 f, Vector3 s, Look k)
            {
                float x = s.x / 2, z = s.z / 2, y = s.y; Vector3 P(float a, float b, float c) => f + new Vector3(a, b, c);
                Quad(P(-x, 0, -z), P(-x, y, -z), P(x, y, -z), P(x, 0, -z), k); Quad(P(x, 0, z), P(x, y, z), P(-x, y, z), P(-x, 0, z), k); Quad(P(-x, 0, z), P(-x, y, z), P(-x, y, -z), P(-x, 0, -z), k); Quad(P(x, 0, -z), P(x, y, -z), P(x, y, z), P(x, 0, z), k);
            }
            /// <summary>f: middle of the foot.</summary>
            public void Box(Vector3 f, Vector3 s, Look k, Look top = Look.Roof) { Walls(f, s, k); float x = s.x / 2, z = s.z / 2; var u = f + Vector3.up * s.y; Quad(u + V(-x, 0, -z), u + V(-x, 0, z), u + V(x, 0, z), u + V(x, 0, -z), top); }
            /// <summary>House with a pitched roof, ridge along x.</summary>
            public void Gable(Vector3 f, Vector3 s, float rise, Look k, FarMesh roof = null, float over = 0.5f)
            {
                Walls(f, s, k); float x = s.x / 2, z = s.z / 2, y = s.y, t = y + rise, e = y - over * rise / z; Vector3 P(float a, float b, float c) => f + new Vector3(a, b, c); roof ??= this;
                Quad(P(-x, y, z), P(-x, t, 0), P(-x, t, 0), P(-x, y, -z), k); Quad(P(x, y, -z), P(x, t, 0), P(x, t, 0), P(x, y, z), k); x += over; z += over; roof.Quad(P(-x, e, -z), P(-x, t, 0), P(x, t, 0), P(x, e, -z), Look.Roof); roof.Quad(P(x, e, z), P(x, t, 0), P(-x, t, 0), P(-x, e, z), Look.Roof);
            }
            public void Cyl(Vector3 f, float r0, float r1, float h, int n, Look k)
            {
                var o = _v.Count; float r = Mathf.Max(r0, r1), round = 2 * Mathf.PI * r; for (var i = 0; i <= n; i++) { var a = i * 2 * Mathf.PI / n; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Vert(f + d * r0, d, new(a * r, 0, round, h), k); Vert(f + d * r1 + Vector3.up * h, d, new(a * r, h, round, h), k); }
                for (var i = 0; i < n; i++) { var a = o + i * 2; _t.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 }); } if (r1 < 0.4f) return;
                var c = Vert(f + Vector3.up * h, Vector3.up, new(0, 0, r1, r1), Look.Roof); for (var i = 0; i <= n; i++) { var a = i * 2 * Mathf.PI / n; Vert(f + new Vector3(Mathf.Cos(a) * r1, h, Mathf.Sin(a) * r1), Vector3.up, new(Mathf.Cos(a) * r1, Mathf.Sin(a) * r1, r1, r1), Look.Roof); } for (var i = 0; i < n; i++) _t.AddRange(new[] { c, c + 2 + i, c + 1 + i });
            }
            public void Beam(Vector3 a, Vector3 b, float w, float h, Look k) { var keep = At; At *= Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, b - a), Vector3.one); Box(Vector3.zero, new Vector3(w, (b - a).magnitude, h), k, k); At = keep; }
            /// <summary>A flat strip seen from both sides. Under half a metre it would shimmer out there.</summary>
            public void Strip(Vector3 a, Vector3 b, float w, Look k) { var u = Vector3.Cross((b - a).normalized, Vector3.forward).normalized * w; if (u.sqrMagnitude < 1e-4f) u = Vector3.up * w; Quad(a, a + u, b + u, b, k); Quad(b, b + u, a + u, a, k); }
            /// <summary>Ground between rings of points, with soft normals.</summary>
            public void Sheet(Vector3[,] p, Func<Vector3, bool> drawn)
            {
                int na = p.GetLength(0), nr = p.GetLength(1); var id = new int[na, nr]; for (var i = 0; i < na; i++) for (var j = 0; j < nr; j++) { var a = p[(i + 1) % na, j] - p[(i + na - 1) % na, j]; var b = p[i, Mathf.Min(j + 1, nr - 1)] - p[i, Mathf.Max(j - 1, 0)]; id[i, j] = Vert(p[i, j], Vector3.Cross(b, a), new(i, j, 1, 1), Look.Hill); }
                for (var i = 0; i < na; i++) for (var j = 0; j < nr - 1; j++) { var q = (i + 1) % na; if (!drawn(p[i, j]) && !drawn(p[q, j]) && !drawn(p[i, j + 1]) && !drawn(p[q, j + 1])) continue; int a = id[i, j], b = id[i, j + 1], c = id[q, j + 1], d = id[q, j]; _t.AddRange(new[] { a, b, c, a, c, d }); }
            }
            public Mesh Done()
            {
                var m = new Mesh { indexFormat = _v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; m.SetVertices(_v); m.SetNormals(_n); m.SetColors(_c); m.SetTriangles(_t, 0); if (Plain) m.SetUVs(0, _m.Select(x => new Vector2(x.x, x.y)).ToList()); else m.SetUVs(0, _m); if (Plain) m.RecalculateTangents(); m.RecalculateBounds(); return m;
            }
        }

        // ---------------------------------------------------------------- the lie of the land: compass bearing, metres to the water's far edge (0 = land from here on), height of the hills
        static readonly Vector3[] Coast = { new(0, 0, 118), new(45, 0, 98), new(74, 0, 72), new(90, 0, 62), new(97, 620, 50), new(112, 880, 40), new(140, 940, 52), new(158, 780, 66), new(172, 560, 74), new(190, 455, 102), new(216, 440, 142), new(240, 452, 122), new(256, 430, 92), new(263, 400, 70), new(268, 0, 74), new(318, 0, 112), new(360, 0, 118) };
        static Vector3 Bearing(float az) => new(Mathf.Sin(az * Mathf.Deg2Rad), 0, Mathf.Cos(az * Mathf.Deg2Rad));
        static float Height(float az, float d)
        {
            az = Mathf.Repeat(az, 360); var i = 1; while (Coast[i].x < az) i++; var c = Vector3.Lerp(Coast[i - 1], Coast[i], Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Coast[i - 1].x, Coast[i].x, az))); if (d < c.y) return -8; var p = Bearing(az) * d; float N(float s, float o) => Mathf.PerlinNoise(p.x / s + 500 + o, p.z / s + 500 + o * 2); float Ridge(float s, float o) => 1 - Mathf.Abs(N(s, o) * 2 - 1);
            var rise = Mathf.SmoothStep(0, 1, (d - Mathf.Max(c.y, 380) - 50) / 480); var back = 1 - Mathf.SmoothStep(0, 1, (d - 1130) / 120); var h = c.z * rise * (0.34f + 0.62f * Ridge(310, 0) * (0.6f + 0.6f * N(170, 7)) + 0.20f * Ridge(120, 13) + 0.08f * N(43, 29)) + 3.5f * (N(60, 3) - 0.3f) * Mathf.Clamp01((d - 420) / 80);
            return Mathf.Lerp(-20, h + (c.y > 0 ? 1.8f : -0.5f), back);
        }

        static FarMesh Shore()
        {
            var m = new FarMesh(); Seed(77); Vector3 Up(float y) => Vector3.up * y; int I(int a, int b) => _r.Next(a, b); bool Is(float chance) => R(0, 1) < chance;
            void Put(float az, float d, float yaw = 0, float sink = 1.5f) { var p = Bearing(az) * d; p.y = Mathf.Max(1.5f, Height(az, d)) - sink; m.At = Matrix4x4.TRS(p, Quaternion.Euler(0, az + yaw, 0), Vector3.one); m.Seed = I(0, 256); m.Tone = R(0.35f, 1); m.Share = 0.05f; }
            // hills and shore; trees roughen every edge by a few metres
            var ring = new[] { 300f, 372, 425, 448, 470, 515, 570, 640, 715, 800, 890, 985, 1075, 1150, 1250 }; const int around = 960; var land = new Vector3[around, ring.Length]; for (var i = 0; i < around; i++) for (var j = 0; j < ring.Length; j++) { var az = i * 360f / around; var h = Height(az, ring[j]); land[i, j] = Bearing(az) * ring[j] + Up(h > 12 ? h + R(0, 4.2f) : h); }
            m.Share = 0.45f; m.Sheet(land, p => p.y > -5);

            void Plant(float w, float d, float h) { m.Box(V(R(-0.15f, 0.15f) * w, h, 0), V(w * R(0.3f, 0.5f), 3.2f, d * 0.5f), Look.Shed); if (Is(0.5f)) m.Box(V(w * 0.3f, h, d * 0.1f), V(2.6f, 2.0f, 2.6f), Look.Steel); if (Is(0.45f)) m.Cyl(V(-w * 0.32f, h, 0), 0.35f, 0.3f, R(7, 15), 4, Look.Steel); }
            void Tower(float w, float d, float h)
            {
                var k = Is(0.6f) ? Look.Offices : Look.Flats; m.Share = R(0.03f, 0.12f); switch (I(0, 4))
                {
                    case 0: m.Box(Vector3.zero, V(w, h, d), k); m.Box(Up(h), V(w + 0.8f, 1.1f, d + 0.8f), Look.Concrete, Look.Roof); Plant(w, d, h + 1.1f); break; // slab with a lid
                    case 1: m.Box(Vector3.zero, V(w, h * 0.62f, d), k); m.Box(Up(h * 0.62f), V(w * 0.78f, h * 0.24f, d * 0.8f), k); m.Box(Up(h * 0.86f), V(w * 0.52f, h * 0.14f, d * 0.6f), k); Plant(w * 0.5f, d * 0.6f, h); break; // steps
                    case 2: m.Box(V(-w * 0.26f, 0, 0), V(w * 0.46f, h, d), k); m.Box(V(w * 0.27f, 0, d * 0.12f), V(w * 0.44f, h * 0.84f, d * 0.8f), k); m.Box(V(0, 0, d * 0.1f), V(w * 0.2f, h * 1.07f, d * 0.4f), Look.Concrete); Plant(w * 0.44f, d, h); break; // two blades and a core
                    default: m.Box(Vector3.zero, V(w, h * 0.92f, d), k); for (var i = -2; i <= 2; i++) m.Box(V(i * w * 0.235f, 0, -d * 0.5f), V(0.9f, h, 1.3f), Look.Concrete); m.Box(Up(h * 0.92f), V(w * 0.9f, h * 0.08f, d * 0.9f), Look.Shed); Plant(w, d, h); break; // fins
                }
                m.Box(V(w * R(-0.3f, 0.3f), 0, -d * 0.4f), V(w * 1.7f, R(6, 11), d * 1.3f), Look.Offices);
            }
            void Slab(float w, float h) { m.Share = 0.07f; m.Box(Vector3.zero, V(w, h, 12), Look.Flats); var n = Mathf.RoundToInt(w / 17); for (var i = 0; i < n; i++) m.Box(V((i - (n - 1) / 2f) * 17, h, 1), V(4.5f, 2.8f, 5), Look.Concrete); }
            void Hall(float w, float d, float h) { if (Is(0.55f)) m.Gable(Vector3.zero, V(w, h, d), d * 0.17f, Look.Shed); else { m.Box(Vector3.zero, V(w, h, d), Look.Shed); for (var i = 0; i < 4; i++) m.Box(V((i - 1.5f) * w * 0.22f, h, 0), V(2.4f, 1.6f, 2.4f), Look.Steel); } }
            void Mast(float r, float h, float bands = 1) { m.Share = bands; m.Cyl(Vector3.zero, r, r * 0.58f, h, 16, Look.Concrete); m.Share = 0; foreach (var f in new[] { 0.55f, 0.93f }) m.Cyl(Up(h * f), r * (1.9f - f), r * (1.9f - f), 1.1f, 12, Look.Steel); }
            void Jib(float h) // harbour crane on a portal
            {
                foreach (var x in new[] { -4f, 4f }) foreach (var z in new[] { -4f, 4f }) m.Beam(V(x, 0, z), V(x * 0.6f, 13, z * 0.6f), 1.1f, 1.1f, Look.Steel); m.Box(Up(13), V(7, 1.6f, 7), Look.Steel, Look.Steel); m.Cyl(Up(14.6f), 1.7f, 1.4f, 5, 8, Look.Steel); m.Box(V(-2.2f, 19, 0), V(10, 4.6f, 5), Look.Shed); m.Beam(V(-1, 23, 0), V(-3, 34, 0), 1.2f, 1.2f, Look.Steel);
                var tip = V(h * 0.62f, h, 0); m.Beam(V(3, 21, 0), tip, 1.5f, 1.3f, Look.Steel); m.Strip(V(-3, 34, 0), tip, 0.5f, Look.Steel); m.Strip(V(-3, 34, 0), V(-6.5f, 23, 0), 0.6f, Look.Steel); m.Strip(tip, tip + Vector3.down * (h - 16), 0.45f, Look.Steel);
            }
            void Tank(float r, float h) { m.Cyl(Vector3.zero, r, r, h, 24, Look.Tank); m.Cyl(Up(h), r, 0.5f, r * 0.16f, 24, Look.Tank); m.Cyl(Up(h - 0.4f), r + 0.4f, r + 0.4f, 0.5f, 24, Look.Steel); for (var i = 0; i < 6; i++) { float a = i * 0.16f - 2, b = a + 0.16f; m.Strip(V(Mathf.Cos(a) * (r + 0.5f), h * i / 6, Mathf.Sin(a) * (r + 0.5f)), V(Mathf.Cos(b) * (r + 0.5f), h * (i + 1) / 6, Mathf.Sin(b) * (r + 0.5f)), 0.8f, Look.Steel); } }

            // the town across the water, under the sun
            for (var az = 199f; az < 257; az += R(1.25f, 1.9f)) { Put(az, 462, 90 + R(-5, 5)); m.Tone = R(0.6f, 1); m.Gable(Vector3.zero, V(R(20, 30), R(12, 19), R(10, 14)), R(5, 8), Is(0.5f) ? Look.Brick : Look.House); }
            for (var i = 0; i < 26; i++) { Put(R(196, 259), R(505, 640), R(-20, 20)); Slab(R(34, 66), R(21, 38)); } foreach (var (az, d, h) in new[] { (204f, 560f, 58f), (211f, 520f, 74f), (214.5f, 575f, 92f), (219f, 540f, 66f), (229f, 590f, 80f), (233.5f, 525f, 102f), (237f, 560f, 72f), (246f, 545f, 60f), (252f, 580f, 78f) }) { Put(az, d, R(-25, 25)); Tower(R(20, 27), R(16, 22), h); }
            for (var i = 0; i < 150; i++) { var az = i < 105 ? R(190, 262) : R(262, 430); Put(az, R(590, 830), R(-50, 50), 0.8f); m.Gable(Vector3.zero, V(R(9, 14), R(5, 8), R(7, 9)), R(2.8f, 4), Look.House); }
            Put(225, 505, 200); m.Tone = 0.9f; m.Gable(V(20, 0, 0), V(38, 15, 15), 11, Look.Brick); m.Box(Vector3.zero, V(9, 34, 9), Look.Brick); m.Cyl(Up(34), 5.6f, 0.2f, 34, 8, Look.Roof); foreach (var x in new[] { -4f, 4f }) foreach (var z in new[] { -4f, 4f }) m.Cyl(V(x, 33, z), 0.9f, 0.1f, 6, 4, Look.Roof); // church
            Put(241.5f, 900, 0, 3); m.Share = 0; m.Cyl(Vector3.zero, 5, 2.8f, 74, 16, Look.Concrete); m.Cyl(Up(66), 4, 9, 4, 20, Look.Concrete); m.Cyl(Up(70), 9, 8, 6, 20, Look.Offices); m.Share = 1; m.Cyl(Up(76), 1.5f, 0.5f, 42, 8, Look.Concrete); // television tower
            foreach (var (az, d) in new[] { (201f, 446f), (207f, 450f), (243.5f, 448f), (249f, 452f), (255.5f, 440f) }) { Put(az, d, R(0, 40) + (az > 230 ? 180 : 0)); m.Seed = I(0, 4) * 6 + 3; Jib(R(46, 60)); }

            // oil port and power station to the south
            for (var i = 0; i < 11; i++) { Put(171 + i * 2.1f, 590 + i % 3 * 42); Tank(R(12, 17), R(15, 20)); } foreach (var (az, d, r, h) in new[] { (180f, 566f, 2.2f, 52f), (181.4f, 572f, 1.6f, 66f), (182.6f, 566f, 2.8f, 44f), (184.2f, 574f, 1.8f, 58f), (186f, 570f, 2.4f, 48f) }) { Put(az, d); m.Cyl(Vector3.zero, r, r, h, 10, Look.Tank); m.Cyl(Up(h), r, 0.3f, r, 10, Look.Tank); for (var i = 1; i < 5; i++) m.Cyl(Up(h * i / 5), r + 1.4f, r + 1.4f, 0.7f, 10, Look.Steel); m.Strip(V(r + 1.2f, 0, 0), V(r + 1.2f, h + 2, 0), 0.7f, Look.Steel); m.Box(V(r + 6, 0, 0), V(9, h * 0.42f, 7), Look.Steel, Look.Steel); }
            Put(188.5f, 585); Mast(1.5f, 92); Put(193, 560, 12); m.Box(Vector3.zero, V(46, 52, 34), Look.Shed); m.Box(V(-34, 0, 0), V(30, 31, 40), Look.Shed); m.Box(V(6, 52, 0), V(20, 5, 14), Look.Shed); m.Beam(V(44, 6, -8), V(12, 50, -8), 4, 3.4f, Look.Shed); foreach (var x in new[] { 34f, 52f }) { Put(193, 578, 12); m.At *= Matrix4x4.Translate(V(x, 0, 8)); Mast(4.6f, 124); }

            // the bridge at the mouth of the harbour, two masts with a fan of cables
            Vector3 west = Bearing(170) * 640, east = Bearing(101) * 800, along = (east - west).normalized, side = Vector3.Cross(Vector3.up, along); var span = (east - west).magnitude; m.At = Matrix4x4.TRS(west, Quaternion.LookRotation(side), Vector3.one); /* x runs along the bridge */ m.Seed = 2; m.Tone = 0.8f; m.Share = 0; var way = Vector3.Dot(m.At.MultiplyVector(Vector3.right), along) > 0 ? 1f : -1f; Vector3 B(float x, float y, float z = 0) => V(x * way, y, z);
            const float deck = 44; m.Box(B(span / 2, deck - 3.2f), V(span + 160, 3.2f, 15), Look.Concrete); for (var x = 45f; x < span; x += 62) if (Mathf.Abs(x - span * 0.3f) > 130 && Mathf.Abs(x - span * 0.7f) > 130) m.Box(B(x, -6), V(5, deck + 2, 9), Look.Concrete);
            foreach (var f in new[] { 0.3f, 0.7f }) { var x = span * f; foreach (var z in new[] { -9f, 9f }) { m.Beam(B(x, -6, z), B(x, 74, z * 0.82f), 5, 4, Look.Concrete); m.Beam(B(x, 74, z * 0.82f), B(x, 128, z * 0.12f), 4.4f, 3.4f, Look.Concrete); } m.Box(B(x, 72), V(4, 4, 16), Look.Concrete); for (var i = 1; i <= 9; i++) foreach (var s in new[] { -1, 1 }) m.Strip(B(x, 90 + i * 4), B(x + s * i * 15.5f, deck), 0.55f, Look.Steel); }

            // out in the roads: a bulk carrier at anchor, the mole with its light
            Put(129, 455, 62, 4); m.Tone = 0.2f; m.Box(Up(0), V(168, 15, 25), Look.Hull, Look.Steel); m.Beam(V(-84, 0, 0), V(-94, 17, 0), 12, 13, Look.Hull); m.Share = 0.1f; m.Seed = 14; m.Tone = 1; m.Box(V(70, 15, 0), V(15, 19, 23), Look.House); m.Box(V(70, 34, 0), V(9, 3, 30), Look.House); m.Seed = 1; m.Box(V(80, 15, 0), V(7, 24, 7), Look.Steel); for (var i = 0; i < 4; i++) { var x = -62 + i * 34; m.Box(V(x, 15, 0), V(3, 17, 3), Look.Steel); m.Beam(V(x, 30, 0), V(x + 24, 38, 0), 1.3f, 1.3f, Look.Steel); m.Box(V(x + 15, 15, 0), V(20, 3, 17), Look.Steel); } m.Cyl(V(70, 37, 0), 0.6f, 0.3f, 15, 5, Look.Steel);
            Put(103, 345, 25, 5); m.Tone = 0.4f; m.Box(Vector3.zero, V(150, 7.5f, 11), Look.Concrete, Look.Concrete); m.Share = 1; m.Tone = 1; m.Cyl(V(-68, 7, 0), 3.2f, 2.2f, 24, 14, Look.Concrete); m.Share = 0; m.Cyl(V(-68, 31, 0), 3.4f, 3.4f, 0.8f, 14, Look.Steel); m.Cyl(V(-68, 31.8f, 0), 1.6f, 1.6f, 3.4f, 10, Look.Offices); m.Cyl(V(-68, 35.2f, 0), 2.1f, 0.2f, 2.2f, 10, Look.Roof);
            for (var i = 0; i < 5; i++) { Put(78 + i * 5.5f, 960 + i % 2 * 60, 0, 4); m.Seed = 2; m.Tone = 1; m.Cyl(Vector3.zero, 2.1f, 1.2f, 74, 10, Look.Steel); m.Box(V(0, 73, -1), V(3, 3, 9), Look.Steel, Look.Steel); for (var b = 0; b < 3; b++) { var a = (i * 37 + b * 120) * Mathf.Deg2Rad; m.Strip(V(0, 74.5f, -5.6f), V(Mathf.Cos(a) * 40, 74.5f + Mathf.Sin(a) * 40, -5.6f), 1.5f, Look.Steel); } } // wind power on the headland

            // inland: works, flats and stacks behind the terminal
            float Inland() { var az = R(272, 435); return az; } for (var i = 0; i < 34; i++) { Put(Inland(), R(330, 470), I(0, 4) * 90 + R(-8, 8)); Hall(R(34, 72), R(22, 36), R(10, 18)); } for (var i = 0; i < 20; i++) { Put(Inland(), R(300, 420), R(-20, 20)); m.Box(Vector3.zero, V(I(2, 5) * 12.4f, I(3, 7) * 2.6f, 26), Look.Stack); } for (var i = 0; i < 24; i++) { Put(Inland(), R(410, 600), R(-30, 30)); Slab(R(34, 60), R(24, 44)); } for (var i = 0; i < 5; i++) { Put(286 + i * 1.6f, 372 + i % 2 * 40); Tank(R(11, 15), R(17, 24)); }
            foreach (var (az, d, h) in new[] { (12f, 480f, 58f), (19f, 430f, 72f), (24f, 520f, 88f), (31f, 455f, 64f), (38f, 500f, 78f), (322f, 505f, 62f), (331f, 470f, 70f) }) { Put(az, d, R(-25, 25)); Tower(R(20, 26), R(16, 22), h); } foreach (var (az, d, r, h) in new[] { (295.3f, 330f, 3.6f, 88f), (298.6f, 338f, 3.6f, 88f), (69.9f, 420f, 4.2f, 108f) }) { Put(az, d); Mast(r, h); } Put(297, 356, 10); m.Box(Vector3.zero, V(58, 34, 30), Look.Shed); m.Box(V(10, 34, 0), V(24, 7, 14), Look.Shed); Put(71.5f, 432); m.Box(Vector3.zero, V(50, 29, 34), Look.Shed); m.Beam(V(-60, 8, 0), V(-14, 28, 0), 4, 3.4f, Look.Shed);
            return m;
        }

        static void Backdrop()
        {
            k.Group("Backdrop"); var ground = k.Slab("Hinterland", V(-260, -0.06f, QuayEdge + 0.5f), V(260, -0.06f, 330), 0.4f, DrydockAssets.Mat("Hinterland"), null, new Rect(West - 0.4f, QuayEdge, East * 2 + 0.8f, North + 0.4f - QuayEdge)); Far(ground); foreach (var s in new[] { -1, 1 }) Far(k.Box("FarQuay", V(s * 149f, -1.6f, QuayEdge + 0.7f), V(222, 3.6f, 1.4f), cast, 0));
            var shore = Shore(); Far(k.Raw("FarShore", shore.Done(), new[] { DrydockAssets.Mat("Far") })); Debug.Log($"[HS] far shore: {shore.Triangles} triangles in one draw");
            foreach (var (x, z, yaw) in new[] { (-78f, -25f, 0f), (-122f, -25f, 0f), (-172f, -25f, 0f), (118f, -25f, 0f), (160f, -25f, 0f) }) Far(k.Prop("StsCrane", V(x, 0, z), yaw)); foreach (var az in new[] { 183.5f, 187.4f, 191.6f }) Far(k.Prop("StsCrane", Bearing(az) * 472, 180)); Far(k.Prop("Silos", V(-20, 0, 96), 0)); Far(k.Prop("Silos", V(96, 0, 60), 65, 0.8f));
            // the neighbours: sheds with pitched roofs, vents on the ridge, a band of windows, gates and their number on the end that looks at us
            FarMesh wall = new() { Plain = true }, top = new() { Plain = true }, pane = new() { Plain = true }, gate = new() { Plain = true }, sign = new() { Plain = true }; var number = 0;
            foreach (var (x, z, w, d, h) in new[] { (-66f, 22f, 34f, 22f, 11f), (72f, 26f, 38f, 24f, 12f), (-6f, 58f, 62f, 26f, 9f), (62f, 66f, 30f, 30f, 15f), (-70f, 62f, 40f, 24f, 13f) })
            {
                foreach (var q in new[] { wall, top, pane, gate, sign }) q.At = Matrix4x4.Translate(V(x, 0, z)); var rise = d * 0.17f; wall.Gable(Vector3.zero, V(w, h, d), rise, Look.Shed, top, 0.7f); for (var i = 0; i < 5; i++) { var a = (i - 2) * w * 0.19f; top.Box(V(a, h + rise - 0.5f, 0), V(2.6f, 1.5f, 1.8f), Look.Shed); top.Box(V(a, h + rise + 1, 0), V(3.2f, 0.14f, 2.6f), Look.Roof); } foreach (var e in new[] { -1, 1 }) top.Box(V(0, h - 0.62f, e * (d / 2 + 0.74f)), V(w + 1.5f, 0.42f, 0.12f), Look.Shed);
                var near = -d / 2 - 0.06f; var face = -Mathf.Sign(x) * (w / 2 + 0.06f); for (var i = 0; i < Mathf.FloorToInt(w / 7); i++) { var a = (i - (Mathf.FloorToInt(w / 7) - 1) / 2f) * 7; pane.Box(V(a, h - 2.7f, near), V(5.6f, 1.5f, 0.12f), Look.Offices); gate.Box(V(a, 0, near), V(4.4f, 5, 0.12f), Look.Shed); }
                for (var i = -1; i <= 1; i++) pane.Box(V(face, h - 2.7f, i * d * 0.29f), V(0.12f, 1.5f, d * 0.2f), Look.Offices); var r = new Rect(1520 / 2048f, 1 - (1360 + number % 3 * 134 + 130) / 2048f, 528 / 2048f, 130 / 2048f); number++; Vector3 S(float b, float y) => V(face * 1.004f + Mathf.Sign(face) * 0.05f, y, b * -Mathf.Sign(face)); if (Mathf.Abs(x) > 20) sign.Quad(S(3.6f, h - 0.6f), S(3.6f, h + 1.2f), S(-3.6f, h + 1.2f), S(-3.6f, h - 0.6f), Look.Shed, r); else sign.Quad(V(13, h - 5.2f, near - 0.1f), V(13, h - 3.4f, near - 0.1f), V(20.2f, h - 3.4f, near - 0.1f), V(20.2f, h - 5.2f, near - 0.1f), Look.Shed, r);
            }
            foreach (var (n, q, mat) in new[] { ("Walls", wall, clad), ("Roofs", top, roof), ("Panes", pane, DrydockAssets.Mat("WindowDark")), ("Gates", gate, shutter), ("Signs", sign, DrydockAssets.Mat("Terminal")) }) Far(k.Raw("Neighbour" + n, q.Done(), new[] { mat }));
            Seed(71); var paints = new[] { "Blue", "Rust", "Green", "Orange", "Grey", "White" }; foreach (var s in new[] { -1, 1 }) for (var i = 0; i < 7; i++) for (var n = 0; n < 2; n++) { var t = _r.Next(1, 5); for (var l = 0; l < t; l++) Far(k.Prop($"Container40_closed_{paints[_r.Next(6)]}", V(s * (52f + n * 13.2f), l * ContainerH, -19f + i * 4.4f), l % 2 * 180)); }
        }
    }
}
