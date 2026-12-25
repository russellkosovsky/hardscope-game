using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>A two-room test house with a yard and one of every zombies marker. Scene: Dev_Zombies.</summary>
    public static class BuildDevZombies
    {
        const string Dir = "Assets/Game/Zombies/Dev"; const float H = 3.4f, T = 0.3f; static Transform _root;
        struct Hole { public float At, Width, Sill, Head; public Hole(float at, float width, float sill, float head) { At = at; Width = width; Sill = sill; Head = head; } }

        [MenuItem("Hardscope/Dev/Build Zombies House")]
        public static void Build()
        {
            System.IO.Directory.CreateDirectory(Dir); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var map = new GameObject("Map").AddComponent<MapInfo>(); _root = map.transform; map.displayName = "Test House"; map.ambienceCue = Cues.AmbBlackridge; map.playArea = new Bounds(new Vector3(8, 5, 5), new Vector3(70, 30, 70)); map.minimapRect = new Rect(-25, -28, 70, 70);
            var ground = Lit("M_DevGround", new Color(0.2f, 0.19f, 0.17f), 0.25f); var wall = Lit("M_DevWall", new Color(0.46f, 0.43f, 0.37f), 0.2f); var floor = Lit("M_DevFloor", new Color(0.24f, 0.2f, 0.16f), 0.4f); var wood = Lit("M_DevWood", new Color(0.3f, 0.2f, 0.12f), 0.3f);
            Box("Ground", new Vector3(8, -0.5f, 5), new Vector3(70, 1, 70), ground, "S_Concrete"); Box("FloorWard", new Vector3(0, -0.49f, 0), new Vector3(16, 1, 12), floor, "S_Wood"); Box("FloorHall", new Vector3(16.15f, -0.49f, 0), new Vector3(15.7f, 1, 12), floor, "S_Wood");
            WallX("South", -8, 24.3f, -6.15f, wall, new Hole(0, 1.4f, 0.85f, 2.25f), new Hole(16, 1.4f, 0.85f, 2.25f)); WallX("North", -8, 24.3f, 6.15f, wall, new Hole(-4, 1.8f, 0, 2.4f), new Hole(18, 2.2f, 0, 2.5f));
            WallZ("West", -6.3f, 6.3f, -8.15f, wall, new Hole(0, 1.4f, 0.85f, 2.25f)); WallZ("Middle", -6, 6, 8.15f, wall, new Hole(-2.5f, 1.8f, 0, 2.4f), new Hole(3.5f, 2f, 0, 2.4f)); WallZ("East", -6.3f, 6.3f, 24.15f, wall, new Hole(1, 1.4f, 0.85f, 2.25f));
            Box("Roof", new Vector3(8, H + 0.1f, 0), new Vector3(32.8f, 0.2f, 12.9f), wood, "S_Wood"); WallX("YardN", -8, 24.3f, 22, wall); WallZ("YardW", 6.3f, 22, -8.15f, wall); WallZ("YardE", 6.3f, 22, 24.15f, wall); Box("Planter", new Vector3(8, 0.45f, 14), new Vector3(3.4f, 0.9f, 3.4f), wall, "S_Brick");

            for (var i = 0; i < 2; i++) Mark("Spawn" + i, MarkerType.ZmPlayerSpawn, new Vector3(-2 + i * 2, 0, 1), 90, "ward");
            Barrier("ward_s", new Vector3(0, 0.85f, -6.15f), 0, "ward"); Barrier("ward_w", new Vector3(-8.15f, 0.85f, 0), 90, "ward"); Barrier("hall_s", new Vector3(16, 0.85f, -6.15f), 0, "hall"); Barrier("hall_e", new Vector3(24.15f, 0.85f, 1), -90, "hall");
            Door("Door_ward_hall", new Vector3(8.15f, 0, -2.5f), 90, new Vector3(1.8f, 2.4f, T), "ward,hall", 750, "", wood, false); Door("Debris_ward_hall", new Vector3(8.15f, 0, 3.5f), 90, new Vector3(2f, 2.4f, 0.6f), "ward,hall", 1000, "", wood, true);
            Door("Door_ward_yard", new Vector3(-4, 0, 6.15f), 0, new Vector3(1.8f, 2.4f, T), "ward,yard", 0, "power", wood, false); Mark("Join_hall_yard", MarkerType.ZmDoor, new Vector3(18, 0, 6.15f), 0, "hall,yard").param = "open";
            for (var i = 0; i < 4; i++) { Mark("Riser" + i, MarkerType.ZmRiser, new Vector3(-3 + i * 7.3f, 0, 10 + i % 2 * 8), 0, "yard"); Mark("Hound" + i, MarkerType.ZmHoundSpawn, new Vector3(-1 + i * 7, 0, 18 - i % 2 * 7), 0, "yard"); }
            Mark("RiserHall", MarkerType.ZmRiser, new Vector3(20, 0, 3), 0, "hall"); Mark("HoundWard", MarkerType.ZmHoundSpawn, new Vector3(-5, 0, -4), 0, "ward"); Mark("HoundWard2", MarkerType.ZmHoundSpawn, new Vector3(5, 0, 4), 0, "ward"); Mark("HoundHall", MarkerType.ZmHoundSpawn, new Vector3(13, 0, 3), 0, "hall");
            var perks = new (string id, Vector3 at, float yaw, string zone)[] { ("secondwind", new Vector3(-6.5f, 0, 6), 180, "ward"), ("ironhide", new Vector3(3, 0, 6), 180, "ward"), ("quickhands", new Vector3(11, 0, 6), 180, "hall"), ("hairtrigger", new Vector3(22, 0, 6), 180, "hall"), ("fleetfoot", new Vector3(20.5f, 0, -6), 0, "hall"), ("deadeye", new Vector3(-7.9f, 0, 14), 90, "yard") };
            foreach (var p in perks) Mark("Perk_" + p.id, MarkerType.ZmPerk, p.at, p.yaw, p.zone).param = p.id;
            Mark("Box0", MarkerType.ZmBox, new Vector3(-5.5f, 0, -5.4f), 0, "ward").param = "start"; Mark("Box1", MarkerType.ZmBox, new Vector3(12, 0, -5.4f), 0, "hall"); Mark("Box2", MarkerType.ZmBox, new Vector3(8, 0, 21.2f), 180, "yard");
            Mark("Power", MarkerType.ZmPower, new Vector3(24, 0, -3.5f), -90, "hall"); Mark("Forge", MarkerType.ZmForge, new Vector3(24, 0, 14), -90, "yard");
            var trap = Mark("Trap", MarkerType.ZmTrap, new Vector3(18, 0, 6.15f), 0, "hall"); trap.size = new Vector3(2.2f, 2.5f, 1f); var sw = new GameObject("Switch").transform; sw.SetParent(trap.transform, false); sw.position = new Vector3(15.8f, 1.35f, 6f); sw.rotation = Quaternion.Euler(0, 180, 0);
            Wallbuy("spx", new Vector3(5.5f, 1.4f, 6), 180, "ward"); Wallbuy("carbine", new Vector3(8.31f, 1.4f, 0.5f), 90, "hall"); Wallbuy("ak", new Vector3(3, 1.4f, 21.85f), 180, "yard"); Wallbuy("frag", new Vector3(-7.99f, 1.4f, 3.5f), 90, "ward");

            var moon = new GameObject("Moon").AddComponent<Light>(); moon.transform.SetParent(_root); moon.type = LightType.Directional; moon.transform.rotation = Quaternion.Euler(48, 28, 0); moon.color = new Color(0.62f, 0.74f, 1f); moon.intensity = 0.9f; moon.shadows = LightShadows.Soft; RenderSettings.sun = moon;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.055f, 0.06f, 0.075f); RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.018f; RenderSettings.fogColor = new Color(0.03f, 0.036f, 0.045f);
            Lamp("LampWard", new Vector3(-3, 3, 0), new Color(1f, 0.72f, 0.42f), 22, false, true); Lamp("LampWard2", new Vector3(4, 3, 2), new Color(1f, 0.72f, 0.42f), 14, true, false); Lamp("LampHall", new Vector3(13, 3, 0), new Color(1f, 0.75f, 0.45f), 20, true, true); Lamp("LampHall2", new Vector3(20, 3, 0), new Color(0.8f, 0.92f, 1f), 16, true, false); Lamp("LampYard", new Vector3(8, 4.5f, 14), new Color(1f, 0.6f, 0.28f), 45, true, true); Lamp("LampGate", new Vector3(-6, 3.4f, 7), new Color(1f, 0.62f, 0.3f), 20, false, false);
            var intro = Mark("Intro0", MarkerType.IntroCamera, new Vector3(-7, 2.4f, 5), 125, ""); intro.transform.rotation = Quaternion.Euler(14, 125, 0);

            var nav = new GameObject("Nav").AddComponent<NavMeshSurface>(); nav.transform.SetParent(_root); nav.collectObjects = CollectObjects.All; nav.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders; nav.layerMask = 1 << Layers.Default | 1 << Layers.PlayerClip;
            var vol = new GameObject("Look").AddComponent<Volume>(); vol.transform.SetParent(_root); vol.isGlobal = true; vol.sharedProfile = Look(); EditorSceneManager.SaveScene(scene, Dir + "/Dev_Zombies.unity"); MapBake.Bake("nav"); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); Debug.Log("[HS] Dev_Zombies built");
        }

        static VolumeProfile Look()
        {
            var path = Dir + "/Look_Dev.asset"; AssetDatabase.DeleteAsset(path); var p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path);
            U Add<U>() where U : VolumeComponent { var c = p.Add<U>(true); c.name = typeof(U).Name; AssetDatabase.AddObjectToAsset(c, p); return c; }
            Add<Tonemapping>().mode.value = TonemappingMode.ACES; var b = Add<Bloom>(); b.threshold.value = 1.05f; b.intensity.value = 0.3f; b.scatter.value = 0.65f; var ca = Add<ColorAdjustments>(); ca.postExposure.value = 0.45f; ca.contrast.value = 6f; ca.saturation.value = -8f; Add<Vignette>().intensity.value = 0.24f; EditorUtility.SetDirty(p); return p;
        }

        // ---- helpers ----
        static MapMarker Mark(string n, MarkerType t, Vector3 p, float yaw, string zone) { var m = new GameObject(n).AddComponent<MapMarker>(); m.transform.SetParent(_root); m.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); m.type = t; m.zone = zone; m.id = n; if (t is MarkerType.ZmPerk or MarkerType.ZmForge or MarkerType.ZmPower) { m.size = t == MarkerType.ZmForge ? new Vector3(2.4f, 2.2f, 1.3f) : t == MarkerType.ZmPower ? new Vector3(1.1f, 1.9f, 0.3f) : new Vector3(1.1f, 2.1f, 0.9f); m.transform.position += m.transform.forward * (m.size.z / 2f); } return m; }
        static void Wallbuy(string id, Vector3 p, float yaw, string zone) => Mark("Buy_" + id, MarkerType.ZmWallBuy, p, yaw, zone).param = id;
        static void Barrier(string id, Vector3 p, float yaw, string zone)
        {
            var m = Mark("Barrier_" + id, MarkerType.ZmBarrier, p, yaw, zone); m.id = id; m.size = new Vector3(1.4f, 1.4f, T);
            for (var i = 0; i < 2; i++) { var s = new GameObject("From" + i).transform; s.SetParent(m.transform, false); s.localPosition = new Vector3(-4 + i * 8, -p.y, -8); }
        }
        static void Door(string id, Vector3 p, float yaw, Vector3 size, string zones, int cost, string how, Material mat, bool debris)
        {
            var m = Mark(id, MarkerType.ZmDoor, p, yaw, zones); m.size = size; m.cost = cost; m.param = how; var mod = m.gameObject.AddComponent<NavMeshModifier>(); mod.ignoreFromBuild = true;
            if (!debris) { Child(m.transform, "Door", new Vector3(0, size.y / 2, 0), new Vector3(size.x, size.y, 0.06f), Quaternion.identity, mat); return; }
            var rng = new System.Random(3); for (var i = 0; i < 9; i++) Child(m.transform, "Piece" + i, new Vector3((float)rng.NextDouble() * 1.3f - 0.65f, 0.2f + i * 0.23f, (float)rng.NextDouble() * 0.3f - 0.15f), new Vector3(0.5f + (float)rng.NextDouble(), 0.18f + (float)rng.NextDouble() * 0.2f, 0.35f), Quaternion.Euler((float)rng.NextDouble() * 30, (float)rng.NextDouble() * 60 - 30, (float)rng.NextDouble() * 40 - 20), mat);
        }
        static void Child(Transform parent, string n, Vector3 at, Vector3 size, Quaternion r, Material m) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.SetParent(parent, false); g.transform.localPosition = at; g.transform.localRotation = r; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m; g.GetComponent<Collider>().sharedMaterial = CalibrationScene.Phys("S_Wood"); }
        static void Lamp(string n, Vector3 p, Color c, float intensity, bool power, bool shadows)
        {
            var g = new GameObject(n); g.transform.SetParent(_root); g.transform.position = p; var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = 13; l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(bulb.GetComponent<Collider>()); bulb.transform.SetParent(g.transform, false); bulb.transform.localScale = Vector3.one * 0.14f; bulb.transform.localPosition = Vector3.up * 0.12f; var m = Lit("M_" + n, c, 0.5f); m.Glow(c * 6f); bulb.GetComponent<Renderer>().sharedMaterial = m; bulb.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            if (power) { var k = g.AddComponent<MapMarker>(); k.type = MarkerType.ZmPowerLight; k.id = n; }
        }
        static void WallX(string n, float x0, float x1, float z, Material m, params Hole[] holes) => Wall(n, x0, x1, holes, (c, w, y, h) => Box(n, new Vector3(c, y, z), new Vector3(w, h, T), m, "S_Plaster"));
        static void WallZ(string n, float z0, float z1, float x, Material m, params Hole[] holes) => Wall(n, z0, z1, holes, (c, w, y, h) => Box(n, new Vector3(x, y, c), new Vector3(T, h, w), m, "S_Plaster"));
        static void Wall(string n, float a, float b, Hole[] holes, System.Action<float, float, float, float> box)
        {
            var at = a; System.Array.Sort(holes, (p, q) => p.At.CompareTo(q.At));
            foreach (var h in holes)
            {
                var l = h.At - h.Width / 2; var r = h.At + h.Width / 2; box((at + l) / 2, l - at, H / 2, H); if (h.Sill > 0) box(h.At, h.Width, h.Sill / 2, h.Sill); box(h.At, h.Width, (h.Head + H) / 2, H - h.Head); at = r;
            }
            box((at + b) / 2, b - at, H / 2, H);
        }
        static void Box(string n, Vector3 c, Vector3 size, Material m, string surface) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.SetParent(_root); g.transform.position = c; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m; g.GetComponent<Collider>().sharedMaterial = CalibrationScene.Phys(surface); g.isStatic = true; }
        static Material Lit(string n, Color c, float smooth) { var path = $"{Dir}/{n}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); } m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); EditorUtility.SetDirty(m); return m; }
    }
}
