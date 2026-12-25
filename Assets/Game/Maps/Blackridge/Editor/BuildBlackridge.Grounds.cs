using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>Courtyard, fence, the hillside the undead come over, and everything beyond it.</summary>
    public static partial class BuildBlackridge
    {
        static void Grounds()
        {
            k.Group("Courtyard"); Floor("Yard", -12f, XYard, 0, ZFence, 0, mCobble, null, 0.4f, Areaway);
            WZ("Yard_E_S", XYard, 0, 3.6f, 0, 4.2f, 0.4f, mBrick, mBrick); WZ("Yard_E_N", XYard, 16.2f, ZFence + 0.2f, 0, 4.2f, 0.4f, mBrick, mBrick); foreach (var (z0, z1) in new[] { (0f, 3.6f), (16.2f, ZFence + 0.3f) }) Block("Coping", XYard - 0.28f, XYard + 0.28f, 4.2f, 4.34f, z0, z1, mStone, 0.02f);
            // Fence: stone plinth to climb over at two gaps, iron between, chained gate in the middle.
            var gaps = new[] { -7f, 6.5f }; WX("Fence_Base", ZFence, -12f, XYard, 0, 0.7f, 0.4f, mStone, mStone); var bars = new List<(Vector3, Vector3, Quaternion)>();
            for (var x = -11.9f; x < 12.8f; x += 0.14f) if (gaps.All(g => Mathf.Abs(x - g) > 0.85f)) bars.Add((new Vector3(x, 1.75f, ZFence), new Vector3(0.022f, 2.1f, 0.022f), Quaternion.identity));
            foreach (var (a, b) in new[] { (-12f, -7.8f), (-6.2f, 5.7f), (7.3f, 13f) }) foreach (var y in new[] { 0.95f, 2.45f }) bars.Add((new Vector3((a + b) / 2, y, ZFence), new Vector3(b - a, 0.05f, 0.03f), Quaternion.identity));
            k.Boxes("Fence_Iron", bars, mIron, 0.003f, false);
            foreach (var g in gaps) { foreach (var s in new[] { -1, 1 }) Block("Gap_Post", g + s * 0.8f - 0.1f, g + s * 0.8f + 0.1f, 0.7f, 2.3f, ZFence - 0.1f, ZFence + 0.1f, mWood); Block("Gap_Beam", g - 0.95f, g + 0.95f, 2.12f, 2.3f, ZFence - 0.1f, ZFence + 0.1f, mWood); }

            k.Group("Hillside"); Terrain();
            // Roofs the undead cross, and the closed wing under them.
            Block("Laundry", -28.5f, -20.6f, -3f, Up, -13.1f, -3.6f, mBrick);
        }

        static float Smooth01(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        /// <summary>Height of the hillside. Flat where anyone walks, 2.6 m lower at the coal yard, falling to the valley in the north-west, climbing behind the ward.</summary>
        static float HeightAt(float x, float z)
        {
            var west = Smooth01(-24.8f, -30.2f, x) * Smooth01(17f, 11f, z); var h = Low * west;
            h -= Mathf.Max(0, -38 - x) * 0.22f; h -= Mathf.Pow(Mathf.Max(0, z - 30), 1.12f) * 0.17f; h += Mathf.Max(0, -22 - z) * 0.42f; h += Mathf.Max(0, x - 33) * 0.2f;
            var far = Mathf.Max(Mathf.Max(-38 - x, x - 33), Mathf.Max(z - 30, -22 - z)); if (far > 0) h += (Mathf.PerlinNoise(x * 0.05f + 7, z * 0.05f + 3) - 0.45f) * Mathf.Min(6, far * 0.25f) + (Mathf.PerlinNoise(x * 0.21f, z * 0.21f) - 0.5f) * Mathf.Min(1.2f, far * 0.1f);
            bool In(float x0, float x1, float z0, float z1) => x > x0 && x < x1 && z > z0 && z < z1;
            if (In(-30.35f, -9.55f, -0.75f, 9.95f)) return Low - 0.6f; if (In(-20.5f, 19.3f, -13.15f, -0.1f) || In(-24.7f, XYard, -0.1f, 20.9f) && x > -15.9f || In(-24.7f, -11, 12.3f, 20.9f) || (new Vector2(x, z) - new Vector2(Drum.x, Drum.z)).magnitude < 8.1f) return -0.4f;
            return h - 0.02f;
        }

        static void Terrain()
        {
            // Near ground has collision and fine cells with lines along every building edge; far ground is only looked at.
            List<float> Lines(float a, float b, float step, params float[] edges) { var l = new List<float>(); for (var v = a; v <= b + 0.01f; v += step) l.Add(v); foreach (var e in edges) { l.RemoveAll(v => Mathf.Abs(v - e) < 0.4f && Mathf.Abs(v - a) > 0.01f && Mathf.Abs(v - b) > 0.01f); l.Add(e - 0.06f); l.Add(e + 0.06f); } return l.Distinct().OrderBy(v => v).ToList(); }
            var xs = Lines(-46, 42, 1.25f, -30.4f, -24.8f, -20.6f, -16f, 19.4f, -9.5f); var zs = Lines(-28, 40, 1.25f, -13.24f, -0.8f, 10f, 12.2f, 21f); Sheet("Hill_Near", xs, zs, true, (_, _) => true, 0);
            var fx = Lines(-190, 170, 6f, -46f, 42f); var fz = Lines(-150, 210, 6f, -28f, 40f); Sheet("Hill_Far", fx, fz, false, (x, z) => !(x > -39 && x < 35 && z > -21 && z < 33), 0.35f);
        }
        static void Sheet(string n, List<float> xs, List<float> zs, bool collide, System.Func<float, float, bool> keep, float sink)
        {
            var t = new List<Vector3>();
            for (var i = 0; i < xs.Count - 1; i++) for (var j = 0; j < zs.Count - 1; j++)
                {
                    if (!keep((xs[i] + xs[i + 1]) / 2, (zs[j] + zs[j + 1]) / 2)) continue; Vector3 P(int a, int b) { float x = xs[a], z = zs[b]; return new Vector3(x, HeightAt(x, z) - (x > -45.9f && x < 41.9f && z > -27.9f && z < 39.9f ? sink : 0), z); }
                    Vector3 p = P(i, j), q = P(i, j + 1), r = P(i + 1, j + 1), s = P(i + 1, j); t.AddRange(new[] { p, q, r, p, r, s });
                }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; var map = new Dictionary<Vector3, int>(); var v = new List<Vector3>(); var ix = new List<int>();
            foreach (var p in t) { if (!map.TryGetValue(p, out var id)) { id = v.Count; map[p] = id; v.Add(p); } ix.Add(id); }
            mesh.SetVertices(v); mesh.SetTriangles(ix, 0); mesh.SetUVs(0, v.Select(p => new Vector2(p.x, p.z)).ToList()); mesh.SetUVs(1, v.Select(p => new Vector2(Mathf.InverseLerp(xs[0], xs[^1], p.x), Mathf.InverseLerp(zs[0], zs[^1], p.z))).ToList()); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            k.Raw(n, mesh, new[] { mGround }, default, collide ? SurfaceType.Dirt : null, collide ? 0.25f : 0.04f);
        }
    }
}
