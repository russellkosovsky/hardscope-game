using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace Hardscope.EditorTools
{
    /// <summary>The smallest layer: plaster that has fallen off the walls, leaves the wind brought in, grass in the joints. One mesh per room, no collision, no shadows.</summary>
    public static partial class BuildBlackridge
    {
        static Material mChip, mLeaf, mGrass;

        static void Litter()
        {
            var tex = Art + "Textures/T_DryLeaves_BC.png"; var ti = (TextureImporter)AssetImporter.GetAtPath(tex); if (!ti.mipMapsPreserveCoverage) { ti.alphaIsTransparency = true; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.5f; ti.SaveAndReimport(); }
            mLeaf = WorldMaterials.Cutout(Art + "Materials/M_DryLeaves.mat", AssetDatabase.LoadAssetAtPath<Texture2D>(tex)); mChip = WorldMaterials.Make(Art + "Materials/M_Chips.mat", k.Surface("BarePlaster")); mChip.SetColor("_BaseColor", new Color(0.66f, 0.63f, 0.56f)); EditorUtility.SetDirty(mChip);
            var gt = Art + "Textures/T_DeadGrass_BC.png"; var gi = (TextureImporter)AssetImporter.GetAtPath(gt); if (!gi.mipMapsPreserveCoverage) { gi.alphaIsTransparency = true; gi.mipMapsPreserveCoverage = true; gi.alphaTestReferenceValue = 0.5f; gi.wrapMode = TextureWrapMode.Clamp; gi.SaveAndReimport(); }
            mGrass = WorldMaterials.Cutout(Art + "Materials/M_DeadGrass.mat", AssetDatabase.LoadAssetAtPath<Texture2D>(gt), null, 0.07f, 0.35f); mGrass.SetColor("_BaseColor", new Color(0.78f, 0.76f, 0.70f)); mGrass.SetFloat("_Smoothness", 0.12f); EditorUtility.SetDirty(mGrass);
            k.Group("Litter"); var s = 100;
            // Chips gather under the walls; leaves come in where the glass is out.
            Chips("Ward", -15.6f, -1, -12.84f, -3.84f, 0, 900, s++); Chips("HallA", -15.6f, -1, -3.6f, -0.4f, 0, 620, s++); Chips("HallB", -15.6f, -12.4f, -0.4f, 10.2f, 0, 460, s++); Chips("Dining", -0.6f, 15.4f, -12.84f, -0.4f, 0, 1000, s++); Chips("Stairs", -20.2f, -16, -12.84f, -3.84f, 0, 200, s++); Chips("UpperHall", -15.6f, 19, -3.6f, -0.4f, Up, 1050, s++); Chips("Cells", -15.6f, -1, -9.2f, -6.6f, Up, 480, s++); Chips("Cell", -12.7f, -7.1f, -12.84f, -9.4f, Up, 240, s++); Chips("Nurses", -12.6f, -5.3f, -6.4f, -3.84f, Up, 160, s++); Chips("Day", -0.6f, 7.4f, -12.84f, -3.84f, Up, 620, s++, Hole); Chips("Morgue", -24.4f, -12.4f, 12.6f, 20.6f, 0, 420, s++); Chips("Boilers", -30, -18.2f, -0.4f, 9.6f, Low, 420, s++);
            Leaves("HallA", -12, -2, -3.4f, -0.45f, 0, 240, s++, 0); Leaves("HallB", -15.4f, -12.45f, 0.5f, 10, 0, 160, s++, 0); Leaves("Ward", -15, -1.4f, -12.8f, -9.6f, 0, 150, s++, 0); Leaves("Dining", 3.5f, 13.5f, -3.5f, -0.45f, 0, 170, s++, 0); Leaves("DiningS", 1.6f, 13.4f, -12.8f, -10.4f, 0, 110, s++, 0); Leaves("UpperHall", -15.4f, 15.6f, -3.4f, -0.45f, Up, 330, s++, 0); Leaves("Balcony", -2.3f, 6.3f, 0.1f, 2.2f, Up, 170, s++, 0.4f);
            // Dead grass: thick on the hill, a fringe under the walls, a few blades between the cobbles.
            Grass("Hill", 3400, s++, 0.7f, 1.5f, r => { var p = new Vector2(Rnd(r, -33, 28), Rnd(r, 20.7f, 39)); return Mathf.PerlinNoise(p.x * 0.17f + 3, p.y * 0.17f) < 0.34f ? null : p; }); Grass("BackYard", 1300, s++, 0.6f, 1.3f, r => { var p = new Vector2(Rnd(r, -20, 24), Rnd(r, -27, -13.7f)); return Mathf.PerlinNoise(p.x * 0.2f, p.y * 0.2f + 9) < 0.42f ? null : p; }); Grass("CoalYard", 260, s++, 0.6f, 1.1f, r => new Vector2(Rnd(r, -44, -31), Rnd(r, -2, 14)));
            Grass("YardWalls", 520, s++, 0.35f, 0.95f, r => { var p = Near(r, -11.9f, 12.8f, 0.1f, 19.7f, 1); return p.y < 0.9f && p.x > -3 && p.x < 7 || p.x < -9.5f && p.y > 1.6f && p.y < 9 ? null : p; }); Grass("Beds", 330, s++, 0.6f, 1.25f, r => r.NextDouble() < 0.7 ? new Vector2(Rnd(r, -11.8f, 12.4f), Rnd(r, 18.5f, 19.8f)) : new Vector2(Rnd(r, 9.5f, 12.7f), Rnd(r, 16.3f, 18.6f))); Grass("TreeBed", 60, s++, 0.5f, 1f, r => { var a = Rnd(r, 0, 6.28f); var d = Rnd(r, 0.9f, 1.85f); return new Vector2(-6.8f + Mathf.Cos(a) * d, 13.9f + Mathf.Sin(a) * d); }); Grass("Joints", 240, s++, 0.16f, 0.4f, r => new Vector2(Rnd(r, -11.5f, 12.5f), Rnd(r, 0.6f, 18.4f)));
            Leaves("Yard", -11.9f, 12.8f, 0.1f, 19.7f, 0, 2600, s++, 0.55f); Leaves("Tree", -9.6f, -4, 11.2f, 16.8f, 0.06f, 520, s++, 0); Leaves("Areaway", -11.9f, -9.9f, 6.3f, 8.5f, Low, 170, s++, 0); Leaves("Theatre", 10, 24.6f, 4, 16, 0.02f, 200, s++, 0, 7.4f);
        }

        static Vector2 Near(Random r, float x0, float x1, float z0, float z1, float walls)
        {
            var p = new Vector2(Rnd(r, x0, x1), Rnd(r, z0, z1)); if (r.NextDouble() > walls) return p; var d = (float)(r.NextDouble() * r.NextDouble()) * 0.75f + 0.02f; switch (r.Next(4)) { case 0: p.x = x0 + d; break; case 1: p.x = x1 - d; break; case 2: p.y = z0 + d; break; default: p.y = z1 - d; break; } return p;
        }
        static void Small(string n, List<Vector3> v, List<Vector3> nn, List<Vector2> uv, List<int> t, Material m) { var mesh = new Mesh { indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; mesh.SetVertices(v); mesh.SetNormals(nn); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds(); k.Raw(n, mesh, new[] { m }).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; }

        static void Chips(string name, float x0, float x1, float z0, float z1, float y, int count, int seed, params Rect[] not)
        {
            var r = new Random(seed); var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (var i = 0; i < count; i++)
            {
                var p = Near(r, x0, x1, z0, z1, 0.86f); if (not.Any(h => h.Contains(p))) continue; var size = 0.008f + 0.05f * Mathf.Pow((float)r.NextDouble(), 3.2f); var high = size * Rnd(r, 0.18f, 0.5f); var sides = 4 + r.Next(3); var q = Quaternion.Euler(Rnd(r, -14, 14), Rnd(r, 0, 360), Rnd(r, -14, 14)); var c = new Vector3(p.x, y, p.y); var ring = Enumerable.Range(0, sides).Select(j => { var a = (j + Rnd(r, -0.3f, 0.3f)) / sides * Mathf.PI * 2; return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * size * Rnd(r, 0.6f, 1.15f); }).ToArray(); var u = new Vector2(Rnd(r, 0, 9), Rnd(r, 0, 9));
                var b = v.Count; foreach (var e in ring) { v.Add(c + q * (e * 0.86f + Vector3.up * high)); n.Add(q * Vector3.up); uv.Add(u + new Vector2(e.x, e.z)); } for (var j = 1; j < sides - 1; j++) t.AddRange(new[] { b, b + j + 1, b + j });
                for (var j = 0; j < sides; j++) { var k2 = (j + 1) % sides; var a0 = c + q * (ring[j] * 0.86f + Vector3.up * high); var a1 = c + q * (ring[k2] * 0.86f + Vector3.up * high); var o = q * (ring[j] + ring[k2]).normalized; var w = v.Count; v.AddRange(new[] { c + q * ring[j], c + q * ring[k2], a1, a0 }); for (var l = 0; l < 4; l++) n.Add(o); uv.AddRange(new[] { u, u + Vector2.right * size, u + Vector2.one * size, u + Vector2.up * size }); t.AddRange(new[] { w, w + 2, w + 1, w, w + 3, w + 2 }); }
            }
            Small("Chips_" + name, v, n, uv, t, mChip);
        }

        /// <summary>Tussocks on crossed cards. Vertex colour R keeps the roots still while the tips move in the wind.</summary>
        static void Grass(string name, int count, int seed, float small, float big, System.Func<Random, Vector2?> where)
        {
            var r = new Random(seed); var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
            for (var i = 0; i < count; i++)
            {
                if (where(r) is not { } p || (p - new Vector2(-1, 10.2f)).magnitude < 2.15f || (p - new Vector2(Drum.x, Drum.z)).magnitude < 8.3f) continue; var y = Mathf.Max(HeightAt(p.x, p.y), p.x > -12 && p.x < 13 && p.y > 0 && p.y < 20 ? 0 : -99) - 0.02f; var s = Rnd(r, small, big) * 0.7f; var yaw = Rnd(r, 0, 180); var o = new Vector2(r.Next(2) * 0.5f, r.Next(2) * 0.5f);
                for (var j = 0; j < 2; j++) { var d = Quaternion.Euler(0, yaw + j * 78, 0) * Vector3.right * s / 2; var lean = new Vector3(Rnd(r, -0.12f, 0.12f), 0, Rnd(r, -0.12f, 0.12f)) * s; var q = new Vector3(p.x, y, p.y); var b = v.Count; v.AddRange(new[] { q - d, q + d, q + d + Vector3.up * s + lean, q - d + Vector3.up * s + lean }); for (var l = 0; l < 4; l++) { n.Add(Vector3.up); c.Add(l < 2 ? Color.white : new Color(0, 1, 1, 1)); } uv.AddRange(new[] { o, o + new Vector2(0.5f, 0), o + new Vector2(0.5f, 0.5f), o + new Vector2(0, 0.5f) }); t.AddRange(new[] { b, b + 3, b + 2, b, b + 2, b + 1 }); }
            }
            var mesh = new Mesh { indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds(); k.Raw("Grass_" + name, mesh, new[] { mGrass }).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <param name="inside">limit to this radius round the theatre's centre, 0 = no limit</param>
        static void Leaves(string name, float x0, float x1, float z0, float z1, float y, int count, int seed, float walls, float inside = 0)
        {
            var r = new Random(seed); var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (var i = 0; i < count; i++)
            {
                var p = Near(r, x0, x1, z0, z1, walls); if (walls == 0 && Mathf.PerlinNoise(p.x * 0.9f + seed, p.y * 0.9f) < 0.45f) continue; if (inside > 0 && (p - new Vector2(Drum.x, Drum.z)).magnitude > inside || y == 0 && Areaway.Contains(p)) continue;
                var s = Rnd(r, 0.05f, 0.10f); var q = Quaternion.Euler(Rnd(r, -16, 16), Rnd(r, 0, 360), Rnd(r, -16, 16)); var c = new Vector3(p.x, y + 0.012f + Rnd(r, 0, 0.018f), p.y); var o = new Vector2(r.Next(2) * 0.5f, r.Next(2) * 0.5f); var curl = Rnd(r, 0.05f, 0.35f) * s; var b = v.Count;
                foreach (var (a, h) in new[] { (-0.5f, 1f), (0f, 0f), (0.5f, 1f) }) foreach (var l in new[] { 0f, 1f }) { v.Add(c + q * new Vector3(a * s, h * curl, (l - 0.5f) * s)); n.Add(q * new Vector3(a * 0.5f, 1, 0).normalized); uv.Add(o + new Vector2((a + 0.5f) * 0.5f, l * 0.5f)); } for (var j = 0; j < 2; j++) t.AddRange(new[] { b + j * 2, b + j * 2 + 1, b + j * 2 + 3, b + j * 2, b + j * 2 + 3, b + j * 2 + 2 });
            }
            Small("Leaves_" + name, v, n, uv, t, mLeaf);
        }
    }
}
