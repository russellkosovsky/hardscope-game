using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// The shape of the ground inside the walls: one height function that everything else is placed on, and the mesh made from it.
    /// Vertex colour picks the material: R = packed road and hardstand, G = stones, B = burnt ground, A = loose drifted sand.
    /// </summary>
    public static class OutpostGround
    {
        public const float Half = 36f;

        /// <summary>Levelled ground: rectangle, height, how far the slope around it runs.</summary>
        struct Pad { public Rect R; public float Y, Blend, Road; public Pad(float x0, float z0, float x1, float z1, float y, float blend, float road = 0.6f) { R = Rect.MinMaxRect(x0, z0, x1, z1); Y = y; Blend = blend; Road = road; } }
        static readonly Pad[] Pads =
        {
            new(-29.5f, 8f, -12f, 20.5f, 0.55f, 3.2f, 0.5f),    // bunker
            new(-32f, -12.5f, -25f, -4f, 0.35f, 2.5f),          // south-west tower
            new(4f, 25f, 12.5f, 32f, 0.35f, 2.5f),              // north tower
            new(7f, -27.4f, 23f, -14.6f, 0f, 1.2f, 0.2f),       // two tents
            new(15.5f, -12.5f, 28.5f, -5.6f, 0.02f, 1.2f, 0.2f),// third tent
            new(13.5f, -1.5f, 29f, 11.8f, 0.12f, 2.2f, 1f),     // motor pool hardstand
            new(0.5f, 12.8f, 9.4f, 21f, 0.25f, 2f),             // generator yard
            new(-21f, -9f, -13.2f, -1f, 0.3f, 2f),              // water point
            new(-4f, -17.5f, 4.5f, -12.5f, 0.05f, 1.6f),        // southern container
            new(-5.4f, -28.3f, -1.8f, -24.8f, 0.05f, 1.2f)            // guard shack
        };

        public static readonly Vector2[][] Roads =
        {
            new Vector2[] { new(-9f, -60f), new(-9f, -30f), new(-9.4f, -18f), new(-9.2f, -6f), new(-9.6f, 4f), new(-9.2f, 14f), new(-7.5f, 20.5f), new(-3f, 23.2f), new(4f, 23.6f), new(12f, 23.4f), new(18.5f, 20f), new(20.2f, 14f), new(20.5f, 5f) },
            new Vector2[] { new(-9.3f, -9.5f), new(-2f, -10f), new(6f, -9.2f), new(11.5f, -5f), new(16f, -2.2f), new(21f, 1f) },
            new Vector2[] { new(-9.4f, -20f), new(-15f, -21.5f), new(-22f, -22.5f), new(-26f, -17f), new(-24f, -6f), new(-23.5f, 3f), new(-25f, 7f) }
        };

        /// <summary>Drainage cut: x, z and floor height. It starts at the gate yard, runs behind the tents and climbs out by the motor pool.</summary>
        public static readonly Vector3[] Trench = { new(-4.6f, 0.45f, -29.9f), new(0.6f, -1.5f, -30f), new(9f, -1.62f, -29.7f), new(15f, -1.62f, -29.9f), new(24.3f, -1.55f, -29.7f), new(28f, -1.55f, -27f), new(29.55f, -1.5f, -21.5f), new(29.4f, -1.45f, -13.6f), new(29.6f, 0.4f, -7.6f) };
        /// <summary>Steps out of the cut, between the two tents.</summary>
        public static readonly Vector3[] TrenchSteps = { new(15f, -1.62f, -29.9f), new(15f, -1.62f, -29.2f), new(15f, 0.1f, -25.4f) };
        /// <summary>Heaps of spoil: x, z, radius, height.</summary>
        static readonly (float x, float z, float r, float h)[] Mounds = { (2.4f, -28f, 1.1f, 0.5f), (25.7f, -27.7f, 1.2f, 0.55f), (28f, -15.4f, 0.9f, 0.4f), (-25.4f, -31.2f, 1.7f, 0.6f), (30.6f, 26.8f, 1.6f, 0.5f), (-30.8f, 24.2f, 1.5f, 0.55f), (9.8f, 11.2f, 1.2f, 0.35f) };
        public const float TrenchHalf = 1.12f, TrenchWall = 0.38f;

        static float N(float x, float z, float scale, int seed) => Mathf.PerlinNoise(x / scale + 100f + seed * 17.31f, z / scale + 100f + seed * 9.17f) * 2f - 1f;
        static float S(float a, float b, float v) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, v));
        static float RectDistance(Rect r, float x, float z) { var dx = Mathf.Max(r.xMin - x, 0, x - r.xMax); var dz = Mathf.Max(r.yMin - z, 0, z - r.yMax); return Mathf.Sqrt(dx * dx + dz * dz); }

        static float RoadDistance(float x, float z, out float side)
        {
            var best = 1e9f; side = 0; var p = new Vector2(x, z);
            foreach (var road in Roads) for (var i = 0; i < road.Length - 1; i++)
                { var a = road[i]; var d = road[i + 1] - a; var t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude); var o = p - (a + d * t); var l = o.magnitude; if (l < best) { best = l; side = Mathf.Abs(d.x * o.y - d.y * o.x) / d.magnitude; } }
            return best;
        }
        static float PathDistance(Vector3[] path, float x, float z, out float floor)
        {
            var best = 1e9f; floor = 0; var p = new Vector2(x, z);
            for (var i = 0; i < path.Length - 1; i++)
            { var a = new Vector2(path[i].x, path[i].z); var d = new Vector2(path[i + 1].x, path[i + 1].z) - a; var t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude); var l = (p - (a + d * t)).magnitude; if (l < best) { best = l; floor = Mathf.Lerp(path[i].y, path[i + 1].y, t); } }
            return best;
        }

        public static bool InPad(float x, float z) { foreach (var p in new[] { Pads[0], Pads[3], Pads[4], Pads[5] }) if (p.R.Contains(new Vector2(x, z))) return true; return false; }
        public static float RoadClear(float x, float z) => RoadDistance(x, z, out _);
        public static float TrenchClear(float x, float z) => Mathf.Min(PathDistance(Trench, x, z, out _), PathDistance(TrenchSteps, x, z, out _));
        /// <summary>Height without the drainage cut (what the banks and bridges sit on).</summary>
        public static float Bank(float x, float z)
        {
            var h = 0.22f + 0.22f * Mathf.Clamp((z - x) / 45f, -1f, 1f) + 0.2f * N(x, z, 17f, 1) + 0.09f * N(x, z, 6.5f, 2) + 0.022f * N(x, z, 1.9f, 3);
            // Impact furrow from the south-east, soil pushed up around the nose.
            Vector2 d = new Vector2(-1, 1).normalized, p = new(x, z); var along = Vector2.Dot(p, d); var across = Mathf.Abs(Vector2.Dot(p, new Vector2(d.y, -d.x)));
            var run = S(-15f, -8f, along) * (1 - S(5.4f, 7f, along)); h -= 0.36f * run * (1 - S(1.2f, 2.5f, across)); h += 0.2f * run * S(1.6f, 2.6f, across) * (1 - S(2.8f, 4.6f, across));
            h += 0.62f * Mathf.Exp(-((p - d * 8.1f).sqrMagnitude) / 2.6f);
            foreach (var (mx, mz, mr, mh) in Mounds) h += mh * Mathf.Exp(-((x - mx) * (x - mx) + (z - mz) * (z - mz)) / (mr * mr)) * (0.8f + 0.4f * N(x, z, 0.9f, 4));
            // Wind-blown sand against the walls.
            var edge = 32f - Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)); h += 0.42f * (1 - S(0.2f, 3.2f, edge)) * (0.45f + 0.55f * Mathf.Clamp01(0.5f + N(x, z, 8f, 5)));
            var r = RoadDistance(x, z, out var side); var road = 1 - S(1.9f, 3.6f, r); h = Mathf.Lerp(h, h - 0.07f, road); h -= 0.05f * road * Mathf.Exp(-Mathf.Pow((side - 0.95f) / 0.28f, 2)) * (0.6f + 0.4f * N(x, z, 2.6f, 7));
            float w = 0, y = 0, keep = 1; foreach (var pad in Pads) { var k = 1 - S(0, pad.Blend, RectDistance(pad.R, x, z)); if (k <= 0) continue; w += k; y += pad.Y * k; keep *= 1 - k; }
            if (w > 0) h = Mathf.Lerp(y / w + 0.012f * N(x, z, 1.6f, 11), h, keep);
            return h;
        }

        public static float Height(float x, float z)
        {
            var h = Bank(x, z);
            foreach (var path in new[] { Trench, TrenchSteps })
            {
                var d = PathDistance(path, x, z, out var floor); if (d > 4f || floor >= h) continue; var half = path == Trench ? TrenchHalf : 0.85f;
                var wall = Mathf.InverseLerp(half, half + TrenchWall, d); if (wall >= 1) { if (path == Trench) h += 0.16f * (1 - S(1.7f, 3.4f, d)) * Mathf.Clamp01((h - floor) / 1.2f); continue; }
                h = Mathf.Min(h, Mathf.Lerp(floor + 0.05f * N(x, z, 1.7f, 8) + 0.14f * d * d, h, wall));
            }
            return h;
        }
        public static Vector3 At(float x, float z, float lift = 0) => new(x, Height(x, z) + lift, z);
        public static Vector3 Normal(float x, float z) { const float e = 0.2f; return new Vector3(Height(x - e, z) - Height(x + e, z), 2 * e, Height(x, z - e) - Height(x, z + e)).normalized; }

        /// <summary>Which ground lies here, as vertex colour.</summary>
        public static Color Mask(float x, float z)
        {
            var road = 1 - S(1.6f, 3.4f, RoadDistance(x, z, out _) + 0.7f * N(x, z, 2.3f, 21)); foreach (var pad in Pads) road = Mathf.Max(road, pad.Road * (1 - S(0, 1.8f, RectDistance(pad.R, x, z) + 0.6f * N(x, z, 1.7f, 22))));
            var stones = S(0.15f, 0.75f, N(x, z, 5.2f, 23) * 0.7f + N(x, z, 1.9f, 24) * 0.5f) * (1 - road * 0.7f); var trench = PathDistance(Trench, x, z, out _); stones = Mathf.Max(stones, (1 - S(0.7f, 1.3f, trench)) * 0.8f);
            var burn = 1 - S(3.6f, 8f, new Vector2(x - 0.8f, z + 0.8f).magnitude + 1.6f * N(x, z, 3.1f, 25)); burn = Mathf.Max(burn, 0.9f * (1 - S(0.8f, 2.6f, new Vector2(x + 28.6f, z - 27.4f).magnitude + 0.5f * N(x, z, 1.3f, 26))));
            var edge = 32f - Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)); var sand = Mathf.Clamp01((1 - S(0.4f, 3.4f, edge)) + S(0.2f, 0.8f, N(x, z, 9f, 27)) * (1 - road));
            return new Color(Mathf.Clamp01(road), Mathf.Clamp01(stones), Mathf.Clamp01(burn), sand);
        }

        /// <summary>Grid lines: 0.4 m everywhere, 0.19 m across the drainage cut so its edges stay crisp.</summary>
        static List<float> Lines(params (float a, float b)[] fine)
        {
            var l = new List<float> { -Half }; while (l[^1] < Half - 0.05f) { var v = l[^1]; l.Add(Mathf.Min(Half, v + (fine.Any(f => v >= f.a && v < f.b) ? 0.19f : 0.4f))); }
            return l;
        }

        public static void Build(MapKit k, Material m)
        {
            var xs = Lines((12.8f, 17.2f), (26.2f, 31.6f)); var zs = Lines((-31.8f, -25f)); const int chunks = 6;
            for (var cx = 0; cx < chunks; cx++) for (var cz = 0; cz < chunks; cz++)
                {
                    int x0 = cx * (xs.Count - 1) / chunks, x1 = (cx + 1) * (xs.Count - 1) / chunks, z0 = cz * (zs.Count - 1) / chunks, z1 = (cz + 1) * (zs.Count - 1) / chunks; int w = x1 - x0 + 1, h = z1 - z0 + 1;
                    var v = new Vector3[w * h]; var n = new Vector3[w * h]; var uv = new Vector2[w * h]; var uv2 = new Vector2[w * h]; var c = new Color[w * h]; var t = new List<int>((w - 1) * (h - 1) * 6); var span = Mathf.Max(xs[x1] - xs[x0], zs[z1] - zs[z0]);
                    for (var j = 0; j < h; j++) for (var i = 0; i < w; i++)
                        { var q = j * w + i; float x = xs[x0 + i], z = zs[z0 + j]; v[q] = At(x, z); n[q] = Normal(x, z); uv[q] = new Vector2(x, z); uv2[q] = new Vector2(0.02f + 0.96f * (x - xs[x0]) / span, 0.02f + 0.96f * (z - zs[z0]) / span); c[q] = Mask(x, z); }
                    for (var j = 0; j < h - 1; j++) for (var i = 0; i < w - 1; i++)
                        { int a = j * w + i, b = a + 1, d = a + w, e = d + 1; if (Mathf.Abs(v[a].y - v[e].y) < Mathf.Abs(v[b].y - v[d].y)) t.AddRange(new[] { a, d, e, a, e, b }); else t.AddRange(new[] { a, d, b, b, d, e }); }
                    var mesh = new Mesh { vertices = v, normals = n, uv = uv, uv2 = uv2, colors = c }; mesh.SetTriangles(t, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds(); k.Raw($"Ground_{cx}{cz}", mesh, new[] { m }, default, SurfaceType.Sand);
                }
        }
    }
}
