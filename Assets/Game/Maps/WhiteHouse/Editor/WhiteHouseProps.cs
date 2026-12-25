using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Everything the White House is furnished with. Surfaces and props from Tools/assets go through PropBuilder; things made by Tools/maps/whitehouse/*.py ("kits") share the map's own surfaces and are put together here:
    ///   Props/&lt;Name&gt;/kit.json -> P_&lt;Name&gt;.prefab (or the path in "prefab", for the things of the secret in Resources/Zm), with named children that turn or move.
    ///   Tools/maps/whitehouse/palette.json -> Materials/M_*.mat, plain colours, glass, glow, pictures.
    /// List of all of it with sizes: PROPS.md next to this folder.
    /// </summary>
    public static class WhiteHouseProps
    {
        const string Home = "Assets/Game/Maps/WhiteHouse/", Palette = "Tools/maps/whitehouse/palette.json", Pictures = "Tools/maps/whitehouse/pictures.json";
        [Serializable] class Mat { public string name, tex, normal, mask, mas, alpha = "OPAQUE"; public float[] color, emission; public float smooth = 0.4f, metal, cutoff = 0.4f, scale = 1; public bool twoSided; }
        [Serializable] class Mats { public Mat[] materials; }
        [Serializable] class Part { public string name, parent, mesh; public float[] pos, euler; public float scale = 1; }
        [Serializable] class Box { public float[] c, s; public string part; }
        [Serializable] class Kit { public string name, prefab, surface = "Wood", collider = "boxes"; public string[] mats; public float[] size; public int[] tris; public Part[] parts; public Box[] boxes; public bool still = true; public float[] lamp; /* x, y, z, red, green, blue, intensity, range */ }

        [MenuItem("Hardscope/Maps/White House Props")]
        public static void Build() { PropBuilder.Build(Home.TrimEnd('/')); Kits(); }

        /// <summary>Only what has no material or prefab yet, and what -hsOnly (regex on names) asks for again: the way to add a batch.</summary>
        public static void New()
        {
            AssetDatabase.Refresh(); var only = Arg("-hsOnly", ""); bool Need(string made, string n) => !File.Exists(made) || only.Length > 0 && System.Text.RegularExpressions.Regex.IsMatch(n, only);
            foreach (var (folder, file, pre, ext) in new[] { ("Surfaces", "surface.json", "M_", ".mat"), ("Props", "prop.json", "P_", ".prefab") }) foreach (var j in Directory.GetFiles(Home + folder, file, SearchOption.AllDirectories)) { var d = Path.GetDirectoryName(j)!.Replace('\\', '/'); var n = Path.GetFileName(d); if (Need($"{d}/{pre}{n}{ext}", n)) PropBuilder.Build(d); }
            Kits(j => { var i = JsonUtility.FromJson<Kit>(File.ReadAllText(j)); return Need(Target(i, Path.GetDirectoryName(j)!.Replace('\\', '/')), i.name); });
        }
        static string Arg(string k, string f) { var a = Environment.GetCommandLineArgs(); var n = Array.IndexOf(a, k); return n < 0 ? f : a[n + 1]; }
        static string Target(Kit i, string d) => string.IsNullOrEmpty(i.prefab) ? $"{d}/P_{i.name}.prefab" : Home + i.prefab;

        /// <summary>Only palette and kits: seconds.</summary>
        public static void Kits() => Kits(_ => true);
        static void Kits(Func<string, bool> which)
        {
            AssetDatabase.Refresh(); Textures(); foreach (var f in new[] { Palette, Pictures }) if (File.Exists(f)) foreach (var m in JsonUtility.FromJson<Mats>(File.ReadAllText(f)).materials) Plain(m);
            var n = 0; if (Directory.Exists(Home + "Props")) foreach (var j in Directory.GetFiles(Home + "Props", "kit.json", SearchOption.AllDirectories).Where(which)) try { Make(j.Replace('\\', '/')); n++; } catch (Exception e) { Debug.LogException(e); Debug.LogError($"[HS] {j}: {e.Message}"); }
            AssetDatabase.SaveAssets(); Debug.Log($"[HS] White House: {n} kits");
        }

        static string Line(string k, string f) { var a = Environment.GetCommandLineArgs(); var n = Array.IndexOf(a, k); return n < 0 ? f : a[n + 1]; }
        /// <summary>Makes only some kits and shows them in the map's own light: u.py method Hardscope.EditorTools.WhiteHouseProps.InMap -- -hsKits "Body|Sofa" -hsPut "Name:x,y,z,yaw;..." -hsViews "name:x,y,z,yaw,pitch,fov;..." -hsOut dir. The scene is not saved.</summary>
        public static void InMap()
        {
            AssetDatabase.Refresh(); var only = new System.Text.RegularExpressions.Regex("^(" + Line("-hsKits", "-") + ")"); Textures(); foreach (var f in new[] { Palette, Pictures }) foreach (var m in JsonUtility.FromJson<Mats>(File.ReadAllText(f)).materials) if (!AssetDatabase.LoadAssetAtPath<Material>($"{Home}Materials/M_{m.name}.mat") || only.IsMatch(m.name)) Plain(m);
            foreach (var j in Directory.GetFiles(Home + "Props", "kit.json", SearchOption.AllDirectories)) if (only.IsMatch(Path.GetFileName(Path.GetDirectoryName(j)))) try { Make(j.Replace('\\', '/')); Debug.Log("[HS] made " + j); } catch (Exception e) { Debug.LogException(e); }
            AssetDatabase.SaveAssets(); var put = Line("-hsPut", ""); if (put == "") return; EditorSceneManager.OpenScene(Home + "ZM_WhiteHouse.unity");
            foreach (var q in put.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split(':')))
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>($"{Home}Props/{q[0]}/P_{q[0]}.prefab"); if (!p) { Debug.Log("[HS] no prefab " + q[0]); continue; }
                var v = q[1].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); var g = (GameObject)PrefabUtility.InstantiatePrefab(p); g.transform.SetPositionAndRotation(new Vector3(v[0], v[1], v[2]), Quaternion.Euler(0, v.Length > 3 ? v[3] : 0, 0));
            }
            Physics.SyncTransforms(); WhiteHouseCheck.Shoot();
        }

        static void Textures()
        {
            if (!Directory.Exists(Home + "Textures")) return;
            foreach (var path in Directory.GetFiles(Home + "Textures", "T_*").Where(f => !f.EndsWith(".meta")).Select(f => f.Replace('\\', '/')))
            {
                var ti = AssetImporter.GetAtPath(path) as TextureImporter; if (!ti) continue; var n = Path.GetFileNameWithoutExtension(path); var normal = n.EndsWith("_N"); var png = path.EndsWith("_BC.png"); var f = normal ? TextureImporterFormat.BC5 : n.EndsWith("_BC") && !png ? TextureImporterFormat.DXT1 : TextureImporterFormat.BC7; var ps = ti.GetPlatformTextureSettings("Standalone");
                if (ps.overridden && ps.format == f) continue;
                ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; ti.sRGBTexture = n.EndsWith("_BC") || n.EndsWith("_E"); ti.anisoLevel = 8; ti.streamingMipmaps = true; ti.wrapMode = n.StartsWith("T_FountainIce") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; if (normal && n.StartsWith("T_Body")) { ti.anisoLevel = 4; ti.streamingMipmaps = false; ti.wrapMode = TextureWrapMode.Repeat; } /* exactly as the living one's, whose copy it is: then the app holds one (SharedTextures) */ if (png) { ti.alphaIsTransparency = true; ti.mipMapsPreserveCoverage = n.Contains("Cut"); }
                ps.overridden = true; ps.format = f; ps.maxTextureSize = 2048; ti.SetPlatformTextureSettings(ps); ti.SaveAndReimport();
            }
        }

        static void Plain(Mat i)
        {
            Directory.CreateDirectory(Home + "Materials"); var decal = i.alpha == "DECAL"; var m = PropBuilder.Load(Home + "Materials", "M_" + i.name, decal ? "Shader Graphs/Decal" : "Universal Render Pipeline/Lit"); Texture2D T(string f) => string.IsNullOrEmpty(f) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Home + "Textures/" + f); m.enableInstancing = true;
            if (decal) { m.SetTexture("Base_Map", T(i.tex)); m.SetTexture("Normal_Map", T(i.normal)); m.SetFloat("Normal_Blend", string.IsNullOrEmpty(i.normal) ? 0 : 1); EditorUtility.SetDirty(m); return; }
            m.SetTexture("_BaseMap", T(i.tex)); m.SetTextureScale("_BaseMap", Vector2.one * i.scale); m.SetColor("_BaseColor", i.color is { Length: 4 } ? new Color(i.color[0], i.color[1], i.color[2], i.color[3]) : Color.white); m.SetFloat("_Smoothness", i.smooth); m.SetFloat("_Metallic", i.metal);
            var n = T(i.normal); m.SetTexture("_BumpMap", n); Key(m, "_NORMALMAP", n); var q = T(i.mas); if (q || m.GetTexture("_MetallicGlossMap")) { m.SetTexture("_MetallicGlossMap", q); m.SetTexture("_OcclusionMap", q); Key(m, "_METALLICSPECGLOSSMAP", q); Key(m, "_OCCLUSIONMAP", q); } m.SetFloat("_Cull", i.twoSided ? 0 : 2); m.doubleSidedGI = i.twoSided;
            var cut = i.alpha == "MASK"; m.SetFloat("_AlphaClip", cut ? 1 : 0); m.SetFloat("_AlphaToMask", cut ? 1 : 0); m.SetFloat("_Cutoff", i.cutoff); Key(m, "_ALPHATEST_ON", cut);
            if (i.alpha == "BLEND") { m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetInt("_SrcBlend", 5); m.SetInt("_DstBlend", 10); m.SetInt("_SrcBlendAlpha", 1); m.SetInt("_DstBlendAlpha", 10); m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; } else m.renderQueue = cut ? 2450 : -1;
            if (i.emission is { Length: 3 }) m.Glow(new Color(i.emission[0], i.emission[1], i.emission[2]), T(i.mask)); EditorUtility.SetDirty(m);
        }
        static void Key(Material m, string k, bool on) { if (on) m.EnableKeyword(k); else m.DisableKeyword(k); }
        static Material Find(string n)
        {
            foreach (var p in new[] { $"{Home}Materials/M_{n}.mat", $"{Home}Surfaces/{n}/M_{n}.mat", $"Assets/Game/Environment/Surfaces/{n}/M_{n}.mat", $"{Home}Props/{n.Split('.')[0]}/M_{n.Replace('.', '_')}.mat" }) if (AssetDatabase.LoadAssetAtPath<Material>(p) is { } m) return m;
            throw new Exception("no material " + n);
        }
        static Vector3 V(float[] a) => a is { Length: 3 } ? new Vector3(a[0], a[1], a[2]) : Vector3.zero;

        static void Make(string json)
        {
            var i = JsonUtility.FromJson<Kit>(File.ReadAllText(json)); var d = Path.GetDirectoryName(json)!.Replace('\\', '/'); var fbx = $"{d}/SM_{i.name}.fbx"; var big = i.still && i.size.Max() > 1.4f; var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.generateSecondaryUV = big; mi.secondaryUVMarginMethod = ModelImporterSecondaryUVMarginMethod.Calculate; mi.secondaryUVMinLightmapResolution = 12; mi.secondaryUVMinObjectScale = 1; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None; mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.isReadable = false; mi.useFileScale = true; mi.importCameras = mi.importLights = false; mi.addCollider = false; mi.preserveHierarchy = true;
            foreach (var n in i.mats) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_" + n.Replace('.', '_')), Find(n)); mi.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx); var src = model.GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r => r.name); var root = new GameObject("P_" + i.name); var phys = CalibrationScene.Phys("S_" + i.surface);
            MeshRenderer Copy(string from, string name, Transform under) { var s = src[from]; var g = new GameObject(name); g.transform.SetParent(under, false); g.AddComponent<MeshFilter>().sharedMesh = s.GetComponent<MeshFilter>().sharedMesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = s.sharedMaterials; r.receiveGI = big ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes; r.scaleInLightmap = 0.6f; if (s.sharedMaterials.All(m => m.renderQueue >= 3000)) r.shadowCastingMode = ShadowCastingMode.Off; return r; }
            var lods = src.Keys.Where(k => k == i.name || k.StartsWith(i.name + "_LOD")).OrderBy(k => k).Select(k => Copy(k, k, root.transform)).ToArray(); var made = new Dictionary<string, Transform>(); var moving = new List<Renderer>();
            foreach (var p in i.parts ?? Array.Empty<Part>())
            {
                var under = string.IsNullOrEmpty(p.parent) ? root.transform : made[p.parent]; Transform t; if (string.IsNullOrEmpty(p.mesh)) { t = new GameObject(p.name).transform; t.SetParent(under, false); } else { var r = Copy(p.mesh, p.name, under); r.receiveGI = ReceiveGI.LightProbes; moving.Add(r); t = r.transform; }
                t.localPosition = V(p.pos); t.localRotation = Quaternion.Euler(V(p.euler)); t.localScale = Vector3.one * p.scale; made[p.name] = t;
            }
            if (lods.Length > 0) { var h = lods.Length switch { 1 => new[] { 0.012f }, 2 => new[] { 0.3f, 0.012f }, _ => new[] { 0.32f, 0.12f, 0.012f } }; var lod = root.AddComponent<LODGroup>(); lod.SetLODs(lods.Take(h.Length).Select((r, k) => new LOD(h[k], new Renderer[] { r }.Concat(moving).ToArray())).ToArray()); lod.RecalculateBounds(); }
            foreach (var b in i.boxes ?? Array.Empty<Box>()) { var c = (string.IsNullOrEmpty(b.part) ? root : made[b.part].gameObject).AddComponent<BoxCollider>(); c.center = V(b.c); c.size = V(b.s); c.sharedMaterial = phys; }
            if (i.collider is "convex" or "mesh") { var c = root.AddComponent<MeshCollider>(); c.sharedMesh = lods[i.collider == "mesh" ? Mathf.Min(1, lods.Length - 1) : lods.Length - 1].GetComponent<MeshFilter>().sharedMesh; c.convex = i.collider == "convex"; c.sharedMaterial = phys; }
            if (i.lamp is { Length: 8 } q) { var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(root.transform, false); l.transform.localPosition = new Vector3(q[0], q[1], q[2]); l.color = new Color(q[3], q[4], q[5]); l.intensity = q[6]; l.range = q[7]; l.shadows = LightShadows.None; }
            if (i.still) { GameObjectUtility.SetStaticEditorFlags(root, big ? (StaticEditorFlags)~0 : StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic); foreach (var r in lods) GameObjectUtility.SetStaticEditorFlags(r.gameObject, GameObjectUtility.GetStaticEditorFlags(root)); }
            var path = Target(i, d); Directory.CreateDirectory(Path.GetDirectoryName(path)!); PrefabUtility.SaveAsPrefabAsset(root, path); UnityEngine.Object.DestroyImmediate(root);
        }

        /// <summary>Pictures of every prefab, 24 to a sheet, each scaled to fill its field, with a post of 1.8 m beside large ones: u.py method Hardscope.EditorTools.WhiteHouseProps.Sheets -- -hsOut dir [-hsOnly regex] [-hsZoom 0.4 -hsAt x,y,z (what to look at, -1 to 1 in its bounds)]</summary>
        public static void Sheets() => Sheets(Arg("-hsOut", ".swarm/sheets"), Arg("-hsOnly", "."));
        public static void Sheets(string dir, string which)
        {
            var zoom = float.Parse(Arg("-hsZoom", "1"), System.Globalization.CultureInfo.InvariantCulture); var at = V(Arg("-hsAt", "0,0,0").Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray()); var only = new System.Text.RegularExpressions.Regex(which, System.Text.RegularExpressions.RegexOptions.IgnoreCase); Directory.CreateDirectory(dir); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.62f, 0.68f, 0.78f); RenderSettings.ambientEquatorColor = new Color(0.42f, 0.41f, 0.40f); RenderSettings.ambientGroundColor = new Color(0.20f, 0.18f, 0.16f);
            void Sun(Vector3 e, Color c, float i, bool s) { var l = new GameObject("l").AddComponent<Light>(); l.type = LightType.Directional; l.transform.rotation = Quaternion.Euler(e); l.color = c; l.intensity = i; l.shadows = s ? LightShadows.Soft : LightShadows.None; }
            Sun(new Vector3(42, 150, 0), new Color(1, 0.93f, 0.82f), 2.4f, true); Sun(new Vector3(12, 245, 0), new Color(0.7f, 0.8f, 1f), 0.8f, false);
            var cam = new GameObject("cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.33f, 0.35f, 0.38f); cam.fieldOfView = 26; cam.farClipPlane = 500; cam.nearClipPlane = 0.01f;
            var all = Directory.GetFiles(Home, "*.prefab", SearchOption.AllDirectories).Select(f => f.Replace('\\', '/')).Where(f => (f.Contains("/Props/") || f.Contains("/Resources/")) && only.IsMatch(Path.GetFileName(f))).OrderBy(f => Path.GetFileName(f)).ToArray(); const int w = 420, cols = 6, rows = 4; var rt = new RenderTexture(w, w, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt; cam.allowHDR = false; var names = new List<string>();
            for (var s = 0; s * cols * rows < all.Length; s++)
            {
                var sheet = new Texture2D(w * cols, w * rows, TextureFormat.RGB24, false); names.Add("sheet " + s);
                for (var k = 0; k < cols * rows && s * cols * rows + k < all.Length; k++)
                {
                    var f = all[s * cols * rows + k]; var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(f)); var rs = g.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    var post = GameObject.CreatePrimitive(PrimitiveType.Cube); post.transform.localScale = new Vector3(0.05f, 1.8f, 0.05f); post.transform.position = new Vector3(b.max.x + 0.12f, b.min.y + 0.9f, b.center.z); post.SetActive(b.size.magnitude > 1f);
                    var look = new Vector3(-0.45f, -0.32f, -1).normalized; cam.transform.SetPositionAndRotation(b.center + Vector3.Scale(b.extents, at) - look * (b.extents.magnitude * 4.6f * zoom), Quaternion.LookRotation(look)); cam.Render(); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, w, w), k % cols * w, (rows - 1 - k / cols) * w); RenderTexture.active = null;
                    long Tris(Renderer r) { var m = r.GetComponent<MeshFilter>().sharedMesh; long n = 0; for (var q = 0; q < m.subMeshCount; q++) n += m.GetIndexCount(q) / 3; return n; }
                    names.Add($"  {k / cols + 1}/{k % cols + 1} {Path.GetFileNameWithoutExtension(f)} {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00}, {rs.Where(r => !r.name.Contains("_LOD") || r.name.EndsWith("_LOD0")).Sum(Tris)} tris"); UnityEngine.Object.DestroyImmediate(g); UnityEngine.Object.DestroyImmediate(post);
                }
                sheet.Apply(); File.WriteAllBytes($"{dir}/sheet{s}.jpg", sheet.EncodeToJPG(88));
            }
            File.WriteAllLines($"{dir}/names.txt", names); Debug.Log($"[HS] {all.Length} prefabs photographed in {dir}");
        }
    }
}
