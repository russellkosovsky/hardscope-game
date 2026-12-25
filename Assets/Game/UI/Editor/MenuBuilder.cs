using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>The map catalogue with its preview pictures, and the set behind the main menu.</summary>
    public static class MenuBuilder
    {
        const string UI = "Assets/Game/UI", Stage = UI + "/Stage";
        /// <summary>In menu order. A map without its picture, or whose scene is not in the build, stays out of the menus.</summary>
        static readonly (string scene, string name, string line, bool zombies, int bots)[] Maps =
        {
            ("MP_Drydock", "Drydock", "Container port after rain. One long quay, one tight maze.", false, 6), ("MP_Outpost", "Outpost", "Desert camp at noon. Long sight lines, high towers.", false, 6), ("MP_Highline", "Highline", "Two half-built towers over a city at dusk. Snipers welcome.", false, 6), ("ZM_Blackridge", "Blackstone", "An asylum on a hill, at night, in a storm.", true, 0),
            ("ZM_WhiteHouse", "White House", "The last gala was three weeks ago. The guests stayed.", true, 0)
        };

        [MenuItem("Hardscope/UI/Build Map Catalog")] public static void Catalog()
        {
            var path = UI + "/Resources/MapCatalog.asset"; var c = AssetDatabase.LoadAssetAtPath<MapCatalog>(path); if (!c) { c = ScriptableObject.CreateInstance<MapCatalog>(); AssetDatabase.CreateAsset(c, path); }
            c.maps = Maps.Select(m => new MapEntry { scene = m.scene, displayName = m.name, description = m.line, zombies = m.zombies, suggestedBots = m.bots, preview = AssetDatabase.LoadAssetAtPath<Sprite>($"{UI}/Previews/{m.scene}.png") }).ToArray(); EditorUtility.SetDirty(c); AssetDatabase.SaveAssets(); Debug.Log($"[HS] map catalog: {string.Join(", ", c.maps.Select(m => m.scene + (m.preview ? "" : " (no preview)")))}");
        }
        /// <summary>Photographs each map, and the firing range, from its first IntroCamera marker: for the cards in the menus and the loading picture. Run again whenever a map has changed; -hsMaps MP_Outpost,MP_Drydock takes only those. A new map is taken only by name, and that puts it into the menus.</summary>
        [MenuItem("Hardscope/UI/Photograph Maps")] public static void Photograph()
        {
            Directory.CreateDirectory(UI + "/Previews"); var urp = UniversalRenderPipeline.asset; var scale = urp ? urp.renderScale : 1; if (urp) urp.renderScale = 1; var only = ScenarioRunner.Arg("-hsMaps", ""); foreach (var m in Maps) if (only.Length == 0 ? File.Exists($"{UI}/Previews/{m.scene}.png") : only.Contains(m.scene)) Shoot(m.scene); var range = only.Length == 0 || only.Contains(MenuHooks.PracticeScene) ? Shoot(MenuHooks.PracticeScene) : null; if (urp) urp.renderScale = scale;
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(UI + "/Resources/UiTheme.asset"); if (range && theme) { theme.range = range; EditorUtility.SetDirty(theme); } Catalog();
        }
        static Sprite Shoot(string scene)
        {
            var hit = AssetDatabase.FindAssets("t:Scene " + scene).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == scene); if (hit == null) return null; EditorSceneManager.OpenScene(hit, OpenSceneMode.Single); var at = MapMarker.Find(MarkerType.IntroCamera).FirstOrDefault(); if (!at) { Debug.LogWarning($"[HS] {scene} has no IntroCamera marker"); return null; }
            var cam = new GameObject("Preview").AddComponent<Camera>(); cam.transform.SetPositionAndRotation(at.transform.position, at.transform.rotation); cam.fieldOfView = 50; cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500; cam.cullingMask = ~(1 << 5); cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; for (var i = 0; i < 12; i++) Capture.Render(cam, 640, 360, false); // fog, probes and exposure settle first
            var file = $"{UI}/Previews/{scene}.png"; cam.aspect = 16 / 9f; File.WriteAllBytes(file, Capture.Render(cam, 2048, 1024, false)); /* 16:9 squeezed into powers of two, else it is not compressed: see Play.Shape */ AssetDatabase.ImportAsset(file); var ti = (TextureImporter)AssetImporter.GetAtPath(file); ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.mipmapEnabled = true; ti.filterMode = FilterMode.Trilinear; ti.maxTextureSize = 2048; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport(); Debug.Log("[HS] photographed " + scene); return AssetDatabase.LoadAssetAtPath<Sprite>(file);
        }

        [MenuItem("Hardscope/UI/Build Menu Scene")] public static void Scene()
        {
            const string tmp = "Assets/Game/Maps/_MenuStage"; AssetDatabase.DeleteAsset(tmp); var k = new MapKit("_MenuStage", GameSession.MenuScene); k.Info.playArea = new Bounds(new Vector3(0, 1.6f, 0), new Vector3(11, 4.5f, 9)); k.Info.minimapRect = new Rect(-5, -5, 10, 10);
            var conc = k.Surface("ConcreteWorn"); var cast = k.Surface("ConcreteCast"); var brick = k.Surface("BrickRed"); var plaster = k.Surface("PlasterPainted"); var iron = k.Surface("CorrugatedIron"); var wood = k.Surface("PlanksOld"); var ply = k.Surface("Plywood"); var rust = k.Surface("MetalRusty"); var green = k.Surface("MetalGreen"); var burlap = k.Surface("Burlap");
            var sun = k.Sun(15, 74, new Color(1f, 0.72f, 0.44f), 6.5f); RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Rendering/Dev/M_Sky.mat"); k.Look("Look_Menu");
            // The bay: closed on all sides but the loading door on the left.
            k.Group("Room"); k.Slab("Floor", new Vector3(-5, 0, -4), new Vector3(5.5f, 0, 3.2f), 0.3f, conc); k.Slab("Ceiling", new Vector3(-5, 3.7f, -4), new Vector3(5.5f, 3.7f, 3.2f), 0.2f, cast, cast);
            k.Wall("Back", new Vector3(5.5f, 0, 3.2f), new Vector3(-5, 0, 3.2f), 3.5f, 0.3f, brick, brick); k.Wall("Right", new Vector3(5.5f, 0, -4), new Vector3(5.5f, 0, 3.2f), 3.5f, 0.3f, plaster, brick); k.Wall("Front", new Vector3(-5, 0, -4), new Vector3(5.5f, 0, -4), 3.5f, 0.3f, plaster, brick); k.Wall("Left", new Vector3(-5, 0, 3.2f), new Vector3(-5, 0, -4), 3.5f, 0.3f, brick, brick, new Opening(1.0f, 0, 4.6f, 2.9f));
            k.Box("Shutter", new Vector3(-4.95f, 2.72f, -0.1f), new Vector3(0.06f, 0.75f, 4.6f), iron); k.Slab("Yard", new Vector3(-24, -0.02f, -16), new Vector3(-5.1f, -0.02f, 16), 0.3f, conc); k.Boxes("Beams", new[] { -3f, -0.4f, 2.2f, 4.6f }.Select(x => (new Vector3(x, 3.42f, -0.4f), new Vector3(0.18f, 0.3f, 7.1f), Quaternion.identity)), rust, 0.01f);
            k.Boxes("Pipework", new[] { (new Vector3(0.4f, 2.75f, 3.0f), new Vector3(9.8f, 0.09f, 0.09f), Quaternion.identity) }, rust, 0.03f);
            // The bench: four planks on a steel frame.
            k.Group("Bench"); k.Boxes("Top", Enumerable.Range(0, 4).Select(i => (new Vector3(0.62f + (i % 2) * 0.02f, 0.90f, -0.36f + i * 0.222f), new Vector3(2.6f, 0.05f, 0.215f), Quaternion.Euler(0, 0, 0))), wood, 0.006f); k.Boxes("Frame", new[] { (-0.6f, -0.4f), (1.84f, -0.4f), (-0.6f, 0.34f), (1.84f, 0.34f) }.Select(p => (new Vector3(p.Item1, 0.44f, p.Item2), new Vector3(0.07f, 0.87f, 0.07f), Quaternion.identity)).Concat(new[] { (new Vector3(0.62f, 0.22f, 0.34f), new Vector3(2.4f, 0.06f, 0.06f), Quaternion.identity), (new Vector3(0.62f, 0.22f, -0.4f), new Vector3(2.4f, 0.06f, 0.06f), Quaternion.identity) }), green, 0.006f);
            k.Boxes("Sandbags", new[] { (new Vector3(0.52f, 0.984f, 0.02f), new Vector3(0.20f, 0.126f, 0.27f), Quaternion.Euler(0, 6, 0)), (new Vector3(1.20f, 0.938f, 0.06f), new Vector3(0.17f, 0.034f, 0.22f), Quaternion.Euler(0, 12, 0)) }, burlap, 0.034f); k.Boxes("Crate", new[] { (new Vector3(1.62f, 1.03f, 0.22f), new Vector3(0.42f, 0.2f, 0.24f), Quaternion.Euler(0, -14, 0)) }, green, 0.012f);
            k.Group("Props"); k.Prop("Barrel", new Vector3(-1.9f, 0, 2.5f), 20); k.Prop("Barrel", new Vector3(-1.25f, 0, 2.65f), 140); k.Prop("Barrel", new Vector3(-3.9f, 0, 2.5f), 80); k.Prop("Container20_Rust", new Vector3(-14, 0, 5.5f), 84);
            k.Group("Light"); k.Lamp("Shade", new Vector3(0.9f, 2.6f, -0.35f), new Color(1f, 0.80f, 0.56f), 15f, 5, LightmapBakeType.Mixed, LightType.Spot, Vector3.down, 105); k.Lamp("Fill", new Vector3(3.6f, 2.6f, -2.8f), new Color(0.55f, 0.68f, 0.85f), 1.6f, 7);
            k.Lamp("RifleEdge", new Vector3(1.9f, 2.0f, 1.5f), new Color(0.70f, 0.82f, 1f), 9, 4, LightmapBakeType.Realtime, LightType.Spot, new Vector3(-0.9f, -0.95f, -1.4f), 50); k.Lamp("RifleKey", new Vector3(0.2f, 2.0f, -1.7f), new Color(1f, 0.86f, 0.68f), 7, 5, LightmapBakeType.Realtime, LightType.Spot, new Vector3(0.6f, -0.95f, 1.7f), 34);
            k.Lamp("TurntableKey", new Vector3(2.2f, 2.9f, -0.9f), new Color(1f, 0.9f, 0.78f), 26, 6, LightmapBakeType.Realtime, LightType.Spot, new Vector3(1.0f, -1.35f, 1.4f), 42); k.Lamp("TurntableRim", new Vector3(4.6f, 2.3f, 1.9f), new Color(0.62f, 0.78f, 1f), 22, 6, LightmapBakeType.Realtime, LightType.Spot, new Vector3(-1.3f, -0.8f, -1.3f), 44); k.Reflection(new Vector3(0.6f, 1.6f, -0.3f), new Vector3(10.4f, 3.6f, 7.1f));
            // Camera, resting places and the script that moves between them.
            var set = new GameObject("Stage").AddComponent<MenuStage>(); set.transform.SetParent(k.Root, false); Transform T(string n, Vector3 p, Vector3 e = default) { var t = new GameObject(n).transform; t.SetParent(set.transform, false); t.SetPositionAndRotation(p, Quaternion.Euler(e)); return t; }
            set.heroSpot = T("HeroCamera", new Vector3(-0.30f, 1.42f, -2.15f)); set.heroFocus = T("HeroFocus", new Vector3(0.22f, 1.10f, 0.05f)); set.heroRest = T("HeroRest", new Vector3(0.86f, 1.030f, 0.02f), new Vector3(0, -96, 0)); set.benchSpot = T("BenchCamera", new Vector3(2.45f, 1.55f, -2.1f)); set.benchFocus = T("BenchFocus", new Vector3(2.72f, 1.43f, 0.6f)); set.turntable = T("Turntable", new Vector3(3.22f, 1.52f, 0.6f));
            var cam = T("Camera", set.heroSpot.position).gameObject.AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 400; cam.fieldOfView = set.heroFov; cam.tag = "MainCamera"; cam.gameObject.AddComponent<AudioListener>(); cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; set.view = cam; cam.transform.LookAt(set.heroFocus);
            k.Finish(ScenarioRunner.Arg("-hsBake", "draft"));
            // A menu is not a map: without a MapInfo no mode starts here.
            foreach (var n in Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include)) Object.DestroyImmediate(n.gameObject); Object.DestroyImmediate(k.Info); var scene = EditorSceneManager.GetActiveScene(); EditorSceneManager.SaveScene(scene); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (var x in new[] { "NavMesh_Nav.asset", "MainMenu_Minimap.png" }) AssetDatabase.DeleteAsset(tmp + "/" + x); AssetDatabase.DeleteAsset(UI + "/MainMenu.unity"); AssetDatabase.DeleteAsset(Stage); var e1 = AssetDatabase.MoveAsset(tmp + "/MainMenu.unity", UI + "/MainMenu.unity"); var e2 = AssetDatabase.MoveAsset(tmp, Stage); AssetDatabase.SaveAssets(); Debug.Log($"[HS] menu scene built {e1} {e2}");
        }
        /// <summary>After maps or credits have changed: new credits text, new map pictures.</summary>
        public static void Refresh() { CreditsBaker.Bake(); Photograph(); }
        /// <summary>Everything this file makes.</summary>
        public static void All() { Refresh(); Scene(); }
    }
}
