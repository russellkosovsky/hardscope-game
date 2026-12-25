using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Hardscope.EditorTools.HighlineLayout;
using Random = System.Random;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// The city under and around the towers: streets on a grid, some two thousand buildings in a handful of meshes, plant on the roofs we look down on, traffic, lamps, birds, a helicopter.
    /// Shaders/City.shader draws windows, roofs and asphalt from the numbers in the vertices; Moving and Lights place everything that moves by the clock. Nothing here costs the main thread anything.
    /// </summary>
    public static partial class BuildHighline
    {
        const float BlockX = 88, BlockZ = 108, StreetZ = -54;
        const int Bands = 0, Flats = 1, Fins = 2, Brick = 3, Crown = 8, RoofTop = 4, Thing = 5, Glowing = 6, Fan = 7, Asphalt = 12;
        const int Zinc = 0, White = 1, Dark = 2, Rust = 3, Sage = 4, Stone = 5, Wood = 6, Leaves = 7;

        sealed class CityMesh
        {
            readonly List<Vector3> _v = new(), _n = new(); readonly List<Vector4> _m = new(), _slot = new(), _who = new(); readonly List<Color32> _c = new(); readonly List<int> _t = new(); public int Seed; public Vector4 Slot, Who; public float Kind; public bool Moves;
            public static Color32 Is(int kind, int seed, float b, float tone) => new((byte)kind, (byte)seed, (byte)Mathf.RoundToInt(b * 255), (byte)Mathf.RoundToInt(tone * 255));
            public Color32 Paint(int colour, bool louvres = false) => Is(Thing, Seed, louvres ? 1 : 0, (colour + 0.5f) / 8);
            /// <summary>Corners lower left, upper left, upper right, lower right as seen from outside; u and w are the metres at the first and the third.</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector2 u, Vector2 w, Vector2 whole, Color32 k)
            {
                var i = _v.Count; _v.Add(a); _v.Add(b); _v.Add(c); _v.Add(d); foreach (var m in new[] { u, new Vector2(u.x, w.y), w, new Vector2(w.x, u.y) }) { _n.Add(n); _c.Add(k); _m.Add(new Vector4(m.x, m.y, whole.x, Moves ? Kind : whole.y)); if (Moves) { _slot.Add(Slot); _who.Add(Who); } }
                _t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            static readonly (Vector2 a, Vector2 b, Vector3 n)[] Faces = { (new(1, -1), new(-1, -1), Vector3.back), (new(-1, -1), new(-1, 1), Vector3.left), (new(-1, 1), new(1, 1), Vector3.forward), (new(1, 1), new(1, -1), Vector3.right) };
            /// <summary>Four walls on a foot, tapering to 'top' of the width; foot = how much building there already is below.</summary>
            void Walls(Vector3 at, Vector3 s, Quaternion q, Color32 k, float foot = 0, float top = 1, float run = 0) { foreach (var (a, b, n) in Faces) { Vector3 P(Vector2 c, float y, float t) => at + q * new Vector3(c.x * s.x / 2 * t, y, c.y * s.z / 2 * t); var l = Mathf.Abs(n.x) > 0 ? s.z : s.x; Quad(P(b, 0, 1), P(b, s.y, top), P(a, s.y, top), P(a, 0, 1), q * n, new Vector2(run, foot), new Vector2(run + l, foot + s.y), new Vector2(l, foot + s.y), k); } }
            void Lid(Vector3 at, Vector3 s, Quaternion q, Color32 k, float t = 1) { float x = s.x / 2 * t, z = s.z / 2 * t; Quad(at + q * new Vector3(-x, s.y, -z), at + q * new Vector3(-x, s.y, z), at + q * new Vector3(x, s.y, z), at + q * new Vector3(x, s.y, -z), q * Vector3.up, Vector2.zero, new Vector2(s.x, s.z), new Vector2(s.x, s.z), k); }
            public void Tower(Vector3 at, float w, float d, float h, int kind, float share, float tone, float roof, float foot = 0, bool pad = false) { var s = new Vector3(w, h, d); Walls(at, s, Quaternion.identity, Is(kind, Seed, share, tone), foot); Lid(at, s, Quaternion.identity, Is(RoofTop, Seed, pad ? 1 : 0, roof)); }
            public void Block(Vector3 at, float x, float y, float z, Quaternion q, Color32 k, float taper = 1, Color32? lid = null) { var s = new Vector3(x, y, z); Walls(at, s, q, k, 0, taper); Lid(at, s, q, lid ?? k, taper); }
            public void Drum(Vector3 at, float r, float h, float cone, Color32 k, int sides = 12, float top = 1)
            {
                for (var i = 0; i < sides; i++) { float a = i * Mathf.PI * 2 / sides, b = (i + 1) * Mathf.PI * 2 / sides, m = (a + b) / 2; Vector3 D(float t) => new(Mathf.Cos(t), 0, Mathf.Sin(t)); var up = Vector3.up * h; Quad(at + D(a) * r, at + D(a) * (r * top) + up, at + D(b) * (r * top) + up, at + D(b) * r, (D(m) + Vector3.up * ((1 - top) * r / h)).normalized, new Vector2(a * r, 0), new Vector2(b * r, h), Vector2.one, k); var tip = at + up + Vector3.up * cone; var n = (D(m) * cone + Vector3.up * r).normalized; Quad(at + D(a) * (r * top) + up, tip, tip, at + D(b) * (r * top) + up, n, new Vector2(a * r, 0), new Vector2(b * r, r), Vector2.one, k); }
            }
            public void Disc(Vector3 at, float r, int seed) { var k = Is(Fan, seed, 0, 0); Quad(at + new Vector3(-r, 0, -r), at + new Vector3(-r, 0, r), at + new Vector3(r, 0, r), at + new Vector3(r, 0, -r), Vector3.up, -Vector2.one, Vector2.one, Vector2.one, k); }
            public Mesh Done(Bounds? all = null) { var m = new Mesh { indexFormat = IndexFormat.UInt32 }; m.SetVertices(_v); m.SetNormals(_n); m.SetUVs(0, _m); if (Moves) { m.SetUVs(2, _slot); m.SetUVs(3, _who); } m.SetColors(_c); m.SetTriangles(_t, 0); m.RecalculateBounds(); if (all is { } b) m.bounds = b; return m; }
            public int Triangles => _t.Count / 3;
        }
        /// <summary>Every small light: a square that the shader turns to the camera. See Lights.shader for the modes.</summary>
        sealed class LampMesh
        {
            readonly List<Vector3> _p = new(); readonly List<Vector4> _k = new(), _c = new(), _slot = new(), _who = new(); readonly List<int> _t = new(); public int Count => _p.Count / 4;
            public void Add(Vector3 at, float r, int mode, Color c, float own = 0, Vector4 slot = default, Vector4 who = default) { var i = _p.Count; foreach (var (x, y) in new[] { (-1, -1), (-1, 1), (1, 1), (1, -1) }) { _p.Add(at); _k.Add(new Vector4(x, y, r, mode)); _c.Add(new Vector4(c.r, c.g, c.b, own)); _slot.Add(slot); _who.Add(who); } _t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); }
            public Mesh Done(Bounds all) { var m = new Mesh { indexFormat = IndexFormat.UInt32 }; m.SetVertices(_p); m.SetUVs(0, _k); m.SetUVs(2, _c); m.SetUVs(3, _slot); m.SetUVs(4, _who); m.SetTriangles(_t, 0); m.bounds = all; return m; }
        }

        static void Far(string name, Mesh mesh, Material m, bool still)
        {
            var g = k.Raw(name, mesh, new[] { m }); var r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            GameObjectUtility.SetStaticEditorFlags(g, still ? StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic : 0);
        }
        static readonly Color Sodium = new(1f, 0.58f, 0.24f), Warn = new(1f, 0.03f, 0.015f), HeadLamp = new(1f, 0.92f, 0.76f);

        static void City()
        {
            k.Group("City"); var r = new Random(2026); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); var q = new Random(7); float Q(float a, float b) => a + (float)q.NextDouble() * (b - a); var lamps = new LampMesh(); var steam = new List<Vector3>(); var stone = HighlineAssets.Far("City", "City");
            var ground = new CityMesh(); const float edge = 1700; for (var i = -4; i < 4; i++) for (var j = -4; j < 4; j++) { float x0 = i * edge / 4, z0 = j * edge / 4, x1 = x0 + edge / 4, z1 = z0 + edge / 4; ground.Quad(V(x0, CityY, z0), V(x0, CityY, z1), V(x1, CityY, z1), V(x1, CityY, z0), Vector3.up, Vector2.zero, Vector2.one, Vector2.one, CityMesh.Is(Asphalt, 0, 0, 0)); } Far("Streets", ground.Done(), stone, true);
            var parts = new Dictionary<(bool, bool, bool), CityMesh>(); var plant = 0;
            for (var i = -18; i < 18; i++) for (var j = -15; j <= 15; j++)
                {
                    var cx = (i + 0.5f) * BlockX; var cz = j * BlockZ; var dist = Mathf.Sqrt(cx * cx + cz * cz); if (dist > 1580 || j == 0 && i is -1 or 0) continue; var key = (cx > 0, cz > 0, dist > 520); if (!parts.TryGetValue(key, out var part)) parts[key] = part = new CityMesh();
                    if (r.NextDouble() < 0.05) { if (dist < 700) for (var n = 0; n < 60; n++) { var s = Q(1.9f, 3.6f); part.Seed = q.Next(256); part.Drum(V(cx + Q(-29, 29), CityY + 0.6f, cz + Q(-39, 39)), s, s * 0.9f, s * 0.7f, part.Paint(Leaves), 7, 0.72f); } continue; } // a park now and then
                    var core = Mathf.Exp(-Mathf.Pow((dist - 330) / 330, 2)); int nx = r.Next(1, 3), nz = r.Next(1, 4); float w = (BlockX - 21) / nx, d = (BlockZ - 21) / nz;
                    for (var a = 0; a < nx; a++) for (var b = 0; b < nz; b++)
                        {
                            var tall = r.NextDouble() < 0.10 + 0.22 * core && dist > 130; var h = tall ? R(95, 150) + R(0, 105) * core : R(14, 42) + R(0, 34) * core; if (dist < 130) h = Mathf.Min(h, 84); var skin = tall || r.NextDouble() < 0.3 ? 0 : r.Next(1, 3); if (tall && r.NextDouble() < 0.3) skin = 1; if (skin < 2 && r.NextDouble() < 0.45) skin += 4; h = Mathf.Round(h / 3.6f) * 3.6f;
                            var p = V(cx + (a - (nx - 1) / 2f) * w, CityY, cz + (b - (nz - 1) / 2f) * d); float bw = w - R(1, tall ? 16 : 7), bd = d - R(1, tall ? 12 : 7); if (tall) { bw = Mathf.Min(bw, R(26, 44)); bd = Mathf.Min(bd, R(24, 40)); } r.Next(16); r.Next(16);
                            // what it is made of: offices in bands or behind fins, flats, old brick; a tone and a share of lit windows of its own
                            var kind = skin switch { 0 => tall && q.NextDouble() < 0.5 ? Fins : Bands, 4 => q.NextDouble() < 0.6 ? Fins : Bands, 2 => Brick, _ => Flats }; var share = kind switch { Bands => Q(0.18f, 0.52f), Fins => Q(0.14f, 0.42f), Flats => Q(0.16f, 0.36f), _ => Q(0.12f, 0.28f) }; float tone = Q(0, 1), roof = Q(0, 1); part.Seed = q.Next(256); var near = p.x * p.x + p.z * p.z < 270 * 270; if (tall && q.NextDouble() < 0.16) kind += Crown; var pad = Mathf.Abs(p.x + 60.8f) < 1 && Mathf.Abs(p.z - BlockZ) < 1; // one helipad, on the long roof in the north-west
                            if (tall && h > 130 && r.NextDouble() < 0.6) { var low = Mathf.Round(h * R(0.55f, 0.8f) / 3.6f) * 3.6f; part.Tower(p, bw, bd, low, kind & 3, share, tone, roof); bw *= 0.72f; bd *= 0.74f; part.Tower(p + Vector3.up * low, bw, bd, h - low, kind, share, tone, roof, low); } else part.Tower(p, bw, bd, h, kind, share, tone, roof, 0, pad);
                            for (var n = 0; n < (dist < 520 ? 3 : 1); n++) { var at = p + V(R(-0.3f, 0.3f) * bw, h, R(-0.3f, 0.3f) * bd); float x = R(3, 9), z = R(3, 8), y = R(1.5f, 4.5f); if (!near) part.Block(at, x, y, z, Quaternion.identity, part.Paint(n == 0 ? Stone : q.Next(6), n == 0)); }
                            var before = part.Triangles; if (dist < 520) Parapet(part, p + Vector3.up * h, bw, bd, tone); if (near) RoofPlant(part, p + Vector3.up * h, bw, bd, kind & 3, pad, q, lamps, steam); plant += part.Triangles - before;
                            if (tall && h + CityY > -4) { var mast = r.NextDouble() < 0.4 ? R(8, 26) : 4.6f; if (mast > 5) part.Block(p + Vector3.up * h, 0.9f, mast, 0.9f, Quaternion.identity, part.Paint(Zinc), 0.4f); foreach (var c in mast > 5 ? new[] { Vector3.zero } : new[] { V(bw / 2, 0, bd / 2), V(-bw / 2, 0, -bd / 2) }) lamps.Add(p + c + Vector3.up * (h + (mast > 5 ? mast + 0.3f : 1.3f)), 0.45f, 1, Warn * 1.3f, Q(0, 1)); }
                        }
                }
            // our own two towers below the working floors: glazed, hardly anybody has moved in
            var body = new CityMesh { Seed = 20 }; foreach (var s in Sides) body.Tower(V(s * 23.8f, CityY, 0), 20.8f, 31.4f, -CityY + Down - Slab, Bands, 0.40f, s < 0 ? 0.55f : 0.7f, 0.2f); Far("Bodies", body.Done(), stone, true);
            foreach (var (key, part) in parts) Far($"City_{(key.Item1 ? "E" : "W")}{(key.Item2 ? "N" : "S")}{(key.Item3 ? "_Far" : "")}", part.Done(), stone, true);
            var total = parts.Values.Sum(p => p.Triangles); var all = new Bounds(V(0, -40, 0), V(2400, 400, 1800)); var moving = new CityMesh { Moves = true }; Traffic(moving, lamps); Flyers(moving, lamps, q); Far("Traffic", moving.Done(all), HighlineAssets.Far("Moving", "Moving"), false);
            foreach (var at in steam.OrderBy(p => Mathf.Abs(p.y + 70) + new Vector2(p.x, p.z).magnitude).Take(3)) for (var n = 0; n < 11; n++) lamps.Add(at, 1, 6, new Color(0.62f, 0.68f, 0.80f), n / 11f);
            // other sites: a crane or two on the skyline, each with its warning lights; ours burns above the middle of the map
            foreach (var (x, z, y, yaw, sc) in new[] { (214f, 236f, -20f, 40f, 1f), (-300f, 170f, 4f, 200f, 1.1f), (-176f, -250f, -36f, 100f, 1f), (330f, -140f, 10f, 310f, 1.1f) }) { var at = V(x, y - 30, z); foreach (var t in k.Prop("FarCrane", at, yaw, sc).GetComponentsInChildren<MeshRenderer>()) t.shadowCastingMode = ShadowCastingMode.Off; foreach (var l in new[] { V(50, 59.7f, 0), V(-0.6f, 67.2f, 0), V(-15.6f, 59, 0) }) lamps.Add(at + Yaw(yaw) * l * sc, 0.3f, 1, Warn * 1.6f, 0.1f); }
            foreach (var p in new[] { V(-40.6f, 37.75f, 21.6f), V(0.53f, 45.15f, -0.28f), V(13.8f, 37f, -7.3f) }) lamps.Add(p, 0.17f, 1, Warn * 2.4f, 0); foreach (var y in new[] { 14.2f, 24.2f }) foreach (var s in Sides) lamps.Add(V(s * 0.95f, y, -s * 0.95f), 0.09f, 1, Warn * 2, 0);
            Far("Lamps", lamps.Done(all), HighlineAssets.Far("Lights", "Lights"), false); Debug.Log($"[HS] city: {total / 1000}k triangles, {plant / 1000}k of them on roofs, {moving.Triangles / 1000}k in cars and birds, {lamps.Count} lamps, {steam.Count} cooling towers");
        }

        static void Parapet(CityMesh m, Vector3 p, float w, float d, float tone) { var c = m.Paint(tone > 0.5f ? Stone : Dark); foreach (var s in Sides) { m.Block(p + V(0, 0, s * (d / 2 - 0.16f)), w, 1f, 0.32f, Quaternion.identity, c); m.Block(p + V(s * (w / 2 - 0.16f), 0, 0), 0.32f, 1f, d - 0.64f, Quaternion.identity, c); } }

        /// <summary>What a house carries on its head. The roof is cut into strips across its long side, every strip gets one thing: lift house, air handlers, tanks, cooling towers, skylights, ducts, stairs with a mast.</summary>
        static void RoofPlant(CityMesh m, Vector3 p, float w, float d, int kind, bool pad, Random q, LampMesh lamps, List<Vector3> steam)
        {
            float Q(float a, float b) => a + (float)q.NextDouble() * (b - a); var turn = d > w; float len = Mathf.Max(w, d) - 3, wid = Mathf.Min(w, d) - 3; var rot = turn ? Yaw(90) : Quaternion.identity; Vector3 At(float a, float b, float y = 0) => p + (turn ? V(b, y, a) : V(a, y, b)); var n = Mathf.Max(1, Mathf.FloorToInt(len / 8.4f)); var step = len / n; var first = q.Next(7);
            void B(float a, float b, float y, float x, float h, float z, int c, bool lines = false) => m.Block(At(a, b, y), x, h, z, rot, m.Paint(c, lines));
            for (var i = 0; i < n; i++)
            {
                var a = -len / 2 + (i + 0.5f) * step; if (pad && Mathf.Abs(a) < 11) continue; var side = q.Next(2) * 2 - 1; var c = q.Next(3);
                switch ((first + i * 3 + q.Next(2)) % 7)
                {
                    case 0: var deep = Mathf.Min(wid - 2, Q(5, 9)); var high = Q(2.9f, 4.4f); B(a, 0, 0, 6.2f, high, deep, c == 1 ? White : Stone, true); B(a, 0, high, 6.6f, 0.18f, deep + 0.4f, Dark); B(a - 1.5f, side * deep * 0.2f, high + 0.18f, 1.8f, 1.1f, 1.8f, Zinc, true); m.Disc(At(a - 1.5f, side * deep * 0.2f, high + 1.3f), 0.8f, q.Next(256)); B(a + 3.12f, 0, 0, 0.08f, 2.1f, 1, Sage); lamps.Add(At(a + 3.3f, 0, 2.5f), 0.12f, 0, Sodium * 1.4f); B(a, side * (deep / 2 + 1.6f), 0.35f, 5.4f, 0.8f, 0.9f, Zinc); break;
                    case 1: for (var x = -1; x <= 1; x++) for (var z = 0; z < Mathf.Clamp(Mathf.FloorToInt(wid / 5), 1, 4); z++) { var b = -wid / 2 + 2.4f + z * 3.1f; B(a + x * 2.5f, b, 0.25f, 1.9f, 1.4f, 1.9f, c == 0 ? White : Zinc, true); m.Disc(At(a + x * 2.5f, b, 1.67f), 0.78f, q.Next(256)); } B(a, wid / 2 - 1.6f, 0.4f, step - 1, 0.6f, 0.9f, Zinc); break;
                    case 2:
                        if (kind == Brick) { var t = At(a, side * wid * 0.2f); foreach (var x in Sides) foreach (var z in Sides) m.Block(t + V(x * 1.3f, 0, z * 1.3f), 0.2f, 2.8f, 0.2f, Quaternion.identity, m.Paint(Rust)); m.Block(t + Vector3.up * 2.7f, 3.3f, 0.2f, 3.3f, Quaternion.identity, m.Paint(Dark)); m.Drum(t + Vector3.up * 2.9f, 1.75f, 3.3f, 1.3f, m.Paint(Wood), 14, 0.96f); }
                        else foreach (var z in Sides) { m.Drum(At(a, z * 2.1f, 0.3f), 1.6f, 2.6f, 0.35f, m.Paint(c == 2 ? Sage : White), 14); B(a + 1.9f, z * 2.1f, 0, 0.3f, 2.2f, 0.3f, Zinc); } B(a - 2.6f, 0, 0.2f, 0.35f, 0.35f, wid - 1, Rust); break;
                    case 3: foreach (var x in Sides) { B(a + x * 1.95f, side * 1.5f, 0.6f, 3.5f, 3.1f, 3.9f, c == 0 ? Sage : Zinc, true); var top = At(a + x * 1.95f, side * 1.5f, 3.75f); m.Drum(top - Vector3.up * 0.06f, 1.45f, 0.5f, 0, m.Paint(Dark), 14); m.Disc(top + Vector3.up * 0.47f, 1.35f, 200); if (x > 0) steam.Add(top + Vector3.up); } B(a, side * 1.5f, 0, 7.4f, 0.6f, 3.2f, Dark); B(a, -side * wid * 0.3f, 0.3f, 6, 0.5f, 0.5f, Rust); break;
                    case 4: for (var z = 0; z < Mathf.Max(1, Mathf.FloorToInt((wid - 3) / 3.4f)); z++) m.Block(At(a, -wid / 2 + 3 + z * 3.4f), 4.6f, 0.75f, 1.9f, rot, m.Paint(Dark), 0.72f, z % 3 == 1 ? m.Paint(Dark) : CityMesh.Is(Glowing, m.Seed, 0, 0)); break;
                    case 5: B(a, side * wid * 0.22f, 0.5f, step, 1.1f, 1.3f, Zinc); B(a - 1, -side * wid * 0.05f, 0.5f, 1.1f, 1.1f, wid * 0.42f, Zinc); B(a + 2, -side * wid * 0.3f, 0, 2.6f, 2.2f, 2.6f, White, true); m.Disc(At(a + 2, -side * wid * 0.3f, 2.22f), 1.05f, 220); m.Drum(At(a - 2.6f, -side * wid * 0.34f), 0.35f, 2.6f, 0.2f, m.Paint(Dark), 8); break;
                    default: B(a, side * wid * 0.25f, 0, 3, 2.8f, 4.4f, Stone); B(a, side * wid * 0.25f, 2.8f, 3.4f, 0.15f, 4.8f, Dark); lamps.Add(At(a + 1.7f, side * wid * 0.25f, 2.3f), 0.12f, 0, Sodium * 1.4f); B(a - 0.9f, side * wid * 0.25f, 2.9f, 0.14f, 6.5f, 0.14f, White); B(a + 1.5f, -side * wid * 0.25f, 0, 1.6f, 0.9f, 1.6f, Dark); break;
                }
                if (i > 0) B(a - step / 2, wid / 2 - 0.4f, 0.12f, step, 0.22f, 0.22f, q.Next(2) == 0 ? Rust : Zinc);
            }
        }

        /// <summary>Cars queue at every crossing in both directions, two lanes each, driving on the right. The shader lets them go when the light turns.</summary>
        static void Traffic(CityMesh m, LampMesh lamps)
        {
            void Queue(int heading, float line, float cross, int number, int street)
            {
                var ew = heading % 2 == 1; float sign = heading < 2 ? 1 : -1, right = heading is 0 or 3 ? 1 : -1; for (var lane = 0; lane < 2; lane++) for (var n = 0; n < 6; n++)
                    {
                        float across = line + right * (1.9f + lane * 3.2f), along = cross - sign * (14.9f + n * 6.6f); var slot = ew ? new Vector4(along, across, heading, n) : new Vector4(across, along, heading, n); var who = new Vector4(number, street * 8 + lane + heading * 2, 0, 0); m.Slot = slot; m.Who = who; m.Kind = 0;
                        if (slot.x * slot.x + slot.y * slot.y < 280 * 280) { var paint = new Color32(255, 255, 255, 255); var glass = new Color32(5, 6, 7, 0); m.Block(V(0, 0.26f, 0), 1.82f, 0.62f, 4.45f, Quaternion.identity, paint, 0.95f); m.Block(V(0, 0.88f, -0.25f), 1.66f, 0.52f, 2.7f, Quaternion.identity, glass, 0.78f, paint); }
                        foreach (var s in Sides) { lamps.Add(V(s * 0.66f, 0.68f, 2.3f), 0.13f, 3, HeadLamp * 1.5f, 0, slot, who); lamps.Add(V(s * 0.70f, 0.80f, -2.3f), 0.12f, 3, Warn * 1.5f, 1, slot, who); } lamps.Add(V(0, 0.09f, 7.4f), 2.5f, 4, HeadLamp, 0, slot, who);
                    }
            }
            for (var i = -5; i <= 5; i++) for (var j = -7; j <= 7; j++)
                {
                    float x = i * BlockX, z = StreetZ + j * BlockZ, far = Mathf.Sqrt(x * x + z * z); if (far < (i == 0 ? 760 : 470)) { Queue(0, x, z, j, i + 20); Queue(2, x, z, -j, i + 20); } if (far < 470) { Queue(1, z, x, i, j + 60); Queue(3, z, x, -i, j + 60); }
                    if (far < 620) foreach (var s in Sides) { lamps.Add(V(x + s * 7.9f, CityY + 5.6f, z + s * 8.6f), 0.16f, 2, Color.white, 0); lamps.Add(V(x + s * 8.6f, CityY + 5.6f, z - s * 7.9f), 0.16f, 2, Color.white, 1); }
                }
            for (var i = -7; i <= 7; i++) for (var n = -22; n < 26; n++) { var z = StreetZ + (n + 0.5f) * BlockZ / 4; if (i * i * 7744 + z * z < 640 * 640) foreach (var s in Sides) lamps.Add(V(i * BlockX + s * 8.2f, CityY + 8, z), 0.24f, 0, Sodium); }
            for (var j = -6; j <= 7; j++) for (var n = -28; n < 28; n++) { float z = StreetZ + j * BlockZ, x = (n + 0.5f) * BlockX / 4; if (x * x + z * z < 640 * 640) foreach (var s in Sides) lamps.Add(V(x, CityY + 8, z + s * 8.2f), 0.24f, 0, Sodium); }
        }

        static void Flyers(CityMesh m, LampMesh lamps, Random q)
        {
            float Q(float a, float b) => a + (float)q.NextDouble() * (b - a); var feather = new Color32(8, 8, 10, 0); m.Kind = 1; m.Who = default;
            for (var n = 0; n < 22; n++) { m.Slot = new Vector4(Q(-9, 9), Q(-3.5f, 3.5f), Q(-8, 8), n); m.Quad(V(-0.04f, 0, -0.02f), V(0, 0, 0.19f), V(0.04f, 0, -0.02f), V(0, 0, -0.24f), Vector3.up, Vector2.zero, Vector2.one, Vector2.one, feather); foreach (var s in Sides) m.Quad(V(s * 0.02f, 0, 0.08f), V(s * 0.46f, 0, -0.02f), V(s * 0.40f, 0, -0.10f), V(s * 0.02f, 0, -0.07f), Vector3.up, Vector2.zero, Vector2.one, Vector2.one, feather); }
            var hull = new Color32(26, 32, 44, 0); var belly = new Color32(120, 122, 124, 0); m.Slot = default; m.Kind = 2; var id = Quaternion.identity; m.Block(V(0, -0.9f, 0.4f), 1.7f, 0.9f, 4.4f, id, belly, 0.98f); m.Block(V(0, 0, 0.1f), 1.66f, 0.85f, 4.0f, id, hull, 0.72f); m.Block(V(0, 0.85f, -0.4f), 0.8f, 0.5f, 2.2f, id, hull, 0.7f); m.Block(V(0, -0.1f, -4.3f), 0.42f, 0.5f, 5.2f, id, hull); m.Block(V(0, 0.1f, -6.7f), 0.1f, 1.7f, 0.9f, id, hull, 0.7f); foreach (var s in Sides) m.Block(V(s * 0.95f, -1.6f, 0.4f), 0.09f, 0.09f, 3.6f, id, hull); m.Kind = 3; m.Block(V(0, 1.45f, 0), 0.32f, 0.05f, 11, id, hull); m.Block(V(0, 1.45f, 0), 11, 0.05f, 0.32f, id, hull);
            lamps.Add(V(0, -0.9f, 2.7f), 0.30f, 5, HeadLamp * 3, 0); lamps.Add(V(0, -1.1f, -0.6f), 0.26f, 5, Warn * 4, 1); lamps.Add(V(0, 1.2f, -7.1f), 0.26f, 5, Color.white * 5, 2);
        }
    }
}
