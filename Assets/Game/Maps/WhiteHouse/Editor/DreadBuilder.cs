using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Makes the pieces of the living ruin (WhiteHouse/Dread/P_Dread_*, list at the top of PROPS.md) and Resources/Zm/DreadKit for snow and breath. Everything here is drawn by our own shaders (Zombies/Dread/Shaders), without particle systems.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.DreadBuilder.Build
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.DreadBuilder.Bundle -- -hsOut $PWD/.swarm/dread.bundle      the same, and packed for a look in the finished game: app.py play DreadShow [dir] -- -hsDread $PWD/.swarm/dread.bundle
    /// </summary>
    public static class DreadBuilder
    {
        const string Home = "Assets/Game/Maps/WhiteHouse/Dread", House = "Assets/Game/Maps/WhiteHouse/", Fx = "Assets/Game/Vfx/Textures/"; const float Deg = Mathf.Deg2Rad;
        static readonly Color EmberC = new(1f, 0.50f, 0.20f), CandleC = new(1f, 0.70f, 0.40f);
        static Color C(float r, float g, float b, float a = 1) => new(r, g, b, a); static Vector4 V4(float x, float y, float z, float w = 0) => new(x, y, z, w);

        [MenuItem("Hardscope/Maps/Build White House Dread")]
        public static void Build()
        {
            Pictures(); Fires(); Lamps(); Wind(); Air(); Frights(); Kit(); AssetDatabase.SaveAssets(); Debug.Log($"[HS] dread: {Directory.GetFiles(Home, "P_Dread_*.prefab").Length} pieces");
        }
        public static void Bundle()
        {
            Build(); var paths = Directory.GetFiles(Home, "P_Dread_*.prefab").Append("Assets/Game/Zombies/Resources/Zm/DreadKit.asset").ToArray(); const string dir = "Library/DreadBundle"; Directory.CreateDirectory(dir); var to = ScenarioRunner.Arg("-hsOut", ".swarm/dread.bundle"); var pipes = Directory.GetFiles("Assets/Game/Rendering/Pipeline", "URP_*.asset").ToDictionary(f => f, File.ReadAllBytes);
            var done = BuildPipeline.BuildAssetBundles(dir, new[] { new AssetBundleBuild { assetBundleName = "dread", assetNames = paths } }, BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode, BuildTarget.StandaloneOSX); foreach (var (f, b) in pipes) File.WriteAllBytes(f, b); if (!done) throw new Exception("the bundle failed"); File.Copy(dir + "/dread", to, true); Debug.Log($"[HS] dread bundle {new FileInfo(to).Length / 1e6:0.0} MB in {to}");
        }

        // ================================================================ materials
        static void Pictures()
        {
            foreach (var f in Directory.GetFiles(Home, "T_Dread*.png"))
            {
                var t = (TextureImporter)AssetImporter.GetAtPath(f); var alpha = f.Contains("Cloth") || f.Contains("Plastic") || f.Contains("Paper") || f.Contains("Hole"); t.textureType = TextureImporterType.Default; t.sRGBTexture = !f.Contains("Shadow"); t.alphaIsTransparency = alpha; t.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; t.wrapMode = f.Contains("Char") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; t.mipmapEnabled = true; t.anisoLevel = 4; t.maxTextureSize = f.Contains("Shadow") ? 2048 : 1024; t.textureCompression = TextureImporterCompression.CompressedHQ; t.SaveAndReimport();
            }
        }
        static Texture2D Tex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path) is { } t && t ? t : throw new Exception("missing texture " + path);
        static Texture2D Own(string n) => Tex($"{Home}/T_Dread{n}_BC.png"); static Texture2D Shapes => Tex(Fx + "T_FxShapes.png"); static Texture2D Noise => Tex(Fx + "T_FxNoise.png");
        static Material Mat(string n, string shader, Action<Material> set) { var p = $"{Home}/M_Dread_{n}.mat"; var s = Shader.Find(shader); if (!s) throw new Exception("no shader " + shader); var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, p); } m.shader = s; set(m); EditorUtility.SetDirty(m); return m; }
        static Material Lit(string n, Texture2D tex, float smooth, Color? tint = null) => Mat(n, "Universal Render Pipeline/Lit", m => { m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", tint ?? Color.white); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0); m.SetFloat("_Cull", 0); m.doubleSidedGI = true; });
        static Material Of(string n) => AssetDatabase.LoadAssetAtPath<Material>($"{House}Materials/M_{n}.mat") is { } a && a ? a : AssetDatabase.LoadAssetAtPath<Material>($"{House}Surfaces/{n}/M_{n}.mat") is { } b && b ? b : throw new Exception("no material " + n);
        enum K { Drift, BlowIn, Rise, Drip, Swarm, Papers, Puff, Points }
        static Material AirMat(string n, K kind, Texture2D sheet, Vector4 sheetIs, Vector4 box, Vector4 flow, Vector4 size, Vector4 life, Color color, float lit = 1, float heat = 0, float additive = 0, float soft = 0.1f, float near = 0.3f, float paper = 0, float drop = 0, Vector4 turn = default) => Mat(n, "Hardscope/Dread/Air", m =>
        {
            m.SetTexture("_BaseMap", sheet); m.SetFloat("_Kind", (int)kind); m.SetVector("_Sheet", sheetIs); m.SetVector("_Box", box); m.SetVector("_Flow", flow); m.SetVector("_Size", size); m.SetVector("_Life", life); m.SetColor("_Color", color); m.SetColor("_Hot", C(1f, 0.52f, 0.13f)); m.SetColor("_Warm", C(1f, 0.23f, 0.025f)); m.SetColor("_Cool", C(0.5f, 0.045f, 0.004f)); m.SetFloat("_Lit", lit); m.SetFloat("_Heat", heat); m.SetFloat("_Additive", additive); m.SetFloat("_Soft", soft); m.SetFloat("_Near", near); m.SetFloat("_Paper", paper); m.SetFloat("_Drop", drop); m.SetVector("_Turn", turn);
        });

        // ================================================================ meshes
        static Mesh Save(string n, Mesh m) { var p = $"{Home}/SM_Dread_{n}.asset"; m.name = "SM_Dread_" + n; var old = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (old) { EditorUtility.CopySerialized(m, old); UnityEngine.Object.DestroyImmediate(m); EditorUtility.SetDirty(old); return old; } AssetDatabase.CreateAsset(m, p); return m; }
        /// <summary>n cards for the Air shader. The bounds are the space they may fill, so Unity can leave them out.</summary>
        static Mesh Cards(string name, int n, Bounds space, int seed, bool pairs = false, Vector3[] points = null)
        {
            var r = new System.Random(seed); float R() => (float)r.NextDouble(); var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var d = new Vector2[n * 4]; var t = new int[n * 6]; var s = Vector4.zero;
            for (var i = 0; i < n; i++) { if (!pairs || i % 2 == 0) s = new Vector4(R(), R(), R(), R()); var at = points != null ? points[i] : (Vector3)s; for (var k = 0; k < 4; k++) { v[i * 4 + k] = at; uv[i * 4 + k] = new Vector2(k is 1 or 2 ? 1 : 0, k > 1 ? 1 : 0); d[i * 4 + k] = new Vector2(s.w, (i + 0.5f) / n); } for (var k = 0; k < 6; k++) t[i * 6 + k] = i * 4 + new[] { 0, 1, 2, 0, 2, 3 }[k]; }
            var m = new Mesh { indexFormat = n > 16000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.vertices = v; m.uv = uv; m.uv2 = d; m.triangles = t; m.bounds = space; return Save(name, m);
        }
        /// <summary>A grid of points, f(u, v) with u and v 0..1; its normals face the side of (du x dv) times flip.</summary>
        static Mesh Grid(int nu, int nv, Func<float, float, Vector3> f, bool flip = false, Func<float, float, Color> tint = null)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>(); for (var j = 0; j <= nv; j++) for (var i = 0; i <= nu; i++) { float a = i / (float)nu, b = j / (float)nv; v.Add(f(a, b)); uv.Add(new Vector2(a, b)); c.Add(tint?.Invoke(a, b) ?? Color.white); if (i == nu || j == nv) continue; int q = j * (nu + 1) + i, w = q + nu + 1; t.AddRange(flip ? new[] { q, q + 1, w, q + 1, w + 1, w } : new[] { q, w, q + 1, q + 1, w, w + 1 }); }
            var m = new Mesh { indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetUVs(0, uv); if (tint != null) m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }
        /// <summary>Something turned on a lathe: (radius, height) from bottom to top.</summary>
        static Mesh Lathe(int sides, params Vector2[] p) { var len = p.Length - 1; return Grid(sides, len, (u, v) => { var k = p[Mathf.RoundToInt(v * len)]; var a = u * Mathf.PI * 2; return new Vector3(Mathf.Cos(a) * k.x, k.y, Mathf.Sin(a) * k.x); }); }
        static Mesh Tube(float radius, params Vector3[] p) => Grid(8, p.Length - 1, (u, v) => { var i = Mathf.RoundToInt(v * (p.Length - 1)); var way = (p[Mathf.Min(i + 1, p.Length - 1)] - p[Mathf.Max(0, i - 1)]).normalized; var q = Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.9f ? Vector3.forward : Vector3.up); var a = u * Mathf.PI * 2; return p[i] + q * new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0); }, true);
        static float Rough(float x, float y, float f, float seed = 0) => Mathf.PerlinNoise(x * f + 31 + seed, y * f + 17 + seed * 3) - 0.5f;

        // ================================================================ prefabs
        static GameObject _root; static DreadPiece _piece;
        static GameObject Child(string n, Mesh mesh, Material m, Vector3 at = default, Transform under = null, bool shadow = true, Quaternion? turn = null) { var g = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(under ? under : _root.transform, false); g.transform.localPosition = at; g.transform.localRotation = turn ?? Quaternion.identity; g.GetComponent<MeshFilter>().sharedMesh = mesh; var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveGI = ReceiveGI.LightProbes; if (m.shader.name.StartsWith("Hardscope/Dread/A") || m.shader.name.EndsWith("Beam")) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; } return g; }
        static readonly Dictionary<string, Mesh> _boxes = new();
        static GameObject Block(string n, Vector3 c, Vector3 s, Material m, Transform under = null, Quaternion? turn = null) { var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx"); var g = Child(n, cube, m, c, under, true, turn); g.transform.localScale = s; return g; }
        static Transform Pivot(string n, Vector3 at, Transform under = null) { var t = new GameObject(n).transform; t.SetParent(under ? under : _root.transform, false); t.localPosition = at; return t; }
        static Light Lamp(string n, Vector3 at, Color c, float i, float range, Transform under = null, LightType type = LightType.Point, float spot = 100, bool shadow = false) { var l = Pivot(n, at, under).gameObject.AddComponent<Light>(); l.type = type; l.color = c; l.intensity = i; l.range = range; l.spotAngle = spot; l.innerSpotAngle = spot * 0.35f; l.shadows = shadow ? LightShadows.Soft : LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime; if (type == LightType.Spot) l.transform.localRotation = Quaternion.Euler(90, 0, 0); return l; }
        static void Solid(Vector3 c, Vector3 s, string surface) { var b = _root.AddComponent<BoxCollider>(); b.center = c; b.size = s; b.sharedMaterial = CalibrationScene.Phys("S_" + surface); }
        /// <summary>A prop of the house that may move: its look without static flags and colliders.</summary>
        static Transform Prop(string name, Transform under, Vector3 at = default, Quaternion? turn = null, float scale = 1)
        {
            var path = new[] { $"{House}Props/{name}/P_{name}.prefab", $"Assets/Game/Environment/Props/{name}/P_{name}.prefab" }.First(File.Exists); var g = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), under ? under : _root.transform, false); g.name = name; g.transform.localPosition = at; g.transform.localRotation = turn ?? Quaternion.identity; g.transform.localScale = Vector3.one * scale;
            foreach (var c in g.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c); foreach (var t in g.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0); foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.receiveGI = ReceiveGI.LightProbes; return g.transform;
        }
        static void Piece(string name, DreadPiece.What what, Action make, float reach = 26)
        {
            _root = new GameObject("P_Dread_" + name); _piece = _root.AddComponent<DreadPiece>(); _piece.what = what; _piece.reach = reach; make(); _piece.live = _root.GetComponentsInChildren<Renderer>(true).Where(r => r.sharedMaterial.shader.name.StartsWith("Hardscope/Dread/")).ToArray(); PrefabUtility.SaveAsPrefabAsset(_root, $"{Home}/P_Dread_{name}.prefab"); UnityEngine.Object.DestroyImmediate(_root);
        }
        static Bounds Space(float x, float y, float z, float low = 0) => new(new Vector3(0, low + y / 2, 0), new Vector3(x, y, z));

        // ================================================================ fire
        static Material _lick, _body, _spark, _smoke;
        static void Fires()
        {
            Texture2D lick = Tex(Fx + "T_FxFlameLick.png"), flame = Tex(Fx + "T_FxFlame.png"), smoke = Tex(Fx + "T_FxSmoke.png"); _lick = AirMat("Lick", K.Rise, lick, V4(16, 5, 26, -1), V4(0.17f, 0.55f, 0.17f), V4(0.05f, 0, 0.03f, 0.05f), V4(0.55f, 0.95f, 0.85f, 1.25f), V4(0.7f, 1.2f, 1), Color.black, 0, 1.0f, 0.9f, 0.15f); _body = AirMat("Flame", K.Rise, flame, V4(16, 4, 24, -1), V4(0.10f, 0.40f, 0.10f), V4(0.03f, 0, 0.02f, 0.04f), V4(0.85f, 1.2f, 1, 1.2f), V4(0.9f, 1.4f, 1), C(0.02f, 0.015f, 0.01f), 0, 0.9f, 0.8f, 0.2f);
            _spark = AirMat("Embers", K.Rise, Shapes, V4(4, 4, 0, 0), V4(0.2f, 1.9f, 0.2f), V4(0.18f, 0, 0.1f, 0.28f), V4(0.010f, 0.022f, 0.5f, 1), V4(1.1f, 2.6f, 1), C(1f, 0.40f, 0.10f) * 7, 0, 0, 1, 0, 0.05f); _smoke = AirMat("Smoke", K.Rise, smoke, V4(8, 8, 9, -1), V4(0.14f, 2.0f, 0.14f), V4(0.10f, 0, 0.05f, 0.16f), V4(0.45f, 0.7f, 2.6f, 1), V4(3f, 5f, 1), C(0.16f, 0.155f, 0.15f, 0.42f), 1, 0, 0, 0.4f, 0.8f, 0, 0, V4(6, 10, 0));
            var weak = AirMat("SmokeThin", K.Rise, smoke, V4(8, 8, 7, -1), V4(0.05f, 2.4f, 0.05f), V4(0.09f, 0, 0.04f, 0.13f), V4(0.16f, 0.28f, 3.4f, 1.2f), V4(4f, 6f, 1), C(0.20f, 0.20f, 0.20f, 0.30f), 1, 0, 0, 0.25f, 0.6f, 0, 0, V4(6, 8, 0)); var small = AirMat("LickSmall", K.Points, lick, V4(16, 5, 25, -1), V4(1, 1, 1), default, V4(0.22f, 0.40f, 1, 1.25f), V4(1, 1, 1), Color.black, 0, 1.0f, 0.9f, 0.05f, 0.05f);
            var coal = Of("Charcoal"); var glow = Mat("Glow", "Universal Render Pipeline/Lit", m => { m.SetColor("_BaseColor", C(0.05f, 0.03f, 0.025f)); m.SetFloat("_Smoothness", 0.05f); m.Glow(C(0.42f, 0.07f, 0.008f)); });
            var burnt = Mat("Char", "Universal Render Pipeline/Lit", m => { m.SetTexture("_BaseMap", Own("Char")); m.Glow(C(0.40f, 0.07f, 0.008f), Tex(Home + "/T_DreadCharGlow.png")); m.SetFloat("_Smoothness", 0.08f); m.SetTextureScale("_BaseMap", Vector2.one); }); var wax = Mat("Wax", "Universal Render Pipeline/Lit", m => { m.SetColor("_BaseColor", C(0.42f, 0.36f, 0.27f)); m.SetFloat("_Smoothness", 0.45f); });
            Piece("BarrelFire", DreadPiece.What.Fire, () =>
            {
foreach (var r in Prop("FireBarrel", null).GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => m.name == "M_GlowEmber" ? glow : m).ToArray(); Child("Lick", Cards("FireLick", 9, Space(1.4f, 2f, 1.4f), 1), _lick, new Vector3(0, 1.10f, 0)); Child("Body", Cards("FireBody", 5, Space(1.4f, 2f, 1.4f), 2), _body, new Vector3(0, 1.22f, 0)); Child("Embers", Cards("FireEmbers", 16, Space(1.4f, 2.4f, 1.4f), 3), _spark, new Vector3(0, 1.05f, 0)); Child("Smoke", Cards("FireSmoke", 7, Space(2.2f, 3.2f, 2.2f), 4), _smoke, new Vector3(0, 1.6f, 0));
                _piece.lamp = Lamp("Fire_Light", new Vector3(0, 1.9f, 0), EmberC, 5.5f, 7) /* only the flicker: the strong light with the shadows is baked, BuildWhiteHouse.D */; _piece.loop = WhCues.BarrelFire; Solid(new Vector3(0, 0.45f, 0), new Vector3(0.52f, 0.9f, 0.52f), "Metal");
            }, 34);
            Piece("EmberBeam", DreadPiece.What.Fire, () =>
            {
                var beam = Save("Beam", Grid(24, 90, (u, v) => { var a = u * Mathf.PI * 2; var sq = 1 / Mathf.Max(Mathf.Abs(Mathf.Cos(a)), Mathf.Abs(Mathf.Sin(a))); var x = (v - 0.5f) * 2.6f; var end = Mathf.SmoothStep(0.35f, 1, Mathf.Min(v, 1 - v) * 14); var r = 0.115f * Mathf.Min(sq, 1.32f) * end * (1 + 0.55f * Rough(x, Mathf.Cos(a), 3) + 0.4f * Rough(x, Mathf.Cos(a) * 2, 9) + 0.25f * Rough(x * 3, Mathf.Cos(a) * 3, 9)); return new Vector3(x, 0.13f + 0.05f * Mathf.Sin(v * 2.4f) + Mathf.Sin(a) * r, Mathf.Cos(a) * r + 0.03f * Rough(x, 0, 2)); })); Child("Beam", beam, burnt); Child("Licks", Cards("BeamLicks", 7, new Bounds(new Vector3(0, 0.4f, 0), new Vector3(2.8f, 1.1f, 0.8f)), 5, false, new[] { new Vector3(-0.72f, 0.28f, 0.07f), new Vector3(-0.42f, 0.31f, 0.02f), new Vector3(-0.30f, 0.27f, -0.06f), new Vector3(0.12f, 0.31f, 0.08f), new Vector3(0.20f, 0.33f, -0.04f), new Vector3(0.31f, 0.29f, 0.03f), new Vector3(0.70f, 0.27f, 0.05f) }), small); Child("Smoke", Cards("BeamSmoke", 7, Space(2.2f, 3.2f, 2.2f), 6), weak, new Vector3(-0.2f, 0.3f, 0)); _piece.lamp = Lamp("Fire_Light", new Vector3(0, 0.5f, 0.12f), EmberC, 3.2f, 4.5f); Solid(new Vector3(0, 0.15f, 0), new Vector3(2.4f, 0.3f, 0.26f), "Wood");
            });
            Piece("EmberHeap", DreadPiece.What.Fire, () =>
            {
                Child("Ash", Save("Heap", Grid(44, 44, (u, v) => { float x = (u - 0.5f) * 1.05f, z = (v - 0.5f) * 1.05f, d = Mathf.Sqrt(x * x + z * z) / (0.44f * (1 + 0.7f * Rough(x, z, 2.6f))); return new Vector3(x, 0.15f * Mathf.Exp(-d * d * 2.0f) * (1 + 0.8f * Rough(x, z, 5)) + 0.035f * Mathf.Max(0, 1 - d) * (Rough(x, z, 17) + 0.5f) - 0.028f * Mathf.Min(1.4f, d), z); })), burnt); var r = new System.Random(4); for (var i = 0; i < 9; i++) { var a = i * 2.4f; var d = 0.06f + 0.30f * (float)r.NextDouble(); Block(i % 3 == 0 ? "Coal" : "Glow", new Vector3(Mathf.Cos(a) * d, 0.135f * Mathf.Exp(-d * d * 8), Mathf.Sin(a) * d), new Vector3(0.05f, 0.028f, 0.035f) * (0.7f + (float)r.NextDouble()), i % 3 == 0 ? coal : glow, null, Quaternion.Euler(r.Next(60), r.Next(360), r.Next(40))).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; }
                Child("Smoke", Cards("HeapSmoke", 5, Space(2.2f, 3.2f, 2.2f), 7), weak, new Vector3(0, 0.1f, 0)); _piece.lamp = Lamp("Fire_Light", new Vector3(0, 0.45f, 0), EmberC, 2.2f, 3.6f);
            });
            Piece("SmokeThin", DreadPiece.What.Still, () => Child("Smoke", Cards("ThinSmoke", 9, Space(2.2f, 3.2f, 2.2f), 8), weak), 34);
            Piece("CandleHeap", DreadPiece.What.Candles, () =>
            {
                var r = new System.Random(9); var tips = new List<Vector3>(); var candle = Save("Candle", Lathe(10, new Vector2(1.15f, 0), new Vector2(1f, 0.08f), new Vector2(1f, 0.93f), new Vector2(0.86f, 1f), new Vector2(0.3f, 0.95f), new Vector2(0.001f, 0.95f))); for (var i = 0; i < 9; i++) { var a = i * 2.4f; var d = 0.05f + 0.022f * i; var h = 0.05f + 0.15f * (float)r.NextDouble() * (1 - i / 14f); var at = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); var g = Child("Candle", candle, wax, at); g.transform.localScale = new Vector3(0.021f, h, 0.021f); if (i is 3 or 7) continue; tips.Add(at + Vector3.up * (h + 0.022f)); }
                Child("Pool", Save("WaxPool", Grid(40, 40, (u, v) => { float x = (u - 0.5f) * 0.62f, z = (v - 0.5f) * 0.62f, d = Mathf.Sqrt(x * x + z * z) / (0.25f * (1 + 0.6f * Rough(x, z, 7))); return new Vector3(x, 0.014f * Mathf.Clamp01(1.5f - d) - 0.006f * Mathf.Min(1.5f, d), z); })), wax); Child("Flames", Cards("CandleFlames", tips.Count, new Bounds(new Vector3(0, 0.15f, 0), new Vector3(0.7f, 0.5f, 0.7f)), 10, false, tips.ToArray()), AirMat("CandleFlame", K.Points, lick, V4(16, 5, 14, -1), V4(1, 1, 1), default, V4(0.045f, 0.06f, 1, 1.8f), V4(1, 1, 1), Color.black, 0, 2.2f, 0.9f, 0, 0.03f)); _piece.lamp = Lamp("Fire_Light", new Vector3(0, 0.75f, 0), CandleC, 1.5f, 4.6f);
            });
        }

        // ================================================================ lamps and cables
        static void Lamps()
        {
            var iron = Of("Iron"); var steel = Of("SteelDark"); var enamel = Of("EnamelGreen"); var rubber = Of("Rubber");
            Piece("LampSwing", DreadPiece.What.Swing, () =>
            {
                Block("Rose", new Vector3(0, -0.015f, 0), new Vector3(0.11f, 0.03f, 0.11f), iron); var p = Pivot("Mover", new Vector3(0, -0.03f, 0)); Child("Cord", Save("Cord", Tube(0.006f, Vector3.zero, new Vector3(0, -0.25f, 0), new Vector3(0, -0.5f, 0))), rubber, default, p); Child("Shade", Save("Shade", Lathe(28, new Vector2(0.19f, -0.13f), new Vector2(0.186f, -0.125f), new Vector2(0.14f, -0.06f), new Vector2(0.06f, -0.015f), new Vector2(0.03f, 0.02f), new Vector2(0.025f, 0.07f), new Vector2(0.001f, 0.075f))), enamel, new Vector3(0, -0.56f, 0), p, false).GetComponent<Renderer>().sharedMaterial = Mat("Enamel", "Universal Render Pipeline/Lit", m => { m.CopyPropertiesFromMaterial(enamel); m.SetFloat("_Cull", 0); m.doubleSidedGI = true; });
                _piece.glow = Child("Bulb", Save("Bulb", Lathe(14, new Vector2(0.001f, -0.045f), new Vector2(0.024f, -0.036f), new Vector2(0.034f, -0.01f), new Vector2(0.026f, 0.018f), new Vector2(0.014f, 0.045f))), Of("GlowBulb"), new Vector3(0, -0.64f, 0), p, false).GetComponent<Renderer>(); _piece.mover = p; _piece.lamp = Lamp("Dread_Light", new Vector3(0, -0.63f, 0), C(1f, 0.80f, 0.55f), 18, 8.5f, p, LightType.Spot, 128, true); Lamp("Dread_Spill", new Vector3(0, -0.75f, 0), C(1f, 0.8f, 0.55f), 1.2f, 4, p); _piece.loop = WhCues.LampSwing; _piece.loud = 0.5f;
            }, 30);
            Piece("LampDying", DreadPiece.What.Dying, () =>
            {
                Block("Mount", new Vector3(-0.55f, -0.01f, 0), new Vector3(0.12f, 0.02f, 0.1f), steel); var p = Pivot("Mover", new Vector3(-0.55f, -0.03f, 0)); p.localRotation = Quaternion.Euler(0, 9, -24); Block("Case", new Vector3(0.58f, 0, 0), new Vector3(1.22f, 0.05f, 0.15f), steel, p); foreach (var s in new[] { -1, 1 }) Block("End", new Vector3(0.58f + s * 0.58f, -0.04f, 0), new Vector3(0.03f, 0.06f, 0.09f), steel, p); _piece.glow = Child("Tube", Save("Tube", Tube(0.017f, new Vector3(0.03f, 0, 0), new Vector3(0.58f, 0, 0), new Vector3(1.13f, 0, 0))), Of("GlowTube"), new Vector3(0, -0.055f, 0), p, false).GetComponent<Renderer>();
                Child("Wire", Save("Wire", Tube(0.005f, new Vector3(0.62f, 0, 0.02f), new Vector3(0.66f, -0.12f, 0.03f), new Vector3(0.62f, -0.28f, 0.02f), new Vector3(0.56f, -0.42f, 0))), rubber); _piece.mover = p; _piece.lamp = Lamp("Dread_Light", new Vector3(0, -0.42f, 0), C(0.80f, 0.96f, 1f), 9, 8.5f);
            }, 30);
            Piece("CableSparks", DreadPiece.What.Sparks, () =>
            {
                var p = Pivot("Mover", Vector3.zero); var pts = Enumerable.Range(0, 12).Select(i => new Vector3(0.10f * Mathf.Sin(i * 0.55f) * i / 11f, -i * 0.118f, 0.05f * Mathf.Sin(i * 0.8f + 1) * i / 11f)).ToArray(); Child("Cable", Save("Cable", Tube(0.013f, pts)), rubber, default, p); var end = pts[^1]; for (var i = 0; i < 5; i++) { var q = Quaternion.Euler(0, i * 72, 0) * new Vector3(0.028f, -0.05f, 0); Child("Strand", Save("Strand" + i, Tube(0.0022f, end, end + q * 0.6f, end + q + Vector3.down * 0.02f)), Of("Bronze"), default, p); } Child("Second", Save("Cable2", Tube(0.008f, new Vector3(0.08f, 0, 0.03f), new Vector3(0.13f, -0.2f, 0.05f), new Vector3(0.09f, -0.45f, 0.02f), new Vector3(0.14f, -0.6f, 0.04f))), rubber); Block("Box", new Vector3(0.03f, -0.02f, 0.02f), new Vector3(0.2f, 0.04f, 0.14f), steel); _piece.mover = p;
            });
        }

        // ================================================================ wind and snow
        static Mesh Hanging(string n, float w, float h, float full, float bulge) => Save(n, Grid(28, 44, (u, v) => { var loose = 1 - v; return new Vector3((u - 0.5f) * w * (1 - 0.05f * loose), v * h, 0.05f + bulge * Mathf.Sin(u * Mathf.PI * full) * (0.35f + 0.65f * loose)); }, false, (u, v) => new Color(Mathf.Pow(1 - v, 0.8f), Rough(u, v, 3) + 0.5f, 0, 1)));
        static void Wind()
        {
            Material Net(string n, string tex) => Mat(n, "Hardscope/Dread/Cloth", m => { m.SetTexture("_BaseMap", Own(tex)); m.SetColor("_BaseColor", C(0.36f, 0.355f, 0.34f)); m.SetFloat("_Blow", 1.0f); m.SetFloat("_Still", 0.03f); m.SetFloat("_Translucency", 1.3f); });
            var old = Mat("DriftSnow", Of("Snow").shader.name, m => { var snow = Of("Snow"); m.CopyPropertiesFromMaterial(snow); m.shaderKeywords = snow.shaderKeywords; m.SetColor("_BaseColor", snow.GetColor("_BaseColor") * C(0.47f, 0.47f, 0.48f)); }); var plastic = Mat("PlasticSheet", "Hardscope/Dread/Cloth", m => { m.SetTexture("_BaseMap", Own("Plastic")); m.SetColor("_BaseColor", C(1.15f, 1.2f, 1.18f)); m.SetFloat("_Blow", 0.22f); m.SetFloat("_Still", 0.03f); m.SetFloat("_Smoothness", 0.62f); m.SetFloat("_Translucency", 0.8f); });
            void Curtain(string name, float h, Material net) => Piece(name, DreadPiece.What.Cloth, () => { var g = Child("Net", Hanging(name, 1.5f, h, 9, 0.030f), net); Wide(g, 1.4f); Child("Rail", Save("Rail_" + name, Tube(0.013f, new Vector3(-0.86f, h, 0.05f), new Vector3(0, h, 0.05f), new Vector3(0.86f, h - 0.05f, 0.06f))), Of("Brass")); _piece.loop = WhCues.Curtain; _piece.loud = 0.7f; }, 34);
            foreach (var (end, mat, tex) in new[] { ("", "Net", "Cloth"), ("B", "NetB", "ClothB"), ("C", "NetC", "ClothC"), ("Red", "NetRed", "ClothRed") }) { var net = Net(mat, tex); Curtain("CurtainTorn" + end, 3.55f, net); Curtain("CurtainTornLow" + end, 2.95f, net); }
            Piece("PlasticSheet", DreadPiece.What.Cloth, () => { var g = Child("Sheet", Hanging("Plastic", 1.7f, 2.5f, 5, 0.022f), plastic); Wide(g, 0.6f); Child("Rail", Save("Rail_Plastic", Tube(0.012f, new Vector3(-0.88f, 2.5f, 0.05f), new Vector3(0, 2.49f, 0.05f), new Vector3(0.88f, 2.5f, 0.05f))), Of("SteelDark")); }, 30);
            Piece("SnowIn", DreadPiece.What.Still, () =>
            {
                Child("Snow", Cards("SnowIn", 260, new Bounds(new Vector3(0, 0.4f, 1.8f), new Vector3(4, 2.8f, 4.2f)), 20), AirMat("SnowIn", K.BlowIn, Shapes, V4(4, 4, 0, 0), V4(1.3f, 1.5f, 3.6f), V4(0, 0, 0, 0.13f), V4(0.014f, 0.034f, 1, 1), V4(1.6f, 3.2f, 0.4f, 0.8f), C(0.92f, 0.95f, 1f, 0.95f), 1, 0, 0, 0.03f, 0.25f, 0, 0.8f));
                Child("Drift", Save("Drift", Grid(60, 60, (u, v) => { float x = (u - 0.5f) * 2.7f, z = v * 2.5f - 0.02f; var e = Mathf.Sqrt(x * x / 1.15f + z * z / (2.1f + 1.6f * Rough(x, 0, 1.4f))) * (1 + 0.55f * Rough(x, z, 2.1f)); var y = 0.26f * Mathf.Exp(-e * e * 2.6f) * (1 + 0.7f * Rough(x, z, 1.7f)) + 0.03f * Rough(x, z, 5) * Mathf.Clamp01(1 - e) - 0.03f * Mathf.Min(1.5f, e); return new Vector3(x, y, z); })), old, new Vector3(0, -0.8f, 0), null, false); _piece.loop = WhCues.PaneWind; _piece.loud = 0.8f;
            }, 34);
            Piece("SnowHole", DreadPiece.What.Still, () =>
            {
                Child("Snow", Cards("SnowHole", 240, new Bounds(new Vector3(0, -2.1f, 0), new Vector3(2.8f, 4.4f, 2.6f)), 21), AirMat("SnowHole", K.Drift, Shapes, V4(4, 4, 0, 0), V4(2.0f, 4.2f, 1.8f), V4(0.05f, -0.9f, 0.04f, 0.16f), V4(0.010f, 0.024f, 1, 1), V4(1, 1, 1), C(0.92f, 0.95f, 1f, 0.95f), 1, 0, 0, 0.03f, 0.25f), new Vector3(0, -4.25f, 0));
            }, 34);
            Piece("MoonBeam", DreadPiece.What.Still, () =>
            {
                var c = new List<Vector3>(); for (var i = 0; i < 8; i++) c.Add(new Vector3((i & 1) - 0.5f, (i >> 1 & 1) - 0.5f, i >> 2)); var m = new Mesh { vertices = c.ToArray(), triangles = new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 } }; m.bounds = new Bounds(new Vector3(0, -0.6f, 2.2f), new Vector3(5, 2.6f, 5.5f)); var g = Child("Beam", Save("MoonBox", m), Mat("Beam", "Hardscope/Dread/Beam", x => { x.SetColor("_Color", C(0.42f, 0.50f, 0.62f) * 0.30f); x.SetFloat("_Length", 5.6f); x.SetVector("_Panes", V4(3, 5, 0)); x.SetTexture("_Noise", Noise); })); g.transform.localScale = new Vector3(1.3f, 2.6f, 1);
            }, 40);
            Piece("MoonShaft", DreadPiece.What.Still, () => { var g = Child("Beam", AssetDatabase.LoadAssetAtPath<Mesh>($"{Home}/SM_Dread_MoonBox.asset"), Mat("Shaft", "Hardscope/Dread/Beam", x => { x.SetColor("_Color", C(0.42f, 0.50f, 0.62f) * 0.36f); x.SetFloat("_Length", 8.5f); x.SetVector("_Panes", V4(1, 1, 0)); x.SetTexture("_Noise", Noise); }), default, null, false, Quaternion.Euler(90, 0, 0)); g.transform.localScale = new Vector3(2.2f, 2.0f, 1); }, 44);
        }
        /// <summary>The wind blows it further than its mesh reaches.</summary>
        static void Wide(GameObject g, float by) { var m = g.GetComponent<MeshFilter>().sharedMesh; var b = m.bounds; b.Expand(new Vector3(0.6f, 0.2f, by * 2)); m.bounds = b; EditorUtility.SetDirty(m); }

        // ================================================================ in the air
        static void Air()
        {
            Piece("DustRoom", DreadPiece.What.Still, () => Child("Dust", Cards("Dust", 420, Space(8, 4, 8), 30), AirMat("Dust", K.Drift, Shapes, V4(4, 4, 0, 0), V4(8, 4, 8), V4(0.03f, -0.015f, 0.02f, 0.12f), V4(0.006f, 0.016f, 1, 1), V4(1, 1, 1), C(1.5f, 1.4f, 1.2f, 1f), 1, 0, 0, 0, 0.5f)), 16);
            Piece("AshRoom", DreadPiece.What.Still, () => Child("Ash", Cards("AshFall", 320, Space(8, 4, 8), 31), AirMat("AshFall", K.Drift, Tex(Fx + "T_FxDebris.png"), V4(4, 4, 0, -1), V4(8, 4, 8), V4(0.05f, -0.22f, 0.03f, 0.16f), V4(0.010f, 0.026f, 1, 1), V4(1, 1, 1), C(0.34f, 0.33f, 0.32f, 1f), 1, 0, 0, 0, 0.4f, 0, 0, V4(6, 70, 0))), 18);
            Piece("Drip", DreadPiece.What.Still, () =>
            {
                Child("Drops", Cards("Drops", 8, new Bounds(new Vector3(0, 0.5f, 0), new Vector3(0.5f, 1.05f, 0.5f)), 32, true), AirMat("Drops", K.Drip, Shapes, V4(4, 4, 0, 0), V4(0.16f, 1, 0.16f, 4), default, V4(0.012f, 0.016f, 1, 1), V4(1.7f, 3.4f, 1), C(0.80f, 0.88f, 0.95f, 0.85f), 1, 0, 0, 0, 0.1f)); Child("Wet", Save("Wet", Grid(56, 3, (u, v) => { var q = u * Mathf.PI * 2; float x = Mathf.Cos(q), z = Mathf.Sin(q); var r = v * (0.36f + 0.34f * Rough(x, z, 1.1f, 2) + 0.12f * Rough(x, z, 3.4f, 5)); return new Vector3(x * r, 0.004f - 0.003f * v * v, z * r); }, true)), Mat("Wet", "Universal Render Pipeline/Lit", m => { m.shaderKeywords = Array.Empty<string>(); m.SetFloat("_Surface", 0); m.SetFloat("_ZWrite", 1); m.SetFloat("_SrcBlend", 1); m.SetFloat("_DstBlend", 0); m.SetFloat("_Cull", 0); m.renderQueue = -1; m.SetOverrideTag("RenderType", "Opaque"); m.SetTexture("_BaseMap", null); m.SetColor("_BaseColor", C(0.030f, 0.030f, 0.032f)); m.SetFloat("_Smoothness", 0.90f); }), default, null, false); _piece.loop = WhCues.Drip; _piece.loud = 0.6f;
            }, 14);
            Piece("Papers", DreadPiece.What.Still, () => Child("Papers", Cards("Papers", 20, new Bounds(new Vector3(0, 0.25f, 0), new Vector3(3.5f, 0.7f, 3.5f)), 33), AirMat("Papers", K.Papers, Own("Paper"), V4(2, 2, 0, -1), V4(3, 1, 3), default, V4(0.30f, 0.32f, 1, 1), V4(1, 1, 1), C(0.92f, 0.90f, 0.85f), 1, 0, 0, 0, 0.05f, 1)), 24);
            Piece("Flies", DreadPiece.What.Still, () => Child("Flies", Cards("Flies", 22, new Bounds(new Vector3(0, 0.5f, 0), new Vector3(1.8f, 1.4f, 1.8f)), 34), AirMat("Flies", K.Swarm, Shapes, V4(4, 4, 0, 1), V4(1.1f, 0.9f, 1.1f), default, V4(0.007f, 0.011f, 1, 1), V4(1, 1, 1), C(0.02f, 0.02f, 0.02f), 1, 0, 0, 0, 0.1f)), 12);
        }

        // ================================================================ frights
        static float Hump(float x, float z, float cx, float cz, float rx, float rz, float h) { var d = Mathf.Sqrt((x - cx) * (x - cx) / (rx * rx) + (z - cz) * (z - cz) / (rz * rz)); return d >= 1 ? 0 : h * Mathf.Sqrt(1 - d * d); }
        static void Frights()
        {
            var linen = Lit("Sheet", Own("Sheet"), 0.12f); var white = Of("R_Joinery"); /* the worn paint of the house: clean white burns out beside a barrel */ var gold = Of("GoldLeaf"); var black = Mat("Black", "Universal Render Pipeline/Unlit", m => m.SetColor("_BaseColor", Color.black)); var walnut = Of("WalnutDark");
            // A body on its back under a sheet, head at +Z
            const int nu = 44, nv = 96; const float wide = 1.04f, longer = 2.2f; var h = new float[nu + 1, nv + 1]; float X(int i) => (i / (float)nu - 0.5f) * wide; float Z(int j) => (j / (float)nv - 0.5f) * longer;
            for (var i = 0; i <= nu; i++) for (var j = 0; j <= nv; j++) { float x = X(i), z = Z(j); var y = Mathf.Max(Hump(x, z, 0.01f, 0.80f, 0.13f, 0.16f, 0.24f), Hump(x, z, 0, 0.40f, 0.26f, 0.36f, 0.25f)); y = Mathf.Max(y, Hump(x, z, 0, 0.02f, 0.2f, 0.26f, 0.19f)); foreach (var s in new[] { -1, 1 }) { y = Mathf.Max(y, Hump(x, z, s * 0.095f, -0.36f, 0.09f, 0.45f, 0.145f)); y = Mathf.Max(y, Hump(x, z, s * 0.085f, -0.88f, 0.10f, 0.12f, 0.205f)); y = Mathf.Max(y, Hump(x, z, s * 0.29f, 0.22f, 0.065f, 0.40f, 0.12f)); } h[i, j] = y; }
            for (var pass = 0; pass < 70; pass++) { var n = new float[nu + 1, nv + 1]; for (var i = 0; i <= nu; i++) for (var j = 0; j <= nv; j++) { float a = 0; for (var q = 0; q < 4; q++) { var ii = Mathf.Clamp(i + (q == 0 ? 1 : q == 1 ? -1 : 0), 0, nu); var jj = Mathf.Clamp(j + (q == 2 ? 1 : q == 3 ? -1 : 0), 0, nv); a += h[ii, jj] * 0.25f; } n[i, j] = Mathf.Max(h[i, j], a - 0.0013f); } h = n; }
            Vector3 Lying(float u, float v) { int i = Mathf.RoundToInt(u * nu), j = Mathf.RoundToInt(v * nv); float x = X(i), z = Z(j); var y = h[i, j]; var fold = 0.012f * Mathf.Sin(x * 26 + z * 5 + 6 * Rough(x, z, 3)) * Mathf.Clamp01(y * 9) + 0.02f * Rough(x, z, 7); var rim = Mathf.Clamp01((Mathf.Abs(u - 0.5f) - 0.36f) * 7); var end = Mathf.Clamp01((Mathf.Abs(v - 0.5f) - 0.43f) * 14); return new Vector3(x * (1 + 0.22f * rim * Rough(z, 1, 2.7f)), y + 0.008f + Mathf.Max(-0.006f, fold) + 0.035f * Mathf.Max(rim, end) * Mathf.Max(0, Rough(x * 2, z * 2, 4)) + 0.014f, z + 0.16f * end * Rough(x, 2, 4)); }
            Vector3 Fallen(float u, float v) { float x = (u - 0.5f) * wide, z = (v - 0.5f) * longer; var ridge = Mathf.Pow(1 - Mathf.Abs(Rough(x, z, 2.3f, 5)) * 2, 9) * 0.09f + Mathf.Pow(1 - Mathf.Abs(Rough(z, x, 4.1f, 8)) * 2, 8) * 0.04f; var thrown = Mathf.SmoothStep(0, 1, (z - 0.05f) / 0.9f); return new Vector3(x + thrown * 0.42f, 0.012f + ridge + 0.05f * thrown * Mathf.Max(0, Rough(x, z, 5) + 0.3f), z - thrown * 0.5f); }
            Piece("SheetBody", DreadPiece.What.Body, () =>
            {
                var mesh = Grid(nu, nv, Lying); var rest = mesh.vertices; var up = rest.Select(p => { var d = new Vector2(p.x / 0.24f, (p.z - 0.45f) / 0.30f).sqrMagnitude; return Vector3.up * (0.062f * Mathf.Exp(-d * 1.2f) * Mathf.Clamp01(p.y * 9)) + Vector3.up * (0.012f * Mathf.Exp(-new Vector2(p.x / 0.15f, (p.z - 0.8f) / 0.17f).sqrMagnitude)); }).ToArray(); mesh.AddBlendShapeFrame("Breath", 100, up, null, null); var g = new GameObject("Before"); g.transform.SetParent(_root.transform, false); var s = g.AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = Save("SheetBody", mesh); s.sharedMaterial = linen; s.updateWhenOffscreen = false; s.localBounds = s.sharedMesh.bounds; _piece.before = g; _piece.after = Child("After", Save("SheetFallen", Grid(nu, nv, Fallen)), linen); _piece.after.SetActive(false);
            }, 30);
            Piece("SheetStanding", DreadPiece.What.Moves, () =>
            {
                var p = Pivot("Mover", Vector3.zero); var prof = new (float y, float x, float z)[] { (0, 0.40f, 0.34f), (0.5f, 0.33f, 0.27f), (1.0f, 0.275f, 0.21f), (1.30f, 0.255f, 0.165f), (1.43f, 0.225f, 0.14f), (1.50f, 0.13f, 0.12f), (1.56f, 0.105f, 0.118f), (1.65f, 0.103f, 0.125f), (1.72f, 0.082f, 0.10f), (1.76f, 0.045f, 0.055f), (1.772f, 0.001f, 0.001f) }; const int rings = 40;
                var mesh = Grid(56, rings, (u, v) => { var y = v * 1.772f; var k = 0; while (k < prof.Length - 2 && prof[k + 1].y < y) k++; var t = Mathf.InverseLerp(prof[k].y, prof[k + 1].y, y); var rx = Mathf.Lerp(prof[k].x, prof[k + 1].x, t); var rz = Mathf.Lerp(prof[k].z, prof[k + 1].z, t); var a = u * Mathf.PI * 2; var low = Mathf.Clamp01(1.35f - y) / 1.35f; var f = 1 + low * (0.16f * Mathf.Sin(a * 9 + 3 * Rough(y, 0, 1.3f)) + 0.10f * Mathf.Sin(a * 5 + 1.7f)) + 0.05f * Mathf.Sin(a * 14 + y * 3) * low; return new Vector3(Mathf.Cos(a) * rx * f, y, Mathf.Sin(a) * rz * f + 0.03f * (y > 1.45f ? 1 : 0)); }); mesh.uv = mesh.uv.Select(q => new Vector2(0.62f + q.x * 0.34f, 0.02f + q.y * 0.28f)).ToArray(); _piece.before = Child("Sheet", Save("SheetStanding", mesh), Lit("Dust", Own("Sheet"), 0.1f, C(0.86f, 0.85f, 0.82f)), default, p); _piece.mover = p;
            }, 30);
            Piece("SheetedMoves", DreadPiece.What.Moves, () => { var p = Pivot("Mover", Vector3.zero); _piece.before = Prop("SheetedChair", p).gameObject; _piece.mover = p; Solid(new Vector3(0, 0.45f, 0), new Vector3(0.7f, 0.9f, 0.7f), "Fabric"); }, 30);
            Piece("ChairTurns", DreadPiece.What.Moves, () => { var p = Pivot("Mover", Vector3.zero); Prop("ChairExecutive", p); _piece.mover = p; }, 30);
            Piece("ChairRocks", DreadPiece.What.Chair, () => { var p = Pivot("Mover", Vector3.zero); Prop("RockingChair", p); _piece.mover = p; }, 24); Piece("HorseRocks", DreadPiece.What.Chair, () => { var p = Pivot("Mover", Vector3.zero); Prop("RockingHorse", p); _piece.mover = p; }, 24);
            Piece("CoatsSwing", DreadPiece.What.Coats, () => { var p = Pivot("Mover", new Vector3(0, 1.62f, 0)); Prop("CoatRailFull", p, new Vector3(0, -1.62f, 0)); _piece.mover = p; Solid(new Vector3(0, 0.85f, 0), new Vector3(1.8f, 1.7f, 0.42f), "Fabric"); }, 24);
            Piece("PaintingTurns", DreadPiece.What.Painting, () =>
            {
                const float w = 0.88f, t = 1.1f; foreach (var s in new[] { -1, 1 }) { Block("Frame", new Vector3(s * (w / 2 + 0.045f), 0, 0.035f), new Vector3(0.1f, t + 0.19f, 0.07f), gold); Block("Frame", new Vector3(0, s * (t / 2 + 0.045f), 0.035f), new Vector3(w, 0.1f, 0.07f), gold); Block("Lip", new Vector3(s * (w / 2 - 0.004f), 0, 0.024f), new Vector3(0.022f, t, 0.03f), walnut); Block("Lip", new Vector3(0, s * (t / 2 - 0.004f), 0.024f), new Vector3(w, 0.022f, 0.03f), walnut); } var quad = Save("Canvas", Grid(1, 1, (u, v) => new Vector3((0.5f - u) * w, (v - 0.5f) * t, 0), false)); var uv = quad.uv; quad.uv = uv.Select(q => new Vector2(1 - q.x, q.y)).ToArray();
                var art = Of("Art_Widow"); _piece.before = Child("Before", quad, art, new Vector3(0, 0, 0.018f)); _piece.after = Child("After", quad, Mat("Gone", art.shader.name, m => { m.CopyPropertiesFromMaterial(art); m.shaderKeywords = art.shaderKeywords; m.SetTexture("_BaseMap", Own("Gone")); }), new Vector3(0, 0, 0.018f)); _piece.after.SetActive(false);
            }, 40);
            Piece("WallHands", DreadPiece.What.Hands, () =>
            {
                Child("Hole", Save("Hole", Grid(1, 1, (u, v) => new Vector3((0.5f - u) * 1.75f, 1.12f + (v - 0.5f) * 1.75f, 0.006f))), Mat("Hole", "Hardscope/Cutout", m => { m.SetTexture("_BaseMap", Own("Hole")); m.SetFloat("_Cutoff", 0.45f); m.SetFloat("_Smoothness", 0.05f); }), default, null, false); var wood = Of("H_Boards"); Block("Board", new Vector3(0.04f, 1.60f, 0.028f), new Vector3(1.62f, 0.15f, 0.025f), wood, null, Quaternion.Euler(0, 0, 5)); Block("Board", new Vector3(-0.05f, 0.70f, 0.028f), new Vector3(1.55f, 0.16f, 0.025f), wood, null, Quaternion.Euler(0, 0, -7)); Block("Board", new Vector3(-0.60f, 1.16f, 0.055f), new Vector3(0.52f, 0.14f, 0.022f), wood, null, Quaternion.Euler(0, 6, 14)); Block("Board", new Vector3(0.63f, 1.10f, 0.05f), new Vector3(0.44f, 0.15f, 0.022f), wood, null, Quaternion.Euler(0, -5, -11));
            }, 24);
            Piece("ShadowPane", DreadPiece.What.Pane, () =>
            {
                const float w = 0.92f, b = 0.42f, t = 2.12f; Child("Pane", Save("Pane", Flip(Grid(1, 1, (u, v) => new Vector3((0.5f - u) * w, b + v * (t - b), 0.030f)))), Mat("Pane", "Hardscope/Dread/Pane", m => { m.SetTexture("_Shadow", Tex(Home + "/T_DreadShadow.png")); m.SetTexture("_Noise", Noise); m.SetColor("_Light", C(0.050f, 0.064f, 0.060f)); }), default, null, false); foreach (var s in new[] { -1, 1 }) { Block("Stile", new Vector3(s * 0.505f, 1.2f, 0.028f), new Vector3(0.1f, 2.4f, 0.055f), walnut); Block("Case", new Vector3(s * 0.60f, 1.24f, 0.035f), new Vector3(0.09f, 2.48f, 0.075f), white); } Block("Rail", new Vector3(0, 0.21f, 0.028f), new Vector3(0.92f, 0.42f, 0.05f), walnut); Block("Rail", new Vector3(0, 2.26f, 0.028f), new Vector3(0.92f, 0.28f, 0.05f), walnut); Block("Head", new Vector3(0, 2.46f, 0.035f), new Vector3(1.29f, 0.1f, 0.08f), white); Block("Bar", new Vector3(0, 1.28f, 0.036f), new Vector3(0.92f, 0.035f, 0.025f), walnut); Block("Handle", new Vector3(0.47f, 1.05f, 0.085f), new Vector3(0.11f, 0.022f, 0.022f), Of("Brass"));
            }, 34);
            Piece("DoorPlanks", DreadPiece.What.Planks, () =>
            {
                var wood = Of("H_Boards"); var raw = AssetDatabase.LoadAssetAtPath<Material>(House + "Surfaces/PlankRaw/M_PlankRaw.mat"); if (!raw) raw = wood; var p = Pivot("Mover", Vector3.zero); void Plank(float x, float y, float z, float len, float turn, Material m) => Block("Plank", new Vector3(x, y, z), new Vector3(len, 0.19f, 0.035f), m, p, Quaternion.Euler(0, 0, turn)); Plank(0.05f, 0.62f, 0.03f, 2.7f, 3, wood); Plank(-0.08f, 1.12f, 0.035f, 2.75f, -5, raw); Plank(0.04f, 1.50f, 0.075f, 2.6f, 8, wood); Plank(-0.03f, 2.02f, 0.035f, 2.7f, -2, raw); Plank(0.1f, 2.38f, 0.04f, 2.5f, 4, wood); Block("Prop", new Vector3(0.42f, 0.86f, 0.52f), new Vector3(0.10f, 1.95f, 0.10f), raw, p, Quaternion.Euler(-28, 0, 0));
                _piece.mover = p; var foot = Pivot("Case", new Vector3(-0.78f, 0, 0.70f)); foot.localRotation = Quaternion.Euler(0, 12, 0); var lid = Pivot("Lid", Vector3.zero, foot); var hide = Of("LeatherOxblood"); Block("Case", new Vector3(0, 0.21f, -0.09f), new Vector3(0.62f, 0.42f, 0.18f), hide, lid); Block("Seam", new Vector3(0, 0.21f, -0.09f), new Vector3(0.628f, 0.428f, 0.012f), walnut, lid); foreach (var s in new[] { -1, 1 }) { Block("Lock", new Vector3(s * 0.18f, 0.425f, -0.09f), new Vector3(0.05f, 0.012f, 0.05f), Of("Brass"), lid); Block("Grip", new Vector3(s * 0.07f, 0.44f, -0.09f), new Vector3(0.015f, 0.04f, 0.02f), hide, lid); } Block("Grip", new Vector3(0, 0.465f, -0.09f), new Vector3(0.155f, 0.016f, 0.024f), hide, lid); _piece.after = lid.gameObject;
            }, 30);
            Piece("DoorAjar", DreadPiece.What.Door, () =>
            {
                Child("Dark", Save("Dark", Grid(1, 1, (u, v) => new Vector3((0.5f - u) * 1.02f, v * 2.42f, 0.006f))), black, default, null, false); foreach (var s in new[] { -1, 1 }) Block("Case", new Vector3(s * 0.565f, 1.24f, 0.045f), new Vector3(0.11f, 2.48f, 0.09f), white); Block("Head", new Vector3(0, 2.48f, 0.045f), new Vector3(1.24f, 0.12f, 0.1f), white); var p = Pivot("Mover", new Vector3(-0.5f, 0.01f, 0.055f)); var leaf = Prop("DoorLeafMahogany", p, new Vector3(0.5f, 0, 0)); leaf.localScale = new Vector3(1, 2.4f / 2.6f, 1);
                /* without polish, as the doors one buys (BuildWhiteHouse.Smoked): it stands beside the barrel, whose fire lay white on its panels */ foreach (var r in leaf.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, m => m && AssetDatabase.LoadAssetAtPath<Material>($"Assets/Game/Maps/WhiteHouse/Materials/M_H_Leaf{m.name[2..]}.mat") is { } dull ? dull : m);
                p.localRotation = Quaternion.Euler(0, -13, 0); _piece.mover = p;
            }, 30);
        }
        static Mesh Flip(Mesh m) { m.uv = m.uv.Select(q => new Vector2(1 - q.x, q.y)).ToArray(); return m; }

        // ================================================================ what nobody places
        static void Kit()
        {
            const string p = "Assets/Game/Zombies/Resources/Zm/DreadKit.asset"; var k = AssetDatabase.LoadAssetAtPath<DreadKit>(p); if (!k) { k = ScriptableObject.CreateInstance<DreadKit>(); AssetDatabase.CreateAsset(k, p); }
            k.cards = Cards("Breath", 10, new Bounds(new Vector3(0, 0, 0.4f), new Vector3(1.2f, 1.2f, 1.6f)), 40); k.flakes = Cards("Flakes", 7000, new Bounds(Vector3.zero, Vector3.one * 100), 41); k.breath = AirMat("Breath", K.Puff, Tex(Fx + "T_FxSteam.png"), V4(16, 4, 0, -1), V4(0.10f, 0.08f, 0.55f), V4(0, 0.05f, 0, 0), V4(0.022f, 0.040f, 2.8f, 1), V4(1.0f, 1.5f, 0.8f), C(0.75f, 0.80f, 0.86f, 0.07f), 1, 0, 0, 0.1f, 0.18f, 0, 0, V4(6, 20, 0)); k.grains = Cards("Grains", 80, new Bounds(new Vector3(0, 0, 1.5f), new Vector3(0.8f, 0.8f, 3.4f)), 42);
            k.sand = AirMat("Sand", K.Puff, Shapes, V4(4, 4, 0, 0), V4(0.16f, 0.16f, 3.6f), default, V4(0.009f, 0.020f, 1, 2.6f), V4(1.0f, 1.9f, 1), C(0.80f, 0.76f, 0.68f, 0.95f), 0.55f, 0, 0, 0, 0.2f); k.haze = AirMat("Haze", K.Puff, Tex(Fx + "T_FxWisp.png"), V4(8, 8, 0, -1), V4(0.22f, 0.22f, 1.5f), default, V4(0.05f, 0.09f, 2.6f, 2.8f), V4(1.8f, 3.2f, 0.6f), C(0.72f, 0.69f, 0.62f, 0.05f), 0.6f, 0, 0, 0.15f, 0.3f, 0, 0, V4(6, 16, 0)); k.snow = Mat("Snow", "Hardscope/Dread/Snow", m => m.SetTexture("_Shapes", Shapes)); EditorUtility.SetDirty(k);
        }
    }
}
