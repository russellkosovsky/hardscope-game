using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// What the yard sees of the house once there is power: lit windows with their beams, lamps under the arcade, the lantern on the theatre's roof, the sign over the front door.
    /// All of it is one prefab, lit by probes, so it can be made again without a bake: menu "Blackridge: only the lit front", or
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.BuildBlackridge.FrontOnly [-- -hsOut dir -hsViews "P_yard:x,y,z,yaw,pitch,fov;..."]
    /// Every lamp, window and letter is a ZmPowerLight marker whose param tells ZmPowerGrid when it follows. Nearly all of the light is drawn (LitWindow, LitAir); the three real lamps have no shadows.
    /// </summary>
    public static partial class BuildBlackridge
    {
        const string FrontPrefab = Art + "P_BlackridgeFront.prefab", FrontMeshes = Art + "P_BlackridgeFront_Geometry.asset";
        static readonly Color Gas = new(1f, 0.20f, 0.07f);
        static Material mWindow, mAir, mFall, mGasRed, mGasWhite, mOpal; static Transform _front; static readonly List<Mesh> _frontMeshes = new(); static List<Vector3[]> _whole;

        [MenuItem("Hardscope/Maps/Blackridge: only the lit front")]
        public static void FrontOnly()
        {
            var scene = EditorSceneManager.OpenScene(Art + "ZM_Blackridge.unity"); foreach (var old in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t && t.name == "P_BlackridgeFront").ToArray()) if (old) Object.DestroyImmediate(old.gameObject);
            Front(Object.FindAnyObjectByType<MapInfo>().transform); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); Debug.Log($"[HS] front: {_frontMeshes.Count} meshes, {_frontMeshes.Sum(m => m.triangles.Length / 3)} triangles"); var o = ScenarioRunner.Arg("-hsOut", ""); if (o == "") return;
            // For a look in the finished game without a new build: ReelZ and the like with -hsFront <file>.
            BuildPipeline.BuildAssetBundles(o, new[] { new AssetBundleBuild { assetBundleName = "front.bundle", assetNames = new[] { FrontPrefab } } }, BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.StandaloneOSX); BlackridgeCheck.Shoot(); if (ScenarioRunner.Arg("-hsSight", "1") == "1") BlackridgeSight.Run();
        }

        static void Front(Transform parent)
        {
            Material Old(string n) => AssetDatabase.LoadAssetAtPath<Material>($"{Art}Materials/M_{n}.mat"); mSash = Old("Sash"); mGlass = Old("DirtyGlass"); mIron = Old("Iron"); _frontMeshes.Clear(); var noise = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Rendering/Textures/T_WorldNoise.png");
            Material Own(string n, string shader, Color glow, System.Action<Material> tune = null) { var m = PropBuilder.Load(Dir("Materials"), "M_" + n, "Hardscope/Blackridge/" + shader); m.SetColor("_EmissionColor", glow); if (m.HasProperty("_Noise")) m.SetTexture("_Noise", noise); tune?.Invoke(m); EditorUtility.SetDirty(m); return m; }
            mWindow = Own("LitWindow", "LitWindow", new Color(1f, 0.51f, 0.19f) * 1.9f); mAir = Own("LitAir", "LitAir", new Color(1f, 0.49f, 0.17f) * 0.34f); mFall = Own("LitGround", "LitAir", new Color(1f, 0.50f, 0.18f) * 17f, m => { m.SetFloat("_Ground", 1); m.SetFloat("_Src", (float)BlendMode.DstColor); m.renderQueue = 2990; });
            mGasRed = Own("NeonRed", "Neon", Gas * 7f); mGasWhite = Own("NeonWhite", "Neon", new Color(1f, 0.74f, 0.46f) * 3.4f); mOpal = Own("OpalLamp", "Neon", new Color(1f, 0.62f, 0.30f) * 3.2f);
            var root = new GameObject("P_BlackridgeFront"); _front = root.transform; HouseWindows(); TheatreWindows(); FrontLamps(); Sign(); root.AddComponent<BlackridgePanes>(); var mirror = new GameObject("Mirror").AddComponent<BlackridgeMirror>(); mirror.transform.SetParent(_front, false); mirror.transform.position = new Vector3(0.5f, 3, 8);
            AssetDatabase.DeleteAsset(FrontMeshes); AssetDatabase.CreateAsset(new Mesh { name = "Front" }, FrontMeshes); foreach (var m in _frontMeshes) AssetDatabase.AddObjectToAsset(m, FrontMeshes); PrefabUtility.SaveAsPrefabAsset(root, FrontPrefab); Object.DestroyImmediate(root);
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FrontPrefab), parent);
        }

        // ---- parts
        sealed class Glows
        {
            readonly List<Vector3> _v = new(), _n = new(); readonly List<Vector4> _a = new(), _b = new(), _c = new(), _d = new(); readonly List<int> _t = new();
            public int Add(Vector3 v, Vector3 n, Vector4 a, Vector4 b = default, Vector4 c = default, Vector4 d = default) { _v.Add(v); _n.Add(n); _a.Add(a); _b.Add(b); _c.Add(c); _d.Add(d); return _v.Count - 1; }
            /// <summary>Turned so that it is seen from the side 'face' points to.</summary>
            public void Tri(int i, int j, int k, Vector3 face) { if (Vector3.Dot(Vector3.Cross(_v[j] - _v[i], _v[k] - _v[i]), face) < 0) (j, k) = (k, j); _t.Add(i); _t.Add(j); _t.Add(k); }
            public void Quad(int i, Vector3 face) { Tri(i, i + 1, i + 2, face); Tri(i, i + 2, i + 3, face); }
            public Mesh Make(string name, float swell = 0) { var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; m.SetVertices(_v); m.SetNormals(_n); m.SetUVs(0, _a); m.SetUVs(1, _b); m.SetUVs(2, _c); m.SetUVs(3, _d); m.SetTriangles(_t, 0); m.RecalculateBounds(); if (swell > 0) { var b = m.bounds; b.Expand(swell * 2); m.bounds = b; } _frontMeshes.Add(m); return m; }
            /// <summary>A soft ball of light that always faces the camera. The shader opens it, so the mesh has no size of its own: see swell.</summary>
            public void Halo(Vector3 at, float radius, float power) { var i = _v.Count; foreach (var c in new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) }) Add(at, Vector3.up, new Vector4(c.x, c.y, radius, power)); _t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); }
            /// <summary>Light from a lamp in the room through an opening: middle, way out, half width and height.</summary>
            public void Beam(Vector3 lamp, Vector3 middle, Vector3 face, Vector2 half, float length, float power, int panes)
            {
                var side = Vector3.Cross(face, Vector3.up); var far = 1 + length / Vector3.Dot(middle - lamp, face); var b = new Vector4(lamp.x, lamp.y, lamp.z, 1); var c = new Vector4(middle.x, middle.y, middle.z, length); var d = new Vector4(half.x, half.y, power, panes); var p = new Vector3[8]; var i = _v.Count;
                for (var n = 0; n < 8; n++) { var q = middle + side * ((n & 1) == 0 ? -half.x : half.x) + Vector3.up * ((n & 2) == 0 ? -half.y : half.y); p[n] = n < 4 ? q : lamp + (q - lamp) * far; Add(p[n], face, default, b, c, d); } var heart = (p[0] + p[3] + p[4] + p[7]) / 4;
                foreach (var f in new[] { new[] { 0, 1, 3, 2 }, new[] { 4, 5, 7, 6 }, new[] { 0, 1, 5, 4 }, new[] { 2, 3, 7, 6 }, new[] { 0, 2, 6, 4 }, new[] { 1, 3, 7, 5 } }) { var away = (p[f[0]] + p[f[1]] + p[f[2]] + p[f[3]]) / 4 - heart; Tri(i + f[0], i + f[1], i + f[2], away); Tri(i + f[0], i + f[2], i + f[3], away); }
            }
            /// <summary>Where that beam meets the level ground: from the shadow of the sill outwards.</summary>
            public bool Fall(Vector3 lamp, Vector3 middle, Vector3 face, Vector2 half, float length, float power, int panes)
            {
                const float y = 0.035f; var side = Vector3.Cross(face, Vector3.up); var deep = Vector3.Dot(middle - lamp, face); var drop = lamp.y - (middle.y - half.y); var near = deep * (lamp.y - y) / drop; var far = deep + length; if (drop <= 0 || near > far - 0.3f) return false; var b = new Vector4(lamp.x, lamp.y, lamp.z, 3); var c = new Vector4(middle.x, middle.y, middle.z, length); var d = new Vector4(half.x, half.y, power, panes); var i = _v.Count; var x0 = Vector3.Dot(middle - lamp, side);
                foreach (var (r, s) in new[] { (near, -1), (far, -1), (far, 1), (near, 1) }) { var p = lamp + face * r + side * ((x0 + s * half.x) * r / deep); p.y = y; Add(p, face, default, b, c, d); } Quad(i, Vector3.up); return true;
            }
        }
        static Transform Mark(string id, string when, Vector3 at, Vector3 face) { var m = new GameObject("ZmPowerLight_" + id).AddComponent<MapMarker>(); m.type = MarkerType.ZmPowerLight; m.id = id; m.param = when; m.transform.SetParent(_front, false); m.transform.SetPositionAndRotation(at, Quaternion.LookRotation(face)); return m.transform; }
        static MeshRenderer Hang(Transform under, string name, Mesh mesh, params Material[] mats) { var g = new GameObject(name) { layer = name is "Air" or "Ground" ? 1 : 0 }; /* a mirror needs no beams: BlackridgeMirror */ g.transform.SetParent(under, false); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = mats; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.receiveGI = ReceiveGI.LightProbes; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return r; }
        static Light Shine(Transform under, Vector3 at, Color c, float power, float range, float fog, Vector3? way = null, float open = 0) { var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(under, false); l.transform.position = at; if (way is { } w) l.transform.rotation = Quaternion.LookRotation(w); l.type = way == null ? LightType.Point : LightType.Spot; if (way != null) { l.spotAngle = open; l.innerSpotAngle = open * 0.4f; } l.color = c; l.intensity = power; l.range = range; l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime; l.GetUniversalAdditionalLightData().volumetricMultiplier = fog; return l; }

        // ---- windows
        /// <summary>One window that lights up. kind: see LitWindow.shader. lamp = where the lamp hangs seen from the middle of the window (right, up, into the room), swing in metres, stutter = how often it fails for good.</summary>
        static void Lit(string id, string when, List<Vector3[]> panes, Vector3 middle, Vector3 face, Vector2 size, int across, float floor, int kind, float number, Vector3 lamp, float swing = 0, float stutter = 0, float depth = 3.2f, float beam = 5, float power = 0.5f, float halo = 0.12f, float reach = 1.7f)
        {
            var side = Vector3.Cross(face, Vector3.up); var corner = middle - side * size.x / 2 - Vector3.up * size.y / 2; var hang = middle + side * lamp.x + Vector3.up * lamp.y - face * lamp.z; var g = new Glows(); var dice = new System.Random((int)(number * 997)); var mark = Mark(id, when, middle + face * 0.12f, face);
            foreach (var q in panes) { var one = (float)dice.NextDouble(); float x0 = q.Min(p => Vector3.Dot(p - corner, side)), x1 = q.Max(p => Vector3.Dot(p - corner, side)), y0 = q.Min(p => p.y), y1 = q.Max(p => p.y); var i = -1; foreach (var p in q) { var x = Vector3.Dot(p - corner, side); var n = g.Add(p + face * 0.003f, face, new Vector4(x, p.y - corner.y, Mathf.InverseLerp(x0, x1, x), Mathf.InverseLerp(y0, y1, p.y)), new Vector4(kind, number, one, stutter), new Vector4(size.x, size.y, corner.y - floor, depth), new Vector4(lamp.x + size.x / 2, lamp.y + size.y / 2, lamp.z, swing)); if (i < 0) i = n; } g.Quad(i, face); }
            Hang(mark, "Panes", g.Make(id + "_Panes"), mWindow); var a = new Glows(); if (beam > 0) a.Beam(hang, middle + face * 0.06f, face, size / 2, beam, power, across); else a.Halo(middle + face * 0.35f, reach, halo); /* a beam is glow enough, and every halo covers a quarter of the screen for whoever stands under it */ Hang(mark, "Air", a.Make(id + "_Air", reach), mAir); var f = new Glows(); if (floor < 1 || kind == 6) if (f.Fall(hang, middle + face * 0.06f, face, size / 2, beam, power, across)) Hang(mark, "Ground", f.Make(id + "_Ground"), mFall);
        }
        static List<Vector3[]> Whole(bool alongX, float at, float centre, float y, float w, float h, float outward, int seed, float broken) { _whole = new(); Window(alongX, at, centre, y, w, h, 3, 6, outward, seed, broken, false); _parts.Clear(); _tris.Clear(); var l = _whole; _whole = null; return l; }

        static void HouseWindows()
        {
            // Ground floor: whoever is in there has to be seen, so only the glass glows. Seeds as in Joinery(): the same panes are gone.
            void North(float x, int seed, string when, int kind, float bright, float side = 0.3f) => Lit($"North_{seed}", when, Whole(true, ZNorth, x, 0.9f, 1.3f, 2.2f, 1, seed, 0.4f), new Vector3(x, 2, 0.05f + ZNorth), Vector3.forward, new Vector2(1.3f, 2.2f), 3, 0, kind, 0.13f * seed % 1, new Vector3(side, 0.95f, 2.1f), depth: bright, beam: 5.5f, power: 0.55f);
            North(-10.2f, 1, "room 0", 4, 2.2f); North(-7.4f, 2, "room 0.22", 5, 2.2f, -0.2f); North(-4.6f, 3, "room 0.46", 4, 2.2f, -0.4f); North(5.6f, 4, "room 0", 5, 2.4f); North(8.4f, 5, "room 0.2", 4, 2.6f, 0.1f); North(11.2f, 6, "room 0.42", 5, 2.4f, -0.3f);
            void East(float z, int seed, string when) => Lit($"East_{seed}", when, Whole(false, XCourt, z, 0.9f, 1.3f, 2.2f, 1, seed, 0.4f), new Vector3(XCourt + 0.05f, 2, z), Vector3.right, new Vector2(1.3f, 2.2f), 3, 0, 4, 0.17f * seed % 1, new Vector3(0.2f, 0.95f, 1.8f), depth: 2.0f, beam: 5.5f, power: 0.5f); East(8f, 9, "room 0"); East(5.2f, 8, "room 0.2"); East(2.4f, 7, "room 0.4");
            void Upper(float x, int seed, string when, int kind, float side, float swing = 0, float stutter = 0) => Lit($"Upper_{seed}", when, Whole(true, ZNorth, x, Up + 0.9f, 1.2f, 2f, 1, seed, 0.35f), new Vector3(x, Up + 1.9f, 0.05f + ZNorth), Vector3.forward, new Vector2(1.2f, 2f), 3, Up, kind, 0.137f * seed % 1, new Vector3(side, 0.75f, 1.6f), swing, stutter, beam: seed is 11 or 12 or 14 ? 4.5f : 0, power: 0.45f);
            Upper(-14f, 10, "room 0", 2, 0.4f); Upper(-10.2f, 11, "room 0.2", 1, 0.2f); Upper(-7.4f, 12, "room 0.45", 3, -0.2f); Upper(-4.6f, 13, "room 0.7", 0, 0.1f, 0.35f); Upper(8.4f, 14, "room 0.1", 3, 0.3f); Upper(11.4f, 15, "room 0.35 burst", 1, 0); Upper(14.4f, 16, "room 0.6 tube", 2, -0.2f, 0, 0.5f);
        }
        static void TheatreWindows()
        {
            var dice = new System.Random(9); // as in TheatreJoinery()
            for (var i = 0; i < Faces; i += 2)
            {
                if (i == 12) continue; var a = i * 360f / Faces; var q = Quaternion.Euler(0, YawOut(a), 0); var c = Polar(8f, a, 6.4f); var panes = new List<Vector3[]>();
                for (var x = 0; x < 2; x++) for (var y = 0; y < 4; y++) if (dice.NextDouble() > 0.35) { float u = -0.54f + x * 0.54f, v = -1.14f + y * 0.57f; panes.Add(new[] { (u, v), (u, v + 0.57f), (u + 0.54f, v + 0.57f), (u + 0.54f, v) }.Select(p => c + q * new Vector3(p.Item1, p.Item2, 0)).ToArray()); }
                if (i is not (4 or 6 or 8 or 10)) continue; Lit($"Theatre_{i}", $"room {(i == 10 ? "0.1" : i == 8 ? "0.45" : "0.8")}", panes, c, q * Vector3.forward, new Vector2(1.14f, 2.34f), 2, Up, 6, i * 0.083f, new Vector3(0.3f, 1.35f, 3.2f), 0.5f, 0, 9, i == 4 ? 0 : 9, 0.36f);
            }
        }

        // ---- lamps
        static readonly Vector4 Iron = new(2, 0, 0, 0);
        /// <summary>A globe of opal glass.</summary>
        static void Ball(Glows g, Vector3 at, float r)
        {
            const int n = 14, m = 9; var first = -1; for (var j = 0; j <= m; j++) for (var i = 0; i <= n; i++) { float a = i * Mathf.PI * 2 / n, b = (j / (float)m - 0.5f) * Mathf.PI; var d = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b)); var id = g.Add(at + d * r, d, new Vector4(3, 0, 0, 0)); if (first < 0) first = id; }
            for (var j = 0; j < m; j++) for (var i = 0; i < n; i++) { var k2 = first + j * (n + 1) + i; float a = (i + 0.5f) * Mathf.PI * 2 / n, b = ((j + 0.5f) / m - 0.5f) * Mathf.PI; var d = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b)); if (j > 0) g.Tri(k2, k2 + 1, k2 + n + 2, d); if (j < m - 1) g.Tri(k2, k2 + n + 2, k2 + n + 1, d); }
        }
        static void FrontLamps()
        {
            var iron = new Glows();
            // Opal globes on short rods between the columns of the arcade.
            var n = 0; foreach (var x in new[] { 4.8f, 2f, -0.8f })
            {
                var at = new Vector3(x, 3.14f, 1.2f); var m = Mark("Arcade", $"start {(1.15f + 0.24f * n++).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}", at, Vector3.forward); var globe = new Glows(); Ball(globe, at, 0.155f); Hang(m, "Globe", globe.Make("Arcade_Globe_" + n), mOpal); var g = new Glows(); g.Halo(at, 1.2f, 0.32f); Hang(m, "Air", g.Make("Arcade_Air_" + n, 1.5f), mAir); if (n == 2) Shine(m, at + Vector3.down * 0.1f, Tungsten, 15, 8, 1.5f);
                Rod(iron, at + Vector3.up * 0.12f, new Vector3(x, 3.73f, 1.2f), 0.014f, 6, Iron); Rod(iron, at + Vector3.up * 0.13f, at + Vector3.up * 0.19f, 0.07f, 8, Iron); Rod(iron, new Vector3(x, 3.69f, 1.2f), new Vector3(x, 3.715f, 1.2f), 0.06f, 8, Iron);
            }
            Hang(_front, "Arcade_Iron", iron.Make("Arcade_Iron"), mOpal);
            // The post that never went out glows more in the mist. The other one is a lamp of the map itself (PowerLamps).
            var post = Mark("Post", "start 0.55 sodium", new Vector3(7.9f, 3.42f, 4.2f), Vector3.forward); var h = new Glows(); h.Halo(post.position, 1.7f, 0.4f); Hang(post, "Air", h.Make("Post_Air", 1.7f), mAir);
            // The glazed lantern over the pit: a light on the hill.
            var top = Drum + Vector3.up * 12.65f; var beacon = Mark("Lantern", "end 0.45 sodium", top, Vector3.forward); Shine(beacon, top + Vector3.up * 0.6f, Tungsten, 24, 10, 4.5f); var b = new Glows(); b.Halo(top, 5.2f, 0.38f); Hang(beacon, "Air", b.Make("Lantern_Air", 5.2f), mAir); var glass = new Glows();
            for (var i = 0; i < 8; i++) { float a = i * 45 + 11.25f, c = a + 45; var face = (Polar(1, a + 22.5f) - Drum).normalized; Vector3 p = Polar(1.31f, a, 12.2f), q = Polar(1.31f, c, 12.2f), up = Vector3.up * 0.95f, side = Vector3.Cross(face, Vector3.up); var mid = (p + q) / 2; var first = -1; foreach (var v in new[] { p, p + up, q + up, q }) { var k2 = glass.Add(v + face * 0.004f, face, new Vector4(Vector3.Dot(v - mid, side) + 0.5f, v.y - 12.2f, Vector3.Dot(v - mid, side) + 0.5f, (v.y - 12.2f) / 0.95f), new Vector4(4, i * 0.12f, 0.8f, 0), new Vector4(1, 0.95f, 1, 5), new Vector4(0.5f, 0.45f, 1.1f, 0)); if (first < 0) first = k2; } glass.Quad(first, face); } Hang(beacon, "Panes", glass.Make("Lantern_Panes"), mWindow);
            // Haze over the roofs that has caught all of it.
            var haze = Mark("Haze", "end 0.5 sodium", new Vector3(1, 12, -9), Vector3.forward); var s = new Glows(); foreach (var c in new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) }) s.Add(new Vector3(1 + c.x * 23, 11.5f + c.y * 5.5f, -9), Vector3.forward, new Vector4(c.x, c.y, 0, 0.10f), new Vector4(0, 0, 0, 2)); s.Quad(0, Vector3.forward); Hang(haze, "Air", s.Make("Haze"), mAir);
        }
        /// <summary>A round bar between two points.</summary>
        static void Rod(Glows g, Vector3 a, Vector3 b, float r, int sides = 6, Vector4 say = default) => Sweep(g, new[] { a, b }, r, r, sides, say, Mathf.Abs((b - a).normalized.z) > 0.9f ? Vector3.up : Vector3.forward);
        /// <summary>A bent bar: round (sides 6) or a flat tray (sides 4: half as wide as r, half as deep as thick), front = where the reader stands.</summary>
        static void Sweep(Glows g, IReadOnlyList<Vector3> path, float r, float thick, int sides, Vector4 say, Vector3 front)
        {
            var ring = -1; var shut = path.Count > 3 && (path[0] - path[^1]).sqrMagnitude < 1e-6f;
            for (var i = 0; i < path.Count; i++)
            {
                Vector3 into = i > 0 ? (path[i] - path[i - 1]).normalized : shut ? (path[i] - path[^2]).normalized : (path[1] - path[0]).normalized, on = i < path.Count - 1 ? (path[i + 1] - path[i]).normalized : shut ? (path[1] - path[i]).normalized : into; var along = (into + on).normalized; var wide = Vector3.Cross(front, along).normalized; var mitre = 1 / Mathf.Max(0.5f, Vector3.Dot(along, on)); var start = -1;
                for (var s = 0; s < sides; s++) { var a = (s + (sides == 4 ? 0.5f : 0)) * Mathf.PI * 2 / sides; var k2 = sides == 4 ? 1.4142f : 1; var n = wide * Mathf.Cos(a) + front * Mathf.Sin(a); var id = g.Add(path[i] + wide * (Mathf.Cos(a) * r * k2 * mitre) + front * (Mathf.Sin(a) * thick * k2), n, say); if (start < 0) start = id; }
                if (ring >= 0) for (var s = 0; s < sides; s++) { var e = (s + 1) % sides; var a = (s + (sides == 4 ? 1f : 0.5f)) * Mathf.PI * 2 / sides; var n = wide * Mathf.Cos(a) + front * Mathf.Sin(a); g.Tri(ring + s, ring + e, start + s, n); g.Tri(ring + e, start + e, start + s, n); }
                ring = start;
            }
        }

        // ---- the sign: BLACKSTONE in red gas, HOSPITAL under it, put up on the porch roof when the county bought the place its last coat of paint. Drawn stroke by stroke, no font.
        static void Sign()
        {
            const float z = 2.52f; var iron = new Glows(); float[] when = { 0.85f, 1.2f, 0.95f, 1.45f, 1.05f, 1.6f, 0.75f, 1.3f, 1.1f, 1.8f };
            Word("BLACKSTONE", 2f, 8.02f, 1.02f, 0.22f, z, mGasRed, 0.078f, 0.021f, true, n => when[n], n => n == 5 ? 0.35f : 0); Word("HOSPITAL", 2f, 7.47f, 0.40f, 0.82f, z, mGasWhite, 0.036f, 0.013f, false, n => n is >= 3 and <= 5 ? 0.3f : 1.5f + (n * 5 % 8) * 0.09f, n => n is >= 3 and <= 5 ? 0 : n is 1 or 7 ? 0.75f : 0.3f);
            foreach (var y in new[] { 7.58f, 7.78f, 8.24f, 8.82f }) Rod(iron, new Vector3(y < 8 ? -0.6f : -2.3f, y, z - 0.06f), new Vector3(y < 8 ? 4.6f : 6.3f, y, z - 0.06f), 0.016f, 4, Iron); foreach (var x in new[] { -2.2f, -0.5f, 2f, 4.5f, 6.2f }) { Rod(iron, new Vector3(x, 7.3f, z - 0.09f), new Vector3(x, 9.0f, z - 0.09f), 0.022f, 4, Iron); Rod(iron, new Vector3(x, 8.8f, z - 0.1f), new Vector3(x, 7.3f, z - 1.35f), 0.016f, 4, Iron); }
            Hang(_front, "Sign_Iron", iron.Make("Sign_Iron"), mGasRed); var glow = Mark("Sign", "end 1.1 neon", new Vector3(2, 8.3f, 3.3f), Vector3.forward); Shine(glow, glow.position, Gas, 9, 7.5f, 2.5f); var g = new Glows(); g.Halo(new Vector3(-0.6f, 8.45f, z), 2.9f, 0.16f); g.Halo(new Vector3(2f, 8.45f, z), 3.2f, 0.16f); g.Halo(new Vector3(4.6f, 8.45f, z), 2.9f, 0.16f); Hang(glow, "Air", g.Make("Sign_Air", 3.2f), GasAir());
        }
        static Material GasAir() { var m = PropBuilder.Load(Dir("Materials"), "M_NeonAir", "Hardscope/Blackridge/LitAir"); m.SetColor("_EmissionColor", Gas * 1.1f); m.SetTexture("_Noise", mAir.GetTexture("_Noise")); EditorUtility.SetDirty(m); return m; }

        static void Word(string word, float middle, float y, float high, float gap, float z, Material gas, float tray, float tube, bool twin, System.Func<int, float> when, System.Func<int, float> fails)
        {
            var wide = word.Sum(c => Letter(c).wide) + gap * (word.Length - 1); var at = middle + wide * high / 2; // the reader looks south: his left is +x
            for (var n = 0; n < word.Length; n++)
            {
                var (w, strokes) = Letter(word[n]); var g = new Glows(); var tilt = Quaternion.Euler(0, 0, word.Length == 10 && n == 4 ? -5 : 0); var foot = new Vector3(at, y, z); Vector3 On(Vector2 p, float front) => foot + tilt * new Vector3(-p.x * high, p.y * high, front); var number = n * 0.137f + word.Length * 0.05f;
                foreach (var s in strokes)
                {
                    Sweep(g, s.Select(p => On(p, 0)).ToArray(), tray, 0.028f, 4, new Vector4(0, number, fails(n), 0), Vector3.forward);
                    foreach (var o in twin ? new[] { -0.036f, 0.036f } : new[] { 0f }) { var shut = (s[0] - s[^1]).sqrMagnitude < 1e-6f; var line = new List<Vector3>(); for (var i = 0; i < s.Length; i++) { Vector2 a = i > 0 ? (s[i] - s[i - 1]).normalized : shut ? (s[0] - s[^2]).normalized : (s[1] - s[0]).normalized, b = i < s.Length - 1 ? (s[i + 1] - s[i]).normalized : shut ? (s[1] - s[0]).normalized : a; var t = (a + b).normalized; line.Add(On(s[i] + new Vector2(-t.y, t.x) * (o / high / Mathf.Max(0.6f, Vector2.Dot(t, b))), 0.062f)); } Sweep(g, line, tube, tube, 6, new Vector4(1, number, fails(n), 0), Vector3.forward); }
                }
                var m = Mark("Sign", $"end {when(n).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} neon", On(new Vector2(w / 2, 0.5f), 0.1f), Vector3.forward); Hang(m, word[n].ToString(), g.Make($"Sign_{word}_{n}"), gas); at -= (w + gap) * high;
            }
        }
        /// <summary>Width and strokes of a letter one unit high.</summary>
        static (float wide, Vector2[][] strokes) Letter(char c)
        {
            static Vector2[] L(params float[] p) => Enumerable.Range(0, p.Length / 2).Select(i => new Vector2(p[i * 2], p[i * 2 + 1])).ToArray(); static Vector2[] Arc(float x, float y, float rx, float ry, float a, float b, int n = 12) => Enumerable.Range(0, n + 1).Select(i => { var t = Mathf.Lerp(a, b, i / (float)n) * Mathf.Deg2Rad; return new Vector2(x + rx * Mathf.Cos(t), y + ry * Mathf.Sin(t)); }).ToArray();
            static Vector2[] J(params Vector2[][] p) => p.SelectMany(x => x).ToArray();
            return c switch
            {
                'A' => (0.66f, new[] { L(0, 0, 0.33f, 1, 0.66f, 0), L(0.12f, 0.32f, 0.54f, 0.32f) }),
                'B' => (0.60f, new[] { J(L(0, 0.52f, 0, 1), Arc(0.32f, 0.76f, 0.24f, 0.24f, 90, -90), L(0, 0.52f)), J(L(0, 0.52f), Arc(0.33f, 0.26f, 0.27f, 0.26f, 90, -90), L(0, 0, 0, 0.52f)) }),
                'C' => (0.62f, new[] { Arc(0.34f, 0.5f, 0.34f, 0.5f, 42, 318, 18) }),
                'D' => (0.62f, new[] { J(L(0, 0, 0, 1), Arc(0.24f, 0.5f, 0.38f, 0.5f, 90, -90, 14), L(0, 0)) }),
                'E' => (0.50f, new[] { L(0.50f, 1, 0, 1, 0, 0, 0.50f, 0), L(0, 0.52f, 0.40f, 0.52f) }),
                'G' => (0.66f, new[] { J(Arc(0.34f, 0.5f, 0.34f, 0.5f, 42, 325, 18), L(0.66f, 0.44f, 0.40f, 0.44f)) }),
                'H' => (0.58f, new[] { L(0, 0, 0, 1), L(0.58f, 0, 0.58f, 1), L(0, 0.5f, 0.58f, 0.5f) }),
                'I' => (0.06f, new[] { L(0.03f, 0, 0.03f, 1) }),
                'K' => (0.58f, new[] { L(0, 0, 0, 1), L(0.55f, 1, 0.03f, 0.42f), L(0.20f, 0.60f, 0.58f, 0) }),
                'L' => (0.48f, new[] { L(0, 1, 0, 0, 0.48f, 0) }),
                'N' => (0.60f, new[] { L(0.01f, 0, 0.01f, 1), L(0.05f, 0.927f, 0.52f, 0.073f), L(0.56f, 0, 0.56f, 1) }),
                'O' => (0.68f, new[] { Arc(0.34f, 0.5f, 0.34f, 0.5f, 90, 450, 24) }),
                'P' => (0.56f, new[] { J(L(0, 0, 0, 1), Arc(0.30f, 0.73f, 0.26f, 0.27f, 90, -90), L(0, 0.46f)) }),
                'R' => (0.60f, new[] { J(L(0, 0, 0, 1), Arc(0.30f, 0.74f, 0.26f, 0.26f, 90, -90), L(0, 0.48f)), L(0.28f, 0.48f, 0.60f, 0) }),
                'S' => (0.56f, new[] { J(Arc(0.28f, 0.75f, 0.25f, 0.25f, 35, 270, 12), Arc(0.28f, 0.25f, 0.27f, 0.25f, 90, -145, 12).Skip(1).ToArray()) }),
                'T' => (0.58f, new[] { L(0, 1, 0.58f, 1), L(0.29f, 1, 0.29f, 0) }),
                _ => (0.4f, System.Array.Empty<Vector2[]>())
            };
        }
    }
}
