using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Upstairs, colder, greyer and quieter than below (S/briefs WH_LOOK: one key light and one mess for each room). Those who held out here covered the furniture, and then their dead, with the same sheets. They were six in the end; the table is still laid for them.
    /// Grand Staircase: a barricade of bedroom furniture, broken through. Centre Hall: forty metres of white shapes before a fire. Bedroom: snow on the four-poster. Nursery: the one tidy warm spot. Yellow Oval Room: a look-out with a red flare. Balcony: trodden snow where one jumps.
    /// Kits of its own: Tools/maps/whitehouse/upstairs.py. Walls, windows, holes and their rubble are whshell's (.Ruin), what moves is whscare's (D).
    /// </summary>
    public static partial class BuildWhiteHouse
    {
        /// <summary>Where the balustrade between the two flights has been broken out (z).</summary>
        const float StairGap0 = 5.2f, StairGap1 = 7.6f;
        const float UpS = CrossS + 0.15f, UpN = CrossN - 0.15f; // faces of the Centre Hall
        static Transform _up; static Material mUpStain, mUpGore;

        static void Upper() { var borrow = k.Borrow; k.Borrow = borrow.Append("Outpost").ToArray(); mUpStain = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/M_Decals.mat"); mUpGore = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/M_RuinDecals.mat"); UpperStairs(); UpperHall(); UpperYellow(); UpperNursery(); UpperBedroom(); UpperDressing(); UpperShutRooms(); UpperBalcony(); Read("upstairs"); Read("balcony"); k.Borrow = borrow; foreach (Transform t in k.Root) if (t.name.StartsWith("Upper_")) foreach (Transform g in t) if (Shrouded.IsMatch(g.name)) UpDull(g.gameObject); }
        static readonly System.Text.RegularExpressions.Regex Shrouded = new("Sheet|Canopy|LathPatch");

        // ---------------------------------------------------------------- helpers
        static void UpRoom(string n) => _up = k.Group("Upper_" + n);
        /// <summary>A piece that may not have landed yet: left out until it has.</summary>
        static GameObject Q(string n, float x, float y, float z, float yaw = 0, float scale = 1, bool collide = true) { if (!k.HasProp(n)) { Debug.LogWarning($"[HS] upstairs waits for {n}"); return null; } return P(n, x, y, z, yaw, scale, collide); }
        static void Q(string n, Vector3 at, Quaternion q, float scale = 1, bool collide = false) { if (k.HasProp(n)) k.Prop(n, at, q, scale, collide); }
        /// <summary>A painting, middle at y; roll = how crooked it hangs.</summary>
        static void UpArt(string n, float x, float y, float z, float yaw, float roll = 0) => Q("Painting" + n, new Vector3(x, y, z), Quaternion.Euler(0, yaw, roll));
        /// <summary>The same, fallen and leaning on the wall: x, z on the wall's face, h its height, lean in degrees.</summary>
        static void UpLeant(string n, float x, float y, float z, float yaw, float h, float lean) { var q = Quaternion.Euler(0, yaw, 0); Q("Painting" + n, new Vector3(x, y, z) + q * new Vector3(0, Mathf.Cos(lean * Mathf.Deg2Rad) * h / 2 + 0.01f, Mathf.Sin(lean * Mathf.Deg2Rad) * h / 2 + 0.03f), q * Quaternion.Euler(-lean, 0, 0)); }
        /// <summary>Something tipped over: turned by yaw, then laid on its front (90), back (-90) or side (roll), its middle at the given height.</summary>
        static void UpTipped(string n, float x, float y, float z, float yaw, float pitch, float roll, bool collide = true) => Q(n, new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(pitch, 0, roll), 1, collide);
        /// <summary>A small flame that somebody has set down. Its light is baked, with true shadows.</summary>
        static void UpFlame(string prop, float x, float y, float z, float yaw, float i, float r, float up = 0.42f) { P(prop, x, y, z, yaw, 1, false); UpGlow(new Vector3(x, y + up, z), Candle, i, r); }
        static void UpGlow(Vector3 at, Color c, float i, float r) { LampHome(false); k.Lamp("Glow_Baked", at, c, i, r, Baked); k.Under(_up); }
        /// <summary>Cell of M_Decals: 0 to 3 soot (tongue, tongue, round, corner), 4 to 7 blood (hand, smear, pool, spray), 8 to 11 ash heap, ash drift, wet boots, snow blown in, 12 to 15 frost.</summary>
        static void UpStain(int c, float x, float y, float z, Vector3 into, float roll, float w, float h, float fade = 1) => UpMark(mUpStain, c, x, y, z, into, roll, w, h, fade);
        /// <summary>Cell of M_RuinDecals: 0, 1 pools, 2, 3 drag trails, 4 hands, 5 hand slid down, 6 spray, 7 burn, 8 to 10 shots, 11 claws, 12 water from the cornice, 13 dried puddle, 14 leaves, 15 boots in blood.</summary>
        static void UpGore(int c, float x, float y, float z, Vector3 into, float roll, float w, float h, float fade = 1) => UpMark(mUpGore, c, x, y, z, into, roll, w, h, fade);
        static void UpMark(Material m, int c, float x, float y, float z, Vector3 into, float roll, float w, float h, float fade) { if (!m) return; var p = k.Decal(m, new Vector3(x, y, z), into, roll, w, h, 0.35f); p.uvScale = Vector2.one / 4; p.uvBias = new Vector2(c % 4 / 4f, 0.75f - c / 4 / 4f); p.fadeFactor = fade; p.drawDistance = 30; }
        /// <summary>Dust sheets as grey as they are after three weeks, the edge of broken plaster no brighter than the wall.</summary>
        static GameObject UpDull(GameObject g)
        {
            if (!g) return g; Material As(Material m, string n, Color c) { var d = PropBuilder.Load(Dir("Materials"), "M_H_" + n); d.shader = m.shader; d.CopyPropertiesFromMaterial(m); d.SetColor("_BaseColor", c); EditorUtility.SetDirty(d); return d; }
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => m.name switch { "M_LinenWhite" => As(m, "SheetGrey", new Color(0.86f, 0.92f, 1f)), "M_WhiteStone" or "M_PlasterLath" => As(m, "LathEdge", new Color(0.40f, 0.36f, 0.30f)), _ => m }).ToArray(); return g;
        }
        static void UpCurtain(string n, float x, float z, float yaw, float wide = 1, float high = 1) { var g = P(n, x, Up, z, yaw, 1, false); if (g) g.transform.localScale = new Vector3(wide, high, 1); }

        // ---------------------------------------------------------------- Grand Staircase
        static void UpperStairs()
        {
            UpRoom("Stairs"); const float foot = 3.9f, top = 8.8f, mid = Up / 2; const int n = 15; const float sd = (top - foot) / n, sh = mid / n; var gold = k.Surface("VelvetGold"); var red = System.IO.File.Exists(Art + "Surfaces/CarpetRedFilthy/M_CarpetRedFilthy.mat") ? Own("CarpetRedFilthy", SurfaceType.Wood) : mCarpetRed; var s = new Shape(); var r = new System.Random(5);
            // The red runner: up the first flight, across the landing, up the second. Torn away where the banister went; its rods lie about, their brass gone dull: polished they shone like glowing wires
            var rod = Tint("StairRod", "Brass", new Color(0.30f, 0.22f, 0.12f), SurfaceType.Metal, 0.34f);
            void Strip(float x, float y0, float z0, int dir, int gone0, int gone1)
            {
                for (var i = 0; i < n; i++)
                {
                    if (i >= gone0 && i <= gone1) continue; float z = z0 + dir * (sd * i - 0.013f), z2 = z0 + dir * (sd * (i + 1) - 0.013f), y = y0 + sh * i + 0.009f, y2 = y + sh; var ragged = i == gone0 - 1; if (ragged) z2 = Mathf.Lerp(z, z2, 0.7f);
                    foreach (var (a, b, m) in new[] { (-0.98f, -0.92f, red), (-0.92f, -0.86f, gold), (-0.86f, 0.86f, red), (0.86f, 0.92f, gold), (0.92f, 0.98f, red) }) { s.Flat(m, new Vector3(x + a, y, z), new Vector3(x + b, y, z), new Vector3(x + b, y2, z), new Vector3(x + a, y2, z), Vector3.back * dir); s.Flat(m, new Vector3(x + a, y2, z), new Vector3(x + b, y2, z), new Vector3(x + b, y2, z2 + dir * (ragged ? 0.04f : 0)), new Vector3(x + a, y2, z2 - dir * (ragged ? 0.03f : 0)), Vector3.up); }
                    if (!ragged && r.NextDouble() > 0.25) Part(rod, x - 1.02f, x + 1.02f, y2 + 0.002f, y2 + 0.016f, z2 - dir * 0.022f - 0.007f, z2 - dir * 0.022f + 0.007f);
                }
            }
            void Mat(float x0, float x1, float z0, float z1, float y) { void R(Material m, float g, float up) => s.Flat(m, new Vector3(x0 + g, y + up, z0 + g), new Vector3(x1 - g, y + up, z0 + g), new Vector3(x1 - g, y + up, z1 - g), new Vector3(x0 + g, y + up, z1 - g), Vector3.up); R(red, 0, 0.009f); R(gold, 0.06f, 0.012f); R(red, 0.12f, 0.015f); }
            Strip(8.78f, 0, foot, 1, 99, 99); Strip(12.22f, mid, top, -1, 6, 8); Mat(7.8f, 13.2f, top + 0.05f, 10.66f, mid); Mat(11.24f, 13.2f, 2.36f, foot - 0.02f, Up); s.Emit("Stair_Runner", null, 0.7f); foreach (var (x, i, a) in new[] { (8.4f, 5, 14f), (9.1f, 9, -21f) }) Part(mBrass, new Vector3(x, sh * (i + 1) + 0.018f, foot + sd * (i + 0.55f)), new Vector3(2.0f, 0.014f, 0.014f), Quaternion.Euler(0, a * 0.4f, 0)); Flush("Stair_Rods", false, 0.003f);

            // The banister: a grown man's weight went through it
            for (var i = 0; i <= 24; i++) { var z = Mathf.Lerp(foot + 0.05f, top - 0.05f, i / 24f); if (z < StairGap0 || z > StairGap1) continue; var y = Up - (z - foot) / (top - foot) * mid + 0.1f; var h = Rnd(r, 0.05f, 0.34f); var q = Quaternion.Euler(Rnd(r, -5, 5), 0, Rnd(r, 2, 16)); Part(mTrim, new Vector3(10.5f, y, z) + q * Vector3.up * h / 2, new Vector3(0.04f, h, 0.04f), q); Part(mBoards, new Vector3(10.5f, y, z) + q * new Vector3(0.008f, h + 0.02f, 0.006f), new Vector3(0.010f, 0.06f, 0.012f), q); Part(mBoards, new Vector3(10.5f, y, z) + q * new Vector3(-0.01f, h + 0.01f, -0.008f), new Vector3(0.008f, 0.04f, 0.010f), q); }
            Flush("Banister_Stumps", false, 0.003f); { var along = new Vector3(0, mid, top - foot).normalized; var f = Vector3.ProjectOnPlane(new Vector3(-0.62f, -0.78f, 0), along).normalized; Q("BanisterPiece", new Vector3(10.24f, (6.1f - foot) / (top - foot) * mid + 0.66f, 6.1f), Quaternion.LookRotation(f, Vector3.Cross(f, along))); }

            // The barricade: a bedroom's furniture thrown down the stairs against them. It held until somebody came through the middle
            float A(float z) => (z - foot) / (top - foot) * mid; float B(float z) => mid + (top - z) / (top - foot) * mid; const float W0 = 7.15f, E0 = 13.85f; var up = new Vector3(0, mid, top - foot).normalized; var nrm = Vector3.Cross(up, Vector3.right).normalized; if (nrm.y < 0) nrm = -nrm;
            Q("CabinetCarved", new Vector3(W0 + 0.60f, A(8.35f), 8.35f) + nrm * 0.86f, Quaternion.LookRotation(Vector3.right, -up) * Quaternion.Euler(0, 0, 4), 1, true); Q("BedFrame", new Vector3(10.36f, A(5.3f), 5.3f) + nrm * 0.46f, Quaternion.LookRotation(up, Vector3.left) * Quaternion.Euler(0, 0, 5), 1, true); Q("Mattress", new Vector3(9.35f, A(4.25f) + 0.16f, 4.2f), Quaternion.Euler(-24, 64, 6)); UpTipped("ChairGreen", 9.95f, A(6.9f) + 0.42f, 6.9f, 205, 24, 96, false); UpTipped("ChairLeather", 7.9f, A(5.0f) + 0.30f, 5.0f, 120, -70, 20, false); Q("ChairGalaBroken", 8.6f, A(4.5f) + 0.12f, 4.5f, 30, 1, false); UpTipped("Nightstand", 7.55f, A(5.9f) + 0.30f, 5.9f, 70, -28, 92, false);
            UpTipped("Commode", 13.5f, mid + 0.02f, 10.45f, 205, 0, 0); Q("ChairGalaFallen", 12.5f, mid, 10.2f, 60, 1, false); Q("ChairGalaBroken", 11.2f, mid + 0.02f, 10.4f, 130, 1, false); Q("SuitcaseOpen", 9.7f, mid + 0.02f, 10.25f, 160, 1, false); Q("ClothesPile", 9.0f, mid + 0.02f, 9.35f, 30, 0.9f, false); Q("PlasterSlabs", 12.0f, mid + 0.02f, 9.5f, 20, 0.8f, false); Q("GlassShards", 8.75f, mid + 0.016f, 10.35f, 0, 0.9f, false); 
            // Somebody stands at the window, seen from the foot of the stairs. It is a sheet
            P("SheetedStanding", 8.05f, mid, 10.32f, 158); D("CurtainTorn", 12.2f, mid, 10.8f, S); D("SnowIn", 8.8f, mid + 0.9f, 10.8f, S);
            // People who never lived, going up with one; the further up, the worse they hang
            UpArt("Senator", W0, A(4.75f) + 1.95f, 4.75f, E, 2); UpArt("Merchant", W0, mid + 2.05f, 9.35f, E, 5); UpArt("General", 10.5f, mid + 2.15f, 10.8f, S, -3); Q("PaintingSlashed1", new Vector3(E0, B(8.35f) + 1.95f, 8.35f), Quaternion.Euler(0, W, -5)); UpArt("Captain", E0, B(6.85f) + 1.95f, 6.85f, W, 6); UpArt("Doctor", E0, B(5.7f) + 1.95f, 5.7f, W, 14); UpArt("River", W0, Up + 2, 7.1f, E, 6); { var n2 = new Vector3(0, nrm.y, -nrm.z); var u2 = new Vector3(0, up.y, -up.z); Q("PaintingJudge", new Vector3(13.15f, B(7.5f), 7.5f) + n2 * 0.07f, Quaternion.LookRotation(-n2, Quaternion.AngleAxis(24, n2) * u2)); }
            P("LathPatchA", E0, B(4.5f) + 2.0f, 4.55f, W, 1, false); P("LathPatchC", 12.3f, Up + 3.0f, 10.8f, S, 1, false); P("LathPatchB", W0, Up + 0.6f, 5.0f, E, 1, false);
            // One trail, wet and wide, and it goes up
            for (var i = 0; i < 5; i++) { var z = Mathf.Lerp(4.5f, 8.2f, i / 4f); UpGore(2 + i % 2, 9.5f + 0.1f * Mathf.Sin(i * 2), A(z) + 0.1f, z, -nrm, 4 * Mathf.Sin(i * 5), 1.15f, 1.75f); UpGore(3 - i % 2, Mathf.Lerp(11.5f, 12.2f, i / 4f), B(z) + 0.1f, z, -new Vector3(0, nrm.y, -nrm.z), 5 * Mathf.Sin(i * 3), 1.15f, 1.75f); }
            foreach (var z in new[] { 6.7f, 6.1f }) UpGore(z > 6.5f ? 3 : 2, 12.05f, B(z) + 0.1f, z, -new Vector3(0, nrm.y, -nrm.z), z > 6.5f ? 6 : -4, 1.7f, 1.9f); UpGore(0, 9.7f, mid, 9.35f, Vector3.down, 40, 1.5f, 1.5f); UpGore(2, 10.7f, mid, 9.5f, Vector3.down, 84, 1.1f, 1.9f); UpGore(5, E0, B(6.4f) + 1.15f, 6.3f, Vector3.right, -8, 0.6f, 0.6f); UpGore(4, W0, A(6.0f) + 1.2f, 5.6f, Vector3.left, 10, 0.8f, 0.8f); UpGore(3, 11.9f, Up, 3.2f, Vector3.down, 176, 1.1f, 1.8f); UpGore(11, 10.4f, A(6.2f) + 0.9f, 6.2f, Vector3.right, 0, 1.1f, 1.1f);
        }

        // ---------------------------------------------------------------- Centre Hall
        /// <summary>The red carpet as the one in the Cross Hall, a third darker, its gold braid gone brown.</summary>
        static void UpRunner(GameObject g) { if (!g) return; var red = Tint("CarpetUp", "CarpetRedFilthy", new Color(1f, 0.82f, 0.80f), SurfaceType.Dirt); var braid = Tint("BraidOld", "VelvetGold", new Color(0.62f, 0.54f, 0.42f), SurfaceType.Dirt); foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(m => !m ? m : m.name.Contains("CarpetRed") ? red : m.name.Contains("VelvetGold") ? braid : m).ToArray(); }
        static void UpperHall()
        {
            UpRoom("Hall"); foreach (var x in new[] { -14f, -10f, 10f, 14f }) UpRunner(P("RunnerRed", x, Up, 0.5f, x is -14 or 10 ? E : W, 1, false)); UpRunner(Q("RunnerRucked", -6, Up, 0.5f, W, 1, false)); UpRunner(Q("RunnerRucked", 6, Up, 0.5f, E, 1, false)); UpRunner(P("RunnerRedEnd", 16.5f, Up, 0.5f, E, 1, false)); UpRunner(P("RunnerRedEnd", -16.5f, Up, 0.5f, W, 1, false));
            // Three weeks of boots have gone over it; somebody was dragged from the stairs to the others; embers have burnt holes in the edge
            foreach (var (x, z, roll, w, l, fade) in new[] { (14.9f, 0.18f, 93f, 0.75f, 2.1f, 0.75f), (13.0f, 0.34f, 96f, 0.8f, 2.2f, 0.9f), (11.15f, 0.66f, 103f, 0.8f, 2.1f, 1f) }) UpGore(2, x, Up + 0.02f, z, Vector3.down, roll, w, l, fade); foreach (var (x, z, roll, s, fade) in new[] { (12.3f, -0.12f, 262f, 1.2f, 0.8f), (8.6f, -0.22f, 277f, 1.2f, 0.7f), (3.2f, 0.62f, 95f, 1.2f, 0.55f), (-2.4f, 0.2f, 268f, 1.2f, 0.5f), (-9.6f, 0.5f, 84f, 1.2f, 0.5f) }) UpGore(15, x, Up + 0.02f, z, Vector3.down, roll, s, s, fade); foreach (var (x, z, roll, s) in new[] { (15.6f, 0.6f, 88f, 1.1f), (9.9f, 0.05f, 95f, 1.1f), (1.0f, 0.4f, 91f, 1.1f), (-5.0f, 0.3f, 86f, 1.1f), (-11.8f, 0.4f, 93f, 1.1f) }) UpStain(10, x, Up + 0.02f, z, Vector3.down, roll, s, s, 0.8f); foreach (var (x, z, s) in new[] { (12.55f, -0.44f, 0.6f), (7.2f, -0.5f, 0.45f), (15.2f, 1.46f, 0.5f), (-8.8f, 1.42f, 0.6f), (-13.1f, -0.45f, 0.5f) }) UpGore(7, x, Up + 0.02f, z, Vector3.down, x * 77, s, s);
            // From the stairs one looks west: dark, and at the far end the barrel burns behind white shapes. Some are about as high as a person
            P("SheetedMirror", -16.15f, Up, UpN - 0.42f, 172); P("SheetedStanding", -14.9f, Up, UpS + 0.44f, 40) /* 1.45 m free beside the eagle, or a Wailer is shut in at the west end */; P("SheetedSofa", -14.1f, Up, UpN - 0.66f, S); P("SheetedStanding", -12.3f, Up, UpS + 0.46f, 95); P("SheetedChair", -11.2f, Up, UpS + 0.56f, 12); P("SheetedMirror", -4.9f, Up, UpS + 0.42f, 170); P("SheetedTable", -5.9f, Up, UpN - 0.6f, 178); P("SheetedSeated", 5.3f, Up, UpS + 0.56f, -14); P("SheetedStanding", 2.05f, Up, UpN - 0.48f, 196); P("SheetedStanding", 18.75f, Up, UpS + 0.5f, 300);
            // Under the last sheets lie those who did not see the end, in a row. One place is empty
            Q("BodySheetA", 10.02f, Up + 0.014f, 1.36f, 182, 1, false); if (!D("SheetBody", 8.83f, Up + 0.014f, 1.40f, -3)) Q("BodySheetB", 8.83f, Up + 0.014f, 1.40f, 177, 1, false); /* 3 m from the painted eyes, or the fright never comes */ Q("BodySheetB", 7.65f, Up + 0.014f, 1.36f, 183, 1, false); Q("BodySheetA", 6.47f, Up + 0.014f, 1.33f, 175, 1, false); Q("SheetThrown", 5.0f, Up + 0.014f, 1.55f, 96, 0.62f, false); Q("ShoesPile", 10.4f, Up, 2.0f, 30, 0.7f, false);
            // All doors are shut but the ways; light under one, and somebody behind another
            Part(mGlow, 2.96f, 4.04f, Up + 0.004f, Up + 0.016f, UpN - 0.012f, UpN - 0.004f); Flush("Under_Door", false, 0); UpGlow(new Vector3(3.5f, Up + 0.07f, UpN - 0.16f), Candle, 0.35f, 2.2f); D("ShadowPane", -3.5f, Up, UpN - 0.02f, S);
            // What stood here before: book cases beside the oval room, a mirror nobody wanted to look into, the bride. Across from the stairs somebody has written (.Papers: keep x 10.2 to 11.9 free)
            P("BookcaseHall", -3.05f, Up, UpS, N); Q("BookcaseSpilled", 3.05f, Up, UpS, N); Q("BookcaseSpilled", -7.95f, Up, UpN, S); P("BookSpill", -3.4f, Up + 0.012f, -0.5f, 20, 0.5f, false); P("ConsoleCarved", 0.2f, Up, UpN - 0.29f, S); Q("MirrorTall", new Vector3(0.15f, Up + 0.98f, UpN - 0.04f), Quaternion.Euler(0, S, -7)); Q("GlassShards", 0.5f, Up + 0.012f, 1.7f, 0, 0.7f, false);
            P("ConsoleCarved", 14.75f, Up, UpS + 0.3f, N); UpArt("Bride", 14.75f, Up + 2.05f, UpS, N, 5); P("CandleThree", 14.35f, Up + 0.92f, UpS + 0.27f, -10, 1, false); UpArt("Winter", -14.1f, Up + 1.95f, UpN, S, -6); UpArt("Poet", -6.6f, Up + 1.95f, UpS, N, 5); UpLeant("Harbour", -6.9f, Up, UpS, N, 1.07f, 13); P("TrunkOld", 14.6f, Up, UpN - 0.3f, 183); P("TrunkOld", 14.5f, Up + 0.6f, UpN - 0.3f, 176, 0.72f); Q("SuitcaseShut", 15.35f, Up, UpN - 0.35f, 20);
            // Water came down the walls, boards are torn up where they looked for a way down
            foreach (var (x, yaw) in new[] { (-13.0f, S), (4.9f, S), (14.75f, S), (-18.6f, N), (-1.55f, N), (14.9f, N) }) UpGore(12, x + 0.2f, UpCeil - 1.0f, yaw == S ? UpN : UpS, yaw == S ? Vector3.forward : Vector3.back, 0, 2, 2, 0.9f);
            P("FloorTorn", 2.55f, Up, 0.35f, 4, 1.15f, false); P("FloorTorn", -9.4f, Up + 0.012f, 1.45f, 182, 0.9f, false); P("LathPatchB", 7.1f, Up + 1.75f, UpN, S, 1, false); P("LathPatchC", 16.0f, Up + 1.5f, UpN, S, 1, false);
            Q("PlasterSlabs", 2.0f, Up + 0.02f, -0.5f, 70, 0.7f, false); Q("CablesHanging", -9.9f, UpCeil, 0.2f, 0, 1, false); Q("RubbleS", 13.6f, Up, UpS + 0.38f, 120, 0.8f); Q("PlasterSlabs", -10.2f, Up + 0.016f, -0.5f, 10, 0.9f, false); P("LeavesDrift", -19.3f, Up, -0.75f, E, 1, false); P("LeavesDrift", 19.4f, Up, 1.6f, W, 0.9f, false);
            // No blood here but one thin line along the wall, at the height of a hand, the whole length
            var r = new System.Random(3); foreach (var (a, b) in new[] { (10.6f, 4.35f), (2.6f, -2.6f), (-4.35f, -9.6f), (-11.65f, -16.1f) }) for (var x = a; x > b + 0.4f; x -= 1.15f) UpStain(5, x - 0.55f, Up + 1.12f + 0.05f * Mathf.Sin(x * 1.7f), UpN, Vector3.forward, 90 + Rnd(r, -3, 3), 0.085f, 1.5f, 0.95f);
            UpStain(9, -15.5f, Up, UpS + 0.35f, Vector3.down, 0, 1.5f, 0.8f, 0.9f); UpStain(0, -5.4f, Up + 2.75f, UpS, Vector3.back, 0, 0.6f, 1, 0.55f); UpStain(1, 13.4f, Up + 2.75f, UpS, Vector3.back, 0, 0.6f, 1, 0.55f);
        }

        // ---------------------------------------------------------------- Yellow Oval Room
        static void UpperYellow()
        {
            UpRoom("Yellow"); Vector3 At(float deg, float r) => OnOval(Yellow, BlueRx * r, BlueRz * r, deg); float In(float deg) => YawOf(-OvalOut(BlueRx, BlueRz, deg)); void Round(string p, float deg, float r, float scale = 1, bool collide = true, float turn = 0) { var a = At(deg, r); Q(p, a.x, Up, a.z, In(deg) + turn, scale, collide); }
            // The table is laid for six. Five are gone; the sixth sits under a sheet, its back to who comes in, black before the red light
            P("CarpetState", 0, Up + 0.006f, -7, 0, 1, false); P("TableRound", 0, Up, -7, 20, 0.92f); P("TeaForSix", 0, Up + 0.792f, -7, 14, 1, false); P("SheetedSofa", -1.58f, Up, -7, E, 0.96f); P("SofaCream", 1.44f, Up, -7.04f, W + 7); Q("TeaFloor", 0.95f, Up + 0.018f, -8.0f, 30, 1, false); P("SheetedSeated", 0, Up, -5.62f, S); P("ArmchairCream", 0.42f, Up, -8.72f, -28);
            // The look-out: sand bags and a chair at the balcony door, nineteen burnt flares, one for each night, and the last one, burning low
            Q("Bags_Wall2", -2.15f, Up - 0.03f, -10.75f, 18); Q("Bags_Pile", 2.15f, Up - 0.02f, -10.9f, 160, 0.8f); P("ChairLeather", 1.75f, Up, -10.0f, 190, 1, false); P("FieldGlasses", -1.55f, Up + 1.03f, -10.95f, 200, 1.1f, false); P("FlaresSpent", 1.15f, Up + 0.004f, -9.75f, -8, 1.15f, false); Q("SuitcaseShut", 2.55f, Up, -10.35f, 70, 1, false); P("FlareLit", 0.75f, Up + 0.02f, -10.35f, 35, 1, false); Q("TinsScatter", -2.6f, Up + 0.01f, -10.3f, 40, 0.9f, false); Q("CampBed", -3.55f, Up, -9.55f, 48);
            { var at = new Vector3(0.9f, Up + 0.16f, -10.35f); var fire = new Color(1f, 0.11f, 0.05f); UpGlow(at + Vector3.up * 0.12f, fire, 5, 11); Unit("Flare", at, false, t => { k.Lamp("Light", at + Vector3.up * 0.1f, fire, 3.5f, 7, Live, LightType.Point, null, 90, true); Flame(t, 0.7f); }); /* with shadow, or it shines through the floor onto the ceiling of the Blue Room */ k.Under(_up); }
            // The other half, grey under its sheets
            Round("SheetedStanding", 118, 0.86f); Round("SheetedMirror", 152, 0.88f); Round("SheetedChair", 200, 0.62f); Round("Pedestal", 14, 0.93f); UpTipped("VaseBlue", 3.5f, Up + 0.17f, -5.6f, 30, 0, 88, false); Round("CabinetSmashed", 331, 0.86f); k.Clip(At(331, 0.94f) + Vector3.up * 1.9f, new Vector3(1.9f, 3.8f, 1.05f), In(331)); /* over it and behind it: whoever crept in there, from below or from its top, lay a step too far away for the dead */ Round("PlasterSlabs", 28, 0.70f, 1, false); UpTipped("Gramophone", At(168, 0.72f).x, Up + 0.22f, At(168, 0.72f).z, 40, 0, 84, false);
            { var a = At(238, 0.985f); D("CurtainTorn", a.x, Up, a.z, In(238)); a = At(302, 0.985f); UpCurtain("CurtainGold", a.x, a.z, In(302), 0.94f, 0.9f); a = At(238, 1); D("MoonBeam", a.x, Up + 1.6f, a.z, In(238)); } if (k.HasProp("SnowFloorA")) P("SnowFloorA", 0.1f, Up, -12.1f, 6, 0.9f, false); else P("SnowDriftA", 0.2f, Up - 0.02f, -11.75f, 8, 0.62f, false); UpStain(11, 0.1f, Up, -10.6f, Vector3.down, 180, 2.4f, 2.0f); UpStain(10, 0.3f, Up, -9.7f, Vector3.down, 176, 0.9f, 1.5f, 0.7f); Round("LeavesDrift", 290, 0.90f, 1, false); Round("GlassShards", 300, 0.80f, 1, false); Round("GlassShards", 240, 0.80f, 0.9f, false);
            UpStain(2, At(208, 1).x, Up + 2.3f, At(208, 1).z, OvalOut(BlueRx, BlueRz, 208), 0, 1.3f, 1.3f, 0.5f);
        }

        // ---------------------------------------------------------------- nursery
        static void UpperNursery()
        {
            UpRoom("Nursery"); const float w = -11.85f, e = -6.12f, s = -10.8f, n = CrossS - 0.15f;
            // The one tidy, warm spot in the house, far back in a dark room: a small lamp, a made bed, and the toys in a row, looking at the door. That is why it frightens
            P("BedCarved", e - 0.89f, Up, -10.05f, W, 0.8f); P("Nightstand", e - 0.27f, Up, -8.35f, W); UpFlame("OilLamp", e - 0.22f, Up + 0.616f, -8.47f, 20, 3.4f, 6, 0.44f);
            foreach (var (n_, x, z, yaw, sit, sc) in new[] { ("TeddyBear", -8.35f, -8.95f, 14f, -64f, 1f), ("TeddyBear", -8.78f, -8.85f, -6f, -72f, 0.85f), ("TeddyBear", -9.60f, -8.9f, 4f, -58f, 1.1f) }) Q(n_, new Vector3(x, Up + 0.10f * sc, z), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(sit, 0, 0), sc); P("ToyBlocks", -9.15f, Up, -9.3f, 200, 1, false); P("ToyTrain", -9.05f, Up, -8.5f, 80, 1, false); P("RockingHorse", -10.05f, Up, -8.35f, 24);
            // They got away: a rope of sheets from the bed post over the sill, a chair that stood against the door
            P("SheetRope", -8.2f, Up, s, N, 1, false); UpTipped("ChairLeather", -10.35f, Up + 0.24f, -2.25f, 200, -86, 0, false); P("TrunkOld", -11.35f, Up, -5.15f, 92, 0.9f); Q("SheetThrown", -7.0f, Up + 0.56f, -10.0f, 80, 0.45f, false);
            // The dark round about it
            P("DollsHouse", e, Up, -3.55f, W); UpGlow(new Vector3(e - 0.85f, Up + 0.55f, -3.5f), Candle, 0.5f, 3); P("Cot", e - 0.46f, Up, -5.15f, W); if (!D("ChairRocks", -11.2f, Up, -2.35f, 128)) P("RockingChair", -11.2f, Up, -2.35f, 128); P("LeavesDrift", -8.4f, Up, s + 0.5f, 0, 0.8f, false); Q("GlassShards", -8.7f, Up + 0.01f, -10.2f, 0, 0.7f, false); Q("PapersScatter", -9.2f, Up + 0.01f, -3.6f, 20, 0.9f, false);
            UpArt("Governess", e, Up + 2.05f, -9.95f, W, 0); UpGore(12, w, UpCeil - 1, -5.4f, Vector3.left, 0, 2, 2, 0.8f); UpGore(12, w, UpCeil - 1, -9.4f, Vector3.left, 0, 2, 2, 0.8f);
            UpStain(3, -9.4f, UpCeil - 0.5f, s, Vector3.back, 0, 1.4f, 1.2f, 0.5f); UpStain(9, -11.2f, Up, -7, Vector3.down, 90, 1.4f, 1.1f, 0.7f);
        }

        // ---------------------------------------------------------------- bedroom
        static void UpperBedroom()
        {
            UpRoom("Bedroom"); const float w = 12.15f, s = -10.8f, n = CrossS - 0.15f; // the floor is gone at x 18.7..21.5, z -5..-2.5 (fire light from below), the south wall at x 14.6..17
            // The great bed stands beside the way to the hole in the wall, its foot towards it, its canopy in rags blown into the room. Snow lies on it. Somebody was ill here, and somebody stayed
            const float bx = 13.95f, bz = -6.3f, turn = 165; P("BedFourPoster", bx, Up, bz, turn); P("BedSnow", bx, Up, bz, turn, 1, false); P("CanopyTorn", bx, Up, bz, turn, 1, false);
            P("Nightstand", 15.35f, Up, -6.0f, turn); P("CandleSingle", 15.4f, Up + 0.616f, -6.05f, 0, 1, false); P("IVStand", 15.35f, Up, -6.95f, 30); UpTipped("IVStand", 17.7f, Up + 0.12f, -8.0f, 100, 86, 0, false); P("Trolley", 16.15f, Up, -8.05f, 12, 0.8f); P("ChairGreen", 15.95f, Up, -7.0f, 262, 1, false);
            // The rest of the room, calm
            P("CarpetState", 16.6f, Up, -7.5f, 7, 0.95f, false); P("DressingTable", 17.85f, Up, s, N); UpTipped("Ottoman", 18.2f, Up + 0.26f, s + 1.3f, 30, 0, 92, false); P("DayBed", 19.9f, Up, -7.75f, 104); UpTipped("ChairLeather", 17.3f, Up + 0.24f, -3.4f, 140, 4, 88, false);
            if (k.HasProp("SnowFloorB")) { P("SnowFloorB", 15.8f, Up, s, N, 1, false); P("SnowFloorA", 13.1f, Up, s, 8, 0.9f, false); } else P("SnowDriftB", 15.6f, Up - 0.03f, s + 1.1f, 6, 0.7f, false); D("CurtainTornLow", 19, Up, s, N); D("Papers", 17.6f, Up, -8.8f, 0); Q("PlasterSlabs", 17.7f, Up + 0.014f, -4.2f, 80, 1, false); Q("CablesHanging", 18.2f, UpCeil, -3.4f, 90, 1, false); P("LeavesDrift", 21.3f, Up, -8.2f, W, 1, false);
            // The floor still smoulders where it burnt through: that is the glow one sees from the lawn in the shell hole
            D("EmberHeap", 18.15f, Up + 0.01f, -5.75f, 40, 0.9f); UpGlow(new Vector3(17.5f, Up + 0.65f, -6.7f), new Color(1f, 0.45f, 0.16f), 2.6f, 6.5f);
            UpArt("Widow", w, Up + 1.95f, -2.9f, E, 3); UpArt("Storm", 19.9f, Up + 2, n, S, -9); UpGore(12, 15.0f, UpCeil - 1, n, Vector3.forward, 0, 2, 2, 0.8f); UpGore(12, w, UpCeil - 1, -7.2f, Vector3.left, 0, 2, 2, 0.8f);
            UpStain(3, 20.9f, UpCeil - 0.6f, n, Vector3.forward, 0, 1.6f, 1.4f, 0.5f); UpStain(11, 15.8f, Up, -8.6f, Vector3.down, 180, 3.4f, 3.2f); UpStain(11, 14.4f, Up, -8.9f, Vector3.down, 200, 2.2f, 2.0f, 0.8f);
        }

        // ---------------------------------------------------------------- dressing room
        static void UpperDressing()
        {
            UpRoom("Dressing"); const float w = 6.12f, e = 11.85f, s = -10.8f, n = CrossS - 0.15f;
            // A company of gowns with nobody in them, before the mirrors
            P("DressFormGown", 8.7f, Up, -9.55f, 8); P("DressFormWhite", 7.45f, Up, -9.2f, 40); P("DressForm", 11.35f, Up, -10.35f, -40); /* in the corner behind the screens: between them and the gown the dead need 1.5 m to get there */ UpTipped("DressForm", 9.7f, Up + 0.2f, -7.3f, 70, -86, 0, false); P("ScreenFolding", 11.1f, Up, -8.95f, 292); k.Clip(new Vector3(11.58f, Up + 1, -8.9f), new Vector3(0.55f, 2, 1.7f)); /* no room between them and the wall */ P("CoatRailFull", w + 0.42f, Up, -9.95f, E, 0.9f);
            P("DressingTable", w, Up, -2.55f, E); UpTipped("DressingTable", w + 0.1f, Up, -4.4f, 84, 0, 0); P("Ottoman", w + 1.3f, Up, -3.4f, 95, 0.8f); Q("DresserLooted", e, Up, -2.75f, W); P("SheetedMirror", e - 0.4f, Up, -7.0f, 256); P("MirrorTall", 10.75f, Up + 0.85f, n - 0.04f, S, 0.95f, false); UpFlame("CandleSingle", w + 0.27f, Up + 0.78f, -3.05f, 90, 1.0f, 6, 0.36f);
            Q("GlassShards", 10.6f, Up + 0.01f, -2.1f, 0, 0.7f, false); Q("ClothesPile", 8.1f, Up, -7.9f, 0, 1, false); Q("ShoesPile", 7.0f, Up, -8.3f, 100, 0.9f, false); Q("PlasterSlabs", 8.9f, Up + 0.01f, -4.1f, 100, 0.9f, false); Q("RubbleS", 10.9f, Up, -3.9f, 10, 0.9f);
            UpCurtain("CurtainLow", 8.2f, s, N); P("LeavesDrift", 9.9f, Up, s + 0.42f, 0, 0.8f, false); P("LathPatchB", w, Up + 1.6f, -8.6f, E, 1, false); UpStain(4, e, Up + 1.2f, -3.6f, Vector3.right, 12, 0.4f, 0.44f, 0.9f); UpStain(5, 8.8f, Up, -5.9f, Vector3.down, 170, 0.8f, 2.2f, 0.7f); P("PapersB", 8.2f, Up + 0.004f, -5.4f, 100, 0.5f, false);
        }

        /// <summary>What one sees through the hatches: rooms nobody has opened.</summary>
        static void UpperShutRooms()
        {
            UpRoom("Shut"); P("SheetedStanding", -13.2f, Up, 5.6f, 118); P("SheetedChair", -7.75f, Up, 4.9f, 230); P("BookcaseHall", -10.6f, Up, 10.75f, S); P("SheetedTable", -10.4f, Up, 8.2f, 14);
            P("TrunkOld", 14.75f, Up, 4.7f, 84); P("TrunkOld", 14.75f, Up + 0.6f, 4.7f, 96, 0.8f); P("SheetedMirror", 19.3f, Up, 5.2f, 220); P("SheetedChair", 17, Up, 8.3f, 170); P("SheetedTable", -13.2f, Up, -3, 80);
        }

        // ---------------------------------------------------------------- balcony
        static void UpperBalcony()
        {
            UpRoom("Balcony"); var s = new Shape(); const int na = 100, nr = 24; var trod_ = Tint("SnowTrod", "Snow", new Color(0.50f, 0.50f, 0.52f), SurfaceType.Dirt); const float fy = Up - 0.004f; var door = new Vector2(0, -12.5f); var gap = new Vector2(5.3f, -12.1f); var turn = new Vector2(2.2f, -13.7f);
            float Seg(Vector2 p, Vector2 a, Vector2 b) { var d = b - a; return Vector2.Distance(p, a + d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)); }
            // From the house's bow (seen from the middle of the portico) out to the balustrade; trodden from the door to the gap
            Vector3 Pt(int i, int j) { var a = Mathf.Lerp(180, 360, i / (float)na) * Mathf.Deg2Rad; float c = Mathf.Cos(a), z = Mathf.Sin(a), rx = BlueRx + Inner + 0.02f, rz = BlueRz + Inner + 0.02f, dz = Portico.z - Yellow.z; float A = c * c / rx / rx + z * z / rz / rz, B = 2 * dz * z / rz / rz, C = dz * dz / rz / rz - 1; var r0 = (-B + Mathf.Sqrt(B * B - 4 * A * C)) / 2 / A; var r1 = 1 / Mathf.Sqrt(c * c / 27.2f + z * z / 20.5f); var r = Mathf.Lerp(r0, r1, j / (float)nr); return new Vector3(c * r, 0, Portico.z + z * r); }
            float High(Vector3 p, float t) { var q = new Vector2(p.x, p.z); var path = Mathf.Min(Seg(q, door, turn), Seg(q, turn, gap)); var bank = 0.17f * Mathf.Pow(1 - t, 3) + 0.10f * Mathf.Pow(t, 5); var lie = 0.055f + bank + 0.05f * (Mathf.PerlinNoise(p.x * 1.1f + 9, p.z * 1.1f + 40) - 0.4f) + 0.012f * Mathf.PerlinNoise(p.x * 7 + 3, p.z * 7 + 60); var trod = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.28f, 0.62f, path + 0.10f * (Mathf.PerlinNoise(p.x * 4, p.z * 4 + 50) - 0.5f))); return Mathf.Max(0.006f, Mathf.Lerp(0.008f + 0.014f * Mathf.PerlinNoise(p.x * 9 + 7, p.z * 9 + 70), lie, trod)); }
            var g = new Vector3[na + 1, nr + 1]; for (var i = 0; i <= na; i++) for (var j = 0; j <= nr; j++) { var p = Pt(i, j); p.y = fy + High(p, j / (float)nr); g[i, j] = p; }
            Vector3 Nor(int i, int j) { var v = Vector3.Cross(g[Mathf.Min(na, i + 1), j] - g[Mathf.Max(0, i - 1), j], g[i, Mathf.Min(nr, j + 1)] - g[i, Mathf.Max(0, j - 1)]); return (v.y < 0 ? -v : v).normalized; }
            for (var i = 0; i < na; i++) for (var j = 0; j < nr; j++) { var q = new[] { (i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1) }; s.Quad(mSnow, q.Select(c => g[c.Item1, c.Item2]).ToArray(), q.Select(c => Nor(c.Item1, c.Item2)).ToArray(), q.Select(c => new Vector2(g[c.Item1, c.Item2].x, g[c.Item1, c.Item2].z)).ToArray()); }
            s.Emit("Balcony_Snow", null, 0.8f); s = new Shape(); Vector3 On(float t, float side) { var c = Vector2.Lerp(Vector2.Lerp(door, turn, t), Vector2.Lerp(turn, gap, t), t); var d = (Vector2.Lerp(turn, gap, t) - Vector2.Lerp(door, turn, t)).normalized; var w = side * (0.40f + 0.16f * (Mathf.PerlinNoise(t * 9 + side * 5 + 20, 3) - 0.5f) + 0.05f * Mathf.Sin(t * 60 + side)); var p = c + new Vector2(-d.y, d.x) * w; return new Vector3(p.x, fy + 0.034f, p.y); }
            for (var i = 0; i < 48; i++) for (var j = 0; j < 4; j++) { float a = i / 48f, b = (i + 1) / 48f, c = j / 2f - 1, d = (j + 1) / 2f - 1; s.Flat(trod_, On(a, c), On(a, d), On(b, d), On(b, c), Vector3.up); } s.Emit("Balcony_Path", null, 0.8f);
            // On the rail, but not where the sheet hangs
            var r = new System.Random(9); for (var d = 184f; d < RailGap0 - 2; d += 3) { if (d is > 228 and < 312 || r.NextDouble() < 0.18) continue; var m = OnOval(Portico, PortRx - 1, PortRz - 1, d + 1.5f, Up); var h = Rnd(r, 0.025f, 0.055f); Part(mSnow, m + Vector3.up * (1.018f + h / 2), new Vector3(0.262f, h, Rnd(r, 0.13f, 0.18f)), Quaternion.Euler(0, YawOf(OvalOut(PortRx - 1, PortRz - 1, d + 1.5f)), 0)); }
            Flush("Balcony_RailSnow", false, 0.014f);
            // They waved from here for as long as there was somebody to wave to (the sheets over the rail: .Grounds)
            Q(k.HasProp("BodySeatedB") ? "BodySeatedB" : "BodySeated", -2.35f, Up + 0.06f, -12.42f, 198, 1, false); Q("CampBed", -4.3f, Up + 0.05f, -12.6f, 100); Q("TinsScatter", -3.3f, Up + 0.08f, -13.6f, 40, 1, false); P("ChairGalaFallen", 3.9f, Up + 0.02f, -13.9f, 215, 1, false); P("Bottles", -3.4f, Up + 0.06f, -13.1f, 60, 0.8f, false);
            UpStain(4, 4.7f, Up, -12.6f, Vector3.down, 80, 0.4f, 0.4f, 0.9f); UpStain(5, 3.4f, Up, -13.1f, Vector3.down, 60, 0.7f, 1.7f, 0.9f); UpGore(15, 2.4f, Up, -13.2f, Vector3.down, 62, 1.3f, 1.3f, 0.4f);
            for (var i = -1; i <= 1; i += 2) { var a = OnOval(Yellow, BlueRx + Inner + 0.1f, BlueRz + Inner + 0.1f, 270 + i * 5); P("Icicles", a.x, Up + 2.86f, a.z, YawOf(OvalOut(BlueRx, BlueRz, 270 + i * 5)), 0.62f, false); }
        }
    }
}
