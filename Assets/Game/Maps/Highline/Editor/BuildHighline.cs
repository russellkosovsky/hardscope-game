using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using static Hardscope.EditorTools.HighlineLayout;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Builds MP_Highline from nothing: two towers under construction and everything hung between them. Layout numbers live in HighlineLayout, markers in HighlineGameplay.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.BuildHighline.Draft     (also Grey = navigation only, Final)
    /// </summary>
    public static partial class BuildHighline
    {
        const string Dir = "Assets/Game/Maps/Highline";
        static MapKit k;
        static Material slab, wet, soffit, cast, block, steel, paint, dark, planks, ply, grate, net, bulb, hazard;

        [MenuItem("Hardscope/Maps/Build Highline")] public static void Draft() => Run("draft");
        public static void Grey() => Run("nav");
        public static void Final() => Run("final");

        static void Run(string bake)
        {
            if (ScenarioRunner.Arg("-hsBefore") is { } before) { EditorSceneManager.OpenScene($"{Dir}/MP_Highline.unity"); HighlineCheck.Shoot(before, ScenarioRunner.Arg("-hsOnly")); } // the map as it is, by the same camera
            if (!File.Exists(Dir + "/Props/Crane/P_Crane.prefab") || ScenarioRunner.Arg("-hsAssets") != null) { PropBuilder.Build(Dir); HighlineAssets.Build(); }
            k = new MapKit("Highline", "MP_Highline") { Borrow = new[] { "Drydock", "Outpost", "Blackridge" } }; k.Info.displayName = "HIGHLINE"; k.Info.ambienceCue = Cues.AmbHighline; k.Info.killY = KillY;
            k.Info.playArea = new Bounds(new Vector3(0, 3, 0), new Vector3(70, 22, 34)); k.Info.minimapRect = new Rect(-36, -20, 72, 40);
            LookBuilder.Highline(); Palette(); Light(); Towers(); Gap(); City(); Gameplay(); Cover(); Dress(); Decals(); Clips();
            Physics.SyncTransforms(); if (bake == "final") Texels(15f / 16); k.Finish(bake); Settle(); if (bake == "nav") Mirrors(); else Photograph(); EditorSceneManager.MarkAllScenesDirty(); EditorSceneManager.SaveOpenScenes(); HighlineCheck.Only(); var pics = ScenarioRunner.Arg("-hsOut"); if (pics != null) HighlineCheck.Shoot(pics, ScenarioRunner.Arg("-hsOnly"));
            if (ScenarioRunner.Arg("-hsCost") != null) HighlineCheck.DecalCost();
        }

        /// <summary>The city, the wind and the steel alone in a scene that is not saved, for a quick look without a bake: -hsOut dir -hsOnly 90,93</summary>
        public static void Trial() { k = new MapKit("Highline", "MP_Highline") { Borrow = new[] { "Drydock", "Outpost", "Blackridge" } }; Palette(); Light(); Towers(); Gap(); City(); Gameplay(); Cover(); Dress(); DynamicGI.UpdateEnvironment(); HighlineCheck.Shoot(ScenarioRunner.Arg("-hsOut", ".swarm/trial"), ScenarioRunner.Arg("-hsOnly")); }

        /// <summary>Four lightmaps of 1024 at most: about 15 texels per metre where people walk, less on what nobody stands close to.</summary>
        static void Texels(float scale)
        {
            var less = new (string name, float s)[] { ("CoreRoof", 0.4f), ("CoreInner", 0.7f), ("CoreCeiling", 0.6f), ("CoreSide", 0.8f), ("LowerBack", 0.8f), ("LandingSide", 0.7f), ("LandingEnd", 0.7f), ("ToeBoard", 0.6f), ("SouthLink", 0.8f), ("NorthLink", 0.8f) };
            foreach (var r in k.Root.GetComponentsInChildren<MeshRenderer>()) if (r.receiveGI == ReceiveGI.Lightmaps) { var s = less.FirstOrDefault(x => r.name.StartsWith(x.name)).s; r.scaleInLightmap *= scale * (s > 0 ? s : 1); }
        }

        /// <summary>Photographs only the reflection probes of the baked map again, in the light it has now: after a change of lamps, sky or shaders that does not touch the lightmaps. -hsOut dir -hsOnly 01,23 for pictures afterwards.</summary>
        public static void Probes() { EditorSceneManager.OpenScene($"{Dir}/MP_Highline.unity"); Photograph(); HighlineCheck.Only(); var pics = ScenarioRunner.Arg("-hsOut"); if (pics != null) HighlineCheck.Shoot(pics, ScenarioRunner.Arg("-hsOnly")); }
        /// <summary>The engine now and then leaves a few pixels of pure red in such a picture, up to 65,472 bright and in another probe every time; everything near that probe then glows. So a spoilt picture is taken again.</summary>
        static void Photograph()
        {
            int n = 0, again = 0; foreach (var p in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Exclude))
            {
                var f = AssetDatabase.GetAssetPath(p.bakedTexture); if (f.Length == 0) { Debug.LogError($"[HS] no picture for the reflection probe at {p.transform.position:0.0}"); continue; }
                n++; for (var i = 0; i < 8; i++) { Lightmapping.BakeReflectionProbe(p, f); if (!HighlineCheck.Spoilt(f)) break; again++; }
            }
            Debug.Log($"[HS] {n} reflection probes photographed, {again} spoilt pictures taken again");
        }

        static Material M(string n) { var m = HighlineAssets.Mat(n); if (!m) throw new Exception("no material " + n + ", run HighlineAssets.Build"); return m; }
        static void Palette()
        {
            Material S(string n, SurfaceType s) { var m = M(n); k.SetPhysics(m, s); return m; }
            Material W(string n, string first, string second, SurfaceType s, WorldMaterials.Mapping map, Action<Material> tune) { var m = WorldMaterials.Make($"{Dir}/Materials/M_{n}.mat", k.Surface(first), map, Tile(first), second == null ? null : k.Surface(second), x => { if (second != null) x.SetFloat("_MetersPerTile2", map == WorldMaterials.Mapping.UV ? 1f / Tile(second) : Tile(second)); tune(x); }); k.SetPhysics(m, s); return m; }
            const WorldMaterials.Mapping P = WorldMaterials.Mapping.Planar, U = WorldMaterials.Mapping.UV;
            // One slab, poured and trodden: Paint() says where which shows and where water stands. The water is a film, so the concrete stays visible under it.
            var film = new Color(0.58f, 0.56f, 0.52f); Material Slabs(string n, float damp) => W(n, "SlabPour", "SlabTrod", SurfaceType.Concrete, P, m => { m.SetFloat("_BlendNoise", 0.9f); m.SetFloat("_BlendNoiseMeters", 3.4f); m.SetFloat("_BlendBias", 0.08f); m.SetFloat("_Macro", 0.55f); m.SetColor("_BaseColor", new Color(0.88f, 0.87f, 0.85f)); m.SetColor("_PuddleColor", film); m.Wet(damp, 0.02f, 1.8f); });
            wet = Slabs("SlabWet", 0.24f); slab = Slabs("SlabDry", 0.05f);
            cast = W("CastWall", "ConcreteCast", null, SurfaceType.Concrete, U, m => { m.SetFloat("_Macro", 0.8f); m.Wet(0.30f, 0); }); soffit = W("Soffit", "ConcreteCast", null, SurfaceType.Concrete, U, m => m.SetFloat("_Macro", 0.6f)); block = W("BlockWall", "BlockGrey", null, SurfaceType.Brick, U, m => { m.SetFloat("_Macro", 0.6f); m.SetColor("_BaseColor", new Color(1f, 0.86f, 0.69f)); });
            // The plate of the hung deck is dull on purpose: brown metal mirrored lamps and welding curtain as an orange cloud round the mast.
            ply = W("DeckPly", "DeckSheets", null, SurfaceType.Wood, P, m => { m.SetFloat("_Macro", 0.5f); m.SetColor("_BaseColor", new Color(0.85f, 0.74f, 0.61f)); m.SetColor("_PuddleColor", film); m.Wet(0.12f, 0.02f, 1.6f); });
            steel = S("Galvanised", SurfaceType.Metal); paint = S("PaintYellow", SurfaceType.Metal); dark = S("PaintBlueGrey", SurfaceType.Metal); planks = S("PlanksGrey", SurfaceType.Wood); grate = W("DeckPlate", "DeckPlate", null, SurfaceType.Metal, P, m => { m.SetFloat("_Macro", 0.5f); m.Wet(0.10f, 0); }); net = HighlineAssets.Netting(); k.SetPhysics(net, SurfaceType.Fabric); bulb = S("LampWarm", SurfaceType.Glass); hazard = S("Hazard", SurfaceType.Metal);
        }
        static float Tile(string surface) { foreach (var d in new[] { Dir, "Assets/Game/Environment", "Assets/Game/Maps/Drydock" }) { var j = $"{d}/Surfaces/{surface}/surface.json"; if (File.Exists(j)) { var t = File.ReadAllText(j); var i = t.IndexOf("\"metres\"", StringComparison.Ordinal); return float.Parse(t.Substring(t.IndexOf(':', i) + 1).Split(',')[0], System.Globalization.CultureInfo.InvariantCulture); } } return 2; }

        // ---------------------------------------------------------------- helpers
        static readonly int[] Sides = { -1, 1 };
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Quaternion Yaw(float y) => Quaternion.Euler(0, y, 0);
        /// <summary>Without a full bake the reflection probes are empty, and every puddle and drum mirrors bare sky, even under a ceiling. This photographs only the probes; Draft and Final do them with the rest.</summary>
        static void Mirrors()
        {
            Directory.CreateDirectory(Dir + "/Mirrors"); var i = 0; foreach (var p in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Exclude).OrderBy(p => p.bounds.center.x).ThenBy(p => p.bounds.center.y).ThenBy(p => p.bounds.center.z)) { var f = $"{Dir}/Mirrors/Mirror_{i++:00}.exr"; p.resolution = 128; if (!Lightmapping.BakeReflectionProbe(p, f)) { Debug.LogError("[HS] no picture for the reflection probe at " + p.transform.position); continue; } p.mode = UnityEngine.Rendering.ReflectionProbeMode.Custom; p.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(f); }
            Debug.Log($"[HS] {i} reflection probes photographed");
        }
        /// <summary>Slab with its corners given for the east side.</summary>
        static GameObject Plate(string name, int s, float x0, float z0, float x1, float z1, float y, float thick, Material top, Material under, params Rect[] holes) => k.Slab(name, V(s * x0, y, z0), V(s * x1, y, z1), thick, top, under, holes.Select(r => s > 0 ? r : new Rect(-r.xMax, r.y, r.width, r.height)).ToArray());
        /// <summary>Wall along z at a given x, from south to north; openings are measured from the south end.</summary>
        static GameObject Across(string name, float x, float z0, float z1, float y, float h, float t, Material m, params Opening[] o) => k.Wall(name, V(x, y, z0), V(x, y, z1), h, t, m, m, o);
        static GameObject Along(string name, float x0, float x1, float z, float y, float h, float t, Material m, params Opening[] o) => k.Wall(name, V(x0, y, z), V(x1, y, z), h, t, m, m, o);
        static GameObject Solid(string name, Vector3 c, Vector3 size, SurfaceType s, Quaternion? q = null) { var g = k.Adopt(new GameObject(name) { isStatic = true }); g.transform.SetPositionAndRotation(c, q ?? Quaternion.identity); var b = g.AddComponent<BoxCollider>(); b.size = size; b.sharedMaterial = CalibrationScene.Phys("S_" + s); return g; }

        /// <summary>Navigation also finds the floor inside everything hollow and taller than a man, and the bots' jump links lead out of there through the wall, and back in.</summary>
        static void NoWalk(Vector3 c, Vector3 size) { var v = k.Adopt(new GameObject("NoWalking")).AddComponent<NavMeshModifierVolume>(); v.center = c; v.size = size; v.area = 1; }

        static readonly List<Vector3[]> _tubes = new(), _posts = new(); static readonly List<Vector3> _feet = new();
        /// <summary>Guard rail: two tubes, posts, a toe board. Drawn together at the end by Rails(), stops feet and little else.</summary>
        static void Rail(Vector3 a, Vector3 b, bool toe = true)
        {
            var d = b - a; var n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 1.8f)); foreach (var h in new[] { 1.08f, 0.56f }) { _tubes.Add(new[] { a + Vector3.up * h, b + Vector3.up * h }); Solid("Bar", (a + b) / 2 + Vector3.up * h, V(0.05f, 0.05f, d.magnitude), SurfaceType.Metal, Quaternion.LookRotation(d)); }
            for (var i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); _posts.Add(new[] { p, p + Vector3.up * 1.12f }); }
            foreach (var p in new[] { a, b }) Solid("Post", p + Vector3.up * 0.55f, V(0.05f, 1.1f, 0.05f), SurfaceType.Metal);
            if (toe && Mathf.Abs(d.y) < 0.01f) k.Box("ToeBoard", (a + b) / 2 + Vector3.up * 0.09f, V(0.03f, 0.18f, d.magnitude), planks, 0.004f, Quaternion.LookRotation(d), false);
        }
        static void Rail(int s, float x0, float z0, float x1, float z1, float y = 0) => Rail(V(s * x0, y, z0), V(s * x1, y, z1));
        static void Rails() { _feet.AddRange(_posts.Select(p => p[0])); k.Group("Rails"); foreach (var part in _tubes.Select((t, i) => (t, i)).GroupBy(p => p.i / 40)) k.Pipes("RailTubes", 0.024f, steel, false, 8, part.Select(p => p.t).ToArray()); foreach (var part in _posts.Select((t, i) => (t, i)).GroupBy(p => p.i / 60)) k.Pipes("RailPosts", 0.024f, steel, false, 6, part.Select(p => p.t).ToArray()); _tubes.Clear(); _posts.Clear(); }

        // ---------------------------------------------------------------- the two towers
        static readonly Rect UpHole = Rect.MinMaxRect(StairIn, 4.9f, StairOut, 6.7f), DownHole = Rect.MinMaxRect(StairIn, -6.7f, StairOut, -4.9f), HallHole = Rect.MinMaxRect(HallStairIn + 0.1f, -15.5f, HallStairOut, -13.7f);
        static readonly float[] ColumnX = { 13.7f, 19.6f, 25.8f }, ColumnZ = { 8.6f, 15.5f };
        static void Towers()
        {
            _tubes.Clear(); _posts.Clear(); _feet.Clear(); float stair = StairOut - StairIn, hall = HallStairOut - HallStairIn;
            foreach (var s in Sides)
            {
                k.Group(s < 0 ? "TowerWest" : "TowerEast"); float x0 = s < 0 ? -CoreOut : CoreIn, x1 = s < 0 ? -CoreIn : CoreOut, e0 = s < 0 ? -Partition - 0.2f : Edge, e1 = s < 0 ? -Edge : Partition + 0.2f;
                Paint(Plate("Floor", s, Edge, -Half, Outer + 0.4f, UpperS, 0, Slab, wet, soffit, DownHole, HallHole), Ground, WaterGround); Paint(Plate("FloorCovered", s, Edge, UpperS, Partition, Half, 0, Slab, slab, soffit), Ground, WaterGround); Paint(Plate("HallNorth", s, Partition, UpperS, Outer + 0.4f, Half, 0, Slab, wet, soffit), Ground, WaterGround); Paint(Plate("UpperFloor", s, Edge, UpperS, Partition + 0.2f, Half, Up, Slab, wet, soffit, UpHole), Upstairs, WaterUp);
                Paint(Plate("LowerFloor", s, Edge, -Half, Partition + 0.2f, LowerN, Down, Slab, slab, soffit), Below, WaterBelow); Paint(Plate("LowerLanding", s, Partition + 0.2f, -Half, Outer + 0.4f, -12f, Down, Slab, slab, soffit), Below, WaterBelow);
                // core: lift shafts on the north, a passage through on the south
                var h = CoreTop - Down; foreach (var x in new[] { CoreIn, CoreOut }) Across("CoreEnd", s * x, -CoreZ, CoreZ, Down, h, 0.35f, cast, new Opening(CoreZ - 3.3f, -Down, 1.9f, 2.4f));
                foreach (var z in new[] { -CoreZ + 0.17f, CoreZ - 0.17f }) Along("CoreSide", x0, x1, z, Down, h, 0.35f, cast); Along("CoreInner", x0, x1, -1.15f, 0, 3.65f, 0.25f, cast); Plate("CoreCeiling", s, CoreIn, -CoreZ, CoreOut, -1f, 2.75f, 0.2f, cast, cast); Plate("CoreRoof", s, CoreIn, -CoreZ, CoreOut, CoreZ, CoreTop - 0.3f, 0.2f, wet, cast);
                // partition between the hall and the floor with its three doors, a screen behind the north one
                Across("Partition", s * Partition, -Half, Half, 0, Up - Slab, 0.2f, block, new Opening(5f, 0, 2f, 2.4f), new Opening(18.4f, 0, 1.8f, 2.4f), new Opening(26f, 0, 2f, 2.4f)); Across("Baffle", s * 23.7f, 8.6f, 12.6f, 0, 2.4f, 0.2f, block);
                Along("LowerBack", e0, e1, LowerN - 0.1f, Down, 3.65f, 0.2f, block); Along("LowerSouth", s < 0 ? -34.4f : Edge, s < 0 ? -Edge : 34.4f, -Half + 0.1f, Down, 3.65f, 0.2f, block, new Opening(s < 0 ? 14f : 3.4f, 0.9f, 4f, 2f), new Opening(s < 0 ? 8.4f : 9f, 0.9f, 4f, 2f)); Across("LowerEnd", s * (Partition + 0.1f), -12f, LowerN, Down, 3.65f, 0.2f, block); Along("LandingSide", s < 0 ? -34.4f : Partition + 0.2f, s < 0 ? -Partition - 0.2f : 34.4f, -12.1f, Down, 3.65f, 0.2f, block); Across("LandingEnd", s * 34.3f, -Half, -12f, Down, 3.65f, 0.2f, block);
                // stairs: beside the core up and down, in the hall up and down
                k.Stairs("StairUp", V(s * StairIn, 0, 5.8f), s * 90, 1.6f, Up, stair, cast); k.Stairs("StairDown", V(s * StairIn, Down, -5.8f), s * 90, 1.6f, Up, stair, cast, 0.18f, false);
                k.Stairs("HallUp", V(s * HallStairOut, 0, 14.6f), -s * 90, 1.6f, Up, hall, cast); k.Stairs("HallDown", V(s * (HallStairIn + 0.1f), Down, -14.6f), s * 90, 1.6f, Up, hall - 0.1f, cast, 0.18f, false);
                NoWalk(V(s * 19.8f, 0.2f, 5.8f), V(3.4f, 0.8f, 1.6f)); NoWalk(V(s * 28.3f, 0.2f, 14.6f), V(3.2f, 0.8f, 1.6f)); // under the two that are solid
                var shaft = s * (CoreIn + CoreOut) / 2; NoWalk(V(shaft, -2.4f, 0), V(5.1f, 3.8f, 8.6f)); NoWalk(V(shaft, 4.3f, 1.7f), V(5.1f, 10.4f, 5.4f)); NoWalk(V(shaft, 6.1f, -2.7f), V(5.1f, 6.8f, 3.4f)); // the shafts: below, beside and above the passage
                // columns: up to the slab on the north side, cut off on the south
                foreach (var x in ColumnX) { foreach (var z in ColumnZ) { k.Box("Column", V(s * x, 1.82f, z), V(0.55f, 3.65f, 0.55f), cast, 0.03f); k.Box("ColumnUp", V(s * x, Up + (x < 14 ? 0.55f : 1.6f), z), V(0.55f, x < 14 ? 1.1f : 3.2f, 0.55f), cast, 0.03f); } k.Box("Column", V(s * x, 1.4f, -15.5f), V(0.55f, 2.8f, 0.55f), cast, 0.03f); foreach (var z in new[] { -9.6f, -15.4f }) k.Box("ColumnLow", V(s * x, Down + 1.82f, z), V(0.55f, 3.65f, 0.55f), cast, 0.03f); }

                // guard rails: the outside all round
                Rail(s, Outer + 0.2f, -Half + 0.2f, Outer + 0.2f, Half - 0.2f); foreach (var z in new[] { -Half + 0.15f, Half - 0.15f }) Rail(s, Edge + 0.1f, z, Outer + 0.2f, z); Rail(s, Edge + 0.1f, Half - 0.15f, Partition, Half - 0.15f, Up); Rail(s, Partition + 0.1f, 2.1f, Partition + 0.1f, 13.6f, Up);
                // the edge to the gap: open where a jump or a drop leads somewhere, railed where it does not
                Rail(s, Edge + 0.1f, GangN + 0.1f, Edge + 0.1f, Half - 0.2f); Rail(s, Edge + 0.1f, -11f, Edge + 0.1f, -8.2f); Rail(s, Edge + 0.1f, -Half + 0.2f, Edge + 0.1f, WalkS - 0.1f); Rail(s, Edge + 0.1f, 3.6f, Edge + 0.1f, 10.3f, Up); Rail(s, Edge + 0.1f, 12.9f, Edge + 0.1f, 15.8f, Up); Rail(s, Edge + 0.1f, CatN + 0.1f, Edge + 0.1f, 0.8f, Down); Rail(s, Edge + 0.1f, -15.7f, Edge + 0.1f, -5f, Down);
                // round the holes of the stairs
                Rail(s, UpHole.xMin, UpHole.yMax, UpHole.xMax, UpHole.yMax, Up); Rail(s, UpHole.xMin, UpHole.yMin, UpHole.xMin, UpHole.yMax, Up); Rail(s, DownHole.xMin, DownHole.yMin, DownHole.xMax, DownHole.yMin); Rail(s, DownHole.xMin, DownHole.yMin, DownHole.xMin, DownHole.yMax); Rail(s, DownHole.xMin, DownHole.yMax, CoreIn - 0.2f, DownHole.yMax); Rail(s, HallHole.xMin, HallHole.yMax, HallHole.xMax, HallHole.yMax);
                Rail(V(s * (HallStairOut - 0.2f), 0.2f, 13.75f), V(s * (HallStairIn + 0.1f), 4f, 13.75f), false); Rail(V(s * (StairIn + 0.2f), 0.2f, 6.65f), V(s * (StairOut - 0.1f), 4f, 6.65f), false);
            }
        }

        // ---------------------------------------------------------------- what hangs between them
        /// <summary>Markers that ended up beside the walkable floor move to the nearest spot on it; the build says which.</summary>
        static void Settle()
        {
            foreach (var m in UnityEngine.Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude))
            {
                if (m.type is MarkerType.HeliPath or MarkerType.IntroCamera or MarkerType.Flag) continue; var p = m.transform.position; if (!NavMesh.SamplePosition(p, out var h, 1.6f, NavMesh.AllAreas) || Mathf.Abs(h.position.y - p.y) > 0.6f) { Debug.LogError($"[HS] {m.name} at {p:0.0} stands far from any floor"); continue; }
                var off = h.position - p; off.y = 0; if (off.magnitude < 0.05f) continue; m.transform.position = new Vector3(h.position.x, p.y, h.position.z); if (off.magnitude > 0.35f) Debug.Log($"[HS] moved {m.name} at {p:0.0} by {off.magnitude:0.0} m");
            }
        }
        /// <summary>Something to stand on whose picture is part of a model.</summary>
        static void Floor(float x0, float z0, float x1, float z1, float y, SurfaceType m) => Solid("Floor", V((x0 + x1) / 2, y - 0.05f, (z0 + z1) / 2), V(Mathf.Abs(x1 - x0), 0.1f, Mathf.Abs(z1 - z0)), m);
        /// <summary>Smooth ramp under a flight of open steps, solid to feet from above only as thick as the steps.</summary>
        static void Ramp(Vector3 foot, float yaw, float width, float rise, float run)
        {
            var q = Yaw(yaw); var w = width / 2; Vector3 P(float x, float y, float z) => foot + q * V(x, y, z); Vector3 a = P(-w, 0, -0.12f), b = P(w, 0, -0.12f), c = P(w, rise, run - 0.05f), d = P(-w, rise, run - 0.05f), c2 = P(w, rise, run), d2 = P(-w, rise, run), e = P(w, rise - 0.2f, run), f = P(-w, rise - 0.2f, run);
            k.Collision("Ramp", new[] { a, d, c, a, c, b, d, d2, c2, d, c2, c, d2, f, e, d2, e, c2, a, b, e, a, e, f, a, f, d, d, f, d2, b, c, e, c, c2, e }, steel);
        }
        static void Gap()
        {
            k.Group("Steel"); foreach (var n in new[] { "Crane", "Frame", "Bridge", "Scaffold" }) k.Prop(n, Vector3.zero);
            foreach (var x in new[] { -0.85f, 0.85f }) foreach (var z in new[] { -0.85f, 0.85f }) Solid("MastLeg", V(x, 8, z), V(0.2f, 40, 0.2f), SurfaceType.Metal); k.Clip(V(0, 1.5f, 0), V(1.95f, 11, 1.95f)); NoWalk(V(0, 1.5f, 0), V(2.1f, 12, 2.1f)); foreach (var z in new[] { -0.86f, 0.86f }) for (var i = 0; i < 6; i++) Solid("MastRing", V(0, -4 + i * 2, z), V(1.7f, 0.1f, 0.1f), SurfaceType.Metal);
            var load = Yaw(-152) * V(17.5f, 0, 0); Solid("Load", V(load.x, 8.45f, load.z), V(4.9f, 0.7f, 1.4f), SurfaceType.Wood, Yaw(-152));
            k.Group("MidDeck"); Paint(k.Slab("Deck", V(-DeckX, 0, -DeckZ), V(DeckX, 0, DeckZ), 0.12f, ply, ply, Rect.MinMaxRect(HatchIn, 4.3f, HatchOut, 5.9f), Rect.MinMaxRect(-HatchOut, 4.3f, -HatchIn, 5.9f)), null, WaterDeck); k.Slab("HungDeck", V(-DeckX, Down, HungS), V(DeckX, Down, HungN), 0.05f, grate, grate); k.Slab("NorthPlatform", V(-NorthX, 0, NorthS), V(NorthX, 0, NorthN), 0.12f, ply, ply); k.Slab("NorthLink", V(-NorthLink, 0, DeckZ), V(NorthLink, 0, NorthS), 0.08f, planks, planks); k.Slab("SouthLink", V(-1.05f, 0, WalkWideN), V(1.05f, 0, -DeckZ), 0.08f, planks, planks);
            foreach (var (a, b) in new[] { (V(-DeckX, 0, -DeckZ), V(DeckX, 0, -DeckZ)), (V(-DeckX, 0, DeckZ), V(DeckX, 0, DeckZ)), (V(-DeckX, 0, -DeckZ), V(-DeckX, 0, DeckZ)), (V(DeckX, 0, -DeckZ), V(DeckX, 0, DeckZ)), (V(-NorthX, 0, NorthS), V(NorthX, 0, NorthS)), (V(-NorthX, 0, NorthN), V(NorthX, 0, NorthN)) }) { var d = b - a; k.Box("DeckEdge", (a + b) / 2 + Vector3.down * 0.06f, V(0.05f, 0.16f, d.magnitude), hazard, 0.004f, Quaternion.LookRotation(d), false); }
            Floor(-WalkWideX, WalkS, WalkWideX, WalkWideN, 0, SurfaceType.Wood); Floor(-ScaffoldX, WalkS, ScaffoldX, WalkWideN, Up, SurfaceType.Wood);
            foreach (var s in Sides)
            {
                Ramp(V(s * HatchIn, Down, 5.1f), s * 90, 1.4f, 4f, HatchOut - HatchIn); Rail(s, HatchIn, 4.25f, HatchOut, 4.25f); Rail(s, HatchIn, 4.25f, HatchIn, 5.95f); Rail(s, HatchIn, 5.95f, HatchOut, 5.95f);
                Plate("Gangway", s, DeckX, GangS, Edge, GangN, 0, 0.1f, planks, planks); foreach (var z in new[] { GangS + 0.05f, GangN - 0.05f }) Rail(s, DeckX, z, Edge, z);
                Plate("LoadingPlatform", s, PlatformX, PlatformS, Edge, PlatformN, 0, 0.1f, grate, grate); foreach (var z in new[] { PlatformS + 0.05f, PlatformN - 0.05f }) Rail(s, PlatformX, z, Edge, z); k.Box("PlatformLip", V(s * PlatformX, -0.04f, (PlatformS + PlatformN) / 2), V(0.06f, 0.14f, 3f), hazard, 0.004f, null, false);
                Plate("Catwalk", s, DeckX, CatS, Edge, CatN, Down, 0.05f, grate, grate); foreach (var z in new[] { CatS + 0.05f, CatN - 0.05f }) Rail(s, DeckX, z, Edge, z, Down);
                Rail(s, DeckX - 0.05f, 3.5f, DeckX - 0.05f, DeckZ); Rail(s, DeckX - 0.05f, HungS, DeckX - 0.05f, CatS, Down); Rail(s, DeckX - 0.05f, CatN, DeckX - 0.05f, HungN, Down); Rail(s, 1.2f, -DeckZ + 0.05f, 4.4f, -DeckZ + 0.05f); Rail(s, 0, HungN - 0.05f, DeckX, HungN - 0.05f, Down); Rail(s, 0, HungS + 0.05f, DeckX, HungS + 0.05f, Down);
                // the bridge: a truss on each side, the end left open
                Floor(s * BridgeEnd, BridgeS, s * Edge, BridgeN, Up, SurfaceType.Metal); foreach (var z in new[] { BridgeS + 0.05f, BridgeN - 0.05f }) { Solid("Chord", V(s * 7.3f, Up + 1.06f, z), V(11.4f, 0.12f, 0.12f), SurfaceType.Metal); Solid("Chord", V(s * 7.3f, Up + 0.5f, z), V(11.4f, 0.04f, 0.04f), SurfaceType.Metal); Solid("Chord", V(s * 7.3f, Up - 0.3f, z), V(11.4f, 0.22f, 0.14f), SurfaceType.Metal); for (var i = 0; i <= 6; i++) Solid("Upright", V(s * (1.6f + i * 1.9f), Up + 0.5f, z), V(0.08f, 1.1f, 0.08f), SurfaceType.Metal); }
                foreach (var z in new[] { 10.4f, 13f }) Solid("Pylon", V(s * 13.7f, Up + 2.4f, z), V(0.24f, 4.8f, 0.24f), SurfaceType.Metal);
                // the south walk and its scaffold
                Floor(s * WalkWideX, WalkS, s * Edge, WalkN, 0, SurfaceType.Wood); Rail(s, 0, WalkS + 0.05f, Edge, WalkS + 0.05f); Rail(s, WalkWideX, WalkN - 0.05f, Edge, WalkN - 0.05f); Rail(s, WalkWideX - 0.05f, WalkN, WalkWideX - 0.05f, WalkWideN);
                Ramp(V(s * ScaffoldFoot, 0, -10.35f), -s * 90, 1.4f, Up, ScaffoldFoot - ScaffoldX); foreach (var z in new[] { -9.65f, -11.05f }) Rail(V(s * (ScaffoldFoot - 0.1f), 0.1f, z), V(s * ScaffoldX, Up, z), false);
                Rail(s, 0, WalkS + 0.05f, ScaffoldX, WalkS + 0.05f, Up); Rail(s, ScaffoldX - 0.05f, WalkS, ScaffoldX - 0.05f, -11.1f, Up); foreach (var x in new[] { 0.95f, ScaffoldX }) foreach (var z in new[] { -13.55f, -11.15f, -9.65f }) Solid("Standard", V(s * x, 2, z), V(0.06f, 4, 0.06f), SurfaceType.Metal);
                Rail(s, 1f, WalkWideN, 1f, -DeckZ); Rail(s, 0, NorthN - 0.05f, NorthX, NorthN - 0.05f); Rail(s, NorthX - 0.05f, 10.4f, NorthX - 0.05f, NorthN);
            }
            Rails();
        }

        static void Clips()
        {
            k.Group("Clips"); foreach (var s in Sides) { k.Clip(V(s * (Outer + 0.6f), 6, 0), V(0.4f, 24, 34)); foreach (var z in new[] { -Half - 0.15f, Half + 0.15f }) k.Clip(V(s * 23.8f, 6, z), V(21.6f, 24, 0.4f)); k.Clip(V(s * 31.2f, 9f, 0), V(6f, 6f, 33)); }
        }
    }
}
