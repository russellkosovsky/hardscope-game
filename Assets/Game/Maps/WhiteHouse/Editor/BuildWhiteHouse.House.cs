using System.Collections.Generic;
using UnityEditor;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// The state floor three weeks after the end. The gala was the last evening. Who lived through it shut the front door with furniture, slept in the Blue Room, laid the wounded on the gala table, hung up pictures of the missing in the East Room and made a last stand behind sandbags in the Cross Hall.
    /// Every room has one picture, one light and one kind of mess (S/briefs/WH_LOOK.md): luggage, cartridge cases, camp beds, triage, charcoal, tins, dancing shoes, photographs.
    /// Pieces of the ruin kit (whprops, dupper) go in with HMaybe: left out until they have landed. Holes, their heaps, snow and splinters at windows, barrels: whshell. Fire, wind, frights: D (whscare).
    /// Big things stand in the middle of a room, to be run around. Chairs and small things have no collider. No clock but the four of the secret: any other would be a wrong clue.
    /// Helpers of this file start with H, the other dressers share the class.
    /// </summary>
    public static partial class BuildWhiteHouse
    {
        static Material mChina, mGlassware, mPaper, mSilver, mGold, mBottle, mInk, mIvory, mCrystal, mDecalH;

        static partial void House()
        {
            mChina = Ready("Porcelain", SurfaceType.Glass); mGlassware = Ready("CrystalBright", SurfaceType.Glass); mPaper = Ready("PaperOld", SurfaceType.Wood); mInk = Ready("LacquerBlack", SurfaceType.Wood); mIvory = Ready("Ivory", SurfaceType.Wood); mCrystal = Ready("Crystal", SurfaceType.Glass); mBottle = Ready("EnamelGreen", SurfaceType.Glass); mDecalH = Ready("Decals", SurfaceType.Concrete);
            mSilver = Own("Silver", SurfaceType.Metal); mGold = Own("GoldLeaf", SurfaceType.Metal);
            // A fault in one room must not stop the build of the whole house: it is said loudly, and the room stays as far as it got
            foreach (var room in new System.Action[] { EntranceHall, CrossHall, BlueRoom, StateDining, RedRoom, Pantry, EastRoom, GreenRoom }) try { room(); } catch (System.Exception e) { _parts.Clear(); Debug.LogError($"[HS] CHECK dressing of {room.Method.Name} stopped: {e}"); }
        }

        // ================================================================ helpers
        const float WallS = -10.8f, WallN = 10.8f, HallN = 2.35f, HallS = -1.35f, ParlourN = -1.65f;
        /// <summary>A place seen from another: x to its right, z in front of it.</summary>
        static Vector3 HAt(Vector3 o, float yaw, float x, float y, float z) => o + Quaternion.Euler(0, yaw, 0) * new Vector3(x, y, z);
        static GameObject HP(string n, Vector3 at, float yaw, float scale = 1, bool collide = false) => P(n, at.x, at.y, at.z, yaw, scale, collide);
        /// <summary>Lying or leaning.</summary>
        static GameObject HTip(string n, float x, float y, float z, float rx, float ry, float rz, float scale = 1, bool collide = false) => k.Prop(n, new Vector3(x, y, z), Quaternion.Euler(rx, ry, rz), scale, collide);
        /// <summary>A prop that is still being made: placed when it is there.</summary>
        static GameObject HMaybe(string n, float x, float y, float z, float yaw = 0, float scale = 1, bool collide = false) => k.HasProp(n) ? P(n, x, y, z, yaw, scale, collide) : null;

        enum HD { SootTongue, SootTongue2, SootRound, SootCorner, Hand, Smear, Pool, Spray, AshHeap, AshDrift, Boots, Snow, Frost, Frost2, FrostEdge, FrostStar }
        static void HStain(HD d, Vector3 at, Vector3 into, float roll, float w, float h, float fade = 1, float depth = 0.3f) { var p = k.Decal(mDecalH, at, into, roll, w, h, depth); var i = (int)d; p.uvScale = Vector2.one / 4; p.uvBias = new Vector2(i % 4 / 4f, 0.75f - i / 4 / 4f); p.fadeFactor = fade; p.drawDistance = 30; }
        /// <summary>On the floor. What was dragged wears the trails of M_RuinDecals: the smear of M_Decals is a hand, and stretched over two metres it was the hand of a giant.</summary>
        static void HFloor(HD d, float x, float z, float roll, float w, float h, float fade = 1, float y = 0)
        {
            if (d != HD.Smear) { HStain(d, new Vector3(x, y, z), Vector3.down, roll, w, h, fade, 0.16f); return; }
            var p = k.Decal(Ready("RuinDecals", SurfaceType.Concrete), new Vector3(x, y, z), Vector3.down, roll, w, h, 0.16f); p.uvScale = Vector2.one / 4; p.uvBias = new Vector2(Mathf.RoundToInt(Mathf.Abs(x * 10 + z * 3)) % 3 == 0 ? 0.75f : 0.5f, 0.75f); p.fadeFactor = fade; p.drawDistance = 30;
        }

        static void HCell(string atlas, int cell, Vector3 at, Vector3 into, float roll, float w, float h, float depth) { var p = k.Decal(Ready(atlas, SurfaceType.Concrete), at, into, roll, w, h, depth); p.uvScale = Vector2.one / 4; p.uvBias = new Vector2(cell % 4 / 4f, 0.75f - cell / 4 / 4f); p.drawDistance = 30; }
        /// <summary>Blood that has soaked into linen, M_LinenStain: 0 a pool from above, 1 the edge of a table with runs, 2 wiped fingers (3 is the hand under the ice of the fountain).</summary>
        static void HSoak(int cell, Vector3 at, Vector3 into, float roll, float w, float h, float depth, float fade = 1) { var p = k.Decal(Ready("LinenStain", SurfaceType.Concrete), at, into, roll, w, h, depth); p.uvScale = Vector2.one / 2; p.uvBias = new Vector2(cell % 2 / 2f, 0.5f - cell / 2 / 2f); p.fadeFactor = fade; p.drawDistance = 30; }
        /// <summary>Table cloth of the gala three weeks later: grey, no longer white.</summary>
        static GameObject HLinen(GameObject g) { if (!g) return g; var dull = Tint("LinenGala", "LinenWhite", new Color(0.60f, 0.555f, 0.475f), SurfaceType.Dirt); foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(m => m && m.name.Contains("LinenWhite") ? dull : m).ToArray(); return g; }
        /// <summary>A cell of M_RuinDecals (PROPS.md): 0, 1 pools, 2, 3 trails, 4 hands, 5 hand slid down, 8, 9 bullet rows, 10 shots, 11 claws, 12 water from the cornice, 15 boots in blood.</summary>
        static void HRuin(int cell, float x, float y, float z, Vector3 into, float roll, float w, float h = 0) => HCell("RuinDecals", cell, new Vector3(x, y, z), into, roll, w, h > 0 ? h : w, 0.2f);
        /// <summary>A cell of M_Scrawls: 0 to 3 tallies, 4 arrow, 6 DO NOT SLEEP HERE, 8 NO MORE ROOM, 11 WE WAITED, 12 QUIET, 14 DO NOT OPEN, 15 9 LEFT.</summary>
        static void HScrawl(int cell, float x, float y, float z, Vector3 into, float roll, float w) => HCell("Scrawls", cell, new Vector3(x, y, z), into, roll, w, w, 0.2f);
        static readonly Vector3 HN = Vector3.forward, HS = Vector3.back, HE = Vector3.right, HW = Vector3.left, HD_ = Vector3.down;

        static void HCurtain(string n, float x, float z, float yaw) => HChar(P(n, x, 0.004f, z, yaw, 1, false), 0.42f);
        /// <summary>Picture on a wall, its middle 'y' above the floor.</summary>
        static void HPicture(string n, float x, float y, float z, float yaw, float roll = 0) { if (k.HasProp(n)) k.Prop(n, new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, roll), 1, false); }

        /// <summary>Turned shape added to a mesh, standing or lying: (radius, height) from bottom to top.</summary>
        static void HTurn(Shape s, Material m, Vector3 at, Quaternion q, int sides, params (float r, float y)[] p)
        {
            for (var i = 0; i + 1 < p.Length; i++)
            {
                var (r0, y0) = p[i]; var (r1, y1) = p[i + 1]; var slope = new Vector2(y1 - y0, r0 - r1); if (slope.sqrMagnitude < 1e-9f) continue; slope.Normalize(); var disc = Mathf.Abs(y1 - y0) < 0.3f * Mathf.Abs(r1 - r0); // its texture lies flat on it; wound round it was a sunburst
                for (var j = 0; j < sides; j++)
                {
                    float a = j * Mathf.PI * 2 / sides, b = (j + 1) * Mathf.PI * 2 / sides; Vector3 ca = new(Mathf.Cos(a), 0, Mathf.Sin(a)), cb = new(Mathf.Cos(b), 0, Mathf.Sin(b)), na = q * (ca * slope.x + Vector3.up * slope.y), nb = q * (cb * slope.x + Vector3.up * slope.y);
                    s.Quad(m, new[] { at + q * (ca * r0 + Vector3.up * y0), at + q * (cb * r0 + Vector3.up * y0), at + q * (cb * r1 + Vector3.up * y1), at + q * (ca * r1 + Vector3.up * y1) }, new[] { na, nb, nb, na }, disc ? new Vector2[] { new(ca.x * r0, ca.z * r0), new(cb.x * r0, cb.z * r0), new(cb.x * r1, cb.z * r1), new(ca.x * r1, ca.z * r1) } : new Vector2[] { new(a * 0.1f, y0), new(b * 0.1f, y0), new(b * 0.1f, y1), new(a * 0.1f, y1) });
                }
            }
        }
        static void HPlate(Shape s, Vector3 at, Quaternion q) => HTurn(s, mChina, at, q, 16, (0.07f, 0), (0.075f, 0.006f), (0.13f, 0.02f), (0.132f, 0.023f), (0.08f, 0.011f), (0, 0.010f));
        static void HGlass(Shape s, Vector3 at, Quaternion q) => HTurn(s, mCrystal, at, q, 10, (0.034f, 0), (0.034f, 0.003f), (0.005f, 0.008f), (0.004f, 0.085f), (0.026f, 0.105f), (0.034f, 0.14f), (0.028f, 0.19f));
        static void HBottle(Shape s, Vector3 at, Quaternion q) => HTurn(s, mBottle, at, q, 12, (0, 0), (0.038f, 0), (0.038f, 0.2f), (0.014f, 0.245f), (0.013f, 0.31f), (0, 0.31f));
        static Quaternion HLying(Random r) => Quaternion.Euler(0, Rnd(r, 0, 360), 0) * Quaternion.Euler(90, 0, 0);

        /// <summary>Splinters lying about a point, thick in the middle, thin outside.</summary>
        static void HShards(Shape s, Material m, Random r, float x, float z, float radius, int count, float big, float y = 0.004f)
        {
            for (var i = 0; i < count; i++)
            {
                var a = Rnd(r, 0, 6.283f); var d = radius * Mathf.Pow((float)r.NextDouble(), 0.8f); var c = new Vector3(x + Mathf.Cos(a) * d, y, z + Mathf.Sin(a) * d); var w = big * Rnd(r, 0.25f, 1); var q = Quaternion.Euler(Rnd(r, -9, 9), Rnd(r, 0, 360), Rnd(r, -9, 9)); var up = q * Vector3.up; var lift = Vector3.up * w * 0.2f;
                Vector3 p0 = c + lift + q * new Vector3(-w, 0, -w * 0.4f), p1 = c + lift + q * new Vector3(w * Rnd(r, 0.4f, 1), 0, -w * Rnd(r, 0.2f, 0.8f)), p2 = c + lift + q * new Vector3(Rnd(r, -0.4f, 0.4f) * w, 0, w); s.Tri(m, p0, p1, p2, up);
            }
        }
        /// <summary>Loose sheets; staves = written music.</summary>
        static void HSheets(Shape s, Random r, float x, float z, float rx, float rz, int count, bool staves, float y = 0.006f)
        {
            for (var i = 0; i < count; i++)
            {
                var c = new Vector3(x + Rnd(r, -rx, rx), y + i * 0.0012f, z + Rnd(r, -rz, rz)); var q = Quaternion.Euler(Rnd(r, -1.5f, 1.5f), Rnd(r, 0, 360), Rnd(r, -1.5f, 1.5f)); HSheet(s, c, q, staves);
            }
        }
        static void HSheet(Shape s, Vector3 c, Quaternion q, bool staves)
        {
            var up = q * Vector3.up; Vector3 L(float a, float b, float h = 0) => c + q * new Vector3(a, h, b); s.Flat(mPaper, L(-0.115f, -0.155f), L(0.115f, -0.155f), L(0.115f, 0.155f), L(-0.115f, 0.155f), up); s.Flat(mPaper, L(-0.115f, -0.155f, -0.001f), L(0.115f, -0.155f, -0.001f), L(0.115f, 0.155f, -0.001f), L(-0.115f, 0.155f, -0.001f), -up); if (!staves) return;
            for (var j = 0; j < 5; j++) { var z = -0.12f + j * 0.058f; for (var l = 0; l < 2; l++) s.Flat(mInk, L(-0.095f, z + l * 0.014f, 0.0025f), L(0.095f, z + l * 0.014f, 0.0025f), L(0.095f, z + l * 0.014f + 0.0022f, 0.0025f), L(-0.095f, z + l * 0.014f + 0.0022f, 0.0025f), up); for (var n = 0; n < 6; n++) { var nx = -0.08f + n * 0.03f; var nz = z + (n * 7 + j * 3) % 4 * 0.005f; s.Flat(mInk, L(nx, nz, 0.0026f), L(nx + 0.006f, nz, 0.0026f), L(nx + 0.006f, nz + 0.006f, 0.0026f), L(nx, nz + 0.006f, 0.0026f), up); } }
        }
        /// <summary>A music stand of black iron. tilt lays it down.</summary>
        static void HStand(Shape s, float x, float z, float yaw, bool fallen)
        {
            var o = new Vector3(x, fallen ? 0.03f : 0, z); var q = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(fallen ? 88 : 0, 0, 0); void B(Vector3 c, Vector3 size, Quaternion t) => Part(mIron, o + q * c, size, q * t); B(new Vector3(0, 0.6f, 0), new Vector3(0.018f, 1.1f, 0.018f), Quaternion.identity);
            for (var i = 0; i < 3; i++) { var t = Quaternion.Euler(0, i * 120 + 60, 0); B(t * new Vector3(0, 0.1f, 0.13f), new Vector3(0.014f, 0.014f, 0.32f), t * Quaternion.Euler(36, 0, 0)); }
            var desk = Quaternion.Euler(-24, 0, 0); B(new Vector3(0, 1.22f, 0), new Vector3(0.46f, 0.32f, 0.006f), desk); B(new Vector3(0, 1.075f, -0.035f), new Vector3(0.46f, 0.012f, 0.05f), desk); if (!fallen) HSheet(s, o + q * new Vector3(-0.04f, 1.235f, -0.012f), q * desk * Quaternion.Euler(-90, 0, 0), true);
        }
        /// <summary>What stands on a mantel (left, right), soot, the picture over it. The fireplace itself stands with its marker in .Gameplay.</summary>
        static void HHearth(Vector3 at, float yaw, string left, string right, string picture, float roll) { if (left != null) HP(left, HAt(at, yaw, -0.72f, 1.354f, 0.2f), yaw + 12); if (right != null) HP(right, HAt(at, yaw, 0.72f, 1.354f, 0.2f), yaw - 9); var p = HAt(at, yaw, 0, 2.42f, 0.012f); if (picture != null) HPicture(picture, p.x, p.y, p.z, yaw, roll); HStain(HD.SootTongue, HAt(at, yaw, 0, 1.25f, 0.46f), Quaternion.Euler(0, yaw, 0) * Vector3.back, 0, 1.1f, 0.6f, 0.55f, 0.12f); }

        /// <summary>Empty cartridge cases, a handful to a hundred.</summary>
        static void HCases(Shape s, Random r, float x, float z, float radius, int count, float y = 0.006f) { for (var i = 0; i < count; i++) { var a = Rnd(r, 0, 6.283f); var d = radius * Mathf.Sqrt((float)r.NextDouble()); HTurn(s, mBrass, new Vector3(x + Mathf.Cos(a) * d, y, z + Mathf.Sin(a) * d), HLying(r), 5, (0, 0), (0.0075f, 0), (0.0075f, 0.046f), (0.005f, 0.06f)); } }
        // The wall of the missing: 24 people as they were alive, flyers, notes. All of it is cut from one picture; what hangs where, how large and how crooked stands in missing.json. Both come from Tools/maps/whitehouse/missing_wall.py, the people from missing.py
        [System.Serializable] class HPiece { public string n, k; public float[] parts, u; public float w, h; }
        [System.Serializable] class HHung { public int i, l, p, t; public float x, y, r, s, c; public float[] q; }
        [System.Serializable] class HWall { public HPiece[] items; public HHung[] wall; }
        /// <summary>at = its middle on the wall, yaw = where the wall looks. Every sheet lies a millimetre over the one below, the upper ones curl at their lower edge; heads of pins and strips of tape. One mesh, one material.</summary>
        static void HMissing(string name, Vector3 at, float yaw)
        {
            var all = JsonUtility.FromJson<HWall>(System.IO.File.ReadAllText("Tools/maps/whitehouse/missing.json")); var m = Ready("Missing", SurfaceType.Wood); var s = new Shape(); var q = Quaternion.Euler(0, yaw, 0); var pin0 = System.Array.FindIndex(all.items, o => o.k == "pin"); var tape0 = System.Array.FindIndex(all.items, o => o.k == "tape");
            foreach (var o in all.wall)
            {
                var it = all.items[o.i]; var cut = o.q is { Length: 4 }; var f = cut ? o.q : new[] { 0f, 0, 1, 1 }; float w = it.w * o.s * Mathf.Abs(f[2] - f[0]), h = it.h * o.s * (f[3] - f[1]), co = Mathf.Cos(o.r * Mathf.Deg2Rad), si = Mathf.Sin(o.r * Mathf.Deg2Rad), deep = 0.0022f + o.l * 0.0011f;
                // u to the right, v down, from 0 to 1 over what is shown, seen from the room; r turns with the clock
                float Lift(float u, float v) => o.c * (0.55f * Mathf.Pow(v, 2.2f) + 0.45f * Mathf.Pow(Mathf.Abs(2 * u - 1), 2.5f) * Mathf.Pow(v, 1.5f)); Vector3 On(float u, float v, float d) { float x = (u - 0.5f) * w, y = (0.5f - v) * h; return at + q * new Vector3(-(o.x + x * co + y * si), o.y - x * si + y * co, d); } Vector3 P(float u, float v) => On(u, v, deep + Lift(u, v));
                Vector2 Uv(HPiece i, float u, float v) => new(Mathf.Lerp(i.u[0], i.u[2], u), Mathf.Lerp(i.u[3], i.u[1], v)); Vector3 N(float u, float v) { const float e = 0.02f; var n = Vector3.Cross(P(u + e, v) - P(u - e, v), P(u, v + e) - P(u, v - e)).normalized; return Vector3.Dot(n, q * Vector3.forward) < 0 ? -n : n; }
                void Patch(float u0, float v0, float u1, float v1) { int nu = o.c > 0.004f ? Mathf.Max(1, Mathf.RoundToInt(5 * (u1 - u0))) : 1, nv = o.c > 0.004f ? Mathf.Max(1, Mathf.RoundToInt(6 * (v1 - v0))) : 1; for (var i = 0; i < nu; i++) for (var j = 0; j < nv; j++) { float a = Mathf.Lerp(u0, u1, i / (float)nu), b = Mathf.Lerp(u0, u1, (i + 1f) / nu), c = Mathf.Lerp(v0, v1, j / (float)nv), d = Mathf.Lerp(v0, v1, (j + 1f) / nv); Vector2 T(float u, float v) => Uv(it, Mathf.Lerp(f[0], f[2], u), Mathf.Lerp(f[1], f[3], v)); s.Quad(m, new[] { P(a, d), P(b, d), P(b, c), P(a, c) }, new[] { N(a, d), N(b, d), N(b, c), N(a, c) }, new[] { T(a, d), T(b, d), T(b, c), T(a, c) }); } }
                if (cut || it.parts is not { Length: > 0 }) Patch(0, 0, 1, 1); else for (var i = 0; i + 3 < it.parts.Length; i += 4) Patch(it.parts[i], it.parts[i + 1], it.parts[i + 2], it.parts[i + 3]);
                var n0 = q * Vector3.forward; if (o.p >= 0)
                {
                    var head = new (float r, float y)[] { (0.0014f, 0), (0.0014f, 0.004f), (0.0046f, 0.0048f), (0.0052f, 0.0085f), (0.0034f, 0.0115f), (0, 0.0122f) }; var c = P(0.5f, 0.045f); var uv = Uv(all.items[pin0 + o.p % 6], 0.5f, 0.5f); Vector3 R(int i, float r, float y) { var a = i * Mathf.PI / 4; return c + q * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, y); }
                    for (var e = 0; e + 1 < head.Length; e++) for (var i = 0; i < 8; i++) { var (r0, y0) = head[e]; var (r1, y1) = head[e + 1]; Vector3 Side(int j) => (q * new Vector3(Mathf.Cos(j * Mathf.PI / 4) * (y1 - y0), Mathf.Sin(j * Mathf.PI / 4) * (y1 - y0), r0 - r1)).normalized; s.Quad(m, new[] { R(i, r0, y0), R(i + 1, r0, y0), R(i + 1, r1, y1), R(i, r1, y1) }, new[] { Side(i), Side(i + 1), Side(i + 1), Side(i) }, new[] { uv, uv, uv, uv }); }
                }
                foreach (var (bit, u) in new[] { (1, 0.05f), (2, 0.95f) })
                {
                    if ((o.t & bit) == 0) continue; var tape = all.items[tape0 + (o.i + bit) % 3]; var turn = (o.r + (bit == 1 ? -41 : 38)) * Mathf.Deg2Rad; var mid = On(u, 0.03f, deep + Lift(u, 0.03f) + 0.0012f); Vector3 E(float a, float b) { float x = (a - 0.5f) * tape.w, y = (0.5f - b) * tape.h; return mid + q * new Vector3(-(x * Mathf.Cos(turn) + y * Mathf.Sin(turn)), y * Mathf.Cos(turn) - x * Mathf.Sin(turn), 0); }
                    s.Quad(m, new[] { E(0, 1), E(1, 1), E(1, 0), E(0, 0) }, new[] { n0, n0, n0, n0 }, new[] { Uv(tape, 0, 1), Uv(tape, 1, 1), Uv(tape, 1, 0), Uv(tape, 0, 0) });
                }
            }
            s.Emit(name, null, 0);
        }
        /// <summary>A line scratched or painted on a wall, through points given in metres to the right and up, seen from the room. at = the wall, yaw = where it looks.</summary>
        static void HLine(Shape s, Material m, Vector3 at, float yaw, float thick, params Vector2[] p)
        {
            var q = Quaternion.Euler(0, yaw, 0); for (var i = 0; i + 1 < p.Length; i++) { var d = (p[i + 1] - p[i]).normalized * thick / 2; var n = new Vector2(-d.y, d.x); Vector3 L(Vector2 v) => at + q * new Vector3(-v.x, v.y, 0.006f); s.Flat(m, L(p[i] - d - n), L(p[i + 1] + d - n), L(p[i + 1] + d + n), L(p[i] - d + n), q * Vector3.forward); }
        }
        /// <summary>Up to five days, the fifth across the four.</summary>
        static void HDays(Shape s, Random r, Vector3 at, float yaw, int days) { for (var i = 0; i < Mathf.Min(days, 4); i++) { var x = i * 0.045f - 0.07f + Rnd(r, -0.006f, 0.006f); HLine(s, mIvory, at, yaw, 0.008f, new Vector2(x, 0), new Vector2(x + Rnd(r, -0.012f, 0.012f), Rnd(r, 0.13f, 0.17f))); } if (days > 4) HLine(s, mIvory, at, yaw, 0.008f, new Vector2(-0.1f, 0.03f), new Vector2(0.1f, 0.13f)); }
        /// <summary>1 to 9 in strokes of a brush, 'size' high.</summary>
        static void HNumber(Shape s, Vector3 at, float yaw, float size, int n)
        {
            var p = n switch { 1 => new[] { 0.1f, 0.8f, 0.3f, 1, 0.3f, 0 }, 2 => new[] { 0, 0.8f, 0.2f, 1, 0.5f, 0.95f, 0.55f, 0.7f, 0, 0, 0.6f, 0 }, 3 => new[] { 0, 0.95f, 0.5f, 1, 0.5f, 0.6f, 0.2f, 0.52f, 0.55f, 0.4f, 0.5f, 0.03f, 0, 0 }, 4 => new[] { 0.45f, 0, 0.45f, 1, 0, 0.35f, 0.65f, 0.35f }, 5 => new[] { 0.55f, 1, 0.05f, 1, 0.05f, 0.58f, 0.5f, 0.55f, 0.5f, 0.05f, 0, 0 }, 6 => new[] { 0.5f, 1, 0.1f, 0.6f, 0, 0.1f, 0.4f, 0, 0.55f, 0.35f, 0.1f, 0.45f }, _ => new[] { 0, 1, 0.6f, 1, 0.2f, 0 } };
            var v = new Vector2[p.Length / 2]; for (var i = 0; i < v.Length; i++) v[i] = new Vector2(p[i * 2] - 0.3f, p[i * 2 + 1]) * size; var r = new Random(n * 31); for (var pass = 0; pass < 2; pass++) { var w = new Vector2[v.Length]; for (var i = 0; i < w.Length; i++) w[i] = v[i] + new Vector2(Rnd(r, -0.035f, 0.035f), Rnd(r, -0.045f, 0.035f)) * size; HLine(s, mIvory, at + Quaternion.Euler(0, yaw, 0) * Vector3.forward * (pass * 0.002f), yaw, size * (pass == 0 ? 0.115f : 0.05f), w); } // bright: a darker chalk was lost on this wall
        }
        /// <summary>One evening shoe, toe towards +Z of the yaw.</summary>
        static void HShoe(Shape s, Material m, Vector3 at, float yaw, bool lady)
        {
            var q = Quaternion.Euler(0, yaw, 0); const int n = 10; Vector3 P(int i, float k2, float y) { var a = i * Mathf.PI * 2 / n; var z = Mathf.Sin(a) * 0.135f; var w = (z > 0 ? 0.045f : 0.034f) * Mathf.Cos(a); var lift = lady ? Mathf.Lerp(0.06f, 0, Mathf.InverseLerp(-0.1f, 0.05f, z)) : 0; return at + q * new Vector3(w * k2, y + lift, z * k2); } float Top(int i) => Mathf.Lerp(0.055f, 0.03f, Mathf.InverseLerp(-0.13f, 0.12f, Mathf.Sin(i * Mathf.PI * 2 / n) * 0.135f));
            for (var i = 0; i < n; i++) { Vector3 a = P(i, 1, 0.004f), b = P(i + 1, 1, 0.004f), c = P(i + 1, 0.82f, Top(i + 1)), d = P(i, 0.82f, Top(i)); var nn = Vector3.Cross(b - a, d - a).normalized; if (Vector3.Dot(nn, a - at - q * new Vector3(0, 0, 0)) < 0) nn = -nn; s.Flat(m, a, b, c, d, nn); var mid = at + q * new Vector3(0, lady ? 0.05f : 0.036f, 0); s.Tri(i is >= 1 and <= 3 ? m : mInk, mid, c, d, Vector3.up); } if (lady) HTurn(s, m, at + q * new Vector3(0, 0, -0.1f), Quaternion.identity, 6, (0.006f, 0), (0.014f, 0.062f));
        }
        /// <summary>Red runner that was pushed together: 2 m wide, 'length' along +Z of the yaw from 'from', in three to five folds.</summary>
        static void HRucked(Random r, float x, float z, float yaw, float length)
        {
            var s = new Shape(); var q = Quaternion.Euler(0, yaw, 0); var folds = new (float at, float h, float w, float lean)[4]; for (var i = 0; i < 4; i++) folds[i] = (length * (0.3f + 0.13f * i) + Rnd(r, -0.06f, 0.06f), Rnd(r, 0.05f, 0.13f), Rnd(r, 0.05f, 0.09f), Rnd(r, -0.12f, 0.12f)); float H(float a, float b) { var h = 0.004f; foreach (var f in folds) { var d = (b - f.at - f.lean * a) / f.w; h += f.h * Mathf.Exp(-d * d) * (0.75f + 0.25f * Mathf.Sin(a * 2.3f + f.at * 9)); } return h; }
            const int nz = 60; var red = k.Surface("CarpetRedFilthy"); var gold = Tint("RunnerBorder", "VelvetGold", new Color(0.42f, 0.36f, 0.26f), SurfaceType.Wood, 0.05f); foreach (var (a0, a1, m, n) in new[] { (-1f, -0.88f, red, 1), (-0.88f, -0.8f, gold, 1), (-0.8f, 0.8f, red, 10), (0.8f, 0.88f, gold, 1), (0.88f, 1f, red, 1) }) for (var i = 0; i < n; i++) for (var j = 0; j < nz; j++)
                    {
                        float x0 = Mathf.Lerp(a0, a1, i / (float)n), x1 = Mathf.Lerp(a0, a1, (i + 1f) / n), z0 = length * j / nz, z1 = length * (j + 1) / nz; Vector3 V(float a, float b) => new Vector3(x, 0, z) + q * new Vector3(a, H(a, b), b); Vector3 Up(float a, float b) => q * new Vector3((H(a - 0.01f, b) - H(a + 0.01f, b)) / 0.02f, 1, (H(a, b - 0.01f) - H(a, b + 0.01f)) / 0.02f).normalized; s.Quad(m, new[] { V(x0, z0), V(x1, z0), V(x1, z1), V(x0, z1) }, new[] { Up(x0, z0), Up(x1, z0), Up(x1, z1), Up(x0, z1) }, new Vector2[] { new(x0, z0), new(x1, z0), new(x1, z1), new(x0, z1) });
                    }
            s.Emit("Runner_Rucked", null, 0);
        }
        /// <summary>Two long scratches in the floor, from something heavy that was dragged through these points.</summary>
        static void HScrape(Shape s, float wide, params Vector2[] p) { var pale = Tint("Scrape", "ConcreteWorn", new Color(0.62f, 0.58f, 0.51f), SurfaceType.Tile, 0.05f); foreach (var e in new[] { -1, 1 }) for (var i = 0; i + 1 < p.Length; i++) { Vector2 A(int j) { var d = (p[Mathf.Min(j + 1, p.Length - 1)] - p[Mathf.Max(j - 1, 0)]).normalized; return p[j] + new Vector2(-d.y, d.x) * (e * wide / 2); } Vector2 a = A(i), b = A(i + 1), n = new Vector2(-(b - a).y, (b - a).x).normalized * 0.016f; Vector3 V(Vector2 v) => new(v.x, 0.0035f, v.y); s.Flat(pale, V(a - n), V(b - n), V(b + n), V(a + n), Vector3.up); } }
        /// <summary>Sandbags of the Outpost, breast high; they have no collision of their own.</summary>
        static void HBags(string n, float x, float z, float yaw, float w, float h) { var g = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Maps/Outpost/Props/{n}/P_{n}.prefab"); if (!g) return; var o = (GameObject)PrefabUtility.InstantiatePrefab(g); k.Adopt(o); o.transform.SetPositionAndRotation(new Vector3(x, 0, z), Quaternion.Euler(0, yaw, 0)); if (w <= 0) return; var c = new GameObject("Bags_Solid").AddComponent<BoxCollider>(); k.Adopt(c.gameObject); c.transform.SetPositionAndRotation(new Vector3(x, h / 2, z), Quaternion.Euler(0, yaw, 0)); c.size = new Vector3(w, h, 0.62f); c.sharedMaterial = CalibrationScene.Phys("S_Dirt"); }
        /// <summary>A pan on a hook, its rim down. at = the hook.</summary>
        static void HPan(Shape s, Vector3 at, float yaw, float radius) { var q = Quaternion.Euler(0, yaw, 0); Part(mIron, at + Vector3.down * 0.16f, new Vector3(0.018f, 0.32f, 0.008f), q); HTurn(s, Own("Bronze", SurfaceType.Metal), at + Vector3.down * (0.32f + radius), q * Quaternion.Euler(90, 0, 0), 18, (0, 0), (radius * 0.9f, 0), (radius, 0.07f), (radius * 0.96f, 0.07f), (radius * 0.87f, 0.006f), (0, 0.006f)); }
        /// <summary>The same prop with one of its surfaces exchanged, by a part of the material's name: clean carpet for filthy, white linen for bloody.</summary>
        static GameObject HSwap(GameObject g, string part, string surface) { var to = AssetDatabase.LoadAssetAtPath<Material>($"{Art}Surfaces/{surface}/M_{surface}.mat"); if (g && to) foreach (var o in g.GetComponentsInChildren<MeshRenderer>(true)) { var all = o.sharedMaterials; for (var i = 0; i < all.Length; i++) if (all[i] && all[i].name.Contains(part)) all[i] = to; o.sharedMaterials = all; } return g; }
        static void HWood(GameObject g) => HSwap(g, "GoldLeaf", "WalnutDark");
        /// <summary>The same prop, charred: copies of its materials, nearly black.</summary>
        static GameObject HChar(GameObject g, float left = 0.16f)
        {
            if (g) foreach (var o in g.GetComponentsInChildren<MeshRenderer>(true)) { var all = o.sharedMaterials; for (var i = 0; i < all.Length; i++) { var m = PropBuilder.Load(Dir("Materials"), $"M_H_Burnt{Mathf.RoundToInt(left * 100)}_{all[i].name[2..]}"); m.shader = all[i].shader; m.CopyPropertiesFromMaterial(all[i]); m.SetColor("_BaseColor", all[i].GetColor("_BaseColor") * new Color(left, left * 0.92f, left * 0.85f, 1)); m.SetFloat("_Smoothness", 0.12f); UnityEditor.EditorUtility.SetDirty(m); all[i] = m; } o.sharedMaterials = all; } return g;
        }
        /// <summary>Pieces of the ruin kit in a row: name, x, z, yaw. y = what they lie on.</summary>
        static void HKit(float y, bool collide, params (string n, float x, float z, float yaw)[] all) { foreach (var (n, x, z, yaw) in all) HMaybe(n, x, y, z, yaw, 1, collide); }

        // ================================================================ Entrance Hall
        static void EntranceHall()
        {
            k.Group("Dress_EntranceHall"); var r = new Random(101); var s = new Shape(); const float up = 0.003f; HSwap(P("RunnerRed", 0, up, 3.5f, 0, 1, false), "CarpetRed", "CarpetRedFilthy"); HRucked(r, 0.1f, 5.5f, 2, 3.4f);
            // The front door, buried from inside
            // Two towers of furniture, the door free between them: it is nailed up, and now and then something knocks from outside (whscare)
            HMaybe("BarricadeA", -2.62f, 0, WallN - 0.72f, S + 4, 0.9f, true); HMaybe("BarricadeB", 2.7f, 0, WallN - 0.75f, S - 3, 0.84f, true); HTip("SofaCream", 2.6f, 1.75f, 10.35f, 10, 176, -12); HTip("TableRound", -2.3f, 1.6f, 10.35f, 62, 20, 10); HTip("ArmchairRed", 3.1f, 2.45f, 10.35f, 30, 150, 100); HWood(HTip("ChairGala", -2.9f, 2.45f, 10.35f, 40, 150, 100)); HWood(HTip("ChairGala", 2.1f, 2.65f, 10.35f, 160, 20, 20)); HWood(HTip("ChairGala", -1.9f, 2.35f, 10.25f, 60, 200, 40)); HMaybe("CoatHeapA", -2.4f, 1.35f, 9.95f, 10); HMaybe("CoatHeapB", 1.3f, 0.02f, 8.9f, 190); HWood(HTip("ChairGalaFallen", 1.45f, 0, 9.7f, 0, 70, 0));
            // Pale things catch the light of the barrel: a white door, a cream chair, a sheet
            HTip("DoorLeafWhite", -1.75f, 0.02f, 9.42f, -17, 172, 4); HTip("ArmchairCream", -3.35f, 1.2f, 10.2f, 18, 200, 24); HTip("DoorLeafWhite", 3.3f, 0.02f, 9.4f, -20, 188, -6); HMaybe("SheetThrown", 2.2f, 1.45f, 9.85f, 80);
            if (D("DoorPlanks", 0, 0, WallN - 0.1f, S) == null) for (var i = 0; i < 6; i++) Part(Own("PlankRaw", SurfaceType.Wood), new Vector3(Rnd(r, -0.1f, 0.1f), 0.7f + i * 0.36f + Rnd(r, -0.05f, 0.05f), 10.74f - i % 2 * 0.026f), new Vector3(Rnd(r, 2.6f, 3.0f), Rnd(r, 0.14f, 0.2f), 0.024f), Quaternion.Euler(0, 0, Rnd(r, -9, 9))); Flush("Hall_Planks", false, 0.003f);
            // Two dozen cases that never left. The middle stays free: here the night begins
            var at = 0; foreach (var (x, z) in new[] { (2.6f, 8.75f), (3.2f, 9.2f), (3.35f, 8.55f), (2.7f, 8.1f), (3.45f, 7.95f), (2.05f, 8.15f), (2.6f, 7.45f), (3.9f, 8.9f), (-1.7f, 8.8f), (-2.35f, 8.7f), (-2.0f, 8.15f), (-2.75f, 8.15f), (-3.1f, 8.8f), (-2.4f, 7.55f), (3.6f, 6.2f), (-1.6f, 5.6f), (1.9f, 3.9f) }) { var yaw = Rnd(r, -35, 35) + (at % 2) * 90; if (at is 2 or 11) P("TrunkOld", x, 0, z, yaw, 0.9f, false); else HMaybe(at is 5 or 10 or 14 ? "SuitcaseOpen" : "SuitcaseShut", x, up, z, yaw, Rnd(r, 0.92f, 1.08f)); at++; } HMaybe("ClothesPile", 2.9f, 0, 7.9f, 40); HMaybe("ClothesPile", -2.7f, 0, 7.6f, 200); HMaybe("HatTop", 1.3f, 0.016f, 6.4f, 40); P("TeddyBear", -1.7f, 0.0f, 6.6f, 160, 1, false);
            // The trail runs to the pile and ends under it
            for (var i = 0; i < 5; i++) HRuin(2 + i % 2, 0.04f * (i % 2), 0, 2.2f + i * 1.55f, HD_, Rnd(r, -5, 5), 1.1f, 2.2f); HRuin(15, -0.9f, 0, 6.6f, HD_, 12, 1.3f); HScrawl(6, -2.45f, 2.15f, WallN, HN, 2, 1.4f); HRuin(12, 5.9f, 3.3f, WallN, HN, 0, 1.6f, 2); HRuin(12, 6.85f, 3.3f, 5.0f, HE, 0, 1.8f, 2); HFloor(HD.Pool, -0.75f, 9.35f, 30, 1.8f, 1.4f, 0.95f); HFloor(HD.Pool, 0.0f, 10.2f, 200, 1.5f, 0.9f, 0.9f); HMaybe("ArmUnder", -1.45f, 0.004f, 9.75f, 128); HStain(HD.Hand, new Vector3(1.32f, 1.5f, 10.8f), Vector3.forward, 8, 0.30f, 0.30f, 0.9f); HStain(HD.Smear, new Vector3(-1.45f, 1.7f, 10.8f), Vector3.forward, 80, 0.26f, 0.34f, 0.9f);
            // What was grand
            HTip("Pedestal", -3.5f, 0.19f, 5.7f, 90, 40, 0); if (HChar(HMaybe("BustHead", -2.95f, 0.004f, 4.95f, 120), 0.45f) == null) HTip("BustMarble", -2.95f, 0.15f, 4.95f, 80, 210, 0); HShards(s, Own("MarbleWhite", SurfaceType.Tile), r, -3.1f, 5.2f, 0.8f, 60, 0.05f); HScrape(s, 1.5f, new Vector2(-9.2f, 1.5f), new Vector2(-6, 1.45f), new Vector2(-3.4f, 1.9f), new Vector2(-1.5f, 3.4f), new Vector2(-1.25f, 5.6f), new Vector2(-1.3f, 8.6f)); HTip("BannerStand", 2.9f, 0.12f, 6.0f, 0, 205, 90); HCurtain("CurtainRed", 4.4f, WallN - 0.06f, S); D("CurtainTorn", -4.4f, 0, WallN - 0.02f, S); HTip("CoatStand", 5.7f, 0.25f, 9.7f, 0, 60, 88); HMaybe("BodySeatedC", 6.82f, 0, 9.0f, W); HStain(HD.Smear, new Vector3(6.85f, 1.2f, 9.0f), Vector3.right, 85, 0.26f, 0.34f, 0.9f); 
            HFloor(HD.Boots, -1.6f, 7.0f, 170, 1.1f, 1.6f, 0.8f); HFloor(HD.Boots, 2.3f, 6.6f, 190, 1, 1.5f, 0.8f); HFloor(HD.AshDrift, 5.6f, 3.6f, 60, 2.2f, 2, 0.8f); HFloor(HD.AshDrift, -4.6f, 8.8f, 200, 2.2f, 2, 0.9f); HFloor(HD.AshDrift, 6.0f, 6.4f, 0, 1.6f, 2.2f, 0.8f); HMaybe("LeavesDrift", 5.6f, 0, 9.0f); HMaybe("PlasterSlabs", 5.8f, 0, 4.4f, 40); s.Emit("Hall_Small", null, 0);
        }

        // ================================================================ Cross Hall
        static void CrossHall()
        {
            // The last wall: sandbags over half the width in the east, a flood lamp behind them, cases by the hundred. Whoever comes from there is black
            k.Group("Dress_CrossHall"); var r = new Random(102); var s = new Shape(); const float up = 0.003f, z = 0.5f; HBags("Bags_Wall2", 7.6f, HallS + 0.95f, E, 2.25f, 1.08f); HBags("Bags_Pile", 6.45f, -0.6f, 70, 0, 0); HMaybe("FloodStand", 9.1f, 0, -0.35f, W, 1, true); HCases(s, r, 8.4f, -0.1f, 0.9f, 260); HCases(s, r, 9.3f, 0.4f, 1.1f, 110); HKit(0.016f, false, ("GuardSpill", 8.35f, -0.35f, 200), ("HelmetGuard", 6.9f, 0.8f, 60), ("VestGuard", 9.6f, 1.25f, 30), ("BodyGuardB", 10.4f, 0.85f, 200), ("BodyGuard", 5.9f, 0.75f, 100)); HMaybe("ShieldGuard", 7.15f, 0, 0.45f, 265); if (HMaybe("BodyGuard", 7.6f, 1.02f, -0.45f, 84) is { } fallen) fallen.transform.rotation *= Quaternion.Euler(0, 0, 7);
            // The carpet, torn and pushed together; bloody lines along it to the State Dining Room
            foreach (var (x, dz, turn) in new[] { (-10.1f, 0.05f, 1f), (-2f, 0f, 0f), (10.4f, 0.1f, -5f) }) HSwap(P("RunnerRed", x, up, z + dz, E + turn, 1, false), "CarpetRed", "CarpetRedFilthy"); HSwap(P("RunnerRedEnd", -12.6f, up, z + 0.05f, W + 2, 1, false), "CarpetRed", "CarpetRedFilthy"); HSwap(P("RunnerRedEnd", 4.5f, up, z - 0.05f, E + 12, 1, false), "CarpetRed", "CarpetRedFilthy"); HRucked(r, -8.0f, z, E, 3.7f); HRucked(r, 3.7f, z, W, 3.4f); for (var x = -12.2f; x < 0.5f; x += 2.1f) HFloor(HD.Smear, x, z + Rnd(r, -0.35f, 0.35f), 90 + Rnd(r, -9, 9), 0.8f, 2.6f, Rnd(r, 0.75f, 0.95f)); HFloor(HD.Pool, 6.5f, 0.3f, 10, 1.8f, 1.6f, 0.95f); HFloor(HD.Smear, 5.0f, 0.4f, 84, 1, 2.6f, 0.95f); HFloor(HD.Pool, -11.7f, 0.2f, 50, 1.3f, 1.1f, 0.9f);
            // South: the portrait has its wall for itself, without a scratch. A blind mirror answers it
            P("ConsoleCarved", 4.1f, 0, HallS + 0.31f, N); HChar(k.Prop("MirrorTall", new Vector3(4.1f, 1.14f, HallS + 0.045f), Quaternion.Euler(0, N, 5), 1, false), 0.12f); HTip("CandelabraTable", 3.75f, 1.09f, HallS + 0.33f, 0, 20, 88); HShards(s, mGlassware, r, 4.1f, -0.6f, 0.55f, 60, 0.05f); HStain(HD.Hand, new Vector3(1.42f, 1.15f, CrossS + 0.2f), Vector3.back, -10, 0.30f, 0.30f, 0.9f); HStain(HD.Smear, new Vector3(-8.8f, 1.1f, HallS), Vector3.back, 78, 0.26f, 0.34f, 0.9f); HStain(HD.Spray, new Vector3(-13.85f, 1.5f, 1.4f), Vector3.left, 0, 1.3f, 1.3f, 0.9f);
            // North: marble people, one down
            P("Pedestal", 11.6f, 0, HallN - 0.24f, S); if (HMaybe("BustHeadless", 11.6f, 1.12f, HallN - 0.24f, S + 14) == null) P("BustMarble", 11.6f, 1.12f, HallN - 0.24f, S + 14, 1, false); HPicture("PaintingEnvoy", -7.9f, 2.45f, HallN - 0.012f, S, -8); if (HMaybe("PaintingFallen", -11.7f, 0.016f, 1.3f, 34) == null) HTip("PaintingStorm", -11.9f, 0.06f, 1.35f, -90, 34, 0); HMaybe("CablesHanging", -5.6f, StateCeil, 1.6f, 40); HFloor(HD.AshDrift, 12.0f, 1.3f, 90, 2, 1.8f, 0.8f); HFloor(HD.AshDrift, -9.0f, 1.6f, 200, 2, 1.8f, 0.8f); HRuin(8, -12.5f, 1.3f, HallN, HN, 0, 1.7f); HRuin(9, -13.85f, 1.35f, 1.75f, HW, 3, 1.4f); HRuin(10, -11.9f, 1.2f, HallS, HS, 0, 1.4f); HRuin(9, 2.95f, 1.35f, HallS, HS, -4, 1.5f); HRuin(11, -8.9f, 1.3f, HallS, HS, 10, 1.1f); HScrawl(0, 8.65f, 1.6f, HallS, HS, 2, 0.95f); HScrawl(15, 6.4f, 1.65f, HallS, HS, -4, 0.9f); HScrawl(4, 2.75f, 1.75f, HallS, HS, 3, 0.8f); HRuin(12, 5.6f, 3.3f, HallS, HS, 0, 1.7f, 2); HRuin(12, -11.7f, 3.3f, HallN, HN, 0, 1.6f, 2); s.Emit("Cross_Small", null, 0);
        }

        // ================================================================ Blue Room
        static Vector3 HBlue(float deg, float fromWall, float y = 0.006f) => OnOval(Blue, BlueRx, BlueRz, deg, y) - OvalOut(BlueRx, BlueRz, deg) * fromWall;
        static float HInward(float deg) => YawOf(-OvalOut(BlueRx, BlueRz, deg));
        static void BlueRoom()
        {
            k.Group("Dress_BlueRoom"); var r = new Random(103); var s = new Shape(); var gold = Tint("BlueRoomBorder", "VelvetGold", new Color(0.40f, 0.35f, 0.27f), SurfaceType.Wood, 0.05f); var cloth = Tint("BlueRoomCarpet", "SilkBlueGold", new Color(0.34f, 0.33f, 0.31f), SurfaceType.Wood, 0.05f);
            // An oval carpet, gold at its edge
            void Ring(Material m, float a, float b, float y) { for (var i = 0; i < 64; i++) { float d0 = i * 5.625f, d1 = d0 + 5.625f; Vector3 P0(float q, float d) => OnOval(Blue, 4.3f * q, 4.0f * q, d, y); s.Flat(m, P0(a, d0), P0(a, d1), P0(b, d1), P0(b, d0), Vector3.up); } }
            Ring(cloth, 0, 0.86f, 0.016f); Ring(gold, 0.86f, 0.89f, 0.016f); Ring(cloth, 0.89f, 0.965f, 0.016f); Ring(gold, 0.965f, 1, 0.016f); s.Emit("Blue_Carpet", null, 0); s = new Shape();
            HHearth(OnOval(Blue, BlueRx, BlueRz, 40, 0.006f) - OvalOut(BlueRx, BlueRz, 40) * 0.12f, HInward(40), null, null, null, 0); var w0 = HBlue(238, 0.09f); HCurtain("CurtainBlue", w0.x, w0.z, HInward(238)); var w1 = HBlue(302, 0.04f, 0); D("CurtainTorn", w1.x, 0, w1.z, HInward(302)); D("MoonBeam", w0.x, 2, w0.z, HInward(238)); D("SnowIn", w1.x, 0.12f, w1.z, HInward(302));
            // Eleven camp beds, all turned to the windows. A lane down the middle and one across, from door to door. One bed is made
            var n = 0; foreach (var (x, z) in new[] { (-1.6f, -4.7f), (-2.55f, -4.75f), (1.6f, -4.75f), (2.5f, -4.7f), (-1.55f, -9.35f), (-2.4f, -9.4f), (-3.25f, -9.3f), (-4.05f, -9.0f), (1.55f, -9.4f), (2.45f, -9.3f), (3.35f, -9.25f) }) { var made = n == 7; var over = n is 1 or 5 or 9; if (HMaybe("CampBed", x, 0.018f, z, W + (made ? 0 : Rnd(r, -5, 5)), 1, !over) is { } bed && over) { bed.transform.position += new Vector3(n == 5 ? 0 : 0.2f, 0.34f, 0); bed.transform.rotation = Quaternion.Euler(0, 270 + n * 7 - 30, 0) * Quaternion.Euler(n == 5 ? 82 : -84, 0, 0); } if (made) { HShoe(s, mInk, new Vector3(x - 0.12f, 0.018f, z + 1.12f), 180, false); HShoe(s, mInk, new Vector3(x + 0.02f, 0.018f, z + 1.12f), 180, false); } n++; }
            // The days on the silk, row after row, and the row that stops
            for (var row = 0; row < 3; row++) for (var i = 0; i < 9; i++) { if (row == 2 && i > 5) break; var d = 151 + i * 2.9f; HDays(s, r, HBlue(d, 0.004f, 1.85f - row * 0.24f), HInward(d), row == 2 && i == 5 ? 3 : 5); } for (var i = 0; i < 5; i++) HDays(s, r, HBlue(194 + i * 2.8f, 0.004f, 1.5f), HInward(194 + i * 2.8f), 5);
            // Their candles, in one place
            foreach (var (x, z, q) in new[] { (-3.9f, -5.9f, 1f), (-3.75f, -5.75f, 0.7f), (-4.05f, -5.65f, 0.85f), (-3.6f, -5.95f, 0.5f), (-3.95f, -6.15f, 0.6f), (-3.7f, -6.1f, 0.9f) }) P("CandleSingle", x, 0.02f, z, x * 300, q, false); HMaybe("CandlesFloor", -3.9f, 0.018f, -5.9f, 20); P("Lantern", 0.95f, 0.02f, -8.6f, 40, 1, false); if (HMaybe("BustHead", 1.75f, 0.02f, -2.75f, 200) == null) HTip("BustMarble", 1.75f, 0.14f, -2.75f, 95, 200, 0); HTip("Pedestal", 2.4f, 0.19f, -2.95f, 90, 70, 0);
            HKit(0.018f, false, ("SuitcaseShut", -3.0f, -8.1f, 130), ("ClothesPile", 2.0f, -7.9f, 40), ("WaterCans", 4.2f, -8.6f, 30), ("TinsScatter", 0.9f, -8.1f, 70), ("ClothesPile", -1.0f, -6.4f, 10), ("LeavesDrift", 2.3f, -10.7f, 0));
            // It ended at the garden door
            HFloor(HD.Smear, 0, -2.9f, 0, 0.9f, 2.6f, 0.9f, 0.02f); HFloor(HD.Smear, -0.1f, -5.1f, 185, 0.9f, 2.6f, 0.9f, 0.02f); HFloor(HD.Pool, 0.1f, -10.9f, 20, 1.6f, 1.5f, 0.95f, 0.02f); HStain(HD.Hand, new Vector3(0.45f, 1.45f, -12.2f), Vector3.back, 5, 0.30f, 0.30f, 0.9f); HStain(HD.Spray, HBlue(328, 0, 1.4f), OvalOut(BlueRx, BlueRz, 328), 0, 1.3f, 1.3f, 0.85f); HFloor(HD.AshDrift, 2.4f, -6.6f, 0, 2, 1.8f, 0.8f, 0.02f); HFloor(HD.AshDrift, -1.4f, -7.2f, 90, 2, 1.8f, 0.8f, 0.02f); foreach (var (ax, az, a, q) in new[] { (0.4f, -8.9f, 20f, 2.6f), (-3.2f, -7.1f, 200f, 2.4f), (3.3f, -7.4f, 120f, 2.6f), (0.2f, -4.0f, 300f, 2.4f), (-0.6f, -6.0f, 60f, 2.2f) }) HFloor(HD.AshDrift, ax, az, a, q, q, 0.95f, 0.02f); HRuin(15, 0.5f, 0.02f, -7.0f, HD_, 175, 1.3f); HRuin(13, 2.6f, 0.02f, -7.9f, HD_, 40, 1.6f); HRuin(2, 0.1f, 0.02f, -8.6f, HD_, 176, 1.1f, 2.3f); HRuin(3, 0.05f, 0.02f, -10.2f, HD_, 183, 1.1f, 2.2f); HRuin(5, -0.5f, 1.2f, -12.2f, HS, 0, 0.6f); s.Emit("Blue_Small", null, 0); Read("hall", "HallGuard", -6.85f, 1.6f, 9.35f, E); Read("hall");
        }

        // ================================================================ State Dining Room
        static void StateDining()
        {
            // The table for forty is an operating table. One side lies in the moon from the shell hole, the other in the light of the barrel
            k.Group("Dress_StateDining"); var r = new Random(104); var s = new Shape(); const float x = -19; if (HMaybe("CurtainFallen", -22.4f, 0, WallS + 0.02f, N) == null) HCurtain("CurtainGold", -22.4f, WallS + 0.06f, N); HCurtain("CurtainGold", -15.8f, WallS + 0.06f, N); D("CurtainTorn", -19, 0, WallS + 0.02f, N); HCurtain("CurtainGold", -23.8f + 0.06f, -1, E); HHearth(new Vector3(-23.8f, 0, -5), E, null, null, "PaintingJudge", -7);
            HLinen(P("GalaTableEnd", x, 0, -1.9f, E)); HLinen(P("SheetedTable", x, 0, -3.45f, E, 1.1f)).transform.localScale = new Vector3(1.1f, 0.98f, 1.1f); HMaybe("TriageTable", x, 0, -5.4f, E, 1.05f, true); HLinen(P("GalaTableWreck", x - 0.1f, 0, -7.45f, 94)); HMaybe("BodySheetB", x, 0.875f, -3.5f, S); foreach (var z in new[] { -2.4f, -4.45f, -6.3f }) P("CandelabraTable", x + (z < -4 ? 0.35f : -0.3f), z < -6 ? 0.78f : 0.8f, z, z * 60, 1, false);
            // blood on the cloth: one place under the one who lies there, from it over both edges and down, and hands wiped on the way. No more: the rest of the linen is only dirty
            HSoak(0, new Vector3(x + 0.08f, 1.05f, -3.75f), Vector3.down, 25, 0.95f, 0.85f, 0.6f); HSoak(1, new Vector3(x + 0.70f, 0.60f, -3.8f), Vector3.left, 0, 0.85f, 0.85f, 0.5f); HSoak(1, new Vector3(x - 0.70f, 0.64f, -3.3f), Vector3.right, 0, 0.6f, 0.75f, 0.5f, 0.85f); HSoak(2, new Vector3(x + 0.62f, 0.66f, -2.75f), Vector3.left, 12, 0.34f, 0.34f, 0.5f, 0.8f); HSoak(0, new Vector3(x - 0.25f, 0.85f, -7.1f), Vector3.down, 200, 0.55f, 0.5f, 0.4f, 0.8f); HSoak(2, new Vector3(x + 0.2f, 0.95f, -1.7f), Vector3.down, 250, 0.32f, 0.32f, 0.3f, 0.7f);
            // Stretcher at its end, drips, buckets, trays
            if (HMaybe("StretcherBlood", x + 0.3f, 0, -9.05f + 0.1f, 8) == null) P("Stretcher", x + 1.9f, 0, -6.9f, 78, 1, false); P("IVStand", x - 1.25f, 0, -3.1f, 40, 1, false); P("IVStand", x + 1.2f, 0, -5.6f, 160, 1, false); HTip("IVStand", x + 1.7f, 0.2f, -2.2f, 0, 50, 88); P("CurtainScreen", -21.4f, 0, -2.7f, 60, 1, false); foreach (var (bx, bz) in new[] { (1.05f, -4.2f), (-1.15f, -5.0f), (1.25f, -4.55f) }) P("Bucket", x + bx, 0, bz, bx * 90, 0.75f, false); P("FirstAidTin", x + 1.5f, 0.01f, -3.4f, 30, 1, false); P("ServingTrolley", x - 1.45f, 0, -4.1f, 88); D("Flies", x, 0.9f, -3.6f);
            HKit(0, false, ("MedicalWaste", -17.4f, -4.6f, 20), ("MedicalWaste", -20.5f, -5.6f, 160), ("MedicalWaste", -17.6f, -2.0f, 80), ("ClothesPile", -20.9f, -7.9f, 0)); foreach (var (cx, cz, a) in new[] { (-21.6f, -6.6f, 30f), (-16.3f, -7.3f, 200f), (-15.6f, -3.0f, 100f), (-21.9f, -4.0f, 300f) }) HWood(HTip("ChairGalaFallen", cx, 0, cz, 0, a, 0)); P("ConsoleCarved", -14.46f, 0, -6.2f, W); P("Cloche", -14.45f, 0.923f, -6.65f, 0, 1, false);
            // The row along the north wall. A number over each; the last two have a number and nobody. One sheet is thrown back
            foreach (var (n, bx) in new[] { (1, -23.15f), (2, -22.2f), (3, -21.25f), (4, -20.35f), (5, -16.9f), (6, -16.0f) }) { HNumber(s, new Vector3(bx, 1.45f, 0.85f), S, 0.34f, n); if (n < 5 && n != 3) HBody(s, new Vector3(bx, 0.004f, -0.25f), N + Rnd(r, -4, 4)); if (n == 3) { HLinen(HMaybe("SheetThrown", bx, 0.004f, -0.3f, E)); HFloor(HD.Pool, bx, 0.1f, 0, 0.8f, 0.8f, 0.9f); } }
            for (var i = 0; i < 4; i++) HFloor(HD.Boots, -20.4f + i * 1.45f, -1.25f + i * 0.2f, 100, 0.8f, 1.4f, 0.9f);
            HFloor(HD.Pool, x + 1.2f, -3.2f, 60, 1.8f, 1.6f, 0.95f); HFloor(HD.Pool, x - 1.2f, -5.3f, 200, 1.6f, 1.5f, 0.95f); HFloor(HD.Smear, -16.3f, -1.3f, 100, 0.9f, 2.6f, 0.95f); HFloor(HD.Smear, -17.2f, -2.4f, 140, 0.9f, 2.4f, 0.9f); HFloor(HD.Smear, -20.8f, -1.9f, 40, 0.9f, 2.4f, 0.85f); HStain(HD.Hand, new Vector3(-17.3f, 1.35f, 0.85f), Vector3.forward, -10, 0.30f, 0.30f, 0.9f); HScrawl(2, -21.8f, 2.3f, 0.85f, HN, -2, 1.3f); HScrawl(8, -16.4f, 2.45f, 0.85f, HN, 3, 1.6f); HRuin(5, -14.15f, 1.15f, -1.72f, HE, 0, 0.6f); HRuin(0, x + 0.9f, 0, -4.8f, HD_, 40, 1.9f); HRuin(1, x - 1.0f, 0, -3.6f, HD_, 160, 1.8f); HRuin(15, -17.6f, 0, -1.4f, HD_, 300, 1.3f); HRuin(12, -14.15f, 3.3f, -8.9f, HE, 0, 1.7f, 2); HRuin(12, -23.8f, 3.3f, -2.9f, HW, 0, 1.7f, 2); s.Emit("Dining_Small", null, 0);
        }
        /// <summary>Somebody under a sheet, his length along z at yaw 0.</summary>
        static void HBody(Shape s, Vector3 at, float yaw) => HMaybe(Mathf.RoundToInt(at.x * 10) % 2 == 0 ? "BodySheetA" : "BodySheetB", at.x, at.y, at.z, yaw);

        // ================================================================ Red Room
        static void RedRoom()
        {
            // Burnt out. They burned the house to stay warm: frames, chair legs, books. Embers and the moon, no candle
            k.Group("Dress_RedRoom"); var r = new Random(105); var s = new Shape(); var fire = new Vector3(-13.85f, 0, -7.6f); HCurtain("CurtainRed", -8.2f, WallS + 0.06f, N); D("CurtainTorn", -11.5f, 0, WallS + 0.02f, N); D("MoonBeam", -8.2f, 2.2f, WallS, N); D("AshRoom", -10, 0, -6.2f, 0, 0.9f);
            foreach (var (z, y, w, h, f) in new[] { (-7.6f, 2.7f, 3.2f, 3.4f, 1f), (-6.0f, 2.2f, 2.6f, 3.2f, 0.95f), (-9.3f, 2.3f, 2.6f, 3.4f, 0.95f), (-7.0f, 3.6f, 2.6f, 2.2f, 0.9f), (-8.6f, 3.7f, 2.6f, 2.2f, 0.9f) }) HStain(z is -9.3f or -7.0f ? HD.SootTongue2 : HD.SootTongue, new Vector3(-13.85f, y, z), Vector3.left, 0, w, h, f, 0.4f); foreach (var (x, w) in new[] { (-12.7f, 2.4f), (-11.3f, 1.8f) }) { HStain(HD.SootTongue, new Vector3(x, 2.4f, WallS), Vector3.back, 0, w, 3.4f, 0.9f); HStain(HD.SootTongue2, new Vector3(x, 2.5f, ParlourN), Vector3.forward, 0, w, 3.4f, 0.85f); } HStain(HD.SootRound, new Vector3(-12.7f, StateCeil, -7.6f), Vector3.up, 0, 4, 4, 0.95f);
            // Arm chairs so close round the fire that their fronts are charred
            foreach (var (a, d, n) in new[] { (28f, 2.05f, "ArmchairRed"), (62f, 1.95f, "ArmchairCream"), (118f, 1.95f, "ArmchairRed"), (152f, 2.05f, "ArmchairGreen") }) { var at = fire + Quaternion.Euler(0, a, 0) * Vector3.forward * d; HChar(P(n, at.x, 0, at.z, a + 180, 1, false), 0.38f); } if (HChar(HMaybe("SofaTorn", -9.55f, 0, -9.7f, 338, 1, true), 0.5f) == null) HChar(P("SofaRed", -9.55f, 0, -9.7f, 338), 0.4f);
            // What was still waiting to be burnt
            for (var i = 0; i < 34; i++) { var c = i < 14 ? new Vector3(-12.9f + Rnd(r, -0.4f, 0.5f), 0.03f + i * 0.004f, -9.45f + Rnd(r, -0.35f, 0.35f)) : new Vector3(Rnd(r, -13.2f, -10.8f), 0.02f, Rnd(r, -8.9f, -6.2f)); Part(i % 3 == 0 ? mGold : i % 3 == 1 ? mDoor : mInk, c, new Vector3(Rnd(r, 0.25f, 0.75f), 0.03f, 0.04f), Quaternion.Euler(0, Rnd(r, 0, 360), Rnd(r, -5, 5))); } for (var i = 0; i < 9; i++) Part(i % 3 == 0 ? mGold : mDoor, fire + new Vector3(Rnd(r, 0.12f, 0.5f), 0.16f + i * 0.035f, Rnd(r, -0.35f, 0.35f)), new Vector3(0.035f, 0.03f, Rnd(r, 0.3f, 0.8f)), Quaternion.Euler(Rnd(r, -35, 35), Rnd(r, -40, 40), 0)); Flush("Red_Firewood", false, 0.004f); P("BookSpill", -12.6f, 0.004f, -5.55f, 95, 0.55f, false); HChar(HTip("PaintingMerchant", -13.6f, 0.45f, -9.75f, -14, E, 6), 0.3f); HChar(P("Piano", -6.68f, 0, -4.2f, W), 0.45f);
            // The letter: a table of its own, 0.78 m high, that nobody touched
            P("TableRound", -7.2f, 0, -2.24f, 0, 0.905f); HTip("ChairRed", -6.95f, 0, -3.35f, 0, 8, 0); HTip("OilLamp", -8.4f, 0.09f, -5.2f, 90, 40, 0); HPicture("PaintingWidow", -7.2f, 2.2f, ParlourN - 0.012f, S);
            HFloor(HD.AshHeap, -12.7f, -7.6f, 90, 1.6f, 1.6f, 1); HFloor(HD.AshDrift, -11.8f, -8.9f, 40, 2.4f, 2.2f, 1); HFloor(HD.AshDrift, -11.6f, -6.2f, 140, 2.4f, 2.2f, 1); HFloor(HD.AshDrift, -9.0f, -5.4f, 0, 2.2f, 2, 0.8f); HFloor(HD.SootRound, -12.2f, -7.6f, 0, 2.8f, 2.8f, 0.95f); HFloor(HD.Smear, -9.6f, -4.3f, 80, 0.9f, 2.6f, 0.9f); HFloor(HD.Smear, -7.7f, -6.2f, 120, 0.9f, 2.6f, 0.85f); s.Emit("Red_Small", null, 0);
        }

        // ================================================================ pantry
        static void Pantry()
        {
            k.Group("Dress_Pantry"); var r = new Random(106); var s = new Shape(); var top = Own("MarbleWhite", SurfaceType.Tile);
            // A counter of white cupboards with a stone top. along x or z; back = the wall, dir = into the room
            void Counter(bool alongX, float a, float b, float back, int dir)
            {
                float f = back + dir * 0.58f; PartOn(mTrim, alongX, a, b, 0.1f, 0.88f, Mathf.Min(back, f), Mathf.Max(back, f)); PartOn(mInk, alongX, a + 0.03f, b - 0.03f, 0, 0.1f, Mathf.Min(back, f - dir * 0.06f), Mathf.Max(back, f - dir * 0.06f)); var n = Mathf.Max(1, Mathf.RoundToInt((b - a) / 0.55f)); var w = (b - a) / n; Flush("Pantry_Counter", true, 0.004f, 0.4f);
                PartOn(top, alongX, a - 0.02f, b + 0.02f, 0.88f, 0.92f, Mathf.Min(back, f + dir * 0.03f), Mathf.Max(back, f + dir * 0.03f)); Flush("Pantry_Top", true, 0.006f, 0.4f); for (var i = 0; i < n; i++) { float c0 = a + i * w + 0.03f, c1 = c0 + w - 0.06f; PartOn(mTrim, alongX, c0, c1, 0.14f, 0.84f, Mathf.Min(f, f + dir * 0.016f), Mathf.Max(f, f + dir * 0.016f)); PartOn(mBrass, alongX, c1 - 0.06f, c1 - 0.03f, 0.62f, 0.72f, Mathf.Min(f + dir * 0.016f, f + dir * 0.04f), Mathf.Max(f + dir * 0.016f, f + dir * 0.04f)); }
                Flush("Pantry_Fronts", false, 0.003f);
            }
            void Shelf(bool alongX, float a, float b, float back, int dir, float y) { PartOn(mTrim, alongX, a, b, y, y + 0.03f, Mathf.Min(back, back + dir * 0.3f), Mathf.Max(back, back + dir * 0.3f)); foreach (var c in new[] { a + 0.12f, b - 0.12f }) PartOn(mBrass, alongX, c - 0.012f, c + 0.012f, y - 0.2f, y, Mathf.Min(back, back + dir * 0.02f), Mathf.Max(back, back + dir * 0.02f)); }
            Counter(false, 2.0f, 4.7f, -14.15f, -1); Counter(true, -23.7f, -20.2f, 1.15f, 1); foreach (var y in new[] { 1.45f, 1.9f }) Shelf(false, 2.1f, 4.6f, -14.15f, -1, y); Shelf(true, -23.6f, -22.45f, 1.15f, 1, 1.45f); Flush("Pantry_Shelves", false, 0.003f);
            // Licked bare, but for a few plates
            P("PlateStacks", -14.32f, 1.93f, 4.1f, W, 0.62f, false); P("Bottles", -23.05f, 1.48f, 1.32f, N, 1, false); HTip("Cloche", -14.45f, 1.0f, 2.6f, 75, 40, 0); P("PlateStacks", -21, 0.92f, 1.45f, N, 0.9f, false); HTip("UrnBronze", -23.0f, 1.0f, 1.45f, 88, 30, 0);
            // The table where food was shared out, pans over it that touch each other, the list of names with a line through one after the other
            const float tx = -17.35f, tz = 5.6f, ty = 0.957f; P("RefectoryTable", tx, 0, tz, 86); P("PlateStacks", tx, ty, tz + 0.75f, 100, 0.8f, false); HMaybe("PlatterFruit", tx + 0.1f, ty, tz - 0.7f, 10); HMaybe("TinsScatter", tx, ty, tz, 80, 0.6f); P("CandleSingle", tx - 0.2f, ty, tz - 0.2f, 0, 0.5f, false); foreach (var e in new[] { -1, 1 }) { Part(mIron, new Vector3(tx, 3.55f, tz + e * 0.9f), new Vector3(0.012f, 2.5f, 0.012f)); Part(mIron, new Vector3(tx + e * 0.26f, 2.3f, tz), new Vector3(0.025f, 0.02f, 2.1f)); Part(mIron, new Vector3(tx, 2.3f, tz + e * 0.95f), new Vector3(0.54f, 0.02f, 0.025f)); } for (var i = 0; i < 9; i++) HPan(s, new Vector3(tx + (i % 2 * 2 - 1) * 0.26f, 2.29f, tz - 0.86f + i * 0.21f), 90 + Rnd(r, -14, 14), Rnd(r, 0.09f, 0.16f)); Flush("Pantry_Rack", false, 0.002f);
            var list = new Vector3(-20.05f, 1.6f, 1.15f); Part(mPaper, list + Vector3.forward * 0.004f, new Vector3(0.5f, 0.75f, 0.004f)); for (var i = 0; i < 17; i++) { var y = 0.32f - i * 0.039f; for (var w = 0; w < 2; w++) HLine(s, mInk, list + Vector3.forward * 0.003f, N, 0.007f, new Vector2(-0.19f + w * 0.13f, y), new Vector2(-0.09f + w * 0.13f + Rnd(r, 0, 0.05f), y + Rnd(r, -0.004f, 0.004f))); if (i < 15) HLine(s, mRedInk(), list + Vector3.forward * 0.004f, N, 0.006f, new Vector2(-0.21f, y + Rnd(r, -0.008f, 0.008f)), new Vector2(0.15f, y + Rnd(r, -0.008f, 0.008f))); } Flush("Pantry_List", false, 0);
            // The store: barred from outside, scratched from inside. It stands open now
            P("DoorLeafMahogany", -23.55f, 0, 6.95f, 72, 1, false); HTip("ServingTrolley", -15.6f, 0.26f, 8.6f, 90, 25, 0); for (var i = 0; i < 5; i++) for (var j = 0; j < 4; j++) HLine(s, mPaper, new Vector3(-23.5f, 0.75f + i * 0.2f, 6.98f), 72, 0.006f, new Vector2(j * 0.035f + i * 0.05f - 0.2f, 0), new Vector2(j * 0.035f + i * 0.05f - 0.23f, -Rnd(r, 0.16f, 0.4f))); foreach (var (y, a) in new[] { (0.02f, 20f), (0.045f, 60f) }) Part(mBoards, new Vector3(-22.7f, y, 6.7f), new Vector3(1.5f, 0.03f, 0.17f), Quaternion.Euler(0, a, 0)); Flush("Pantry_Bar", false, 0.003f);
            P("RangeStove", -15.05f, 0, WallN - 0.02f, S); if (HMaybe("CabinetSmashed", -15.85f, 0, 1.5f, N, 1, true) == null) P("CabinetGlass", -15.85f, 0, 1.53f, N); P("Bucket", -19.2f, 0, 5.4f, 0, 0.8f, false); HTip("ChairLeather", -19.3f, 0.24f, 3.7f, 0, 130, 90); D("Drip", -20.4f, 0.7f, 7.2f, 0, 1, StateCeil - 0.7f); HMaybe("PipesTorn", -21.3f, StateCeil, 5.6f, 20);
            // Tins, and water that mirrors
            for (var i = 0; i < 34; i++) { var up = r.Next(3) == 0; var a = Rnd(r, 0, 6.283f); var d = i < 18 ? Rnd(r, 0.1f, 1.2f) : Rnd(r, 1.8f, 3.6f); var c = i < 18 ? new Vector3(-16.1f, 0, 3.4f) : new Vector3(-19.6f, 0, 5.6f); var at = new Vector3(Mathf.Clamp(c.x + Mathf.Cos(a) * d, -23, -14.9f), up ? 0.003f : 0.037f, Mathf.Clamp(c.z + Mathf.Sin(a) * d, 2, 9.8f)); HTurn(s, i % 4 == 0 ? mBrass : mSilver, at, up ? Quaternion.identity : HLying(r), 10, (0, 0), (0.037f, 0), (0.037f, 0.11f), (0.033f, 0.108f), (0.033f, 0.02f), (0, 0.02f)); } var wet = Ready("H_BlackWater", SurfaceType.Tile) /* M_Water in the moonlight was a sheet of teal glass */; foreach (var (px, pz, a, b) in new[] { (-21.0f, 4.9f, 1.5f, 0.9f), (-18.9f, 7.6f, 0.8f, 1.3f), (-19.4f, 9.5f, 1.1f, 0.6f) }) for (var i = 0; i < 28; i++) { Vector3 Q(int j) { var g = j % 28 * Mathf.PI * 2 / 28; var w = 0.8f + 0.35f * Mathf.PerlinNoise(Mathf.Cos(g) * 1.4f + px + 30, Mathf.Sin(g) * 1.4f + pz + 30); return new Vector3(px + Mathf.Cos(g) * a * w, 0.005f, pz + Mathf.Sin(g) * b * w); } s.Tri(wet, new Vector3(px, 0.005f, pz), Q(i), Q(i + 1), Vector3.up); }
            HMaybe("TinsScatter", -16.2f, 0, 3.2f); HMaybe("TinsScatter", -18.8f, 0, 3.4f, 80); HFloor(HD.Smear, -18.6f, 2.6f, 5, 0.9f, 2.6f, 0.9f); HStain(HD.SootTongue2, new Vector3(-15.05f, 2.5f, WallN), Vector3.forward, 0, 1.7f, 1.7f, 0.8f); HFloor(HD.AshDrift, -17.2f, 8.8f, 0, 2, 1.8f, 0.7f); HScrawl(14, -23.8f, 2.4f, 7.3f, HW, 3, 1.2f); HRuin(4, -17.0f, 1.3f, 1.15f, HS, 6, 0.8f); HRuin(3, -18.6f, 0, 3.3f, HD_, 8, 1.0f, 2.2f); s.Emit("Pantry_Small", null, 0); Read("dining", "Triage", -16.45f, 1.55f, 0.85f, S); Read("dining", "Pantry", -21.3f, 1.6f, 1.15f, N); Read("dining");
        }

        // ================================================================ East Room
        static void EastRoom()
        {
            // The ceiling is down (heap and hole: whshell), the piano broken under its edge. One runs round both, from the shaft of the moon to the fire in the corner
            k.Group("Dress_EastRoom"); var r = new Random(107); var s = new Shape(); foreach (var x in new[] { 16f, 22 }) HCurtain("CurtainGold", x, WallN - 0.06f, S); foreach (var x in new[] { 15.8f, 22.4f }) HCurtain("CurtainGold", x, WallS + 0.06f, N); foreach (var z in new[] { -9f, -1.8f, 9 }) HCurtain("CurtainGold", 23.8f - 0.06f, z, W); D("CurtainTorn", 19, 0, WallN - 0.02f, S); D("CurtainTorn", 19, 0, WallS + 0.02f, N); D("DustRoom", 20, 0, -3.5f);
            if (HMaybe("PianoWreck", 17.75f, 0, -2.5f, 55, 0.85f, true) == null && HMaybe("PianoGrand", 18.0f, -0.06f, -2.75f, 55, 1, true) is { } piano) piano.transform.rotation = Quaternion.Euler(7, 55, -9); for (var i = 0; i < 22; i++) Part(i % 3 == 0 ? mInk : mIvory, new Vector3(17.2f + Rnd(r, -0.9f, 0.7f), 0.012f, -2.0f + Rnd(r, -0.7f, 0.9f)), new Vector3(0.022f, 0.018f, 0.15f), Quaternion.Euler(0, Rnd(r, 0, 360), 0)); Flush("Ball_Keys", false, 0.001f);
            // The chandelier that was the first to fall
            P("ChandelierCrashed", 18.9f, 0, 1.1f, 28); for (var i = 0; i < 7; i++) Part(mGold, new Vector3(19 + 0.012f * (i % 2), 4.66f - i * 0.075f, 0), new Vector3(i % 2 == 0 ? 0.04f : 0.012f, 0.085f, i % 2 == 0 ? 0.012f : 0.04f)); Flush("Chain_Stump", false, 0.002f); HShards(s, mGlassware, r, 18.9f, 1.1f, 2.0f, 200, 0.022f);
            // The waltz went on until the end. Their shoes, in pairs, along the wall
            var satin = new[] { mInk, Own("VelvetRed", SurfaceType.Wood), mGold, mIvory, Own("VelvetBlue", SurfaceType.Wood), mSilver }; var pair = 0; for (var z = 8.75f; z > 4.5f; z -= 0.32f) for (var row = 0; row < 3; row++) { var lady = (pair + row) % 2 == 0; var m = lady ? satin[1 + pair % 5] : mInk; var c = new Vector3(14.46f + row * 0.38f + Rnd(r, -0.02f, 0.02f), 0.003f, z + Rnd(r, -0.02f, 0.02f)); var a = W + Rnd(r, -5, 5); HShoe(s, m, c + Vector3.forward * 0.055f, a, lady); HShoe(s, m, c - Vector3.forward * 0.055f, a + Rnd(r, -5, 5), lady); pair++; }
            // The orchestra: a half circle still up, one instrument left on its chair
            var mid = new Vector3(21.6f, 0, 7.2f); for (var i = 0; i < 6; i++) { var a = -75 + i * 30f; var o = mid + Quaternion.Euler(0, a, 0) * Vector3.forward * 1.75f; HStand(s, (mid + Quaternion.Euler(0, a, 0) * Vector3.forward * 1.2f).x, (mid + Quaternion.Euler(0, a, 0) * Vector3.forward * 1.2f).z, a, false); if (i == 4) HWood(HTip("ChairGalaFallen", o.x, 0, o.z, 0, a, 0)); else HWood(P("ChairGala", o.x, 0, o.z, a + 180, 1, false)); if (i == 2) HMaybe("Violin", o.x, 0.49f, o.z, a + 60); } Flush("Ball_Stands", false, 0.001f); HMaybe("Cello", 20.2f, 0.02f, 8.2f, 60); HSheets(s, r, 21.6f, 7.2f, 1.2f, 1.1f, 12, true);
            P("ConsoleCarved", 23.49f, 0, -7.2f, W); HTip("CandleSeven", 23.4f, 1.11f, -7.0f, 0, 70, 88); if (D("PaintingTurns", 23.785f, 1.9f, 2.0f, W) == null) HPicture("PaintingSinger", 23.785f, 2.3f, 2.0f, W, -9); P("Pedestal", 14.55f, 0, -10.42f, 45); if (HMaybe("BustHeadless", 14.55f, 1.12f, -10.42f, 45) == null) P("BustMarble", 14.55f, 1.12f, -10.42f, 45, 1, false); HTip("BannerStand", 22.4f, 0.12f, -9.9f, 0, 170, 90); foreach (var (x, z, a) in new[] { (16.3f, -9.9f, 40f), (21.2f, 3.9f, 250f) }) HWood(HTip("ChairGalaFallen", x, 0, z, 0, a, 0));
            HMaybe("BodyGuestWomanB", 15.7f, 0, -2.75f, 75); HMaybe("BodyGuestManB", 21.6f, 0, -9.0f, 12); HFloor(HD.Pool, 15.7f, -2.9f, 90, 1.3f, 1.2f, 0.95f); HFloor(HD.Pool, 19.2f, 1.2f, 0, 2.2f, 2, 0.9f); HFloor(HD.Smear, 16.8f, 0.4f, 85, 1, 2.8f, 0.9f); HFloor(HD.Smear, 15.2f, 0.5f, 95, 0.9f, 2.4f, 0.8f); HFloor(HD.AshDrift, 21.6f, 4.6f, 20, 2.2f, 2, 0.8f); HFloor(HD.AshDrift, 16.6f, -7.6f, 130, 2.2f, 2, 0.9f); HFloor(HD.AshDrift, 22.4f, -5.6f, 40, 2.2f, 2, 0.9f); HStain(HD.Hand, new Vector3(23.8f, 1.3f, 3.45f), Vector3.right, -14, 0.30f, 0.30f, 0.9f); HMaybe("LeavesDrift", 17.6f, 0, -9.3f); HScrawl(12, 20.5f, 1.75f, WallN, HN, -2, 1.2f); foreach (var (wz, w) in new[] { (5.2f, 1.9f), (8.6f, 1.6f), (-2.6f, 1.8f), (-9.9f, 1.4f) }) HRuin(12, 14.15f, 3.25f, wz, HW, 0, w, 2.1f); foreach (var (wz, w) in new[] { (0.6f, 1.9f), (2.6f, 1.5f), (-7.2f, 1.7f) }) HRuin(12, 23.8f, 3.25f, wz, HE, 0, w, 2.1f); HRuin(4, 14.15f, 1.1f, 10.2f, HW, 0, 0.8f); HRuin(2, 16.6f, 0, 0.6f, HD_, 85, 1.1f, 2.4f); HRuin(3, 15.0f, 0, 0.5f, HD_, 95, 1.1f, 2.2f); s.Emit("Ball_Small", null, 0);
        }

        // ================================================================ Green Room
        static void GreenRoom()
        {
            // The wall of the missing, lit from the floor by light sticks. Who looked for others hangs there himself by now
            k.Group("Dress_GreenRoom"); var r = new Random(108); var s = new Shape(); HCurtain("CurtainGreen", 8.2f, WallS + 0.06f, N); D("CurtainTorn", 11.5f, 0, WallS + 0.02f, N); HHearth(new Vector3(13.85f, 0, -7.6f), W, null, null, "PaintingHarbour", -5); HChar(P("CarpetState", 9.6f, 0.003f, -6.9f, 0, 1, false), 0.4f); foreach (var (ax, az, a) in new[] { (8.0f, -7.6f, 0f), (10.9f, -6.6f, 130f), (9.6f, -8.4f, 250f) }) HFloor(HD.AshDrift, ax, az, a, 2.2f, 2, 0.9f, 0.01f);
            HMissing("Green_Missing", new Vector3(7.7f, 1.75f, ParlourN), S); foreach (var (x, high, h) in new[] { (6.7f, 1.3f, 0.5f), (7.6f, 1.05f, 0.6f), (8.86f, 1.45f, 0.55f) }) HLine(s, mRedInk(), new Vector3(x, high, ParlourN - 0.022f), S, 0.015f, new Vector2(0, 0.1f), new Vector2(0.03f, -h * 0.5f), new Vector2(-0.02f, -h)); for (var i = 0; i < 13; i++) { var at = new Vector3(6.45f + i * 0.21f, 0.03f, ParlourN - 0.32f - Rnd(r, 0, 0.45f)); HTurn(s, mGlowGreen, at, HLying(r), 8, (0, 0), (0.009f, 0.003f), (0.009f, 0.15f), (0, 0.153f)); } HShards(s, mRedInk(), r, 7.7f, -2.35f, 1.3f, 130, 0.022f); for (var i = 0; i < 16; i++) HTurn(s, mIvory, new Vector3(6.4f + i * 0.17f, 0.003f, ParlourN - 0.2f - Rnd(r, 0, 0.35f)), Quaternion.identity, 8, (0.05f, 0), (0.03f, 0.006f), (0.02f, Rnd(r, 0.02f, 0.09f)), (0, 0.03f)); D("CandleHeap", 9.0f, 0, -2.2f);
            // The door to the East Room was barred from this side
            for (var i = 0; i < 7; i++) Part(mBoards, new Vector3(Rnd(r, 11.9f, 13.4f), 0.02f + i * 0.02f, Rnd(r, -5.0f, -3.2f)), new Vector3(Rnd(r, 0.6f, 1.5f), 0.028f, 0.17f), Quaternion.Euler(0, Rnd(r, 0, 360), Rnd(r, -3, 3))); Flush("Green_Planks", false, 0.004f); foreach (var z in new[] { -5.75f, -2.35f }) HRuin(11, 13.85f, 1.3f, z, HE, z, 1.2f); HScrawl(11, 7.7f, 3.15f, ParlourN, HN, -2, 1.7f);
            // Four at cards. The hands lie as they were dealt, one player's chair is down
            var t = new Vector3(9.4f, 0.017f, -7.3f); HP("TableRound", t, 30, 1, true); foreach (var (a, d, down) in new[] { (20f, 1f, false), (112f, 1.02f, false), (205f, 1.15f, true), (290f, 0.98f, false) }) { var at = t + Quaternion.Euler(0, a, 0) * Vector3.back * d; if (down) HTip("ChairGreen", at.x - 0.3f, 0.34f, at.z + 0.35f, -90, a, 0); else HP("ChairGreen", at, a + 5); }
            var y = t.y + 0.864f; void Card(Vector3 at, float yaw, bool face, bool red) { var q = Quaternion.Euler(0, yaw, 0); Vector3 L(float x, float z, float h = 0) => at + q * new Vector3(x, h, z); s.Flat(face ? mIvory : mInk, L(-0.031f, -0.044f), L(0.031f, -0.044f), L(0.031f, 0.044f), L(-0.031f, 0.044f), Vector3.up); if (!face) { s.Flat(mGold, L(-0.022f, -0.035f, 0.0006f), L(0.022f, -0.035f, 0.0006f), L(0.022f, 0.035f, 0.0006f), L(-0.022f, 0.035f, 0.0006f), Vector3.up); return; } var m = red ? mRedInk() : mInk; foreach (var (x, z) in new[] { (0f, 0f), (-0.017f, 0.028f), (0.017f, -0.028f) }) s.Flat(m, L(x - 0.006f, z, 0.0006f), L(x, z - 0.008f, 0.0006f), L(x + 0.006f, z, 0.0006f), L(x, z + 0.008f, 0.0006f), Vector3.up); }
            for (var p = 0; p < 4; p++) { var a = 20 + p * 90f; for (var i = 0; i < 5; i++) Card(t + Vector3.up * (0.864f + i * 0.001f) + Quaternion.Euler(0, a + (i - 2) * 6, 0) * Vector3.back * 0.42f, a + (i - 2) * 12, p == 2, i % 2 == 0); } for (var i = 0; i < 6; i++) Card(new Vector3(t.x + Rnd(r, -0.12f, 0.12f), y + i * 0.001f, t.z + Rnd(r, -0.1f, 0.1f)), Rnd(r, 0, 360), i % 3 != 0, i % 2 == 0); for (var i = 0; i < 9; i++) Card(new Vector3(t.x + Rnd(r, -1.4f, 0.4f), 0.021f + i * 0.0008f, t.z + Rnd(r, 0.7f, 1.6f)), Rnd(r, 0, 360), i % 2 == 0, i % 4 == 0);
            for (var i = 0; i < 14; i++) HTurn(s, i % 3 == 0 ? mGold : mIvory, new Vector3(t.x + 0.2f + i % 4 * 0.035f, y + i / 4 * 0.005f, t.z + 0.12f + i % 2 * 0.02f), Quaternion.identity, 12, (0.016f, 0), (0.016f, 0.004f), (0, 0.004f)); P("CandleSingle", t.x - 0.16f, y, t.z + 0.2f, 0, 1, false); foreach (var (x, z) in new[] { (0.36f, -0.25f), (-0.38f, 0.2f) }) HGlass(s, new Vector3(t.x + x, y, t.z + z), Quaternion.identity);
            // A game of chess nobody finished, white to move
            var c = new Vector3(12.1f, 0, -2.45f); P("TableRound", c.x, 0, c.z, 0, 0.66f); Chess(s, new Vector3(c.x, 0.5695f, c.z), 8); P("ChairGreen", c.x - 0.85f, 0, c.z, E + 8, 1, false); P("ChairGreen", c.x + 1.0f, 0, c.z - 0.1f, W + 24, 1, false);
            foreach (var z in new[] { -4.2f, -9.6f }) P("WallFrameTall", 6.125f, 0.95f, z, E, 1, false); P("WallFrameTall", 12.6f, 0.95f, ParlourN - 0.005f, S, 1, false); HPicture("PaintingCaptain", 13.835f, 2.2f, -9.75f, W, 9); P("Pedestal", 6.45f, 0, -10.4f, 45); HTip("VaseBlue", 7.0f, 0.17f, -9.9f, 90, 20, 0); HMaybe("BodySeatedB", 6.14f, 0, -3.1f, E);
            HBottle(s, new Vector3(10.35f, 0.055f, -6.05f), HLying(r)); s.Emit("Green_Small", null, 0); Read("east_room", "Lamps", 6.12f, 1.55f, -5.45f, E); Read("east_room"); HFloor(HD.Pool, 8.6f, -5.5f, 40, 1.2f, 1.1f, 0.9f, 0.01f); HFloor(HD.Smear, 7.4f, -6.6f, 70, 0.9f, 2.4f, 0.85f, 0.01f); HFloor(HD.Smear, 12.4f, -4.2f, 95, 0.9f, 2.6f, 0.9f, 0.01f); HFloor(HD.AshDrift, 11.6f, -8.6f, 90, 2.2f, 2, 0.8f, 0.01f);
        }
        static Material _redInk; static Material mRedInk() => _redInk ? _redInk : _redInk = Ready("EnamelRed", SurfaceType.Wood);

        /// <summary>Board of 40 cm with a game in its middle; two pieces have fallen off.</summary>
        static void Chess(Shape s, Vector3 o, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0); const float f = 0.05f; Part(mInk, o + Vector3.up * 0.011f, new Vector3(0.45f, 0.022f, 0.45f), q); Flush("Chess_Board", false, 0.003f); Vector3 L(float x, float z, float h = 0.0235f) => o + q * new Vector3((x - 3.5f) * f, h, (z - 3.5f) * f);
            for (var x = 0; x < 8; x++) for (var z = 0; z < 8; z++) { if ((x + z) % 2 == 0) continue; s.Flat(mIvory, L(x - 0.5f, z - 0.5f), L(x + 0.5f, z - 0.5f), L(x + 0.5f, z + 0.5f), L(x - 0.5f, z + 0.5f), Vector3.up); }
            void Man(Material m, float x, float z, float h, Quaternion? lie = null, float y = 0.024f) => HTurn(s, m, L(x, z, y), lie ?? Quaternion.identity, 10, (0.017f, 0), (0.017f, 0.006f), (0.008f, 0.014f), (0.006f, h * 0.62f), (0.011f, h * 0.68f), (0.006f, h * 0.72f), (h > 0.07f ? 0.010f : 0.011f, h * 0.86f), (0.005f, h * 0.96f), (0, h));
            foreach (var (x, z, h) in new[] { (0, 1, 0.045f), (1, 1, 0.045f), (3, 3, 0.045f), (5, 2, 0.045f), (6, 1, 0.045f), (7, 1, 0.045f), (6, 0, 0.092f), (3, 0, 0.084f), (5, 0, 0.056f), (2, 3, 0.068f), (5, 4, 0.064f) }) Man(mIvory, x, z, h); foreach (var (x, z, h) in new[] { (0, 5, 0.045f), (1, 6, 0.045f), (4, 5, 0.045f), (5, 6, 0.045f), (6, 6, 0.045f), (7, 5, 0.045f), (2, 7, 0.092f), (3, 7, 0.056f), (4, 6, 0.068f), (2, 5, 0.064f) }) Man(mInk, x, z, h); Man(mInk, 8.6f, 5.2f, 0.084f, Quaternion.Euler(90, 40, 0), 0.012f); Man(mIvory, 9.2f, 1.4f, 0.045f, Quaternion.Euler(90, 200, 0), 0.012f);
        }
    }
}
