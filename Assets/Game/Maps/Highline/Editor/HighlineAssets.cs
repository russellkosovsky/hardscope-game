using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Turns what Tools/maps/highline made (models, city and netting textures, signs) into materials and prefabs. Everything else is borrowed from Drydock and the shared folders.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.HighlineAssets.Build
    /// </summary>
    public static class HighlineAssets
    {
        public const string Dir = "Assets/Game/Maps/Highline"; const string Lent = "Assets/Game/Maps/Drydock";

        [MenuItem("Hardscope/Maps/Highline Assets")]
        public static void Build()
        {
            AssetDatabase.Refresh(); foreach (var f in Directory.GetFiles(Dir + "/Textures").Concat(Directory.GetFiles(Dir + "/Decals")).Where(f => f.EndsWith(".png") || f.EndsWith(".jpg"))) Texture(f.Replace('\\', '/'));
            Materials(); foreach (var f in Directory.GetFiles(Dir + "/Models", "SM_*.fbx")) Model(Path.GetFileNameWithoutExtension(f).Substring(3)); Decals(); LookBuilder.Highline(); AssetDatabase.SaveAssets(); Debug.Log("[HS] highline assets built");
        }

        static void Texture(string path)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path); if (!ti) { Debug.LogError("[HS] not a texture " + path); return; } var decal = path.Contains("/D_"); var alpha = path.EndsWith(".png");
            ti.sRGBTexture = true; ti.anisoLevel = 8; ti.streamingMipmaps = !decal; var most = path.EndsWith("D_Traces.png") || path.EndsWith("D_Trades.png") || path.EndsWith("T_Papers_BC.jpg") ? 2048 : 1024; ti.maxTextureSize = most; ti.alphaIsTransparency = alpha; ti.wrapMode = decal ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; ti.npotScale = TextureImporterNPOTScale.ToNearest;
            var ps = ti.GetPlatformTextureSettings("Standalone"); ps.overridden = true; ps.maxTextureSize = most; ps.format = TextureImporterFormat.BC7; ti.SetPlatformTextureSettings(ps); if (EditorUtility.IsDirty(ti)) ti.SaveAndReimport();
        }
        static Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/Textures/{n}");
        /// <summary>This map's material of that name, or Drydock's.</summary>
        public static Material Mat(string n) { foreach (var d in new[] { Dir, Lent }) if (AssetDatabase.LoadAssetAtPath<Material>($"{d}/Materials/M_{n}.mat") is { } m && m) return m; return null; }
        public static Material Decal(string n) { foreach (var d in new[] { Dir, Lent }) if (AssetDatabase.LoadAssetAtPath<Material>($"{d}/Decals/M_D_{n}.mat") is { } m && m) return m; return null; }
        static Material Lit(string n, Color c, float metal, float smooth) { var m = PropBuilder.Load(Dir + "/Materials", "M_" + n); m.shader = Shader.Find("Universal Render Pipeline/Lit"); foreach (var t in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" }) m.SetTexture(t, null); m.shaderKeywords = System.Array.Empty<string>(); m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); m.enableInstancing = true; EditorUtility.SetDirty(m); return m; }
        static void Materials()
        {
            Directory.CreateDirectory(Dir + "/Materials"); Lit("LampRed", new Color(0.38f, 0.008f, 0.004f), 0, 0.6f).Glow(new Color(1f, 0.02f, 0.01f) * 1.7f); Lit("LampWork", new Color(0.5f, 0.45f, 0.38f), 0, 0.6f).Glow(new Color(1f, 0.90f, 0.74f) * 8);
            Lit("HiVisOrange", new Color(0.80f, 0.16f, 0.015f), 0, 0.2f); Lit("HiVisYellow", new Color(0.50f, 0.68f, 0.03f), 0, 0.2f); Lit("HiVisTape", new Color(0.62f, 0.64f, 0.64f), 0, 0.55f); Lit("Papers", Color.white, 0, 0.22f).SetTexture("_BaseMap", T("T_Papers_BC.jpg")); Clear(Lit("WeldCurtain", new Color(0.42f, 0.10f, 0.005f, 0.94f), 0, 0.1f));
            Lit("RebarRust", new Color(0.20f, 0.105f, 0.065f), 0.45f, 0.30f); Lit("BagWhite", new Color(0.60f, 0.60f, 0.57f), 0, 0.22f); Lit("BagBlue", new Color(0.05f, 0.11f, 0.32f), 0, 0.25f); Lit("TarpBlue", new Color(0.03f, 0.15f, 0.44f), 0, 0.14f); Lit("BoardGrey", new Color(0.52f, 0.52f, 0.49f), 0, 0.12f);
            Material Of(string n, string folder, string surface, Color tint) { var m = WorldMaterials.Make($"{Dir}/Materials/M_{n}.mat", AssetDatabase.LoadAssetAtPath<Material>($"{folder}/Surfaces/{surface}/M_{surface}.mat"), WorldMaterials.Mapping.UV, 2); m.SetColor("_BaseColor", tint); m.SetFloat("_Macro", 0.5f); EditorUtility.SetDirty(m); return m; }
            Lit("PaintYellowBeam", new Color(0.60f, 0.40f, 0.055f), 0, 0.32f); Of("BlockPlain", "Assets/Game/Environment", "ConcreteWorn", new Color(0.86f, 0.86f, 0.84f));
        }
        /// <summary>City, traffic, lamps: the map's own shaders. Every build makes these materials anew, without -hsAssets.</summary>
        public static Material Far(string n, string shader) { var m = PropBuilder.Load(Dir + "/Materials", "M_" + n); m.shader = Shader.Find("Hardscope/Highline/" + shader); m.shaderKeywords = System.Array.Empty<string>(); m.SetTexture("_WorldNoise", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Rendering/Textures/T_WorldNoise.png")); if (m.HasProperty("_SkyMap")) m.SetTexture("_SkyMap", AssetDatabase.LoadAssetAtPath<Cubemap>(Dir + "/Sky/T_Sky_Highline.hdr")); EditorUtility.SetDirty(m); return m; }
        /// <summary>Cloth in the wind; clear = seen through like a net, drawn after everything solid and without a shadow.</summary>
        public static Material Cloth(string n, Color tint, Texture2D map, float sway, float speed, float lift, Color through, bool clear = false)
        {
            var m = Far(n, "Cloth"); m.SetColor("_BaseColor", tint); m.SetTexture("_BaseMap", map); m.SetFloat("_Wind", sway); m.SetFloat("_Speed", speed); m.SetFloat("_Lift", lift); m.SetColor("_Through", through); m.SetFloat("_Smoothness", clear ? 0.12f : 0.24f); m.doubleSidedGI = true; m.SetFloat("_Clear", clear ? 1 : 0); m.SetFloat("_Src", clear ? 5 : 1); m.SetFloat("_Dst", clear ? 10 : 0); m.SetFloat("_ZWrite", clear ? 0 : 1); m.renderQueue = clear ? 3000 : 2000; m.SetOverrideTag("RenderType", clear ? "Transparent" : "Opaque");
            if (clear) m.EnableKeyword("_CLEAR"); foreach (var p in new[] { "DepthOnly", "DepthNormals", "ShadowCaster" }) m.SetShaderPassEnabled(p, !clear); return m;
        }
        public static Material Sheeting() { AssetDatabase.Refresh(); Texture(Dir + "/Textures/T_Tarp_BC.jpg"); var m = Cloth("TarpLoose", Color.white, T("T_Tarp_BC.jpg"), 0.75f, 0.9f, 0.22f, new Color(0.05f, 0.10f, 0.17f)); m.SetTextureScale("_BaseMap", Vector2.one / 2f); return m; }
        public static Material Netting() { var m = Cloth("Net", Color.white, T("T_Net_BC.png"), 0.42f, 1, 0.1f, new Color(0.05f, 0.17f, 0.11f), true); m.SetTextureScale("_BaseMap", Vector2.one / 2f); return m; }
        /// <summary>Seen through, from both sides, without a shadow.</summary>
        static void Clear(Material net)
        {
            net.SetFloat("_Surface", 1); net.SetFloat("_Blend", 0); net.SetInt("_SrcBlend", 5); net.SetInt("_DstBlend", 10); net.SetInt("_SrcBlendAlpha", 1); net.SetInt("_DstBlendAlpha", 10); net.SetInt("_ZWrite", 0); net.SetFloat("_Cull", 0); net.doubleSidedGI = true; net.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); net.SetOverrideTag("RenderType", "Transparent"); net.renderQueue = 3000; net.SetShaderPassEnabled("DepthOnly", false); net.SetShaderPassEnabled("ShadowCaster", false);
        }

        // ---------------------------------------------------------------- models
        static readonly HashSet<string> Thin = new() { "Crane", "FarCrane", "Frame", "Bridge", "Scaffold", "Hoist", "Starters", "SlabBars", "RebarBundle", "WorkLight", "Curtain", "PumpPipe", "GlassRack", "CoreForm", "CanopyTarp", "CanopySheet", "PlanTable", "GearHooks", "Jacket", "GasCart", "WeldBench", "WeldScreen", "LongGoods", "LunchBench" };
        static void Model(string n)
        {
            var fbx = $"{Dir}/Models/SM_{n}.fbx"; var baked = !Thin.Contains(n); var mi = (ModelImporter)AssetImporter.GetAtPath(fbx); mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None; mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.isReadable = false; mi.importCameras = mi.importLights = false; mi.addCollider = false; mi.useFileScale = true; mi.generateSecondaryUV = baked;
            foreach (var s in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<GameObject>().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>()).SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.name).Concat(mi.GetExternalObjectMap().Keys.Select(k => k.name)).Distinct().ToArray()) { var name = s.StartsWith("M_") ? s.Substring(2) : s; var m = Mat(name); if (m) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), s), m); else Debug.LogError($"[HS] {n} wants a material called {s}"); }
            mi.SaveAndReimport();
            var root = new GameObject("P_" + n); var vis = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx)); vis.transform.SetParent(root.transform, false); vis.name = "Mesh"; Object.DestroyImmediate(vis.GetComponent<LODGroup>()); vis.transform.localRotation = Quaternion.Euler(0, 180, 0) * vis.transform.localRotation; // Blender x,y,z arrives as -x,z,-y
            var rs = vis.GetComponentsInChildren<MeshRenderer>().OrderBy(r => r.name).ToArray(); foreach (var r in rs) { r.receiveGI = baked ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes; r.scaleInLightmap = 0.6f; }
            var big = n is "Crane" or "Frame" or "Bridge" or "Scaffold" or "CoreForm"; if (rs.Length > 1) { var lod = root.AddComponent<LODGroup>(); lod.fadeMode = LODFadeMode.None; lod.SetLODs(new[] { new LOD(big ? 0.35f : 0.14f, new Renderer[] { rs[0] }), new LOD(big ? 0.001f : 0.008f, new Renderer[] { rs[1] }) }); lod.RecalculateBounds(); }
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, baked ? (StaticEditorFlags)~0 : (StaticEditorFlags)~0 & ~StaticEditorFlags.ContributeGI & ~StaticEditorFlags.OccluderStatic);
            void Col(Vector3 at, Vector3 size, string s, float yaw = 0, float pitch = 0) { var o = root; if (yaw != 0 || pitch != 0) { o = new GameObject("Col") { isStatic = true }; o.transform.SetParent(root.transform, false); o.transform.localPosition = at; o.transform.localRotation = Quaternion.Euler(pitch, yaw, 0); at = Vector3.zero; } var c = o.AddComponent<BoxCollider>(); c.center = at; c.size = size; c.sharedMaterial = CalibrationScene.Phys("S_" + s); }
            switch (n)
            {
                case "WallForm": Col(new Vector3(0, 1.38f, 0.15f), new Vector3(2.4f, 2.76f, 0.36f), "Wood"); foreach (var x in new[] { -0.8f, 0.8f }) Col(new Vector3(x, 1.15f, 1.02f), new Vector3(0.08f, 0.08f, 2.6f), "Metal", 0, 57); break;
                case "BeamStack": Col(new Vector3(0, 0.51f, 0), new Vector3(3.95f, 1.02f, 1.22f), "Wood"); break;
                case "RebarBundle": Col(new Vector3(0, 0.25f, 0), new Vector3(5.7f, 0.5f, 1.2f), "Metal"); break;
                case "CanopyTarp": Col(new Vector3(0, 2.83f, 1.25f), new Vector3(11.2f, 0.06f, 2.7f), "Fabric", 0, -10.6f); break;
                case "CanopySheet": Col(new Vector3(0, 2.83f, 1.25f), new Vector3(11.2f, 0.06f, 2.8f), "Metal", 0, 8.8f); break;
                case "PlanTable": Col(new Vector3(0, 0.45f, 0.5f), new Vector3(2.2f, 0.92f, 1f), "Wood"); break;
                case "BlockRow": Col(new Vector3(-0.15f, 0.53f, 0), new Vector3(2.35f, 1.06f, 0.24f), "Concrete"); break;
                case "GasCart": Col(new Vector3(0, 0.5f, 0.05f), new Vector3(0.6f, 1f, 0.4f), "Metal"); break;
                case "WeldBench": Col(new Vector3(0, 0.45f, 0.36f), new Vector3(1.7f, 0.9f, 0.72f), "Metal"); break;
                case "LongGoods": Col(new Vector3(0, 0.5f, 0.28f), new Vector3(5.3f, 1f, 0.55f), "Metal"); break;
                case "LunchBench": Col(new Vector3(0, 0.22f, 0.19f), new Vector3(2.3f, 0.44f, 0.36f), "Wood"); break;
                case "BigBag": Col(new Vector3(0, 0.55f, 0), new Vector3(1.04f, 1.1f, 1.04f), "Sand"); break;
                case "BlockPallet": Col(new Vector3(0, 0.55f, 0), new Vector3(1.2f, 1.09f, 1f), "Concrete"); break;
                case "BoardStack": Col(new Vector3(0, 0.48f, 0), new Vector3(2.6f, 0.97f, 1.34f), "Plaster"); break;
                case "CoreForm": foreach (var x in new[] { -3.0f, 3.0f }) Col(new Vector3(x, 10.1f, 0), new Vector3(0.3f, 2.8f, 9.6f), "Wood"); foreach (var z in new[] { -4.75f, 4.75f }) Col(new Vector3(0, 10.1f, z), new Vector3(6f, 2.8f, 0.3f), "Wood"); Col(new Vector3(0, 7.68f, 0), new Vector3(8.2f, 0.1f, 11.7f), "Wood"); break;
                case "Skip": Col(new Vector3(0, 0.78f, 0), new Vector3(1.32f, 1.56f, 1.32f), "Metal"); break;
                case "PowerBox": Col(new Vector3(0, 0.72f, 0), new Vector3(0.76f, 1.44f, 0.42f), "Metal"); break;
                case "SiteToilet": Col(new Vector3(0, 1.15f, 0), new Vector3(1.12f, 2.3f, 1.16f), "Metal"); break;
                case "GlassRack": Col(new Vector3(0, 1.1f, 0), new Vector3(2.5f, 2.2f, 1.0f), "Glass"); break;
                case "Curtain": Col(new Vector3(0, 1.8f, 0), new Vector3(3f, 3.6f, 0.1f), "Glass"); break;
                case "WorkLight": Col(new Vector3(0, 1.0f, 0), new Vector3(0.12f, 2.0f, 0.12f), "Metal"); break;
            }
            Directory.CreateDirectory($"{Dir}/Props/{n}"); PrefabUtility.SaveAsPrefabAsset(root, $"{Dir}/Props/{n}/P_{n}.prefab"); Object.DestroyImmediate(root);
        }

        static void Decals()
        {
            foreach (var f in Directory.GetFiles(Dir + "/Decals", "D_*.png")) { var n = Path.GetFileNameWithoutExtension(f); var m = PropBuilder.Load(Dir + "/Decals", "M_" + n, "Shader Graphs/Decal"); m.shader = Shader.Find("Shader Graphs/Decal"); m.SetTexture("Base_Map", AssetDatabase.LoadAssetAtPath<Texture2D>(f.Replace('\\', '/'))); m.SetFloat("Normal_Blend", 0); m.enableInstancing = true; EditorUtility.SetDirty(m); }
        }
    }
}
