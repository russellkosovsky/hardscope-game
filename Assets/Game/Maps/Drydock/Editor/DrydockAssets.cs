using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Turns what Tools/maps/drydock made (container and structure FBX, atlases, decals, sky) into materials and prefabs.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.DrydockAssets.Build
    /// </summary>
    public static class DrydockAssets
    {
        public const string Dir = "Assets/Game/Maps/Drydock";
        static readonly Dictionary<string, string> Wear = new() { ["Blue"] = "A", ["Green"] = "A", ["White"] = "A", ["Orange"] = "B", ["Grey"] = "B", ["Rust"] = "B" };

        [MenuItem("Hardscope/Maps/Drydock Assets")]
        public static void Build()
        {
            AssetDatabase.Refresh(); if (ScenarioRunner.Arg("-hsAssets", "2") == "2") PropBuilder.BuildAll(); // everyone's props: slow, only when one changed
            foreach (var f in Directory.GetFiles(Dir + "/Containers", "T_*").Concat(Directory.GetFiles(Dir + "/Decals", "*_*.*")).Where(f => f.EndsWith(".png") || f.EndsWith(".jpg"))) Texture(f.Replace('\\', '/'));
            Texture(Dir + "/Surfaces/Grating/T_Grating_BC.png"); Materials(); Wheel(); Containers();
            foreach (var f in Directory.GetFiles(Dir + "/Models", "SM_*.fbx")) Model(Path.GetFileNameWithoutExtension(f).Substring(3)); Decals(); AssetDatabase.SaveAssets(); Debug.Log("[HS] drydock assets built");
        }

        /// <summary>Only these models with their materials (-hsModels Chassis,TruckWheelA), without touching anything else.</summary>
        public static void Some(string models) { AssetDatabase.Refresh(); if (models.Contains("TruckWheel")) Wheel(); foreach (var n in models.Split(',')) Model(n); AssetDatabase.SaveAssets(); Debug.Log("[HS] built " + models); }
        static void Wheel()
        {
            var t = Dir + "/Models/T_TruckWheel_"; foreach (var x in new[] { "BC.jpg", "MAS.png", "N.png" }) Texture(t + x); var m = Plain("TruckWheel", Color.white, 1, 1); m.SetTexture("_BaseMap", T(t + "BC.jpg")); m.SetTexture("_BumpMap", T(t + "N.png")); m.EnableKeyword("_NORMALMAP"); m.SetTexture("_MetallicGlossMap", T(t + "MAS.png")); m.SetTexture("_OcclusionMap", T(t + "MAS.png")); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP");
        }

        static void Texture(string path)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path); if (!ti) { Debug.LogError("[HS] not a texture " + path); return; } var n = Path.GetFileNameWithoutExtension(path); var normal = n.EndsWith("_N"); var decal = n.StartsWith("D_");
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; ti.sRGBTexture = decal || n.EndsWith("_BC"); ti.anisoLevel = 8; ti.streamingMipmaps = !decal; ti.maxTextureSize = 2048; ti.alphaIsTransparency = decal || n.StartsWith("T_Grating"); ti.wrapMode = decal ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; ti.npotScale = TextureImporterNPOTScale.ToNearest; ti.mipMapsPreserveCoverage = n.StartsWith("T_Grating"); ti.alphaTestReferenceValue = 0.4f;
            var ps = ti.GetPlatformTextureSettings("Standalone"); ps.overridden = true; ps.maxTextureSize = decal || path.Contains("/Containers/") && n.EndsWith("_MAS") ? 1024 : 2048; ps.format = normal || n.EndsWith("_INK") ? TextureImporterFormat.BC5 : path.EndsWith(".jpg") ? TextureImporterFormat.DXT1 : TextureImporterFormat.BC7; ti.SetPlatformTextureSettings(ps); if (EditorUtility.IsDirty(ti)) ti.SaveAndReimport();
        }
        static Texture2D T(string p) => AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        static string M(string n) => $"{Dir}/Materials/M_{n}.mat";
        public static Material Mat(string n) => AssetDatabase.LoadAssetAtPath<Material>(M(n));
        static Material Surf(string n) => AssetDatabase.LoadAssetAtPath<Material>($"{Dir}/Surfaces/{n}/M_{n}.mat");

        static void Materials()
        {
            Directory.CreateDirectory(Dir + "/Materials");
            // Painted steel: world shader for its edge wear, driven by the vertex colours the Blender models carry on their bevels.
            foreach (var n in new[] { "PaintYellow", "PaintYellowWorn", "PaintBlueGrey", "PaintRed", "HullBlack", "HullRed", "PaintWhite", "PaintGreen", "PaintOrangeRack", "PaintRackBlue" }) WorldMaterials.Make(M(n), Surf(n), WorldMaterials.Mapping.UV, 2).Worn(new Color(0.30f, 0.24f, 0.20f), 0.6f, 0.45f);
            foreach (var n in new[] { "Galvanised", "ConcreteCast", "PlanksGrey", "ChequerPlate" }) WorldMaterials.Make(M(n), Surf(n), WorldMaterials.Mapping.UV, 2);
            WorldMaterials.Make(M("Floor"), Surf("PlywoodWorn"), WorldMaterials.Mapping.UV, 1);
            Plain("SteelBare", new Color(0.23f, 0.215f, 0.20f), 0.85f, 0.48f); Plain("Rubber", new Color(0.022f, 0.022f, 0.024f), 0, 0.42f); Plain("WindowDark", new Color(0.02f, 0.026f, 0.03f), 0, 0.93f); Plain("SignCrane", new Color(0.55f, 0.55f, 0.52f), 0, 0.35f); Plain("Gull", new Color(0.62f, 0.62f, 0.60f), 0, 0.2f); Plain("RopeHemp", new Color(0.30f, 0.23f, 0.14f), 0, 0.12f); Plain("Tar", new Color(0.018f, 0.018f, 0.018f), 0, 0.55f);
            // Everything from 300 m on is one mesh with its own shader (DrydockFar.cs, Shaders/Far.shader); it knows the sky, so its haze has the right colour on every side.
            var far = PropBuilder.Load(Dir + "/Materials", "M_Far"); far.shader = Shader.Find("Hardscope/Drydock/Far"); far.shaderKeywords = System.Array.Empty<string>(); far.SetTexture("_WorldNoise", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Rendering/Textures/T_WorldNoise.png")); far.SetTexture("_SkyMap", AssetDatabase.LoadAssetAtPath<Cubemap>(Dir + "/Sky/T_Sky_Drydock.exr")); EditorUtility.SetDirty(far);
            // Silos, their tower and conveyor, and the numbers of the neighbours' sheds: one picture (Tools/maps/drydock/silos.py)
            Texture(Dir + "/Models/T_Terminal_BC.jpg"); Plain("Terminal", Color.white, 0, 0.18f).SetTexture("_BaseMap", T(Dir + "/Models/T_Terminal_BC.jpg")); Plain("BackDark", new Color(0.045f, 0.043f, 0.042f), 0, 0.25f);
            WorldMaterials.Make(M("BackCrane"), Surf("PaintBlueGrey"), WorldMaterials.Mapping.UV, 2, null, m => { m.SetTextureScale("_BaseMap", Vector2.one / 6); m.SetFloat("_Macro", 0.9f); }); Plain("BackPale", new Color(0.42f, 0.40f, 0.37f), 0, 0.25f); Plain("LampTail", new Color(0.30f, 0.012f, 0.010f), 0, 0.7f);
            Plain("Hinterland", new Color(0.09f, 0.085f, 0.08f), 0, 0.35f);
            var hz = Plain("Hazard", Color.white, 0, 1); hz.SetTexture("_BaseMap", T(Dir + "/Decals/T_Hazard_BC.jpg")); hz.SetTexture("_MetallicGlossMap", T(Dir + "/Decals/T_Hazard_MAS.png")); hz.EnableKeyword("_METALLICSPECGLOSSMAP"); hz.SetTextureScale("_BaseMap", Vector2.one * 2);
            Glow("LampSodium", new Color(1f, 0.52f, 0.08f), 2.1f); Glow("LampTube", new Color(0.86f, 0.95f, 1f), 9); Glow("LampWarm", new Color(1f, 0.72f, 0.42f), 7);
            // the shed lamp with a dead bulb: the same picture without its glow
            var bulb = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Environment/Props/HangingLamp/M_HangingLamp_0.mat"); var off = PropBuilder.Load(Dir + "/Materials", "M_HangingLampOff"); off.shader = bulb.shader; off.CopyPropertiesFromMaterial(bulb); off.SetColor("_EmissionColor", Color.black); off.SetTexture("_EmissionMap", null); off.DisableKeyword("_EMISSION"); off.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; EditorUtility.SetDirty(off);
            // the same cover, bleached by the sun: the shared one is a black hole in the shade
            var cover = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Environment/Props/CoveredCar/M_CoveredCar.mat"); var pale = PropBuilder.Load(Dir + "/Materials", "M_CarCoverPale"); pale.shader = cover.shader; pale.CopyPropertiesFromMaterial(cover); pale.SetColor("_BaseColor", new Color(2.6f, 2.5f, 2.3f)); EditorUtility.SetDirty(pale);
            var gl = Plain("Glass", new Color(0.55f, 0.60f, 0.58f, 0.30f), 0, 0.93f); Transparent(gl); var dg = Plain("GlassDirty", new Color(0.62f, 0.58f, 0.48f, 0.52f), 0, 0.62f); Transparent(dg);
            var gr = WorldMaterials.Cutout(M("Grating"), T(Dir + "/Surfaces/Grating/T_Grating_BC.png")); gr.SetTextureScale("_BaseMap", Vector2.one / 0.4f); gr.SetFloat("_Metallic", 0.5f); gr.SetFloat("_Smoothness", 0.45f); gr.SetFloat("_Cutoff", 0.4f);
            WorldMaterials.Water(M("Water")).SetFloat("_Swell", 0.02f);
        }
        static Material Plain(string n, Color c, float metal, float smooth) { var m = PropBuilder.Load(Dir + "/Materials", "M_" + n); m.shader = Shader.Find("Universal Render Pipeline/Lit"); m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); m.enableInstancing = true; EditorUtility.SetDirty(m); return m; }
        static void Glow(string n, Color c, float power) => Plain(n, c * 0.5f, 0, 0.6f).Glow(c * power);
        static void Transparent(Material m) { m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetInt("_SrcBlend", 5); m.SetInt("_DstBlend", 10); m.SetInt("_SrcBlendAlpha", 1); m.SetInt("_DstBlendAlpha", 10); m.SetInt("_ZWrite", 0); m.SetFloat("_Cull", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; m.SetShaderPassEnabled("ShadowCaster", false); m.SetShaderPassEnabled("DepthOnly", false); }

        // ---------------------------------------------------------------- models
        static ModelImporter Import(string fbx, System.Func<string, Material> map, bool lightmap)
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(fbx); mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None; mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.isReadable = false; mi.importCameras = mi.importLights = false; mi.addCollider = false; mi.useFileScale = true;
            mi.generateSecondaryUV = lightmap; mi.secondaryUVMarginMethod = ModelImporterSecondaryUVMarginMethod.Calculate; mi.secondaryUVMinLightmapResolution = 16; mi.secondaryUVMinObjectScale = 1;
            foreach (var n in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<GameObject>().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>()).SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.name).Concat(mi.GetExternalObjectMap().Keys.Select(k => k.name)).Distinct().ToArray()) { var m = map(n); if (m) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), m); }
            mi.SaveAndReimport(); return mi;
        }
        static GameObject Rig(string name, string fbx, float[] heights, bool lightmap, float lmScale)
        {
            var root = new GameObject(name); var vis = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx)); vis.transform.SetParent(root.transform, false); vis.name = "Mesh"; Object.DestroyImmediate(vis.GetComponent<LODGroup>());
            vis.transform.localRotation = Quaternion.Euler(0, 180, 0) * vis.transform.localRotation; // Blender x,y,z arrives as -x,z,-y; turn it so model space equals map space
            var rs = vis.GetComponentsInChildren<MeshRenderer>().OrderBy(r => r.name).ToArray(); foreach (var r in rs) { r.receiveGI = lightmap ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes; r.scaleInLightmap = r.name.EndsWith("LOD0") || rs.Length == 1 ? lmScale : lmScale * 0.45f; }
            if (rs.Length > 1) { var lod = root.AddComponent<LODGroup>(); lod.fadeMode = LODFadeMode.None; lod.SetLODs(rs.Select((r, i) => new LOD(heights[i], new Renderer[] { r })).ToArray()); lod.RecalculateBounds(); }
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, lightmap ? (StaticEditorFlags)~0 : (StaticEditorFlags)~0 & ~StaticEditorFlags.ContributeGI); return root;
        }
        static void Save(GameObject g, string folder) { Directory.CreateDirectory($"{Dir}/Props/{folder}"); PrefabUtility.SaveAsPrefabAsset(g, $"{Dir}/Props/{folder}/P_{folder}.prefab"); Object.DestroyImmediate(g); }

        static void Containers()
        {
            var c = Dir + "/Containers"; var metal = CalibrationScene.Phys("S_Metal"); var wood = CalibrationScene.Phys("S_Wood");
            foreach (var feet in new[] { 20, 40 }) foreach (var colour in Wear.Keys)
                {
                    var m = PropBuilder.Load(c, $"M_Container{feet}_{colour}"); m.shader = Shader.Find("Universal Render Pipeline/Lit"); /* CloseGrain moves it to WorldLit when the map is baked */ m.SetTexture("_BaseMap", T($"{c}/T_Container{feet}_{colour}_BC.jpg")); var mas = T($"{c}/T_Container{feet}_{Wear[colour]}_MAS.png"); m.SetTexture("_BumpMap", T($"{c}/T_Container{feet}_{Wear[colour]}_N.png")); m.EnableKeyword("_NORMALMAP"); m.SetTexture("_MetallicGlossMap", mas); m.SetTexture("_OcclusionMap", mas); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP"); m.SetFloat("_Smoothness", 1); m.enableInstancing = true;
                    // uneven paint from two to ten metres; nearer than that see CloseGrain.cs
                    m.SetTexture("_DetailNormalMap", T(Dir + "/Surfaces/PaintYellow/T_PaintYellow_N.png")); m.SetTextureScale("_DetailAlbedoMap", new Vector2(5, 5)); m.SetFloat("_DetailNormalMapScale", 0.7f); m.EnableKeyword("_DETAIL_MULX2"); EditorUtility.SetDirty(m);
                }
            foreach (var feet in new[] { 20, 40 }) foreach (var kind in new[] { "closed", "tunnel" })
                {
                    var fbx = $"{c}/SM_Container{feet}_{kind}.fbx"; Material Paint(string slot, string col) => slot switch { "C20" => AssetDatabase.LoadAssetAtPath<Material>($"{c}/M_Container20_{col}.mat"), "C40" => AssetDatabase.LoadAssetAtPath<Material>($"{c}/M_Container40_{col}.mat"), "Floor" => Mat("Floor"), _ => null };
                    Import(fbx, n => Paint(n, "Blue"), false); /* brings its own lightmap UVs, see containers.py */ float l = feet == 20 ? DrydockLayout.Feet20 : DrydockLayout.Feet40, w = DrydockLayout.ContainerW, h = DrydockLayout.ContainerH;
                    foreach (var colour in Wear.Keys)
                    {
                        var name = $"Container{feet}_{kind}_{colour}"; var g = Rig("P_" + name, fbx, new[] { 0.34f, 0.12f, 0.008f }, true, 0.9f);
                        foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = r.sharedMaterials.Select(x => { var n = x.name; return n.StartsWith("M_Container20") ? Paint("C20", colour) : n.StartsWith("M_Container40") ? Paint("C40", colour) : x; }).ToArray();
                        void Col(Vector3 at, Vector3 size, PhysicsMaterial p) { var b = g.AddComponent<BoxCollider>(); b.center = at; b.size = size; b.sharedMaterial = p; }
                        if (kind == "closed") Col(new Vector3(0, h / 2, 0), new Vector3(l, h, w), metal);
                        else { Col(new Vector3(0, 0.075f, 0), new Vector3(l, 0.15f, w), wood); Col(new Vector3(0, h - 0.025f, 0), new Vector3(l, 0.05f, w), metal); foreach (var s in new[] { -1, 1 }) { Col(new Vector3(0, h / 2, s * (w / 2 - 0.045f)), new Vector3(l, h, 0.05f), metal); foreach (var e in new[] { -1, 1 }) Col(new Vector3(e * (l / 2 - 0.62f), h / 2, s * (w / 2 + 0.05f)), new Vector3(1.2f, h - 0.2f, 0.1f), metal); } }
                        Save(g, name);
                    }
                }
        }

        /// <summary>The letters on the doors lie in a picture of their own, drawn sharp by WorldLit (container_textures.py, letters). After CloseGrain has moved the containers to that shader.</summary>
        public static void Ink()
        {
            foreach (var (paint, ink) in new[] { ("Blue", new Color32(214, 216, 212, 255)), ("Green", new Color32(212, 208, 190, 255)), ("White", new Color32(34, 62, 96, 255)), ("Orange", new Color32(226, 220, 206, 255)), ("Grey", new Color32(150, 44, 32, 255)), ("Rust", new Color32(206, 198, 184, 255)) })
            { var m = AssetDatabase.LoadAssetAtPath<Material>($"{Dir}/Containers/M_Container20_{paint}.mat"); if (m.shader.name != "Hardscope/WorldLit") { Debug.LogError("[HS] no letters on the doors, wrong shader on " + m.name); continue; } m.SetTexture("_InkMap", T($"{Dir}/Containers/T_Container20_{paint}_INK.png")); m.SetVector("_InkRect", new Vector4(0, 1 - 1557 / 2048f, 2048 / 732f, 2048 / 777f)); m.SetColor("_InkColor", ink); EditorUtility.SetDirty(m); }
            AssetDatabase.SaveAssets();
        }

        static void Model(string n)
        {
            var fbx = $"{Dir}/Models/SM_{n}.fbx"; var far = n is "StsCrane" or "Silos"; var thin = n is "Crane" or "Chassis" or "Gangway" or "AccessSteps" or "Truss" or "LightMast" || n.StartsWith("Rack") || n.StartsWith("TruckWheel"); Import(fbx, Mat, !far && !thin);
            var g = Rig("P_" + n, fbx, n == "Crane" || n == "Ship" ? new[] { 0.5f, 0.001f } : n.StartsWith("TruckWheel") ? new[] { 0.20f, 0.055f, 0.006f } : new[] { 0.11f, 0.004f }, !far && !thin, n == "Ship" ? 0.25f : 0.8f); var metal = CalibrationScene.Phys("S_Metal"); var mesh = g.GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name).Last().sharedMesh; var rot = g.transform.Find("Mesh").localRotation;
            void Hull(string s) { var h = g.transform.Find("Mesh").GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name).Last(); var c = h.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = mesh; c.convex = true; c.sharedMaterial = CalibrationScene.Phys(s); }
            switch (n) { case "Bollard": Hull("S_Metal"); break; case "CableReel": Hull("S_Wood"); break; case "TestWeight": Hull("S_Concrete"); break; case "LightMast": var b = g.AddComponent<BoxCollider>(); b.center = new Vector3(0, 0.3f, 0); b.size = new Vector3(1, 0.6f, 1); b.sharedMaterial = CalibrationScene.Phys("S_Concrete"); var p = g.AddComponent<BoxCollider>(); p.center = new Vector3(0, 7, 0); p.size = new Vector3(0.3f, 14, 0.3f); p.sharedMaterial = metal; break; }
            Save(g, n);
        }

        static void Decals()
        {
            var sh = Shader.Find("Shader Graphs/Decal"); foreach (var f in Directory.GetFiles(Dir + "/Decals", "D_*.png"))
            {
                var n = Path.GetFileNameWithoutExtension(f); var m = PropBuilder.Load(Dir + "/Decals", "M_" + n, "Shader Graphs/Decal"); m.shader = sh; m.SetTexture("Base_Map", T(f.Replace('\\', '/'))); m.SetFloat("Normal_Blend", 0); m.enableInstancing = true; EditorUtility.SetDirty(m);
            }
        }
        public static Material Decal(string n) => AssetDatabase.LoadAssetAtPath<Material>($"{Dir}/Decals/M_D_{n}.mat");
    }
}
