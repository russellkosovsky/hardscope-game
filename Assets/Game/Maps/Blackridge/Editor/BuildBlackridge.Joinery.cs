using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>What the walls are finished with: casings, windows, skirtings, balcony, railings, roofs.</summary>
    public static partial class BuildBlackridge
    {
        static void Joinery()
        {
            k.Group("Joinery"); Casings(mTrim); Flush("Casings");
            // Windows. Barrier openings stay empty: the mode boards them up.
            var s = 1; foreach (var x in new[] { -10.2f, -7.4f, -4.6f, 5.6f, 8.4f, 11.2f }) Window(true, ZNorth, x, 0.9f, 1.3f, 2.2f, 3, 6, 1, s++); foreach (var z in new[] { 2.4f, 5.2f, 8f }) Window(false, XCourt, z, 0.9f, 1.3f, 2.2f, 3, 6, 1, s++); Flush("Windows_G");
            foreach (var x in new[] { -14f, -10.2f, -7.4f, -4.6f, 8.4f, 11.4f, 14.4f }) Window(true, ZNorth, x, Up + 0.9f, 1.2f, 2f, 3, 6, 1, s++, 0.35f, false); foreach (var x in new[] { 1.6f, 5.4f, 9.6f, 13f }) Window(true, ZSouth, x, Up + 0.9f, 1.2f, 2f, 3, 6, -1, s++, 0.45f, false); Window(false, XWest, -2, Up + 0.9f, 1.2f, 2, 3, 6, -1, s++, 0.5f, false); Window(false, XKitchen, -2, Up + 0.9f, 1.2f, 2, 3, 6, 1, s++, 0.4f, false);
            foreach (var x in new[] { -14.2f, -11.35f, -8.45f, -5.55f, -2.55f }) Window(true, ZSouth, x, Up + 2, 0.8f, 0.7f, 2, 2, -1, s++, 0.4f); Window(true, ZSouth, -18.1f, 2.9f, 1.4f, 2.8f, 3, 8, -1, s++, 0.3f); Flush("Windows_U");
            Window(true, ZMorgueN, -15.4f, 2.4f, 1.6f, 0.7f, 4, 2, 1, s++, 0.3f); Window(false, XMorgueW, 16.6f, 2.4f, 1.6f, 0.7f, 4, 2, -1, s++, 0.3f); Window(false, XBoilerW, 1.4f, Low + 3.2f, 1.8f, 0.8f, 5, 2, -1, s++, 0.5f); Window(false, XBoilerW, 8f, Low + 3.2f, 1.8f, 0.8f, 5, 2, -1, s++, 0.5f); Flush("Windows_W");

            k.Group("Trim"); const float g = CeilG; Trim(-15.6f, -1, -12.84f, -3.84f, 0, g, mSkirt, 0.2f, mTrim); Trim(-15.6f, -1, -3.6f, -0.4f, 0, g, mSkirt, 0.2f, mTrim); Trim(-15.6f, -12.4f, -0.4f, 10.2f, 0, g, mSkirt, 0.2f, mTrim); Trim(-0.6f, 15.4f, -12.84f, -0.4f, 0, g, mSkirt, 0.26f, mTrim, 0.16f); Trim(-20.2f, -16, -12.84f, -3.84f, 0, 9, mSkirt, 0.2f, null); Flush("Trim_G");
            Trim(-15.6f, 19, -3.6f, -0.4f, Up, CeilU, mSkirt, 0.2f, mTrim); Trim(-0.6f, 7.42f, -12.84f, -3.84f, Up, CeilU, mSkirt, 0.2f, mTrim); Trim(-12.6f, -5.3f, -6.4f, -3.84f, Up, CeilU, mSkirt, 0.2f, null); Trim(-15.6f, -1, -9.2f, -6.6f, Up, CeilU, mSkirt, 0.16f, null); Flush("Trim_U");
            TheatreJoinery(); BalconyWork();
            // Stair hall: strings, handrail, a guard round the well, radiator and window seat on the half landing.
            k.Group("Stair_Work"); Railing("Rail_1", 0.95f, 0.13f, mIron, new Vector3(-18.24f, 0.1f, -6.05f), new Vector3(-18.24f, 2.05f, -9.15f)); Railing("Rail_2", 0.95f, 0.13f, mIron, new Vector3(-17.96f, 2.1f, -9.15f), new Vector3(-17.96f, 4f, -6.05f)); Railing("Rail_3", 1f, 0.13f, mIron, new Vector3(-20.15f, Up, -6f), new Vector3(-18f, Up, -6f)); Railing("Rail_4", 0.95f, 0.13f, mIron, new Vector3(-20.15f, 2f, -11.18f), new Vector3(-16.05f, 2f, -11.18f)); k.Clip(new Vector3(-18.1f, 4.9f, -11.24f), new Vector3(4.2f, 5.9f, 0.08f)); k.Clip(new Vector3(-19.1f, Up + 0.55f, -6.02f), new Vector3(2.2f, 1.1f, 0.08f)); P("Radiator", -20.1f, 0, -5f, 90, 1, false); P("DebrisHeap", -16.8f, 1.95f, -10.4f, 0, 0.22f, false); P("WoodBench", -19.4f, 2f, -10.85f, 0, 0.9f);
        }

        static void BalconyWork()
        {
            k.Group("Balcony_Work"); var b = Balcony; float x0 = b.xMin, x1 = b.xMax, z = b.yMax, y = Up;
            void Balusters(float ax, float az, float bx, float bz) { var n = Mathf.RoundToInt(Vector2.Distance(new(ax, az), new(bx, bz)) / 0.24f); for (var i = 0; i < n; i++) { var t = (i + 0.5f) / n; float x = Mathf.Lerp(ax, bx, t), zz = Mathf.Lerp(az, bz, t); Part(mStone, new Vector3(x, y + 0.45f, zz), new Vector3(0.09f, 0.66f, 0.09f)); Part(mStone, new Vector3(x, y + 0.40f, zz), new Vector3(0.13f, 0.2f, 0.13f)); } Part(mStone, Mathf.Min(ax, bx) - 0.1f, Mathf.Max(ax, bx) + 0.1f, y, y + 0.12f, Mathf.Min(az, bz) - 0.1f, Mathf.Max(az, bz) + 0.1f); Part(mStone, Mathf.Min(ax, bx) - 0.13f, Mathf.Max(ax, bx) + 0.13f, y + 0.78f, y + 0.92f, Mathf.Min(az, bz) - 0.13f, Mathf.Max(az, bz) + 0.13f); }
            Balusters(x0 + 0.14f, z - 0.14f, x1 - 0.14f, z - 0.14f); Balusters(x0 + 0.14f, 0.05f, x0 + 0.14f, z - 0.14f); Balusters(x1 - 0.14f, 0.05f, x1 - 0.14f, z - 0.14f);
            // The cage that kept patients in: flat iron from the balustrade to the roof, some of it bent or gone.
            var r = new System.Random(4); for (var x = x0 + 0.14f; x < x1; x += 0.13f) if (r.NextDouble() > 0.05) Part(mIron, new Vector3(x, y + 2.08f, z - 0.14f), new Vector3(0.012f, 2.34f, 0.026f), Quaternion.Euler(0, 0, r.NextDouble() < 0.06 ? Rnd(r, -4, 4) : 0)); foreach (var x in new[] { x0 + 0.14f, x1 - 0.14f }) for (var zz = 0.1f; zz < z - 0.2f; zz += 0.13f) Part(mIron, new Vector3(x, y + 2.08f, zz), new Vector3(0.026f, 2.34f, 0.012f)); foreach (var yy in new[] { 1.6f, 2.5f }) { Part(mIron, x0 + 0.1f, x1 - 0.1f, y + yy - 0.02f, y + yy + 0.02f, z - 0.16f, z - 0.12f); foreach (var x in new[] { x0 + 0.14f, x1 - 0.14f }) Part(mIron, x - 0.02f, x + 0.02f, y + yy - 0.02f, y + yy + 0.02f, 0, z - 0.14f); }
            foreach (var x in new[] { -2.2f, 0.6f, 3.4f, 6.2f }) { Lathe("Column", new Vector3(x, 0, 2.12f), mStone, SurfaceType.Concrete, 20, P2(0, 0), P2(0.27f, 0), P2(0.27f, 0.12f), P2(0.24f, 0.16f), P2(0.24f, 0.22f), P2(0.19f, 0.27f), P2(0.185f, 1.6f), P2(0.16f, 3.3f), P2(0.2f, 3.34f), P2(0.2f, 3.4f), P2(0.27f, 3.52f), P2(0.27f, 3.72f)); Part(mIron, new Vector3(x, y + 2.1f, z - 0.14f), new Vector3(0.06f, 2.4f, 0.06f)); }
            Part(mStone, x0 - 0.05f, x1 + 0.05f, Up - 0.42f, Up - 0.26f, 1.86f, 2.38f); Part(mStone, x0 - 0.12f, x1 + 0.12f, Up - 0.1f, Up - 0.02f, 0, z + 0.12f); Flush("Balcony", false, 0.008f, 0.35f);
            // Balcony roof: leaded, with a timber fascia and a row of drops, some of them missing.
            foreach (var (fx0, fx1, fz0, fz1) in new[] { (x0 - 0.26f, x1 + 0.26f, z + 0.29f, z + 0.34f), (x0 - 0.26f, x0 - 0.2f, 0f, z + 0.3f), (x1 + 0.2f, x1 + 0.26f, 0f, z + 0.3f) }) { Part(mTrim, fx0, fx1, 7.0f, 7.33f, fz0, fz1); Part(mTrim, fx0 - 0.02f, fx1 + 0.02f, 7.27f, 7.36f, fz0 - 0.02f, fz1 + 0.03f); } for (var x = x0 - 0.2f; x < x1 + 0.2f; x += 0.16f) if (r.NextDouble() > 0.08) Part(mTrim, new Vector3(x, 6.94f, z + 0.315f), new Vector3(0.07f, 0.13f, 0.035f)); Flush("Balcony_Fascia", false, 0.004f);
            // String course and eaves round the main block; stone corners.
            foreach (var (a0, a1) in new[] { (-12f, x0), (x1, 19.5f) }) Part(mStone, a0, a1, Up - 0.12f, Up + 0.06f, 0, 0.07f); Part(mStone, -20.7f, 19.5f, Up - 0.12f, Up + 0.06f, -13.31f, -13.24f); Part(mStone, -16.1f, 19.6f, Eaves - 0.36f, Eaves, 0, 0.14f); Part(mStone, -20.8f, 19.6f, Eaves - 0.36f, Eaves, -13.4f, -13.24f); Part(mStone, -12f, 19.4f, 0, 0.55f, 0, 0.05f); foreach (var x in new[] { -0.8f, 12.9f }) if (x < x0 || x > x1) for (var i = 0; i < 20; i++) Part(mStone, x - (i % 2 == 0 ? 0.26f : 0.17f), x + (i % 2 == 0 ? 0.26f : 0.17f), i * 0.395f, i * 0.395f + 0.38f, 0, 0.045f); Flush("Stonework", false, 0.01f, 0.25f);
            foreach (var x in new[] { -11.7f, 7.1f }) { k.Pipe("Downpipe", 0.055f, mLead, false, new Vector3(x, Eaves - 0.2f, 0.3f), new Vector3(x, Eaves - 0.6f, 0.12f), new Vector3(x, 0.3f, 0.12f), new Vector3(x, 0.08f, 0.3f)); }
        }

        static void TheatreJoinery()
        {
            k.Group("Theatre_Work"); var half = 180f / Faces; var r = new System.Random(9);
            for (var i = 0; i < Faces; i++) { var a = (i + 0.5f) * 360f / Faces; var q = Quaternion.Euler(0, YawOut(a), 0); if (i != 7 && i != 8) Part(mTrim, Polar(7.86f, a, DrumTop / 2 + 2.7f), new Vector3(0.24f, DrumTop - 5.4f, 0.16f), q); Part(mStone, Polar(8.38f, a, DrumTop / 2), new Vector3(0.5f, DrumTop, 0.22f), q); }
            for (var i = 0; i < Faces; i++) { var a = i * 360f / Faces; var q = Quaternion.Euler(0, YawOut(a), 0); Part(mTrim, Polar(7.74f, a, DrumTop - 0.2f), new Vector3(3.14f, 0.4f, 0.12f), q); Part(mStone, Polar(8.26f, a, DrumTop - 0.22f), new Vector3(3.36f, 0.44f, 0.16f), q); Part(mStone, Polar(8.24f, a, Up), new Vector3(3.3f, 0.2f, 0.1f), q); }
            // Tall round-room windows, glazing bars drawn in their own plane.
            for (var i = 0; i < Faces; i += 2)
            {
                if (i == 12) continue; var a = i * 360f / Faces; var q = Quaternion.Euler(0, YawOut(a), 0); var c = Polar(8f, a, 6.4f); Vector3 W(float x, float y, float d = 0) => c + q * new Vector3(x, y, d);
                foreach (var x in new[] { -0.57f, 0.57f }) Part(mSash, W(x, 0), new Vector3(0.06f, 2.4f, 0.08f), q); foreach (var y in new[] { -1.17f, 0f, 1.17f }) Part(mSash, W(0, y), new Vector3(1.2f, 0.06f, 0.08f), q); Part(mSash, W(0, 0), new Vector3(0.025f, 2.4f, 0.04f), q); foreach (var y in new[] { -0.6f, 0.6f }) Part(mSash, W(0, y), new Vector3(1.2f, 0.025f, 0.04f), q); Part(mStone, W(0, -1.26f, 0.25f), new Vector3(1.5f, 0.14f, 0.24f), q); Part(mStone, W(0, 1.32f, 0.21f), new Vector3(1.6f, 0.26f, 0.06f), q); Part(mTrim, W(0, -1.24f, -0.22f), new Vector3(1.4f, 0.06f, 0.1f), q);
                for (var x = 0; x < 2; x++) for (var y = 0; y < 4; y++) if (r.NextDouble() > 0.35) { float u = -0.54f + x * 0.54f, v = -1.14f + y * 0.57f; Tri(mGlass, W(u, v), W(u, v + 0.57f), W(u + 0.54f, v + 0.57f)); Tri(mGlass, W(u, v), W(u + 0.54f, v + 0.57f), W(u + 0.54f, v)); }
            }
            // The way in: capped and posted panelling where the stands are cut, and proper linings in the two doorways.
            for (var t = 0; t < 4; t++) foreach (var s in new[] { -1, 1 }) { float r0 = PitR + t * 0.55f, x1 = Drum.x - r0, x0 = x1 - 0.55f, y = TierY[t] + 0.1f, z0 = Drum.z + s * (CutHalf - 0.03f), z1 = Drum.z + s * (CutHalf + 0.33f); Part(mSkirt, x0 - 0.02f, x1 + 0.05f, y, y + 0.055f, Mathf.Min(z0, z1), Mathf.Max(z0, z1)); Part(mSkirt, x1 - 0.06f, x1 + 0.05f, 0, y + 0.2f, Drum.z + s * (CutHalf - 0.035f), Drum.z + s * (CutHalf + 0.07f)); Part(mSkirt, x0, x1, 0, 0.16f, Drum.z + s * (CutHalf - 0.02f), Drum.z + s * CutHalf); Part(mSkirt, x0, x1, y - 0.16f, y - 0.1f, Drum.z + s * (CutHalf - 0.015f), Drum.z + s * CutHalf); }
            foreach (var (i, y0, h) in new[] { (8, 0f, 2.5f), (12, Up, 2.4f) }) { var a = i * 360f / Faces; var q = Quaternion.Euler(0, YawOut(a), 0); var c = Polar(8f, a, y0); foreach (var s in new[] { -1, 1 }) { Part(mTrim, c + q * new Vector3(s * 0.99f, h / 2, 0), new Vector3(0.02f, h, 0.42f), q); foreach (var d in new[] { -0.215f, 0.215f }) Part(d > 0 && i == 8 ? mStone : mTrim, c + q * new Vector3(s * 1.06f, h / 2, d), new Vector3(0.14f, h, 0.035f), q); } Part(mTrim, c + q * new Vector3(0, h - 0.01f, 0), new Vector3(2, 0.02f, 0.42f), q); foreach (var d in new[] { -0.215f, 0.215f }) Part(d > 0 && i == 8 ? mStone : mTrim, c + q * new Vector3(0, h + 0.08f, d), new Vector3(2.34f, 0.16f, 0.045f), q); }
            Flush("Theatre");
            // Standing rails on every tier, iron stanchions, and the gallery balustrade.
            var rails = new List<Vector3[]>(); Vector3[] Arc(float rad, float y, float a, float b, int n) => Enumerable.Range(0, n + 1).Select(i => Polar(rad, Mathf.Lerp(a, b, i / (float)n), y)).ToArray();
            for (var t = 1; t < 4; t++) { var rad = PitR + t * 0.55f + 0.03f; var gap = Mathf.Asin((CutHalf + 0.3f) / rad) * Mathf.Rad2Deg; var e = t < 3 ? Mathf.Asin(1.2f / rad) * Mathf.Rad2Deg : 0; var y = TierY[t] + 0.78f; if (t < 3) { rails.Add(Arc(rad, y, 180 + gap, 360 - e, 22)); rails.Add(Arc(rad, y, e, 180 - gap, 22)); } else rails.Add(Arc(rad, y, 180 + gap, 540 - gap, 44)); for (var a = 180 + gap; a <= 540 - gap; a += 14) { var m = Mathf.DeltaAngle(0, a); if (Mathf.Abs(m) < e) continue; Part(mIron, Polar(rad, a, TierY[t] + 0.39f), new Vector3(0.022f, 0.78f, 0.022f), Quaternion.Euler(0, YawOut(a), 0)); } }
            rails.Add(Arc(GalleryR + 0.1f, Up + 0.98f, 180 + StairLow + 6, 540 - StairLow - 6, 60).Select((p, i) => p).ToArray()); k.Pipes("Theatre_Rails", 0.022f, mSteel, false, 8, rails.ToArray());
            for (var a = 180 + StairLow + 6; a <= 540 - StairLow - 6; a += 3.2f) { var away = Mathf.Min(a - 180, 540 - a); var foot = away < StairHigh ? 3.15f : Up; Part(mIron, Polar(GalleryR + 0.1f, a, (foot + Up + 0.98f) / 2), new Vector3(0.016f, Up + 0.98f - foot, 0.016f), Quaternion.Euler(0, YawOut(a), 0)); } Flush("Theatre_Iron", false, 0);
            k.Collision("Gallery_Guard", MapKit.RingTris(Drum, GalleryR + 0.05f, GalleryR + 0.13f, Up, Up + 1f, 180 + StairHigh, 540 - StairHigh, 40), mIron, Layers.PlayerClip);
        }

        /// <summary>One flat piece of roof: eaves from a to b, ridge from d to c. Courses run level because the UVs follow the slope.</summary>
        static void RoofFace(string n, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Material m, SurfaceType? hit = null)
        {
            var u = (b - a).normalized; var nrm = Vector3.Cross(d - a, b - a).normalized; if (nrm.y < 0) nrm = -nrm; var v = Vector3.Cross(u, nrm).normalized; if (v.y < 0) v = -v; var p = new[] { a, b, c, d }; Vector2 U(Vector3 x) => new(Vector3.Dot(x, u), Vector3.Dot(x, v));
            var flip = Vector3.Dot(Vector3.Cross(b - a, c - a), nrm) < 0; var t = flip ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }; var mesh = new Mesh { vertices = p, normals = Enumerable.Repeat(nrm, 4).ToArray(), uv = p.Select(U).ToArray(), triangles = t }; mesh.RecalculateTangents(); mesh.RecalculateBounds(); Unwrapping.GenerateSecondaryUVSet(mesh); var g = k.Raw(n, mesh, new[] { m }, default, hit, 0.3f); g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
        }
        static void Hip(string n, float x0, float x1, float z0, float z1, float y, float rise, float inset)
        {
            var alongX = x1 - x0 > z1 - z0; Vector3 a = new(x0, y, z0), b = new(x1, y, z0), c = new(x1, y, z1), d = new(x0, y, z1), p, q; if (alongX) { var m = (z0 + z1) / 2; p = new Vector3(x0 + inset, y + rise, m); q = new Vector3(x1 - inset, y + rise, m); RoofFace(n, a, b, q, p, mSlate); RoofFace(n, c, d, p, q, mSlate); RoofFace(n, d, a, p, p, mSlate); RoofFace(n, b, c, q, q, mSlate); }
            else { var m = (x0 + x1) / 2; p = new Vector3(m, y + rise, z0 + inset); q = new Vector3(m, y + rise, z1 - inset); RoofFace(n, b, c, q, p, mSlate); RoofFace(n, d, a, p, q, mSlate); RoofFace(n, a, b, p, p, mSlate); RoofFace(n, c, d, q, q, mSlate); }
            k.Pipe(n + "_Ridge", 0.09f, mLead, false, p, q); k.Pipe(n + "_HipA", 0.07f, mLead, false, a, p); k.Pipe(n + "_HipB", 0.07f, mLead, false, d, alongX ? p : q); k.Pipe(n + "_HipC", 0.07f, mLead, false, b, alongX ? q : p); k.Pipe(n + "_HipD", 0.07f, mLead, false, c, q);
            k.Pipe(n + "_Gutter", 0.07f, mLead, false, a, b, c, d, a);
        }
        static void Chimney(float x, float z, float y0, float y1, float w, float d) { Block("Chimney", x - w / 2, x + w / 2, y0, y1, z - d / 2, z + d / 2, mBrick, 0.02f); Block("Chimney_Cap", x - w / 2 - 0.08f, x + w / 2 + 0.08f, y1, y1 + 0.16f, z - d / 2 - 0.08f, z + d / 2 + 0.08f, mStone); for (var i = -1; i <= 1; i++) Lathe("Pot", new Vector3(x + i * w * 0.3f, y1 + 0.16f, z), mBrick, null, 10, P2(0.13f, 0), P2(0.11f, 0.5f), P2(0.14f, 0.55f), P2(0.14f, 0.62f), P2(0.09f, 0.62f)); }

        static void Roofs()
        {
            k.Group("Roofs"); Hip("Roof_Main", -21.2f, 20f, -13.9f, 0.55f, Eaves, 4.6f, 6.4f); Hip("Roof_LegB", -16.5f, -11.55f, -0.4f, 12.6f, Up, 1.7f, 2.2f); Hip("Roof_Morgue", -25.3f, -11.5f, 11.8f, 21.5f, Up, 2.8f, 4.4f); Hip("Roof_Link", 15.9f, 19.1f, -0.6f, 2.9f, 7.25f, 0.9f, 1.4f);
            Chimney(-12.6f, -6.6f, 10.6f, 14.2f, 1.7f, 0.8f); Chimney(4.2f, -8.4f, 10.4f, 14f, 1.7f, 0.8f); Chimney(14.4f, -5.2f, 10.4f, 13.8f, 1.3f, 0.7f);
            // Boiler house: flat roof with a parapet, and the stack that can be seen from everywhere.
            foreach (var (x0, x1, z0, z1) in new[] { (-30.4f, -16f, -0.8f, -0.5f), (-30.4f, -16f, 9.7f, 10f), (-30.4f, -30.1f, -0.8f, 10f) }) Block("Parapet", x0, x1, 2.5f, 3.2f, z0, z1, mBrick, 0.02f); Lathe("Stack", new Vector3(-27.4f, Low, 11.6f), mBrick, SurfaceType.Brick, 12, P2(0, 0), P2(1.5f, 0), P2(1.5f, 4.4f), P2(1.3f, 4.8f), P2(0.86f, 21f), P2(1.05f, 21.3f), P2(1.05f, 22f), P2(0.8f, 22.1f), P2(0.7f, 22.1f)); foreach (var y in new[] { 9f, 14f, 18.5f }) Lathe("Stack_Band", new Vector3(-27.4f, Low + y, 11.6f), mIron, null, 12, P2(1.34f - (y - 4.8f) * 0.0272f, 0), P2(1.34f - (y - 4.8f) * 0.0272f, 0.09f), P2(1.2f - (y - 4.8f) * 0.0272f, 0.09f));
            // Theatre: slated cone, boarded inside, open to a glazed lantern.
            var rv = 8.75f / Mathf.Cos(Mathf.PI / Faces); var inner = new List<Vector3>(); for (var i = 0; i < Faces; i++) { float a = (i - 0.5f) * 360f / Faces, b = (i + 0.5f) * 360f / Faces; RoofFace("Roof_Drum", Polar(rv, a, DrumTop - 0.05f), Polar(rv, b, DrumTop - 0.05f), Polar(1.35f, b, 12.1f), Polar(1.35f, a, 12.1f), mSlate, SurfaceType.Concrete); Vector3 p0 = Polar(8.1f, a, DrumTop - 0.1f), p1 = Polar(8.1f, b, DrumTop - 0.1f), q0 = Polar(1.35f, a, 11.7f), q1 = Polar(1.35f, b, 11.7f); inner.AddRange(new[] { p0, q1, q0, p0, p1, q1 }); }
            k.Custom("Drum_Boarding", inner, mWood, false); for (var i = 0; i < Faces; i += 2) { var a = i * 360f / Faces + 11.25f; Vector3 p = Polar(7.95f, a, DrumTop - 0.3f), q = Polar(1.4f, a, 11.5f); Part(mWood, (p + q) / 2, new Vector3(0.16f, 0.24f, Vector3.Distance(p, q)), Quaternion.LookRotation(q - p)); Part(mWood, Polar(1.32f, a, 12.5f), new Vector3(0.1f, 1.5f, 0.1f), Quaternion.Euler(0, YawOut(a), 0)); }
            Flush("Drum_Timber", false, 0.008f); Lathe("Lantern_Base", Drum + Vector3.up * 11.5f, mLead, null, 16, P2(1.28f, 0), P2(1.5f, 0.55f), P2(1.5f, 0.75f), P2(1.28f, 0.75f)); for (var i = 0; i < 8; i++) { float a = i * 45 + 11.25f, c = a + 45; Vector3 p = Polar(1.3f, a, 12.2f), q = Polar(1.3f, c, 12.2f), h = Vector3.up * 0.95f; Tri(mGlass, p, p + h, q + h); Tri(mGlass, p, q + h, q); } Flush("Lantern_Glass"); Lathe("Lantern_Cap", Drum + Vector3.up * 13.1f, mLead, null, 16, P2(1.3f, 0.05f), P2(1.62f, 0), P2(1.5f, 0.2f), P2(0.5f, 0.95f), P2(0.12f, 1.1f), P2(0.06f, 1.9f), P2(0, 2.1f));
        }
    }
}
