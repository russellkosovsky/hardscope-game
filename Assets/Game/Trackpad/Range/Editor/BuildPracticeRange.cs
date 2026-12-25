using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// The firing range in a dry quarry: a roofed concrete line, a graded floor out to a high backstop at 155 m, earth berms either side, and beyond the right-hand berm a lane to run, slide and jump in.
    /// +Z is downrange, the player starts at the middle of the line. Late sun from behind the left shoulder. Layout numbers are metres. Rebuild with Hardscope/Maps/Build Practice Range.
    /// Files: this one = line, targets, wiring; RangeLand = ground and hills; RangeParts = meshes and materials.
    /// </summary>
    public static partial class BuildPracticeRange
    {
        const string Folder = "Assets/Game/Trackpad/Range";
        static MapKit k; static Material _concrete, _timber, _ply, _iron, _green, _rust, _burlap, _steel, _orange, _rubber, _dark, _glow, _paper, _sign;

        [MenuItem("Hardscope/Maps/Build Practice Range")] public static void Build() => Run("draft");
        public static void BuildQuick() => Run("none");
        public static void BuildFinal() => Run("final");
        /// <summary>Build without baking and photograph it in one go: u.py method ...BuildAndShoot -- -hsScene Practice_Range -hsOut dir -hsViews "..."</summary>
        public static void BuildAndShoot() { Run(ScenarioRunner.Arg("-hsBake", "none")); Shots.Run(); }

        static void Run(string bake)
        {
            k = new MapKit(Folder, "Practice_Range"); k.Info.displayName = "FIRING RANGE"; k.Info.ambienceCue = Cues.AmbOutpost; k.Info.playArea = new Bounds(new Vector3(8, 6, 28), new Vector3(76, 22, 76)); k.Info.minimapRect = new Rect(-48, -14, 96, 96); k.Info.killY = -8;
            _concrete = k.Surface("ConcreteWorn"); _timber = k.Surface("PlanksOld"); _ply = k.Surface("Plywood"); _iron = k.Surface("CorrugatedIron"); _green = k.Surface("MetalGreen"); _rust = k.Surface("MetalRusty"); _burlap = k.Surface("Burlap"); k.SetPhysics(_burlap, SurfaceType.Sand);
            Parts(); Land(); Line(); var rack = Rack(); Steel(out var gong, out var mover, out var fine); Dummies(out var popups, out var intro); Lane(out var laneStart, out var last); var discs = Discs(); Boards(out var now, out var best); Clutter(); Light();
            Wire(gong, mover, fine, popups, intro, laneStart, last, discs, now, best); SaveParts(); k.Finish(bake); if (bake != "none") foreach (var f in FaceFight.Check()) Debug.LogError("[HS] CHECK " + f); Debug.Log($"[HS] range built, {rack} guns on the rack");
        }

        // ---------------------------------------------------------------- the firing line
        static void Line()
        {
            k.Group("Line"); k.Slab("Floor", new Vector3(-13, 0.08f, -6.98f), new Vector3(13, 0.08f, 1.1f), 0.4f, _concrete); k.Slab("Footing", new Vector3(-13, 0.08f, -7.4f), new Vector3(13, 0.08f, -6.98f), 0.4f, _concrete);
            var posts = new List<(Vector3, Vector3, Quaternion)>(); for (var x = -12f; x <= 12.1f; x += 4.8f) { posts.Add((new Vector3(x, 1.5f, 0.85f), new Vector3(0.15f, 2.9f, 0.15f), Quaternion.identity)); posts.Add((new Vector3(x, 1.72f, -6.9f), new Vector3(0.15f, 3.3f, 0.15f), Quaternion.identity)); posts.Add((new Vector3(x, 3.17f, -3f), new Vector3(0.1f, 0.2f, 8.9f), Quaternion.Euler(3, 0, 0))); }
            foreach (var z in new[] { 0.85f, -6.9f }) posts.Add((new Vector3(0, z > 0 ? 2.98f : 3.4f, z), new Vector3(24.6f, 0.18f, 0.12f), Quaternion.identity)); for (var z = -6f; z < 1; z += 1.35f) posts.Add((new Vector3(0, 3.31f - (z + 3) * 0.0525f, z), new Vector3(24.8f, 0.06f, 0.1f), Quaternion.identity));
            // Knee braces make it read as carpentry.
            for (var x = -12f; x <= 12.1f; x += 4.8f) foreach (var s in new[] { -1, 1 }) if (Mathf.Abs(x + s * 0.4f) < 12.1f) posts.Add((new Vector3(x + s * 0.3f, 2.62f, 0.85f), new Vector3(0.09f, 0.82f, 0.09f), Quaternion.Euler(0, 0, -45 * s))); k.Boxes("Frame", posts, _timber, 0.01f);
            // Sheets, and below a wall in cuts, none longer than 3 m along the sun: one large face straddles the near edge of the shadow map and lets light through near its foot.
            var tilt = Quaternion.Euler(3, 0, 0); var roof = k.Boxes("Roof", from i in Enumerable.Range(0, 10) from j in Enumerable.Range(0, 3) select (new Vector3(0, 3.38f, -3f) + tilt * new Vector3((i - 4.5f) * 2.54f, 0, (j - 1) * 3.133f), new Vector3(2.54f, 0.04f, 3.133f), tilt), _iron, 0.003f, true, 1); roof.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            var tables = new List<(Vector3, Vector3, Quaternion)>(); for (var i = 0; i < 5; i++) { var x = -9.6f + i * 4.8f; if (i == 4) continue; for (var b = 0; b < 4; b++) tables.Add((new Vector3(x, 0.99f, 0.32f + b * 0.17f), new Vector3(2.7f, 0.045f, 0.158f), Quaternion.Euler(0, 0, 0.15f * (b % 2)))); foreach (var s in new[] { -1.1f, 1.1f }) { tables.Add((new Vector3(x + s, 0.52f, 0.38f), new Vector3(0.09f, 0.88f, 0.09f), Quaternion.identity)); tables.Add((new Vector3(x + s, 0.52f, 0.76f), new Vector3(0.09f, 0.88f, 0.09f), Quaternion.identity)); tables.Add((new Vector3(x + s, 0.9f, 0.57f), new Vector3(0.05f, 0.1f, 0.5f), Quaternion.identity)); } }
            k.Boxes("Benches", tables, _timber, 0.006f); var ply = new List<(Vector3, Vector3, Quaternion)>(); for (var i = 0; i < 4; i++) { var x = i < 2 ? -7.2f - i * 4.8f + 0.12f * i : 7.2f + (i - 2) * 4.8f - 0.12f * (i - 2); ply.Add((new Vector3(x, 1.12f, 0.55f), new Vector3(0.03f, 1.9f, 1.25f), Quaternion.identity)); } k.Boxes("Dividers", ply, _ply, 0.004f);
            // On its own footing, so that no texel of the floor lies under it.
            k.Wall("Back", new Vector3(12.2f, -0.1f, -7.1f), new Vector3(-12.2f, -0.1f, -7.1f), 2.73f, 0.25f, _timber, _timber, Enumerable.Range(1, 9).Select(i => new Opening(i * 2.44f, 0, 0, 0)).ToArray()); k.Box("Skirting", new Vector3(0, 0.15f, -6.955f), new Vector3(24.4f, 0.16f, 0.05f), _timber, 0.008f); k.Boxes("RedLine", new[] { (new Vector3(0, 0.083f, -0.25f), new Vector3(25.6f, 0.008f, 0.1f), Quaternion.identity) }, _orange, 0.001f, false);
            // Tubes hang from the purlins: a row over the trigger wall to read a gun by, and a row over the benches, which the roof keeps out of the sun.
            void Strip(float x, float z) { var top = 3.28f - (z + 3) * 0.0525f; var lamp = k.Box("Tube", new Vector3(x, 2.97f, z), new Vector3(1.25f, 0.05f, 0.1f), _glow, 0.01f, null, false); lamp.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; k.Box("TubeCase", new Vector3(x, 3.025f, z), new Vector3(1.4f, 0.06f, 0.2f), _green, 0.01f, null, false); k.Boxes("TubeRods", new[] { -0.5f, 0.5f }.Select(s => (new Vector3(x + s, (3.05f + top) / 2, z), new Vector3(0.014f, top - 3.05f, 0.014f), Quaternion.identity)), _rust, 0.002f, false, 0); }
            var tube = new Color(1f, 0.95f, 0.87f); foreach (var x in new[] { -6f, -1.2f, 3.6f, 8.7f }) { Strip(x, -4.65f); k.Lamp("RackLight", new Vector3(x, 2.8f, -4.6f), tube, 10, 7.5f, LightmapBakeType.Mixed, LightType.Point, null, 90, false); }
            foreach (var x in new[] { -9.6f, -4.8f, 0f, 4.8f, 9.6f }) { Strip(x, -0.6f); k.Lamp("BenchLight", new Vector3(x, 2.8f, -0.55f), tube, 6, 7); }
            foreach (var s in new[] { -1, 1 }) k.Box("Kerb", new Vector3(s * 13.15f, 0.12f, -3), new Vector3(0.3f, 0.4f, 8.4f), _concrete);
        }

        static int Rack()
        {
            k.Group("Rack"); k.Box("Board", new Vector3(-1.2f, 1.42f, -6.9f), new Vector3(13.4f, 1.75f, 0.04f), _ply, 0.004f, null, false); var n = 0; var order = new[] { "carbine", "ak", "smg45", "smg9", "lmg", "spx", "gl6", "arc", "longbow", "warden", "reaper", "sawnoff", "p9", "r357", "inferno" }; var pegs = new List<(Vector3, Vector3, Quaternion)>(); var tags = new List<(Vector3, Vector3, Quaternion)>();
            foreach (var id in order)
            {
                var w = WeaponCatalog.Get(id); if (!w || !w.worldPrefab) { Debug.LogWarning("[HS] no world model for " + id); continue; }
                var row = n / 8; var at = new Vector3(row > 0 && n == 14 ? 3.95f : new[] { -6.2f, -4.8f, -3.4f, -1.5f, 0f, 1.5f, 3.25f, 4.65f }[n % 8], 1.86f - row * 0.66f, -6.74f); n++; var spot = new GameObject("Rack_" + id).transform; spot.SetParent(k.Root, false); spot.position = at;
                var gun = (GameObject)PrefabUtility.InstantiatePrefab(w.worldPrefab, spot); gun.transform.localRotation = Quaternion.Euler(0, 90, 0); gun.transform.localPosition = Vector3.zero; var b = new Bounds(at, Vector3.zero); foreach (var r in gun.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); gun.transform.position += at - b.center + new Vector3(0, 0, b.extents.z - 0.1f); foreach (var c in gun.GetComponentsInChildren<Collider>()) c.enabled = false;
                foreach (var s in new[] { -1, 1 }) { var x = at.x + s * Mathf.Min(b.extents.x * 0.62f, 0.36f); if (Underside(gun, x, 0.02f) is { } y) pegs.Add((new Vector3(x, y - 0.012f, -6.8f), new Vector3(0.02f, 0.02f, 0.18f), Quaternion.Euler(-6, 0, 0))); }
                var use = new GameObject("Take") { layer = Layers.Interact }; use.transform.SetParent(spot, false); var box = use.AddComponent<BoxCollider>(); box.size = new Vector3(1.35f, 0.6f, 0.9f); box.center = new Vector3(0, 0, 0.35f); box.isTrigger = true; use.AddComponent<WeaponRack>().weaponId = id; tags.Add((new Vector3(at.x, at.y - 0.275f, -6.876f), new Vector3(0.68f, 0.125f, 0.012f), Quaternion.identity)); Words(w.displayName, new Vector3(at.x, at.y - 0.275f, -6.864f), 180, 1f, new Vector2(0.66f, 0.12f), TextAlignmentOptions.Center, Ink);
            }
            // A plate in a sand-filled box beside the rack, to feel each trigger without walking to the line.
            k.Box("TrapBox", new Vector3(8.7f, 1.02f, -6.62f), new Vector3(1.5f, 1.9f, 0.62f), _timber, 0.015f); k.Box("TrapSand", new Vector3(8.7f, 1.35f, -6.33f), new Vector3(1.26f, 1.06f, 0.06f), _burlap, 0.02f); var hang = new GameObject("TryPlate").transform; hang.SetParent(k.Root, false); hang.position = new Vector3(8.7f, 1.83f, -6.2f); hang.rotation = Quaternion.Euler(0, 180, 0); var tryPlate = Part("Plate", Disc(0.24f, 0.012f, true), _steel, hang, new Vector3(0, -0.34f, 0)); var hit = tryPlate.AddComponent<BoxCollider>(); hit.size = new Vector3(0.44f, 0.44f, 0.03f); hit.sharedMaterial = CalibrationScene.Phys("S_Metal"); foreach (var s in new[] { -1, 1 }) Part("Chain", Bar(0.01f, 0.2f), _rust, hang, new Vector3(s * 0.14f, -0.08f, 0)); var st = hang.gameObject.AddComponent<SteelTarget>(); st.kind = SteelTarget.Kind.Swing; st.ring = 0.6f; k.Boxes("TrapArms", new[] { (new Vector3(8.56f, 1.875f, -6.245f), new Vector3(0.03f, 0.05f, 0.14f), Quaternion.identity), (new Vector3(8.84f, 1.875f, -6.245f), new Vector3(0.03f, 0.05f, 0.14f), Quaternion.identity) }, _rust, 0.004f, false); k.Box("TrapSign", new Vector3(8.7f, 2.1f, -6.36f), new Vector3(1.5f, 0.25f, 0.03f), _paper, 0.004f, null, false); Words("Try the trigger here", new Vector3(8.7f, 2.1f, -6.337f), 180, 1.4f, new Vector2(1.45f, 0.2f), TextAlignmentOptions.Center, Ink);
            // Between two posts and straight behind the starting point.
            k.Box("WallSign", new Vector3(0, 2.385f, -6.862f), new Vector3(4.56f, 0.46f, 0.03f), _sign, 0.008f, null, false); Words("Trigger wall", new Vector3(0, 2.475f, -6.835f), 180, 2.3f, new Vector2(4.4f, 0.3f), TextAlignmentOptions.Center, Amber); Words("Every gun pulls and kicks differently. Take one down and feel it.", new Vector3(0, 2.25f, -6.835f), 180, 1.5f, new Vector2(4.4f, 0.2f), TextAlignmentOptions.Center, Chalk);
            // A bench under the guns, with what collects under a bench.
            var bench = new List<(Vector3, Vector3, Quaternion)>(); for (var b = 0; b < 3; b++) bench.Add((new Vector3(-1.2f, 0.8f, -6.8f + b * 0.17f), new Vector3(12.8f, 0.045f, 0.16f), Quaternion.identity)); for (var x = -7.4f; x <= 5.1f; x += 2.08f) foreach (var z in new[] { -6.83f, -6.45f }) bench.Add((new Vector3(x, 0.43f, z), new Vector3(0.08f, 0.7f, 0.08f), Quaternion.identity)); bench.Add((new Vector3(-1.2f, 0.3f, -6.66f), new Vector3(12.6f, 0.03f, 0.42f), Quaternion.identity)); k.Boxes("GunBench", bench, _timber, 0.006f);
            foreach (var (prop, x, y, yaw) in new[] { ("MetalCrateOld", -6.6f, 0.32f, 4f), ("Jerrycan", -5.4f, 0.32f, 80f), ("CrateAmmoGreen", -4.3f, 0.32f, 2f), ("AmmoCan", -3.1f, 0.32f, 12f), ("AmmoCan", -2.75f, 0.32f, -7f), ("CementBag", -1.4f, 0.32f, 88f), ("ToolChest", 0.2f, 0.32f, 0f), ("CrateAmmoOld", 1.8f, 0.32f, -3f), ("CardboardBox", 3f, 0.32f, 15f), ("AmmoCan", -5.5f, 0.823f, 20f), ("CardboardBox", 4.95f, 0.823f, -20f), ("AmmoCan", 2.6f, 0.823f, -8f) }) if (k.HasProp(prop)) { var p = k.Prop(prop, new Vector3(x, y, -6.62f), yaw, 1, false); var size = p.GetComponentInChildren<Renderer>().bounds.size; if (y < 0.5f && size.y > 0.44f || size.z > 0.62f) Object.DestroyImmediate(p); }
            if (pegs.Count > 0) { k.Boxes("Pegs", pegs, _timber, 0.003f, false); k.Boxes("Tags", tags, _paper, 0.002f, false); } return n;
        }

        /// <summary>The lowest point of a hanging gun near this x, so that a peg can really carry it.</summary>
        static float? Underside(GameObject gun, float x, float reach)
        {
            var best = float.MaxValue; foreach (var f in gun.GetComponentsInChildren<MeshFilter>()) { if (!f.sharedMesh || f.name.Contains("LOD1") || f.name.Contains("LOD2")) continue; using var data = MeshUtility.AcquireReadOnlyMeshData(f.sharedMesh); using var v = new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount, Unity.Collections.Allocator.Temp); data[0].GetVertices(v); var m = f.transform.localToWorldMatrix; foreach (var p in v) { var w = m.MultiplyPoint3x4(p); if (Mathf.Abs(w.x - x) < reach && w.y < best) best = w.y; } }
            return best < float.MaxValue ? best : null;
        }

        // ---------------------------------------------------------------- steel
        static void Steel(out SteelTarget gong, out SteelTarget mover, out Transform fine)
        {
            var g = k.Group("Steel"); gong = Gong("BigGong", new Vector3(-3.2f, 0, 35), 0.34f, 1.55f, 0);
            foreach (var (x, z, r) in new[] { (4.5f, 50f, 0.2f), (6.2f, 50f, 0.15f), (-9f, 60f, 0.22f), (9.5f, 75f, 0.22f), (-2.5f, 100f, 0.28f), (-0.6f, 100f, 0.18f), (3.2f, 150f, 0.38f), (-12f, 125f, 0.3f) }) Gong($"Gong_{z:0}", new Vector3(x, 0, z), r, 1.5f, Mathf.InverseLerp(0.36f, 0.14f, r));
            var small = Gong("FinePlate", new Vector3(2.4f, 0, 26), 0.09f, 1.55f, 1); fine = small.transform.GetChild(0);
            for (var i = 0; i < 6; i++) Popper(new Vector3(-7.2f + i * 0.85f, 0, 13.5f + (i % 2) * 0.7f), i % 3 == 2 ? 0.75f : 1f);
            // A man-shaped plate on a trolley, low timber screen in front of the rail.
            mover = Rail(22, -9, 9, 2.6f, false); Rail(44, -13, -1, 4.2f, true);
        }

        static SteelTarget Gong(string name, Vector3 foot, float radius, float height, float ring)
        {
            foot.y = Height(foot.x, foot.z); var w = radius + 0.16f; k.Pipes(name + "_Frame", 0.024f, _rust, true, 10, new[] { foot + new Vector3(-w - 0.16f, -0.05f, 0.28f), foot + new Vector3(-w, height + radius + 0.2f, 0), foot + new Vector3(-w - 0.16f, -0.05f, -0.28f) }, new[] { foot + new Vector3(w + 0.16f, -0.05f, 0.28f), foot + new Vector3(w, height + radius + 0.2f, 0), foot + new Vector3(w + 0.16f, -0.05f, -0.28f) }, new[] { foot + new Vector3(-w - 0.08f, height + radius + 0.2f, 0), foot + new Vector3(w + 0.08f, height + radius + 0.2f, 0) });
            var hinge = new GameObject(name).transform; hinge.SetParent(k.Root, false); hinge.position = foot + Vector3.up * (height + radius + 0.18f); var plate = Part("Plate", Disc(radius, 0.012f, radius > 0.3f && foot.z < 60), _steel, hinge, new Vector3(0, -radius - 0.18f, 0)); var c = plate.AddComponent<BoxCollider>(); c.size = new Vector3(radius * 1.8f, radius * 1.8f, 0.03f); c.sharedMaterial = CalibrationScene.Phys("S_Metal");
            foreach (var s in new[] { -1, 1 }) Part("Chain", Bar(0.012f, 0.24f), _rust, hinge, new Vector3(s * radius * 0.6f, -0.13f, 0)); var t = hinge.gameObject.AddComponent<SteelTarget>(); t.kind = SteelTarget.Kind.Swing; t.ring = ring; return t;
        }
        static void Popper(Vector3 foot, float size)
        {
            foot.y = Height(foot.x, foot.z); k.Box("PopperBase", foot + Vector3.up * 0.03f, new Vector3(0.34f, 0.06f, 0.4f), _rust, 0.006f); var hinge = new GameObject("Popper").transform; hinge.SetParent(k.Root, false); hinge.position = foot + Vector3.up * 0.07f; var p = Part("Plate", PopperShape(size), _steel, hinge, Vector3.zero); var c = p.AddComponent<BoxCollider>(); c.center = new Vector3(0, 0.5f * size, 0); c.size = new Vector3(0.26f, 1f, 0.03f) * size + new Vector3(0, 0, 0.01f); c.sharedMaterial = CalibrationScene.Phys("S_Metal");
            var t = hinge.gameObject.AddComponent<SteelTarget>(); t.kind = SteelTarget.Kind.Fall; t.ring = 0.8f;
        }
        static SteelTarget Rail(float z, float x0, float x1, float speed, bool nervous)
        {
            var y = Height((x0 + x1) / 2, z) + 0.1f; k.Pipes("Rail", 0.03f, _rust, false, 8, new[] { new Vector3(x0 - 0.6f, y, z - 0.18f), new Vector3(x1 + 0.6f, y, z - 0.18f) }, new[] { new Vector3(x0 - 0.6f, y, z + 0.18f), new Vector3(x1 + 0.6f, y, z + 0.18f) });
            var sleepers = new List<(Vector3, Vector3, Quaternion)>(); for (var x = x0 - 0.4f; x < x1 + 0.6f; x += 0.9f) sleepers.Add((new Vector3(x, y - 0.08f, z), new Vector3(0.16f, 0.1f, 0.7f), Quaternion.Euler(0, x * 13 % 5, 0))); k.Boxes("Sleepers", sleepers, _timber, 0.01f, false); var screen = new List<(Vector3, Vector3, Quaternion)>(); for (var x = x0 - 1; x < x1 + 1; x += 2.4f) { screen.Add((new Vector3(x + 1.2f, y + 0.12f, z - 0.75f), new Vector3(2.36f, 0.24f, 0.07f), Quaternion.Euler(0, 0, (x * 7 % 3 - 1) * 0.3f))); screen.Add((new Vector3(x, y + 0.1f, z - 0.68f), new Vector3(0.09f, 0.5f, 0.09f), Quaternion.identity)); } k.Boxes("Screen", screen, _timber, 0.008f);
            var trolley = new GameObject("Trolley").transform; trolley.SetParent(k.Root, false); trolley.position = new Vector3((x0 + x1) / 2, y + 0.03f, z); Part("Bed", ChamferBox(new Vector3(0.6f, 0.08f, 0.5f)), _green, trolley, new Vector3(0, 0.06f, 0)); Part("Post", ChamferBox(new Vector3(0.06f, 0.6f, 0.05f)), _rust, trolley, new Vector3(0, 0.36f, 0.05f)); var m = trolley.gameObject.AddComponent<RailMover>(); m.from = new Vector3(x0, y + 0.03f, z); m.to = new Vector3(x1, y + 0.03f, z); m.speed = speed; m.nervous = nervous; var body = trolley.gameObject.AddComponent<Rigidbody>(); body.isKinematic = true;
            var hinge = new GameObject("Man").transform; hinge.SetParent(trolley, false); hinge.localPosition = new Vector3(0, 0.62f, 0); var p = Part("Plate", ManShape(), _steel, hinge, Vector3.zero); var c = p.AddComponent<BoxCollider>(); c.center = new Vector3(0, 0.39f, 0); c.size = new Vector3(0.44f, 0.8f, 0.03f); c.sharedMaterial = CalibrationScene.Phys("S_Metal"); var t = hinge.gameObject.AddComponent<SteelTarget>(); t.kind = SteelTarget.Kind.Swing; t.ring = 0.35f; return t;
        }

        // ---------------------------------------------------------------- dummies
        static void Dummies(out RangeDummy[] popups, out RangeDummy intro)
        {
            k.Group("Dummies"); intro = Dummy("Dummy_Intro", new Vector3(7.5f, 0, 32), null, false); var list = new List<RangeDummy>();
            foreach (var (x, z) in new[] { (-14f, 24f), (-6f, 28f), (3f, 25f), (13f, 27f), (-17f, 38f), (-8.5f, 45f), (1.5f, 41f), (15.5f, 40f), (-13f, 57f), (5.5f, 60f), (12f, 55f), (-4f, 72f), (16f, 71f) }) { Mound(x, z - 1f); list.Add(Dummy($"Dummy_{x:0}_{z:0}", new Vector3(x, 0, z), null, false)); }
            popups = list.ToArray(); Dummy("Strafer_A", new Vector3(-13, 0, 33), new Vector2(-17, -10), true, 3.6f); Dummy("Strafer_B", new Vector3(12, 0, 48), new Vector2(8, 18), true, 4.9f);
        }
        static void Mound(float x, float z) { if (k.HasProp("Bags_Low2")) k.Prop("Bags_Low2", new Vector3(x, Height(x, z) - 0.03f, z), 0); else k.Box("Bags", new Vector3(x, Height(x, z) + 0.17f, z), new Vector3(1.7f, 0.42f, 0.5f), _burlap, 0.08f); }

        static RangeDummy Dummy(string name, Vector3 foot, Vector2? strafe, bool standing, float speed = 3)
        {
            foot.y = Height(foot.x, foot.z); var root = new GameObject(name) { layer = Layers.Actor }.transform; root.SetParent(k.Root, false); root.SetPositionAndRotation(foot, Quaternion.Euler(0, 180, 0)); RailMover rail = null;
            if (strafe is { } s)
            {
                var y = foot.y + 0.08f; k.Pipes("Rail", 0.03f, _rust, false, 8, new[] { new Vector3(s.x - 0.5f, y, foot.z - 0.18f), new Vector3(s.y + 0.5f, y, foot.z - 0.18f) }, new[] { new Vector3(s.x - 0.5f, y, foot.z + 0.18f), new Vector3(s.y + 0.5f, y, foot.z + 0.18f) }); var sl = new List<(Vector3, Vector3, Quaternion)>(); for (var x = s.x - 0.3f; x < s.y + 0.5f; x += 0.9f) sl.Add((new Vector3(x, y - 0.07f, foot.z), new Vector3(0.16f, 0.09f, 0.7f), Quaternion.identity)); k.Boxes("Sleepers", sl, _timber, 0.01f, false);
                rail = root.gameObject.AddComponent<RailMover>(); root.position = new Vector3((s.x + s.y) / 2, y + 0.02f, foot.z); rail.from = new Vector3(s.x, y + 0.02f, foot.z); rail.to = new Vector3(s.y, y + 0.02f, foot.z); rail.speed = speed; rail.nervous = true;
            }
            var body = root.gameObject.AddComponent<Rigidbody>(); body.isKinematic = true; Part("Base", ChamferBox(new Vector3(0.62f, 0.09f, 0.52f)), _green, root, new Vector3(0, 0.05f, 0)); var hinge = new GameObject("Hinge").transform; hinge.SetParent(root, false); hinge.localPosition = new Vector3(0, 0.1f, 0);
            Part("Post", Tube(0.032f, 0.86f), _rust, hinge, new Vector3(0, 0.42f, 0)); Part("Spring", Tube(0.05f, 0.16f), _dark, hinge, new Vector3(0, 0.1f, 0)); Part("Torso", Torso(), _rubber, hinge, new Vector3(0, 0.82f, 0));
            var d = root.gameObject.AddComponent<RangeDummy>(); d.hinge = hinge; d.rail = rail; d.standing = standing; d.head = Spot(hinge, "Head", 1.55f); d.chest = Spot(hinge, "Chest", 1.18f);
            Zone(hinge, HitZone.Head, new Vector3(0, 1.56f, 0.012f), 0.092f, 0.24f, d); Zone(hinge, HitZone.Neck, new Vector3(0, 1.39f, 0), 0.065f, 0.14f, d); var chest = Zone(hinge, HitZone.Chest, new Vector3(0, 1.2f, 0), 0, 0, d); chest.AddComponent<BoxCollider>().size = new Vector3(0.44f, 0.3f, 0.24f); var belly = Zone(hinge, HitZone.Stomach, new Vector3(0, 0.95f, 0), 0, 0, d); belly.AddComponent<BoxCollider>().size = new Vector3(0.34f, 0.24f, 0.22f); return d;
        }
        static Transform Spot(Transform under, string name, float y) { var t = new GameObject(name).transform; t.SetParent(under, false); t.localPosition = new Vector3(0, y, 0); return t; }
        static GameObject Zone(Transform under, HitZone zone, Vector3 at, float radius, float height, Actor owner) { var g = new GameObject("Hit_" + zone) { layer = Layers.Hitbox }; g.transform.SetParent(under, false); g.transform.localPosition = at; if (radius > 0) { var c = g.AddComponent<CapsuleCollider>(); c.radius = radius; c.height = height; } var h = g.AddComponent<Hitbox>(); h.Zone = zone; h.Owner = owner; return g; }

        // ---------------------------------------------------------------- the slide lane
        const float LaneX = 36;
        static void Lane(out Transform start, out RangeDummy last)
        {
            k.Group("Lane"); start = Spot(k.Root, "LaneStart", 0); start.SetPositionAndRotation(new Vector3(LaneX, Height(LaneX, 0) + 0.05f, 0), Quaternion.identity); float G(float z) => Height(LaneX, z);
            // Run-up, a bar to slide under, a step to leap from, a gap, then a second bar and a wall to vault.
            void Bar(float z) { var y = G(z); k.Boxes("SlideBar", new[] { (new Vector3(LaneX - 2.9f, y + 1.0f, z), new Vector3(0.16f, 2.1f, 0.16f), Quaternion.identity), (new Vector3(LaneX + 2.9f, y + 1.0f, z), new Vector3(0.16f, 2.1f, 0.16f), Quaternion.identity), (new Vector3(LaneX, y + 1.3f, z), new Vector3(5.9f, 0.2f, 0.14f), Quaternion.identity), (new Vector3(LaneX, y + 1.72f, z), new Vector3(5.9f, 0.16f, 0.12f), Quaternion.Euler(0, 0, 0.6f)) }, _timber); }
            Bar(13); k.Box("Leap", new Vector3(LaneX, G(20) + 0.2f, 20), new Vector3(5.2f, 0.9f, 3.2f), _timber, 0.02f); Bar(33); k.Box("Vault", new Vector3(LaneX, G(41) + 0.35f, 41), new Vector3(5.4f, 1.3f, 0.3f), _concrete, 0.02f);
            for (var i = 0; i < 4; i++) k.Box("Tyre" + i, new Vector3(LaneX - 3.6f + i * 2.4f, G(27) + 0.12f, 27 + i % 2 * 0.6f), new Vector3(0.7f, 0.3f, 0.7f), _dark, 0.12f);
            last = Dummy("Dummy_Lane", new Vector3(LaneX + 1.2f, 0, 54), null, false); Dummy("Dummy_LaneB", new Vector3(LaneX - 2.4f, 0, 60), null, true); Popper(new Vector3(LaneX - 3.5f, 0, 47), 1); Popper(new Vector3(LaneX + 3.2f, 0, 49), 1);
        }

        static Transform[] Discs()
        {
            k.Group("Discs"); var all = new List<Transform>(); foreach (var (x, z, h) in new[] { (-15f, 11f, 2.1f), (16f, 16f, 1.6f), (2.5f, 30f, 6.2f) })
            { var y = Height(x, z); k.Pipe("DiscPost", 0.035f, _rust, false, new Vector3(x, y - 0.1f, z), new Vector3(x, y + h, z)); var t = Spot(k.Root, "Disc", 0); t.position = new Vector3(x, y + h, z - 0.05f); t.LookAt(new Vector3(0, 1.7f, -1.5f)); Part("Face", Disc(0.32f, 0.02f), _orange, t, Vector3.zero); all.Add(t); }
            return all.ToArray();
        }

        // ---------------------------------------------------------------- words
        static void Boards(out TextMeshPro now, out TextMeshPro best)
        {
            k.Group("Boards"); foreach (var z in new[] { 10, 25, 50, 75, 100, 150 }) foreach (var s in new[] { -1, 1 })
                { var x = s * (z < 100 ? 20.3f : 17f); var y = Height(x, z); var big = z < 60 ? 1f : 1.6f; k.Boxes("Distance", new[] { (new Vector3(x, y + 1.35f * big, z), new Vector3(1.05f, 0.7f, 0.04f) * big, Quaternion.identity) }, _ply, 0.004f); k.Boxes("DistancePosts", new[] { (new Vector3(x - 0.4f * big, y + 0.6f * big, z + 0.05f), new Vector3(0.07f, 1.5f * big, 0.07f), Quaternion.identity), (new Vector3(x + 0.4f * big, y + 0.6f * big, z + 0.05f), new Vector3(0.07f, 1.5f * big, 0.07f), Quaternion.identity) }, _timber); Words(z.ToString(), new Vector3(x, y + 1.35f * big, z - 0.03f * big), 0, 5.2f * big, new Vector2(1.05f, 0.7f) * big, TextAlignmentOptions.Center, new Color(0.09f, 0.08f, 0.07f)); }
            // The score board stands just past the line where it can be read from any bench.
            var at = new Vector3(-5.4f, 0, 7.2f); at.y = Height(at.x, at.z); const float face = -32; var turn = Quaternion.Euler(0, face, 0); k.Box("ScoreBoard", at + Vector3.up * 1.72f, new Vector3(2.5f, 1.5f, 0.05f), _green, 0.008f, turn); k.Boxes("ScorePosts", new[] { (at + turn * new Vector3(-1.05f, 0.9f, 0.08f), new Vector3(0.09f, 2.4f, 0.09f), turn), (at + turn * new Vector3(1.05f, 0.9f, 0.08f), new Vector3(0.09f, 2.4f, 0.09f), turn) }, _timber);
            Vector3 B(float x, float y) => at + turn * new Vector3(x, y, -0.03f); Words("Quickscope drill", B(0, 2.28f), face, 2.3f, new Vector2(2.3f, 0.3f), TextAlignmentOptions.Center, Amber); Words("Seconds\nQuickscopes\nAccuracy\nTime to kill", B(-0.42f, 1.5f), face, 2f, new Vector2(1.4f, 1), TextAlignmentOptions.Left, Chalk); now = Words("60\n0\n-\n-", B(0.3f, 1.5f), face, 2f, new Vector2(0.6f, 1), TextAlignmentOptions.Right, Chalk); best = Words(" \n-\n-\n-", B(0.8f, 1.5f), face, 2f, new Vector2(0.6f, 1), TextAlignmentOptions.Right, Amber); Words("now", B(0.3f, 2.03f), face, 1.3f, new Vector2(0.6f, 0.2f), TextAlignmentOptions.Right, Chalk); Words("best", B(0.8f, 2.03f), face, 1.3f, new Vector2(0.6f, 0.2f), TextAlignmentOptions.Right, Amber);
            Post(new Vector3(-1.9f, 0.08f, -0.55f), false); Post(new Vector3(5f, 0.08f, -0.55f), true);
        }
        static readonly Color Ink = new(0.09f, 0.08f, 0.07f), Chalk = new(0.9f, 0.88f, 0.8f), Amber = new(0.95f, 0.65f, 0.18f);
        static TextMeshPro Words(string text, Vector3 at, float yaw, float size, Vector2 area, TextAlignmentOptions align, Color c) { var g = new GameObject("Words"); g.transform.SetParent(k.Root, false); g.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var t = g.AddComponent<TextMeshPro>(); t.rectTransform.sizeDelta = area; t.text = text; t.fontSize = size; t.alignment = align; t.color = c; t.textWrappingMode = TextWrappingModes.NoWrap; return t; }
        static void Post(Vector3 at, bool introduction)
        {
            k.Box("Post", at + Vector3.up * 0.5f, new Vector3(0.12f, 1f, 0.12f), _green, 0.01f); k.Box("Panel", at + new Vector3(0, 1.06f, 0.02f), new Vector3(0.36f, 0.24f, 0.06f), _green, 0.01f, Quaternion.Euler(35, 0, 0)); var button = Part("Button", Disc(0.055f, 0.03f), _orange, k.Root, at + new Vector3(0, 1.1f, -0.025f)); button.transform.rotation = Quaternion.Euler(35, 0, 0);
            k.Box("PostStick", at + new Vector3(0, 1.17f, 0.085f), new Vector3(0.04f, 0.5f, 0.02f), _green, 0.004f, null, false); k.Box("PostSign", at + new Vector3(0, 1.4f, 0.066f), new Vector3(0.8f, 0.17f, 0.018f), _paper, 0.004f, null, false); Words(introduction ? "Introduction" : "Quickscope drill", at + new Vector3(0, 1.4f, 0.05f), 0, 1.15f, new Vector2(0.78f, 0.16f), TextAlignmentOptions.Center, Ink);
            var g = new GameObject(introduction ? "IntroductionPost" : "DrillPost") { layer = Layers.Interact }; g.transform.SetParent(k.Root, false); g.transform.position = at + Vector3.up; var c = g.AddComponent<BoxCollider>(); c.isTrigger = true; c.size = new Vector3(0.9f, 1.2f, 0.9f); g.AddComponent<DrillPost>().introduction = introduction;
        }

        static void Clutter()
        {
            k.Group("Clutter"); void P(string n, float x, float z, float yaw, float y = float.NaN, float s = 1) { if (k.HasProp(n)) k.Prop(n, new Vector3(x, float.IsNaN(y) ? Height(x, z) : y, z), yaw, s); }
            P("CrateMilitary", -12.1f, -5.6f, 90, 0.08f); P("CrateAmmoGreen", -11.9f, -4.2f, 80, 0.08f); P("AmmoCan", -9.9f, 0.6f, 25, 1.015f); P("AmmoCan", -5.4f, 0.62f, -15, 1.015f); P("CrateAmmoOld", 11.6f, -5.7f, 200, 0.08f); P("ToolChest", 10.6f, -6.4f, 0, 0.08f); P("FoldingChairs", 11.1f, -6.4f, 185, 0.08f); P("Barrel", 12.4f, 2.6f, 0); P("BarrelRust", 13.1f, 3f, 70); P("Barrel", -13.6f, 2.2f, 30); P("TyreStack", 14.6f, 1.2f, 0); P("LightTower", -18.5f, -4f, 120); P("WaterTote", -15.6f, -5.5f, 5); P("PalletStack", -15.5f, -2.4f, 15); P("RoadBarrier", 27.5f, -5f, 80); P("Generator", 15.8f, -5.6f, -90); P("Container20_Rust", -21.5f, 5.5f, 84); P("HandTruck", 5.75f, -6.6f, 8, 0.08f); P("AmmoCan", -0.95f, 0.62f, 12, 1.015f);
            P("WoodCrateLong", -12.1f, -2.3f, 88, 0.08f); P("MetalStool", -4.1f, -1.3f, 30, 0.08f); P("MetalStool", 5.9f, -1.1f, 75, 0.08f); P("MetalStool", 9.8f, -2.2f, 10, 0.08f); P("Jerrycan", 11.9f, -4.4f, 25, 0.08f); P("Jerrycan", 11.5f, -4.2f, 60, 0.08f); P("BarrelBlue", 13.4f, 1.9f, 12); P("Tyre", 14.8f, 3.6f, 0); P("Tyre", 15.1f, 3.4f, 40, Height(15.1f, 3.4f) + 0.2f); P("CementBag", -14.4f, 1.1f, 80); P("CementBag", -14.6f, 1.6f, 95); P("PalletSacks", -16.8f, 0.6f, 12); P("Pallet", 16.6f, -1.5f, 25); P("MetalCrateOld", 6.9f, -6.5f, 180, 0.08f); P("TrashCan", 12f, 0.4f, 0, 0.08f); P("FireExtinguisher", -12.25f, -0.4f, 90, 0.08f);
            foreach (var (x, z, yaw) in new[] { (-10.5f, 20.6f, 4f), (10.8f, 20.4f, -6f), (0.5f, 47f, 2f) }) P("Bags_Row2", x, z, yaw); P("CarBurnt", -16f, 88f, 40); P("TruckUral", 14f, 112f, 200); P("SatDishRusty", -21f, 66f, 0); P("ScrapPile", 17f, 92f, 0);
            var dry = new[] { "ShrubDryA", "ShrubDryB", "ShrubDryC", "ShrubDryD", "Weeds" }.Where(k.HasProp).ToArray(); var stones = new[] { "StonesA", "StonesB", "RocksA", "RocksB" }.Where(k.HasProp).ToArray(); var rocks = new[] { "Boulder02", "Boulder03", "Boulder04", "Boulder05" }.Where(k.HasProp).ToArray();
            void Strew(string[] what, int count, int seed, float smin, float smax, System.Func<System.Random, (float, float)> where, bool collide) { if (what.Length == 0) return; var r = new System.Random(seed); for (var i = 0; i < count; i++) { var (x, z) = where(r); k.Prop(what[r.Next(what.Length)], new Vector3(x, Height(x, z) - 0.05f, z), (float)r.NextDouble() * 360, Mathf.Lerp(smin, smax, (float)r.NextDouble()), collide); } }
            float L(System.Random r, float a, float b) => Mathf.Lerp(a, b, (float)r.NextDouble()); float Side(System.Random r) => r.Next(2) == 0 ? -1 : 1;
            Strew(dry, 90, 3, 0.7f, 1.3f, r => (Side(r) * L(r, 18.5f, 27f), L(r, 4, 150)), false); Strew(dry, 26, 4, 0.5f, 0.9f, r => (L(r, -16, 16), L(r, 16, 140)), false); Strew(stones, 60, 5, 0.6f, 1.4f, r => (Side(r) * L(r, 16.5f, 24f), L(r, 4, 150)), false); Strew(rocks, 16, 6, 0.6f, 1.5f, r => (Side(r) * L(r, 23, 30f), L(r, 12, 150)), true); Strew(dry, 24, 7, 0.7f, 1.2f, r => (LaneX + Side(r) * L(r, 5.2f, 9), L(r, 2, 66)), false); Strew(dry, 50, 8, 0.8f, 1.5f, r => (L(r, -60, 60), L(r, 158, 190)), false);
        }

        static void Light()
        {
            k.Group("Light"); k.Sun(SunPitch, SunYaw, new Color(1f, 0.84f, 0.65f), 4.2f); k.Sky(Folder + "/Sky/T_RangeSky.exr", SkyTurn, 0.75f); k.Look("Look_Outpost"); RenderSettings.ambientIntensity = 1.5f; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.0023f; RenderSettings.fogColor = new Color(0.55f, 0.52f, 0.49f);
            k.Reflection(new Vector3(0, 2, -3), new Vector3(27, 5, 9)); k.Reflection(new Vector3(0, 4, 60), new Vector3(60, 22, 126), 256, 4); k.Reflection(new Vector3(LaneX, 3, 30), new Vector3(16, 14, 80), 128, 3); k.Indoor(new Vector3(0, 1.7f, -3), new Vector3(26, 3.4f, 8.2f));
            k.Marker(MarkerType.SpawnAlpha, new Vector3(0, 0.09f, -1.6f), 0); k.Marker(MarkerType.IntroCamera, new Vector3(-9.5f, 2.2f, -4.5f), 28); foreach (var (c, s) in new[] { (new Vector3(-24.5f, 6, 30), new Vector3(1, 24, 90)), (new Vector3(46f, 6, 30), new Vector3(1, 24, 90)), (new Vector3(10, 6, -9.5f), new Vector3(72, 24, 1)), (new Vector3(10, 6, 66f), new Vector3(72, 24, 1)) }) k.Clip(c, s);
        }
        const float SunPitch = 21, SunYaw = 38, SkyTurn = 0;

        static void Wire(SteelTarget gong, SteelTarget mover, Transform fine, RangeDummy[] popups, RangeDummy intro, Transform lane, RangeDummy last, Transform[] discs, TextMeshPro now, TextMeshPro best)
        {
            var g = new GameObject("Range"); g.transform.SetParent(k.Root, false); var m = g.AddComponent<RangeMaster>(); m.start = Spot(k.Root, "Start", 0); m.start.position = new Vector3(0, 0.1f, -1.6f); m.Drill = g.AddComponent<PracticeDrill>(); m.Drill.popups = popups; m.Hud = g.AddComponent<RangeHud>(); var c = m.Coach = g.AddComponent<IntroCoach>(); c.Hud = m.Hud; c.gong = gong; c.mover = mover; c.fine = fine; c.popup = intro; c.last = last; c.laneStart = lane; c.discs = discs; var s = g.AddComponent<ScoreBoard>(); s.now = now; s.best = best;
        }
    }
}
