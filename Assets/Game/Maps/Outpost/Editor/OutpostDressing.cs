using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Hardscope.EditorTools.OutpostGround;
using Random = System.Random;

namespace Hardscope.EditorTools
{
    /// <summary>Everything that only makes the place look lived in. Nothing here changes how the map plays.</summary>
    public static partial class BuildOutpost
    {
        static void Dressing() { Physics.SyncTransforms(); Trench(); Nets(); Tracks(); Signs(); Stains(); Clutter(); Cables(); Scatter(); Smoke(); }

        /// <summary>Points every 'step' metres along a path, with the direction there.</summary>
        static IEnumerable<(Vector2 p, Vector2 d)> Walk(IReadOnlyList<Vector2> path, float step, float start = 0)
        {
            var left = start; for (var i = 0; i < path.Count - 1; i++) { var a = path[i]; var d = path[i + 1] - a; var l = d.magnitude; d /= l; var t = left; while (t < l) { yield return (a + d * t, d); t += step; } left = t - l; }
        }

        static void Trench()
        {
            Group("Trench"); var path = OutpostGround.Trench.Select(v => new Vector2(v.x, v.z)).ToArray(); var r = new Random(8);
            foreach (var (p, d) in Walk(path, 2.03f, 2.2f))
                foreach (var s in new[] { -1, 1 })
                {
                    var n = new Vector2(-d.y, d.x) * s; var q = p + n * (TrenchHalf + 0.02f); var steps = s > 0 && Mathf.Abs(p.x - 15f) < 1.9f && p.y < -28; var depth = Bank(q.x, q.y) - Height(p.x, p.y); if (steps || depth < 0.95f || r.NextDouble() < 0.16) continue;
                    var y = Height(p.x, p.y) - Mathf.Max(0, 1.75f - depth) - 0.12f + (float)r.NextDouble() * 0.12f; Model("Revetment_" + "ABC"[r.Next(3)], new Vector3(q.x, y, q.y), Quaternion.LookRotation(new Vector3(-n.x, 0, -n.y)) * Quaternion.Euler((float)r.NextDouble() * 5 - 7f, (float)r.NextDouble() * 6 - 3, (float)r.NextDouble() * 3 - 1.5f));
                }
            foreach (var (p, d) in Walk(path, 2.42f, 5.5f)) { if (r.NextDouble() < 0.35) continue; var y = Height(p.x, p.y); if (y > -1.2f) continue; Model("Duckboard", new Vector3(p.x, y - 0.02f, p.y), Quaternion.LookRotation(new Vector3(d.x, 0, d.y)) * Quaternion.Euler(0, 90 + (float)r.NextDouble() * 8 - 4, (float)r.NextDouble() * 3 - 1.5f)); }
            // Low sandbag walls along the edge, their whole foot on the bank (the wall of the cut starts 1.5 m from its middle).
            foreach (var (x, z, yaw) in new[] { (6.2f, -27.78f, 2f), (12.4f, -27.8f, -3f), (21.4f, -27.76f, 2f), (26.98f, -23.3f, 106f), (27.4f, -13.6f, 91f) }) { var (p, q) = Lie(x, z, yaw, 2.2f, 0.66f, 0.04f); k.Prop("Bags_Low2", p, q); Solid(p + q * new Vector3(0, 0.35f, 0), new Vector3(2.2f, 0.7f, 0.62f), SurfaceType.Sand, q); }
            // The sunless bank under the outer wall gets nothing but half a sky; what the bright side throws over is given back here (baked).
            void Fill(float x, float z) => k.Lamp("Fill", new Vector3(x, Bank(x, z) + 1.6f, z), new Color(1f, 0.97f, 0.92f), 0.65f, 5f); for (var x = 2f; x < 30; x += 1.8f) Fill(x, -31); for (var z = -28f; z < -9; z += 1.8f) Fill(31, z); // as high as they are apart: one even light, no pools
        }

        static void Nets()
        {
            Group("Nets"); void Net(string n, Vector3 p, float yaw) => Model(n, p, yaw, null, 0.2f);
            Net("CamoNet_A", At(-17.3f, -4.7f), 90); Net("CamoNet_B", At(5.2f, 17.4f), 80); Net("CamoNet_B", new Vector3(-22.9f, RoofY, 13.4f), 0); Net("CamoNet_A", At(0.6f, -20.9f, 0.2f), 20); Net("CamoNet_B", At(26.6f, -22.6f), 95); Net("CamoNet_B", At(-14.6f, 28.8f), 5);
        }

        static void Tracks()
        {
            Group("Tracks"); var r = new Random(3); foreach (var road in Roads) foreach (var (p, d) in Walk(road, 4.1f, 1)) { if (p.y < -34 || r.NextDouble() < 0.12) continue; var side = (float)r.NextDouble() * 0.7f - 0.35f; OnGround("D_Tracks", p.x - d.y * side, p.y + d.x * side, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg + (float)r.NextDouble() * 6 - 3, 2.25f, 5.6f, 0.55f + (float)r.NextDouble() * 0.3f); }
            foreach (var (x, z, yaw, l) in new[] { (17f, 13f, 70f, 6f), (23f, -4.4f, 80f, 7f), (-20f, -14.6f, 110f, 6f), (-24f, 22.6f, 95f, 8f), (-16f, 24.6f, 85f, 8f), (9.4f, -12.8f, 95f, 6f), (13.2f, 3f, 10f, 7f) }) OnGround("D_Tracks", x, z, yaw, 2.25f, l, 0.6f);
        }

        static void Signs()
        {
            Group("Signs"); void Post(string sign, float x, float z, float yaw) { var q = Yaw(yaw); var p = At(x, z, -0.1f); Model("SignPost", p, q); Board(sign, p + q * new Vector3(0, 1.62f, 0.065f), q, 1.96f, 0.86f); Solid(p + Vector3.up * 1.3f, new Vector3(1.9f, 1.6f, 0.08f), SurfaceType.Wood, q); }
            Post("S_Name", -13.6f, -29.6f, 40); Post("S_Hospital", 6f, -13.8f, 330); Post("S_Motor", 13.2f, 1.4f, 262); Post("S_Stop", -5.2f, -22.4f, 190);
            Board("S_Mess", At(15.9f, -6.95f, 1.5f), Yaw(270), 1.1f, 0.55f); OnWall("S_Ops", new Vector3(-12.98f, 2.35f, 14f), Vector3.left, 1.3f, 0.65f, 0.85f); OnWall("S_Shelter", new Vector3(-21.4f, 2.6f, 8.48f), Vector3.forward, 1.5f, 0.75f, 0.8f); OnWall("S_NoEntry", new Vector3(-12.98f, 2.5f, 15.4f), Vector3.left, 0.9f, 0.45f, 0.9f); OnWall("S_Comms", new Vector3(-24.2f, 2.95f, 15.42f), Vector3.back, 1f, 0.5f, 0.8f); OnWall("S_Ops", new Vector3(-15.5f, 2.98f, 15.42f), Vector3.back, 0.8f, 0.4f, 0.8f);
            OnWall("S_T1", At(2.6f, 13.44f, 2.5f), Vector3.forward, 1.2f, 0.6f, 0.8f); OnWall("S_T2", At(5.64f, 13.44f, 2.4f), Vector3.forward, 1.4f, 0.7f, 0.8f); Stencil("S_Workshop", "ContainerOpen_Tan", At(24.8f, 8.76f, 1.9f), Vector3.forward, 2.2f, 1.1f, 0.8f); OnWall("S_Water", At(-16f, -4.2f, 1.1f), Vector3.left, 1.4f, 0.7f, 0.8f); OnWall("S_Diesel", At(25.2f, -4.5f, 1.1f), Vector3.right, 1.4f, 0.7f, 0.8f); Stencil("S_Shelter", "ContainerOpen_Green", At(0.2f, -13.66f, 1.7f), Vector3.back, 1.6f, 0.8f, 0.7f);
        }

        static void Stains()
        {
            Group("Stains"); const float fl = 0.18f; var r = new Random(6);
            OnGround("D_Scorch", 0.6f, -0.6f, 20, 11, 11, 0.85f); OnGround("D_Scorch", 4.4f, -3.4f, 130, 7, 7, 0.8f); OnGround("D_Debris", 3.2f, -2.2f, 0, 8, 8); OnGround("D_Debris", -3f, -1.6f, 90, 6, 6); OnGround("D_Debris", 7.2f, -2.8f, 200, 6, 6); OnGround("D_Oil", -1.8f, 0.2f, 0, 3.4f, 4.6f, 0.8f); OnGround("D_Scorch", -28.6f, 27.4f, 0, 5, 5, 0.9f);
            foreach (var (x, z, s, a) in new[] { (18.6f, 4.4f, 2.2f, 1f), (17.2f, 5.6f, 1.1f, 0.9f), (22f, 3f, 1.8f, 0.8f), (26.4f, 5.6f, 2f, 0.9f), (20.6f, 6.6f, 1.4f, 0.9f), (16f, 1.6f, 1.5f, 0.6f) }) OnGround("D_Oil", x, z, x * 77, s, s * 1.2f, a, fl); OnGround("D_Tracks", 20f, 2.6f, 92, 2.25f, 8, 0.6f, fl); foreach (var x in new[] { 15.4f, 19f, 23.6f, 27.8f }) { OnGround("D_SandDrift", x, 0.3f, x * 50, 3.4f, 2.4f, 0.9f, fl); OnGround("D_Cracks", x + 1.4f, 5.2f - x % 3, x * 90, 2, 2, 0.8f, fl); }
            foreach (var (x, z) in new[] { (28.4f, -2.4f), (4.6f, 16.6f), (7f, 19.4f), (-10.6f, -14.6f), (14.8f, -4f), (-3.4f, 27.4f), (26.2f, -17f) }) OnGround("D_Oil", x, z, x * 31, 2f, 2.4f, 0.65f);
            // Bunker: rain and rust down the walls, sand blown against the foot, cracks, drifts in the doorways.
            void Wall(Vector3 a, Vector3 b, Vector3 into, float top, float foot) { var l = Vector3.Distance(a, b); var d = (b - a) / l; for (var t = 0.9f; t < l; t += 1.7f + (float)r.NextDouble()) { var p = a + d * t; if (r.NextDouble() < 0.8) OnWall(r.NextDouble() < 0.7 ? "D_Grime" : "D_Rust", new Vector3(p.x, top - 0.75f, p.z), into, 1.5f + (float)r.NextDouble() * 0.8f, 1.3f + (float)r.NextDouble() * 0.5f, 0.35f + (float)r.NextDouble() * 0.4f); OnWall("D_WallDirt", new Vector3(p.x, foot + 0.32f, p.z), into, 2.6f, 0.95f, 0.85f); if (r.NextDouble() < 0.22) OnWall("D_Cracks", new Vector3(p.x, foot + 1.6f, p.z), into, 1.4f, 1.4f, 0.8f, (float)r.NextDouble() * 360); } }
            Wall(new(-13, 0, 8.5f), new(-27, 0, 8.5f), Vector3.forward, 3.55f, 0.62f); Wall(new(-13, 0, 18.5f), new(-13, 0, 8.5f), Vector3.left, 3.55f, 0.6f); Wall(new(-27, 0, 18.5f), new(-13, 0, 18.5f), Vector3.back, 3.55f, 0.6f); Wall(new(-27, 0, 8.5f), new(-27, 0, 18.5f), Vector3.right, 3.55f, 0.6f);
            foreach (var (x, z, w, l) in new[] { (-23.6f, 9.6f, 2.4f, 2.6f), (-14.2f, 16.7f, 2.6f, 2.2f), (-25.8f, 16.7f, 2.6f, 2.2f), (-17f, 9.4f, 3.4f, 1.2f), (-19f, 16.8f, 3f, 2f) }) OnGround("D_SandDrift", x, z, 0, w, l, 0.95f, BunkerFloor); OnGround("D_Stain", -23f, 12.6f, 40, 2.4f, 2.4f, 0.7f, BunkerFloor); OnGround("D_Stain", -16.4f, 11f, 130, 2.8f, 2.4f, 0.6f, BunkerFloor);
            foreach (var (x, z) in new[] { (-25f, 9.8f), (-19f, 17.6f), (-14.4f, 13.6f), (-26f, 16f), (-22.4f, 16.4f) }) OnGround("D_SandDrift", x, z, x * 40, 3.2f, 2.6f, 1, RoofY); foreach (var (x, z) in new[] { (-19.4f, 11f), (-16f, 16f), (-23.6f, 15f) }) OnGround("D_Stain", x, z, x * 20, 3.4f, 2.6f, 0.7f, RoofY); OnGround("D_Cracks", -17.6f, 13f, 30, 2.6f, 2.6f, 0.8f, RoofY);
            for (var i = 0; i < 4; i++) { OnWall("D_Grime", At(2.6f + i * 1.52f, 13.44f, 2.7f), Vector3.forward, 1.4f, 1.5f, 0.5f); OnWall("D_WallDirt", At(2.6f + i * 1.52f, 13.42f, 0.5f), Vector3.forward, 1.7f, 0.8f, 0.8f); OnWall("D_Grime", At(8.24f, 14.4f + i * 1.52f, 2.7f), Vector3.right, 1.4f, 1.5f, 0.5f); }
            foreach (var (x, z) in new[] { (10.5f, -26.4f), (19.5f, -26.4f), (10.5f, -15.8f), (19.5f, -15.8f), (16.6f, -9f), (27.4f, -9f) }) OnGround("D_SandDrift", x, z, x * 9, 3f, 2.4f, 0.8f);
        }

        static void Clutter()
        {
            Group("Clutter"); void P(string n, float x, float z, float yaw, float lift = 0, float s = 1) => k.Prop(n, At(x, z, lift - 0.02f), Lean(x, z, yaw, lift > 0 ? 0 : 1), s); void On(string n, float x, float z, float yaw, float up) { var q = Lean(x, z, yaw); k.Prop(n, At(x, z, -0.03f) + q * Vector3.up * up, q); } // on something that leans with the ground
            void Pal(float x, float z, float yaw, int n = 1) { for (var i = 0; i < n; i++) Model(i % 2 == 0 ? "Pallet_A" : "Pallet_B", At(x, z, i * 0.143f), yaw + i * 3); Solid(At(x, z, n * 0.07f), new Vector3(1.2f, n * 0.143f, 0.8f), SurfaceType.Wood, Yaw(yaw)); }
            // Gate and mortar pit.
            Pal(-1.4f, -23.4f, 20, 2); P("CrateShells", -1.5f, -23.4f, 25, 0.29f); P("CrateShells", 2.4f, -22.2f, 70); On("CrateShells", 2.3f, -22.3f, 62, 0.4f); P("CrateMunition", -1f, -19.6f, 40); P("CaseMissile", 3.2f, -18.6f, 96); P("Bags_Pile", 3.6f, -23.4f, 60); P("Bags_Three", -12.8f, -24.4f, 10); P("Spade", -2.2f, -22.6f, 40, 0.05f); P("TyreOld", -12.4f, -28.6f, 30, 0.02f); P("BarrelRust", -13.4f, -31f, 0); P("BarrelRust", -5.6f, -30.6f, 50); P("Jerrycan", -5f, -25.2f, 20); P("CratePlastic", -1.9f, -25.2f, 10);
            // West side.
            P("CrateMilitary", -30.4f, -13.8f, 85); On("CrateMilitary2", -30.5f, -13.7f, 80, 0.3f); P("CrateAmmoOld", -21.8f, -12.4f, 12); P("Bags_Pile", -25f, -3.4f, 0); P("Jerrycan", -20.6f, -2.6f, 0); P("JerrycanGreen", -20.3f, -2.4f, 60); P("Jerrycan", -20.7f, -2.1f, 100); Pal(-20.8f, -7f, 85, 4); P("BarrelBlue", -18.6f, -2f, 0); P("Bags_Three", -29.6f, 5.6f, 30); Pal(-31f, 11.6f, 90, 6); P("CrateWood1", -31f, 11.6f, 90, 0.87f); P("ScrapPile", -26.8f, 30.9f, 0); P("BarrelRust", -28.2f, 27.6f, 0); P("BarrelRust", -29.4f, 26.8f, 70); P("BarrelRust", -28.8f, 28.4f, 140); P("BranchDryA", -28.2f, 26.4f, 30);
            // North road and generator yard.
            P("UtilityBox1", 7.6f, 16f, 270); P("PowerBox", 7.95f, 17.6f, 270, 1.2f); P("Barrel3", 2.2f, 15.2f, 0); P("BarrelRust", 2.9f, 14.7f, 60); P("Jerrycan", 5.8f, 18.2f, 10); P("Compressor", 3.2f, 18.2f, 120); P("CrateMilitary", -13.2f, 28.6f, 5); P("CrateMilitary", -15.6f, 29.2f, 88); On("CrateMilitary2", -15.6f, 29.2f, 84, 0.3f); On("RadioSet", -13.2f, 28.6f, 180, 0.27f); P("DeskMetal", -14.4f, 27.8f, 180); P("TyreOld", -6.8f, 29.4f, 0, 0.02f); P("Bags_Pile", -17.6f, 21.2f, 100); P("CaseMissile", 11.2f, 30.6f, 4); P("CaseMissile", 11.2f, 30f, 8); On("CaseMissile", 11.1f, 30.3f, 3, 0.58f); P("CrateMunition", 12.4f, 29.4f, 40); P("LightTower", 16.2f, 30.4f, 160); P("GeneratorTrailer", 21f, 31f, 90);
            // Motor pool, tents, east alley.
            P("VanRusty", 30.2f, 23.6f, 88); P("BarrelRust", 30.8f, 13.2f, 0); P("Barrel3", 30.1f, 13.6f, 50); Pal(14.8f, 10.6f, 10, 3); P("ScrapPile", 14.6f, 12f, 200); P("Sledgehammer", 16.8f, 5.6f, 40, 0.12f); Pal(15f, -16.6f, 88, 1); P("BoxCardboard", 15f, -16.6f, 80, 0.15f); P("BoxCardboard", 14.9f, -16.2f, 110, 0.15f); P("CrateMilitary2", 15.6f, -19f, 90); P("CratePlastic", 14.3f, -22.4f, 20); P("GasBottle", 15.95f, -19.9f, 0); P("GasBottle", 16f, -20.4f, 90); P("AirconUnit", 24.2f, -21.6f, 90); P("AirconUnit", 6.6f, -19.8f, 270); P("CrateWood2", 25.4f, -21.4f, 30); P("CrateMunition", 27.2f, -21.6f, 95); On("CrateMunition", 27.2f, -21.6f, 90, 0.4f); P("BarrelBlue", 24.4f, -14f, 0); P("WaterTote", 24.6f, -19.4f, 3); P("ShrubLeafA", 5.6f, -26f, 0); { var (p, q) = Lie(30.75f, -5f, 0, 1.4f, 1.4f, 0.06f); k.Prop("QuiverTrunk", p, q); }
            // Both spawn yards: a net with stores under it, vehicles, spare T-walls stood along the perimeter.
            Pickup(-27.2f, -22.4f, 65); Pickup(22.4f, 27.2f, 205); Model("CamoNet_A", At(-29f, -27.4f), 90, null, 0.2f); Model("CamoNet_A", At(27.4f, 29f), 0, null, 0.2f);
            foreach (var m in new[] { false, true }) { void Q(string n, float x, float z, float yaw, float lift = 0) { if (m) (x, z, yaw) = (-z, -x, 270 - yaw); if (lift > 0.1f) On(n, x, z, yaw, lift); else P(n, x, z, yaw, lift); } Q("CrateMunition", -31.2f, -27.2f, 0); Q("CrateMunition", -31.2f, -27.2f, 5, 0.4f); Q("CrateMilitary", -31f, -25.4f, 88); Q("CrateAmmoOld", -30.9f, -25.2f, 95, 0.3f); Q("CrateShells", -31.2f, -28.6f, 92); Q("JerrycanGreen", -30.4f, -28.9f, 20); Q("JerrycanGreen", -30.1f, -28.8f, 70); Q("FoldingChairs", -27.4f, -31f, 170); Q("BoxCardboard", -30.8f, -23.9f, 30); Q("Bags_Pile", -22.8f, -31.1f, 40); Q("BarrelRust", -16.2f, -31.2f, 0); Q("Barrel3", -16.9f, -31f, 80); Q("TyreOld", -23.4f, -18.6f, 0, 0.02f); Q("CaseMissile", -19.6f, -19.2f, 92); }
            Pal(-24.6f, -31f, 5, 5); Pal(31f, 24.8f, 85, 4); foreach (var x in new[] { -21.4f, -19.9f, -18.4f }) TWall(x, -31.35f, 0); foreach (var z in new[] { 18.4f, 19.9f, 21.4f }) TWall(31.35f, z, 90);
            foreach (var (n, x, z, yaw, s) in new[] { ("Boulder02", -27.4f, 22f, 30f, 0.8f), ("Boulder05", -28.8f, 22.8f, 100f, 1f), ("Boulder06", 13.6f, 17.6f, 40f, 0.9f), ("Boulder05", 12.6f, 18.4f, 200f, 0.9f), ("Boulder03", -30.6f, 30.6f, 60f, 0.6f), ("Boulder05", 30.4f, -31f, 10f, 1.2f), ("Boulder06", -30.8f, -31f, 90f, 1f) }) k.Prop(n, At(x, z, -0.18f * s), yaw, s);
        }

        static void Cables()
        {
            Group("Cables"); var rubber = _mat["Rubber"]; var r = new Random(2);
            void Lay(float radius, params (float x, float z)[] pts) { var l = new List<Vector3>(); for (var i = 0; i < pts.Length - 1; i++) { var a = new Vector2(pts[i].x, pts[i].z); var b = new Vector2(pts[i + 1].x, pts[i + 1].z); var n = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(a, b) / 0.22f)); var s = new Vector2(-(b - a).y, (b - a).x).normalized; for (var j = 0; j < n; j++) { var t = j / (float)n; var p = Vector2.Lerp(a, b, t) + s * ((Mathf.PerlinNoise(l.Count * 0.12f, i * 5.1f + pts.Length) - 0.5f) * 0.9f); l.Add(At(p.x, p.y, radius * 0.9f)); } } l.Add(At(pts[^1].x, pts[^1].z, radius)); k.Pipes("Cable", radius, rubber, false, 6, l.ToArray()).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            Lay(0.022f, (7.4f, 16f), (6.4f, 12.9f), (3f, 12.4f), (-4f, 13.6f), (-12.4f, 15.2f), (-12.7f, 14.6f)); Lay(0.018f, (7.2f, 16.4f), (6f, 12.6f), (9.4f, 6f), (12.6f, -5.2f), (14.6f, -13.6f), (14.4f, -20f)); Lay(0.016f, (3.6f, 17f), (2.6f, 19.6f), (4f, 22.6f), (6.4f, 26f)); Lay(0.018f, (-12.4f, 18f), (-11.2f, 22f), (-10.6f, 29.6f)); Lay(0.016f, (14.8f, -18f), (13.6f, -18.2f), (13.2f, -18f)); Lay(0.02f, (27f, 9.2f), (28.8f, 8.6f), (29.2f, 2f), (28.8f, -0.4f));
            // Poles with a sagging line from the generators to the bunker, tents and gate.
            var poles = new (float x, float z, float yaw)[] { (9.6f, 21.4f, 30), (-5.6f, 19.2f, 80), (-12.2f, 6.8f, 20), (-13f, -11.6f, 10), (-13.2f, -30.6f, 0) }; var east = new (float x, float z, float yaw)[] { (9.6f, 21.4f, 30), (12.4f, -1f, 5), (15.7f, -12.7f, 40), (24.6f, -28f, 60) };
            foreach (var line in new[] { poles, east }) for (var i = 0; i < line.Length; i++)
                {
                    var (x, z, yaw) = line[i]; if (line == poles || i > 0) { Model("PoleWood", At(x, z), Yaw(yaw) * Quaternion.Euler((float)r.NextDouble() * 3 - 1.5f, 0, (float)r.NextDouble() * 3 - 1.5f)); Solid(At(x, z, 3.5f), new Vector3(0.24f, 7.4f, 0.24f), SurfaceType.Wood); }
                    if (i == line.Length - 1) continue; var (x2, z2, yaw2) = line[i + 1]; foreach (var o in new[] { -0.75f, -0.35f, 0.75f }) { var a = At(x, z, 7.02f) + Yaw(yaw) * new Vector3(o, 0, 0.13f); var b = At(x2, z2, 7.02f) + Yaw(yaw2) * new Vector3(o, 0, 0.13f); var sag = Vector3.Distance(a, b) * 0.035f; k.Pipes("Wire", 0.009f, rubber, false, 4, Enumerable.Range(0, 13).Select(j => { var t = j / 12f; return Vector3.Lerp(a, b, t) + Vector3.down * sag * 4 * t * (1 - t); }).ToArray()).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                }
        }

        /// <summary>Stones, scrub and drift on open ground: thick along walls and behind cover, thin where people and trucks pass.</summary>
        static void Scatter()
        {
            Group("Scatter"); Physics.SyncTransforms(); var r = new Random(21); float R(float a, float b) => Mathf.Lerp(a, b, (float)r.NextDouble());
            void Sow(string[] names, int n, float min, float max, float clear, float roads, float edge)
            {
                for (int i = 0, done = 0; i < n * 30 && done < n; i++)
                {
                    float x = R(-31.4f, 31.4f), z = R(-31.4f, 31.4f); if (RoadClear(x, z) < roads || TrenchClear(x, z) < 1.6f) continue; var p = At(x, z); var near = Physics.CheckSphere(p + Vector3.up * 1.1f, 1.5f, 1, QueryTriggerInteraction.Ignore) || 32 - Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < 2; if (!near && r.NextDouble() < edge) continue;
                    if (Physics.CheckSphere(p + Vector3.up * (clear + 0.12f), clear, 1, QueryTriggerInteraction.Ignore) || InPad(x, z) || Physics.Raycast(p + Vector3.up * 0.3f, Vector3.up, 7f, 1)) continue; var name = names[r.Next(names.Length)]; var yaw = R(0, 360); var size = R(min, max); done++; if ((name.StartsWith("Branch") || name.StartsWith("Stones")) && TrenchClear(x, z) < 2.5f) continue; // it would reach out over the cut
                    var (p1, q1) = name.StartsWith("Stones") ? Lie(x, z, yaw, 0.9f * size, 0.9f * size, 0.01f) : (At(x, z, -0.015f), Lean(x, z, yaw)); k.Prop(name, p1, q1, size, false);
                }
            }
            Sow(new[] { "StonesA", "StonesB" }, 150, 0.8f, 1.5f, 0.25f, 0.6f, 0.45f); Sow(new[] { "RocksA", "RocksB", "RocksC" }, 80, 0.5f, 1.1f, 0.35f, 2f, 0.7f); Sow(new[] { "ShrubDryA", "ShrubDryB", "ShrubDryC", "ShrubDryD" }, 95, 0.8f, 1.5f, 0.3f, 2.2f, 0.75f); Sow(new[] { "ShrubLeafA", "ShrubLeafB" }, 14, 0.5f, 0.8f, 0.4f, 2.6f, 0.9f); Sow(new[] { "BranchDryA", "BranchDryB" }, 24, 0.7f, 1.2f, 0.3f, 1.5f, 0.6f); Sow(new[] { "Bags_One", "Bags_Three" }, 12, 0.95f, 1.05f, 0.5f, 2.2f, 0.9f);
            for (var i = 0; i < 60; i++) { float x = R(-31, 31), z = R(-31, 31); if (TrenchClear(x, z) < 2) continue; OnGround(r.NextDouble() < 0.5 ? "D_SandDrift" : "D_Stain", x, z, R(0, 360), R(3, 7), R(3, 7), R(0.3f, 0.7f)); }
            for (var i = 0; i < 26; i++) { float x = R(-30, 30), z = R(-30, 30); if (TrenchClear(x, z) < 2) continue; OnGround("D_Debris", x, z, R(0, 360), R(2, 4), R(2, 4), R(0.5f, 0.9f)); }
        }

        /// <summary>The column over the crash, the landmark of the map: 40 puffs, close together at the fire, carried up and away by the wind (Shaders/Smoke.shader moves them). A thin thread from the burn pit, and dust drifting over the ground.</summary>
        static void Smoke()
        {
            Group("Air"); const string puffs = Home + "/Textures/T_SmokePuffs.png"; Texture(puffs, false, false, 2048, false); var wind = new Vector2(-0.84f, 0.54f);
            void Column(string n, Vector3 foot, int puffsMax, float life, float rise, float drift, float size, float foot0, Color glow, Color low, Color high, float thick, float soft)
            {
                float up = rise * life, k1 = 0.1f * drift / rise, k2 = 0.9f * drift / (2 * life * rise * rise); var m = PropBuilder.Load(Home + "/Materials", "M_" + n, "Hardscope/Outpost/Smoke"); m.SetTexture("_BaseMap", Load<Texture2D>(puffs)); m.SetTexture("_WorldNoise", Noise); m.SetVector("_Foot", foot); m.SetVector("_Rise", new Vector4(-0.25f, soft, 0, 0)); m.SetVector("_Lean", new Vector4(wind.x * k1, wind.y * k1, wind.x * k2, wind.y * k2)); m.SetVector("_Wide", new Vector4(size * foot0 * 0.5f, size * (1 - foot0) * 0.42f / up, 0, 0)); m.SetColor("_Glow", glow); EditorUtility.SetDirty(m);
                m.SetFloat("_Life", life); m.SetFloat("_Tall", up); m.SetVector("_Size", new Vector4(size, foot0, 0, 0)); low.a = thick; m.SetColor("_Low", low); m.SetColor("_High", high); var r = new Random(n.Length); byte D() => (byte)r.Next(256);
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color32>(); var t = new List<int>(); for (var i = 0; i < puffsMax; i++) { var b = v.Count; var dice = new Color32(D(), D(), D(), D()); var tile = new Vector2(i % 2, i / 2 % 2) * 0.5f; foreach (var q in new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) }) { v.Add(new Vector3(q.x - 0.5f, q.y - 0.5f, 1 - (i + 1f) / puffsMax)); uv.Add(tile + q * 0.5f); c.Add(dice); } t.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }); }
                var top = new Vector3(wind.x, 0, wind.y) * (k1 * up + k2 * up * up) + Vector3.up * up; var mesh = new Mesh { vertices = v.ToArray(), uv = uv.ToArray(), colors32 = c.ToArray(), triangles = t.ToArray(), bounds = new Bounds(top / 2, new Vector3(Mathf.Abs(top.x) + size * 1.6f, up + size, Mathf.Abs(top.z) + size * 1.6f)) };
                var g = k.Raw(n, mesh, new[] { m }, foot); GameObjectUtility.SetStaticEditorFlags(g, 0); var rd = g.GetComponent<MeshRenderer>(); rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rd.receiveShadows = rd.allowOcclusionWhenDynamic = false; rd.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; rd.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }
            Column("WreckSmoke", At(-0.4f, 3.1f, 0.3f), 40, 15, 3.1f, 2.3f, 14f, 0.145f, new Color(0.35f, 0.11f, 0.025f), new Color(0.044f, 0.043f, 0.044f), new Color(0.44f, 0.425f, 0.41f), 0.96f, 1.1f); Column("PitSmoke", At(-28.6f, 27.4f, 0.4f), 10, 9, 1.5f, 1.6f, 3.1f, 0.16f, Color.black, new Color(0.22f, 0.21f, 0.2f), new Color(0.5f, 0.48f, 0.45f), 0.45f, 0.25f);
            void Fx(string id, Vector3 p, float yaw = 0, float scale = 1, float range = 55) { var g = new GameObject("Fx_" + id.Replace('/', '_')); g.transform.SetParent(_at, false); g.transform.SetPositionAndRotation(p, Yaw(yaw)); var f = g.AddComponent<FxAmbient>(); f.id = id; f.scale = scale; f.range = range; }
            Fx("fire/small", At(0.9f, -1.7f, 0.05f), 0, 0.9f); foreach (var (x, z, s) in new[] { (-0.35f, 2.9f, 2.1f), (0.75f, 2.25f, 1.4f), (-1.35f, 3.75f, 1.2f) }) Fx("fire/small", At(x, z, 0.02f), 0, s); // burning fuel along the far side of the wreck, where the column starts
            Fx("fire/barrel", At(27.7f, -1.5f, 0.9f), 0, 1, 40); Fx("env/sparks", new Vector3(-17.4f, 2.5f, 15.62f), 0, 0.7f, 20); foreach (var (x, z) in new[] { (-4f, 8f), (7f, -5f), (-9f, -18f), (0f, 24f), (24f, 24f), (-24f, -22f) }) Fx("env/dust", At(x, z, 1.4f), x * 20, 1.2f, 40);
        }
    }
}
