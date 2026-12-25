using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static Hardscope.EditorTools.DrydockLayout;
using Object = UnityEngine.Object;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Builds MP_Drydock from nothing. Layout numbers live in DrydockLayout, markers in DrydockGameplay, the shed in DrydockShed, props and decals in DrydockDressing.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.BuildDrydock.Draft     (also Grey = navigation only, Final)
    /// Run DrydockAssets.Build first when models, textures or decals changed.
    /// </summary>
    public static partial class BuildDrydock
    {
        static MapKit k;
        static Material conc, cast, brick, brickIn, clad, cladIn, roof, plaster, limewash, quay, yard, road, floor, galv, yellow, dark, green, wood, planks, bare, plate, rubber, tar, glass, dirtyGlass, hazard, sodium, tube, shutter, white, chequer;

        [MenuItem("Hardscope/Maps/Build Drydock")] public static void Draft() => Run("draft");
        public static void Grey() => Run("nav");
        public static void Final() => Run("final");
        /// <summary>Assets, map, bake and pictures in one editor launch: -hsBake nav|draft|final [-hsAssets 1 = this map's, 2 = shared props too] [-hsModels Chassis,TruckWheelA = only these] [-hsOut dir]</summary>
        public static void All() { if (ScenarioRunner.Arg("-hsAssets", "0") != "0") DrydockAssets.Build(); var some = ScenarioRunner.Arg("-hsModels"); if (some != null) DrydockAssets.Some(some); Run(ScenarioRunner.Arg("-hsBake", "draft")); }

        static void Run(string bake)
        {
            k = new MapKit("Drydock", "MP_Drydock"); k.Info.displayName = "DRYDOCK"; k.Info.ambienceCue = Cues.AmbDrydock; k.Info.killY = -6;
            k.Info.playArea = new Bounds(new Vector3(0, 6, -0.4f), new Vector3(76, 20, 53)); k.Info.minimapRect = new Rect(-40, -29, 80, 57);
            Palette(); Light(); Ground(); Sea(); Containers(); Crane(); Shed(); Yards(); Ship(); Backdrop(); Quay(); Cover(); Decals(); Clips(); Gameplay(); Hollow();
            Thrift(); if (bake == "final") foreach (var r in k.Root.GetComponentsInChildren<MeshRenderer>()) r.scaleInLightmap *= FinalTexels; Physics.SyncTransforms(); k.Finish(bake); DrydockAssets.Ink(); RenderSettings.ambientIntensity = PlaySky; Save(); DrydockCheck.Run(); if (bake != "nav") DrydockCheck.Preview(); var pics = ScenarioRunner.Arg("-hsOut"); if (pics != null) DrydockCheck.Shoot(pics, ScenarioRunner.Arg("-hsOnly"));
        }

        /// <summary>A final bake has 16 texels to the metre; eight are as good to the eye here and a quarter of the size.</summary>
        const float FinalTexels = 0.5f;

        /// <summary>The sky's strength does not mark the scene as changed, and Unity does not write an unchanged scene.</summary>
        static void Save() { var s = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s); }

        /// <summary>Shadows are drawn once per cascade, so only things whose shadow anyone would miss get one.</summary>
        static void Thrift()
        {
            var off = 0; foreach (var r in k.Root.GetComponentsInChildren<MeshRenderer>()) { var small = r.bounds.size.magnitude < 0.75f; if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off || !small) continue; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; off++; }
            Debug.Log($"[HS] {off} small things cast no shadow; {k.Root.GetComponentsInChildren<MeshRenderer>().Length} renderers, {k.Root.GetComponentsInChildren<UnityEngine.Rendering.Universal.DecalProjector>().Length} decals");
        }

        // ---------------------------------------------------------------- materials
        static void Palette()
        {
            Material S(string n, SurfaceType s) { var m = DrydockAssets.Mat(n); if (!m) throw new Exception("no material " + n + ", run DrydockAssets.Build"); k.SetPhysics(m, s); return m; }
            Material W(string n, string first, string second, SurfaceType s, Action<Material> tune, WorldMaterials.Mapping map = WorldMaterials.Mapping.UV) { var m = WorldMaterials.Make($"{DrydockAssets.Dir}/Materials/M_{n}.mat", k.Surface(first), map, Tile(first), second == null ? null : k.Surface(second), x => { if (second != null) x.SetFloat("_MetersPerTile2", map == WorldMaterials.Mapping.UV ? 1f / Tile(second) : Tile(second)); tune?.Invoke(x); }); k.SetPhysics(m, s); return m; }
            const WorldMaterials.Mapping P = WorldMaterials.Mapping.Planar;
            quay = W("GroundQuay", "ConcreteQuay", "ConcreteYard", SurfaceType.Concrete, m => { m.SetFloat("_BlendNoise", 1.3f); m.SetFloat("_BlendNoiseMeters", 9); m.SetFloat("_BlendBias", 0.34f); m.SetFloat("_Macro", 0.55f); m.Wet(0.40f, 0.12f, 5.5f); }, P);
            yard = W("GroundYard", "ConcreteYard", "AsphaltCracked", SurfaceType.Concrete, m => { m.SetFloat("_BlendNoise", 1.4f); m.SetFloat("_BlendNoiseMeters", 11); m.SetFloat("_BlendBias", 0.30f); m.SetFloat("_Macro", 0.55f); m.Wet(0.36f, 0.12f, 5.5f); }, P);
            road = W("GroundRoad", "AsphaltCracked", "ConcreteYard", SurfaceType.Concrete, m => { m.SetFloat("_BlendNoise", 1.2f); m.SetFloat("_BlendNoiseMeters", 13); m.SetFloat("_BlendBias", 0.12f); m.SetFloat("_Macro", 0.6f); m.Wet(0.38f, 0.12f, 5.5f); }, P);
            floor = W("GroundShed", "ConcreteWorn", "ConcreteYard", SurfaceType.Concrete, m => { m.SetFloat("_BlendNoise", 1.2f); m.SetFloat("_BlendNoiseMeters", 7); m.SetFloat("_BlendBias", 0.25f); m.SetFloat("_Macro", 0.6f); m.Wet(0.10f, 0.05f, 5.5f); }, P);
            brick = W("WallBrick", "BrickShed", "ConcreteCast", SurfaceType.Brick, m => { m.SetFloat("_BlendNoise", 1.1f); m.SetFloat("_BlendNoiseMeters", 5); m.SetFloat("_BlendBias", -0.22f); m.SetFloat("_Macro", 0.7f); });
            brickIn = W("WallBrickLimewash", "PlasterPainted", "BrickShed", SurfaceType.Brick, m => { m.SetFloat("_BlendNoise", 1.6f); m.SetFloat("_BlendNoiseMeters", 2.6f); m.SetFloat("_BlendBias", -0.10f); m.SetFloat("_Macro", 0.7f); m.SetColor("_BaseColor", new Color(0.86f, 0.86f, 0.80f)); });
            plaster = W("OfficePlaster", "PlasterPainted", null, SurfaceType.Plaster, m => { m.SetFloat("_Macro", 0.6f); m.SetColor("_BaseColor", new Color(0.82f, 0.84f, 0.76f)); });
            limewash = W("WallLimewash", "PlasterPainted", "ConcreteCast", SurfaceType.Concrete, m => { m.SetFloat("_BlendNoise", 1.4f); m.SetFloat("_BlendNoiseMeters", 3.2f); m.SetFloat("_BlendBias", -0.22f); m.SetFloat("_Macro", 0.7f); m.SetColor("_BaseColor", new Color(0.94f, 0.93f, 0.88f)); });
            clad = W("Cladding", "CladdingGreen", "CladdingWorn", SurfaceType.Metal, m => { m.SetFloat("_BlendNoise", 0.9f); m.SetFloat("_BlendNoiseMeters", 3.5f); m.SetFloat("_BlendBias", -0.24f); m.SetFloat("_Macro", 0.8f); });
            cladIn = W("CladdingInside", "CladdingWorn", null, SurfaceType.Metal, m => m.SetFloat("_Macro", 0.8f)); roof = W("Roof", "CorrugatedIron", "CladdingWorn", SurfaceType.Metal, m => { m.SetFloat("_BlendNoise", 1.1f); m.SetFloat("_BlendNoiseMeters", 3); m.SetFloat("_BlendBias", 0.0f); m.SetFloat("_Macro", 0.8f); m.Wet(0.45f, 0); }); shutter = W("ShutterSteel", "Shutter", null, SurfaceType.Metal, m => m.SetFloat("_Macro", 0.9f));
            plate = W("PlateRusty", "MetalRusty", null, SurfaceType.Metal, m => { m.SetFloat("_Macro", 0.9f); m.SetColor("_BaseColor", new Color(0.55f, 0.50f, 0.50f)); m.Wet(0.35f, 0); });
            conc = W("ConcretePlain", "ConcreteWorn", null, SurfaceType.Concrete, m => { m.SetFloat("_Macro", 0.7f); m.Wet(0.35f, 0.2f, 5); }); cast = W("ConcreteCastWet", "ConcreteCast", null, SurfaceType.Concrete, m => { m.SetFloat("_Macro", 0.8f); m.Wet(0.45f, 0.25f, 4); });
            galv = S("Galvanised", SurfaceType.Metal); yellow = S("PaintYellowWorn", SurfaceType.Metal); dark = S("PaintBlueGrey", SurfaceType.Metal); green = S("PaintGreen", SurfaceType.Metal); white = S("PaintWhite", SurfaceType.Metal); wood = S("Floor", SurfaceType.Wood); planks = S("PlanksGrey", SurfaceType.Wood); bare = S("SteelBare", SurfaceType.Metal); rubber = S("Rubber", SurfaceType.Fabric); tar = S("Tar", SurfaceType.Concrete); glass = S("Glass", SurfaceType.Glass); dirtyGlass = S("GlassDirty", SurfaceType.Glass); hazard = S("Hazard", SurfaceType.Metal); sodium = S("LampSodium", SurfaceType.Glass); tube = S("LampTube", SurfaceType.Glass); chequer = S("ChequerPlate", SurfaceType.Metal);
        }
        static float Tile(string surface) { foreach (var d in new[] { DrydockAssets.Dir + "/Surfaces/", "Assets/Game/Environment/Surfaces/" }) { var j = $"{d}{surface}/surface.json"; if (File.Exists(j)) { var t = File.ReadAllText(j); var i = t.IndexOf("\"metres\"", StringComparison.Ordinal); return float.Parse(t.Substring(t.IndexOf(':', i) + 1).Split(',')[0], System.Globalization.CultureInfo.InvariantCulture); } } return 2; }

        // ---------------------------------------------------------------- helpers
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Quaternion Yaw(float y) => Quaternion.Euler(0, y, 0);
        static readonly Dictionary<SurfaceType, PhysicsMaterial> Phys = new();
        static GameObject Solid(string name, Vector3 c, Vector3 size, SurfaceType s, Quaternion? q = null) { var g = k.Adopt(new GameObject(name) { isStatic = true }); g.transform.SetPositionAndRotation(c, q ?? Quaternion.identity); var b = g.AddComponent<BoxCollider>(); b.size = size; b.sharedMaterial = CalibrationScene.Phys("S_" + s); return g; }
        static void SolidBar(Vector3 a, Vector3 b, float t = 0.05f) { var d = b - a; if (d.sqrMagnitude > 1e-6f) Solid("Bar", (a + b) / 2, new Vector3(t, t, d.magnitude), SurfaceType.Metal, Quaternion.LookRotation(d)); }
        /// <summary>Collision of a handrail whose picture is part of a model.</summary>
        static void SolidRail(Vector3 a, Vector3 b) { foreach (var h in new[] { 1.1f, 0.58f }) SolidBar(a + Vector3.up * h, b + Vector3.up * h); SolidBar(a, a + Vector3.up * 1.1f); SolidBar(b, b + Vector3.up * 1.1f); }
        /// <summary>Smooth ramp under a flight of open steps.</summary>
        static void Ramp(Vector3 foot, float yaw, float width, float rise, float run)
        {
            var q = Yaw(yaw); var w = width / 2; Vector3 P(float x, float y, float z) => foot + q * V(x, y, z); Vector3 a = P(-w, 0, -0.12f), b = P(w, 0, -0.12f), c = P(w, rise, run - 0.05f), d = P(-w, rise, run - 0.05f), c2 = P(w, rise, run), d2 = P(-w, rise, run), e = P(w, rise - 0.2f, run), f = P(-w, rise - 0.2f, run);
            k.Collision("Ramp", new[] { a, d, c, a, c, b, d, d2, c2, d, c2, c, d2, f, e, d2, e, c2, a, b, e, a, e, f, a, f, d, d, f, d2, b, c, e, c, c2, e }, galv);
        }
        static GameObject Far(GameObject g) { foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { r.receiveGI = ReceiveGI.LightProbes; r.scaleInLightmap = 0; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); foreach (var t in g.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic); return g; }
        /// <summary>For things you can see through: bullets and eyes meet what is drawn, bodies still meet the plain shape around it.</summary>
        static GameObject Exact(GameObject g)
        {
            foreach (var c in g.GetComponentsInChildren<Collider>()) { var hull = new GameObject("Hull") { layer = Layers.PlayerClip, isStatic = true }; hull.transform.SetParent(c.transform, false); EditorUtility.CopySerialized(c, hull.AddComponent(c.GetType())); Object.DestroyImmediate(c); }
            var f = g.GetComponentsInChildren<MeshFilter>().OrderBy(x => x.name).ToArray(); var pick = f[Mathf.Min(1, f.Length - 1)]; var m = pick.gameObject.AddComponent<MeshCollider>(); m.sharedMesh = pick.sharedMesh; m.sharedMaterial = CalibrationScene.Phys("S_Metal"); return g;
        }
        /// <summary>Stops bullets, not people: nobody should learn to stand on it.</summary>
        static void Shield(Vector3 c, Vector3 size, Quaternion? q = null) => Solid("Shield", c, size, SurfaceType.Metal, q).layer = Layers.BulletClip;
        static void NoWalk(Vector3 c, Vector3 size, Quaternion? q = null) { var v = k.Adopt(new GameObject("NoWalking")).AddComponent<NavMeshModifierVolume>(); v.transform.SetPositionAndRotation(c, q ?? Quaternion.identity); v.center = Vector3.zero; v.size = size; v.area = 1; }
        /// <summary>The navmesh also grows inside solid boxes and on places nobody reaches. Bots do not go there, but two thirds of the 260 jump links did, and the real ones fell off the list.</summary>
        static void Hollow()
        {
            k.Group("NoWalking"); Physics.SyncTransforms(); foreach (var b in k.Root.GetComponentsInChildren<BoxCollider>()) { var s = Vector3.Scale(b.size, b.transform.lossyScale); if (!b.enabled || s.y < 1.8f || Mathf.Min(s.x, s.z) < 1 || b.transform.up.y < 0.99f || (Layers.MoveMask & 1 << b.gameObject.layer) == 0) continue; NoWalk(b.transform.TransformPoint(b.center) + V(0, -0.35f, 0), s - V(0.1f, 0.3f, 0.1f), b.transform.rotation); }
            NoWalk(V(0, 11.8f, 17.15f), V(42, 11.4f, 17.4f)); NoWalk(V(45, 6, -34.8f), V(80, 20, 17)); foreach (var s in new[] { -1, 1 }) NoWalk(V(s * 48f, 6, 0), V(20, 16, 70)); // shed roof with the block above it, ship, stacks behind the walls
        }
        static GameObject NoShadow(GameObject g) { foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g; }

        // ---------------------------------------------------------------- light
        static void Light()
        {
            k.Sun(SunPitch, SunYaw, new Color(1f, 0.69f, 0.40f), 5.8f); k.Sky(DrydockAssets.Dir + "/Sky/T_Sky_Drydock.exr", SkyTurn, 0.72f); k.Look("Look_Drydock"); RenderSettings.ambientIntensity = BakeSky;
        }
        /// <summary>The bake gets more sky than you see, so faces stay readable in the shade. Afterwards it drops to PlaySky, which only the haze and the far background use. It counts to the power of 2.2: at 2.5 the haze was seven times as bright as at 1 and swallowed soldiers 40 m away.</summary>
        const float BakeSky = 2.5f, PlaySky = 1f;
        /// <summary>Turns the sky picture so its sun stands where the light comes from.</summary>
        const float SkyTurn = 175f;

        // ---------------------------------------------------------------- ground and sea
        /// <summary>The big puddles: x, z, radius, strength. Each has its own reflection probe just above the water; x0, z0, x1, z1 are the walls around it, onto which the probe's picture is laid. These boxes must not overlap, or a puddle mirrors what its neighbour sees. The shader breaks up the outline and adds a few small ones.</summary>
        static readonly (float x, float z, float r, float w, float x0, float z0, float x1, float z1)[] Puddles =
        {
            (-23.4f, -22.4f, 3.0f, 0.60f, -37.6f, -26f, -17f, -15.2f), (-7.6f, -22.8f, 3.2f, 0.60f, -17f, -26f, -1.5f, -15.2f), (5.0f, -22.2f, 3.0f, 0.60f, -1.5f, -26f, 11.5f, -15.2f), (18.0f, -19.0f, 2.8f, 0.60f, 11.5f, -26f, 25.4f, -15.2f), (32.0f, -20.6f, 2.8f, 0.55f, 27.8f, -26f, 37.6f, -13f),
            (-8.0f, -9.0f, 3.2f, 0.62f, -14f, -12.8f, -1.6f, -4.7f), (6.0f, -8.6f, 2.8f, 0.60f, -1.6f, -12.8f, 14.5f, -4.7f), (1.0f, -0.8f, 2.8f, 0.60f, -8.9f, -4.7f, 8.9f, 3.3f), (-20.8f, -9.2f, 2.6f, 0.58f, -25.4f, -12.8f, -16.4f, -4.7f), (20.6f, -9.4f, 2.6f, 0.58f, 14.5f, -12.8f, 25.4f, -4.7f),
            (-20.2f, 6.0f, 2.5f, 0.60f, -28f, 3.2f, -13.5f, 9.2f), (-6.6f, 5.9f, 2.4f, 0.60f, -13.5f, 3.2f, 0f, 9.2f), (5.0f, 5.9f, 2.3f, 0.58f, 0f, 3.2f, 11f, 9.2f), (17.0f, 6.2f, 2.5f, 0.60f, 11f, 3.2f, 28f, 9.2f),
            (-32.0f, 1.8f, 3.0f, 0.60f, -37.6f, -4f, -28f, 7f), (-32.2f, -9.4f, 2.8f, 0.60f, -37.6f, -15.4f, -28f, -4f), (-32.0f, 13.0f, 3.2f, 0.60f, -37.6f, 7f, -28f, 25.3f), (31.6f, 2.4f, 3.0f, 0.60f, 28f, -4f, 37.6f, 7f), (32.0f, -9.0f, 2.8f, 0.58f, 28f, -13f, 37.6f, -4f), (30.4f, 13.2f, 3.2f, 0.60f, 28f, 7f, 37.6f, 25.3f),
        };
        static float Wet(float x, float z) { var wet = 0f; foreach (var p in Puddles) wet = Mathf.Max(wet, p.w * Mathf.SmoothStep(0, 1, (p.r - new Vector2(x - p.x, z - p.z).magnitude) / (p.r * 0.6f))); return wet; }
        /// <summary>Trenches dug up and filled again: x0, z0, x1, z1.</summary>
        static readonly Vector4[] Trenches = { new(-24.4f, 3.4f, -23.0f, 9.2f), new(9.2f, 3.4f, 10.4f, 9.2f), new(-36.5f, 6.2f, -28, 7.4f), new(29.6f, -15.4f, 30.8f, 9f), new(-5.2f, -15.4f, -4.0f, 3.4f), new(-38, -18.6f, 4, -17.6f) };
        /// <summary>One side only, so nothing under the ground wastes lightmap. A vertex every metre carries puddles (blue) and repairs in the second material (red).</summary>
        static void Floor(string name, float x0, float z0, float x1, float z1, Material m)
        {
            int nx = Mathf.CeilToInt(x1 - x0), nz = Mathf.CeilToInt(z1 - z0); var span = Mathf.Max(x1 - x0, z1 - z0); var c = V((x0 + x1) / 2, 0, (z0 + z1) / 2); var v = new List<Vector3>(); var col = new List<Color>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); var t = new List<int>();
            for (var i = 0; i <= nx; i++) for (var j = 0; j <= nz; j++)
                {
                    float x = Mathf.Lerp(x0, x1, (float)i / nx), z = Mathf.Lerp(z0, z1, (float)j / nz); var dug = 0f; foreach (var r in Trenches) if (x > r.x && x < r.z && z > r.y && z < r.w) dug = 0.75f;
                    v.Add(V(x, 0, z) - c); col.Add(new Color(1 - dug, 1, 1 - Wet(x, z), 1)); uv.Add(new Vector2(x, z)); uv2.Add(new Vector2(x - x0, z - z0) / span);
                }
            for (var i = 0; i < nx; i++) for (var j = 0; j < nz; j++) { var a = i * (nz + 1) + j; t.AddRange(new[] { a, a + 1, a + nz + 2, a, a + nz + 2, a + nz + 1 }); }
            var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetColors(col); mesh.SetUVs(0, uv); mesh.SetUVs(1, uv2); mesh.SetTriangles(t, 0); mesh.SetNormals(v.Select(_ => Vector3.up).ToList()); mesh.SetTangents(v.Select(_ => new Vector4(1, 0, 0, 1)).ToList()); mesh.RecalculateBounds();
            k.Raw(name, mesh, new[] { m }, c, null, 1.4f); Solid(name + "Collider", c + Vector3.down * 0.25f, V(x1 - x0, 0.5f, z1 - z0), SurfaceType.Concrete);
        }

        static void Ground()
        {
            k.Group("Ground"); const float w = West - 0.4f, e = East + 0.4f, s0 = ShedS - 0.15f, wx = ShedW - 0.15f, ex = ShedE + 0.15f; Floor("QuayApron", w, QuayEdge + 0.9f, e, -15.4f, quay); Floor("Maze", -28, -15.4f, 28, 3.5f, yard); Floor("DockRoad", -28, 3.5f, 28, s0, road);
            Floor("YardWest", w, -15.4f, -28, s0, road); Floor("YardEast", 28, -15.4f, e, s0, road); Floor("YardNorthWest", w, s0, wx, North + 0.4f, road); Floor("YardNorthEast", ex, s0, e, North + 0.4f, road); Floor("ShedFloor", wx, s0, ex, ShedN + 0.15f, floor);
            // Quay edge: cast coping, a steel kerb with gaps, the wall down to the water
            k.Box("QuayWall", V(0, -2.4f, QuayEdge + 0.35f), V(76.8f, 3.8f, 0.7f), cast, 0, null, true, null, 0.3f); for (var i = 0; i < 16; i++) k.Box("Coping", V(-36f + i * 4.8f, -0.11f, QuayEdge + 0.45f), V(4.78f, 0.24f, 0.9f), cast, 0.03f);
            k.Boxes("Kerb", Enumerable.Range(0, 16).Where(i => i % 4 != 1).Select(i => (V(-36f + i * 4.8f, 0.13f, QuayEdge + 0.16f), V(4.0f, 0.22f, 0.20f), Quaternion.identity)), yellow, 0.03f);
            // Slab joints, crane rails in their grooves, drains
            var j = new List<(Vector3, Vector3, Quaternion)>(); var id = Quaternion.identity; for (var x = -36f; x <= 36; x += 6) j.Add((V(x, 0, -20.2f), V(0.028f, 0.006f, 9.6f), id)); foreach (var z in new[] { -20.4f, -15.4f }) j.Add((V(0, 0, z), V(75, 0.006f, 0.03f), id)); for (var x = -24f; x <= 24; x += 6) j.Add((V(x, 0, -5.9f), V(0.028f, 0.006f, 18.8f), id)); foreach (var z in new[] { -9.4f, -0.6f }) j.Add((V(0, 0, z), V(56, 0.006f, 0.028f), id)); k.Boxes("Joints", j, tar, 0, false);
            foreach (var z in new[] { RailS, RailN }) { k.Boxes("RailGroove", new[] { (V(0, 0.001f, z), V(49.4f, 0.006f, 0.24f), id) }, tar, 0, false); k.Boxes("CraneRail", new[] { (V(0, 0.006f, z - 0.05f), V(49, 0.028f, 0.075f), id), (V(0, 0.002f, z + 0.07f), V(49, 0.018f, 0.03f), id) }, bare, 0.004f, false); foreach (var s in new[] { -1, 1 }) { k.Box("RailStop", V(s * 24.4f, 0.32f, z), V(0.35f, 0.64f, 0.6f), hazard, 0.02f); } }
            foreach (var z in new[] { 3.62f }) { k.Box("DrainFrame", V(0, 0.002f, z), V(50, 0.012f, 0.42f), tar, 0, null, false); var d = k.Box("DrainGrate", V(0, 0.010f, z), V(50, 0.008f, 0.34f), DrydockAssets.Mat("Grating"), 0, null, false); NoShadow(d); }
        }

        static void Sea()
        {
            k.Group("Sea"); var water = DrydockAssets.Mat("Water"); Mesh Grid(float x0, float x1, float z0, float z1, float step, Func<float, float, float> foam)
            {
                int nx = Mathf.CeilToInt((x1 - x0) / step), nz = Mathf.CeilToInt((z1 - z0) / step); var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); for (var i = 0; i <= nx; i++) for (var n = 0; n <= nz; n++) { var p = V(Mathf.Lerp(x0, x1, (float)i / nx), 0, Mathf.Lerp(z0, z1, (float)n / nz)); v.Add(p); c.Add(new Color(foam(p.x, p.z), 1, 1, 1)); }
                for (var i = 0; i < nx; i++) for (var n = 0; n < nz; n++) { var a = i * (nz + 1) + n; t.AddRange(new[] { a, a + 1, a + nz + 2, a, a + nz + 2, a + nz + 1 }); }
                var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(v); m.SetColors(c); m.SetUVs(0, v.Select(p => new Vector2(p.x, p.z)).ToList()); m.SetTriangles(t, 0); m.SetNormals(v.Select(_ => Vector3.up).ToList()); m.SetTangents(v.Select(_ => new Vector4(1, 0, 0, 1)).ToList()); m.RecalculateBounds(); return m;
            }
            float Foam(float x, float z) { var q = Mathf.InverseLerp(0f, 0.9f, QuayEdge - z); return Mathf.Lerp(0.8f, 1, q); }
            foreach (var (n, m) in new[] { ("Near", Grid(-90, 90, -70, QuayEdge, 1f, Foam)), ("South", Grid(-1000, 1000, -1050, -70, 70, (_, _) => 1)), ("West", Grid(-1000, -90, -70, QuayEdge, 44, (_, _) => 1)), ("East", Grid(90, 1000, -70, QuayEdge, 44, (_, _) => 1)) }) NoShadow(k.Raw("Water" + n, m, new[] { water }, V(0, WaterY, 0)));
        }

        // ---------------------------------------------------------------- containers
        static void Containers()
        {
            k.Group("Containers"); foreach (var c in DrydockLayout.Containers) Container(c, V(c.X, c.Level * ContainerH, c.Z), Yaw(c.Yaw));
            Container(new Can(20, 0, 0, 0, 0, "Rust", Kind.Tunnel), ChuteFoot + Quaternion.Euler(-ChutePitch, 0, 0) * V(0, 0, Feet20 / 2), Quaternion.Euler(-ChutePitch, 0, 0) * Yaw(90));
            foreach (var x in new[] { -18f, -12f, 12f, 18f }) k.Lamp("TunnelGlow", V(x, 1.9f, -3.5f), new Color(1f, 0.86f, 0.70f), 1.4f, 6); // what the bake's few bounces do not carry in
            Container(new Can(20, 0, 0, 0, 0, "Orange"), V(0.3f, 4.55f, -2.6f), Quaternion.Euler(1.2f, 4, 0.8f)); // on the hook
        }
        static GameObject Container(Can c, Vector3 at, Quaternion q) => k.Prop($"Container{c.Feet}_{(c.Kind == Kind.Closed ? "closed" : "tunnel")}_{c.Paint}", at, q);

        // ---------------------------------------------------------------- crane: the model is only a picture, what you touch is below
        static void Crane()
        {
            k.Group("Crane"); k.Prop("Crane", Vector3.zero); float zs = RailS, zn = RailN, y = WalkY; const SurfaceType m = SurfaceType.Metal;
            foreach (var x in new[] { -LegX, LegX }) foreach (var z in new[] { zs, zn }) { Solid("Leg", V(x, 4.6f, z), V(0.62f, 8f, 0.62f), m); Solid("Bogie", V(x, 0.5f, z), V(2.5f, 1f, 0.55f), m); }
            foreach (var z in new[] { zs, zn }) Solid("PortalTie", V(0, 7.42f, z), V(8.2f, 0.66f, 0.5f), m); foreach (var z in new[] { zs - 0.15f, zn + 0.15f }) Solid("GirderTie", V(0, 9.1f, z), V(3.2f, 0.8f, 0.34f), m); foreach (var x in new[] { -1.9f, 1.9f }) Solid("Girder", V(x, 9.0f, (zs + zn) / 2), V(0.8f, 1.9f, zn - zs + 0.7f), m);
            void Deck(float x0, float z0, float x1, float z1, float h = WalkY) => Solid("Deck", V((x0 + x1) / 2, h - 0.03f, (z0 + z1) / 2), V(Mathf.Abs(x1 - x0), 0.06f, Mathf.Abs(z1 - z0)), m);
            Deck(-4.2f, zs - 2.25f, 4.2f, zs + 1.2f); Deck(-4.2f, zn - 1.3f, 4.2f, zn + 2.2f);
            foreach (var s in new[] { -1, 1 })
            {
                Deck(s * 2.3f, zs + 1.2f, s * 4.2f, zn - 1.3f); SolidRail(V(s * 4.15f, y, zs - 0.4f), V(s * 4.15f, y, zn + 2.15f)); var yaw = s < 0 ? 90 : 270; var z0 = zs - 1.3f; Ramp(V(s * 15f, 0, z0), yaw, 1.66f, 4, 5); Deck(s * 10f, z0 - 0.85f, s * 9f, z0 + 0.85f, 4); Ramp(V(s * 9f, 4, z0), yaw, 1.66f, 4, 4.8f);
                foreach (var dz in new[] { -0.87f, 0.87f }) { SolidRail(V(s * 14.9f, 0, z0 + dz), V(s * 10f, 4, z0 + dz)); SolidRail(V(s * 10f, 4, z0 + dz), V(s * 9f, 4, z0 + dz)); SolidRail(V(s * 9f, 4, z0 + dz), V(s * 4.2f, y, z0 + dz)); }
                foreach (var x in new[] { 10f, 9f }) foreach (var dz in new[] { -0.7f, 0.7f }) Solid("Post", V(s * x, 1.95f, z0 + dz), V(0.14f, 3.9f, 0.14f), m); Deck(s * 3.9f, zn - 2.6f, s * 5.3f, zn - 0.2f, 6.33f);
            }
            SolidRail(V(-4.15f, y, zs - 2.2f), V(4.15f, y, zs - 2.2f)); SolidRail(V(-4.15f, y, zn + 2.15f), V(4.15f, y, zn + 2.15f)); SolidRail(V(-1.4f, y, zs + 1.15f), V(1.4f, y, zs + 1.15f)); SolidRail(V(-1.4f, y, zn - 1.25f), V(1.4f, y, zn - 1.25f));
            Solid("Trolley", V(0, 10.6f, -2.6f), V(4.4f, 1f, 3.2f), m); Solid("Cab", V(0.2f, 8.65f, -6.4f), V(1.7f, 2f, 1.8f), m); Solid("Spreader", V(0.3f, 7.4f, -2.6f), V(6f, 0.35f, 2.4f), m, Quaternion.Euler(1.2f, 4, 0.8f));
            foreach (var s in new[] { -1, 1 }) foreach (var z in new[] { -13.4f, -1.2f }) k.Lamp("CraneLamp", V(s * 1.9f, 7.6f, z), new Color(1f, 0.58f, 0.24f), 60, 13, LightmapBakeType.Mixed, LightType.Spot, Vector3.down, 105, false);
        }

        static void Clips()
        {
            k.Group("Clips"); k.Clip(V(0, 8, QuayEdge - 0.15f), V(78, 18, 0.5f)); foreach (var s in new[] { -1, 1 }) { k.Clip(V(s * 37.95f, 8, -0.4f), V(0.6f, 18, 54)); k.Clip(V(s * 29f, 8, North + 0.3f), V(17.6f, 18, 0.5f)); }
            k.Clip(V(0, 11.5f, 17.15f), V(41, 10.4f, 17)); // shed roof
        }
    }
}
