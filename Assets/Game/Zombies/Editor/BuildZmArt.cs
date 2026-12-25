using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Turns the models from Tools/zombies/art.sh into finished prefabs in Zombies/Resources/Zm. Safe to run again.
    /// Strengths are set by the pictures of ZmShowcase. The night look turns light into white, not into colour: a coloured face is richest at 0.5 to 0.7, pale at 1.5 and white at 3, so faces stay near 1, only small bulbs go above,
    /// and lamps keep half a metre away from paint.
    /// </summary>
    public static class BuildZmArt
    {
        const string Art = "Assets/Game/Zombies/Art", Out = "Assets/Game/Zombies/Resources/Zm"; static readonly Color Warm = new(1f, 0.7f, 0.38f), Amber = new(1f, 0.62f, 0.27f);

        [MenuItem("Hardscope/Zombies/Build Art")]
        public static void Build()
        {
            Directory.CreateDirectory(Out); foreach (var d in Directory.GetDirectories(Art)) Import(Path.GetFileName(d)); AssetDatabase.Refresh();
            foreach (var p in ZmPerks.All) Machine("Perk_" + p.Id, root => Perk(root, p));
            Machine("Forge", root =>
            {
                var m = root.AddComponent<ZmMachine>(); m.mover = Child(root, "Mover"); m.slot = Point(root, "Slot", new Vector3(0, 1.19f, 0.52f)); m.glowing = Glowing(root); m.flicker = 0.2f;
                m.lamps = new[] { Lamp(root, new Vector3(0, 1.32f, 0.9f), new Color(1f, 0.42f, 0.12f), 0.8f, 3.6f), Lamp(root, new Vector3(-0.6f, 1.45f, 1.3f), Warm, 0.35f, 3.6f) };
            });
            Machine("Crate", root => { var m = root.AddComponent<ZmMachine>(); m.mover = Child(root, "Mover"); m.slot = Point(root, "Slot", new Vector3(0, 0.6f, 0)); m.glowing = Glowing(root); m.flicker = 0.08f; m.lamps = new[] { Lamp(root, new Vector3(0, 0.95f, 0.55f), new Color(1f, 0.72f, 0.36f), 0.9f, 4f) }; });
            Machine("CrateSpot", null);
            Machine("Power", root => { var m = root.AddComponent<ZmMachine>(); m.mover = Child(root, "Mover"); m.mover.localRotation = Quaternion.Euler(28, 0, 0); m.glowing = Glowing(root); m.lamps = new[] { Lamp(root, new Vector3(0, 0.95f, 0.9f), new Color(1f, 0.66f, 0.36f), 1.1f, 3f) }; });
            Machine("TrapSwitch", root => { var m = root.AddComponent<ZmMachine>(); m.mover = Child(root, "Mover"); m.glowing = Glowing(root); m.lamps = new[] { Lamp(root, new Vector3(0, 0.15f, 0.7f), new Color(1f, 0.64f, 0.36f), 0.5f, 2.2f) }; });
            Machine("TrapPole", null); BuildZmPowerUps.Build();
            for (var i = 0; i < 4; i++) Plank(i);
            AssetDatabase.SaveAssets(); Debug.Log("[HS] zombies art built: " + Directory.GetFiles(Out, "*.prefab").Length + " prefabs");
        }

        /// <summary>The Gardener's roots and the earth they tear open: models and pictures of Tools/zombies/roots.py.</summary>
        [MenuItem("Hardscope/Zombies/Build Roots")]
        public static void Roots() { Import("Boss_Root"); AssetDatabase.Refresh(); Machine("Boss_Root", root => { foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) if (r.name == "Ring") r.shadowCastingMode = ShadowCastingMode.Off; }); AssetDatabase.SaveAssets(); }

        static void Perk(GameObject root, ZmPerks.Info p)
        {
            var m = root.AddComponent<ZmMachine>(); m.slot = Point(root, "Slot", new Vector3(-0.12f, 0.45f, 0.75f)); m.glowing = Glowing(root); m.flicker = 0.14f;
            m.lamps = new[] { Lamp(root, new Vector3(0, 1.34f, 0.66f), Color.Lerp(Warm, p.Light, 0.4f), 0.17f, 1.1f), Lamp(root, new Vector3(0, 1.5f, 1.65f), Color.Lerp(Warm, p.Light, 0.55f), 1.5f, 4.6f) };
        }

        /// <summary>Light paint throws a lamp straight back, so it is a little darker than on the tin. Fleetfoot stands under the lamp post in the yard.</summary>
        static float Paint(string machine) => machine switch { "Perk_secondwind" => 0.82f, "Perk_hairtrigger" => 0.72f, "Perk_fleetfoot" => 0.4f, _ => 1f };

        /// <summary>The pool of light under a power-up. It shines down from below the model: a lamp inside it would burn whatever hangs a finger's breadth away.</summary>
        static void Pool(GameObject root) { var l = Lamp(root, new Vector3(0, -0.25f, 0), Amber, 2.4f, 5f); l.transform.localRotation = Quaternion.Euler(90, 0, 0); l.type = LightType.Spot; l.spotAngle = 150; l.innerSpotAngle = 50; }

        static void Machine(string name, System.Action<GameObject> fit)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}/{name}/SM_{name}.fbx"); if (!model) { Debug.LogError("[HS] no model " + name); return; }
            var root = Object.Instantiate(model); root.name = name; root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); if (!root.GetComponentInChildren<MeshFilter>(true)) { Object.DestroyImmediate(root); return; }
            if (root.GetComponent<MeshFilter>()) { var holder = new GameObject(name); root.name = "Body"; root.transform.SetParent(holder.transform, false); root = holder; }
            Dress(root, name); Levels(root); fit?.Invoke(root); PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/{name}.prefab"); Object.DestroyImmediate(root);
        }

        static void Plank(int i)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}/Planks/SM_Planks.fbx"); if (!model) return;
            var src = Object.Instantiate(model); var part = src.GetComponentsInChildren<MeshFilter>().First(f => f.name == "Plank" + i); var root = new GameObject("Plank_" + i); var g = Object.Instantiate(part.gameObject, root.transform); g.name = "Body"; g.transform.localPosition = Vector3.zero; Object.DestroyImmediate(src); Dress(root, "Planks");
            var b = root.AddComponent<BoxCollider>(); b.size = new Vector3(1.66f, 0.155f, 0.028f); b.sharedMaterial = CalibrationScene.Phys("S_Wood"); PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/Plank_{i}.prefab"); Object.DestroyImmediate(root);
        }

        /// <summary>Gives every part its material by the slot name the modeller used.</summary>
        static void Dress(GameObject root, string name)
        {
            var body = Baked(name); foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterials = r.sharedMaterials.Select(_ => Pick(r.name.Replace("_LOD1", ""), name, body)).ToArray(); r.shadowCastingMode = r.name is "Glass" or "Glow" or "Sign" or "Hot" ? ShadowCastingMode.Off : ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.BlendProbes;
            }
        }
        static Material Pick(string part, string name, Material body) => part switch { "Sign" => Sign(Paint(name)), "Glow" => name == "Crate" ? Glow("M_ZmCrateGlow", new Color(1f, 0.5f, 0.15f), 0.6f) : Glow("M_ZmGlow", Warm, 3f), "Hot" => Glow("M_ZmHot", new Color(1f, 0.3f, 0.03f), 0.75f), "Glass" => Glass(), "Bottles" => Bottle(name), _ => body };

        static void Levels(GameObject root)
        {
            var low = root.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.EndsWith("_LOD1")).ToArray(); if (low.Length == 0) return;
            var all = root.GetComponentsInChildren<MeshRenderer>(); var high = all.Except(low).ToArray(); var lows = low.Select(l => l.name.Replace("_LOD1", "")).ToArray(); var rest = high.Where(h => !lows.Contains(h.name)).ToArray();
            var g = root.AddComponent<LODGroup>(); g.SetLODs(new[] { new LOD(0.32f, high), new LOD(0.02f, low.Concat(rest).ToArray()) }); g.RecalculateBounds();
        }

        static Renderer[] Glowing(GameObject root) => root.GetComponentsInChildren<MeshRenderer>().Where(r => r.name is "Sign" or "Glow" or "Hot" or "Bottles").ToArray();
        static Transform Child(GameObject root, string n) => root.GetComponentsInChildren<Transform>().First(t => t.name == n);
        static Transform Point(GameObject root, string n, Vector3 p) { var t = new GameObject(n).transform; t.SetParent(root.transform, false); t.localPosition = p; return t; }
        static Light Lamp(GameObject root, Vector3 p, Color c, float intensity, float range) { var l = Point(root, "Lamp", p).gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime; return l; }

        // ---- materials ----
        static Material Get(string path)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { Directory.CreateDirectory(Path.GetDirectoryName(path)!); m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            EditorUtility.SetDirty(m); return m;
        }
        static Color Grey(float v) => new(v, v, v);
        static Texture2D Tex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        static Material Baked(string n)
        {
            var d = $"{Art}/{n}/"; var m = Get(d + "M_" + n + ".mat"); m.SetTexture("_BaseMap", Tex(d + "T_" + n + "_BC.jpg")); m.SetColor("_BaseColor", Grey(Paint(n))); m.SetTexture("_BumpMap", Tex(d + "T_" + n + "_N.png")); m.SetTexture("_MetallicGlossMap", Tex(d + "T_" + n + "_MAS.png")); m.SetTexture("_OcclusionMap", Tex(d + "T_" + n + "_MAS.png"));
            m.SetFloat("_Smoothness", 1f); m.SetFloat("_OcclusionStrength", 0.9f); m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP");
            if (n.StartsWith("PowerUp_")) m.SetColor("_BaseColor", Grey(0.4f)); // lives by its own glow, so it looks the same in a dark ward and under the moon
            if (n.StartsWith("PowerUp_")) m.Glow(new Color(1.2f, 0.95f, 0.62f) * (n is "PowerUp_Resupply" or "PowerUp_Nuke" ? 0.58f : n == "PowerUp_Deathblow" ? 0.8f : 1f), m.GetTexture("_BaseMap")); return m;
        }
        /// <summary>Matt, not glossy: a shine lies over the letters like fog when a lamp hangs near.</summary>
        static Material Sign(float paint) { var m = Get(Art + "/Signs/M_ZmSigns" + (paint < 1f ? Mathf.RoundToInt(paint * 100) : "") + ".mat"); var t = Tex(Art + "/Signs/T_ZmSigns_BC.jpg"); m.SetTexture("_BaseMap", t); m.SetColor("_BaseColor", Grey(paint)); m.SetFloat("_Smoothness", 0.12f); m.SetFloat("_Metallic", 0); m.Glow(new Color(0.42f, 0.37f, 0.3f) * Mathf.Lerp(0.4f, 1f, paint), t); return m; }
        /// <summary>Nearly black without its glow, or the lamp beside it bleaches it.</summary>
        static Material Glow(string n, Color c, float k) { var m = Get($"{Art}/Signs/{n}.mat"); m.SetColor("_BaseColor", Color.Lerp(Color.black, c, 0.06f)); m.SetFloat("_Smoothness", 0.6f); m.Glow(c * k); return m; }
        static Material Bottle(string machine)
        {
            var c = ZmPerks.TryFind(machine.Replace("Perk_", ""), out var p) ? p.Light : Color.white; var m = Get($"{Art}/{machine}/M_Bottles.mat"); m.SetColor("_BaseColor", new Color(c.r * 0.35f, c.g * 0.3f, c.b * 0.28f)); m.SetFloat("_Smoothness", 0.93f); m.SetFloat("_Metallic", 0f); m.Glow(new Color(c.r * c.r, c.g * c.g, c.b * c.b) * 0.5f); return m;
        }
        static Material Glass()
        {
            var m = Get(Art + "/Signs/M_ZmGlass.mat"); m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetOverrideTag("RenderType", "Transparent"); m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0); m.renderQueue = (int)RenderQueue.Transparent;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); m.SetFloat("_BlendModePreserveSpecular", 1); m.SetColor("_BaseColor", new Color(0.55f, 0.6f, 0.55f, 0.06f)); m.SetFloat("_Smoothness", 0.92f); m.SetShaderPassEnabled("ShadowCaster", false); return m;
        }

        static void Import(string name)
        {
            foreach (var f in Directory.GetFiles($"{Art}/{name}"))
            {
                var path = f.Replace('\\', '/'); if (path.EndsWith(".fbx")) { var mi = (ModelImporter)AssetImporter.GetAtPath(path); if (!mi) { AssetDatabase.ImportAsset(path); mi = (ModelImporter)AssetImporter.GetAtPath(path); } if (mi.importAnimation || mi.importNormals != ModelImporterNormals.Import || mi.animationType != ModelImporterAnimationType.None) { mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None; mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.importCameras = mi.importLights = false; mi.SaveAndReimport(); } }
                if (!path.EndsWith(".jpg") && !path.EndsWith(".png")) continue;
                AssetDatabase.ImportAsset(path); var ti = (TextureImporter)AssetImporter.GetAtPath(path); var normal = path.EndsWith("_N.png"); var linear = path.EndsWith("_MAS.png"); var ps = ti.GetPlatformTextureSettings("Standalone"); var want = normal ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7; if (ps.overridden && ps.format == want && ti.sRGBTexture == !(normal || linear)) continue;
                ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; ti.sRGBTexture = !(normal || linear); ti.mipmapEnabled = true; ti.streamingMipmaps = true; ti.anisoLevel = 6; ps.overridden = true; ps.format = want; ps.maxTextureSize = 2048; ti.SetPlatformTextureSettings(ps); ti.SaveAndReimport();
            }
        }

        /// <summary>Everything in one editor launch: materials, models, chalk, pictures.</summary>
        public static void All() { BuildZmMaterials.Build(); Build(); BuildZmChalk.Build(); Shots(); }

        /// <summary>Pictures of every finished model on a turntable-like stage. Tools/u.py method ...BuildZmArt.Shots -- -hsOut dir</summary>
        public static void Shots()
        {
            var dir = ScenarioRunner.Arg("-hsOut", ".swarm/art"); Directory.CreateDirectory(dir); var only = ScenarioRunner.Arg("-hsOnly", ""); var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.13f, 0.135f, 0.15f); var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); var wall = GameObject.CreatePrimitive(PrimitiveType.Plane); wall.transform.rotation = Quaternion.Euler(90, 0, 0); wall.transform.position = new Vector3(0, 0, -0.06f); wall.transform.localScale = Vector3.one * 2;
            var grey = new Material(Shader.Find("Universal Render Pipeline/Lit")); grey.SetColor("_BaseColor", new Color(0.26f, 0.25f, 0.23f)); grey.SetFloat("_Smoothness", 0.3f); floor.GetComponent<Renderer>().sharedMaterial = wall.GetComponent<Renderer>().sharedMaterial = grey;
            var vol = new GameObject("Look").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Game/Zombies/Dev/Look_Dev.asset");
            Light L(Vector3 p, Color c, float i, float r) { var l = new GameObject("L").AddComponent<Light>(); l.type = LightType.Point; l.transform.position = p; l.color = c; l.intensity = i; l.range = r; l.shadows = LightShadows.Soft; return l; }
            L(new Vector3(-2.2f, 3f, 2.6f), new Color(1f, 0.8f, 0.58f), 22, 9); L(new Vector3(2.8f, 1.8f, 1.8f), new Color(0.6f, 0.75f, 1f), 9, 8); var probe = new GameObject("Probe").AddComponent<ReflectionProbe>(); probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting; probe.transform.position = new Vector3(0, 1.4f, 2.4f); probe.size = Vector3.one * 20; probe.RenderProbe();
            var cam = new GameObject("Cam").AddComponent<Camera>(); cam.nearClipPlane = 0.02f; cam.backgroundColor = Color.black; cam.clearFlags = CameraClearFlags.SolidColor; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
            foreach (var path in Directory.GetFiles(Out, "*.prefab").OrderBy(p => p))
            {
                var n = Path.GetFileNameWithoutExtension(path); if (only.Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(n, only)) continue; var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\', '/'))); var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                if (b.size.y < 1f && b.min.y < 0) { g.transform.position = new Vector3(0, 1.2f, 0.6f); b.center += g.transform.position; } var tris = g.GetComponentsInChildren<MeshFilter>().Where(f => !f.name.EndsWith("_LOD1")).Sum(f => f.sharedMesh.triangles.Length / 3); var size = b.extents.magnitude;
                foreach (var (tag, yaw, k, up) in new[] { ("a", 196f, 2.3f, 0.02f), ("b", 150f, 1.45f, 0.16f) }) { cam.fieldOfView = 34; var rot = Quaternion.Euler(tag == "a" ? 4 : 10, yaw, 0); cam.transform.SetPositionAndRotation(b.center + Vector3.up * size * up - rot * Vector3.forward * size * k * 1.55f, rot); for (var i = 0; i < 4; i++) Capture.Render(cam, 320, 180, false); File.WriteAllBytes($"{dir}/{n}_{tag}.png", Capture.Render(cam, 1100, 1100, false)); }
                Debug.Log($"[HS] {n}: {tris} triangles, {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00} m, z from {b.min.z:0.00}"); Object.DestroyImmediate(g);
            }
        }
    }
}
