using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>What was left behind, room by room. Big things block feet and keep a 2.4 m run clear; small things have no collision.</summary>
    public static partial class BuildBlackridge
    {
        static void Dress() { Ward(); Corridor(); Dining(); UpperRooms(); Morgue(); Boilers(); TheatreDress(); Courtyard(); Outside(); }

        static void Pipework(string n, float r, Material m, params Vector3[][] runs) { k.Pipes(n, r, m, false, 10, runs); }
        static Vector3 V(float x, float y, float z) => new(x, y, z);

        static void Ward()
        {
            k.Group("Ward_Props"); P("BedDirty", -5.95f, 0, -11.75f, 0); P("BedFrameRust", -15f, 0, -11.7f, 0); P("BedBlue", -1.62f, 0, -11.6f, 180); P("BedIron", -7.75f, 0, -4.95f, 90); P("BedFrame", -13f, 0, -4.95f, 4); P("BedBlue", -2.2f, 0, -8.6f, 96);
            Tipped("BedFrameRust", -12.1f, 0, -8.2f, new Vector3(0, 28, 88)); P("Nightstand", -4.85f, 0, -12.4f, 0); P("Nightstand", -8.75f, 0, -4.2f, 180); Tipped("Nightstand", -13.9f, 0, -10.6f, new Vector3(90, 20, 0)); P("IVStand", -6.95f, 0, -11.6f, 40); P("IVStand", -2.8f, 0, -11f, 130); P("Wheelchair", -10.7f, 0, -11.2f, 200, 1, false); P("CurtainScreen", -14.6f, 0, -8.9f, 78);
            P("Radiator", -15.5f, 0, -10.2f, 90, 1, false); P("Radiator", -1.1f, 0, -10.1f, 270, 1, false); P("Mattress", -6.3f, 0.02f, -8.4f, 64, 1, false); P("WoodCabinet", -11.95f, 0, -4.17f, 180); P("PapersA", -9.6f, 0.012f, -10.9f, 30, 1, false); P("PapersB", -4.4f, 0.012f, -7.6f, 110, 1, false); P("DebrisHeap", -14.4f, -0.05f, -7.1f, 0, 0.32f, false); P("DebrisHeap", -3.7f, -0.05f, -10.3f, 80, 0.26f, false); P("Bucket", -7.2f, 0, -9.7f, 20, 1, false); P("Crutches", -1.35f, 0, -4.15f, 200, 1, false); P("Clipboard", -4.85f, 0.63f, -12.4f, 30, 1, false);
            Pipework("Ward_Pipes", 0.028f, mTrim, new[] { V(-15.52f, 0.62f, -10.7f), V(-15.52f, 3.52f, -10.7f), V(-15.52f, 3.52f, -3.95f), V(-1.1f, 3.52f, -3.95f) }, new[] { V(-1.08f, 0.62f, -9.6f), V(-1.08f, 3.45f, -9.6f), V(-1.08f, 3.45f, -3.95f) });
        }

        static void Corridor()
        {
            k.Group("Corridor_Props"); P("Stretcher", -7.65f, 0, -3.0f, 3); P("WoodBench", -2.75f, 0, -3.3f, 0); P("FilingCabinet", -1.35f, 0, -3.2f, 270); P("FilingCabinet", -1.36f, 0, -0.75f, 262); Tipped("Wheelchair", -8.6f, 0, -1.0f, new Vector3(0, 60, 82), 1, false); P("Radiator", -10.2f, 0, -0.5f, 180, 1, false); P("Radiator", -4.6f, 0, -0.5f, 180, 1, false); P("RadiatorCloth", -12.62f, 0, 5.2f, 270, 1, false);
            P("PapersA", -5.9f, 0.012f, -1.5f, 0, 1, false); P("PapersB", -9.8f, 0.012f, -2f, 60, 1, false); P("PapersA", -13.8f, 0.012f, 2.6f, 200, 1, false); P("BookSpill", -3.2f, 0, -2.9f, 8, 0.7f, false); P("DebrisHeap", -14.8f, -0.05f, -1.2f, 30, 0.26f, false); P("DebrisHeap", -12.9f, -0.05f, 9.2f, 130, 0.24f, false); P("DebrisHeap", -6.4f, -0.05f, -0.8f, 200, 0.2f, false); P("Stretcher", -12.95f, 0, 7f, 92); P("IVStand", -12.9f, 0, 3.4f, 0); P("WallClock", -3.4f, 2.7f, -3.58f, 0, 1.1f, false); P("Bucket", -11.9f, 0, -0.9f, 0, 1, false); P("ElecBox", -15.58f, 1.2f, 2.5f, 90, 1, false);
            Pipework("Corridor_Pipes", 0.05f, mRust, new[] { V(-15.4f, 3.42f, -0.62f), V(-1.1f, 3.42f, -0.62f) }, new[] { V(-12.62f, 3.42f, -0.62f), V(-12.62f, 3.42f, 10.1f) }); Pipework("Corridor_Conduit", 0.016f, mIron, new[] { V(-1.1f, 3.3f, -3.56f), V(-15.55f, 3.3f, -3.56f), V(-15.55f, 3.3f, 10.1f) }, new[] { V(-15.57f, 3.3f, 2.5f), V(-15.57f, 1.9f, 2.5f) }, new[] { V(-15.57f, 3.3f, 8.8f), V(-15.57f, 1.6f, 8.8f) });
            var r = new System.Random(3); for (var x = -14.5f; x < -1.5f; x += 2.6f) Part(mIron, x - 0.012f, x + 0.012f, 3.36f, CeilG, -0.68f, -0.56f); Flush("Pipe_Brackets", false, 0);
        }

        static void Dining()
        {
            k.Group("Dining_Props"); P("RefectoryTable", 10.6f, 0, -9.3f, 6); P("RefectoryTable", 10.2f, 0, -6.4f, -4); P("ClothTable", 12.7f, 0, -1.9f, 84); Tipped("RefectoryTable", 7.0f, 0, -1.6f, new Vector3(88, 160, 0)); P("RefectoryTable", 1.0f, 0, -8.6f, 92);
            var r = new System.Random(11); foreach (var (x, z, a) in new[] { (9.8f, -8.4f, 10f), (11.4f, -8.5f, -14f), (9.9f, -10.3f, 186f), (11.6f, -10.2f, 170f), (9.4f, -5.5f, 20f), (11f, -7.3f, 188f), (1.9f, -8.1f, 100f), (13.6f, -2.8f, 200f) }) P("WoodChair", x, 0, z, a, 0.8f, false); foreach (var (x, z) in new[] { (8.6f, -6.9f), (12.9f, -6.9f), (6.4f, -10.7f), (0.9f, -4.6f), (12.2f, -11.4f) }) Tipped("WoodChair", x, 0, z, new Vector3(Rnd(r, 80, 100), Rnd(r, 0, 360), Rnd(r, -20, 20)), 0.8f, false);
            P("Piano", 5.7f, 0, -1.12f, 176); P("WoodCabinet", -0.2f, 0, -10.9f, 90); P("LongcaseClock", -0.24f, 0, -4.3f, 90); P("DebrisHeap", 4.1f, -0.06f, -8.1f, 20, 0.72f, false); P("BrickHeap", 3.2f, -0.03f, -9.1f, 0, 0.5f, false); P("DebrisHeap", 14.3f, -0.05f, -12f, 100, 0.34f, false); P("PapersA", 8.2f, 0.012f, -3.6f, 40, 1, false); P("BookSpill", 13.9f, 0, -9.6f, 70, 0.6f, false); P("Radiator", 8.4f, 0, -0.5f, 180, 1, false); P("Radiator", 11.2f, 0, -0.5f, 180, 1, false); P("RadiatorCloth", 7.6f, 0, -12.7f, 0, 1, false).SetActive(false);
            // The ceiling that came down: splintered joists and boards round the hole and on the floor under it.
            var h = Hole; for (var i = 0; i < 9; i++) { var x = Mathf.Lerp(h.xMin + 0.2f, h.xMax - 0.2f, i / 8f); Part(mWood, V(x, Up - 0.16f, h.yMin + Rnd(r, 0.05f, 0.5f)), V(0.07f, 0.2f, Rnd(r, 0.4f, 1.3f)), Quaternion.Euler(Rnd(r, -3, 6), Rnd(r, -4, 4), 0)); Part(mWood, V(x + 0.1f, Up - 0.16f, h.yMax - Rnd(r, 0.05f, 0.4f)), V(0.07f, 0.2f, Rnd(r, 0.4f, 1.1f)), Quaternion.Euler(Rnd(r, -6, 3), Rnd(r, -4, 4), 0)); }
            for (var i = 0; i < 16; i++) { var side = i % 2 == 0; Part(mPlank, V(side ? h.xMin + Rnd(r, -0.1f, 0.35f) : h.xMax - Rnd(r, -0.1f, 0.35f), Up - 0.015f, Rnd(r, h.yMin, h.yMax)), V(Rnd(r, 0.5f, 1.1f), 0.03f, 0.15f), Quaternion.Euler(0, Rnd(r, -9, 9), Rnd(r, -8, 8))); }
            Part(mWood, V(3.4f, 1.7f, -7.3f), V(0.09f, 0.22f, 4.6f), Quaternion.Euler(-52, 14, 6)); for (var i = 0; i < 14; i++) Part(i % 3 == 0 ? mWood : mPlank, V(Rnd(r, 2.4f, 5.8f), Rnd(r, 0.08f, 0.42f), Rnd(r, -9.8f, -6.4f)), V(Rnd(r, 0.8f, 2.1f), i % 3 == 0 ? 0.09f : 0.03f, 0.14f), Quaternion.Euler(Rnd(r, -14, 14), Rnd(r, 0, 360), Rnd(r, -16, 16))); Flush("Collapse", false, 0.004f);
            // Serving hatch shelf, and the kitchen you only ever see through it.
            Part(mSteel, 15.0f, 15.8f, 0.84f, 0.885f, -7.35f, -5.45f); Flush("Hatch"); k.Group("Kitchen"); P("SteelRack", 18.7f, 0, -3.4f, 270); P("WashTrough", 18.55f, 0, -8.6f, 270); P("SteelDesk", 18.4f, 0, -5.6f, 90); P("Trolley", 18.3f, 0, -11.9f, 10, 0.8f); P("TrashCans", 16.6f, 0, -1f, 90);
        }

        static void UpperRooms()
        {
            k.Group("Upper_Props"); const float u = Up; P("FilingCabinet", -7.9f, u, -4.2f, 180);  P("MedCabinet", 6.7f, u, -9.0f, 270, 0.95f); P("BookSpill", -9f, u, -4.7f, 10, 0.7f, false); P("PapersA", -9.6f, u + 0.012f, -5.2f, 77, 1, false); P("Stool", -8.7f, u, -4.9f, 0, 1, false); P("Clipboard", -9.3f, u + 1.02f, -3.72f, 60, 1, false); P("BookRow", -10.8f, u + 1.02f, -6.5f, 0, 1, false);
            // Cells: a bed frame, a bucket, a mattress each.
            foreach (var (x, a) in new[] { (-14.9f, "BedFrameRust"), (-12.2f, "BedDirty"), (-7.6f, "BedFrame"), (-6.3f, "BedFrameRust"), (-3.4f, "BedBlue") }) P(a, x, u, -11.75f, 0); foreach (var x in new[] { -14f, -5.3f, -2.4f }) P("Toilet", x + 0.6f, u, -12.5f, 90); P("Mattress", -10.9f, u + 0.02f, -11.7f, 81, 1, false); P("Bucket", -9.3f, u, -12.3f, 0, 1, false); P("DebrisHeap", -9.9f, u - 0.05f, -9.9f, 0, 0.3f, false);
            P("Wheelchair", -2.6f, u, -8.6f, 118, 1, false); P("Stretcher", -14.95f, u, -7.3f, 90); P("PapersB", -11.6f, u + 0.012f, -7.7f, 14, 1, false); P("DebrisHeap", -4.4f, u - 0.05f, -6.9f, 50, 0.24f, false);
            // Day room.
            P("WoodBench", 0.1f, u, -10.6f, 90); P("Bookshelf", 1.2f, u, -12.6f, 0); P("RefectoryTable", 3.9f, u, -11.9f, 4, 0.8f); P("WoodChair", 4.8f, u, -11.1f, 200, 0.8f, false); Tipped("WoodChair", 0.8f, u, -9.2f, new Vector3(92, 40, 0), 0.8f, false); P("DebrisHeap", 6.7f, u - 0.05f, -7.4f, 20, 0.24f, false); P("PapersA", 1f, u + 0.012f, -7.2f, 5, 1, false); P("Radiator", 3.5f, u, -12.72f, 0, 1, false);
            // Long hall.
            P("Stretcher", -2.5f, u, -3.05f, 2); P("WoodCabinet", 8.8f, u, -3.24f, 0); P("FilingCabinet", 12.2f, u, -3.2f, 0); P("WoodBench", 14.3f, u, -3.3f, 0); Tipped("Wheelchair", 10.6f, u, -1f, new Vector3(0, 200, 84), 1, false); P("IVStand", 6.8f, u, -0.9f, 0); P("PapersA", 7f, u + 0.012f, -2.2f, 140, 1, false); P("PapersB", -7.8f, u + 0.012f, -1.7f, 20, 1, false); P("DebrisHeap", 12.8f, u - 0.05f, -0.9f, 0, 0.26f, false); P("DebrisHeap", -11.8f, u - 0.05f, -0.9f, 70, 0.22f, false); foreach (var x in new[] { -10.2f, -4.6f, 8.4f, 14.4f }) P("Radiator", x, u, -0.5f, 180, 1, false); P("Crutches", -12.4f, u, -3.45f, 10, 1, false);
            // The closed wing the undead come through: roof half in.
            P("DebrisHeap", 11.4f, u - 0.05f, -7.2f, 0, 0.6f, false); P("BedFrameRust", 14.6f, u, -11.6f, 0); P("BedFrame", 9f, u, -5.6f, 70); var r = new System.Random(5); for (var i = 0; i < 9; i++) Part(mWood, V(Rnd(r, 9, 14), Up + Rnd(r, 1.6f, 3f), Rnd(r, -9.5f, -6.3f)), V(0.1f, 0.2f, 4.4f), Quaternion.Euler(Rnd(r, -46, -28), Rnd(r, -30, 30), 0)); Flush("Attic", false, 0.004f);
            Pipework("Upper_Pipes", 0.04f, mRust, new[] { V(-15.4f, 7.3f, -0.62f), V(18.8f, 7.3f, -0.62f) }); Pipework("Upper_Conduit", 0.016f, mIron, new[] { V(-15.5f, 7.2f, -3.56f), V(18.9f, 7.2f, -3.56f) }, new[] { V(-15.5f, 7.2f, -9.17f), V(-1.1f, 7.2f, -9.17f) });
            // Cell doors on the shut cells.
            foreach (var x in new[] { -14.2f, -5.55f, -2.55f }) P("GridDoor", x, u, -9.3f, 0, 0.985f); P("HospitalDoor", -5.95f, u, -4.35f, 160, 1, false);
        }

        /// <summary>Two-sided bank of body drawers, doors numbered by nothing but dents. One drawer is out.</summary>
        static void Drawers(float x0, float x1, float z, float y)
        {
            const float d = 1.15f; var n = Mathf.RoundToInt((x1 - x0) / 0.74f); var w = (x1 - x0) / n; Part(mEnamel, x0, x1, y + 0.12f, y + 2.12f, z - d + 0.05f, z + d - 0.05f); Part(mIron, x0 + 0.05f, x1 - 0.05f, y, y + 0.12f, z - d + 0.12f, z + d - 0.12f); Part(mSteel, x0 - 0.03f, x1 + 0.03f, y + 2.1f, y + 2.17f, z - d, z + d);
            for (var side = -1; side <= 1; side += 2) for (var i = 0; i < n; i++) for (var j = 0; j < 3; j++)
                    {
                        float cx = x0 + (i + 0.5f) * w, cy = y + 0.46f + j * 0.65f, f = z + side * (d - 0.02f); var open = side < 0 && i == n - 2 && j == 1; if (open) { Part(mIron, cx - 0.29f, cx + 0.29f, cy - 0.26f, cy + 0.26f, f - 0.03f, f + 0.05f); Part(mSteel, cx - 0.28f, cx + 0.28f, cy - 0.12f, cy - 0.09f, f - 1.45f, f); Part(mSteel, cx - 0.29f, cx - 0.26f, cy - 0.12f, cy + 0.02f, f - 1.45f, f); Part(mSteel, cx + 0.26f, cx + 0.29f, cy - 0.12f, cy + 0.02f, f - 1.45f, f); Part(mEnamel, cx - w / 2 - 0.62f, cx - w / 2 + 0.03f, cy - 0.29f, cy + 0.29f, f - 0.09f, f - 0.03f); continue; }
                        Part(mEnamel, cx - w / 2 + 0.025f, cx + w / 2 - 0.025f, cy - 0.295f, cy + 0.295f, f, f + side * 0.06f); Part(mSteel, cx + w / 2 - 0.13f, cx + w / 2 - 0.09f, cy - 0.09f, cy + 0.09f, f + side * 0.06f, f + side * 0.105f); foreach (var h in new[] { -0.2f, 0.2f }) Part(mSteel, cx - w / 2 + 0.01f, cx - w / 2 + 0.12f, cy + h - 0.025f, cy + h + 0.025f, f + side * 0.055f, f + side * 0.075f); Part(mTrim, cx - 0.06f, cx + 0.06f, cy + 0.12f, cy + 0.19f, f + side * 0.06f, f + side * 0.066f);
                    }
            Flush("Drawers", false, 0.012f, 0.6f); k.Clip(new Vector3((x0 + x1) / 2, y + 1.08f, z), new Vector3(x1 - x0, 2.16f, d * 2 + 0.1f)); var b = new GameObject("Drawers_Solid") { isStatic = true }; k.Adopt(b); b.transform.position = new Vector3((x0 + x1) / 2, y + 1.08f, z); var c = b.AddComponent<BoxCollider>(); c.size = new Vector3(x1 - x0, 2.16f, d * 2); c.sharedMaterial = CalibrationScene.Phys("S_Metal");
        }

        static void Morgue()
        {
            k.Group("Morgue_Props"); Drawers(-21f, -17.3f, 16.4f, 0); P("AutopsyTable", -15.4f, 0, 16.3f, 90); P("SurgeryLampStand", -16.5f, 0, 15.2f, 150); P("Trolley", -13.4f, 0, 14.2f, 20, 0.8f); P("WashTrough", -19.4f, 0, 13f, 0); P("Sink", -17.7f, 0.75f, 12.88f, 0, 1, false); P("MedCabinet", -21.7f, 0, 13.1f, 0); P("Stretcher", -23.6f, 0, 18.9f, 88); P("CurtainScreen", -14f, 0, 20.13f, 100); P("Bucket", -16.1f, 0, 17.4f, 0, 1, false); P("PapersB", -18f, 0.012f, 14.2f, 30, 1, false); P("DebrisHeap", -23.6f, -0.05f, 13.4f, 0, 0.24f, false);
            Pipework("Morgue_Pipes", 0.03f, mRust, new[] { V(-24.3f, 3.4f, 12.75f), V(-12.6f, 3.4f, 12.75f) }, new[] { V(-19.4f, 3.4f, 12.75f), V(-19.4f, 0.9f, 12.75f) }, new[] { V(-17.7f, 3.4f, 12.75f), V(-17.7f, 1.0f, 12.75f) }); Block("Drain", -16.2f, -15.8f, 0.004f, 0.012f, 18f, 18.4f, mIron, 0.002f);
        }

        /// <summary>A riveted fire-tube boiler on a brick setting, front (fire doors) facing +Z.</summary>
        static void Boiler(float x, float z0, float z1, float y, float r)
        {
            var len = z1 - z0; var c = new Vector3(x, y + r + 0.35f, z0); Lathe("Boiler_Shell", c, Quaternion.Euler(90, 0, 0), mGreen, null, 32, P2(0, 0), P2(r - 0.12f, 0), P2(r, 0.12f), P2(r, len - 0.12f), P2(r - 0.08f, len), P2(r - 0.12f, len), P2(0, len)); foreach (var t in new[] { 0.16f, 0.4f, 0.64f, 0.88f }) Lathe("Boiler_Band", c + Vector3.forward * len * t, Quaternion.Euler(90, 0, 0), mRust, null, 32, P2(r, 0), P2(r + 0.025f, 0.01f), P2(r + 0.025f, 0.09f), P2(r, 0.1f));
            Part(mBoiler, x - r * 0.96f, x + r * 0.96f, y, y + r * 0.72f, z0 + 0.1f, z1 - 0.1f); Part(mStone, x - r * 1.0f, x + r * 1.0f, y, y + 0.12f, z0, z1);
            // Front plate: two fire doors, ash pits, a gauge glass, a manhole.
            var f = z1; for (var s = -1; s <= 1; s += 2) { var fx = x + s * r * 0.42f; Lathe("Fire_Ring", V(fx, y + 0.95f, f - 0.03f), Quaternion.Euler(90, 0, 0), mRust, null, 24, P2(0.40f, 0), P2(0.40f, 0.09f), P2(0.33f, 0.1f), P2(0.33f, 0.02f)); Part(mEmber, V(fx, y + 0.95f, f + 0.004f), V(0.5f, 0.42f, 0.01f)); Part(mIron, V(fx - s * 0.13f, y + 0.97f, f + 0.07f), V(0.42f, 0.52f, 0.05f), Quaternion.Euler(0, s * (s < 0 ? 38 : 8), 0)); for (var i = 0; i < 5; i++) Part(mIron, V(fx, y + 0.42f + i * 0.05f, f - 0.04f), V(0.46f, 0.018f, 0.05f), Quaternion.Euler(30, 0, 0)); Part(mEmber, V(fx, y + 0.52f, f - 0.085f), V(0.44f, 0.22f, 0.01f)); }
            for (var a = 0; a < 26; a++) { var q = a / 26f * Mathf.PI * 2; Part(mRust, V(x + Mathf.Cos(q) * (r - 0.19f), c.y + Mathf.Sin(q) * (r - 0.19f), f + 0.012f), V(0.035f, 0.035f, 0.03f), Quaternion.Euler(0, 0, q * Mathf.Rad2Deg)); }
            Lathe("Manhole", V(x, c.y + r * 0.45f, f), Quaternion.Euler(90, 0, 0), mRust, null, 20, P2(0.24f, 0), P2(0.24f, 0.05f), P2(0.2f, 0.07f), P2(0, 0.07f)); foreach (var s in new[] { -0.55f, 0.55f }) Lathe("Gauge", V(x + s, c.y + r * 0.42f, f + 0.02f), Quaternion.Euler(90, 0, 0), mSteel, null, 16, P2(0.11f, 0), P2(0.11f, 0.05f), P2(0.09f, 0.055f), P2(0.09f, 0.04f), P2(0, 0.04f)); Flush("Boiler_Front", false, 0.006f);
            Lathe("Steam_Dome", V(x, c.y + r - 0.08f, z0 + len * 0.55f), mGreen, null, 20, P2(0.42f, 0), P2(0.36f, 0.08f), P2(0.36f, 0.5f), P2(0.28f, 0.62f), P2(0, 0.66f)); var top = CeilB - 0.35f; Pipework("Steam_Main", 0.11f, mRust, new[] { V(x, c.y + r + 0.5f, z0 + len * 0.55f), V(x, top, z0 + len * 0.55f), V(x, top, 0.2f) }); Pipework("Flue", 0.24f, mRust, new[] { V(x, c.y + 0.3f, z0 + 0.1f), V(x, c.y + 0.3f, z0 - 0.45f), V(x, CeilB - 0.1f, z0 - 0.45f) });
            var b = new GameObject("Boiler_Solid") { isStatic = true }; k.Adopt(b); b.transform.position = V(x, y + 1.35f, (z0 + z1) / 2); var bc = b.AddComponent<BoxCollider>(); bc.size = V(r * 2, 2.7f, len + 0.12f); bc.sharedMaterial = CalibrationScene.Phys("S_Metal");
        }

        static void Boilers()
        {
            k.Group("Boiler_Props"); const float y = Low; Boiler(-25.5f, 2.6f, 7f, y, 1.15f); Boiler(-22f, 2.6f, 7f, y, 1.15f); Block("Catwalk_Gap", -24.35f, -23.15f, y, y + 1.2f, 3f, 6.5f, mBoiler);
            Pipework("Boiler_Lines", 0.075f, mRust, new[] { V(-29.8f, 1.7f, 0.15f), V(-16.3f, 1.7f, 0.15f), V(-16.3f, 1.7f, 9.3f) }, new[] { V(-29.8f, 1.45f, 9.35f), V(-16.4f, 1.45f, 9.35f) }, new[] { V(-29.8f, 1.7f, 0.15f), V(-29.8f, y, 0.15f) }, new[] { V(-25.5f, 1.7f, 0.15f), V(-22f, 1.7f, 0.15f) }); Pipework("Boiler_Small", 0.03f, mRust, new[] { V(-29.85f, 1.2f, 0.6f), V(-29.85f, 1.2f, 9.3f), V(-20.9f, 1.2f, 9.42f) }, new[] { V(-18.6f, 1.45f, 9.35f), V(-18.6f, y + 0.3f, 9.35f) }); foreach (var x in new[] { -28.6f, -24.1f, -19.4f }) { Part(mIron, x - 0.03f, x + 0.03f, 1.36f, CeilB, 9.32f, 9.38f); Part(mIron, x - 0.03f, x + 0.03f, 1.6f, CeilB, 0.12f, 0.18f); }
            foreach (var x in new[] { -27.2f, -23.7f, -20.2f }) { Part(mRust, x - 0.1f, x + 0.1f, CeilB - 0.3f, CeilB - 0.02f, -0.4f, 9.6f); Part(mRust, x - 0.16f, x + 0.16f, CeilB - 0.33f, CeilB - 0.3f, -0.4f, 9.6f); } Flush("Boiler_Steel", false, 0.004f); Railing("Landing", 1.02f, 0.14f, mIron, V(-17.86f, 0, -0.35f), V(-17.86f, 0, 1.75f)); Railing("Stair_Rail", 1.02f, 0.14f, mIron, V(-17.88f, 0, 1.75f), V(-17.88f, y, 5.9f));
            P("BrickHeap", -28.6f, y, 0.9f, 40, 0.8f); P("ToolCart", -19.65f, y, 0.75f, 12, 0.85f); /* 1.4 m from the stair: nearer, and the undead have no way into the corner under the landing, where a player would be safe */ P("PowerBox", -27.6f, y, 9.38f, 180, 1); P("ElecBox", -28.9f, y + 1.1f, 9.55f, 180, 1, false); P("ElecBox", -29.96f, y + 1.3f, 8.3f, 90, 1, false); P("TrashCans", -17f, y, 9.1f, 175); P("CartonOld", -18.9f, y, 9.2f, 10); P("Bucket", -23.8f, y, 8.1f, 0, 1, false); P("DebrisHeap", -29f, y - 0.05f, 3.2f, 0, 0.3f, false); P("FirstAidTin", -19.65f, y + 1.18f, 0.75f, 30, 1, false);
        }

        static void TheatreDress()
        {
            k.Group("Theatre_Props"); SurgicalLamp(); P("ExamTable", Drum.x + 2.3f, 0.02f, Drum.z - 2.1f, 50); P("Trolley", Drum.x + 1.8f, 0.02f, Drum.z + 2.5f, 100, 0.7f); P("IVStand", Drum.x - 1.4f, 0.02f, Drum.z + 2.7f, 0); P("PapersA", Drum.x - 2.2f, 0.035f, Drum.z - 1.7f, 0, 0.9f, false); P("Stretcher", 11f, 0.02f, 12.4f, 60).SetActive(false);
            foreach (var (a, rad) in new[] { (20f, 7.2f), (68f, 7.2f), (330f, 7.2f), (296f, 7.2f) }) { var p = Polar(rad, a, Up); P("WoodChair", p.x, p.y, p.z, YawOut(a) + 170, 0.8f, false); } var q = Polar(7.3f, 44, Up); P("DebrisHeap", q.x, q.y - 0.05f, q.z, 10, 0.24f, false); var w = Polar(7.1f, 0, Up); P("WoodBench", w.x + 0.25f, w.y, w.z, 270);
            // Under the stands.
            P("DebrisHeap", 24.2f, -0.03f, 9.2f, 0, 0.22f, false);
        }

        /// <summary>The great lamp: a two-metre enamel dish with a ring of lenses, one of them cracked and one gone, on a counterweighted arm from the lantern.</summary>
        static readonly Vector3 LampAt = new(0, 4.35f, 0);
        static void SurgicalLamp()
        {
            var c = Drum + LampAt; var tilt = Quaternion.Euler(9, 30, 5); Lathe("Lamp_Dish", c, tilt, mEnamel, null, 40, P2(0.98f, 0), P2(1.02f, 0.03f), P2(1.0f, 0.08f), P2(0.86f, 0.24f), P2(0.6f, 0.37f), P2(0.2f, 0.43f), P2(0.2f, 0.52f), P2(0, 0.52f)); Lathe("Lamp_Face", c, tilt, mSteel, null, 40, P2(0, 0.2f), P2(0.25f, 0.19f), P2(0.7f, 0.12f), P2(0.95f, 0.02f), P2(0.98f, 0));
            for (var i = 0; i < 9; i++) { var a = i / 8f * Mathf.PI * 2; var o = i == 8 ? new Vector3(0, 0.12f, 0) : new Vector3(Mathf.Cos(a) * 0.62f, 0.09f, Mathf.Sin(a) * 0.62f); Lathe("Lamp_Lens", c + tilt * o, tilt, mSteel, null, 20, P2(0.15f, -0.03f), P2(0.185f, -0.02f), P2(0.185f, 0.05f), P2(0.15f, 0.05f)); }
            Pipework("Lamp_Arm", 0.045f, mSteel, new[] { c + Vector3.up * 0.5f, c + Vector3.up * 1.3f, c + new Vector3(0.9f, 2.0f, 0.4f), c + new Vector3(0, 2.7f, 0), c + new Vector3(0, 6.9f, 0) }); Pipework("Lamp_Cable", 0.012f, mIron, new[] { c + new Vector3(0.1f, 0.5f, 0), c + new Vector3(0.35f, 1.1f, 0.1f), c + new Vector3(0.7f, 1.6f, 0.4f), c + new Vector3(0.3f, 2.5f, 0.3f), c + new Vector3(0.1f, 3.2f, 0) }); Lathe("Lamp_Weight", c + new Vector3(0.9f, 1.85f, 0.4f), mIron, null, 16, P2(0, 0), P2(0.14f, 0.02f), P2(0.14f, 0.28f), P2(0, 0.3f));
        }

        /// <summary>A gas lamp post. It casts no shadow, because its own lantern would black out the light inside it.</summary>
        static void Post(float x, float z) { var g = P("LampPost", x, 0, z, 0); if (g) foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        static void Gully(float x, float z, float yaw) { var q = Quaternion.Euler(0, yaw, 0); var c = V(x, 0.006f, z); foreach (var s in new[] { -1, 1 }) { Part(mIron, c + q * V(s * 0.24f, 0, 0), V(0.05f, 0.02f, 0.52f), q); Part(mIron, c + q * V(0, 0, s * 0.24f), V(0.52f, 0.02f, 0.05f), q); } for (var i = -3; i <= 3; i++) Part(mRust, c + q * V(i * 0.062f, -0.002f, 0), V(0.028f, 0.016f, 0.44f), q); Part(mSkirt, c + V(0, -0.005f, 0), V(0.46f, 0.004f, 0.46f), q); }

        static void Courtyard()
        {
            k.Group("Courtyard_Props"); P("Fountain", -1f, 0, 10.2f, 0, 1); P("DeadTreeA", -6.8f, -2.35f, 13.9f, 40, 1.15f); var t = new GameObject("Trunk") { isStatic = true }; k.Adopt(t); t.transform.position = V(-6.8f, 1.5f, 13.9f); var cc = t.AddComponent<CapsuleCollider>(); cc.radius = 0.42f; cc.height = 3.4f; cc.sharedMaterial = CalibrationScene.Phys("S_Wood");
            // Beds of soil: under the tree, along the fence, in the corners. Shallow kerbs you can run over.
            foreach (var (x, z, rad) in new[] { (-6.8f, 13.9f, 1.9f) }) k.Custom("Tree_Bed", MapKit.RingTris(V(x, 0, z), 0, rad, 0, 0.06f, 0, 360, 24), mSoil); Block("Bed_N", -11.9f, 12.6f, -0.02f, 0.05f, 18.5f, 19.8f, mSoil, 0.01f); Block("Bed_E", 9.4f, 12.8f, -0.02f, 0.05f, 16.2f, 18.6f, mSoil, 0.01f);
            Block("Plinth", 8.55f, 9.85f, 0, 0.9f, 13.75f + 2.2f, 15.05f + 2.2f, mStone, 0.03f); P("Statue", 9.2f, 0.9f, 16.6f, 215, 0.95f); P("GraveStone", -10.8f, 0.03f, 19.1f, 95, 1); P("GraveCross", -9.4f, 0.03f, 19.15f, 86, 0.9f); P("GraveCross", -3.2f, 0.02f, 19.2f, 93, 0.8f); P("GraveStone", 3.4f, 0.03f, 19.1f, 88, 0.9f); P("GraveLedger", 11.6f, 0, 17.6f, 4); P("GraveCross", 9.4f, 0.03f, 19.2f, 84, 0.95f);
            P("IronGate", 0.6f, 0, 20.45f, 0, 0.9f, false); Post(7.9f, 4.2f); Post(-9f, 16.9f); P("LogB", 2.2f, 0, 17.9f, 12); P("Branches", -4.9f, 0.02f, 12.2f, 10, 1, false); P("Branches", 2f, 0.02f, 15.8f, 100, 1, false); P("Branches", -8.6f, 0.02f, 9.6f, 200, 1, false); P("Roots", -6.8f, 0.03f, 13.8f, 30, 0.9f, false); P("BrickHeap", 12f, 0, 4.4f, 30, 0.7f); P("Wheelchair", 3.4f, 0, 7.8f, 150, 1, false); P("Stretcher", -4.2f, 0, 1.2f, 8); P("WoodBench", -8.5f, 0, 0.4f, 0);
            // Ivy: a few overlapping falls, never two alike.
            var iv = new System.Random(8); void Vine(Vector3 at, float yaw, float s) => k.Prop("Ivy", at, Quaternion.Euler(0, yaw, Rnd(iv, -7, 7)), s * Rnd(iv, 0.85f, 1.15f), false); foreach (var (x, y, s) in new[] { (-11.6f, 4.6f, 1.2f), (-11.1f, 2.6f, 1.1f), (-11.7f, 1.0f, 1.3f), (-10.9f, 0.1f, 0.8f), (11.9f, 3.8f, 1.2f), (12.3f, 1.6f, 1.3f), (11.6f, 0.2f, 1f) }) Vine(V(x, y, 0.36f * s), 0, s); Vine(V(-11.6f, 1.7f, 14.9f), 90, 1.1f); Vine(V(-11.58f, 0.5f, 19.2f), 90, 1.2f); foreach (var (a, y, s) in new[] { (203f, 3.4f, 1.3f), (201f, 1.2f, 1.2f), (156f, 0.4f, 1.1f) }) { var p = Polar(8.62f, a, y); Vine(p, YawOut(a), s); }
            foreach (var (x, z) in new[] { (-10.4f, 18.9f), (-1.2f, 19.3f), (8.2f, 19.2f), (12.2f, 16.6f), (12f, 1.2f) }) P("Nettles", x, 0.02f, z, x * 40, 1.1f, false); Gully(3.2f, 5.6f, 4); Gully(-8.6f, 9.6f, 0); Gully(6.4f, 17.2f, 12); Flush("Gullies", false, 0.002f, 0.2f); Railing("Areaway_Rail", 1.05f, 0.13f, mIron, V(-9.7f, 0, 1.9f), V(-9.7f, 0, 8.7f), V(-12f, 0, 8.7f));
        }

        /// <summary>The hill: firs as crossed cards, dead trees, rocks, and the lights of a town far down the valley.</summary>
        static void Outside()
        {
            k.Group("Hill_Props"); var r = new System.Random(21); var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            void Fir(float x, float z, float s) { var kind = r.Next(3); float h = 9f * s, w = 5.6f * s, u0 = kind / 3f, u1 = (kind + 1) / 3f; var y = HeightAt(x, z) - 0.2f; var a0 = Rnd(r, 0, 180); for (var i = 0; i < 2; i++) { var d = Quaternion.Euler(0, a0 + i * 90, 0) * Vector3.right * w / 2; var p = V(x, y, z); var b = v.Count; v.AddRange(new[] { p - d, p + d, p + d + Vector3.up * h, p - d + Vector3.up * h }); for (var j = 0; j < 4; j++) n.Add(new Vector3(0, 0.6f, 0) + (j % 3 == 0 ? -d : d).normalized * 0.5f); uv.AddRange(new[] { new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u1, 1), new Vector2(u0, 1) }); t.AddRange(new[] { b, b + 3, b + 2, b, b + 2, b + 1 }); } }
            for (var i = 0; i < 900; i++) { var a = Rnd(r, 0, 360) * Mathf.Deg2Rad; var d = Mathf.Lerp(26, 150, Mathf.Pow((float)r.NextDouble(), 0.8f)); float x = -2 + Mathf.Cos(a) * d * 1.15f, z = 3 + Mathf.Sin(a) * d; if (x > -42 && x < 33 && z > -23.5f && z < 33) continue; if (z > 30 && Mathf.Abs(x + z * 0.25f - 4) < 16 + z * 0.22f) continue; Fir(x, z, Rnd(r, 0.9f, 1.9f)); }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds(); var g = k.Raw("Firs", mesh, new[] { mFir }); g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            void T(string p, float x, float z, float yaw, float s) => P(p, x, HeightAt(x, z) - (p.StartsWith("DeadTree") ? 1.75f * s : 0.15f), z, yaw, s, false); T("DeadTreeB", -14f, 26.5f, 20, 1.1f); T("DeadTreeC", 13.6f, 25.6f, 130, 1.15f); T("DeadTreeB", 21f, 27f, 200, 1); T("DeadTreeC", -2.6f, 31.5f, 0, 1.2f); T("DeadTreeC", -11.6f, -19.6f, 60, 1.1f); T("DeadTreeB", 7.6f, -22f, 150, 1); T("DeadTreeC", -34.8f, 11.5f, 0, 1); T("DeadTreeB", 30.4f, 15f, 300, 1); T("Boulder", -16.6f, 24.4f, 0, 1.2f); T("Boulder", 11f, 28f, 70, 1.6f); T("MossRocks", 1.4f, 24.8f, 0, 1.2f); T("MossRocks", -36.8f, 0.4f, 90, 1.4f); T("LogA", -10.4f, 23.2f, 50, 1); foreach (var (x, z) in new[] { (-19.6f, 23.6f), (-17.2f, 23.2f), (-22.6f, 24.6f), (-12.8f, 22.8f), (3.6f, 23f), (10.6f, 22.8f) }) { T(r.Next(2) == 0 ? "GraveCross" : "GraveStone", x, z, Rnd(r, 70, 110), Rnd(r, 0.8f, 1.05f)); }
            Post(-6f, -16.4f); Post(7.4f, -16.4f); P("BrickHeap", -30f - 2, Low, 8.6f, 0, 1); Tipped("Bathtub", -24.9f, 0, -2.9f, new Vector3(0, 30, 0), 1, false);
            // Town in the valley: 60 warm points, small enough to need the fog.
            for (var i = 0; i < 60; i++) { var x = Rnd(r, -80, 30); var z = Rnd(r, 110, 190); Part(i % 4 == 0 ? mGlowCold : mGlow, V(x, HeightAt(x, z) + Rnd(r, 2, 8), z), Vector3.one * Rnd(r, 0.45f, 0.8f)); } Flush("Town", false, 0, 0);
        }
    }
}
