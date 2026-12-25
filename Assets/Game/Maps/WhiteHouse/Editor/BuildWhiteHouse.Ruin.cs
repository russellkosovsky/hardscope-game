using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Random = System.Random;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Three weeks after the end. Holes in walls and ceilings with beams, laths and rubble, plaster fallen down to the brick, soot, snow under the windows. What the walls themselves look like is in .Surfaces, broken windows and mouldings in .Joinery.
    /// All holes with their places: S/briefs/WH_RUIN.md and docs/WHITEHOUSE.md.
    /// </summary>
    public static partial class BuildWhiteHouse
    {
        static Material mBrick, mTimber, mRubble, mSmash, mColumn, mScorched;
        // Holes: ceiling of the East Room, of the pantry, roofs of the Roosevelt Room and the East Colonnade
        static readonly Rect HoleBed = Hole(18.7f, 21.5f, -5f, -2.5f), HolePantry = Hole(-21.6f, -19.2f, 6.2f, 8.2f), HoleRoof = Hole(-59.6f, -56.8f, 4.6f, 6.8f), HoleColonnade = Hole(33, 35, 3.8f, 5.6f);

        /// <summary>A ragged hole as rows of rectangles, for the slab builder.</summary>
        static Rect[] Ragged(Rect r, float cell = 0.24f)
        {
            var rng = new Random(Mathf.RoundToInt(r.x * 31 + r.y * 17)); var l = new List<Rect>(); var rows = Mathf.RoundToInt(r.height / cell); float a = 0.3f, b = 0.3f; for (var i = 0; i < rows; i++) { var t = Mathf.Abs((i + 0.5f) / rows * 2 - 1); var round = 0.55f * t * t * t; a = Mathf.Clamp(a + Rnd(rng, -0.22f, 0.22f), 0, 0.42f); b = Mathf.Clamp(b + Rnd(rng, -0.22f, 0.22f), 0, 0.42f); l.Add(Rect.MinMaxRect(Snap(r.xMin + a + round), r.yMin + i * r.height / rows, Snap(r.xMax - b - round), r.yMin + (i + 1) * r.height / rows)); } return l.ToArray(); float Snap(float v) => Mathf.Round(v / 0.08f) * 0.08f;
        }

        /// <summary>A stretch of wall in small cells where the plaster has come off in a ragged patch: brick, 3 cm behind the plaster, and a broken edge. (Holes right through the wall: .Breach)</summary>
        static void Crumbled(string n, bool alongX, float at, float a, float b, float y, float h, float t, Material plus, Material minus, Cut c)
        {
            const float cw = 0.105f, ch = 0.0575f, deep = 0.03f; int nx = Mathf.Max(3, Mathf.RoundToInt((b - a) / cw)), ny = Mathf.Max(4, Mathf.RoundToInt(h / ch)); float dx = (b - a) / nx, dy = h / ny; var seed = Mathf.Abs(c.C * 7.31f + at * 3.7f) + 11;
            // 1 = brick, 2 = plaster; for each side of the wall its own patch
            int State(int i, int j, int side) { if (i < 0 || j < 0 || i >= nx || j >= ny) return 2; float x = (a + (i + 0.5f) * dx - c.C) / (c.W / 2), v = ((j + 0.5f) * dy - c.Sill - c.H / 2) / (c.H / 2); var r = Mathf.Sqrt(x * x + v * v); float N(float f, float o) => Mathf.PerlinNoise(seed + o + i * dx * f, seed + j * dy * f) - 0.5f; var edge = 0.8f + N(1.3f, 40 + side * 20) * 1.1f + N(4.1f, 9 + side * 7) * 0.35f; return (side == Mathf.Sign(c.C + 0.01f) || plus != mOut && minus != mOut) && r < edge ? 1 : 2; }
            var s = new Shape(); var edges = new Shape(); Vector3 P(int i, int j, float d) => On(alongX, a + i * dx, y + j * dy, at + d); Vector3 along = alongX ? Vector3.right : Vector3.forward, outward = alongX ? Vector3.forward : Vector3.right;
            foreach (var side in new[] { 1, -1 })
            {
                var m = side > 0 ? plus : minus; var brick = m == mOut ? mSmash : mBrick; float D(int st) => side * (t / 2 - (st == 1 ? deep : 0));
                for (var j = 0; j < ny; j++) for (var i = 0; i < nx;)
                    {
                        var st = State(i, j, side); var e = i + 1; while (e < nx && State(e, j, side) == st) e++; if (st > 0) { var d = D(st); s.Flat(st == 1 ? brick : m, P(i, j, d), P(e, j, d), P(e, j + 1, d), P(i, j + 1, d), outward * side); }
                        // the broken edge of the plaster, and the stones round the hole
                        for (var q = i; q < e; q++) foreach (var (ui, uj) in new[] { (0, 1), (0, -1) }) { var o = State(q + ui, j + uj, side); if (st == 1 && o == 2) edges.Flat(mRubble, P(q, uj > 0 ? j + 1 : j, D(1)), P(q + 1, uj > 0 ? j + 1 : j, D(1)), P(q + 1, uj > 0 ? j + 1 : j, D(2)), P(q, uj > 0 ? j + 1 : j, D(2)), Vector3.down * uj); }
                        foreach (var (q, dir) in new[] { (i, -1), (e, 1) }) { var o = State(dir < 0 ? i - 1 : e, j, side); if (st == 1 && o == 2) edges.Flat(mRubble, P(q, j, D(1)), P(q, j + 1, D(1)), P(q, j + 1, D(2)), P(q, j, D(2)), along * -dir); }
                        i = e;
                    }
            }
            // Bricks askew along the edge, so that no line of steps is left
            var rng = new Random((int)(seed * 100)); for (var i = 0; i < nx; i++) for (var j = 0; j < ny; j++) foreach (var side in new[] { 1, -1 })
                    {
                        if (State(i, j, side) != 1) continue; var rim = false; foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) if (State(i + di, j + dj, side) == 2) rim = true; if (!rim || rng.NextDouble() > 0.34) continue;
                        var at0 = P(i, j, side * (t / 2 - 0.012f)) + along * dx * Rnd(rng, 0, 1) + Vector3.up * dy * Rnd(rng, 0, 1); var q = Quaternion.LookRotation(outward) * Quaternion.Euler(Rnd(rng, -9, 9), Rnd(rng, -14, 14), Rnd(rng, -32, 32)); rng.NextDouble();
                        Part((side > 0 ? plus : minus) == mOut ? mSmash : mRubble, at0, new Vector3(Rnd(rng, 0.08f, 0.24f), Rnd(rng, 0.05f, 0.16f), 0.022f), q);
                    }
            Flush(n + "_Ruin_Stones", false, 0.006f); s.Emit(n + "_Ruin", k.SurfaceOf(plus)); edges.Emit(n + "_Ruin_Edge", null, 0);
        }

        // ================================================================ everything that is not a wall
        static void Ruin()
        {
            k.Group("Ruin_Holes"); // joists, laths and cables at the edges, heaps below
            Joists("Bed", HoleBed, StateCeil, Up, false, 5); Joists("Pantry", HolePantry, StateCeil, Up, true, 9); Joists("Roosevelt", HoleRoof, LowCeil, WingRoof, false, 13); Joists("Colonnade", HoleColonnade, LowCeil, WingRoof, true, 17);
            Heap("Heap_Ball", new Vector3(20.1f, 0, -3.7f), 2.1f, 1.2f, 3); Heap("Heap_Pantry", new Vector3(-20.4f, 0, 7.2f), 1.4f, 0.65f, 4); Heap("Heap_Roosevelt", new Vector3(-58.2f, Low, 5.7f), 1.5f, 0.65f, 5);
            D("CableSparks", 18.6f, StateCeil, -2.2f); D("DustRoom", 20, 0, -3.7f, 0, 0.7f); D("Drip", -56.4f, Low, 6.9f, 0, 1, LowCeil - Low); D("SnowHole", -58.2f, WingRoof, 5.7f); D("SnowHole", 34, WingRoof, 4.7f); D("MoonShaft", 20.1f, StateCeil, -3.7f); D("MoonShaft", -20.4f, StateCeil, 7.2f); D("LampSwing", -19, StateCeil, 5); D("DoorAjar", -XHall + 0.15f, 0, 5, E);
            Breaches(); Snowed(); Soot();
k.Group("Ruin_Fires"); foreach (var (x, y, z, _) in Barrels) if (HasDread("BarrelFire")) D("BarrelFire", x, y, z, x * 40);
        }

        /// <summary>Broken joists across a hole in a ceiling: some still span it, most hang or end in splinters; laths and cables between them. alongX = they run along x.</summary>
        static void Joists(string n, Rect r, float under, float top, bool alongX, int seed)
        {
            var rng = new Random(seed); var y = (under + top) / 2; float a = alongX ? r.yMin : r.xMin, b = alongX ? r.yMax : r.xMax, p0 = alongX ? r.xMin : r.yMin, p1 = alongX ? r.xMax : r.yMax; Vector3 V(float along, float yy, float across) => alongX ? new Vector3(along, yy, across) : new Vector3(across, yy, along); var axis = alongX ? Quaternion.Euler(0, 90, 0) : Quaternion.identity; var high = Mathf.Min(0.2f, top - under - 0.06f);
            for (var c = a + 0.2f; c < b; c += 0.42f)
            {
                var kind = rng.NextDouble(); if (kind < 0.16) { Part(mTimber, V((p0 + p1) / 2, y, c), new Vector3(0.07f, high, p1 - p0 + 0.7f), axis); continue; }
                foreach (var s in new[] { -1, 1 }) { var len = Rnd(rng, 0.35f, (p1 - p0) * 0.62f); var droop = kind > 0.6 && s > 0 ? Rnd(rng, 14, 38) : Rnd(rng, 0, 5); var root = V(s < 0 ? p0 - 0.35f : p1 + 0.35f, y, c); var q = Quaternion.LookRotation(V(-s, 0, 0)) * Quaternion.Euler(droop, Rnd(rng, -3, 3), Rnd(rng, -6, 6)); Part(mTimber, root + q * Vector3.forward * (len + 0.35f) / 2, new Vector3(0.07f, high, len + 0.35f), q); for (var j = 0; j < 3; j++) Part(mTimber, root + q * new Vector3(Rnd(rng, -0.025f, 0.025f), Rnd(rng, -0.07f, 0.07f), len + 0.35f + 0.08f), new Vector3(0.018f, 0.03f, Rnd(rng, 0.12f, 0.34f)), q * Quaternion.Euler(Rnd(rng, -9, 9), Rnd(rng, -9, 9), 0)); }
            }
            for (var i = 0; i < 26; i++) { var side = rng.Next(4); var x = side == 0 ? r.xMin + 0.12f : side == 1 ? r.xMax - 0.12f : Rnd(rng, r.xMin, r.xMax); var z = side == 2 ? r.yMin + 0.12f : side == 3 ? r.yMax - 0.12f : Rnd(rng, r.yMin, r.yMax); var len = Rnd(rng, 0.25f, 0.8f); var q = Quaternion.Euler(Rnd(rng, 45, 88), Rnd(rng, 0, 360), 0); Part(mTimber, new Vector3(x, under - 0.02f, z) + q * Vector3.forward * len * 0.45f, new Vector3(0.03f, 0.008f, len), q); }
            Flush("Joists_" + n, false, 0.006f); for (var i = 0; i < 4; i++) { var p = new Vector3(Rnd(rng, r.xMin, r.xMax), under + 0.05f, rng.Next(2) == 0 ? r.yMin + 0.1f : r.yMax - 0.1f); var drop = Rnd(rng, 0.6f, 1.7f); var d = new Vector3(Rnd(rng, -0.3f, 0.3f), 0, Rnd(rng, -0.3f, 0.3f)); k.Pipe("Cable_" + n, 0.009f, mIron, false, p, p + d * 0.3f + Vector3.down * drop * 0.3f, p + d * 0.8f + Vector3.down * drop * 0.7f, p + d + Vector3.down * drop); }
        }

        /// <summary>A walkable mound of plaster and brick, never steeper than 35 degrees, with beams and stones in it that do not stop anybody.</summary>
        static void Heap(string n, Vector3 c, float r, float h, int seed)
        {
            var rng = new Random(seed); var s = new Shape(); const int sides = 26, rings = 7; float H(int i, int j) { var t = j / (float)rings; if (j == rings) return 0.002f; var a = i % sides * Mathf.PI * 2 / sides; return h * Mathf.Pow(1 - t, 1.12f) * (0.9f + 0.22f * Mathf.PerlinNoise(seed + 5 + Mathf.Cos(a) * t * 3, seed + 5 + Mathf.Sin(a) * t * 3)) + 0.04f; }
            Vector3 P(int i, int j) { var a = i * Mathf.PI * 2 / sides; var t = j / (float)rings; var wob = 1 + 0.14f * (Mathf.PerlinNoise(seed + 9 + Mathf.Cos(a) * 1.4f, seed + 9 + Mathf.Sin(a) * 1.4f) - 0.5f) * 2; return c + new Vector3(Mathf.Cos(a) * r * t * wob, H(i, j), Mathf.Sin(a) * r * t * wob); } Vector3 Nn(int i, int j) { if (j == 0) return Vector3.up; Vector3 u = P(i + 1, j) - P(i - 1 + sides, j), v = P(i, Mathf.Min(rings, j + 1)) - P(i, j - 1); var m = Vector3.Cross(u, v).normalized; return m.y < 0 ? -m : m; }
            for (var j = 0; j < rings; j++) for (var i = 0; i < sides; i++) { Vector3 p0 = P(i, j), p1 = P(i + 1, j), p2 = P(i + 1, j + 1), p3 = P(i, j + 1); Vector2 U(Vector3 p) => new(p.x, p.z); s.Quad(mRubble, new[] { p0, p1, p2, p3 }, new[] { Nn(i, j), Nn(i + 1, j), Nn(i + 1, j + 1), Nn(i, j + 1) }, new[] { U(p0), U(p1), U(p2), U(p3) }); }
            s.Emit(n, SurfaceType.Dirt); float At(float d) => h * Mathf.Pow(Mathf.Clamp01(1 - d / r), 1.12f);
            for (var i = 0; i < (int)(r * r * 34); i++) { var a = Rnd(rng, 0, 6.28f); var d = r * 1.12f * Mathf.Sqrt((float)rng.NextDouble()); var p = c + new Vector3(Mathf.Cos(a) * d, At(d) + 0.02f, Mathf.Sin(a) * d); var big = Rnd(rng, 0.5f, 1.15f); var brick = rng.NextDouble() < 0.6; Part(brick ? mBrick : mSmash, p, brick ? new Vector3(0.21f, 0.065f, 0.1f) * big : new Vector3(Rnd(rng, 0.1f, 0.42f), Rnd(rng, 0.03f, 0.07f), Rnd(rng, 0.1f, 0.34f)), Quaternion.Euler(Rnd(rng, -28, 28), Rnd(rng, 0, 360), Rnd(rng, -28, 28))); }
            for (var i = 0; i < 3 + (int)(r * 2); i++) { var a = Rnd(rng, 0, 360); var len = Rnd(rng, 0.9f, 2.2f) * Mathf.Min(1, r / 1.6f); var q = Quaternion.Euler(-Rnd(rng, 4, 30), a, Rnd(rng, -20, 20)); Part(mTimber, c + Vector3.up * (h * 0.55f) + q * Vector3.forward * len * 0.3f + new Vector3(Rnd(rng, -0.6f, 0.6f), 0, Rnd(rng, -0.6f, 0.6f)) * r * 0.5f, new Vector3(0.07f, 0.15f, len), q); }
            Flush(n + "_Stones", false, 0.012f);
        }

        /// <summary>Under every window that lost its glass: splinters, and where the wind stands on it (south and west) snow.</summary>
        static void Snowed()
        {
            k.Group("Ruin_Windows"); var bits = new Shape(); foreach (var (f, c, plus, minus, wall, oval) in Openings())
            {
                if (c.Kind is not (Gap.Glass or Gap.Broken) || plus == mOut == (minus == mOut)) continue; var into = plus == mOut ? -f.N : f.N; var rng = new Random(Mathf.RoundToInt(f.O.x * 13 + f.O.z * 7 + f.O.y)); var foot = f.O + into * f.H; var yaw = YawOf(into); var side = Vector3.Cross(Vector3.up, into);
                for (var i = 0; i < 16; i++) { var p = foot + into * (0.05f + Rnd(rng, 0, 1) * Rnd(rng, 0, 1) * 1.1f) + side * Rnd(rng, -0.95f, 0.95f) + Vector3.up * 0.009f; var q = Quaternion.Euler(0, Rnd(rng, 0, 360), 0); var g = Rnd(rng, 0.03f, 0.13f); bits.Tri(mGlass, p, p + q * new Vector3(g, 0.004f, 0), p + q * new Vector3(g * Rnd(rng, 0.1f, 0.7f), 0.002f, g), Vector3.up); }
                var windy = into.z > 0.4f || into.x > 0.4f; if (rng.NextDouble() > (windy ? 0.72 : 0.3)) continue; var kindOf = rng.Next(3); var drift = P(kindOf == 2 ? "SnowDriftA" : "SnowDriftWall", foot.x + into.x * (kindOf == 2 ? 0.45f : 0.02f), foot.y - (kindOf == 2 ? 0.05f : 0), foot.z + into.z * (kindOf == 2 ? 0.45f : 0.02f), yaw, 1, false); if (drift) drift.transform.localScale = new Vector3(Rnd(rng, 0.5f, 0.95f) * (rng.Next(2) == 0 ? 1 : -1), Rnd(rng, 0.45f, 0.9f), Rnd(rng, 0.55f, 1.25f)) * (kindOf == 2 ? 0.7f : 1);
            }
            var sh = bits.Emit("Splinters", null, 0); if (sh) sh.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Wind that carries snow in, and torn net curtains: a few, where one looks at them
            foreach (var (x, y, z, yaw, curtain) in new[] { (-4.4f, 0f, ZH - 0.2f, S, false), (-15.8f, 0f, -ZH + 0.2f, N, true), (-22.4f, 0f, -ZH + 0.2f, N, false), (8.2f, 0f, -ZH + 0.2f, N, true), (22.4f, 0f, -ZH + 0.2f, N, true), (15.8f, 0f, -ZH + 0.2f, N, false), (-8.2f, 0f, -ZH + 0.2f, N, true), (11.5f, Up, -ZH + 0.2f, N, false), (-8.2f, Up, -ZH + 0.2f, N, true) }) { D("SnowIn", x, y + 0.8f, z, yaw); if (curtain && x is -8.2f or 22.4f) { var tear = y > 4 ? "CurtainTornLowC" : x > 0 ? "CurtainTornB" : "CurtainTornC"; if (!HasDread(tear)) tear = y > 4 ? "CurtainTornLow" : "CurtainTorn"; D(tear, x, y, z, yaw); } }
            foreach (var (x, y, z, yaw) in new[] { (-19f, 1.9f, -ZH + 0.2f, N), (19f, 1.9f, -ZH + 0.2f, N), (-11.5f, 1.9f, -ZH + 0.2f, N), (19f, Up + 1.9f, -ZH + 0.2f, N), (47.4f, Low + 1.9f, ESouth + 0.2f, N), (WWest + 0.2f, Low + 1.9f, -1.6f, E) }) D("MoonBeam", x, y, z, yaw);
        }

        /// <summary>Soot out of the windows that burned, up the white front, and stains over doors and in corners inside.</summary>
        static void Soot()
        {
            k.Group("Ruin_Decals"); var m = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/M_Decals.mat"); if (!m) { Debug.LogWarning("[HS] no M_Decals yet"); return; }
            void Stain(int cell, Vector3 at, Vector3 into, float w, float h, float far = 45, float roll = 0) { var d = k.Decal(m, at, into, roll, w, h, 0.3f); d.uvScale = Vector2.one / 4; d.uvBias = new Vector2(cell % 4 / 4f, 0.75f - cell / 4 / 4f); d.drawDistance = far; }
            foreach (var (f, c, plus, minus, wall, oval) in Openings())
            {
                if (c.Kind is Gap.Bare or Gap.Hatch || f.O.y < -3) continue; if (c.Kind == Gap.Breach) /* smoke only goes up: from the upper edge, gone after two metres */ { var ss = plus == mOut ? 1 : -1; var brim = c.Sill + c.H * 0.94f; Stain(1, f.O + f.N * (ss * f.H) + Vector3.up * (brim + 0.75f), -f.N * ss, c.W * 0.95f, 2.2f, 90); Stain(0, f.O - f.N * (ss * f.H) + Vector3.up * (brim + 0.45f), f.N * ss, c.W * 0.7f, 1.4f, 30); continue; } var rng = new Random(Mathf.RoundToInt(f.O.x * 19 + f.O.z * 11 + f.O.y * 3)); foreach (var s in new[] { 1, -1 })
                {
                    var side = s > 0 ? plus : minus; if (side == mOldBrick || side == mHedge) continue; var outside = side == mOut; if (outside && f.O.z > 5) continue; if (rng.NextDouble() > (outside ? 0.62 : 0.3)) continue; var tall = outside ? Rnd(rng, 1.5f, 2.5f) : Rnd(rng, 0.9f, 1.4f); var wide = c.W * Rnd(rng, 1.1f, 1.6f); var top = c.Top;
                    Stain(rng.Next(2), f.O + f.N * (s * f.H) + Vector3.up * (top + tall / 2 - 0.25f), -f.N * s, wide, tall, outside ? 75 : 30);
                }
            }
        }
    }
}
