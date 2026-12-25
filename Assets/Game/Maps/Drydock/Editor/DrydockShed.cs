using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Hardscope.EditorTools.DrydockLayout;

namespace Hardscope.EditorTools
{
    /// <summary>Transit shed 12: brick below, cladding above, dirty glass, racks, and the office mezzanine.</summary>
    public static partial class BuildDrydock
    {
        static readonly System.Random Dice = new(7);
        static void Seed(int s) { _r = new System.Random(s); }
        static System.Random _r = new(1);
        static float R(float a, float b) => a + (float)_r.NextDouble() * (b - a);

        /// <summary>Steel window in an opening. a = lower left corner seen from 'n', u = along the wall. Some panes are gone; pane = false leaves an empty frame you can shoot and climb through.</summary>
        static void SteelWindow(Vector3 a, Vector3 u, Vector3 n, float w, float h, int cols, int rows, Material frame, bool pane = true, float missing = 0.12f)
        {
            var q = Quaternion.LookRotation(n, Vector3.up); var bars = new List<(Vector3, Vector3, Quaternion)>(); void Bar(float x0, float y0, float x1, float y1, float t) => bars.Add((a + u * ((x0 + x1) / 2) + Vector3.up * ((y0 + y1) / 2), new Vector3(Mathf.Max(t, Mathf.Abs(x1 - x0)), Mathf.Max(t, Mathf.Abs(y1 - y0)), 0.05f), q));
            Bar(0, 0, w, 0, 0.06f); Bar(0, h, w, h, 0.06f); Bar(0, 0, 0, h, 0.06f); Bar(w, 0, w, h, 0.06f); if (pane) { for (var i = 1; i < cols; i++) Bar(w * i / cols, 0, w * i / cols, h, 0.03f); for (var i = 1; i < rows; i++) Bar(0, h * i / rows, w, h * i / rows, 0.03f); }
            k.Boxes("WindowFrame", bars, frame, 0.004f, false, 0.4f); if (!pane) return; var g = new List<(Vector3, Vector3, Quaternion)>(); for (var i = 0; i < cols; i++) for (var r = 0; r < rows; r++) if (R(0, 1) > missing) g.Add((a + u * (w * (i + 0.5f) / cols) + Vector3.up * (h * (r + 0.5f) / rows), new Vector3(w / cols - 0.02f, h / rows - 0.02f, 0.006f), q));
            if (g.Count > 0) NoShadow(k.Boxes("Panes", g, dirtyGlass, 0, false, 0.1f)); Solid("GlassCollider", a + u * (w / 2) + Vector3.up * (h / 2), new Vector3(w, h, 0.03f), SurfaceType.Glass, q);
        }

        static void Shed()
        {
            Seed(21); k.Group("Shed"); const float o = 20.31f; Vector3 sw = V(-o, 0, ShedS), se = V(o, 0, ShedS), nw = V(-o, 0, ShedN), ne = V(o, 0, ShedN); /* 1 cm proud of the gables, or the two flicker at the corners */ var X = Vector3.right; var Z = Vector3.forward;
            Opening D(float c, float w, float h, float sill = 0) => new(c + o - w / 2, sill, w, h);
            k.Wall("South", sw, se, BrickH, 0.3f, brickIn, brick, D(-14.7f, 3.6f, 3.6f), D(-8.3f, 3f, 3f), D(0, 3.6f, 2.95f), D(8.3f, 3f, 3f), D(14.7f, 3.6f, 3.6f));
            var south = new[] { (-15.5f, 5f, 0.5f, 1.3f, 10), (-9.2f, 3.6f, 0.5f, 1.3f, 7), (9.2f, 3.6f, 0.5f, 1.3f, 7), (15.5f, 5f, 0.5f, 1.3f, 10) }; var office = new[] { (-3.9f, 2.3f), (0f, 2.6f), (3.9f, 2.3f) };
            var holes = south.Select(s => D(s.Item1, s.Item2, s.Item4, s.Item3)).Concat(office.Select(w => D(w.Item1, w.Item2, 1.35f, 0.35f))).ToArray(); k.Wall("SouthClad", sw + V(0, BrickH, -0.10f), se + V(0, BrickH, -0.10f), EavesH - BrickH, 0.10f, cladIn, clad, holes); k.Wall("SouthLining", V(-6.1f, MezzY, ShedS + 0.09f), V(6.1f, MezzY, ShedS + 0.09f), 2.8f, 0.08f, plaster, plaster, office.Select(w => new Opening(w.Item1 + 6.1f - w.Item2 / 2, 0.95f, w.Item2, 1.35f)).ToArray());
            foreach (var (c, w, sill, h, n) in south) SteelWindow(V(c - w / 2, BrickH + sill, ShedS - 0.10f), X, Z, w, h, n, 3, green); foreach (var (c, w) in office) { SteelWindow(V(c - w / 2, MezzY + 0.95f, ShedS - 0.08f), X, Z, w, 1.35f, 3, 2, green, false); k.Box("Sill", V(c, MezzY + 0.93f, ShedS), V(w + 0.1f, 0.05f, 0.34f), planks, 0.01f); }
            k.Boxes("Sills", new[] { (V(0, BrickH + 0.02f, ShedS - 0.13f), V(40.7f, 0.10f, 0.2f), Quaternion.identity), (V(0, BrickH + 0.02f, ShedN), V(40.7f, 0.10f, 0.36f), Quaternion.identity) }, cast, 0.012f);
            k.Wall("North", nw, ne, BrickH, 0.3f, brick, brickIn); k.Wall("NorthClad", nw + V(0, BrickH, 0), ne + V(0, BrickH, 0), EavesH - BrickH, 0.10f, clad, cladIn, Enumerable.Range(0, 7).Select(i => D(-17.1f + i * 5.7f, 4.4f, 1.3f, 0.45f)).ToArray()); for (var i = 0; i < 7; i++) { SteelWindow(V(-17.1f + i * 5.7f - 2.2f, BrickH + 0.45f, ShedN), X, -Z, 4.4f, 1.3f, 9, 3, green, true, 0.05f); Panel(V(-17.1f + i * 5.7f, BrickH + 1.1f, ShedN - 0.2f), Quaternion.LookRotation(V(0, -0.35f, -1)), 4.2f, 1.2f, 2.2f); }
            foreach (var s in new[] { -1, 1 })
            {
                var x = s < 0 ? ShedW : ShedE; Material L = s < 0 ? brick : brickIn, Rr = s < 0 ? brickIn : brick; k.Wall("Gable", V(x, 0, ShedS), V(x, 0, ShedN), BrickH, 0.3f, L, Rr, Opening.Door(5.85f, 4f, 3.9f), Opening.Window(1.4f, 2.2f, 1.2f, 2.1f), Opening.Window(12.2f, 2.2f, 1.2f, 2.1f));
                foreach (var z in new[] { 1.4f, 12.2f }) SteelWindow(V(x, 2.1f, ShedS + z), Z, X, 2.2f, 1.2f, 4, 3, green); k.Wall("GableClad", V(x + s * 0.10f, BrickH, ShedS), V(x + s * 0.10f, BrickH, ShedN), EavesH - BrickH, 0.10f, s < 0 ? clad : cladIn, s < 0 ? cladIn : clad, new Opening(5.5f, 0.5f, 5f, 1.3f)); SteelWindow(V(x + s * 0.10f, BrickH + 0.5f, ShedS + 5.5f), Z, X, 5f, 1.3f, 10, 3, green);
                var mid = (ShedS + ShedN) / 2; Vector3 a = V(x, EavesH, ShedS - 0.1f), b = V(x, EavesH, ShedN + 0.1f), t = V(x, RidgeH, mid), f = V(0.05f, 0, 0), g = V(s * 0.1f, 0, 0); k.Custom("GableTop", new[] { a + f + g, t + f + g, b + f + g, a - f + g, b - f + g, t - f + g }, clad);
                // sliding door pushed aside on its rail, guards, lintel
                k.Box("DoorRail", V(x + s * 0.26f, 4.05f, 17f), V(0.09f, 0.14f, 8.6f), galv, 0.01f); k.Box("SlidingDoor", V(x + s * 0.27f, 2.0f, 12.9f), V(0.07f, 3.9f, 4.1f), clad, 0.01f); k.Boxes("DoorBraces", new[] { (V(x + s * 0.32f, 2.0f, 12.9f), V(0.03f, 0.10f, 4.1f), Quaternion.identity), (V(x + s * 0.32f, 3.8f, 12.9f), V(0.03f, 0.12f, 4.1f), Quaternion.identity), (V(x + s * 0.32f, 0.2f, 12.9f), V(0.03f, 0.12f, 4.1f), Quaternion.identity), (V(x + s * 0.32f, 2f, 12.9f), V(0.03f, 0.09f, 5.2f), Quaternion.Euler(42, 0, 0)) }, green, 0.004f, false);
                foreach (var z in new[] { 14.75f, 19.25f }) { k.Prop("Bollard", V(x + s * 0.75f, 0, z), 0, 0.9f); }
                k.Box("Threshold", V(x, 0.012f, 17), V(0.5f, 0.05f, 4f), chequer, 0.01f);
            }
            Doors(); Roof(); Mezzanine(); Racks(); ShedLights();
        }

        static void Doors()
        {
            foreach (var (x, w, h) in new[] { (-14.7f, 3.6f, 3.6f), (0f, 3.6f, 2.95f), (14.7f, 3.6f, 3.6f), (-8.3f, 3f, 3f), (8.3f, 3f, 3f) })
            {
                var half = Mathf.Abs(Mathf.Abs(x) - 8.3f) < 0.1f; foreach (var s in new[] { -1, 1 }) k.Box("DoorGuide", V(x + s * (w / 2 - 0.05f), h / 2, ShedS + 0.17f), V(0.10f, h, 0.09f), galv, 0.006f); k.Box("DoorDrum", V(x, h + 0.20f, ShedS + 0.33f), V(w + 0.3f, 0.42f, 0.42f), dark, 0.05f, null, false); Shield(V(x, h + 0.20f, ShedS + 0.33f), V(w + 0.3f, 0.42f, 0.42f));
                if (half) { k.Box("Shutter", V(x, 2.2f, ShedS + 0.12f), V(w - 0.1f, 1.6f, 0.03f), shutter, 0); k.Box("ShutterBar", V(x, 1.40f, ShedS + 0.12f), V(w - 0.1f, 0.09f, 0.06f), hazard, 0.01f); } // lowered to 1.35 m: slide under
                else k.Box("ShutterTail", V(x, h - 0.12f, ShedS + 0.12f), V(w - 0.1f, 0.30f, 0.03f), shutter, 0);
                foreach (var s in new[] { -1, 1 }) k.Box("DoorCorner", V(x + s * (w / 2 + 0.09f), 0.65f, ShedS - 0.17f), V(0.20f, 1.3f, 0.06f), hazard, 0.01f);
                // canopy
                if (!half) { k.Box("Canopy", V(x, h + 0.62f, ShedS - 0.95f), V(w + 1.0f, 0.07f, 1.7f), roof, 0.01f, Quaternion.Euler(-6, 0, 0), false); Shield(V(x, h + 0.62f, ShedS - 0.95f), V(w + 1.0f, 0.07f, 1.7f), Quaternion.Euler(-6, 0, 0)); foreach (var s in new[] { -1, 1 }) k.Boxes("CanopyArm", new[] { (V(x + s * (w / 2 + 0.3f), h + 0.50f, ShedS - 0.9f), V(0.06f, 0.09f, 1.6f), Quaternion.Euler(-6, 0, 0)), (V(x + s * (w / 2 + 0.3f), h + 0.95f, ShedS - 0.75f), V(0.03f, 0.03f, 1.5f), Quaternion.Euler(28, 0, 0)) }, green, 0.004f, false); }
            }
        }

        static void Roof()
        {
            var mid = (ShedS + ShedN) / 2; var half = mid - ShedS + 0.6f; var rise = RidgeH - EavesH; var run = mid - ShedS; var slope = Mathf.Atan2(rise, run) * Mathf.Rad2Deg; var len = half / Mathf.Cos(slope * Mathf.Deg2Rad);
            foreach (var s in new[] { -1, 1 })
            {
                var q = Quaternion.Euler(s < 0 ? -slope : slope, 0, 0); var c = V(0, RidgeH - Mathf.Tan(slope * Mathf.Deg2Rad) * half / 2 + 0.12f, mid + s * half / 2);
                for (var i = 0; i < 8; i++)
                {
                    var x = -17.75f + i * 5.07f; k.Box("RoofSheet", c + V(x, 0, 0), V(3.9f, 0.05f, len), roof, 0.006f, q); if (i == 7) continue; foreach (var e in new[] { -1, 1 }) k.Box("RoofSheet", c + V(x + 2.53f, 0, 0) + q * V(0, 0, e * len * 0.36f), V(1.18f, 0.05f, len * 0.28f), roof, 0.006f, q);
                    // skylight: glazing bars and grubby panes, a couple missing
                    k.Boxes("SkylightBars", Enumerable.Range(0, 3).Select(n => (c + V(x + 1.98f + n * 0.55f, 0.03f, 0), V(0.035f, 0.05f, len * 0.45f), q)).Concat(Enumerable.Range(0, 5).Select(n => (c + V(x + 2.53f, 0.03f, 0) + q * V(0, 0, (n - 2) * len * 0.11f), V(1.16f, 0.04f, 0.035f), q))), green, 0.003f, false, 0.2f);
                    var g = new List<(Vector3, Vector3, Quaternion)>(); for (var n = 0; n < 4; n++) for (var m = 0; m < 2; m++) if (R(0, 1) > 0.10f) g.Add((c + V(x + 2.255f + m * 0.55f, 0.02f, 0) + q * V(0, 0, (n - 1.5f) * len * 0.11f), V(0.53f, 0.006f, len * 0.105f), q)); NoShadow(k.Boxes("SkylightPanes", g, dirtyGlass, 0, false, 0.1f));
                }
                // what comes through the glass, given to the bake a second time as soft panels: a closed shed at the exposure of a sunset would be a black box
                for (var i = 0; i < 7; i++) Panel(c + V(-15.22f + i * 5.07f, -0.18f, 0), Quaternion.Euler(90, 0, 0), 1.1f, 3.6f, 3.4f);
                for (var n = 0; n < 6; n++) k.Box("Purlin", V(0, RidgeH - 0.02f - (n + 0.35f) / 6f * rise, mid + s * (n + 0.35f) / 6f * run), V(40f, 0.14f, 0.07f), green, 0.004f, q, false);
                var ez = mid + s * (half + 0.02f); var ey = EavesH - 0.02f; k.Boxes("Gutter", new[] { (V(0, ey, ez), V(41f, 0.02f, 0.18f), Quaternion.identity), (V(0, ey + 0.07f, ez + 0.08f), V(41f, 0.14f, 0.015f), Quaternion.identity), (V(0, ey + 0.07f, ez - 0.08f), V(41f, 0.14f, 0.015f), Quaternion.identity) }, galv, 0.002f, false);
                if (s < 0) foreach (var x in new[] { -20.0f, -11.6f, -5.6f, 5.6f, 11.6f, 20.0f }) k.Pipe("Downpipe", 0.055f, galv, false, V(x, ey, ez + 0.02f), V(x, ey - 0.35f, ez + 0.05f), V(x, ey - 0.65f, ShedS - 0.24f), V(x, 0.32f, ShedS - 0.24f), V(x, 0.12f, ShedS - 0.42f));
            }
            k.Box("Ridge", V(0, RidgeH + 0.16f, mid), V(41.2f, 0.05f, 0.5f), roof, 0.01f, null, false); foreach (var x in new[] { -12f, 0f, 12f }) { k.Box("VentBase", V(x, RidgeH + 0.45f, mid), V(1.1f, 0.6f, 1.1f), cladIn, 0.02f, null, false); k.Box("VentHood", V(x, RidgeH + 0.88f, mid), V(1.6f, 0.08f, 1.6f), roof, 0.02f, null, false); }
            for (var i = 1; i < 8; i++) { var x = -20f + i * 5f; k.Prop("Truss", V(x, 0, 0)); foreach (var z in new[] { ShedS + 0.30f, ShedN - 0.30f }) Solid("Column", V(x, EavesH / 2, z), V(0.24f, EavesH, 0.30f), SurfaceType.Metal); }
        }

        static void Panel(Vector3 at, Quaternion look, float w, float h, float power) { var l = k.Lamp("GlassGlow", at, new Color(0.70f, 0.82f, 1f), power, 14, LightmapBakeType.Baked, LightType.Rectangle); l.transform.rotation = look; l.areaSize = new Vector2(w, h); }

        static void Mezzanine()
        {
            k.Group("Mezzanine"); float y = MezzY, s = ShedS + 0.15f; k.Slab("MezzFloor", V(-6.4f, y, s), V(6.4f, y, 14.65f), 0.08f, planks, planks); foreach (var e in new[] { -1, 1 }) k.Slab("MezzLanding", V(e * 6.4f, y, 12.9f), V(e * 7.6f, y, 14.65f), 0.05f, chequer);
            k.Boxes("MezzBeams", Enumerable.Range(0, 9).Select(i => (V(-6.2f + i * 1.55f, y - 0.20f, (s + 14.6f) / 2), V(0.10f, 0.22f, 14.6f - s), Quaternion.identity)).Concat(new[] { (V(0, y - 0.24f, 14.5f), V(15.2f, 0.30f, 0.12f), Quaternion.identity), (V(0, y - 0.24f, 11.4f), V(12.8f, 0.30f, 0.12f), Quaternion.identity) }), green, 0.006f, true, 0.4f);
            foreach (var x in new[] { -6.1f, -2.6f, 2.6f, 6.1f }) { k.Box("MezzColumn", V(x, y / 2 - 0.1f, 14.45f), V(0.18f, y - 0.2f, 0.18f), green, 0.01f); k.Box("ColumnGuard", V(x, 0.5f, 14.45f), V(0.22f, 1.0f, 0.22f), hazard, 0.01f); }
            var doors = new[] { Opening.Door(0.8f, 1.3f, 2.15f), Opening.Door(10.1f, 1.3f, 2.15f) }; var wins = new[] { 2.7f, 5.1f, 7.5f }; k.Wall("OfficeNorth", V(-6.1f, y, 12.9f), V(6.1f, y, 12.9f), 2.7f, 0.10f, plaster, plaster, doors.Concat(wins.Select(w => Opening.Window(w, 2f, 1.2f, 0.95f))).ToArray()); foreach (var w in wins) SteelWindow(V(-6.1f + w, y + 0.95f, 12.9f), Vector3.right, Vector3.forward, 2f, 1.2f, 2, 1, green, false);
            foreach (var x in new[] { -6.1f, 6.1f }) { k.Wall("OfficeEnd", V(x, y, s), V(x, y, 12.9f), 2.7f, 0.10f, plaster, plaster, Opening.Window(1f, 1.6f, 1.2f, 0.95f)); SteelWindow(V(x, y + 0.95f, s + 1f), Vector3.forward, Vector3.right, 1.6f, 1.2f, 2, 1, green, false); }
            foreach (var x in new[] { -4.65f, 4.65f }) k.Boxes("DoorFrame", new[] { (V(x - 0.65f, y + 1.08f, 12.9f), V(0.06f, 2.16f, 0.14f), Quaternion.identity), (V(x + 0.65f, y + 1.08f, 12.9f), V(0.06f, 2.16f, 0.14f), Quaternion.identity), (V(x, y + 2.17f, 12.9f), V(1.36f, 0.06f, 0.14f), Quaternion.identity) }, green, 0.005f, false);
            k.Slab("OfficeCeiling", V(-6.2f, y + 2.76f, s), V(6.2f, y + 2.76f, 13f), 0.06f, cladIn, plaster); k.Boxes("Skirting", new[] { (V(0, y + 0.06f, 12.83f), V(6.9f, 0.12f, 0.02f), Quaternion.identity), (V(0, y + 0.06f, s + 0.06f), V(12.1f, 0.12f, 0.02f), Quaternion.identity) }, green, 0.003f, false);
            foreach (var e in new[] { -1, 1 })
            {
                var foot = V(e * 12.4f, 0, 13.78f); var yaw = e < 0 ? 90 : 270; Object.DestroyImmediate(k.Stairs("MezzStair", foot, yaw, 1.62f, y, 4.8f, chequer, 0.19f, false).GetComponent<Collider>()); Ramp(foot, yaw, 1.66f, y, 4.8f);
                foreach (var dz in new[] { -0.84f, 0.84f }) { var q = Quaternion.LookRotation(V(-e * 4.8f, y, 0)); k.Box("Stringer", foot + V(-e * 2.4f, y / 2 - 0.12f, dz), V(0.05f, 0.26f, 5.9f), green, 0.004f, q, false); Rail("MezzStairRail", foot + V(0, 0, dz), V(e * 7.6f, y, foot.z + dz)); }
                Rail("LandingRail", V(e * 7.6f, y, 12.92f), V(e * 6.2f, y, 12.92f));
            }
            Rail("BalconyRail", V(-7.6f, y, 14.62f), V(7.6f, y, 14.62f)); k.Box("KickPlate", V(0, y + 0.07f, 14.62f), V(15.2f, 0.12f, 0.008f), green, 0, null, false);
            // desks, papers, a kettle's worth of clutter
            Prop("OfficeDesk", -2.4f, y, 12.2f, 0); Prop("OfficeDesk", 3.2f, y, 12.2f, 0); Prop("Laptop", 3.1f, y + 0.79f, 12.25f, 200, 0.62f); Prop("Laptop", -2.6f, y + 0.79f, 12.2f, 190, 0.62f); foreach (var (x, z, a) in new[] { (-1.8f, 12.15f, 20f), (-1.95f, 12.3f, 80f), (3.8f, 12.1f, -30f), (2.4f, 12.3f, 12f), (5.4f, 9.7f, 40f) }) Prop("Binder", x, y + (Mathf.Abs(x) > 5 ? 0.0f : 0.79f), z, a);
            Prop("PlasticChair", -2.3f, y, 11.3f, 20); Prop("PlasticChair", 2.8f, y, 11.2f, 25); Prop("MetalStool", 0.4f, y, 11.9f, 0); Prop("MetalRack", -5.6f, y, 12.3f, 90); Exact(Prop("SteelShelves", 5.75f, y, 12.05f, 270)); Exact(Prop("SteelShelves", 2.02f, y, 9.62f, 0)); Prop("CardboardBox", -5.5f, y, 9.75f, 12); Prop("CardboardBox", -5.0f, y, 9.72f, -8); Prop("CardboardBox", -5.3f, y + 0.34f, 9.74f, 30); Prop("TrashCan", 4.6f, y, 9.75f, 0, 0.62f); Prop("WallClock", 1.6f, y + 2.0f, 12.82f, 180); Prop("FireExtinguisher", -5.95f, y, 11.4f, 90); foreach (var x in new[] { -3.2f, 3.2f }) TubeLamp(V(x, y + 2.66f, 11.1f), 0, true);
        }

        static GameObject Prop(string n, float x, float y, float z, float yaw = 0, float scale = 1, bool collide = true) => k.Prop(n, V(x, y, z), yaw, scale, collide);

        static void Rail(string name, Vector3 a, Vector3 b)
        {
            var n = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / 1.5f)); var up = Vector3.up; var runs = new List<Vector3[]> { new[] { a + up * 1.1f, b + up * 1.1f }, new[] { a + up * 0.58f, b + up * 0.58f } }; for (var i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, (float)i / n); runs.Add(new[] { p, p + up * 1.1f }); } k.Pipes(name, 0.021f, galv, false, 6, runs.ToArray()); SolidRail(a, b);
        }

        /// <summary>One rack row: the frame model plus loaded pallets. Bays in 'open' are empty on the floor, so you can crouch or slide through.</summary>
        static void Rack(string model, float x0, float z, int bays, float depth, float height, int seed, params int[] open)
        {
            const float bay = 2.75f; k.Prop(model, V(x0, 0, z)); Seed(seed); var deep = depth > 1.5f; var rows = deep ? new[] { -0.55f, 0.55f } : new[] { 0f };
            for (var i = 0; i <= bays; i++) { var x = x0 + i * bay; k.Clip(V(x, height / 2, z), V(0.09f, height, depth)); foreach (var dz in deep ? new[] { -depth / 2 + 0.06f, 0, depth / 2 - 0.06f } : new[] { -depth / 2 + 0.06f, depth / 2 - 0.06f }) Solid("Upright", V(x, height / 2, z + dz), V(0.09f, height, dz == 0 ? 0.2f : 0.1f), SurfaceType.Metal); } // the frame is open: bullets pass, bodies do not
            for (var l = 1.65f; l <= height; l += 1.65f) { Solid("Shelf", V(x0 + bays * bay / 2, l - 0.05f, z), V(bays * bay, 0.13f, depth), SurfaceType.Wood); }
            var low = new[] { "PalletCartons", "PalletCartonsLow", "PalletTubs", "PalletDrums", "PalletSacks", "PalletCartons" }; var high = new[] { "PalletCartonsLow", "PalletTubs", "PalletSacks", "PalletCartonsLow", "PalletDrums" };
            for (var i = 0; i < bays; i++) for (var l = 0; l * 1.65f < height + 0.1f; l++) foreach (var dz in rows) foreach (var dx in new[] { -0.64f, 0.64f })
                        {
                            var top = l * 1.65f > height - 0.3f; if (l == 0 && open.Contains(i)) continue; if (R(0, 1) < (l == 0 ? 0.04f : top ? 0.62f : 0.24f)) continue; if (top && height < 3.5f && R(0, 1) < 0.5f) continue;
                            var at = V(x0 + (i + 0.5f) * bay + dx + R(-0.05f, 0.05f), l == 0 ? 0 : l * 1.65f + 0.02f, z + dz + R(-0.03f, 0.03f)); if (R(0, 1) < 0.15f && l > 0) { k.Prop("Pallet", at, R(-3, 3)); if (R(0, 1) < 0.6f) k.Prop("CardboardBox", at + V(R(-0.3f, 0.3f), 0.15f, R(-0.2f, 0.2f)), R(0, 90)); }
                            else k.Prop((l == 0 ? low : high)[_r.Next(l == 0 ? low.Length : high.Length)], at, R(-3, 3) + (R(0, 1) < 0.5f ? 180 : 0));
                        }
        }

        static void Racks()
        {
            k.Group("Racks"); Rack("RackA2", -13.9f, 17.3f, 2, 2.2f, 5.6f, 31); Rack("RackA4", -5.5f, 17.3f, 4, 2.2f, 3.36f, 32, 1, 2); Rack("RackA2", 8.4f, 17.3f, 2, 2.2f, 5.6f, 33); Rack("RackB4", -14.5f, 21.75f, 4, 1.1f, 5.6f, 34, 1); Rack("RackB4", 3.5f, 21.75f, 4, 1.1f, 5.6f, 35, 2);
        }

        static void TubeLamp(Vector3 at, float yaw, bool lit, float power = 3.2f)
        {
            var q = Yaw(yaw); k.Box("TubeHousing", at, V(1.3f, 0.06f, 0.16f), white, 0.01f, q, false); k.Box("Tube", at + V(0, -0.05f, 0), V(1.2f, 0.035f, 0.05f), lit ? tube : white, 0.01f, q, false); if (lit) k.Lamp("TubeLight", at + V(0, -0.15f, 0), new Color(0.80f, 0.92f, 1f), power, 7.5f, LightmapBakeType.Baked);
        }
        static void ShedLights()
        {
            k.Group("ShedLights"); foreach (var (x, z, lit) in new[] { (-15f, 11.6f, true), (-10f, 11.6f, false), (10f, 11.6f, true), (15f, 11.6f, true), (-15f, 20f, true), (-5f, 20f, true), (5f, 20f, false), (15f, 20f, true) }) { var g = k.Prop("HangingLamp", V(x, EavesH - 0.15f - 1.36f, z), 0, 1, false); if (!lit) foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => m.name == "M_HangingLamp_0" ? DrydockAssets.Mat("HangingLampOff") : m).ToArray(); if (lit) k.Lamp("ShedLamp", V(x, EavesH - 1.7f, z), new Color(1f, 0.80f, 0.55f), 24, 11, LightmapBakeType.Mixed, LightType.Spot, Vector3.down, 125, false); if (lit) k.Lamp("ShedLampGlow", V(x, EavesH - 1.75f, z), new Color(1f, 0.82f, 0.60f), 7.5f, 13); }
            foreach (var x in new[] { -3f, 3f }) TubeLamp(V(x, MezzY - 0.36f, 12.6f), 90, true, 3.6f);
            // lamps on the gables wash the pale end walls, so whoever stands in an aisle is a dark shape before them; only baked: they cost nothing and light no haze
            foreach (var s in new[] { -1, 1 }) foreach (var z in new[] { 13.9f, 20.15f, 24.3f }) { k.Prop("WallLamp", V(s * 19.97f, 3.35f, z), s * -90, 1, false); k.Lamp("GableWash", V(s * 18.4f, 3.6f, z), new Color(1f, 0.80f, 0.55f), 12, 9, LightmapBakeType.Baked, LightType.Spot, V(s, -1.1f, 0), 115, false); }
        }
    }
}
