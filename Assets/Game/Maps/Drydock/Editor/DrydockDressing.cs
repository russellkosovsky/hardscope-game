using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;
using static Hardscope.EditorTools.DrydockLayout;

namespace Hardscope.EditorTools
{
    /// <summary>Everything that is not architecture: quay furniture, ship, yards, skyline, cover, clutter, decals.</summary>
    public static partial class BuildDrydock
    {
        // ---------------------------------------------------------------- quay
        static void Quay()
        {
            k.Group("Quay"); Seed(41); foreach (var x in new[] { -33.6f, -24.0f, -14.4f, -4.8f, 4.8f, 14.4f, 24.0f, 33.6f }) k.Prop("Bollard", V(x, 0, QuayEdge + 0.55f), 0);
            // mooring lines from the bow and spring lines along the side, sagging
            Rope(V(8.2f, 5.2f, -29.9f), V(-4.8f, 0.45f, QuayEdge + 0.55f), 0.9f); Rope(V(8.4f, 5.2f, -29.9f), V(-14.4f, 0.45f, QuayEdge + 0.55f), 1.5f); Rope(V(12.4f, 5.1f, -28.6f), V(4.8f, 0.45f, QuayEdge + 0.55f), 0.35f); Rope(V(16f, 3.9f, -27.9f), V(24f, 0.45f, QuayEdge + 0.55f), 0.45f); Rope(V(44f, 3.9f, -27.9f), V(33.6f, 0.45f, QuayEdge + 0.55f), 0.5f);
            foreach (var x in new[] { 15.5f, 29.5f, 43f }) { var f = new List<Vector3> { V(x - 1.6f, WaterY + 0.55f, -26.95f), V(x - 1.35f, WaterY + 0.55f, -26.95f), V(x + 1.35f, WaterY + 0.55f, -26.95f), V(x + 1.6f, WaterY + 0.55f, -26.95f) }; k.Pipe("Fender", 0.70f, rubber, false, f.ToArray()); for (var i = 0; i < 6; i++) k.Prop("Tyre", V(x - 1.2f + i * 0.48f, WaterY + 0.95f, -26.95f), Quaternion.Euler(0, 90, 0), 2.0f, false); k.Pipe("FenderChain", 0.018f, bare, false, V(x - 1.6f, WaterY + 0.6f, -26.9f), V(x - 1.8f, 0.05f, QuayEdge + 0.02f)); k.Pipe("FenderChain", 0.018f, bare, false, V(x + 1.6f, WaterY + 0.6f, -26.9f), V(x + 1.8f, 0.05f, QuayEdge + 0.02f)); }
            for (var i = 0; i < 9; i++) k.Prop("Tyre", V(-35f + i * 4.6f + R(-0.4f, 0.4f), -1.15f + R(-0.15f, 0.1f), QuayEdge - 0.10f), Quaternion.Euler(0, 0, R(-8, 8)), 1.5f, false);
            foreach (var x in new[] { -20.2f, -1.4f }) { var runs = new List<Vector3[]>(); foreach (var s in new[] { -0.22f, 0.22f }) runs.Add(new[] { V(x + s, -2.6f, QuayEdge - 0.12f), V(x + s, 0.35f, QuayEdge - 0.12f), V(x + s, 0.75f, QuayEdge + 0.18f), V(x + s, 0.75f, QuayEdge + 0.55f), V(x + s, 0.02f, QuayEdge + 0.72f) }); for (var i = 0; i < 9; i++) runs.Add(new[] { V(x - 0.22f, -2.4f + i * 0.3f, QuayEdge - 0.12f), V(x + 0.22f, -2.4f + i * 0.3f, QuayEdge - 0.12f) }); k.Pipes("QuayLadder", 0.022f, yellow, false, 6, runs.ToArray()); }
            foreach (var (x, z) in new[] { (-16.2f, -24.5f), (3.4f, -24.4f), (25.6f, -24.3f), (-31.6f, -24.9f) }) { var turns = new List<Vector3>(); for (var i = 0; i <= 150; i++) { var t = i / 150f; var a = t * Mathf.PI * 2 * 7.3f; var r = t < 0.55f ? Mathf.Lerp(0.52f, 0.17f, t / 0.55f) : Mathf.Lerp(0.20f, 0.47f, (t - 0.55f) / 0.45f); turns.Add(V(x + Mathf.Cos(a) * r, t < 0.55f ? 0.035f : 0.10f, z + Mathf.Sin(a) * r)); } k.Pipes("RopeCoil", 0.036f, DrydockAssets.Mat("RopeHemp"), false, 6, turns.ToArray()); }
            // life-buoy stand, power pedestals for refrigerated boxes, signs
            foreach (var x in new[] { -28.4f, 21.6f }) { k.Box("BuoyPost", V(x, 0.8f, QuayEdge + 1.05f), V(0.10f, 1.6f, 0.10f), DrydockAssets.Mat("PaintRed"), 0.01f); k.Box("BuoyBoard", V(x, 1.35f, QuayEdge + 1.12f), V(0.95f, 0.95f, 0.03f), DrydockAssets.Mat("PaintRed"), 0.01f); k.Prop("Lifebuoy", V(x, 0.93f, QuayEdge + 1.22f), 0); }
            foreach (var x in new[] { -12.6f, 12.6f }) k.Prop("UtilityBox", V(x, 0, -16.35f), 180); Mast(-24.0f, -18.0f, 160); Mast(24.0f, -18.0f, 200); Mast(-36.6f, 7.4f, 270); Mast(36.6f, 7.4f, 90); Exact(k.Prop("Gangway", Vector3.zero, 0)); Solid("GangwayFoot", V(27.6f, 0.6f, -26.4f), V(1.2f, 1.2f, 1.2f), SurfaceType.Metal).layer = Layers.PlayerClip;
        }
        /// <summary>The floodlights look along the model's back: at yaw 0 they face south.</summary>
        static void Mast(float x, float z, float yaw)
        {
            k.Prop("LightMast", V(x, 0, z), yaw); var f = Yaw(yaw) * Vector3.back; k.Lamp("MastLight", V(x, 13.6f, z) + f * 0.6f, new Color(1f, 0.60f, 0.26f), 420, 30, LightmapBakeType.Mixed, LightType.Spot, (f * 0.75f + Vector3.down).normalized, 100, false);
        }
        static void Rope(Vector3 a, Vector3 b, float sag) { var p = Enumerable.Range(0, 17).Select(i => { var t = i / 16f; return Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t)); }).ToArray(); k.Pipes("MooringRope", 0.038f, DrydockAssets.Mat("RopeHemp"), false, 7, p); var loop = Enumerable.Range(0, 13).Select(i => { var t = i / 12f * Mathf.PI * 2; return b + V(Mathf.Cos(t) * 0.30f, -0.10f + 0.05f * Mathf.Sin(t * 2), Mathf.Sin(t) * 0.25f); }).ToArray(); k.Pipes("RopeEye", 0.038f, DrydockAssets.Mat("RopeHemp"), false, 7, loop); }

        static void Ship()
        {
            k.Group("Ship"); Exact(k.Prop("Ship", Vector3.zero)); var paints = new[] { "Rust", "Blue", "Green", "Orange", "Grey", "White" }; Seed(51);
            for (var bay = 0; bay < 6; bay++) for (var row = 0; row < 4; row++) { var tiers = bay == 0 ? 0 : _r.Next(1, 3) + (bay > 3 ? 1 : 0); if (row == 3 && bay is 1 or 4) tiers = 1; for (var t = 0; t < tiers; t++) Far(k.Prop($"Container20_closed_{paints[_r.Next(6)]}", V(21.4f + bay * 6.45f, 4.24f + t * ContainerH, -38.4f + row * 2.52f), R(0, 1) < 0.5f ? 0 : 180)); }
        }

        // ---------------------------------------------------------------- yards
        static void Yards()
        {
            // the western wall shows you its shaded side and stands behind everybody on the quay and the road: painted, or dark figures would drown in it
            k.Group("Yards"); Seed(61); var paints = new[] { "Blue", "Rust", "Green", "Orange", "Grey", "White" };
            foreach (var s in new[] { -1, 1 })
            {
                // these close the dock road at both ends, so everybody on it is seen against the lower one: pale, and lit from the corner of the shed
                foreach (var l in new[] { 0, 1 }) { k.Prop($"Container20_closed_{(s < 0 || l == 0 ? "White" : "Grey")}", V(s * 26.6f, l * ContainerH, 3.75f), l == 0 ? 90 : 270); }
                k.Prop("WallLamp", V(s * 18.9f, 4.62f, ShedS - 0.15f), 180, 1, false); k.Lamp("RoadEndLamp", V(s * 19.3f, 4.5f, ShedS - 0.6f), new Color(1f, 0.70f, 0.38f), 50, 17, LightmapBakeType.Baked, LightType.Spot, V(s * 6.1f, -3.2f, -4.3f), 60, false);
                for (var i = 0; i < 17; i++) { var z = -24.6f + i * 3.06f; k.Box("PrecastPanel", V(s * 37.85f, 1.2f, z), V(0.16f, 2.4f, 2.9f), s < 0 ? limewash : cast, 0.02f); k.Box("PrecastPost", V(s * 37.80f, 1.35f, z + 1.53f), V(0.28f, 2.7f, 0.22f), cast, 0.025f); }
                var fence = new List<Vector3[]>(); for (var i = 0; i < 18; i++) { var z = -26.1f + i * 3.06f; fence.Add(new[] { V(s * 37.85f, 2.4f, z), V(s * 37.85f, 3.3f, z), V(s * 37.55f, 3.65f, z) }); } k.Pipes("FencePosts", 0.028f, galv, false, 6, fence.ToArray()); k.Pipes("BarbedWire", 0.006f, bare, false, 4, Enumerable.Range(0, 5).Select(i => { var q = Vector3.Lerp(V(s * 37.85f, 2.65f, 0), V(s * 37.55f, 3.62f, 0), i / 4f); return Enumerable.Range(0, 53).Select(n => q + V(0, 0.02f * Mathf.Sin(n * 2.1f + i), -26.1f + n)).ToArray(); }).ToArray());
                k.Wall("YardNorth", V(s < 0 ? West : 20.3f, 0, North + 0.1f), V(s < 0 ? -20.3f : East, 0, North + 0.1f), 5.2f, 0.3f, brick, brick); k.Box("YardNorthCap", V(s * 28.95f, 5.26f, North + 0.1f), V(17.4f, 0.12f, 0.44f), cast, 0.02f); for (var i = 0; i < 5; i++) k.Box("Pier", V(s * (22.2f + i * 3.6f), 2.6f, North - 0.12f), V(0.46f, 5.2f, 0.24f), brick, 0.01f);
                // terminal stacks beyond the wall, with gaps for the light
                for (var i = 0; i < 5; i++) { if (s < 0 && i == 1) continue; var tiers = (i * 2 + (s > 0 ? 1 : 0)) % 3 + (s < 0 ? 1 : 2); for (var l = 0; l < Mathf.Min(tiers, s < 0 ? 2 : 3); l++) k.Prop($"Container40_closed_{paints[(i * 2 + l * 3 + s + 1) % 6]}", V(s * (40.6f + R(-0.1f, 0.1f)), l * ContainerH, -20.5f + i * 12.6f), l % 2 == 0 ? 90 : 270); }
                Trailer(V(s * 24.4f, 0, 14.0f), s < 0 ? 90 : 270, s < 0 ? "Grey" : "Orange"); foreach (var r in k.Prop("CoveredCar", V(s * 29.6f, 0, 21.0f), s * 86).GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = DrydockAssets.Mat("CarCoverPale");
            }
            Exact(k.Prop("Forklift", V(33.8f, 0, 11.8f), 205)); k.Prop("Generator", V(-28.6f, 0, 24.3f), 10); Exact(k.Prop("OceanBuoy", V(-36.0f, 0, -9.6f), 20)); Exact(k.Prop("OceanBuoy", V(35.9f, 0, 23.6f), 70)); Exact(k.Prop("OceanBuoy", V(34.6f, 0, 24.0f), 200, 0.92f));
        }

        /// <summary>A 20 ft box on its parked trailer. You can crawl under it.</summary>
        static void Trailer(Vector3 at, float yaw, string paint)
        {
            var q = Yaw(yaw); void Part(string n, Vector3 c, Vector3 size, SurfaceType t = SurfaceType.Metal) => Solid(n, at + q * c, size, t, q); k.Prop("Chassis", at, yaw); k.Prop($"Container20_closed_{paint}", at + Vector3.up * 1.2f, yaw);
            foreach (var x in new[] { 1.35f, 2.62f }) foreach (var s in new[] { -1, 1 }) { var face = s > 0 ? yaw : yaw + 180; var n = x > 2 == s > 0 ? "TruckWheelA" : "TruckWheelB"; k.Prop(n, at + q * V(x, 0.488f, s * 1.13f), face); k.Prop(n, at + q * V(x, 0.488f, s * 0.86f), face + 180); } // twins stand dish to dish
            Part("ChassisBeams", V(-0.2f, 0.98f, 0), V(7.4f, 0.42f, 1.1f)); foreach (var s in new[] { -1, 1 }) { Part("ChassisWheels", V(1.98f, 0.51f, s * 1.0f), V(2.3f, 1.02f, 0.52f), SurfaceType.Fabric); Part("ChassisLeg", V(-2.35f, 0.45f, s * 0.66f), V(0.22f, 0.9f, 0.22f)); Part("ChassisGuard", V(-1.2f, 0.62f, s * 1.16f), V(3.6f, 0.34f, 0.06f)); } Part("ChassisBumper", V(3.42f, 0.62f, 0), V(0.1f, 0.18f, 2.3f));
        }

        // ---------------------------------------------------------------- cover: same places and heights as the grey layout
        static void Barrier(float x, float z, float yaw, int n = 2) { for (var i = 0; i < n; i++) k.Prop("RoadBarrier", V(x, 0, z) + Yaw(yaw) * V((i - (n - 1) / 2f) * 1.585f, 0, R(-0.03f, 0.03f)), yaw + R(-1.5f, 1.5f) + (i % 2) * 180); }
        static void Stack(float x, float z, float yaw, params string[] props) { var h = 0f; foreach (var p in props) { k.Prop(p, V(x, h, z), yaw + R(-4, 4)); h += p switch { "PalletCartons" => 1.52f, "PalletCartonsLow" => 1.18f, "PalletSacks" => 1.01f, "PalletDrums" => 1.03f, "PalletTubs" => 1.09f, "PalletStack" => 1.05f, "Pallet" => 0.15f, _ => 1f }; } }
        static void Cover()
        {
            k.Group("Cover"); Seed(81);
            foreach (var s in new[] { -1, 1 })
            {
                Barrier(s * 24.6f, -23.2f, 90); Barrier(s * 16.2f, -21.4f, s * 12); Barrier(s * 10.6f, -24.2f, s * -8); Barrier(s * 3.4f, -20.8f, s * 20); Stack(s * 20.4f, -24.4f, s * 6, s < 0 ? "PalletSacks" : "PalletStack"); Stack(s * 13f, -19.9f, 0, s < 0 ? "PalletDrums" : "PalletTubs");
                Barrier(s * 30.4f, -23.6f, 90); Stack(s * 32.8f, -21.6f, 0, s < 0 ? "PalletCartonsLow" : "PalletDrums"); for (var i = 0; i < 6; i++) k.Box("SteelPlate", V(s * 34.6f + R(-0.05f, 0.05f), 0.16f + i * 0.095f, -23.4f + R(-0.05f, 0.05f)), V(2.4f, 0.075f, 5f), plate, 0.006f, Yaw(R(-1.2f, 1.2f))); k.Boxes("PlateDunnage", Enumerable.Range(0, 4).Select(i => (V(s * 34.6f, 0.06f, -25.4f + i * 1.35f), V(2.6f, 0.12f, 0.14f), Quaternion.identity)), planks, 0.01f);
                // ways up
                Stack(s * 11.6f, -12.2f, 0, s < 0 ? "PalletCartonsLow" : "PalletSacks"); k.Prop(s < 0 ? "PalletTubs" : "PalletDrums", V(s * 15.6f, ContainerH, -14.0f), R(-6, 6)); k.Prop(s < 0 ? "PalletDrums" : "PalletTubs", V(s * 15.7f, ContainerH, -2.85f), R(-4, 4));
                // dock road
                Stack(s * 3.7f, 8.1f, 0, "PalletStack", "PalletCartons"); Stack(s * 5.1f, 8.15f, 90, s < 0 ? "PalletCartons" : "PalletSacks", s < 0 ? "PalletTubs" : "PalletCartonsLow"); Stack(s * 18.4f, 6.8f, 20, "PalletTubs");
                // yards
                Barrier(s * 30.2f, -8.4f, s * 30); Barrier(s * 35.0f, -1.2f, 0); Stack(s * 30.6f, 0.4f, 15, s < 0 ? "PalletDrums" : "PalletCartonsLow"); k.Prop("PalletSacks", V(s * 31.75f, 0, 0.6f), 30); Stack(s * 34.2f, -12.0f, 5, "PalletStack", "PalletSacks"); Stack(s * 32.9f, -12.2f, 85, "PalletCartons"); Stack(s * 29f, 17.2f, 35, "PalletStack");
                // shed
                Stack(s * 10.5f, 15.55f, 0, "PalletCartons", "PalletCartonsLow"); Stack(s * 11.8f, 15.55f, 0, "PalletTubs", "PalletSacks"); Stack(s * 17.6f, 12.2f, 10, s < 0 ? "PalletCartonsLow" : "PalletDrums"); Stack(s * 17.4f, 21.4f, 0, "PalletCartons"); Stack(s * 11.4f, 18.98f, 0, "PalletTubs", "PalletCartonsLow"); Stack(s * 3.4f, 11.4f, 0, s < 0 ? "PalletDrums" : "PalletTubs");
            }
            k.Prop("TestWeight", V(-3.7f, 0, -9.6f), 12); k.Prop("TestWeight", V(4.0f, 0, -4.6f), -18); k.Prop("CableReel", V(-5.0f, 0, -1.4f), 30); Stack(5.6f, -9.6f, 8, "PalletCartons", "PalletTubs"); k.Prop("PalletSacks", V(6.8f, 0, -9.3f), 95); Barrier(0.3f, -11.6f, 4); Barrier(1.0f, 1.6f, -6);
            Exact(k.Prop("Forklift", V(-7.2f, 0, -21.4f), 70)); k.Prop("CableReel", V(7.6f, 0, -21.8f), -20); k.Prop("CableReel", V(9.5f, 0, -20.4f), 35, 0.72f);
            var steps = V(-13.1f, 0, -10.4f); k.Prop("AccessSteps", steps, 0); Ramp(steps, 0, 1.66f, ContainerH, 3.6f); Solid("StepsTop", V(-13.1f, ContainerH - 0.05f, -6.2f), V(1.75f, 0.1f, 1.25f), SurfaceType.Metal); SolidRail(V(-12.27f, 0.1f, -10.3f), V(-12.27f, ContainerH, -6.8f)); SolidRail(V(-12.27f, ContainerH, -6.8f), V(-12.27f, ContainerH, -5.6f)); foreach (var x in new[] { -13.94f, -12.27f }) Solid("StepsLeg", V(x, 1.2f, -5.7f), V(0.08f, 2.4f, 0.08f), SurfaceType.Metal);
            Clutter(); Air();
        }

        /// <summary>A little life: sea spray, steam, one failing lamp, dust where the sun comes into the shed.</summary>
        static void Air()
        {
            k.Group("Air"); void Fx(string id, Vector3 at, Vector3 to, float scale = 1, float range = 45) { var f = k.Adopt(new GameObject(id.Replace('/', '_'))).AddComponent<FxAmbient>(); f.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to)); f.id = id; f.scale = scale; f.range = range; }
            // gulls over the ship: a sliver of a body and two bent wings
            Mesh Sheet(string n, params Vector3[] v) { var t = new System.Collections.Generic.List<int>(); for (var i = 1; i + 1 < v.Length; i++) t.AddRange(new[] { 0, i, i + 1, 0, i + 1, i }); var m = new Mesh { name = n, vertices = v, triangles = t.ToArray(), normals = v.Select(_ => Vector3.up).ToArray(), uv = v.Select(p => new Vector2(p.x, p.z)).ToArray() }; m.RecalculateBounds(); return m; }
            Object Keep(Object o) { UnityEditor.AssetDatabase.DeleteAsset($"{DrydockAssets.Dir}/Models/{o.name}.asset"); UnityEditor.AssetDatabase.CreateAsset(o, $"{DrydockAssets.Dir}/Models/{o.name}.asset"); return o; }
            foreach (var (p, n) in new[] { (V(38, 27, -44), 8), (V(-34, 24, -58), 5) }) { var g = k.Adopt(new GameObject("Gulls")).AddComponent<Gulls>(); g.transform.position = p; g.count = n; g.material = DrydockAssets.Mat("Gull"); }
            var body = (Mesh)Keep(Sheet("GullBody", V(0, 0, 0.26f), V(0.055f, 0, 0.10f), V(0.05f, 0, -0.10f), V(0.075f, 0, -0.27f), V(-0.075f, 0, -0.27f), V(-0.05f, 0, -0.10f), V(-0.055f, 0, 0.10f))); var wing = (Mesh)Keep(Sheet("GullWing", V(0, 0, 0.09f), V(0.28f, 0.05f, 0.13f), V(0.66f, 0.01f, -0.06f), V(0.30f, 0.045f, -0.02f), V(0, 0, -0.08f))); foreach (var g in Object.FindObjectsByType<Gulls>(FindObjectsInactive.Exclude)) { g.body = body; g.wing = wing; }
            foreach (var x in new[] { -30f, -12f, 1f }) Fx("env/spray", V(x, WaterY + 0.1f, QuayEdge - 0.5f), Vector3.forward); Fx("env/steam", V(-21.5f, 0.02f, 3.62f), Vector3.up, 0.8f); Fx("env/steam", V(9.6f, 3.6f, ShedS - 0.35f), Vector3.back, 0.5f); Fx("env/sparks", V(4.2f, 3.0f, ShedS - 0.3f), Vector3.down, 0.7f, 30); foreach (var x in new[] { -14f, 0f, 13f }) Fx("env/dust", V(x, 3f, 14.5f), Vector3.forward, 1, 35);
        }

        static void Clutter()
        {
            k.Group("Clutter"); Seed(91);
            foreach (var (n, x, y, z, yaw) in new (string, float, float, float, float)[]
            {
                ("PalletTruck", -11.2f, 0, 12.0f, 40), ("HandTruck", 6.9f, 0, 9.75f, 200), ("ToolChest", -19.4f, 0, 14.0f, 90), ("StorageCart", 19.0f, 0, 9.95f, 90), ("LpgTank", 19.6f, 0, 14.2f, 0), ("LpgTank", 19.55f, 0, 13.7f, 60), ("PropaneTank", 19.2f, 0, 14.0f, 20), ("Generator", -16.0f, 0, 24.3f, 185), ("UtilityBox", 5.9f, 0, 9.55f, 0), ("UtilityBoxSmall", -19.65f, 0, 21.4f, 90), ("FireExtinguisher", -12.5f, 0, 9.55f, 0), ("FireExtinguisher", 12.5f, 0, 9.55f, 0), ("WetFloorSign", -17.4f, 0, 15.2f, 30), ("TrashCan", -19.5f, 0, 10.0f, 0), ("TrashCan", 6.35f, 0, 8.65f, 40), ("TrashBag", 6.9f, 0, 8.6f, 10), ("TrashBag", 7.25f, 0, 8.4f, 120), ("BarrelBlue", -12.0f, 0, 8.55f, 0), ("BarrelBlue", -11.35f, 0, 8.6f, 70), ("BarrelBlue", 11.9f, 0, 8.5f, 20),
                ("Jerrycan", -28.0f, 0, 24.2f, 15), ("Jerrycan", -11.7f, 0, 7.95f, 40), ("PlasticTub", 12.4f, 0, 8.6f, 12), ("PlasticTub", -6.3f, 0, 7.0f, 60), ("CardboardBox", 7.7f, 0, 10.1f, 20), ("CardboardBox", 8.2f, 0, 10.2f, -14), ("CementBag", -22.0f, 0, -24.9f, 10), ("CementBag", -19.5f, 0, -23.6f, 75), ("Tyre", -30.2f, 0, -25.0f, 0), ("BarrelBlue", 28.7f, 0, -20.2f, 0), ("BarrelBlue", 29.3f, 0, -20.6f, 90), ("BarrelBlue", -28.6f, 0, -15.6f, 30), ("PalletTruck", -30.8f, 0, 9.4f, 140), ("AirconUnit", -28.35f, 0, 3.0f, 270), ("AirconUnit", 28.35f, 0, 4.4f, 90), ("Pallet", -33.0f, 0, 5.6f, 18), ("Pallet", 31.0f, 0, 7.0f, 70), ("Pallet", -21.8f, 0, -11.6f, 8), ("Pallet", 7.9f, 0, 0.0f, 33), ("Pallet", -2.6f, 0, 23.6f, 5), ("Pallet", 2.2f, 0, 20.6f, 64), ("ManholeCover", -22.8f, -0.035f, 6.3f, 0), ("ManholeCover", 9.4f, -0.035f, -7.6f, 0), ("ManholeCover", 32.0f, -0.035f, 14.0f, 0), ("ManholeCover", -14f, -0.035f, -24.6f, 0)
            }) k.Prop(n, V(x, y, z), yaw);
            foreach (var (x, y, z, r) in new[] { (-29.7f, 0.08f, -24.7f, 80f), (-30.4f, 0.24f, -25.0f, 20f), (-30.1f, 0.40f, -24.95f, 130f) }) k.Prop("Tyre", V(x, y, z), Quaternion.Euler(90, r, 0), 1, false);
            // façade: pipes, conduit, lamps, cameras, air conditioners
            var z0 = ShedS - 0.22f; k.Pipe("SteamPipe", 0.075f, galv, false, V(-19.9f, 3.82f, z0), V(-6.2f, 3.82f, z0), V(-6.2f, 3.55f, z0), V(6.2f, 3.55f, z0), V(6.2f, 3.82f, z0), V(19.9f, 3.82f, z0)); k.Pipe("Conduit", 0.018f, dark, false, V(-12.4f, 0.9f, z0 + 0.05f), V(-12.4f, 3.68f, z0 + 0.05f), V(12.4f, 3.68f, z0 + 0.05f), V(12.4f, 0.9f, z0 + 0.05f)); foreach (var x in new[] { -12.4f, 12.4f }) k.Box("Switch", V(x, 1.15f, z0 + 0.02f), V(0.26f, 0.5f, 0.14f), dark, 0.015f, null, false);
            foreach (var x in new[] { -17.4f, -11.6f, -4.2f, 4.2f, 11.6f, 17.4f }) { var body = k.Prop("WallLamp", V(x, 3.05f, ShedS - 0.15f), 180, 1, false); var lamp = k.Lamp("DoorLamp", V(x, 3.0f, ShedS - 0.55f), new Color(1f, 0.62f, 0.28f), 26, 8.5f, x == 4.2f ? LightmapBakeType.Realtime : LightmapBakeType.Mixed, LightType.Spot, V(0, -1, -0.45f), 120, false); if (x == 4.2f) { var f = lamp.gameObject.AddComponent<LampFlicker>(); f.kind = LampFlicker.Kind.Dying; f.glow = body.GetComponentsInChildren<MeshRenderer>(); } } foreach (var x in new[] { -19.6f, 19.6f }) k.Prop("SecurityCamera", V(x, 4.3f, ShedS - 0.2f), 180, 1, false);
            foreach (var x in new[] { -10.4f, 6.7f }) k.Prop("AirconUnit", V(x, 4.35f, ShedS - 0.42f), 180, 0.75f, false);
            // cables across the maze and hoses on the ground
            Cable(V(-9f, 5.18f, 3.2f), V(-3.9f, 6.9f, 5.0f), 0.5f); Cable(V(9f, 5.18f, 3.2f), V(3.9f, 6.9f, 5.0f), 0.4f); Cable(V(-23.8f, 9f, -18f), V(-19f, 5.2f, -14f), 0.7f); Cable(V(-6f, 5.9f, ShedS - 0.2f), V(-3.9f, 7.4f, 5.6f), 0.3f);
            foreach (var (a, b, n) in new[] { (V(-12.6f, 0.02f, -15.9f), V(-6.4f, 0.02f, -17.1f), 1f), (V(12.6f, 0.02f, -15.9f), V(5.6f, 0.02f, -12.0f), 1.3f), (V(-28.4f, 0.02f, 24.0f), V(-22.4f, 0.02f, 18.4f), 1.6f) }) k.Pipes("GroundCable", 0.017f, rubber, false, 6, Enumerable.Range(0, 25).Select(i => { var t = i / 24f; var side = Vector3.Cross(Vector3.up, (b - a).normalized); return Vector3.Lerp(a, b, t) + side * (n * 0.35f * Mathf.Sin(t * 9 + n * 5) * Mathf.Sin(t * Mathf.PI)); }).ToArray());
        }
        static void Cable(Vector3 a, Vector3 b, float sag) => k.Pipes("Cable", 0.013f, rubber, false, 5, Enumerable.Range(0, 13).Select(i => { var t = i / 12f; return Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t)); }).ToArray());

        // ---------------------------------------------------------------- decals
        static void Ink(string n, float x, float z, float yaw, float w, float h, float y = 0) => k.Decal(DrydockAssets.Decal(n), V(x, y + 0.1f, z), Vector3.down, yaw, w, h, 0.35f);
        static void Hang(string n, Vector3 at, Vector3 into, float w, float h, float depth = 0.3f, float roll = 0) => k.Decal(DrydockAssets.Decal(n), at, into, roll, w, h, depth);
        static void Decals()
        {
            k.Group("Decals"); Seed(101); Vector3 N = Vector3.forward, S = Vector3.back, E = Vector3.right, W = Vector3.left;
            for (var i = 0; i < 9; i++) Ink("LineYellow", -34f + i * 8.5f, -24.55f, 0, 8.4f, 0.32f); for (var i = 0; i < 7; i++) Ink("LineWhite", -25.5f + i * 8.5f, 7.9f, 0, 8.4f, 0.22f); Ink("Berth4", -20f, -19.4f, 0, 5.2f, 1.3f); Ink("Num04", 0.4f, -8.9f, 0, 2.4f, 1.9f); Ink("Num07", 20.6f, -10.2f, 90, 2f, 1.7f); Ink("Row2", -23.3f, -3.4f, 90, 3.4f, 1.15f); Ink("Row3", 23.4f, 1.8f, 270, 3.4f, 1.15f); Ink("KeepClear", -14.7f, 6.4f, 180, 3.4f, 0.65f); Ink("KeepClear", 14.7f, 6.4f, 180, 3.4f, 0.65f); Ink("Hatch", 0, 7.5f, 0, 3.8f, 1.9f); Ink("Arrow", -30f, 11.2f, 135, 0.9f, 2.7f); Ink("Arrow", 30f, 11.2f, 225, 0.9f, 2.7f); Ink("Hatch", -14.7f, 11.2f, 0, 3.6f, 1.8f); Ink("Hatch", 14.7f, 11.2f, 0, 3.6f, 1.8f); for (var i = 0; i < 4; i++) { Ink("LineYellow", -13.5f + i * 9f, 19.85f, 0, 8.9f, 0.12f); }
            foreach (var (x, z, yaw, l) in new[] { (-17f, 6.4f, 4f, 8f), (-4f, 6.7f, -3f, 8f), (12f, 6.2f, 6f, 9f), (-30f, 13f, 62f, 9f), (31f, 15f, 118f, 9f), (-9f, -19.4f, 12f, 8f), (18f, -19.6f, -7f, 9f), (0f, -9f, 80f, 7f), (-22f, 17f, 2f, 7f), (22f, 17f, -3f, 7f) }) Ink("Tyres", x, z, yaw, l, 3.4f);
            foreach (var (x, z, s) in new[] { (-7.4f, -20.4f, 2.2f), (6.4f, -6.9f, 2.6f), (-16.2f, 5.0f, 2.4f), (15.4f, 7.0f, 1.8f), (-31f, 6.0f, 3f), (33.8f, 10.9f, 2.4f), (-3f, 0.6f, 1.7f), (-23f, -10f, 1.8f), (23.4f, -8f, 2.2f), (-17.8f, 19.8f, 1.6f), (-11f, 11.2f, 2f), (17f, 22.8f, 1.7f), (20f, -22.4f, 2.6f), (-28.3f, 23.4f, 1.6f), (1.6f, 19.9f, 1.4f) }) Ink(R(0, 1) < 0.5f ? "Oil1" : "Oil2", x, z, R(0, 360), s, s * R(0.7f, 1f)); foreach (var (x, z, s) in new[] { (-18f, -22f, 3.4f), (4f, -23.4f, 3f), (-9.5f, -5.8f, 3.2f), (24f, -22f, 3f), (30f, -2f, 3.6f), (-33f, 1f, 3.4f), (10f, 5.6f, 3f) }) Ink("Cracks", x, z, R(0, 360), s, s);
            // dirt gathers where walls and boxes meet the ground (strips lie with their dark edge at the wall)
            foreach (var (x, z, yaw, l) in new[] { (-18.6f, 8.72f, 180f, 3.4f), (-11.2f, 8.72f, 180f, 3f), (-4.2f, 8.72f, 180f, 4.4f), (4.2f, 8.72f, 180f, 4.4f), (11.2f, 8.72f, 180f, 3f), (18.6f, 8.72f, 180f, 3.4f), (-20.6f, 12f, 270f, 5f), (-20.6f, 22.2f, 270f, 5.4f), (20.6f, 12f, 90f, 5f), (20.6f, 22.2f, 90f, 5.4f), (-29f, 24.95f, 180f, 8f), (-34f, 24.95f, 180f, 7f), (29f, 24.95f, 180f, 8f), (34f, 24.95f, 180f, 7f), (-37.5f, 14f, 90f, 9f), (-37.5f, 4f, 90f, 9f), (-37.5f, -8f, 90f, 9f), (-37.5f, -18f, 90f, 9f), (37.5f, 14f, 270f, 9f), (37.5f, 4f, 270f, 9f), (37.5f, -8f, 270f, 9f), (37.5f, -18f, 270f, 9f), (-15f, 24.7f, 180f, 9f), (-5f, 24.7f, 180f, 9f), (5f, 24.7f, 180f, 9f), (15f, 24.7f, 180f, 9f) }) Ink("GroundEdge", x, z, yaw, l, 0.8f);
            foreach (var c in DrydockLayout.Containers.Where(c => c.Level == 0)) foreach (var s in new[] { -1, 1 }) { var q = Yaw(c.Yaw); var p = V(c.X, 0, c.Z) + q * V(0, 0, s * (ContainerW / 2 + 0.22f)); Ink("GroundEdge", p.x, p.z, c.Yaw + (s > 0 ? 0 : 180), c.Length * 0.96f, 0.55f); }
            // walls
            for (var i = 0; i < 11; i++) { var x = -18.8f + i * 3.75f; if (Mathf.Abs(x) < 2.2f || Mathf.Abs(Mathf.Abs(x) - 14.7f) < 2f || Mathf.Abs(Mathf.Abs(x) - 8.3f) < 1.8f) continue; Hang("WallFoot", V(x, 0.45f, ShedS - 0.2f), N, 3.6f, 0.9f); }
            foreach (var (x, y) in new[] { (-18.4f, 3.0f), (-11.7f, 2.9f), (-5.4f, 2.8f), (5.5f, 2.9f), (11.7f, 3.0f), (18.5f, 2.9f) }) Hang("RunsDark", V(x, y - 0.2f, ShedS - 0.2f), N, 2.4f, 2.0f); foreach (var (x, i) in new[] { (-20.0f, 1), (-12.4f, 2), (-6.4f, 3), (6.4f, 1), (12.4f, 3), (20.0f, 2) }) Hang("RustRun" + i, V(x, 2.6f, ShedS - 0.2f), N, 0.6f, 2.4f);
            for (var i = 0; i < 8; i++) { Hang("WallFoot", V(-37.72f, 0.5f, -22f + i * 6.2f), W, 6f, 1f); Hang("WallFoot", V(37.72f, 0.5f, -22f + i * 6.2f), E, 6f, 1f); if (i % 2 == 0) { Hang("RunsDark", V(-37.72f, 1.6f, -20f + i * 6.2f), W, 3f, 1.6f); Hang("RunsDark", V(37.72f, 1.6f, -20f + i * 6.2f), E, 3f, 1.6f); } } foreach (var s in new[] { -1, 1 }) for (var i = 0; i < 4; i++) { Hang("WallFoot", V(s * (24f + i * 3.6f), 0.5f, North - 0.02f), N, 3.4f, 1.1f); Hang("RunsDark", V(s * (24f + i * 3.6f), 4.0f, North - 0.02f), N, 2.8f, 2.2f); }
            // lettering
            Hang("Shed12", V(-10.72f, 2.55f, ShedS - 0.2f), N, 1.5f, 0.42f); Hang("Shed12", V(-20.36f, 5.2f, 22.4f), E, 5f, 1.3f); Hang("Shed12", V(20.36f, 5.2f, 22.4f), W, 5f, 1.3f); Hang("Bay1", V(-17.0f, 2.6f, ShedS - 0.2f), N, 0.45f, 0.95f); Hang("Bay2", V(-2.35f, 2.35f, ShedS - 0.2f), N, 0.55f, 0.95f); Hang("Bay3", V(17.0f, 2.6f, ShedS - 0.2f), N, 0.55f, 0.95f);
            Hang("CraneName", V(-2.4f, 9.0f, -5.7f), E, 3.0f, 0.42f); Hang("CraneName", V(2.4f, 9.0f, -5.7f), W, 3.0f, 0.42f); foreach (var x in new[] { -2.0f, 2.0f }) Hang("CraneSwl", V(x, 7.42f, RailS - 0.4f), N, 1.9f, 0.46f); foreach (var x in new[] { -2.0f, 2.0f }) Hang("CraneSwl", V(x, 7.42f, RailN + 0.4f), S, 1.9f, 0.46f);
            Hang("ShipName", V(14.2f, 3.6f, -28.6f), S, 6.8f, 0.80f, 7f); Hang("ShipPort", V(14.2f, 2.75f, -28.6f), S, 2.6f, 0.42f, 7f); Hang("Draught", V(10.6f, -0.7f, -29.6f), S, 0.9f, 2.6f, 7f); foreach (var x in new[] { 17f, 23.5f, 29f, 34f }) Hang("RustRun" + (1 + (int)x % 3), V(x, 1.6f, -27.6f), S, 1.0f, 3.2f, 0.6f); Hang("RustRun3", V(8.7f, 0.9f, -29.6f), S, 1.6f, 3.4f, 6f);
            Sign("SignLoads", V(-3.6f, 1.75f, RailS - 0.36f), S, 0.56f, 0.40f); Sign("SignLoads", V(3.6f, 1.75f, RailN + 0.36f), N, 0.56f, 0.40f); Sign("SignForklift", V(-12.15f, 1.9f, ShedS - 0.19f), S, 0.8f, 0.575f); Sign("SignForklift", V(12.0f, 1.95f, ShedS - 0.19f), S, 0.8f, 0.575f); Sign("SignPpe", V(-19.2f, 1.75f, ShedS - 0.19f), S, 0.95f, 1.04f); Sign("SignSpeed", V(-37.72f, 1.75f, 10.4f), E, 0.7f, 0.7f); Sign("SignSpeed", V(37.72f, 1.75f, 10.4f), W, 0.7f, 0.7f); Sign("SignQuay", V(-25.38f, 1.7f, -18.3f), E, 1.1f, 0.65f); Sign("SignGate", V(-29.4f, 3.4f, North - 0.27f), S, 5.2f, 1.3f); Sign("SignGate", V(29.4f, 3.4f, North - 0.27f), S, 5.2f, 1.3f); Sign("SignOffice", V(-11.6f, 2.15f, 12.90f), S, 1.1f, 0.38f); Sign("Paper", V(-1.7f, MezzY + 1.55f, 12.84f), S, 0.36f, 0.5f); Sign("Paper", V(-2.1f, MezzY + 1.5f, 12.84f), S, 0.30f, 0.42f);
        }
        /// <summary>A plate with a printed face, looking along 'face'.</summary>
        static void Sign(string n, Vector3 at, Vector3 face, float w, float h) { k.Box("SignPlate", at, V(w, h, 0.012f), white, 0.002f, Quaternion.LookRotation(face), false); Hang(n, at + face * 0.02f, -face, w, h, 0.08f); }
    }
}
