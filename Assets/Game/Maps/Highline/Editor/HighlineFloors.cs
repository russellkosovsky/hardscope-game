using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using static Hardscope.EditorTools.HighlineLayout;

namespace Hardscope.EditorTools
{
    /// <summary>What work and weather left on the floors: where people walk, where water stands, tracks, spills, rust and the marks of the trades. Surfaces and pictures come from Tools/maps/highline/floors.py.</summary>
    public static partial class BuildHighline
    {
        // ---------------------------------------------------------------- the ways people take, x and z, east side
        static Vector2[] Way(params float[] xz) => Enumerable.Range(0, xz.Length / 2).Select(i => new Vector2(xz[2 * i], xz[2 * i + 1])).ToArray();
        static readonly Vector2[][] GroundWays = { Way(30, -13.2f, 30, 13.2f), Way(30, -10, 26.5f, -10, 24.8f, -12.4f, 20, -13, 15.6f, -12.6f, 13, -12.4f), Way(30, 3.3f, 26.5f, 3.3f, 25.2f, 0, 25.2f, -12.4f), Way(25.2f, -2.3f, 17.4f, -2.3f, 15, -3.7f, 13, -3.7f), Way(17.4f, -2.3f, 14.2f, 1.8f, 13, 2.2f), Way(30, 11, 26.5f, 11, 20.2f, 12.8f, 17, 11.2f, 14.4f, 6, 14.2f, 1.8f), Way(14.4f, 5.8f, 16, 5.8f), Way(22, -5.8f, 25.2f, -5.8f) };
        static readonly Vector2[][] UpWays = { Way(21.6f, 5.8f, 23.4f, 6.2f, 25.2f, 9, 24.6f, 12.4f, 19, 12.2f, 14.9f, 11.8f, 13, 11.6f), Way(23.4f, 6.2f, 18.7f, 7.8f, 14.9f, 11.8f), Way(14.4f, 2.9f, 14.9f, 11.8f) };
        static readonly Vector2[][] LowWays = { Way(33, -13.4f, 25.2f, -12.9f, 25.2f, -6, 19.4f, -7.6f, 14.4f, -4.4f, 13, -1.6f), Way(25.2f, -12.9f, 15, -13.6f, 14.4f, -4.4f), Way(16, -5.8f, 14.4f, -4.4f) };
        static float Walked(Vector2[][] ways, float x, float z)
        {
            var p = new Vector2(x, z); var d = 99f; foreach (var w in ways) for (var i = 1; i < w.Length; i++) { Vector2 a = w[i - 1], ab = w[i] - a; d = Mathf.Min(d, (p - a - ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude)).magnitude); }
            return Mathf.Lerp(0.76f, 0.06f, Mathf.SmoothStep(0, 1, (d - 0.4f) / 1.5f));
        }
        static float Ground(float x, float z) => Walked(GroundWays, x, z); static float Upstairs(float x, float z) => Walked(UpWays, x, z); static float Below(float x, float z) => Walked(LowWays, x, z);

        // ---------------------------------------------------------------- water stands along the edges, round the holes and where it drips from above, never on the ways
        static float From(Rect r, float x, float z) => new Vector2(Mathf.Max(0, Mathf.Max(r.xMin - x, x - r.xMax)), Mathf.Max(0, Mathf.Max(r.yMin - z, z - r.yMax))).magnitude;
        static float Pool(float d, float trod, float most = 0.60f) => Mathf.Lerp(-0.35f, most, Mathf.SmoothStep(0, 1, (1.35f - d) / 1.1f)) - Mathf.Max(0, trod - 0.25f);
        static float WaterGround(float x, float z) { var open = z < UpperS || x > Partition; var d = Mathf.Min(x < Partition ? Mathf.Abs(z - UpperS + 0.25f) : 99, open ? Mathf.Min(Mathf.Min(x - Edge, z + Half), Mathf.Min(Outer - x, Mathf.Min(From(DownHole, x, z), From(HallHole, x, z)))) : x - Edge + 0.5f, x > Partition ? Mathf.Min(Half - z, x - Partition + 0.3f) : 99); return Pool(d, Ground(x, z)); }
        static float WaterUp(float x, float z) => Pool(Mathf.Min(Mathf.Min(x - Edge, z - UpperS), Mathf.Min(Half - z, Mathf.Min(Partition - x, From(UpHole, x, z)))), Upstairs(x, z));
        static float WaterBelow(float x, float z) => Pool(Mathf.Min(Mathf.Min(x - Edge + 0.2f, From(DownHole, x, z) + 0.4f), From(HallHole, x, z)), Below(x, z), 0.52f);
        static float WaterDeck(float x, float z) => Mathf.Lerp(-0.4f, 0.62f, Mathf.SmoothStep(0, 1, (2.1f - new Vector2(x, z).magnitude) / 0.9f)); // round the foot of the crane

        /// <summary>Gives the top of a slab a grid of corners and colours them for the floor material: red less than 1 = trodden, blue less than 1 = water, more than 1 = never. The plain slab stays as the collider.</summary>
        static void Paint(GameObject g, Func<float, float, float> trod, Func<float, float, float> water)
        {
            const float cell = 0.5f; var f = g.GetComponent<MeshFilter>(); var r = g.GetComponent<MeshRenderer>(); var o = f.sharedMesh; var at = g.transform.position; Vector3[] v = o.vertices, n = o.normals; Vector2[] u = o.uv, l = o.uv2; var V0 = new List<Vector3>(); var N0 = new List<Vector3>(); var U0 = new List<Vector2>(); var L0 = new List<Vector2>(); var C0 = new List<Color>(); var subs = new List<List<int>>();
            void Add(Vector3 p, Vector3 q, Vector2 a, Vector2 b, Color c) { V0.Add(p); N0.Add(q); U0.Add(a); L0.Add(b); C0.Add(c); }
            for (var s = 0; s < o.subMeshCount; s++)
            {
                var from = o.GetTriangles(s); var to = new List<int>(); subs.Add(to);
                for (var i = 0; i + 5 < from.Length; i += 6)
                {
                    var six = from.Skip(i).Take(6).ToArray(); if (n[six[0]].y < 0.9f) { foreach (var j in six) { to.Add(V0.Count); Add(v[j], n[j], u[j], l[j], Color.white); } continue; }
                    int c00 = six.OrderBy(j => v[j].x + v[j].z).First(), c10 = six.OrderBy(j => v[j].z - v[j].x).First(), c01 = six.OrderBy(j => v[j].x - v[j].z).First(); Vector3 lo = v[c00], hi = new(v[c10].x, lo.y, v[c01].z);
                    List<float> Cut(float a, float b, float off) { var c = new List<float> { a }; for (var t = Mathf.Ceil((a + off) / cell) * cell - off; t < b - 0.06f; t += cell) if (t > a + 0.06f) c.Add(t); c.Add(b); return c; }
                    var xs = Cut(lo.x, hi.x, at.x); var zs = Cut(lo.z, hi.z, at.z); var first = V0.Count;
                    foreach (var x in xs) foreach (var z in zs) { float a = (x - lo.x) / (hi.x - lo.x), b = (z - lo.z) / (hi.z - lo.z), wx = Mathf.Abs(x + at.x), wz = z + at.z; Add(new Vector3(x, lo.y, z), Vector3.up, u[c00] + (u[c10] - u[c00]) * a + (u[c01] - u[c00]) * b, l[c00] + (l[c10] - l[c00]) * a + (l[c01] - l[c00]) * b, new Color(1 - (trod?.Invoke(wx, wz) ?? 0), 1, 1 - water(wx, wz), 1)); }
                    for (var a = 0; a < xs.Count - 1; a++) for (var b = 0; b < zs.Count - 1; b++) { var q = first + a * zs.Count + b; to.AddRange(new[] { q, q + 1, q + zs.Count + 1, q, q + zs.Count + 1, q + zs.Count }); }
                }
            }
            var m = new Mesh(); m.SetVertices(V0); m.SetNormals(N0); m.SetUVs(0, U0); m.SetUVs(1, L0); m.SetColors(C0); m.subMeshCount = subs.Count; for (var s = 0; s < subs.Count; s++) m.SetTriangles(subs[s], s); m.RecalculateTangents(); m.RecalculateBounds();
            k.Raw(g.name + "_Painted", m, r.sharedMaterials, at); UnityEngine.Object.DestroyImmediate(r); UnityEngine.Object.DestroyImmediate(f);
        }

        // ---------------------------------------------------------------- decals from the two sheets
        static Dictionary<string, string[]> _cells;
        /// <summary>One picture of a sheet. into = direction it is pressed in; on floors 'yaw' is where the top of the picture points.</summary>
        static void Stamp(string n, Vector3 at, Vector3 into, float yaw, float w, float h, float fade = 1, float reach = 26, float depth = 0.3f)
        {
            _cells ??= File.ReadAllLines(Dir + "/Decals/atlas.txt").Select(s => s.Split(' ')).ToDictionary(c => c[0]); if (!_cells.TryGetValue(n, out var c)) throw new Exception("no picture " + n + " on the decal sheets"); float I(int i) => int.Parse(c[i]);
            var d = k.Decal(D(c[1]), at, into, yaw, w, h, depth); d.uvScale = new Vector2(I(4) / I(6), I(5) / I(7)); d.uvBias = new Vector2(I(2) / I(6), 1 - (I(3) + I(5)) / I(7)); d.fadeFactor = fade; d.drawDistance = reach;
        }
        static void Lay(string n, float x, float y, float z, float yaw, float w, float h, float fade = 1, float reach = 26) => Stamp(n, V(x, y + 0.08f, z), Vector3.down, yaw, w, h, fade, reach);
        /// <summary>A long mark that runs from a in the direction of 'to'.</summary>
        static void Track(string n, float x, float y, float z, float to, float l, float w, float fade = 1, float reach = 30) => Lay(n, x, y, z, to - 90, l, w, fade, reach);

        static void Traces()
        {
            _cells = null; Seed(31); string Two(string n) => n + (R(0, 1) < 0.5f ? 1 : 2);
            foreach (var s in Sides)
            {
                float X(float x) => s * x; float T(float yaw) => s * yaw; Vector3 inw = V(-s, 0, 0), outw = V(s, 0, 0);
                foreach (var (x, y, z) in new[] { (17.2f, 0f, 13.2f), (19.9f, 0f, 10.0f), (15.2f, 0f, -11.2f), (31.4f, 0f, -11.3f), (28.2f, 0f, 5.2f), (22.8f, Up, 10.2f), (15.8f, Up, 13.4f), (20.6f, Down, -11.2f) }) Lay(Two("Splash"), X(x), y, z, R(0, 360), R(0.85f, 1.15f), R(0.85f, 1.15f), 0.75f);
                foreach (var (x, y, z) in new[] { (16.5f, 0f, 6.9f), (22.2f, 0f, 7.4f), (28.5f, 0f, -2.4f), (31.9f, 0f, 6.3f), (28.4f, 0f, 9.4f), (31.8f, 0f, -4.6f), (16.2f, 0f, -6.2f), (22.4f, 0f, -14.2f), (18.8f, Up, 14.2f), (16.4f, Up, 6.4f), (18.8f, Down, -14.6f), (17.0f, Down, -5.2f), (22.4f, Down, -5.0f) }) Lay("Pallet", X(x), y, z, R(-14, 14) + (R(0, 1) < 0.5f ? 90 : 0), 1.2f, 1.0f, R(0.55f, 0.95f));
                foreach (var (x, y, z, to, l) in new[] { (30.3f, 0f, 9.2f, 4f, 4.6f), (29.7f, 0f, -5.4f, 176f, 4.6f), (30.6f, 0f, 1.6f, 2f, 4.4f), (27.6f, 0f, 11f, 92f, 3.6f), (20.8f, 0f, -12.8f, 94f, 4.6f), (25.3f, 0f, -8.6f, 178f, 4.4f), (19.4f, 0f, 12.6f, 88f, 4.2f), (15.1f, 0f, 4.4f, 12f, 3.6f), (21.6f, Up, 12.3f, 91f, 4.4f), (22.6f, Down, -12.9f, 90f, 4.4f), (16.8f, Down, -6.2f, 118f, 4f) }) Track("Truck", X(x), y, z, T(to), l, 1.1f, R(0.7f, 1f));
                foreach (var (x, y, z, to) in new[] { (29.2f, 0f, 3.4f, 268f), (28.6f, 0f, -9.9f, 265f), (28.7f, 0f, 11.2f, 272f), (24.9f, 0f, -11.2f, 200f), (17.9f, 0f, -12.7f, 268f), (15.2f, 0f, 0.6f, 330f), (16.6f, 0f, -3.0f, 238f), (15.4f, 0f, 7.6f, 200f), (24.6f, Up, 7.4f, 40f), (15.0f, Up, 9.0f, 4f), (21.8f, Down, -6.8f, 262f), (31.0f, Down, -13.1f, 262f) }) Track("Boots", X(x), y, z, T(to), 2.8f, 0.7f, R(0.7f, 1f), 18);
                foreach (var (x, y, z, to) in new[] { (15.4f, 0f, -2.9f, 40f), (18.6f, 0f, 13.4f, 84f), (31.6f, 0f, -8.6f, 8f), (23.6f, Down, -8.8f, 170f) }) Track("Barrow", X(x), y, z, T(to), 3.8f, 0.95f); foreach (var (x, y, z, to) in new[] { (31.3f, 0f, 3.8f, 6f), (28.6f, 0f, -7.0f, 170f), (18.0f, 0f, -13.8f, 92f) }) Track("Tyre", X(x), y, z, T(to), 3.8f, 0.95f, 0.8f);
                foreach (var (x, y, z, to) in new[] { (19.8f, 0f, 11.4f, 100f), (29.9f, 0f, -4.6f, 60f), (22.2f, Up, 9.2f, 250f), (20.4f, 0f, -9.4f, 270f) }) Track("Drag", X(x), y, z, T(to), 2.6f, 1.3f); foreach (var (x, y, z) in new[] { (27.4f, 0f, -10f), (27.4f, 0f, 3.3f), (27.3f, 0f, 11f), (14.2f, 0f, 2.3f), (14.4f, 0f, -12.4f), (25.3f, 0f, -2.3f), (29.6f, Down, -12.9f), (14.0f, Up, 11.6f) }) Lay(Two("Mud"), X(x), y, z, R(0, 360), R(1.5f, 2.1f), R(1.5f, 2.1f), 0.8f);
                foreach (var (x, y, z) in new[] { (16.4f, 0f, 1.5f), (17.4f, 0f, 9.4f), (18.8f, Down, -12.4f), (21.4f, Up, 13.0f), (23.6f, Up, 13.1f), (17.2f, 0f, -12.0f) }) { Lay("Sawdust", X(x), y, z, R(0, 360), R(1.3f, 1.8f), R(1.3f, 1.8f), 0.95f); Offcuts(X(x), y, z, 9); }
                // water: runs on the edges of the slabs, stains under them, drops on the floor below
                for (var i = 0; i < 10; i++) Stamp("EdgeRuns", V(X(Edge), -0.22f, -14.4f + i * 3.2f), outw, 0, 3.2f, 0.55f, 0.95f, 34, 0.12f); for (var i = 0; i < 4; i++) { Stamp("EdgeRuns", V(X(Edge), Up - 0.22f, 3.8f + i * 3.3f), outw, 0, 3.2f, 0.55f, 0.95f, 34, 0.12f); Stamp("EdgeRuns", V(X(14.7f + i * 3.3f), Up - 0.22f, UpperS), Vector3.forward, 0, 3.2f, 0.55f, 0.95f, 34, 0.12f); Stamp("Soffit", V(X(14.6f + i * 3.4f), Up - Slab, UpperS + 0.5f), Vector3.up, 180, 3.2f, 0.9f, 0.9f); Stamp("Soffit", V(X(Edge + 0.5f), -Slab, -14f + i * 3.6f), Vector3.up, s * 90, 3.2f, 0.9f, 0.9f); }
                foreach (var (x, w) in new[] { (14.7f, 3.2f), (17.0f, 2.6f), (25.3f, 2.4f) }) Lay("Drips", X(x), 0, UpperS - 0.12f, 0, w, 0.7f);
                // rust where steel stands on concrete
                foreach (var (x, z) in new[] { (17.0f, 15.2f), (18.4f, 15.2f), (21.0f, 15.4f), (22.6f, 15.4f), (24.2f, 15.4f), (25.7f, 13.2f) }) Lay(Two("Rust"), X(x), 0, z, R(0, 360), 0.5f, 0.5f, 1, 18);
                // the trades
                foreach (var x in ColumnX) { foreach (var z in ColumnZ) Stamp("Level1", V(X(x - 0.276f), 1.08f, z), outw, 0, 0.52f, 0.26f, 1, 20, 0.08f); foreach (var z in new[] { -9.6f, -15.4f }) Stamp("Level1", V(X(x - 0.276f), Down + 1.08f, z), outw, 0, 0.52f, 0.26f, 1, 20, 0.08f); } Stamp("Level2", V(X(CoreIn - 0.17f), 1.22f, -3.75f), outw, 0, 0.8f, 0.4f); Stamp("Level2", V(X(Partition - 0.1f), 1.3f, 8.8f), outw, 0, 0.8f, 0.4f);
                foreach (var (n, x, z) in new[] { ("AxisC7", 13.7f, 8.6f), ("AxisC8", 19.6f, 8.6f), ("AxisD7", 13.7f, 15.5f), ("AxisD8", 19.6f, 15.5f) }) { Lay(n, X(x + 0.72f), 0, z - 0.6f, T(-90), 0.62f, 0.62f, 1, 20); if (z < 10) Lay(n, X(x + 0.72f), Up, z - 0.6f, T(-90), 0.62f, 0.62f, 1, 20); }
                foreach (var (n, x, y, z) in new[] { ("Core1", 24.9f, 0f, 6.3f), ("Core2", 25.5f, 0f, 6.4f), ("Core1", 17.6f, 0f, 14.4f), ("Core2", 14.8f, 0f, -7.6f), ("Core1", 29.2f, 0f, -8.6f), ("Core2", 32.2f, 0f, 1.4f), ("Core1", 17.4f, Up, 5.0f), ("Core2", 24.4f, Down, -10.8f) }) Lay(n, X(x), y, z, T(-90) + R(-12, 12), 0.5f, 0.5f, 1, 20);
                foreach (var (z, face) in new[] { (-5.6f, 1), (6.6f, 1), (-7.6f, -1), (0.2f, -1) }) Stamp("BoxE", V(X(Partition - face * 0.1f), 1.25f, z), V(face * s, 0, 0), 0, 0.42f, 0.42f, 1, 20); Stamp("Checked", V(X(CoreIn - 0.17f), 1.5f, 2.2f), outw, 0, 0.45f, 0.45f, 1, 20); Stamp("Checked", V(X(Partition + 0.1f), 1.4f, -2.2f), inw, 0, 0.45f, 0.45f, 1, 20);
                Stamp(s > 0 ? "StairL" : "StairR", V(X(CoreIn - 0.17f), 2.3f, 3.2f), outw, 0, 1.5f, 0.375f, 1, 32); foreach (var (x, y, z, yaw) in new[] { (17.0f, 0f, 8.0f, 90f), (29.4f, 0f, -0.6f, 0f), (20.4f, Down, -8.6f, 0f) }) Lay("Dims", X(x), y, z, yaw + R(-1, 1), 2.1f, 0.52f, 1, 20);
                foreach (var (x, y, z, yaw) in new[] { (28.2f, 0f, 3.3f, 90f), (28.2f, 0f, -10f, 90f), (14.7f, 0f, 5.8f, -90f), (24.0f, Up, 5.6f, 90f) }) Lay("KeepClear", X(x), y, z, T(-yaw), 1.7f, 0.42f, 1, 30);
                // the deck
                foreach (var (x, z, to) in new[] { (7.0f, 2.2f, 270f), (6.6f, -3.6f, 262f), (2.9f, -4.3f, 250f), (2.2f, 0.6f, 200f) }) Track("Boots", X(x), 0, z, T(to), 2.8f, 0.7f, 0.9f, 20); Lay(Two("Mud"), X(7.0f), 0, 2.2f, R(0, 360), 1.9f, 1.7f, 0.85f); Lay(Two("Splash"), X(3.4f), 0, -2.7f, R(0, 360), 1f, 0.9f, 0.7f); Lay("Sawdust", X(3.6f), 0, 0.3f, R(0, 360), 1.6f, 1.6f); Offcuts(X(3.6f), 0, 0.3f, 8); Lay("Pallet", X(6.6f), 0, 3.6f, 8, 1.2f, 1.0f, 0.9f); Track("Truck", X(5.6f), 0, 2.0f, T(88), 4.2f, 1.1f, 0.9f); Track("Drag", X(6.4f), 0, -2.2f, T(80), 2.4f, 1.2f);
            }
            Lay("MaxLoad", 0, 0, -4.9f, 0, 2.3f, 0.58f, 1, 34); foreach (var x in new[] { -0.85f, 0.85f }) foreach (var z in new[] { -0.85f, 0.85f }) Lay(Two("Rust"), x, 0, z, R(0, 360), 1.0f, 1.0f, 1, 30);
            foreach (var p in _feet) if (Mathf.Abs(p.x) > Edge + 0.05f && R(0, 1) < 0.34f) { var i = R(0.26f, 0.42f); Lay(Two("Rust"), p.x, p.y, p.z, R(0, 360), i, i, R(0.6f, 1f), 13); }
        }
        /// <summary>Ends of boards beside a saw: flat on the floor, no collision.</summary>
        static void Offcuts(float x, float y, float z, int n) => k.Boxes("Offcuts", Enumerable.Range(0, n).Select(_ => { var t = R(0.018f, 0.045f); return (V(x + R(-0.8f, 0.8f), y + t / 2, z + R(-0.7f, 0.7f)), V(R(0.07f, 0.42f), t, R(0.045f, 0.10f)), Yaw(R(0, 180))); }).ToArray(), planks, 0, false, 0);
    }
}
