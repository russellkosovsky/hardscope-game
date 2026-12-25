using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    public static partial class BuildPracticeRange
    {
        static float N(float x, float z, float scale, int seed) => Mathf.PerlinNoise(x / scale + 200f + seed * 17.31f, z / scale + 200f + seed * 9.17f) * 2f - 1f;
        static float S(float a, float b, float v) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, v));

        /// <summary>The quarry floor, its berms and the hills round it. Everything stands on this.</summary>
        public static float Height(float x, float z)
        {
            var graded = 0.05f * N(x, z, 9, 1) + 0.025f * N(x, z, 2.6f, 2); if (x is > -13.6f and < 13.6f && z is > -7.6f and < 1.4f) graded = -0.02f;
            float Berm(float at, float half, float high) { var d = Mathf.Abs(x - at); return high * (1 - S(half * 0.12f, half, d)) * (1 + 0.13f * N(x, z, 7, 3) + 0.05f * N(x, z, 2.2f, 4)); }
            var h = graded; var open = S(-7.4f, -6.4f, z) * (1 - S(-2.6f, -1.6f, z));                                                        // the way through to the lane
            h += Berm(-30.5f, 8.5f, 4.6f); h += Berm(27.2f, 5.4f, 3.3f) * (1 - open); h += Berm(51f, 9f, 5f);
            h += 6.8f * S(147, 160, z) * (1 + 0.1f * N(x, z, 8, 5)); h += 4.2f * S(-10.5f, -17, z) * (1 + 0.12f * N(x, z, 7, 6)); h += 0.5f * S(62, 74, z) * (1 - S(20, 24, x)) * (1 - S(80, 92, z)) * 0.4f; h += 4 * S(66, 78, z) * S(29, 33, x);
            // Beyond the berms the land climbs into dry hills.
            var r = new Vector2(x - 8, z - 60).magnitude; var far = S(110, 420, r); h += far * (34 + 26 * N(x, z, 150, 7) + 14 * N(x, z, 62, 8) + 4.5f * N(x, z, 23, 9)) + S(85, 150, r) * 2.5f * N(x, z, 31, 10); return h;
        }

        static void Land()
        {
            k.Group("Land"); Material M(string n) { foreach (var d in new[] { "Assets/Game/Environment/Surfaces/", "Assets/Game/Maps/Outpost/Surfaces/" }) { var m = AssetDatabase.LoadAssetAtPath<Material>($"{d}{n}/M_{n}.mat"); if (m) return m; } throw new System.Exception("no surface " + n); }
            var near = WorldMaterials.Make(Folder + "/Materials/M_RangeGround.mat", M("DirtPacked"), WorldMaterials.Mapping.UV, 2, M("SandStony")); near.SetFloat("_BlendNoise", 0.35f); near.SetTextureScale("_BaseMap", Vector2.one / 3.1f); near.SetFloat("_MetersPerTile2", 0.21f); var hill = WorldMaterials.Make(Folder + "/Materials/M_RangeHill.mat", M("SandStony"), WorldMaterials.Mapping.Planar, 6.5f, M("DirtPacked")); hill.SetFloat("_BlendNoise", 0.5f);
            Tile("Floor", new Rect(-42, -26, 104, 110), 1f, near, true); Tile("FloorFar", new Rect(-42, 84, 104, 84), 1.5f, near, true); Ring(hill);
        }
        /// <summary>Vertex colour R: 1 = trodden dirt on the flat, 0 = stony sand on the slopes and edges.</summary>
        static Color Paint(float x, float z)
        {
            var e = 0.6f; var slope = new Vector2(Height(x + e, z) - Height(x - e, z), Height(x, z + e) - Height(x, z - e)).magnitude / (2 * e); var floor = 1 - S(0.12f, 0.35f, slope); var track = Mathf.Exp(-Mathf.Pow((x - 1.5f * Mathf.Sin(z * 0.05f)) / 7f, 2)); var lane = Mathf.Exp(-Mathf.Pow((x - LaneX) / 3f, 2)) * (z < 70 ? 1 : 0);
            return new Color(Mathf.Clamp01(floor * (0.25f + 0.75f * Mathf.Max(track, lane)) + 0.18f * N(x, z, 5, 12)), 1, 1, 1);
        }
        static void Tile(string name, Rect r, float cell, Material m, bool collide)
        {
            const float part = 26; for (var x0 = r.xMin; x0 < r.xMax - 0.1f; x0 += part) for (var z0 = r.yMin; z0 < r.yMax - 0.1f; z0 += part) k.Raw($"{name}_{x0:0}_{z0:0}", Grid(x0, z0, Mathf.Min(part, r.xMax - x0), Mathf.Min(part, r.yMax - z0), cell), new[] { m }, default, collide ? SurfaceType.Dirt : null, 0.35f);
        }
        static Mesh Grid(float x0, float z0, float w, float d, float cell)
        {
            var nx = Mathf.Max(1, Mathf.RoundToInt(w / cell)); var nz = Mathf.Max(1, Mathf.RoundToInt(d / cell)); var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var u2 = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>(); const float e = 0.5f;
            for (var j = 0; j <= nz; j++) for (var i = 0; i <= nx; i++) { var x = x0 + w * i / nx; var z = z0 + d * j / nz; v.Add(new Vector3(x, Height(x, z), z)); n.Add(new Vector3(Height(x - e, z) - Height(x + e, z), 2 * e, Height(x, z - e) - Height(x, z + e)).normalized); u.Add(new Vector2(x, z)); u2.Add(new Vector2(0.01f + 0.98f * i / nx, 0.01f + 0.98f * j / nz)); c.Add(Paint(x, z)); }
            for (var j = 0; j < nz; j++) for (var i = 0; i < nx; i++) { var a = j * (nx + 1) + i; t.AddRange(new[] { a, a + nx + 1, a + 1, a + 1, a + nx + 1, a + nx + 2 }); } var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetUVs(1, u2); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }
        /// <summary>Hills out to half a kilometre, in rings that get coarser, lit by probes. Fine enough not to look folded through a scope.</summary>
        static void Ring(Material m)
        {
            // The first ring lies under the edge of the near floor and well below it: on the edge itself its long triangles left holes one could see the sky through.
            const int around = 360; var radii = new List<float>(); for (var r = -4f; r < 440; r += 7 + 0.045f * Mathf.Max(0, r)) radii.Add(r); var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>(); var centre = new Vector2(10, 71); var half = new Vector2(51.6f, 96.6f);
            for (var j = 0; j < radii.Count; j++) for (var i = 0; i <= around; i++)
                { var a = i * Mathf.PI * 2 / around; var d = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); var s = Mathf.Min(half.x / Mathf.Max(0.001f, Mathf.Abs(d.x)), half.y / Mathf.Max(0.001f, Mathf.Abs(d.y))); var p = centre + d * (s + radii[j]); const float e = 3; v.Add(new Vector3(p.x, Height(p.x, p.y) - (j == 0 ? 1.5f : 0), p.y)); n.Add(new Vector3(Height(p.x - e, p.y) - Height(p.x + e, p.y), 2 * e, Height(p.x, p.y - e) - Height(p.x, p.y + e)).normalized); u.Add(p); c.Add(new Color(Mathf.Clamp01(0.75f + 0.5f * N(p.x, p.y, 40, 14)), 1, 1, 1)); }
            for (var j = 0; j < radii.Count - 1; j++) for (var i = 0; i < around; i++) { var a = j * (around + 1) + i; t.AddRange(new[] { a, a + around + 1, a + 1, a + 1, a + around + 1, a + around + 2 }); }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, u); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds(); k.Raw("Hills", mesh, new[] { m });
        }
    }
}
