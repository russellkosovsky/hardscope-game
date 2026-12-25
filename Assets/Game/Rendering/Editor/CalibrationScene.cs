using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>A small lit room and yard for testing look, bakes, movement and weapons without waiting for a real map. Scene: Dev_Range.</summary>
    public static class CalibrationScene
    {
        const string Dir = "Assets/Game/Rendering/Dev";
        static Transform _root;

        [MenuItem("Hardscope/Dev/Build Range")]
        public static void Build()
        {
            System.IO.Directory.CreateDirectory(Dir); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var map = new GameObject("Map").AddComponent<MapInfo>(); map.displayName = "Range"; map.playArea = new Bounds(new Vector3(0, 5, 20), new Vector3(60, 30, 100)); map.minimapRect = new Rect(-30, -30, 60, 100); _root = map.transform;
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(38, -35, 0); sun.color = new Color(1f, 0.93f, 0.82f); sun.intensity = 3.2f; sun.shadows = LightShadows.Soft; sun.lightmapBakeType = LightmapBakeType.Mixed; RenderSettings.sun = sun;
            var sky = Mat("M_Sky", "Skybox/Procedural", Color.white); RenderSettings.skybox = sky; RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.reflectionIntensity = 1f;

            var ground = Lit("M_Ground", new Color(0.36f, 0.35f, 0.33f), 0f, 0.25f); var wall = Lit("M_Wall", new Color(0.62f, 0.58f, 0.52f), 0f, 0.15f); var steel = Lit("M_Steel", new Color(0.45f, 0.47f, 0.5f), 1f, 0.6f); var red = Lit("M_Red", new Color(0.5f, 0.09f, 0.06f), 0f, 0.35f); var wood = Lit("M_Wood", new Color(0.35f, 0.22f, 0.12f), 0f, 0.3f);
            Box("Ground", new Vector3(0, -0.5f, 20), new Vector3(60, 1, 100), ground, "S_Concrete");
            Box("WallL", new Vector3(-30, 3, 20), new Vector3(1, 7, 100), wall, "S_Plaster"); Box("WallR", new Vector3(30, 3, 20), new Vector3(1, 7, 100), wall, "S_Plaster"); Box("WallF", new Vector3(0, 3, 70), new Vector3(60, 7, 1), red, "S_Brick"); Box("WallB", new Vector3(0, 3, -30), new Vector3(60, 7, 1), wall, "S_Brick");
            // Room with a doorway and a window, for indoor light and wallbang tests.
            Box("Room_N", new Vector3(-18, 1.75f, 14), new Vector3(12, 3.5f, 0.2f), wall, "S_Plaster"); Box("Room_W", new Vector3(-24, 1.75f, 8), new Vector3(0.2f, 3.5f, 12), wall, "S_Plaster"); Box("Room_S1", new Vector3(-21.5f, 1.75f, 2), new Vector3(5, 3.5f, 0.2f), wall, "S_Plaster"); Box("Room_S2", new Vector3(-14.5f, 1.75f, 2), new Vector3(5, 3.5f, 0.2f), wall, "S_Plaster"); Box("Room_SLintel", new Vector3(-18, 2.9f, 2), new Vector3(2, 1.2f, 0.2f), wall, "S_Plaster");
            Box("Room_E1", new Vector3(-12, 0.5f, 8), new Vector3(0.2f, 1f, 12), wall, "S_Plaster"); Box("Room_E2", new Vector3(-12, 3.1f, 8), new Vector3(0.2f, 0.8f, 12), wall, "S_Plaster"); Box("Roof", new Vector3(-18, 3.6f, 8), new Vector3(12.4f, 0.2f, 12.4f), red, "S_Wood");
            // Movement course: steps, ramps, mantles 0.5-2.2 m, slide gap.
            for (var i = 0; i < 6; i++) Box("Step" + i, new Vector3(12 + i * 0.6f, 0.1f + i * 0.2f, 6), new Vector3(0.6f, 0.2f + i * 0.4f, 4), ground, "S_Concrete");
            Box("Landing", new Vector3(17.6f, 0.6f, 6), new Vector3(4, 1.2f, 4), ground, "S_Concrete"); var ramp = Box("Ramp", new Vector3(17.6f, 0.52f, 12.6f), new Vector3(4, 0.2f, 9.3f), ground, "S_Concrete"); ramp.transform.rotation = Quaternion.Euler(7.4f, 0, 0);
            var h = new[] { 0.5f, 0.9f, 1.3f, 1.7f, 2.2f }; for (var i = 0; i < h.Length; i++) Box($"Ledge_{h[i]:0.0}", new Vector3(8 + i * 3.4f, h[i] / 2, 22), new Vector3(3, h[i], 2), i % 2 == 0 ? steel : wood, i % 2 == 0 ? "S_Metal" : "S_Wood");
            Box("SlideBar", new Vector3(-6, 1.65f, 20), new Vector3(8, 0.9f, 0.3f), steel, "S_Metal"); Box("Sheet", new Vector3(-20, 1, 26), new Vector3(3, 2, 0.02f), steel, "S_Metal"); Box("Plank", new Vector3(-16, 1, 26), new Vector3(3, 2, 0.08f), wood, "S_Wood");
            for (var i = 0; i < 7; i++) { var s = GameObject.CreatePrimitive(PrimitiveType.Sphere); s.name = "Ball" + i; s.transform.SetParent(_root); s.transform.position = new Vector3(-3 + i, 0.4f, 4); s.transform.localScale = Vector3.one * 0.8f; s.GetComponent<Renderer>().sharedMaterial = Lit("M_Ball" + i, new Color(0.8f, 0.8f, 0.8f), i < 4 ? 1 : 0, 0.25f * (i % 4) + 0.15f); }

            var lamp = new GameObject("Lamp").AddComponent<Light>(); lamp.transform.SetParent(_root); lamp.transform.position = new Vector3(-18, 3.1f, 8); lamp.type = LightType.Point; lamp.range = 9; lamp.intensity = 12; lamp.color = new Color(1f, 0.72f, 0.42f); lamp.shadows = LightShadows.Soft; lamp.lightmapBakeType = LightmapBakeType.Mixed;
            Marker("Spawn_A", MarkerType.SpawnAlpha, new Vector3(0, 0, -4), 0); Marker("Spawn_B", MarkerType.SpawnBravo, new Vector3(0, 0, 62), 180); Marker("Spawn_Z", MarkerType.ZmPlayerSpawn, new Vector3(2, 0, -4), 0);
            for (var i = 0; i < 6; i++) { Marker("Any" + i, MarkerType.SpawnAny, new Vector3(-24 + i * 9, 0, 40 + i % 2 * 14), i * 60); Marker("Lane" + i, MarkerType.Lane, new Vector3(-20 + i * 8, 0, 8 + i % 3 * 18), 0).id = "mid"; }

            var pv = new GameObject("ProbeVolume").AddComponent<ProbeVolume>(); pv.mode = ProbeVolume.Mode.Scene; pv.transform.SetParent(_root);
            var rp = new GameObject("Reflection").AddComponent<ReflectionProbe>(); rp.transform.SetParent(_root); rp.transform.position = new Vector3(0, 2.5f, 10); rp.size = new Vector3(60, 10, 80); rp.boxProjection = true; rp.mode = ReflectionProbeMode.Baked; rp.resolution = 256;
            var nav = new GameObject("Nav").AddComponent<NavMeshSurface>(); nav.transform.SetParent(_root); nav.collectObjects = CollectObjects.All; nav.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders; nav.layerMask = 1 << Layers.Default | 1 << Layers.PlayerClip;

            var vol = new GameObject("Look").AddComponent<Volume>(); vol.isGlobal = true; vol.transform.SetParent(_root); var p = Look(); vol.sharedProfile = p;
            EditorSceneManager.SaveScene(scene, Dir + "/Dev_Range.unity"); MapBake.Bake("draft"); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); Debug.Log("[HS] Dev_Range built");
        }

        static VolumeProfile Look()
        {
            var path = Dir + "/Look_Range.asset"; AssetDatabase.DeleteAsset(path); var p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path);
            T Add<T>() where T : VolumeComponent { var c = p.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, p); return c; }
            Add<Tonemapping>().mode.value = TonemappingMode.ACES; var b = Add<Bloom>(); b.threshold.value = 1.1f; b.intensity.value = 0.25f; b.scatter.value = 0.65f;
            var ca = Add<ColorAdjustments>(); ca.postExposure.value = 0.1f; ca.contrast.value = 8f; ca.saturation.value = -6f; Add<Vignette>().intensity.value = 0.2f;
            EditorUtility.SetDirty(p); return p;
        }

        static MapMarker Marker(string n, MarkerType t, Vector3 p, float yaw) { var m = new GameObject(n).AddComponent<MapMarker>(); m.transform.SetParent(_root); m.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); m.type = t; return m; }
        static GameObject Box(string n, Vector3 c, Vector3 size, Material m, string surface)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.SetParent(_root); g.transform.position = c; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m; g.isStatic = true; g.GetComponent<Collider>().sharedMaterial = Phys(surface);
            g.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.Lightmaps; return g;
        }
        public static PhysicsMaterial Phys(string name)
        {
            const string d = "Assets/Game/Environment/Physics"; System.IO.Directory.CreateDirectory(d); var path = $"{d}/{name}.asset"; var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (!m) { m = new PhysicsMaterial(name) { dynamicFriction = 0.6f, staticFriction = 0.6f, bounciness = 0.05f }; AssetDatabase.CreateAsset(m, path); }
            return m;
        }
        static Material Mat(string n, string shader, Color c)
        {
            var path = $"{Dir}/{n}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            return m;
        }
        static Material Lit(string n, Color c, float metallic, float smooth) { var m = Mat(n, "Universal Render Pipeline/Lit", c); m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metallic); m.SetFloat("_Smoothness", smooth); m.enableInstancing = true; EditorUtility.SetDirty(m); return m; }
    }
}
