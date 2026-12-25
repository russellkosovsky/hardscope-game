using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>Makes the assets of the bots and multiplayer modules: the difficulty table, the gunship and the flag's materials. Safe to run again; the table is rewritten from the defaults in BotTuning.cs.</summary>
    public static class BotAssets
    {
        const string Ship = "Assets/Game/Multiplayer/Gunship";

        [MenuItem("Hardscope/Bots/Build Assets")]
        public static void Build()
        {
            const string t = "Assets/Game/Bots/Resources/BotTuning.asset"; var old = AssetDatabase.LoadAssetAtPath<BotTuning>(t); var fresh = ScriptableObject.CreateInstance<BotTuning>();
            if (old) { EditorUtility.CopySerialized(fresh, old); old.name = "BotTuning"; EditorUtility.SetDirty(old); } else AssetDatabase.CreateAsset(fresh, t);
            Gunship(); Flag(); AssetDatabase.SaveAssets(); Debug.Log("[HS] bot assets built");
        }

        static Texture2D Tex(string suffix, bool srgb, bool normal)
        {
            var p = $"{Ship}/T_Gunship_{suffix}"; var ti = (TextureImporter)AssetImporter.GetAtPath(p); ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; if (!normal) ti.sRGBTexture = srgb; ti.anisoLevel = 4; ti.streamingMipmaps = true;
            var ps = ti.GetPlatformTextureSettings("Standalone"); ps.overridden = true; ps.format = normal ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7; ps.maxTextureSize = 2048; ti.SetPlatformTextureSettings(ps); ti.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        static Material Mat(string name) { var p = $"{Ship}/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); } return m; }

        static void Flag()
        {
            const string d = "Assets/Game/Multiplayer/Resources/Flag"; Material M(string n, string shader) { var p = $"{d}/{n}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, p); } else if (m.shader.name != shader) { var fresh = new Material(Shader.Find(shader)) { name = n }; EditorUtility.CopySerialized(fresh, m); } EditorUtility.SetDirty(m); return m; }
            Texture2D Drawn(string n) { var p = $"{d}/{n}.png"; var ti = (TextureImporter)AssetImporter.GetAtPath(p); ti.sRGBTexture = false; ti.alphaSource = TextureImporterAlphaSource.None; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; var ps = ti.GetPlatformTextureSettings("Standalone"); ps.overridden = true; ps.format = TextureImporterFormat.BC7; ps.maxTextureSize = 512; ti.SetPlatformTextureSettings(ps); ti.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
            var pole = M("M_FlagPole", "Universal Render Pipeline/Lit"); pole.SetColor("_BaseColor", new Color(0.35f, 0.36f, 0.37f)); pole.SetFloat("_Metallic", 0.9f); pole.SetFloat("_Smoothness", 0.45f);
            var cloth = M("M_FlagCloth", "Hardscope/Flag"); cloth.SetTexture("_Letters", Drawn("T_FlagLetters")); cloth.SetTexture("_Sides", Drawn("T_FlagSides"));
        }

        /// <summary>Blades that go 25 degrees further from one picture to the next stand there like a cross that creeps. So only the hub stays a model; the blades are the smear they leave while a shutter is open (T_GunshipBlur, one blade's share of the circle).</summary>
        static void Blur(Transform rotor, float hub, float from, float to, int blades, bool upright, Material mat)
        {
            var name = rotor.name; var f = rotor.GetComponent<MeshFilter>(); var m = Object.Instantiate(f.sharedMesh); m.name = name + "Hub"; var v = m.vertices; float Out(Vector3 p) => upright ? new Vector2(p.x, p.z).magnitude : new Vector2(p.y, p.z).magnitude; var s = rotor.lossyScale.x;
            for (var k = 0; k < m.subMeshCount; k++) { var old = m.GetTriangles(k); var keep = new System.Collections.Generic.List<int>(); for (var i = 0; i < old.Length; i += 3) if (Mathf.Max(Out(v[old[i]]), Mathf.Max(Out(v[old[i + 1]]), Out(v[old[i + 2]]))) * s < hub) { keep.Add(old[i]); keep.Add(old[i + 1]); keep.Add(old[i + 2]); } m.SetTriangles(keep, k); }
            m.RecalculateBounds(); m.Optimize(); f.sharedMesh = Keep(m);
            const int n = 90, rings = 4; var p = new Vector3[(n + 1) * (rings + 1)]; var uv = new Vector2[p.Length]; var tri = new System.Collections.Generic.List<int>();
            for (var i = 0; i <= n; i++) for (var r = 0; r <= rings; r++) { var a = i * Mathf.PI * 2f / n; var q = r / (float)rings; var l = Mathf.Lerp(from, to, q); var up = 0.045f * l * q; var c = l * Mathf.Cos(a); var z = l * Mathf.Sin(a); var j = i * (rings + 1) + r; p[j] = upright ? new Vector3(c, up, z) : new Vector3(0.02f, c, z); uv[j] = new Vector2((upright ? 1f : -1f) * -i * blades / (float)n, q); if (i < n && r < rings) tri.AddRange(new[] { j, j + rings + 1, j + 1, j + 1, j + rings + 1, j + rings + 2 }); }
            var disc = new Mesh { name = name + "Disc", vertices = p, uv = uv }; disc.SetTriangles(tri, 0); disc.RecalculateNormals(); disc.RecalculateBounds(); var g = new GameObject("Blur"); g.transform.SetParent(rotor, false); g.transform.localScale = Vector3.one / s; g.transform.rotation = Quaternion.identity; g.AddComponent<MeshFilter>().sharedMesh = Keep(disc); var d = g.AddComponent<MeshRenderer>(); d.sharedMaterial = mat; d.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; d.receiveShadows = false;
        }
        static Mesh Keep(Mesh m) { var p = $"{Ship}/SM_{m.name}.asset"; var old = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (old) { EditorUtility.CopySerialized(m, old); Object.DestroyImmediate(m); return old; } AssetDatabase.CreateAsset(m, p); return m; }

        static void Gunship()
        {
            var fbx = $"{Ship}/SK_Gunship.fbx"; var mi = (ModelImporter)AssetImporter.GetAtPath(fbx); mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None; mi.meshCompression = ModelImporterMeshCompression.Low; mi.isReadable = true; mi.SaveAndReimport();
            var mat = Mat("M_Gunship"); mat.SetTexture("_BaseMap", Tex("BC.jpg", true, false)); mat.SetTexture("_BumpMap", Tex("N.png", false, true)); mat.EnableKeyword("_NORMALMAP"); var mas = Tex("MAS.png", false, false); mat.SetTexture("_MetallicGlossMap", mas); mat.SetTexture("_OcclusionMap", mas); mat.EnableKeyword("_METALLICSPECGLOSSMAP"); mat.EnableKeyword("_OCCLUSIONMAP"); mat.SetFloat("_Smoothness", 0.8f); mat.enableInstancing = true; EditorUtility.SetDirty(mat);
            var bt = (TextureImporter)AssetImporter.GetAtPath($"{Ship}/T_GunshipBlur.png"); bt.alphaIsTransparency = true; bt.wrapModeU = TextureWrapMode.Repeat; bt.wrapModeV = TextureWrapMode.Clamp; bt.anisoLevel = 4; bt.SaveAndReimport();
            var blur = Mat("M_GunshipBlur"); blur.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Ship}/T_GunshipBlur.png")); blur.SetFloat("_Surface", 1f); blur.SetFloat("_Blend", 0f); blur.SetFloat("_Cull", 0f); blur.SetFloat("_Smoothness", 0.2f); blur.SetFloat("_SpecularHighlights", 0f); blur.SetFloat("_EnvironmentReflections", 0f); blur.SetFloat("_BlendModePreserveSpecular", 0f); blur.SetFloat("_SrcBlend", 5f); blur.SetFloat("_DstBlend", 10f); blur.SetFloat("_SrcBlendAlpha", 1f); blur.SetFloat("_DstBlendAlpha", 10f); blur.SetFloat("_ZWrite", 0f); blur.SetOverrideTag("RenderType", "Transparent"); blur.renderQueue = 3000; blur.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); blur.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); blur.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); blur.doubleSidedGI = true; EditorUtility.SetDirty(blur);

            var root = new GameObject("Gunship"); var src = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx)); PrefabUtility.UnpackPrefabInstance(src, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var r in src.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = mat; foreach (Transform c in src.transform.Cast<Transform>().ToArray()) c.SetParent(root.transform, true); Object.DestroyImmediate(src);
            var body = root.transform.Find("Body"); var far = root.transform.Find("Body_LOD1"); far.SetParent(body, true); body.gameObject.AddComponent<LODGroup>().SetLODs(new[] { new LOD(0.18f, new Renderer[] { body.GetComponent<MeshRenderer>() }), new LOD(0.01f, new Renderer[] { far.GetComponent<MeshRenderer>() }) });
            Blur(root.transform.Find("Rotor"), 1.05f, 0.75f, 8.2f, 5, true, blur); Blur(root.transform.Find("TailRotor"), 0.42f, 0.18f, 1.98f, 3, false, blur);
            var turret = root.transform.Find("Turret"); var muzzle = new GameObject("Muzzle").transform; muzzle.SetParent(turret, false); muzzle.localPosition = new Vector3(0, -0.06f, 1.0f);
            Box(root.transform, new Vector3(0, -0.4f, 1.3f), new Vector3(2f, 2.4f, 8.4f)); Box(root.transform, new Vector3(0, 0.3f, -6.2f), new Vector3(0.9f, 1.1f, 7f)); Box(root.transform, new Vector3(0, -0.9f, -0.9f), new Vector3(6.6f, 0.7f, 1.7f)); Box(root.transform, new Vector3(0, 1.1f, 0.4f), new Vector3(1.4f, 1f, 4.6f));
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Game/Multiplayer/Resources/Gunship.prefab"); foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) Debug.Log($"[HS] gunship {r.name} at {r.transform.localPosition} bounds {r.bounds.center:0.0} {r.bounds.size:0.0}"); Object.DestroyImmediate(root); mi.isReadable = false; mi.SaveAndReimport();
        }
        static void Box(Transform root, Vector3 at, Vector3 size) { var g = new GameObject("Hitbox") { layer = Layers.Hitbox }; g.transform.SetParent(root, false); g.transform.localPosition = at; g.AddComponent<BoxCollider>().size = size; g.AddComponent<Hitbox>().Zone = HitZone.Chest; }
    }
}
