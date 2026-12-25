using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using static Hardscope.EditorTools.OutpostGround;
using Random = System.Random;

namespace Hardscope.EditorTools
{
    /// <summary>The valley outside the walls: eroded hills from Tools/maps/outpost/hills.py, the road out, boulders and scrub, a power line and a small village in the haze. Nothing out here is walkable.</summary>
    public static partial class BuildOutpost
    {
        const int HillN = 385; const float HillSize = 1200; static float[] _hill;
        static float Hill(float x, float z)
        {
            float u = Mathf.Clamp((x / HillSize + 0.5f) * (HillN - 1), 0, HillN - 1.001f), v = Mathf.Clamp((z / HillSize + 0.5f) * (HillN - 1), 0, HillN - 1.001f); int i = (int)u, j = (int)v; float a = u - i, b = v - j; float H(int p, int q) => _hill[q * HillN + p]; var h = Mathf.Lerp(Mathf.Lerp(H(i, j), H(i + 1, j), a), Mathf.Lerp(H(i, j + 1), H(i + 1, j + 1), a), b);
            var r = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)); var near = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(36, 60, r)); var rough = (Mathf.PerlinNoise(x / 23 + 70, z / 23 + 40) - 0.45f) * 1.6f + (Mathf.PerlinNoise(x / 7 + 10, z / 7 + 90) - 0.5f) * 0.35f; return h + Mathf.Lerp(rough, Bank(Mathf.Clamp(x, -Half, Half), Mathf.Clamp(z, -Half, Half)) - 0.12f, near);
        }
        /// <summary>Height of the valley as it is drawn. Its triangles are 3 m wide, so a thing that stands on the hill function instead of on them floats.</summary>
        static float Plain(float x, float z)
        {
            const float step = HillSize / 384; float u = (x + HillSize / 2) / step, v = (z + HillSize / 2) / step; int i = Mathf.Clamp((int)u, 0, 383), j = Mathf.Clamp((int)v, 0, 383); u -= i; v -= j; float H(int p, int q) => Hill(p * step - HillSize / 2, q * step - HillSize / 2);
            float a = H(i, j), e = H(i + 1, j + 1); if (v >= u) { var d = H(i, j + 1); return a + v * (d - a) + u * (e - d); } var b = H(i + 1, j); return a + u * (b - a) + v * (e - b);
        }
        static Vector3 Far(float x, float z, float lift = 0) => new(x, Plain(x, z) + lift, z);
        static Color Tone(float x, float z, float up)
        {
            var track = z < -30 ? 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2, 5, Mathf.Abs(x - RoadOut(z)))) : 0; var rock = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.93f, 0.74f, up + 0.10f * (Mathf.PerlinNoise(x / 19, z / 19) - 0.5f))); return new Color(track, Mathf.Clamp01(Mathf.PerlinNoise(x / 31 + 9, z / 31) * 1.6f - 0.5f), rock, 1 - rock);
        }

        static readonly (List<Vector3> v, List<Color> c, List<int> t)[] _skirts = new (List<Vector3>, List<Color>, List<int>)[8];
        /// <summary>Sand blown up around whatever stands out there. rim = its foot line, all the way round, with the way out of it. One mesh for each eighth of the valley.</summary>
        static void Skirt(List<(Vector2 p, Vector2 n)> rim, float high, float wide)
        {
            const int rows = 5; var (v, c, t) = _skirts[Mathf.FloorToInt((Mathf.Atan2(rim[0].p.x, rim[0].p.y) / (2 * Mathf.PI) + 1) * 8) % 8]; var o = v.Count; var n = rim.Count;
            foreach (var (p, away) in rim)
            {
                var wind = 0.7f - 0.5f * Vector2.Dot(away, new Vector2(-0.84f, 0.54f)); var rough = Mathf.PerlinNoise(p.x / 2.3f + 40, p.y / 2.3f + 60); var w = wide * (0.5f + 0.9f * rough) * wind + 0.3f; var h = high * (0.35f + 1.2f * rough) * wind;
                for (var j = 0; j < rows; j++) { var u = j / (rows - 1f); var q = p + away * Mathf.Lerp(-0.25f, w, u); v.Add(Far(q.x, q.y, h * Mathf.Pow(1 - u, 1.6f) - 0.07f * u)); c.Add(Color.Lerp(new Color(0, 0.1f, 0, 1), Tone(q.x, q.y, 1), u)); }
            }
            for (var i = 0; i < n; i++) for (var j = 0; j < rows - 1; j++) { int a = o + i * rows + j, b = o + (i + 1) % n * rows + j; t.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 }); }
        }
        /// <summary>Beds a boulder: leans it like the slope under it, sinks it until its whole foot line is in the ground (at most to 40 % of its height), and blows sand around it.</summary>
        static void Bed(GameObject g, float x, float z, float turn)
        {
            var size = g.GetComponentsInChildren<MeshRenderer>()[0].bounds.extents; var e = Mathf.Max(0.5f, Mathf.Min(size.x, size.z)); var slope = new Vector3(Plain(x - e, z) - Plain(x + e, z), 2 * e, Plain(x, z - e) - Plain(x, z + e)); g.transform.SetPositionAndRotation(Far(x, z), Quaternion.FromToRotation(Vector3.up, slope) * Yaw(turn));
            const int parts = 20; var f = g.GetComponentsInChildren<MeshFilter>()[0]; var at = f.sharedMesh.vertices.Select(p => f.transform.TransformPoint(p)).Select(p => (p, up: p.y - Plain(p.x, p.z), r: new Vector2(p.x - x, p.z - z))).ToArray(); var by = at.GroupBy(q => Mathf.FloorToInt((Mathf.Atan2(q.r.x, q.r.y) / (2 * Mathf.PI) + 1) * parts) % parts).ToArray();
            var sink = 0f; foreach (var s in by) { var far = s.Max(q => q.r.magnitude); sink = Mathf.Max(sink, s.Where(q => q.r.magnitude > 0.7f * far).Min(q => q.up)); } var tall = at.Max(q => q.up); sink = Mathf.Min(sink + 0.08f * tall, 0.4f * tall); g.transform.position += Vector3.down * sink;
            var rim = by.OrderBy(s => s.Key).Select(s => s.Where(q => Mathf.Abs(q.up - sink) < 0.15f * tall).Select(q => q.r).DefaultIfEmpty(Vector2.zero).OrderByDescending(q => q.magnitude).First()).Where(q => q != Vector2.zero).Select(q => (new Vector2(x, z) + q, q.normalized)).ToList(); if (rim.Count > 5) Skirt(rim, 0.22f * tall, 0.7f * tall);
        }

        static float RoadOut(float z) => -9 - 0.10f * Mathf.Min(0, z + 60);

        static void Backdrop()
        {
            var raw = File.ReadAllBytes(Home + "/Backdrop/hills.bytes"); _hill = new float[HillN * HillN]; for (var i = 0; i < _hill.Length; i++) _hill[i] = Mathf.HalfToFloat((ushort)(raw[i * 2] | raw[i * 2 + 1] << 8));
            var mat = Desert("M_DesertHills", "RockDesert", new Vector4(5, 9, 6, 11), new Vector4(1.2f, 1.2f, 1.6f, 1.8f), new Color(0.86f, 0.93f, 1f), new Color(0.84f, 0.81f, 0.79f)); var road = Roads[0];
            Group("Valley"); const int chunks = 8; const float step = HillSize / 384; var lines = new List<float>(); for (var i = 0; i <= 384; i++) lines.Add(-HillSize / 2 + i * step);
            for (var cx = 0; cx < chunks; cx++) for (var cz = 0; cz < chunks; cz++)
                {
                    int x0 = cx * 48, z0 = cz * 48; const int w = 49; var v = new Vector3[w * w]; var n = new Vector3[w * w]; var uv = new Vector2[w * w]; var c = new Color[w * w]; var t = new List<int>();
                    for (var j = 0; j < w; j++) for (var i = 0; i < w; i++)
                        {
                            var q = j * w + i; float x = lines[x0 + i], z = lines[z0 + j]; v[q] = new Vector3(x, Hill(x, z), z); n[q] = new Vector3(Hill(x - 2, z) - Hill(x + 2, z), 4, Hill(x, z - 2) - Hill(x, z + 2)).normalized; uv[q] = new Vector2(x, z);
                            c[q] = Tone(x, z, n[q].y);
                        }
                    for (var j = 0; j < w - 1; j++) for (var i = 0; i < w - 1; i++) { if (Mathf.Abs(lines[x0 + i] + step / 2) < 32 && Mathf.Abs(lines[z0 + j] + step / 2) < 32) continue; int a = j * w + i, b = a + 1, d = a + w, e = d + 1; t.AddRange(new[] { a, d, e, a, e, b }); }
                    if (t.Count == 0) continue; var mesh = new Mesh { vertices = v, normals = n, uv = uv, colors = c }; mesh.SetTriangles(t, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds(); k.Raw($"Valley_{cx}{cz}", mesh, new[] { mat }, default, null, 0.02f);
                }
            for (var i = 0; i < 8; i++) _skirts[i] = (new(), new(), new());
            var r = new Random(77); float R(float a, float b) => Mathf.Lerp(a, b, (float)r.NextDouble());
            Group("ValleyRocks"); for (var i = 0; i < 230; i++) { var a = R(0, Mathf.PI * 2); var d = 40 + 150 * Mathf.Pow((float)r.NextDouble(), 1.7f); float x = Mathf.Sin(a) * d, z = Mathf.Cos(a) * d; if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < 38.5f || z < 0 && Mathf.Abs(x - RoadOut(z)) < 7) continue; var rock = r.NextDouble() < 0.42; var name = rock ? new[] { "Boulder02", "Boulder03", "Boulder04", "Boulder05", "Boulder06" }[r.Next(5)] : new[] { "ShrubDryA", "ShrubDryA", "ShrubDryB", "ShrubLeafA" }[r.Next(4)]; var turn = Quaternion.Euler(R(-6, 6), R(0, 360), R(-6, 6)); var g = k.Prop(name, Far(x, z), turn, rock ? R(0.6f, 2.6f) : R(1.1f, 2.4f), false); if (rock) Bed(g, x, z, turn.eulerAngles.y); }
            // Power line following the road out.
            Group("PowerLine"); var rubber = _mat["Rubber"]; Vector3? last = null; for (var i = 0; i < 12; i++) { var z = -40f - i * 27; var x = RoadOut(z) - 8 + (i % 3) * 0.6f; var p = Far(x, z); Model("PoleWood", p, Quaternion.Euler(R(-2, 2), R(-6, 6), R(-3, 3)), null, 0.05f); if (last is { } l) foreach (var o in new[] { -0.75f, 0.75f }) { var a = l + new Vector3(o, 7, 0); var b = p + new Vector3(o, 7, 0); k.Pipes("Line", 0.012f, rubber, false, 3, Enumerable.Range(0, 9).Select(j => { var t = j / 8f; return Vector3.Lerp(a, b, t) + Vector3.down * 4.4f * t * (1 - t); }).ToArray()); } last = p; }
            // A village of mud houses on the far side of the flats.
            Group("Village"); var mud = Dusty("MudPlaster", "MudPlaster", SurfaceType.Plaster, Color.white, 0.5f, 0.7f, -0.3f); var dark = _mat["Rubber"];
            var steep = 0f;
            void House(float x, float z, float yaw, float w, float h, float d)
            {
                // The roof is where the middle of the plot says; the walls go down to its lowest corner and half a metre into the ground; doors and windows ask the ground in front of them.
                var q = Yaw(yaw); var p = Far(x, z, -0.6f); var low = 0f; Vector2 On(float a, float b) { var o = q * new Vector3(a, 0, b); return new(x + o.x, z + o.z); } float Up(float a, float b) { var o = On(a, b); return Plain(o.x, o.y) - p.y; } for (var i = 0; i < 25; i++) low = Mathf.Min(low, Up((i % 5 / 4f - 0.5f) * w, (i / 5 / 4f - 0.5f) * d)); low -= 0.5f; steep = Mathf.Max(steep, -low);
                GameObject B(Vector3 c, Vector3 s, Material m, string name = "HousePart") => k.Box(name, p + q * c, s, m, 0.12f, q, false, null, 0.12f); B(new Vector3(0, (h + low) / 2, 0), new Vector3(w, h - low, d), mud, "House");
                foreach (var s in new[] { -1, 1 })
                {
                    B(new Vector3(0, h + 0.2f, s * (d / 2 - 0.15f)), new Vector3(w, 0.5f, 0.3f), mud); B(new Vector3(s * (w / 2 - 0.15f), h + 0.2f, 0), new Vector3(0.3f, 0.5f, d), mud);
                    B(new Vector3(s * w * 0.28f, Mathf.Clamp(Up(s * w * 0.28f, -d / 2 - 0.3f) + 1.5f, h * 0.58f, h - 0.8f), -d / 2), new Vector3(0.9f, 0.9f, 0.08f), dark); B(new Vector3(s * (w / 2), Mathf.Clamp(Up(s * (w / 2 + 0.3f), d * 0.1f) + 1.4f, h * 0.55f, h - 0.7f), d * 0.1f), new Vector3(0.08f, 0.8f, 0.8f), dark);
                }
                B(new Vector3(0, Mathf.Min(Up(0, -d / 2 - 0.3f) + 1, h - 1.2f), -d / 2), new Vector3(1.1f, 2.1f, 0.08f), dark);
                var rim = new List<(Vector2, Vector2)>(); void Side(float ax, float az, float bx, float bz) { var a = On(ax, az); var b = On(bx, bz); var u = (b - a).normalized; var away = new Vector2(-u.y, u.x); const int n = 9; for (var i = 0; i <= n; i++) rim.Add((Vector2.Lerp(a, b, i / (float)n), i == 0 ? (away - u * 0.8f).normalized : i == n ? (away + u * 0.8f).normalized : away)); }
                Side(-w / 2, d / 2, w / 2, d / 2); Side(w / 2, d / 2, w / 2, -d / 2); Side(w / 2, -d / 2, -w / 2, -d / 2); Side(-w / 2, -d / 2, -w / 2, d / 2); Skirt(rim, 0.6f, 1.7f);
            }
            foreach (var (cx, cz, n) in new[] { (104f, 62f, 11), (-96f, 88f, 7), (70f, -118f, 6) }) for (var i = 0; i < n; i++) { var a = R(0, 6.28f); var d = 6 + 24 * Mathf.Sqrt((float)r.NextDouble()); House(cx + Mathf.Sin(a) * d * 1.3f, cz + Mathf.Cos(a) * d, R(0, 90), R(6, 12), r.NextDouble() < 0.3 ? 6.2f : 3.6f, R(5, 8)); }
            Debug.Log($"[HS] village: deepest wall goes {steep:0.0} m below the middle of its plot");
            Group("ValleySand"); foreach (var (v, c, t) in _skirts) { if (t.Count == 0) continue; var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v.ToArray(), colors = c.ToArray(), uv = v.Select(p => new Vector2(p.x, p.z)).ToArray(), triangles = t.ToArray() }; m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); k.Raw("ValleySand", m, new[] { mat }).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        }
    }
}
