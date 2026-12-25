using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    public static partial class BuildPracticeRange
    {
        static readonly Dictionary<string, Mesh> _made = new();

        static void Parts()
        {
            _made.Clear(); System.IO.Directory.CreateDirectory(Folder + "/Materials");
            Material Make(string name, Color c, float smooth, float metal, Material grain, float bump) { var m = PropBuilder.Load(Folder + "/Materials", name); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); if (grain) { m.SetTexture("_BumpMap", grain.GetTexture("_BumpMap")); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); m.SetTextureScale("_BaseMap", Vector2.one * 0.7f); } m.enableInstancing = true; EditorUtility.SetDirty(m); return m; }
            _steel = Make("M_RangeSteel", new Color(0.9f, 0.9f, 0.9f), 0.36f, 0, _rust, 0.35f); _steel.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/T_RangeSteel_BC.jpg")); _steel.SetTextureScale("_BaseMap", Vector2.one); // one metre, see Tools/maps/range_steel.py
            _orange = Make("M_RangeOrange", new Color(0.74f, 0.18f, 0.015f), 0.45f, 0, _rust, 0.15f); _rubber = Make("M_RangeRubber", new Color(0.075f, 0.08f, 0.086f), 0.36f, 0, null, 0); _dark = Make("M_RangeTyre", new Color(0.035f, 0.034f, 0.033f), 0.28f, 0, _burlap, 0.4f);
            _paper = Make("M_RangePaper", new Color(0.8f, 0.77f, 0.69f), 0.12f, 0, null, 0); _sign = Make("M_RangeSign", new Color(0.17f, 0.2f, 0.14f), 0.08f, 0, null, 0); // matt: on shiny paint the lamps wash the words out
            _glow = Make("M_RangeTube", new Color(1f, 0.93f, 0.8f), 0.5f, 0, null, 0); _glow.Glow(new Color(1f, 0.89f, 0.74f) * 5f, null, true);
            k.SetPhysics(_steel, SurfaceType.Metal); k.SetPhysics(_orange, SurfaceType.Metal); k.SetPhysics(_dark, SurfaceType.Fabric);
        }
        static void SaveParts() { const string p = Folder + "/Range_Parts.asset"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(new Mesh { name = "Range_Parts" }, p); foreach (var m in _made.Values) AssetDatabase.AddObjectToAsset(m, p); }

        /// <summary>A loose piece: moves, lit by probes.</summary>
        static GameObject Part(string name, Mesh mesh, Material m, Transform under, Vector3 at) { var g = new GameObject(name); g.transform.SetParent(under, false); g.transform.localPosition = at; g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.receiveGI = ReceiveGI.LightProbes; return g; }
        static Mesh Get(string key, Func<Mesh> make) { if (_made.TryGetValue(key, out var m)) return m; m = make(); m.name = key; m.RecalculateTangents(); m.RecalculateBounds(); return _made[key] = m; }

        /// <summary>An outline (anticlockwise seen from -Z) cut from plate, edges softened.</summary>
        static Mesh Plate(List<Vector2> o, float thick, Vector2 paint = default)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); var h = thick / 2; var mid = Vector2.zero; foreach (var p in o) mid += p / o.Count;
            foreach (var s in new[] { -1, 1 }) { var a = v.Count; v.Add(new Vector3(mid.x, mid.y, s * h)); n.Add(new Vector3(0, 0, s)); u.Add(mid + paint); foreach (var p in o) { v.Add(new Vector3(p.x, p.y, s * h)); n.Add(new Vector3(0, 0, s)); u.Add(p + paint); } for (var i = 0; i < o.Count; i++) { var b = a + 1 + i; var c = a + 1 + (i + 1) % o.Count; if (s < 0) t.AddRange(new[] { a, c, b }); else t.AddRange(new[] { a, b, c }); } }
            for (var i = 0; i < o.Count; i++) { var p = o[i]; var q = o[(i + 1) % o.Count]; var d = (q - p).normalized; var nn = new Vector3(d.y, -d.x, 0); var a = v.Count; foreach (var (x, z) in new[] { (p, -h), (q, -h), (q, h), (p, h) }) { v.Add(new Vector3(x.x, x.y, z)); n.Add(nn); u.Add(new Vector2(x.x + x.y, z)); } t.AddRange(new[] { a, a + 1, a + 2, a, a + 2, a + 3 }); }
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); return m;
        }
        /// <summary>Worn = the thick of the bullet marks lies in the middle. Small and far plates stay almost white, or they would drown in the sand.</summary>
        static Mesh Disc(float r, float thick, bool worn = false) => Get($"Disc_{r:0.000}_{thick:0.000}{(worn ? "_Worn" : "")}", () => { var o = new List<Vector2>(); for (var i = 0; i < 40; i++) { var a = i * Mathf.PI * 2 / 40; o.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); } return Plate(o, thick, worn ? default : new Vector2(0.5f, 0.27f)); });
        static Mesh PopperShape(float s) => Get($"Popper_{s:0.00}", () => { var o = new List<Vector2> { new(-0.1f * s, 0), new(0.1f * s, 0), new(0.06f * s, 0.42f * s) }; for (var i = 0; i <= 22; i++) { var a = Mathf.Lerp(-62, 242, i / 22f) * Mathf.Deg2Rad; o.Add(new Vector2(Mathf.Cos(a) * 0.15f * s, 0.8f * s + Mathf.Sin(a) * 0.15f * s)); } o.Add(new(-0.06f * s, 0.42f * s)); return Plate(o, 0.012f); });
        static Mesh ManShape() => Get("Man", () => { var half = new List<Vector2> { new(0.15f, 0), new(0.2f, 0.12f), new(0.225f, 0.36f), new(0.225f, 0.47f), new(0.2f, 0.53f), new(0.1f, 0.57f), new(0.075f, 0.6f), new(0.085f, 0.66f), new(0.082f, 0.72f), new(0.05f, 0.77f), new(0f, 0.785f) }; var o = new List<Vector2>(half); for (var i = half.Count - 2; i >= 0; i--) o.Add(new Vector2(-half[i].x, half[i].y)); return Plate(o, 0.012f); });

        /// <summary>Rings of ellipses skinned into one smooth body.</summary>
        static Mesh Loft((float y, float rx, float rz, float z)[] rings, int sides, float square = 2f)
        {
            var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
            foreach (var r in rings) for (var i = 0; i <= sides; i++) { var a = i * Mathf.PI * 2 / sides; var c = Mathf.Cos(a); var s = Mathf.Sin(a); v.Add(new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2 / square) * r.rx, r.y, Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 2 / square) * r.rz + r.z)); u.Add(new Vector2(i * 1f / sides, r.y)); }
            for (var j = 0; j < rings.Length - 1; j++) for (var i = 0; i < sides; i++) { var a = j * (sides + 1) + i; var b = a + sides + 1; t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateNormals(); var n = m.normals; for (var j = 0; j < rings.Length; j++) { var a = j * (sides + 1); var x = (n[a] + n[a + sides]).normalized; n[a] = n[a + sides] = x; } m.normals = n; return m;
        }
        static Mesh Tube(float r, float h) => Get($"Tube_{r:0.000}_{h:0.00}", () => Loft(new[] { (-h / 2, 0.0001f, 0.0001f, 0f), (-h / 2, r, r, 0f), (h / 2, r, r, 0f), (h / 2, 0.0001f, 0.0001f, 0f) }, 14));
        static Mesh Bar(float r, float h) => Tube(r, h);
        static Mesh ChamferBox(Vector3 s) => Get($"Box_{s.x:0.00}_{s.y:0.00}_{s.z:0.00}", () => { var h = s / 2; var c = Mathf.Min(0.012f, h.y * 0.5f); return Loft(new[] { (-h.y, 0.001f, 0.001f, 0f), (-h.y, h.x - c, h.z - c, 0f), (-h.y + c, h.x, h.z, 0f), (h.y - c, h.x, h.z, 0f), (h.y, h.x - c, h.z - c, 0f), (h.y, 0.001f, 0.001f, 0f) }, 40, 14); });

        /// <summary>The training torso: waist, ribs, shoulders cut short, neck, and a head with a face. Faces +Z, origin at the waist cut.</summary>
        static Mesh Torso() => Get("Torso", () =>
        {
            // Key sections: height, half width, half depth, how far forward. Everything between is interpolated smoothly.
            var key = new (float y, float x, float z, float f)[]
            {
                (0f, 0.150f, 0.098f, 0.002f), (0.08f, 0.149f, 0.099f, 0.004f), (0.15f, 0.152f, 0.102f, 0.006f), (0.22f, 0.163f, 0.110f, 0.008f), (0.29f, 0.178f, 0.119f, 0.010f), (0.35f, 0.193f, 0.123f, 0.010f), (0.405f, 0.209f, 0.118f, 0.004f), (0.45f, 0.220f, 0.105f, -0.004f), (0.485f, 0.213f, 0.090f, -0.010f), (0.51f, 0.178f, 0.076f, -0.014f), (0.53f, 0.122f, 0.066f, -0.014f), (0.548f, 0.080f, 0.060f, -0.010f), (0.575f, 0.061f, 0.059f, -0.002f), (0.60f, 0.057f, 0.060f, 0.002f),
                (0.618f, 0.056f, 0.066f, 0.010f), (0.630f, 0.052f, 0.078f, 0.020f), (0.645f, 0.060f, 0.086f, 0.018f), (0.675f, 0.069f, 0.091f, 0.013f), (0.71f, 0.075f, 0.095f, 0.008f), (0.745f, 0.0785f, 0.098f, 0.003f), (0.775f, 0.078f, 0.098f, -0.001f), (0.80f, 0.074f, 0.093f, -0.003f), (0.822f, 0.064f, 0.081f, -0.005f), (0.838f, 0.049f, 0.062f, -0.006f), (0.848f, 0.030f, 0.039f, -0.007f), (0.853f, 0.012f, 0.016f, -0.007f)
            };
            float C(float a, float b, float c, float d, float t) => 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
            var rings = new List<(float, float, float, float)> { (0.004f, 0.001f, 0.001f, 0f), (0f, 0.138f, 0.088f, 0f) };
            for (var i = 0; i < key.Length - 1; i++) { var a = key[Mathf.Max(0, i - 1)]; var b = key[i]; var c = key[i + 1]; var d = key[Mathf.Min(key.Length - 1, i + 2)]; var n = b.y > 0.6f ? 5 : 3; for (var j = 0; j < n; j++) { var t = j / (float)n; rings.Add((C(a.y, b.y, c.y, d.y, t), C(a.x, b.x, c.x, d.x, t), C(a.z, b.z, c.z, d.z, t), C(a.f, b.f, c.f, d.f, t))); } }
            rings.Add((0.853f, 0.012f, 0.016f, -0.007f)); rings.Add((0.854f, 0.0005f, 0.0005f, -0.007f));
            const int sides = 72; var body = Loft(rings.ToArray(), sides, 2.3f); var v = body.vertices; float G(float x, float w) => Mathf.Exp(-x * x / (w * w)); float Two(float x, float at, float w) => G(x - at, w) + G(x + at, w);
            for (var i = 0; i < v.Length; i++)
            {
                var p = v[i]; var front = Mathf.Clamp01(p.z / 0.04f); var out3 = new Vector3(p.x, 0, p.z).normalized; float f = 0;
                f += 0.024f * G(p.x, 0.0105f) * G(p.y - 0.700f, 0.013f) + 0.015f * G(p.x, 0.009f) * G(p.y - 0.722f, 0.018f);                                                 // nose
                f += 0.009f * Two(p.x, 0.026f, 0.022f) * G(p.y - 0.755f, 0.008f) - 0.014f * Two(p.x, 0.030f, 0.014f) * G(p.y - 0.735f, 0.010f);                         // brow, eye hollows
                f += 0.007f * Two(p.x, 0.045f, 0.016f) * G(p.y - 0.705f, 0.013f) + 0.007f * G(p.x, 0.021f) * (G(p.y - 0.6745f, 0.0045f) + G(p.y - 0.664f, 0.005f)) - 0.004f * G(p.x, 0.024f) * G(p.y - 0.6693f, 0.0022f) + 0.009f * G(p.x, 0.018f) * G(p.y - 0.642f, 0.011f); // cheeks, lips, chin
                f += 0.018f * Two(p.x, 0.088f, 0.062f) * G(p.y - 0.385f, 0.052f) - 0.009f * G(p.x, 0.018f) * G(p.y - 0.36f, 0.11f) - 0.004f * G(p.x, 0.012f) * G(p.y - 0.16f, 0.1f); // chest, breastbone, midline
                p += new Vector3(0, 0, f * front); if (p.z < 0) p.z += 0.014f * G(p.x, 0.028f) * G(p.y - 0.28f, 0.2f);
                if (p.y > 0.6f) p += out3 * (0.011f * G(p.z + 0.004f, 0.013f) * G(p.y - 0.722f, 0.021f) * (Mathf.Abs(p.x) > 0.05f ? 1 : 0));                                 // ears
                v[i] = p;
            }
            body.vertices = v; body.RecalculateNormals(); var nn = body.normals; for (var j = 0; j < nn.Length / (sides + 1); j++) { var a = j * (sides + 1); var x = (nn[a] + nn[a + sides]).normalized; nn[a] = nn[a + sides] = x; } body.normals = nn; return body;
        });
    }
}
