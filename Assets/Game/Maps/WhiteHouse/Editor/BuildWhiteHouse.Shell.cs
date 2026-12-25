using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>Walls, floors, ceilings, stairs and the ground outside.</summary>
    public static partial class BuildWhiteHouse
    {
        static void Shell() { StateFloor(); GrandStair(); Upstairs(); Porticos(); WestWing(); EastWing(); Bunker(); SituationRoom(); TunnelAndVault(); Land(); }

        // ================================================================ state floor
        static void StateFloor()
        {
            k.Group("House_Outer"); const float h = Up - 0.004f; // the outer walls stop just under the upper floor
            Long("State_N", true, ZH, -XH - 0.2f, 0, h, Outer, new[] { (-XWing, mOut, mPantry), (-XHall, mOut, mHall), (XHall, mOut, mHall), (XWing, mOut, mStairs), (XH + 0.2f, mOut, mBall) }, Glass(-21.2f), Broken(-17.6f), Glass(-11.6f), Glass(-8.8f), Broken(-4.4f), Shut(0, 2.2f, 3f), Bare(-2.4f, 1.1f, 1.3f, 2.2f), Bare(2.45f, 1.0f, 2.6f, 1.6f), Broken(4.4f), Glass(8.8f), Glass(12.2f), Glass(16f), Broken(19), Glass(22));
            Long("State_SW", true, -ZH, -XH - 0.2f, 0, h, Outer, new[] { (-XWing, mDining, mOut), (-3.8f, mRed, mOut) }, Glass(-22.4f), Broken(-19), Glass(-15.8f), Broken(-11.5f), Glass(-8.2f)); Long("State_SE", true, -ZH, 3.8f, 0, h, Outer, new[] { (XWing, mGreen, mOut), (XH + 0.2f, mBall, mOut) }, Glass(8.2f), Broken(11.5f), Glass(15.8f), Broken(19), Glass(22.4f));
            Long("State_W", false, -XH, -ZH, 0, h, Outer, new[] { (1f, mDining, mOut), (ZH, mPantry, mOut) }, Breach(-9, 2.4f, 0.4f, 3), Glass(-1), Way(4.75f, 1.9f, 2.6f)); WZ("State_E", XH, -ZH, ZH, 0, h, Outer, mOut, mBall, Glass(-9), Glass(-5.4f), Glass(-1.8f), Way(4.75f, 1.9f, 2.6f), Bare(7.1f, 1.5f, 1.4f, 2.4f), Glass(9));
            // What of the house stands below the state floor and shows from the gardens
            foreach (var s in new[] { -1, 1 }) Block("Plinth", s * XH - 0.24f, s * XH + 0.24f, Low - 0.3f, -0.004f, -ZH - 0.2f, ZH + 0.2f, mStone);

            k.Group("State_Floors"); Floor("Floor_Hall", -XHall, XHall, CrossN, ZH, 0, mMarble); Floor("Floor_Cross", -XWing, XWing, CrossS, CrossN, 0, mMarble); Floor("Floor_Usher", -XWing, -XHall, CrossN, ZH, 0, mParquet); Floor("Floor_Stair", XHall, XWing, CrossN, ZH, 0, mMarble);
            Floor("Floor_Dining", -XH, -XWing, -ZH, 1, 0, mParquet); Floor("Floor_Pantry", -XH, -XWing, 1, ZH, 0, mTiles); Floor("Floor_Red", -XWing, -6, -ZH, CrossS, 0, mCarpetRed); Floor("Floor_Middle", -6, 6, -ZH, CrossS, 0, mStone); Floor("Floor_Green", 6, XWing, -ZH, CrossS, 0, mParquet); Floor("Floor_East", XWing, XH, -ZH, ZH, 0, mParquet);
            OvalSlab("Floor_Blue", Blue, BlueRx + 0.15f, BlueRz + 0.15f, 0.004f, 0.3f, mCarpetBlue, mStone);

            k.Group("State_Walls"); const float c = StateCeil + 0.004f;
            Long("Dining_E", false, -XWing, -ZH, 0, c, Inner, new[] { (CrossS, mRed, mDining), (1f, mHall, mDining) }, Bare(-9.4f, 1.6f, 1.6f, 2.2f), Way(-4, 2, 2.8f), Way(-0.35f, 2, 2.8f)); WZ("Pantry_E", -XWing, 1, ZH, 0, c, Inner, mHall, mPantry); WX("Dining_N", 1, -XH, -XWing, 0, c, Inner, mPantry, mDining, Way(-18.6f, 2, 2.7f));
            Long("Ball_W", false, XWing, -ZH, 0, c, Inner, new[] { (CrossS, mBall, mGreen), (CrossN, mBall, mHall), (ZH, mBall, mStairs) }, Way(-4, 2, 2.8f), Way(0.5f, 2.4f, 2.8f), Bare(9.7f, 1.7f, 1.2f, 2.6f), Bare(-6.1f, 1.1f, 2.4f, 1.7f));
            Long("Cross_S", true, CrossS, -XWing, 0, c, Inner, new[] { (-6f, mHall, mRed), (6f, mHall, mOldBrick), (XWing, mHall, mGreen) }, Bare(-12.2f, 1.6f, 1.2f, 2.4f), Bare(5f, 1.7f, 1.5f, 2.1f), Shut(-10, 1.4f), new Cut { C = -4.2f, W = 1.04f, H = 1.24f, Sill = 0.98f, Kind = Gap.Way }, Way(0, 2.04f, 2.84f), Shut(10, 1.4f));
            WX("Cross_N", CrossN, -XWing, -XHall, 0, c, Inner, mHall, mHall, Hatch(-10.6f), new Cut { C = -8.3f, W = 0.52f, H = 0.72f, Sill = 0.99f, Kind = Gap.Way }); WX("Cross_NE", CrossN, XHall, XWing, 0, c, Inner, mStairs, mHall, Way(8.8f, 2.4f, 2.8f)); WZ("Hall_W", -XHall, CrossN, ZH, 0, c, Inner, mHall, mHall, new Cut { C = 5, W = 1.24f, H = 2.54f, Kind = Gap.Shut, NoLeaf = true }); /* the door that shuts by itself, DoorAjar in .Ruin */ WZ("Hall_E", XHall, CrossN, ZH, 0, c, Inner, mStairs, mHall, Shut(5, 1.4f, 2.401f));
            WZ("Red_E", -6, -ZH, CrossS, 0, c, 0.24f, mOldBrick, mRed, Way(-7, 1.72f, 2.64f)); WZ("Green_W", 6, -ZH, CrossS, 0, c, 0.24f, mGreen, mOldBrick, Way(-7, 1.72f, 2.64f));
            OvalWall("Blue_Room", Blue, BlueRx, BlueRz, h, Inner, mBlue, mOut, Way(90, 2, 2.8f), Way(180, 1.68f, 2.6f), Glass(238, 1.3f, 3.9f, 0.12f), Way(270, 2, 3.1f), Glass(302, 1.3f, 3.9f, 0.12f), Way(360, 1.68f, 2.6f));
            // Behind the portrait in the Cross Hall: a niche, 1.0 x 1.2 x 0.45, lower edge at 1.0
            Block("Niche_Back", -4.8f, -3.6f, 0.9f, 2.4f, -2.2f, -2.1f, mOldBrick); Block("Niche_Bottom", -4.8f, -3.6f, 0.9f, 1, -2.1f, -1.66f, mOldBrick); Block("Niche_Top", -4.8f, -3.6f, 2.2f, 2.3f, -2.1f, -1.66f, mOldBrick); Block("Niche_L", -4.8f, -4.7f, 1, 2.2f, -2.1f, -1.66f, mOldBrick); Block("Niche_R", -3.7f, -3.6f, 1, 2.2f, -2.1f, -1.66f, mOldBrick);
            // Between Entrance Hall and Cross Hall: a beam on four columns
            Block("Hall_Beam", -XHall + 0.15f, XHall - 0.15f, 4.2f, StateCeil, CrossN - 0.3f, CrossN + 0.3f, mTrim); foreach (var x in new[] { -5.1f, -1.9f, 1.9f, 5.1f }) Column("Hall_Column", new Vector3(x, 0, CrossN), 4.2f, 0.27f, mColumn, true);
        }

        /// <summary>A round column. Ionic: fluted, with the scrolled capital, yaw turns its front; otherwise plain with a flat capital.</summary>
        static void Column(string n, Vector3 foot, float h, float r, Material m, bool ionic = false, float yaw = 0)
        {
            if (!ionic) { Lathe(n, foot, m, SurfaceType.Concrete, 20, (0, 0), (r * 1.4f, 0), (r * 1.4f, r * 0.35f), (r * 1.28f, r * 0.55f), (r * 1.08f, r * 0.75f), (r, r * 0.95f), (r, h * 0.35f), (r * 0.84f, h - r * 1.3f), (r * 1f, h - r * 1.15f), (r * 0.9f, h - r * 1f), (r * 1.25f, h - r * 0.45f), (r * 1.4f, h - r * 0.4f), (r * 1.4f, h)); return; }
            Block(n + "_Plinth", foot.x - r * 1.42f, foot.x + r * 1.42f, foot.y, foot.y + r * 0.4f, foot.z - r * 1.42f, foot.z + r * 1.42f, m); Lathe(n + "_Base", foot, m, null, 24, (r * 1.36f, r * 0.4f), (r * 1.4f, r * 0.5f), (r * 1.36f, r * 0.62f), (r * 1.16f, r * 0.66f), (r * 1.13f, r * 0.76f), (r * 1.22f, r * 0.82f), (r * 1.22f, r * 0.92f), (r * 1.06f, r * 0.98f), (r * 1.02f, r * 1.08f));
            float y0 = r * 1.08f, y1 = h - r * 0.85f / 0.32f * 0.45f; var s = new Shape(); const int flutes = 20, per = 4; var ring = new List<(float y, float r, float cut)>(); foreach (var (t, cut) in new[] { (0f, 0f), (0.02f, 0f), (0.035f, 1f), (0.3f, 1f), (0.55f, 1f), (0.8f, 1f), (0.965f, 1f), (0.98f, 0f), (1f, 0f) }) ring.Add((Mathf.Lerp(y0, y1, t), r * (1 - 0.15f * Mathf.Pow(Mathf.Clamp01((t - 0.25f) / 0.75f), 1.6f)), cut));
            Vector3 At(int i, (float y, float r, float cut) g) { var a = i * Mathf.PI * 2 / (flutes * per); var q = g.r * (1 - 0.075f * g.cut * (i % per == 2 ? 1 : i % per == 0 ? 0 : 0.72f)); return foot + new Vector3(Mathf.Cos(a) * q, g.y, Mathf.Sin(a) * q); }
            for (var j = 0; j + 1 < ring.Count; j++) for (var i = 0; i < flutes * per; i++) { Vector3 a = At(i, ring[j]), b = At(i + 1, ring[j]), c = At(i + 1, ring[j + 1]), e = At(i, ring[j + 1]); var nn = Vector3.Cross(b - a, e - a).normalized; if (Vector3.Dot(nn, a - foot - Vector3.up * ring[j].y) < 0) nn = -nn; var u = i * r * 2 * Mathf.PI / (flutes * per); var w = r * 2 * Mathf.PI / (flutes * per); s.Quad(m, a, b, c, e, nn, nn, u, w, ring[j].y, ring[j + 1].y); }
            var shaft = s.Emit(n + "_Shaft", null, 0); var cc = shaft.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0, (y1 - y0) / 2, 0); cc.height = y1 - y0 + r * 2; cc.radius = r; cc.sharedMaterial = CalibrationScene.Phys("S_Concrete");
            var top = foot + Vector3.up * y1; k.Prop("CapitalIonic", top, yaw, r * 0.85f / 0.32f, false);
        }
        /// <summary>Turned shape: (radius, height) from bottom to top.</summary>
        static GameObject Lathe(string n, Vector3 at, Material m, SurfaceType? collide, int sides, params (float r, float y)[] p)
        {
            var s = new Shape(); var run = 0f;
            for (var i = 0; i + 1 < p.Length; i++)
            {
                var (r0, y0) = p[i]; var (r1, y1) = p[i + 1]; var len = Mathf.Sqrt((r1 - r0) * (r1 - r0) + (y1 - y0) * (y1 - y0)); if (len < 1e-4f) continue; var slope = new Vector2(y1 - y0, r0 - r1).normalized; var rad = Mathf.Max(r0, r1);
                for (var j = 0; j < sides; j++) { float a = j * Mathf.PI * 2 / sides, b = (j + 1) * Mathf.PI * 2 / sides; Vector3 ca = new(Mathf.Cos(a), 0, Mathf.Sin(a)), cb = new(Mathf.Cos(b), 0, Mathf.Sin(b)), na = ca * slope.x + Vector3.up * slope.y, nb = cb * slope.x + Vector3.up * slope.y; s.Quad(m, new[] { at + ca * r0 + Vector3.up * y0, at + cb * r0 + Vector3.up * y0, at + cb * r1 + Vector3.up * y1, at + ca * r1 + Vector3.up * y1 }, new[] { na, nb, nb, na }, new[] { new Vector2(a * rad, run), new Vector2(b * rad, run), new Vector2(b * rad, run + len), new Vector2(a * rad, run + len) }); }
                run += len;
            }
            return s.Emit(n, collide, 0.6f);
        }

        /// <summary>From the Cross Hall up along the west side, a landing at the north windows, back south along the east side to the Centre Hall. 28.5 degrees.</summary>
        static void GrandStair()
        {
            k.Group("Grand_Stair"); const float foot = 3.9f, top = 8.8f, mid = Up / 2; k.Stairs("Flight1", new Vector3(8.78f, 0, foot), 0, 3.25f, mid, top - foot, mStone); k.Stairs("Flight2", new Vector3(12.22f, mid, top), 180, 3.25f, mid, top - foot, mStone);
            Block("Landing", 7.15f, 13.85f, 0, mid, top, 10.8f, mStone); Block("Under_Flight2", 10.6f, 13.85f, 0, mid - 0.004f, foot, top, mStairs); Block("Under_Top", 10.45f, 10.6f, 0, StateCeil, 2.65f, foot, mStairs);
            // Between the flights: solid up to the upper flight, a balustrade on top of it
            var s = new Shape(); void Slant(Material m, float x0, float x1, float lo0, float hi0, float lo1, float hi1, float z0 = foot, float z1 = top) { Vector3 V(float x, float y, float z) => new(x, y, z); s.Flat(m, V(x0, lo0, z0), V(x0, hi0, z0), V(x0, hi1, z1), V(x0, lo1, z1), Vector3.left); s.Flat(m, V(x1, lo0, z0), V(x1, hi0, z0), V(x1, hi1, z1), V(x1, lo1, z1), Vector3.right); s.Flat(m, V(x0, hi0, z0), V(x1, hi0, z0), V(x1, hi1, z1), V(x0, hi1, z1), Vector3.up); s.Flat(m, V(x0, lo0, z0), V(x1, lo0, z0), V(x1, hi0, z0), V(x0, hi0, z0), Vector3.back); s.Flat(m, V(x0, lo1, z1), V(x1, lo1, z1), V(x1, hi1, z1), V(x0, hi1, z1), Vector3.forward); }
            Slant(mStairs, 10.4f, 10.6f, 0, Up + 0.1f, 0, mid + 0.1f); s.Emit("Stringer", SurfaceType.Plaster); s = new Shape(); void Rail(float a, float b) { float Y(float z) => Up - (z - foot) / (top - foot) * mid; Slant(mTrim, 10.42f, 10.58f, Y(a) + 0.94f, Y(a) + 1.02f, Y(b) + 0.94f, Y(b) + 1.02f, a, b); } Rail(foot, StairGap0 - 0.12f); Rail(StairGap1 + 0.1f, top); s.Emit("Stair_Rail", SurfaceType.Wood, 0);
            for (var i = 0; i <= 24; i++) { var z = Mathf.Lerp(foot + 0.05f, top - 0.05f, i / 24f); if (z >= StairGap0 && z <= StairGap1) continue; var y = Up - (z - foot) / (top - foot) * mid + 0.1f; Part(mTrim, 10.48f, 10.52f, y, y + 0.86f, z - 0.02f, z + 0.02f); }
            for (var z = 2.75f; z < foot; z += 0.2f) Part(mTrim, 10.48f, 10.52f, Up, Up + 0.95f, z - 0.02f, z + 0.02f); Part(mTrim, 10.42f, 10.58f, Up + 0.94f, Up + 1.02f, 2.66f, foot); Flush("Balusters");
            k.Clip(new Vector3(10.5f, (Up + mid) / 2 + 0.55f, (foot + top) / 2), new Vector3(0.12f, 1f, 5.5f), 0); var clip = k.Root.Find("Grand_Stair/Clip"); clip.rotation = Quaternion.Euler(Mathf.Atan2(mid, top - foot) * Mathf.Rad2Deg, 0, 0); Clip(10.44f, 10.56f, Up, Up + 1.02f, 2.65f, foot);
        }

        // ================================================================ upstairs
        static void Upstairs()
        {
            k.Group("Upper_Outer"); const float h = Roof - Up - 0.004f; Cut G(float x) => Glass(x, 1.4f, 3f, 0.8f);
            Long("Upper_N", true, ZH, -XH - 0.2f, Up, h, Outer, new[] { (XHall, mOut, mUpper), (XWing, mOut, mStairs), (XH + 0.2f, mOut, mUpper) }, G(-21.2f), G(-17.6f), G(-11.6f), G(-8.8f), G(-4.4f), G(0), G(4.4f), G(8.8f), G(12.2f), G(16), G(19), G(22)); Long("Upper_SW", true, -ZH, -XH - 0.2f, Up, h, Outer, new[] { (-12f, mUpper, mOut), (-3.8f, mNursery, mOut) }, G(-22.4f), G(-19), G(-15.8f), G(-11.5f), G(-8.2f)); WX("Upper_SE", -ZH, 3.8f, XH + 0.2f, Up, h, Outer, mBed, mOut, G(8.2f), G(11.5f), Breach(15.8f, 2.4f, 0.6f, 2.6f), G(19), G(22.4f));
            WZ("Upper_W", -XH, -ZH, ZH, Up, h, Outer, mUpper, mOut, G(-9), G(-5.4f), G(0.5f), G(4.75f), G(9)); WZ("Upper_E", XH, -ZH, ZH, Up, h, Outer, mOut, mBed, G(-9), G(-5.4f), G(0.5f), G(4.75f), G(9));

            k.Group("Upper_Floors"); Floor("Upper_Floor", -XH - 0.2f, XH + 0.2f, -ZH - 0.2f, ZH + 0.2f, Up, mBoards, mCeiling, Up - StateCeil, new[] { Hole(7.15f, 13.85f, 3.9f, 10.8f), Hole(7.15f, 10.6f, 2.65f, 3.9f) }.Concat(Ragged(HoleBed)).Concat(Ragged(HolePantry)).ToArray());
            OvalSlab("Upper_Bow", Yellow, BlueRx + Inner, BlueRz + Inner, Up + 0.004f, Up - StateCeil + 0.008f, mCarpetOval, mCeiling); Floor("Roof", -XH - 0.2f, XH + 0.2f, -ZH - 0.2f, ZH + 0.2f, Roof, mRoofing, mCeiling, Roof - UpCeil); OvalSlab("Roof_Bow", Yellow, BlueRx + Inner, BlueRz + Inner, Roof + 0.004f, Roof - UpCeil + 0.008f, mRoofing, mCeiling);

            k.Group("Upper_Walls"); const float c = UpCeil - Up + 0.004f;
            Long("Centre_S", true, CrossS, -20, Up, c, Inner, new[] { (-12f, mUpper, mUpper), (-6f, mUpper, mNursery), (6f, mUpper, mOldBrick), (22f, mUpper, mBed) }, Shut(-15.5f), Bare(-11.4f, 1.3f, 1.1f, 1.9f), Bare(12.2f, 1.6f, 1.2f, 2f), Way(-9, 1.8f, 2.4f), Way(0, 2.04f, 2.64f), Way(9, 1.8f, 2.4f), Way(17, 1.8f, 2.4f)); WX("Centre_N", CrossN, -20, 20, Up, c, Inner, mUpper, mUpper, Shut(-17), Hatch(-10.6f), Shut(-3.5f), Shut(3.5f), Way(12.2f, 2.6f, 2.6f), Hatch(17));
            WZ("Centre_W", -20, -ZH, ZH, Up, c, Inner, mUpper, mUpper, Shut(0.5f, 1.6f)); WZ("Centre_E", 20, CrossS, ZH, Up, c, Inner, mUpper, mUpper, Shut(0.5f, 1.6f)); WZ("Nursery_W", -12, -ZH, CrossS, Up, c, Inner, mNursery, mUpper, Hatch(-7)); WZ("Bed_W", 12, -ZH, CrossS, Up, c, Inner, mBed, mBed, Way(-5, 1.8f, 2.4f)); WZ("Bed_E", 22, -ZH, CrossS, Up, c, Inner, mUpper, mBed, Hatch(-6));
            WZ("Nursery_E", -6, -ZH, CrossS, Up, c, 0.24f, mOldBrick, mNursery, Way(-7, 1.72f, 2.44f)); WZ("Dressing_W", 6, -ZH, CrossS, Up, c, 0.24f, mBed, mOldBrick, Way(-7, 1.72f, 2.44f)); WZ("Upper_NW1", -XWing, CrossN, ZH, Up, c, Inner, mUpper, mUpper); WZ("Upper_NW2", -XHall, CrossN, ZH, Up, c, Inner, mUpper, mUpper); WZ("Stair_W1", XHall, CrossN, ZH, Up, c, Inner, mStairs, mUpper); WZ("Stair_E1", XWing, CrossN, ZH, Up, c, Inner, mUpper, mStairs);
            OvalWall("Yellow_Room", Yellow, BlueRx, BlueRz, h, Inner, mYellow, mOut, Way(90, 2, 2.6f), Way(180, 1.68f, 2.4f), Glass(238, 1.3f, 3.1f, 0.12f), Way(270, 1.9f, 2.8f), Glass(302, 1.3f, 3.1f, 0.12f), Way(360, 1.68f, 2.4f));
        }

        // ================================================================ porticos
        /// <summary>To the touch the way down from the balcony is a ramp (its foot at x 9.28, 1.55 m high at 6.63), and that is what the navigation knows. To look at, its steps were a blue plastic staircase beside the portico: what one sees now is a bank of snow, a hand above that ramp and softly fallen off to the front.</summary>
        static void SnowHeap(GameObject steps)
        {
            Object.DestroyImmediate(steps.GetComponent<MeshFilter>()); Object.DestroyImmediate(steps.GetComponent<MeshRenderer>()); const int nu = 72, nv = 30; float Round(float u) => u <= 0 ? 1 : u >= 1 ? 0 : Mathf.Pow(1 - u * u, 1.5f); // full, then falling away without an edge
            var bank = Sheet("Snow_Bank", Tint("SnowBank", "Snow", new Color(0.62f, 0.64f, 0.68f), SurfaceType.Dirt) /* not mSnow: the world shader changes the plane of its noise where a surface is steeper than 53 degrees, and draws a dashed white line there */, nu, nv, (i, j) =>
            {
                var x = Mathf.Lerp(10.1f, 5.45f, i / (float)nu); var d = j < 6 ? j * 0.2f : Mathf.Lerp(1.0f, 2.5f, (j - 5) / (float)(nv - 5)); var ridge = Mathf.Clamp(0.585f * (9.28f - x), 0, 1.55f); ridge -= 0.09f * Mathf.Clamp01(1 - Mathf.Abs(x - 6.63f) / 0.5f) * Mathf.Clamp01(1 - Mathf.Abs(x - 6.63f) / 0.5f); var tall = ridge / 1.55f;
                var wide = Mathf.Lerp(0.5f, 1.05f, tall) * (1 + 0.25f * Noise(x * 0.9f, 2, 5)); var y = (ridge + 0.05f * Mathf.Clamp01((9.8f - x) / 0.5f)) * Round((d - 1.28f) / wide) * Round((6.6f - x) / 1.1f);
                y += Mathf.Clamp01(y) * (0.05f + 0.10f * Mathf.Max(-0.25f, Noise(x * 1.3f, d * 1.5f, 3)) + 0.03f * Noise(x * 4.1f, d * 4.1f, 8)); return (new Vector3(x, y < 0.004f ? -0.03f : y, -11.18f - d), new Vector2(x, -11.18f - d), Color.white);
            }, false, null, 0.35f); bank.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        static void Porticos()
        {
            k.Group("South_Portico"); OvalSlab("Portico_Floor", Portico, PortRx, PortRz, 0, 1.5f, mStone, mStone, 180, 360); Block("Portico_Back", -PortRx, PortRx, Low - 0.3f, -0.004f, -11.6f, -11.0f, mStone);
            // Shoulders on both sides, a flight of steps from each down to the lawn
            foreach (var s in new[] { -1, 1 })
            {
                float a = s < 0 ? -XTerrace : 5.4f, b = s < 0 ? -5.4f : XTerrace; Block("Portico_Shoulder", a, b, Low - 0.3f, 0.004f, -14.6f, -11.2f, mStone); k.Stairs("Portico_Steps", new Vector3(s * 8, Low, -17), 0, 3.4f, -Low, 2.4f, mStone);
                // Snow blown and trodden into a heap against the wall: the way down from the balcony
                if (s > 0) SnowHeap(k.Stairs("Snow_Heap", new Vector3(9.2f, 0, -11.95f), 270, 1.3f, 1.55f, 2.6f, mSnow, 0.1f));
            }
            var cols = new[] { 206f, 230f, 253.5f, 286.5f, 310f, 334f }; foreach (var d in cols) Column("South_Column", OnOval(Portico, PortRx - 0.45f, PortRz - 0.45f, d), Roof - 0.75f, 0.4f, mOut, true, 270 - d);
            OvalSlab("Portico_Roof", Portico, PortRx + 0.15f, PortRz + 0.15f, Roof + 0.008f, 0.6f, mRoofing, mOut, 180, 360); OvalSlab("Balcony", Portico, PortRx - 0.9f, PortRz - 0.9f, Up - 0.004f, 0.3f, mStone, mOut, 180, 360);
            BalconyRail();

            k.Group("North_Portico"); Floor("Porch", -8, 8, ZH + 0.2f, 17.4f, 0, mStone, mStone, 0.3f); foreach (var x in new[] { -6.6f, -2.3f, 2.3f, 6.6f }) Column("North_Column", new Vector3(x, 0, 16.4f), Roof - 0.4f, 0.42f, mOut, true); Block("North_Architrave", -7.6f, 7.6f, Roof - 0.4f, Roof + 0.2f, ZH + 0.2f, 17.2f, mOut);
        }
        /// <summary>Where the balustrade of the balcony has given way (angle): below it lies the heap of snow.</summary>
        const float RailGap0 = 338, RailGap1 = 360;
        static void BalconyRail()
        {
            float rx = PortRx - 1f, rz = PortRz - 1f; var s = new Shape(); for (var d = 183f; d < RailGap0; d += 3) { Vector3 a = OnOval(Portico, rx, rz, d, Up), b = OnOval(Portico, rx, rz, d + 3, Up), oa = OvalOut(rx, rz, d) * 0.1f, ob = OvalOut(rx, rz, d + 3) * 0.1f; Vector3 lo = Vector3.up * 0.92f, hi = Vector3.up * 1.02f; s.Flat(mTrim, a - oa + hi, b - ob + hi, b + ob + hi, a + oa + hi, Vector3.up); s.Flat(mTrim, a - oa + lo, b - ob + lo, b - ob + hi, a - oa + hi, -oa.normalized); s.Flat(mTrim, a + oa + lo, b + ob + lo, b + ob + hi, a + oa + hi, oa.normalized); Part(mTrim, a + Vector3.up * 0.46f, new Vector3(0.05f, 0.92f, 0.05f)); }
            s.Emit("Balcony_Rail", null, 0); Flush("Balcony_Balusters"); for (var d = 180f; d < RailGap0; d += 9.875f) { var m = OnOval(Portico, rx, rz, d + 4.94f, Up); k.Clip(m + Vector3.up * 1.6f, new Vector3(1.05f, 3.2f, 0.14f), YawOf(OvalOut(rx, rz, d + 4.94f))); }
        }

        // ================================================================ west wing
        static void WestWing()
        {
            k.Group("West_Outer"); const float h = WingRoof - Low - 0.004f; Cut G(float c) => Glass(c, 1.4f, 3f, 0.8f); Cut B(float c) => Broken(c, 1.4f, 3f, 0.8f);
            Long("West_N", true, WNorth, WWest - 0.2f, Low, h, Outer, new[] { (WCorrW, mOut, mWing), (-50f, mOut, mWing), (WEast + 0.2f, mOut, mPress) }, G(-59.8f), G(-56.6f), G(-48.4f), B(-43.6f), G(-41.2f)); Long("West_S", true, WSouth, WWest - 0.2f, Low, h, Outer, new[] { (WCorrW, mCabinet, mOut), (-48.1f, mWing, mOut) }, B(-58), G(-55.2f), G(-52.4f)); WX("West_S2", WSouth, -41.9f, WEast + 0.2f, Low, h, Outer, mOut, mOut);
            Long("West_W", false, WWest, WSouth, Low, h, Outer, new[] { (-4.1f, mCabinet, mOut), (WNorth, mWing, mOut) }, G(-11), B(-7.6f), G(-1.6f), B(2.6f), G(6.6f)); WZ("West_E", WEast, WSouth, -11.2f, Low, h, Outer, mOut, mWing); Long("West_E2", false, WEast, -6.8f, Low, h, Outer, new[] { (WCorrN, mOut, mWing), (WNorth, mOut, mPress) }, Way(-2, 1.8f, 2.6f), Way(4.75f, 2.2f, 2.6f));

            k.Group("West_Floors"); Rect stair = Hole(-53.85f, -50.15f, 0.15f, 7); Floor("West_Floor", WWest, WEast, WSouth, WNorth, Low, mCarpetGrey, mConcrete, 0.3f, stair); OvalSlab("Oval_Floor", Oval, OvalRx + Inner, OvalRz + Inner, Low + 0.004f, 0.31f, mCarpetOval, mConcrete);
            Floor("West_Roof", WWest - 0.2f, WEast + 0.2f, WSouth - 0.2f, WNorth + 0.2f, WingRoof, mRoofing, mCeilingLow, WingRoof - LowCeil, Ragged(HoleRoof)); OvalSlab("Oval_Roof", Oval, OvalRx + Inner, OvalRz + Inner, WingRoof + 0.004f, WingRoof - LowCeil + 0.008f, mRoofing, mCeilingLow);

            k.Group("West_Walls"); const float c = LowCeil - Low + 0.004f;
            Long("Press_S", true, WCorrN, WCorrW, Low, c, Inner, new[] { (-50f, mConcrete, mWing), (WEast, mPress, mWing) }, Way(-48.2f, 2, 2.5f), Way(-41.8f, 2, 2.5f)); WX("Corridor_S", WCorrS, -50.9f, WEast, Low, c, Inner, mWing, mOldBrick, Way(-42.3f, 2.6f, 2.6f)); Long("Corridor_W", false, WCorrW, WSouth, Low, c, Inner, new[] { (-4.1f, mWing, mCabinet), (WNorth, mWing, mWing) }, Bare(6.6f, 1.6f, 1.2f, 2f), Way(-9, 2, 2.5f), Way(-2, 2, 2.5f)); WZ("Oval_W", -50.9f, WSouth, WCorrS, Low, c, 0.24f, mOldBrick, mWing, Way(-9, 1.72f, 2.54f));
            WX("Cabinet_N", -4.1f, WWest, WCorrW, Low, c, Inner, mWing, mCabinet, Way(-58, 2.2f, 2.5f)); WZ("Press_W", -50, WCorrN, WNorth, Low, c, Inner, mPress, mWing, Way(7.9f, 1.7f, 2.4f));
            OvalWall("Oval_Office", Oval, OvalRx, OvalRz, h, Inner, mOval, mOut, Glass(0, 1.5f, 3.2f, 0.3f), Way(OvalDoor, 1.9f, 2.5f), Way(180, 1.68f, 2.5f), Broken(250, 1.4f, 3.2f, 0.8f), Glass(270, 1.5f, 3.2f, 0.8f), Broken(290, 1.4f, 3.2f, 0.8f));
            // The passage from the corridor to the slanting door of the Oval Office
            Block("Oval_Way_W", -43.95f, -43.6f, Low, LowCeil, -4.36f, WCorrS, mWing); Block("Oval_Way_E", -41, -40.65f, Low, LowCeil, -5.9f, WCorrS, mWing);

            k.Group("West_Stair"); k.Stairs("Situation_Stair", new Vector3(-52, Deep, -0.6f), 0, 3.7f, Low - Deep, 7.6f, mConcrete); Block("Situation_Landing", -53.85f, -50.15f, Deep, Low - 0.304f, 7, 8.8f, mConcrete);

            k.Group("West_Colonnade"); Colonnade(-1); Colonnade(1);
        }
        const float OvalDoor = 62;

        /// <summary>From the house down to the wing: wall on the north side, columns to the garden in the west, windows in the east.</summary>
        static void Colonnade(int s)
        {
            float a = s < 0 ? -40 : XH, b = s < 0 ? -XH : 40; const float h = WingRoof - Low - 0.004f; k.Group(s < 0 ? "West_Colonnade" : "East_Colonnade"); WX("Colonnade_N", ColN, a + (s < 0 ? 0.2f : 0.2f), b - 0.2f, Low, h, Inner, mOut, mOut, s < 0 ? System.Array.Empty<Cut>() : new[] { Way(30, 2, 2.6f), Way(37.6f, 2, 2.6f) });
            Floor("Colonnade_Floor", a, b, ColS - 0.3f, ColN, Low + 0.004f, mStone); Floor("Colonnade_Roof", a, b, ColS - 0.4f, ColN + 0.2f, WingRoof - 0.004f, mRoofing, mCeilingLow, WingRoof - LowCeil, s < 0 ? System.Array.Empty<Rect>() : Ragged(HoleColonnade));
            if (s < 0) { for (var x = -38.6f; x < -28; x += 2.6f) Column("Colonnade_Column", new Vector3(x, Low, ColS), LowCeil - Low, 0.21f, mOut); }
            else WX("Colonnade_S", ColS, a + 0.2f, b - 0.2f, Low, h, Inner, mOut, mOut, Glass(27.6f, 1.6f, 3.2f, 0.5f), Glass(30.2f, 1.6f, 3.2f, 0.5f), Glass(32.8f, 1.6f, 3.2f, 0.5f), Glass(35.4f, 1.6f, 3.2f, 0.5f), Glass(38, 1.6f, 3.2f, 0.5f));
            // Landing at the door of the house and steps down
            var x0 = s * (XH + 0.2f); var x1 = s * (XH + 1.3f); Block("Colonnade_Landing", Mathf.Min(x0, x1), Mathf.Max(x0, x1), Low, 0, ColS + 0.15f, ColN - 0.15f, mStone); k.Stairs("Colonnade_Steps", new Vector3(s * (XH + 1.3f + 2.6f), Low, (ColS + ColN) / 2), s < 0 ? 90 : 270, ColN - ColS - 0.3f, -Low, 2.6f, mStone, 0.15f); if (s < 0) { Block("Colonnade_Cheek", -XH - 2.5f, -XH - 0.2f, Low, 0, ColS - 0.15f, ColS + 0.15f, mStone, 0.03f); Block("Colonnade_Cheek_Low", -XH - 3.9f, -XH - 2.5f, Low, Low + 0.45f, ColS - 0.17f, ColS + 0.17f, mStone, 0.04f); Block("Colonnade_Coping", -XH - 2.62f, -XH - 0.2f, 0, 0.09f, ColS - 0.21f, ColS + 0.21f, mStone, 0.03f); Block("Colonnade_Pier", -XH - 0.62f, -XH - 0.2f, 0.09f, 0.95f, ColS - 0.17f, ColS + 0.17f, mStone, 0.03f); Part(mSnow, -XH - 2.5f, -XH - 0.62f, 0.09f, 0.16f, ColS - 0.17f, ColS + 0.17f); Part(mSnow, -XH - 3.86f, -XH - 2.5f, Low + 0.45f, Low + 0.53f, ColS - 0.15f, ColS + 0.15f); Flush("Cheek_Snow", false, 0.03f); }
        }

        // ================================================================ east wing
        static void EastWing()
        {
            k.Group("East_Outer"); const float h = WingRoof - Low - 0.004f; Cut G(float c) => Glass(c, 1.4f, 3f, 0.8f); Cut B(float c) => Broken(c, 1.4f, 3f, 0.8f);
            WX("East_N", ENorth, EWest - 0.2f, EEast + 0.2f, Low, h, Outer, mOut, mEastWing, G(41.8f), B(45), G(50.6f)); WX("East_S", ESouth, EWest - 0.2f, EEast + 0.2f, Low, h, Outer, mEastWing, mOut, G(41.8f), B(44.6f), G(47.4f), G(50.2f), B(53), G(55.8f)); WZ("East_E", EEast, ESouth, ENorth, Low, h, Outer, mOut, mEastWing, G(-6), B(-2.6f)); WZ("East_W", EWest, ESouth, ENorth, Low, h, Outer, mEastWing, mOut, G(-5.6f), G(-2), Way(4.75f, 2.4f, 2.7f));
            k.Group("East_Floors"); Floor("East_Floor", EWest, EEast, ESouth, ENorth, Low, mParquet, mConcrete, 0.3f, Hole(54.55f, 57.8f, 1.15f, 8.2f)); Floor("East_Roof", EWest - 0.2f, EEast + 0.2f, ESouth - 0.2f, ENorth + 0.2f, WingRoof, mRoofing, mCeilingLow, WingRoof - LowCeil);
            k.Group("East_Walls"); const float c = LowCeil - Low + 0.004f; WX("Garden_N", EMid, EWest, EEast, Low, c, Inner, mEastWing, mEastWing, Bare(47.2f, 1.7f, 1.2f, 1.9f), Way(44, 2.4f, 2.6f), Way(51.4f, 2, 2.6f)); WZ("Cloak_E", 48, EMid, ENorth, Low, c, Inner, mEastWing, mEastWing, Way(5.4f, 2, 2.5f)); WZ("Stair_W", EStair, EMid, ENorth, Low, c, Inner, mBunker, mEastWing, Way(9, 1.6f, 2.4f));
            k.Group("Theatre"); Floor("Theatre_Floor", 28, 40, ColN, 13, Low + 0.004f, mCarpetRed); Floor("Theatre_Roof", 27.8f, 40.2f, ColN, 13.2f, WingRoof - 0.008f, mRoofing, mCeilingLow, WingRoof - LowCeil); WX("Theatre_N", 13, 27.8f, 40.2f, Low, h, Outer, mOut, mTheatre, new Cut { C = 34, W = 1.4f, H = 1.5f, Sill = 0.8f, Kind = Gap.Hatch }); WZ("Theatre_W", 28, ColN, 13, Low, h, Outer, mTheatre, mOut); WZ("Theatre_E", 40, ENorth, 13, Low, h, Outer, mOut, mTheatre); WX("Theatre_S", ColN + 0.17f, 28.2f, 39.8f, Low, c, 0.04f, mTheatre, mTheatre, Way(30, 2.02f, 2.62f), Way(37.6f, 2.02f, 2.62f)); WZ("Theatre_E1", 39.77f, ColN + 0.2f, ENorth, Low, c, 0.06f, mTheatre, mTheatre);
        }

        // ================================================================ below
        static void Bunker()
        {
            k.Group("Bunker"); const float c = DeepCeil - Deep + 0.3f; Floor("Bunker_Floor", EWest - 0.2f, EEast + 0.2f, ESouth - 0.2f, 8.4f, Deep, mConcrete); Floor("Bunker_Ceiling", EWest, EEast, ESouth, 6, DeepCeil + 0.3f, mConcrete, mBunker, 0.3f, Hole(54.55f, 57.8f, 0.3f, 6));
            WX("Bunker_S", ESouth, EWest - 0.2f, EEast + 0.2f, Deep, c, Outer, mBunker, mBunker, Hatch(44.6f)); WX("Bunker_N", 6, EWest - 0.2f, EStair, Deep, c, Outer, mBunker, mBunker); WZ("Bunker_W", EWest, ESouth, 6, Deep, c, Outer, mBunker, mBunker, Way(-4, 2.2f, 2.4f)); WZ("Bunker_E", EEast, ESouth, 8.4f, Deep, Low - Deep - 0.304f, Outer, mBunker, mBunker, Hatch(-3.6f)); WZ("Bunker_Stair_W", EStair, 0.6f, 8.4f, Deep, Low - Deep - 0.304f, Inner, mBunker, mBunker);
            WZ("Bunker_Mid", 49.4f, ESouth, 6, Deep, c - 0.3f, Inner, mBunker, mBunker, Way(-4.6f, 2.4f, 2.5f), Way(3, 2.4f, 2.5f)); k.Stairs("Bunker_Stair", new Vector3(56.17f, Deep, 0.6f), 0, 3.25f, Low - Deep, 7.6f, mConcrete); Block("Bunker_Landing", 54.55f, 57.8f, Deep, Low - 0.304f, 8.2f, 9.8f, mConcrete);
            Block("Bunker_Lintel", 54.55f, 57.8f, DeepCeil, Low - 0.304f, 0.18f, 0.33f, mBunker);
            Chamber("Pump_Room", 41.6f, 48.4f, -14, ESouth - 0.2f, mBunker, 1); Chamber("Shaft", EEast + 0.2f, 64, -7.4f, 0.4f, mBunker, 4);
        }
        /// <summary>A dark room behind a hole in the wall, where the undead come from. open = the side without a wall of its own: 1 north, 2 south, 3 east, 4 west.</summary>
        static void Chamber(string n, float x0, float x1, float z0, float z1, Material m, int open)
        {
            const float h = DeepCeil - Deep; Floor(n + "_Floor", x0, x1, z0, z1, Deep, mConcrete); Floor(n + "_Ceiling", x0, x1, z0, z1, DeepCeil + 0.3f, m);
            if (open != 1) Block(n + "_N", x0 - 0.2f, x1 + 0.2f, Deep, Deep + h, z1, z1 + 0.2f, m); if (open != 2) Block(n + "_S", x0 - 0.2f, x1 + 0.2f, Deep, Deep + h, z0 - 0.2f, z0, m); if (open != 3) Block(n + "_E", x1, x1 + 0.2f, Deep, Deep + h, z0, z1, m); if (open != 4) Block(n + "_W", x0 - 0.2f, x0, Deep, Deep + h, z0, z1, m);
        }
        static void SituationRoom()
        {
            k.Group("Situation"); const float c = DeepCeil - Deep + 0.3f; Floor("Situation_Floor", WWest - 0.2f, -47.8f, WSouth - 0.2f, 8.8f, Deep, mCarpetGrey); Floor("Situation_Ceiling", WWest, -48, WSouth, -1, DeepCeil + 0.3f, mConcrete, mCeilingLow);
            WX("Situation_N", -1, WWest - 0.2f, -47.8f, Deep, Low - Deep - 0.304f, Inner, mConcrete, mSituation, Way(-52, 2.4f, 2.5f)); WX("Situation_S", WSouth, WWest - 0.2f, -47.8f, Deep, c, Outer, mSituation, mConcrete, Hatch(-51)); WZ("Situation_W", WWest, WSouth, -1, Deep, c, Outer, mSituation, mConcrete, Hatch(-9.6f)); WZ("Situation_E", -48, WSouth, -1, Deep, c, Outer, mConcrete, mSituation, Way(-6, 2.2f, 2.4f));
            WZ("Situation_Stair_W", -54, -0.85f, 8.9f, Deep, Low - Deep - 0.304f, Inner, mConcrete, mConcrete); WZ("Situation_Stair_E", -50, -0.85f, 8.9f, Deep, Low - Deep - 0.304f, Inner, mConcrete, mConcrete);
            Chamber("Server_Room", -54.4f, -47.8f, -19, WSouth - 0.2f, mTunnel, 1); Chamber("Cable_Room", -68, WWest - 0.2f, -13, -5.6f, mTunnel, 3);
        }
        /// <summary>From the bunker west at z -4, round the vault on its north side at z 5, on to the situation room at z -6. 3 m wide.</summary>
        static void TunnelAndVault()
        {
            k.Group("Tunnel"); const float h = DeepCeil - Deep, t = Inner, o = 1.5f + t / 2;
            void Lane(string n, float x0, float x1, float z0, float z1, Material floor) { Floor(n + "_Floor", x0, x1, z0, z1, Deep, floor); Floor(n + "_Ceiling", x0, x1, z0, z1, DeepCeil + 0.3f, mTunnel); }
            Lane("TunnelE", 12.2f, 39.8f, -5.8f, -2.2f, mConcrete); Lane("TunnelNE", 12.2f, 15.8f, -2.2f, 3.2f, mConcrete); Lane("TunnelN", -15.8f, 15.8f, 3.2f, 8.6f, mDirt); Lane("TunnelNW", -15.8f, -12.2f, -4.2f, 3.2f, mConcrete); Lane("TunnelW", -47.8f, -12.2f, -7.8f, -4.2f, mConcrete);
            var m = mTunnel; var br = mOldBrick; WX("Tunnel_E_N", -4 + o, 14 + o - t / 2, 39.8f, Deep, h, t, m, m, Way(27, 2, 2.4f)); WX("Tunnel_E_S", -4 - o, 14 - o - t / 2, 39.8f, Deep, h, t, m, m); WZ("Tunnel_NE_E", 14 + o, -4 + o - t / 2, 5 + o + t / 2, Deep, h, t, br, br); WZ("Tunnel_NE_W", 14 - o, -4 - o, 5 - o + t / 2, Deep, h, t, br, br);
            WX("Tunnel_N_N", 5 + o, -14 - o, 14 + o, Deep, h, t, br, br, Way(-8, 2.2f, 2.4f), Way(8, 2.2f, 2.4f)); WX("Tunnel_N_S", 5 - o, 7.9f, 14 - o + t / 2, Deep, h, t, br, br); WX("Tunnel_N_S2", 5 - o, -14 + o - t / 2, -7.9f, Deep, h, t, br, br);
            WZ("Tunnel_NW_W", -14 - o, -6 + o - t / 2, 5 + o, Deep, h, t, br, br); WZ("Tunnel_NW_E", -14 + o, -6 - o, 5 - o + t / 2, Deep, h, t, br, br); WX("Tunnel_W_N", -6 + o, -47.8f, -14 - o + t / 2, Deep, h, t, m, m, Way(-32, 2, 2.4f)); WX("Tunnel_W_S", -6 - o, -47.8f, -14 + o + t / 2, Deep, h, t, m, m);
            // Alcoves: 1.7 deep. In the brick part they are bricked-up cellars of the first house
            void Alcove(float x, float z, Material a, float w) { Block("Alcove_Back", x - w / 2 - 0.2f, x + w / 2 + 0.2f, Deep, DeepCeil, z + 1.7f, z + 1.9f, a); foreach (var s in new[] { -1, 1 }) Block("Alcove_Side", x + s * (w / 2 + 0.1f) - 0.1f, x + s * (w / 2 + 0.1f) + 0.1f, Deep, DeepCeil, z, z + 1.7f, a); if (z < 5) { Floor("Alcove_Floor", x - w / 2, x + w / 2, z - 0.3f, z + 1.7f, Deep, mConcrete); Floor("Alcove_Ceiling", x - w / 2, x + w / 2, z - 0.3f, z + 1.7f, DeepCeil + 0.3f, a); } }
            Alcove(-8, 5 + 1.8f, br, 2.2f); Alcove(8, 5 + 1.8f, br, 2.2f); Alcove(27, -4 + 1.8f, m, 2); Alcove(-32, -6 + 1.8f, m, 2);

            k.Group("Vault"); Floor("Vault_Floor", -8.2f, 8.2f, -9.4f, 3.2f, Deep, mDirt); Floor("Vault_Ceiling", -8.2f, 8.2f, -9.4f, 3.2f, DeepCeil + 0.3f, br);
            WX("Vault_N", 3.25f, -8.2f, 8.2f, Deep, h, 0.5f, br, br, Way(0, 2.6f, 2.5f)); WX("Vault_S", -9.2f, -8.2f, 8.2f, Deep, h, Outer, br, br, Way(0, 2.2f, 2.4f)); WZ("Vault_E", 8, -9.4f, 3, Deep, h, Outer, br, br, Hatch(-4.6f)); WZ("Vault_W", -8, -9.4f, 3, Deep, h, Outer, br, br, Hatch(-1.6f));
            foreach (var x in new[] { -3.6f, 3.6f }) foreach (var z in new[] { -0.2f, -6 }) Block("Vault_Pier", x - 0.4f, x + 0.4f, Deep, DeepCeil, z - 0.4f, z + 0.4f, br, 0.03f); Chamber("Cellar_E", 8.2f, 12.1f, -9.2f, 1.4f, br, 4); Chamber("Cellar_W", -12.1f, -8.2f, -7.4f, 2.4f, br, 3);

            // The walled-in room of 1814 and its forgotten stair to the lawn
            k.Group("Oath_Room"); Floor("Oath_Floor", -6.2f, 6.4f, -20.8f, -9.4f, Deep, mDirt); Floor("Oath_Ceiling", -6.2f, 6.4f, -20.8f, -9.4f, DeepCeil + 0.3f, br); WZ("Oath_W", -6.2f, -20.8f, -9.4f, Deep, h, Outer, br, br); WZ("Oath_E", 6.2f, -20.8f, -9.4f, Deep, h, Outer, br, br, Way(-18.6f, 2, 2.4f)); WX("Oath_S", -20.8f, -6.4f, 6.4f, Deep, h, Outer, br, br);
            Floor("Passage_Floor", 6.4f, 16.6f, -20, -17.2f, Deep, mDirt); Floor("Passage_Ceiling", 6.4f, 10.4f, -20, -17.2f, Low - 0.3f, br, br, 0.3f); WX("Passage_S", -19.95f, 6.4f, 16.2f, Deep, Low - Deep, Inner, br, br); WX("Passage_N", -17.25f, 6.4f, 16.2f, Deep, Low - Deep, Inner, br, br); k.Stairs("Passage_Stair", new Vector3(8.4f, Deep, -18.6f), 90, 2.4f, Low - Deep, 7.6f, mStone);
            for (var x = 10.4f; x < 16; x += 0.14f) Part(mIron, x - 0.01f, x + 0.01f, Low, Low + 1.05f, -20.05f, -20.03f); Part(mIron, 10.36f, 16.1f, Low + 1.02f, Low + 1.07f, -20.07f, -20.01f); for (var z = -20f; z < -17.2f; z += 0.14f) Part(mIron, 10.35f, 10.37f, Low, Low + 1.05f, z - 0.01f, z + 0.01f); Part(mIron, 10.33f, 10.39f, Low + 1.02f, Low + 1.07f, -20.05f, -17.2f); Flush("Areaway_Rail"); Clip(10.36f, 16.1f, Low, Low + 1.07f, -20.08f, -20f); Clip(10.32f, 10.4f, Low, Low + 1.07f, -20.05f, -17.2f);
        }

        // ================================================================ ground outside
        static void Land()
        {
            k.Group("Ground"); Rect house = Hole(-XH, XH, -ZH, ZH), west = Hole(WWest + 0.1f, WEast - 0.1f, WSouth + 0.1f, WNorth - 0.1f), east = Hole(EWest + 0.1f, EEast - 0.1f, ESouth + 0.1f, ENorth - 0.1f), pit = Hole(10.4f, 16, -19.8f, -17.4f);
            Rect lawn = Hole(-XLawn - 0.3f, XLawn + 0.3f, ZLawn - 0.3f, ZTerrace + 0.1f), rose = Hole(WEast, -XH, -ZH, ColS - 0.3f);
            Floor("Far_Ground", -80, 80, -80, 50, Low, mSnow, mSnow, 0.3f, house, west, east, lawn, rose, Hole(-39.9f, -24, 2.7f, 6.5f), Hole(24, 40, 2.7f, 13)); Floor("Lawn_Ground", lawn.xMin, lawn.xMax, lawn.yMin, lawn.yMax, Low, mSnow, mSnow, 0.3f, pit); Floor("Rose_Ground", WEast, -XH, -ZH, ColS - 0.3f, Low, mSnow, mSnow);
            // Terraces in front of the south windows, one storey of steps above the lawn: only the undead walk there
            foreach (var s in new[] { -1, 1 }) { float a = s < 0 ? -XLawn - 0.2f : XTerrace, b = s < 0 ? -XTerrace : XLawn + 0.2f; Block("Terrace", a, b, Low - 0.2f, 0, ZTerrace, -ZH - 0.2f, mSnow, 0.03f); Block("Terrace_Hedge", a + 0.1f, b - 0.1f, 0, 1.2f, ZTerrace + 0.1f, ZTerrace + 0.8f, mHedge, 0.12f); Block("Terrace_Hedge_Side", s * (XTerrace + 0.45f) - 0.35f, s * (XTerrace + 0.45f) + 0.35f, 0, 1.2f, ZTerrace + 0.8f, -ZH - 0.2f, mHedge, 0.12f); Part(mSnow, a + 0.06f, b - 0.06f, 1.18f, 1.27f, ZTerrace + 0.06f, ZTerrace + 0.84f); Part(mSnow, s * (XTerrace + 0.45f) - 0.39f, s * (XTerrace + 0.45f) + 0.39f, 1.185f, 1.275f, ZTerrace + 0.8f, -ZH - 0.2f); }
            Flush("Terrace_Snow", false, 0.04f, 0.3f); Block("Forecourt", -XH - 2.2f, XH + 2.2f, Low - 0.2f, -0.004f, ZH + 0.2f, 40, mSnow, 0.03f);

            k.Group("Lawn"); Fence(true, ZLawn, -XLawn, XLawn, Low, new[] { -11f, 10 }); Fence(false, -XLawn, ZLawn, ZTerrace, Low, new[] { -30f }); Fence(false, XLawn, ZLawn, ZTerrace, Low, new[] { -36f }); Fence(true, -ZH, WEast + 0.1f, -XH - 0.2f, Low, new[] { -36f, -28 });
k.Prop("Fountain", new Vector3(0, Low, -34));
        }
        /// <summary>Clipped hedge on a stone foot, with holes the undead climb through.</summary>
        static void Fence(bool alongX, float at, float a, float b, float y, float[] holes)
        {
            var cuts = new List<Cut>(); foreach (var c in holes) cuts.Add(Hatch(c, 1.4f, 1.5f, 0.8f)); Straight("Hedge", alongX, at, a, b, y, 2.7f, 0.46f, mHedge, mHedge, cuts.ToArray()); PartOn(mSnow, alongX, a - 0.02f, b + 0.02f, y + 2.68f, y + 2.78f, at - 0.29f, at + 0.29f); Flush("Hedge_Snow", false, 0.04f, 0.3f);
            var up = On(alongX, (a + b) / 2, y + 2.7f + 5, at); k.Clip(up, alongX ? new Vector3(b - a, 10, 0.4f) : new Vector3(0.4f, 10, b - a));
        }
    }
}
