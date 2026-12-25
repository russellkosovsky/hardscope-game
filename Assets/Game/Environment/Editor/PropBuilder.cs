using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Turns folders made by Tools/assets/prop.py and surface.py into materials and prefabs.
    ///   Props:    Assets/Game/Environment/Props/&lt;Name&gt;/prop.json       -> P_&lt;Name&gt;.prefab
    ///   Surfaces: Assets/Game/Environment/Surfaces/&lt;Name&gt;/surface.json -> M_&lt;Name&gt;.mat (tiles in metres, for MapKit geometry)
    /// Maps may keep their own under Assets/Game/Maps/&lt;Map&gt;/Props and /Surfaces; same rules.
    /// </summary>
    public static class PropBuilder
    {
        [Serializable] class MatInfo { public string name, bc, n, mas, e, alpha = "OPAQUE"; public float cutoff = 0.5f, metallic, smoothness = 0.4f; public bool doubleSided; public float body; public float[] color, emission; }
        [Serializable] class PropInfo { public string name, surface, collider, share; public float[] size; public int[] tris; public MatInfo[] materials; }
        [Serializable] class SurfaceInfo { public string name, surface; public float metres = 2, normal = 1; public bool height; }
        static readonly string[] Roots = { "Assets/Game" };

        [MenuItem("Hardscope/Environment/Build Props and Surfaces")]
        public static void BuildAll() => Build("Assets/Game");
        /// <summary>Only what lies in one folder, for example a map's own: quick, and leaves everybody else's files alone.</summary>
        public static void Build(string root)
        {
            AssetDatabase.Refresh(); var props = Files(root, "prop.json"); var surfaces = Files(root, "surface.json");
            foreach (var t in props.Concat(surfaces).SelectMany(j => Directory.GetFiles(Path.GetDirectoryName(j)!, "T_*").Where(f => !f.EndsWith(".meta")))) Texture(t.Replace('\\', '/'));
            foreach (var s in surfaces) Try(s, Surface); foreach (var p in props.OrderBy(p => File.ReadAllText(p).Contains("\"share\""))) Try(p, Prop);
            AssetDatabase.SaveAssets(); CloseGrain.Apply(false); Debug.Log($"[HS] built {surfaces.Length} surfaces, {props.Length} props");
        }
        static string[] Files(string root, string n) => Directory.GetFiles(root, n, SearchOption.AllDirectories).Select(f => f.Replace('\\', '/')).ToArray();
        static void Try(string f, Action<string> a) { try { a(f); } catch (Exception e) { Debug.LogException(e); Debug.LogError($"[HS] {f}: {e.Message}"); } }

        static void Texture(string path)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path); if (!ti) return; var n = Path.GetFileNameWithoutExtension(path); var changed = false;
            var normal = n.EndsWith("_N"); var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; if (ti.textureType != type) { ti.textureType = type; changed = true; }
            var srgb = n.EndsWith("_BC") || n.EndsWith("_E"); if (!normal && ti.sRGBTexture != srgb) { ti.sRGBTexture = srgb; changed = true; }
            if (ti.anisoLevel != 8) { ti.anisoLevel = 8; changed = true; }
            if (!ti.streamingMipmaps) { ti.streamingMipmaps = true; changed = true; }
            if (n.EndsWith("_BC") && path.EndsWith(".png") && !ti.mipMapsPreserveCoverage) { ti.mipMapsPreserveCoverage = true; ti.alphaIsTransparency = true; changed = true; }
            var ps = ti.GetPlatformTextureSettings("Standalone"); var f = normal ? TextureImporterFormat.BC5 : path.EndsWith("_BC.jpg") ? TextureImporterFormat.DXT1 : TextureImporterFormat.BC7; /* sizes and formats: see TextureDiet */ if (!ps.overridden || ps.format != f) { ps.overridden = true; ps.format = f; ps.maxTextureSize = n.EndsWith("_MAS") ? 1024 : 2048; ti.SetPlatformTextureSettings(ps); changed = true; }
            if (changed) ti.SaveAndReimport();
        }

        public static Material Load(string dir, string name, string shader = "Universal Render Pipeline/Lit") { var p = $"{dir}/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, p); } return m; }

        static void Surface(string json)
        {
            var i = JsonUtility.FromJson<SurfaceInfo>(File.ReadAllText(json)); var d = Path.GetDirectoryName(json)!.Replace('\\', '/'); var m = Load(d, "M_" + i.name); var t = $"{d}/T_{i.name}";
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(t + "_BC.jpg")); m.SetColor("_BaseColor", m.HasProperty("_Tinted") ? m.GetColor("_BaseColor") : Color.white);
            Maps(m, AssetDatabase.LoadAssetAtPath<Texture2D>(t + "_N.png"), AssetDatabase.LoadAssetAtPath<Texture2D>(t + "_MAS.png"), i.normal); m.SetTextureScale("_BaseMap", Vector2.one / i.metres); m.enableInstancing = true;
            EditorUtility.SetDirty(m); CalibrationScene.Phys("S_" + i.surface);
        }

        static void Maps(Material m, Texture n, Texture mas, float normal = 1)
        {
            m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", normal); Key(m, "_NORMALMAP", n);
            m.SetTexture("_MetallicGlossMap", mas); m.SetTexture("_OcclusionMap", mas); m.SetFloat("_OcclusionStrength", 1); m.SetFloat("_SmoothnessTextureChannel", 0); Key(m, "_METALLICSPECGLOSSMAP", mas); Key(m, "_OCCLUSIONMAP", mas); if (mas) m.SetFloat("_Smoothness", 1);
        }
        static void Key(Material m, string k, bool on) { if (on) m.EnableKeyword(k); else m.DisableKeyword(k); }

        static Material PropMaterial(string d, MatInfo i)
        {
            var m = Load(d, i.name); Texture2D T(string f) => string.IsNullOrEmpty(f) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>($"{d}/{f}");
            m.SetTexture("_BaseMap", T(i.bc)); m.SetColor("_BaseColor", i.color is { Length: 4 } ? new Color(i.color[0], i.color[1], i.color[2], i.color[3]) : Color.white); m.SetFloat("_Metallic", i.metallic); m.SetFloat("_Smoothness", i.smoothness); Maps(m, T(i.n), T(i.mas));
            m.SetFloat("_Cull", i.doubleSided ? 0 : 2); m.doubleSidedGI = i.doubleSided;
            var cut = i.alpha == "MASK"; m.SetFloat("_AlphaClip", cut ? 1 : 0); m.SetFloat("_Cutoff", i.cutoff); m.SetFloat("_AlphaToMask", cut ? 1 : 0); Key(m, "_ALPHATEST_ON", cut);
            if (i.alpha == "BLEND") { m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetInt("_SrcBlend", 5); m.SetInt("_DstBlend", 10); m.SetInt("_SrcBlendAlpha", 1); m.SetInt("_DstBlendAlpha", 10); m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; }
            else { m.renderQueue = cut ? 2450 : -1; if (m.GetFloat("_Surface") > 0) { m.SetFloat("_Surface", 0); m.SetInt("_SrcBlend", 1); m.SetInt("_DstBlend", 0); m.SetInt("_SrcBlendAlpha", 1); m.SetInt("_DstBlendAlpha", 0); m.SetInt("_ZWrite", 1); m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON"); m.DisableKeyword("_TRANSPARENT_RECEIVE_FOG"); m.SetOverrideTag("RenderType", ""); foreach (var pass in new[] { "DepthOnly", "DepthNormalsOnly", "DepthNormals", "ShadowCaster" }) m.SetShaderPassEnabled(pass, true); } /* it was see-through once */ }
            if (i.emission is { Length: 3 }) m.Glow(new Color(i.emission[0], i.emission[1], i.emission[2]), T(i.e)); else if (m.IsKeywordEnabled("_EMISSION")) { m.SetTexture("_EmissionMap", null); m.SetColor("_EmissionColor", Color.black); m.DisableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; }
            m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
        }

        /// <summary>
        /// "body": a thing in one piece with some glass in it, like the medicine cabinet; the number is how dense its picture must be to count as solid. Drawn as glass all over, one looked through its steel, and close by its ten layers cost 50 ms. So its solid part is drawn first, and the glass over it: two materials on one mesh.
        /// Like the glass it throws no live shadow; what is baked stays.
        /// </summary>
        static Material Body(string d, MatInfo i) { var m = PropMaterial(d, new MatInfo { name = i.name + "_Body", bc = i.bc, n = i.n, mas = i.mas, e = i.e, alpha = "MASK", cutoff = i.body, metallic = i.metallic, smoothness = i.smoothness, doubleSided = i.doubleSided, color = i.color, emission = i.emission }); m.SetShaderPassEnabled("ShadowCaster", false); return m; }

        static void Prop(string json)
        {
            var i = JsonUtility.FromJson<PropInfo>(File.ReadAllText(json)); var d = Path.GetDirectoryName(json)!.Replace('\\', '/'); var fbx = $"{d}/SM_{i.name}.fbx"; var mats = string.IsNullOrEmpty(i.share) ? i.materials.Select(m => PropMaterial(d, m)).ToArray() : i.materials.Select(m => AssetDatabase.LoadAssetAtPath<Material>($"{Path.GetDirectoryName(d)}/{i.share}/M_{i.share}{m.name.Substring(2 + i.name.Length)}.mat")).ToArray();
            var mi = (ModelImporter)AssetImporter.GetAtPath(fbx); var big = i.size.Max() > 1.4f; mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.generateSecondaryUV = big; mi.secondaryUVMarginMethod = ModelImporterSecondaryUVMarginMethod.Calculate; mi.secondaryUVMinLightmapResolution = 12; mi.secondaryUVMinObjectScale = 1; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None; mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.isReadable = false; mi.useFileScale = true; mi.importCameras = mi.importLights = false; mi.addCollider = false;
            for (var k = 0; k < mats.Length; k++) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), i.materials[k].name), mats[k]); mi.SaveAndReimport();
            var root = new GameObject("P_" + i.name); var vis = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx)); vis.transform.SetParent(root.transform, false); vis.name = "Mesh";
            var rs = vis.GetComponentsInChildren<MeshRenderer>().OrderBy(r => r.name).ToArray();
            foreach (var r in rs) if (r.sharedMaterials.Length == 1 && Array.IndexOf(mats, r.sharedMaterial) is >= 0 and var g && i.materials[g].body > 0) r.sharedMaterials = new[] { Body(d, i.materials[g]), mats[g] };
            foreach (var r in rs) { r.receiveGI = big ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes; r.scaleInLightmap = 0.6f; }
            UnityEngine.Object.DestroyImmediate(vis.GetComponent<LODGroup>());
            var bounds = new Bounds(new Vector3(0, i.size[1] / 2, 0), new Vector3(i.size[0], i.size[1], i.size[2])); var span = i.size.Max(); var h = rs.Length switch { 1 => new[] { 0.012f }, 2 => new[] { 0.3f, 0.012f }, 3 => new[] { 0.32f, 0.12f, 0.012f }, _ => new[] { 0.4f, 0.2f, 0.08f, 0.012f } };
            var lod = root.AddComponent<LODGroup>(); lod.fadeMode = LODFadeMode.None; lod.SetLODs(rs.Take(h.Length).Select((r, k) => new LOD(h[k], new Renderer[] { r })).ToArray()); lod.RecalculateBounds();
            var phys = CalibrationScene.Phys("S_" + i.surface); var low = rs[^1].GetComponent<MeshFilter>().sharedMesh;
            switch (i.collider)
            {
                case "box": var b = root.AddComponent<BoxCollider>(); var mb = rs[0].GetComponent<MeshFilter>().sharedMesh.bounds; b.center = vis.transform.localRotation * mb.center; b.size = mb.size; b.sharedMaterial = phys; break;
                case "convex": case "mesh": var mc = root.AddComponent<MeshCollider>(); mc.sharedMesh = i.collider == "mesh" ? rs[Mathf.Min(1, rs.Length - 1)].GetComponent<MeshFilter>().sharedMesh : low; mc.convex = i.collider == "convex"; mc.sharedMaterial = phys; break;
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, big ? (StaticEditorFlags)~0 : StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            PrefabUtility.SaveAsPrefabAsset(root, $"{d}/P_{i.name}.prefab"); UnityEngine.Object.DestroyImmediate(root);
        }
    }
}
