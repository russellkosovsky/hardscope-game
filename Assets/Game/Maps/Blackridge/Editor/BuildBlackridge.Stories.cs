using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// What people did here before they left: signs and notices (Tools/maps/blackridge/signs.py), doors that stay shut, curtains, and what the water has done to the ceilings.
    /// The thread through it: a bell nobody rang, night staff who did not come back, a calendar that stops, and the main switch marked on the plan of the house.
    /// Only the shut doors have collision, 45 mm of it. No shadows, no lightmap. BlackridgeCheck proves that no piece reaches into a marker or hangs where somebody walks.
    /// </summary>
    public static partial class BuildBlackridge
    {
        static Material mSigns, mCloth; static readonly List<Vector3> _sv = new(), _sn = new(); static readonly List<Vector2> _su = new(); static readonly List<int> _st = new(); static readonly List<Vector3[]> _wires = new();
        static readonly List<Vector3> _cv = new(), _cn = new(); static readonly List<Vector2> _cu = new(); static readonly List<Color> _cc = new(); static readonly List<int> _ct = new();
        // Pixel rectangles in the 2048 atlas, y from the top. Same numbers as CELLS in signs.py.
        static readonly Dictionary<string, RectInt> SignCells = new()
        {
            ["dining"] = new(0, 0, 512, 192), ["mortuary"] = new(512, 0, 512, 192), ["theatre"] = new(1024, 0, 512, 192), ["boiler"] = new(1536, 0, 512, 192), ["ward"] = new(0, 192, 512, 192), ["sister"] = new(512, 192, 512, 192), ["isolation"] = new(1024, 192, 512, 192), ["silence"] = new(1536, 192, 512, 192),
            ["rules"] = new(0, 384, 512, 704), ["visiting"] = new(512, 384, 512, 704), ["rota"] = new(1024, 384, 512, 704), ["eyes"] = new(1536, 384, 320, 440), ["scrap"] = new(1856, 384, 192, 216), ["void"] = new(1856, 608, 192, 216), ["dispensary"] = new(1536, 824, 256, 88), ["linen"] = new(1792, 824, 256, 88), ["store"] = new(1536, 912, 256, 88), ["ward4"] = new(1792, 912, 256, 88), ["office"] = new(1536, 1000, 256, 88), ["closed"] = new(1792, 1000, 256, 88),
            ["plan"] = new(0, 1088, 1024, 640), ["lights"] = new(1024, 1088, 512, 384), ["calendar"] = new(1536, 1088, 512, 640), ["plaque"] = new(0, 1728, 1024, 320), ["danger"] = new(1024, 1472, 512, 256), ["sw"] = new(1024, 1728, 512, 320), ["chart"] = new(1536, 1728, 512, 320)
        };

        static void Stories()
        {
            Texture2D Tex(string n) { var p = Art + "Textures/" + n; var ti = (TextureImporter)AssetImporter.GetAtPath(p); if (!ti.mipMapsPreserveCoverage) { ti.alphaIsTransparency = true; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.5f; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 2048; ti.SaveAndReimport(); } return AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
            mSigns = WorldMaterials.Cutout(Art + "Materials/M_Signs.mat", Tex("T_BlackridgeSigns_BC.png")); mSigns.SetFloat("_Smoothness", 0.26f); mCloth = WorldMaterials.Cutout(Art + "Materials/M_Curtain.mat", Tex("T_BlackridgeCurtain_BC.png"), null, 0.045f, 0.3f); mCloth.SetFloat("_Smoothness", 0.08f); EditorUtility.SetDirty(mSigns); EditorUtility.SetDirty(mCloth);
            Vector3 N = Vector3.forward, S = Vector3.back, E = Vector3.right, W = Vector3.left; var all = k.Group("Stories");

            // The ward: a notice board for people who were not asked, a calendar that stops, a chart that climbs and stops.
            k.Group("Ward", all); Board(V(-13.75f, 1.72f, -3.84f), S, 1.35f, 0.95f); Sign("rules", V(-14.05f, 1.73f, -3.84f), S, 0.52f, -2, 0.008f); Sign("lights", V(-13.42f, 1.92f, -3.84f), S, 0.46f, 3, 0.008f); Sign("chart", V(-13.40f, 1.50f, -3.84f), S, 0.44f, -4, 0.008f);
            Sign("plan", V(-1, 1.68f, -4.95f), W, 1.05f, 1); Sign("calendar", V(-15.6f, 1.7f, -7.05f), E, 0.42f, 2); Sign("eyes", V(-5.95f, 1.85f, -12.84f), N, 0.5f, -1); Sign("visiting", V(-3.2f, 1.62f, -3.84f), S, 0.55f, 1.5f);
            foreach (var x in new[] { -13f, -8.3f, -3.6f }) Drapes(x, 2.58f, -12.84f, 1.86f, (int)(x * -10)); Lath(-14.3f, -7.2f, CeilG, 0.85f, 0.6f, 1); Lath(-3.9f, -10.2f, CeilG, 0.7f, 0.95f, 2); Lath(-10.1f, -5.2f, CeilG, 0.45f, 0.35f, 3); Wire(-4.4f, -9.4f, CeilG, 0.9f, 1); Wire(-14f, -6.8f, CeilG, 0.55f, 2); Told("Ward");

            // Corridors: the way to everything, and three doors nobody has a key for, one of them under the stairs.
            k.Group("Corridors", all); Plate("ward", V(-5f, 2.73f, -3.6f), N, 0.78f); Plate("dining", V(-6f, 2.3f, -0.4f), S, 0.8f); Hang("mortuary", "ward", V(-10.9f, 2.79f, -2f), E, 0.9f, CeilG); Hang("boiler", "silence", V(-14f, 2.79f, 0.1f), S, 0.9f, CeilG); Shut(V(-11.4f, 0, -3.6f), N, "dispensary"); Shut(V(-15.6f, 0, 6.8f), E, "store"); Shut(V(-16.75f, 0, -8.62f), N, "store");
            Lath(-14.7f, -1.3f, CeilG, 0.8f, 0.55f, 4); Lath(-6.3f, -1.2f, CeilG, 0.6f, 0.5f, 5); Lath(-13.2f, 9f, CeilG, 0.5f, 0.8f, 6); Wire(-8.9f, -2.7f, CeilG, 0.7f, 3); Wire(-13.1f, 8.8f, CeilG, 0.6f, 4); Told("Corridors");

            // Dining hall, and the name over the door to the yard.
            k.Group("Dining", all); foreach (var x in new[] { 3.4f, 11.4f }) Drapes(x, 2.58f, -12.84f, 1.86f, (int)(x * 10)); Sign("visiting", V(3.75f, 1.6f, -0.4f), S, 0.55f, -2); Lath(13.9f, -11.6f, CeilG, 0.9f, 0.8f, 8); Lath(9.2f, -3.2f, CeilG, 0.7f, 0.5f, 9); Wire(9.4f, -3f, CeilG, 1f, 5);
            Part(mStone, V(2f, 3.1f, 0.012f), V(1.8f, 0.6f, 0.03f)); Sign("plaque", V(2f, 3.1f, 0.03f), N, 1.75f); Told("Dining");

            // Upstairs: the rota in the nurses' room, a wing nailed shut from this side, a pencil note between two beds.
            k.Group("Upstairs", all); Plate("theatre", V(-6f, Up + 2.35f, -0.4f), S, 0.8f); Hang("isolation", "sister", V(-12.8f, Up + 2.72f, -2f), E, 0.9f, CeilU, 9); Plate("sister", V(-6.6f, Up + 2.62f, -3.6f), N, 0.78f); Plate("isolation", V(-13f, Up + 2.42f, -9.2f), N, 0.78f); Sign("rota", V(-5.3f, Up + 1.62f, -5.3f), W, 0.52f, -2); Sign("scrap", V(-12.72f, Up + 1.2f, -11.1f), E, 0.2f, 5); Shut(V(16.4f, Up, -3.6f), N, "office"); Shut(V(-3.3f, Up, -6.6f), S, "linen");
            Shut(V(10.6f, Up, -3.6f), N, "ward4"); Boarded(true, -3.485f, 10.6f, Up + 0.45f, 1.02f, 1.5f, 3, 6); Plate("closed", V(10.63f, Up + 1.52f, -3.45f), N, 0.44f, 5);
            foreach (var x in new[] { 1.6f, 5.4f }) Drapes(x, Up + 3.1f, -12.84f, 2.3f, (int)(x * 13)); Lath(12.6f, -1.3f, CeilU, 0.85f, 0.6f, 10); Lath(-11.7f, -1.2f, CeilU, 0.6f, 0.5f, 11); Lath(-4.5f, -7.2f, CeilU, 0.7f, 0.6f, 12); Lath(6.4f, -7.5f, CeilU, 0.55f, 0.9f, 13); Wire(-8.2f, -1.4f, CeilU, 0.8f, 7); Wire(1.9f, -5.1f, CeilU, 1f, 9); Told("Upstairs");

            // The places with one word each: the switch everybody is looking for, and the gallery.
            k.Group("Works", all); Plate("sw", V(-30, Low + 2.36f, 7f), E, 0.6f); Plate("danger", V(-30, Low + 2.36f, 8.35f), E, 0.5f); Told("Works"); k.Group("Gallery", all); var g = Polar(DrumIn, 22.5f, Up + 1.72f); Plate("silence", g, (Drum + Vector3.up * g.y - g).normalized, 0.85f); Told("Gallery");
        }

        /// <summary>Ends a room: one mesh per material, nothing casts a shadow, everything is lit by probes.</summary>
        static void Told(string room)
        {
            var group = GameObject.Find("Stories").transform.Find(room); k.Under(group); Flush(room, false, 0); if (_wires.Count > 0) k.Pipes(room + "_Wires", 0.006f, mIron, false, 5, _wires.ToArray()); _wires.Clear(); if (_sv.Count > 0) Small(room + "_Signs", _sv, _sn, _su, _st, mSigns); _sv.Clear(); _sn.Clear(); _su.Clear(); _st.Clear();
            if (_cv.Count > 0) { var m = new Mesh(); m.SetVertices(_cv); m.SetNormals(_cn); m.SetUVs(0, _cu); m.SetColors(_cc); m.SetTriangles(_ct, 0); m.RecalculateTangents(); m.RecalculateBounds(); k.Raw(room + "_Curtains", m, new[] { mCloth }); } _cv.Clear(); _cn.Clear(); _cu.Clear(); _cc.Clear(); _ct.Clear();
            foreach (var r in group.GetComponentsInChildren<MeshRenderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveGI = ReceiveGI.LightProbes; GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic); }
        }

        /// <summary>'at' lies on the wall face, 'face' points into the room.</summary>
        static void Sign(string cell, Vector3 at, Vector3 face, float width, float roll = 0, float off = 0.006f)
        {
            var c = SignCells[cell]; var q = Quaternion.AngleAxis(roll, face); var r = q * Vector3.Cross(Vector3.up, -face) * width / 2; var u = q * Vector3.up * width * c.height / c.width / 2; var p = at + face * off; var b = _sv.Count; _sv.AddRange(new[] { p - r - u, p - r + u, p + r + u, p + r - u }); for (var i = 0; i < 4; i++) _sn.Add(face);
            _su.AddRange(new[] { Cell(c, 0, 0), Cell(c, 0, 1), Cell(c, 1, 1), Cell(c, 1, 0) }); _st.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
        }
        static Vector2 Cell(RectInt c, float u, float v) => new((c.x + 1 + u * (c.width - 2)) / 2048f, 1 - (c.yMax - 1 - v * (c.height - 2)) / 2048f);
        static void Plate(string cell, Vector3 at, Vector3 face, float width, float roll = 0) { var c = SignCells[cell]; var h = width * c.height / c.width; Part(mIron, at + face * 0.012f, new Vector3(width + 0.006f, h + 0.006f, 0.012f), Quaternion.AngleAxis(roll, face) * Quaternion.LookRotation(face)); Sign(cell, at, face, width, roll, 0.0205f); }
        /// <summary>A plate across a corridor on two rods, readable from both ends, never lower than 2.5 m. Loose: one rod has gone and it hangs askew.</summary>
        static void Hang(string front, string back, Vector3 at, Vector3 face, float width, float ceil, float loose = 0)
        {
            var c = SignCells[front]; var h = width * c.height / c.width; var q = Quaternion.AngleAxis(loose, face) * Quaternion.LookRotation(face); Part(mIron, at, new Vector3(width + 0.02f, h + 0.02f, 0.014f), q); Sign(front, at, face, width, loose, 0.009f); Sign(back, at, -face, width, -loose, 0.009f);
            foreach (var s in new[] { -1, 1 }) { var foot = at + q * new Vector3(s * width * 0.38f, h / 2, 0); if (loose != 0 && foot.y < at.y + h / 2) continue; Part(mIron, new Vector3(foot.x, (foot.y + ceil) / 2, foot.z), new Vector3(0.012f, ceil - foot.y, 0.012f), Quaternion.LookRotation(face)); }
        }
        static void Board(Vector3 at, Vector3 face, float w, float h) { var q = Quaternion.LookRotation(face); Part(mPlank, at + face * 0.002f, new Vector3(w, h, 0.004f), q); foreach (var s in new[] { -1, 1 }) { Part(mSkirt, at + face * 0.012f + q * new Vector3(s * w / 2, 0, 0), new Vector3(0.045f, h + 0.045f, 0.026f), q); Part(mSkirt, at + face * 0.012f + q * new Vector3(0, s * h / 2, 0), new Vector3(w + 0.045f, 0.045f, 0.026f), q); } }

        /// <summary>A door that never opens, in its frame against the wall, with its plate to the right at eye height. HospitalDoor is thin along its own X, hence yaw - 90.</summary>
        static void Shut(Vector3 foot, Vector3 face, string label)
        {
            var yaw = Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg; var q = Quaternion.LookRotation(face); k.Prop("HospitalDoor", foot + face * 0.015f, Quaternion.Euler(0, yaw - 90, 0), 1, false); var g = new GameObject("Shut_Door") { isStatic = true }; k.Adopt(g); g.transform.SetPositionAndRotation(foot + Vector3.up * 1.05f + face * 0.0225f, q); var c = g.AddComponent<BoxCollider>(); c.size = V(1.1f, 2.1f, 0.045f); c.sharedMaterial = CalibrationScene.Phys("S_Wood");
            foreach (var s in new[] { -1, 1 }) Part(mTrim, foot + q * new Vector3(s * 0.565f, 1.06f, 0.03f), new Vector3(0.12f, 2.12f, 0.06f), q); Part(mTrim, foot + q * new Vector3(0, 2.19f, 0.035f), new Vector3(1.29f, 0.14f, 0.07f), q); Plate(label, foot + Vector3.Cross(Vector3.up, -face) * 0.88f + Vector3.up * 1.62f, face, 0.36f);
        }

        /// <summary>Iron rod and two torn strips of cotton beside a south window. They start 0.80 m from its middle, so the opening, the planks and whoever climbs in stay in view. The hem stirs in the draught (vertex colour R).</summary>
        static void Drapes(float x, float top, float z, float drop, int seed)
        {
            var r = new Random(seed * 131); const int nx = 16, ny = 14; z += 0.15f; Part(mIron, V(x, top, z), V(2.68f, 0.022f, 0.022f)); foreach (var s in new[] { -1, 1 }) Part(mIron, V(x + s * 1.3f, top, z - 0.075f), V(0.02f, 0.02f, 0.15f));
            foreach (var s in new[] { -1, 1 })
            {
                float wide = Rnd(r, 0.38f, 0.54f), len = drop * Rnd(r, 0.86f, 1.04f), folds = Rnd(r, 3f, 4.5f), ph = Rnd(r, 0, 6), slip = r.NextDouble() < 0.45 ? Rnd(r, 0.12f, 0.34f) : 0, cell = r.Next(2) * 0.5f; var flip = r.Next(2) == 0; var b = _cv.Count; // slip: the outer hooks have gone and the top sags
                Vector3 At(float u, float t) => V(x + s * (0.80f + u * wide * (1 + 0.14f * t)), top - 0.015f - slip * u * u * (1 - 0.35f * t) - t * len, z + Mathf.Sin(u * folds * 6.283f + ph) * (0.016f + 0.024f * t) + 0.012f * Mathf.Sin(4 * t + ph));
                for (var j = 0; j <= ny; j++) for (var i = 0; i <= nx; i++) { float u = i / (float)nx, t = j / (float)ny; _cv.Add(At(u, t)); var n = Vector3.Cross(At(u + 0.01f, t) - At(u - 0.01f, t), At(u, t + 0.01f) - At(u, t - 0.01f)).normalized; _cn.Add(n.z < 0 ? -n : n); _cu.Add(new Vector2(cell + 0.006f + 0.488f * (flip ? 1 - u : u), 0.995f - 0.99f * t)); _cc.Add(new Color(1 - 0.95f * t * t, 1, 1, 1)); }
                for (var j = 0; j < ny; j++) for (var i = 0; i < nx; i++) { int a = b + j * (nx + 1) + i, d = a + nx + 1; _ct.AddRange(new[] { a, a + 1, d + 1, a, d + 1, d }); }
            }
        }

        /// <summary>A hole in the plaster of a ceiling: the dark above, the laths across it, some gone, some snapped and hanging, and a broken lip.</summary>
        static void Lath(float x, float z, float y, float rx, float rz, int seed)
        {
            var r = new Random(seed * 7919); float o1 = Rnd(r, 0, 6.3f), o2 = Rnd(r, 0, 6.3f); float Edge(float a) => 1 + 0.13f * Mathf.Sin(a * 3 + o1) + 0.09f * Mathf.Sin(a * 5 + o2) + 0.05f * Mathf.Sin(a * 11 + o1 * 2); Vector3 Rim(float a, float s = 1) => V(x + Mathf.Cos(a) * rx * Edge(a) * s, y - 0.004f, z + Mathf.Sin(a) * rz * Edge(a) * s);
            const int n = 40; var b = _sv.Count; var c = SignCells["void"]; _sv.Add(V(x, y - 0.004f, z)); _su.Add(Cell(c, 0.5f, 0.5f)); for (var i = 0; i < n; i++) { var a = i * 6.2832f / n; _sv.Add(Rim(a)); _su.Add(Cell(c, 0.5f + 0.45f * Mathf.Cos(a), 0.5f + 0.45f * Mathf.Sin(a))); _st.AddRange(new[] { b, b + 1 + i, b + 1 + (i + 1) % n }); } for (var i = 0; i <= n; i++) _sn.Add(Vector3.down);
            for (var d = -rz * 1.3f; d < rz * 1.3f; d += 0.043f)
            {
                float x0 = 9, x1 = -9; for (var e = -rx * 1.35f; e < rx * 1.35f; e += 0.02f) { var a = Mathf.Atan2(d / rz, e / rx); if (new Vector2(e / rx, d / rz).magnitude < Edge(a)) { x0 = Mathf.Min(x0, e); x1 = Mathf.Max(x1, e); } }
                var l = x1 - x0; if (l < 0.06f || r.NextDouble() < 0.14) continue; if (r.NextDouble() > 0.2 || l < 0.35f) { Part(mPlank, V(x + (x0 + x1) / 2, y - 0.011f, z + d), V(l + 0.03f, 0.007f, 0.028f), Quaternion.Euler(0, Rnd(r, -1.2f, 1.2f), 0)); continue; }
                var left = r.Next(2) == 0; l *= Rnd(r, 0.35f, 0.62f); var q = Quaternion.Euler(0, Rnd(r, -9, 9), Rnd(r, 14, 58) * (left ? -1 : 1)); Part(mPlank, V(x + (left ? x0 : x1), y - 0.012f, z + d) + q * (left ? Vector3.right : Vector3.left) * l / 2, V(l, 0.007f, 0.028f), q);
            }
            for (var i = 0; i < 58; i++) { var a = Rnd(r, 0, 6.2832f); var hang = i > 51; var w = hang ? Rnd(r, 0.12f, 0.2f) : Rnd(r, 0.05f, 0.12f); Part(mChip, Rim(a, Rnd(r, 0.98f, 1.05f)) + Vector3.down * (hang ? 0.05f : 0.004f), V(w, 0.012f, w * Rnd(r, 0.5f, 0.9f)), hang ? Quaternion.Euler(Rnd(r, -50, 50), Rnd(r, 0, 360), Rnd(r, 20, 55)) : Quaternion.Euler(Rnd(r, -8, 8), Rnd(r, 0, 360), Rnd(r, -8, 8))); }
        }

        /// <summary>A torn flex, three cores, one of them still holding its lamp holder. Ends well above anybody's head.</summary>
        static void Wire(float x, float z, float y, float len, int seed)
        {
            var r = new Random(seed * 613); for (var j = 0; j < 3; j++)
            {
                var a = Rnd(r, 0, 6.2832f); var l = len * (j == 0 ? 1 : Rnd(r, 0.3f, 0.8f)); var side = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * l * Rnd(r, 0.12f, 0.3f); var pts = new Vector3[9]; for (var i = 0; i < 9; i++) { var t = i / 8f; pts[i] = V(x + j * 0.018f, y - l * t, z) + side * Mathf.Sin(t * 2.6f) + (j > 0 && t > 0.7f ? side.normalized * (t - 0.7f) * 0.25f + Vector3.up * (t - 0.7f) * 0.3f * l : Vector3.zero); }
                _wires.Add(pts); if (j > 0) continue; var q = Quaternion.FromToRotation(Vector3.down, pts[8] - pts[7]); Part(mIron, pts[8] + q * Vector3.down * 0.03f, V(0.042f, 0.07f, 0.042f), q); Part(mTrim, pts[8] + q * Vector3.down * 0.075f, V(0.034f, 0.03f, 0.034f), q);
            }
        }
    }
}
