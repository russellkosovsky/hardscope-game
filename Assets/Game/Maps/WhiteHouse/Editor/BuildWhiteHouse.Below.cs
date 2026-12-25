using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Below the East Wing: a shelter of the cold war that did not hold, its generator hall where the guards made their last stand, the tunnel. Halfway the concrete breaks off and brick of 1814 begins: vaults, soot, coal that still glows. The further in, the older.
    /// In the tunnel 2.4 m stay free everywhere; what stands there stands at a wall.
    /// </summary>
    public static partial class BuildWhiteHouse
    {
        static partial void Below() => EastSide.Below();

        static partial class EastSide
        {
            static Material _wood, _stone, _dark, _rubber, _yellow, _water, _ember, _tile, _tread, _olive;
            const float Top = DeepCeil - Deep; // height of every room down here: 3.2

            public static void Below()
            {
                Load(); _wood = Tint("Charred", "OldBoards", new Color(0.17f, 0.145f, 0.13f), SurfaceType.Wood, 0.25f); _stone = Tint("OldStone", "WhiteStoneSoot", new Color(0.40f, 0.37f, 0.34f), SurfaceType.Concrete); _dark = Ready("Charcoal", SurfaceType.Dirt); _rubber = Ready("Rubber", SurfaceType.Dirt); _yellow = Ready("PaintYellow", SurfaceType.Metal); _water = PropBuilder.Load(Dir("Materials"), "M_H_BlackWater"); { var w = Ready("Water", SurfaceType.Concrete); _water.shader = w.shader; _water.CopyPropertiesFromMaterial(w); _water.SetColor("_BaseColor", new Color(0.012f, 0.015f, 0.017f, 0.80f)); _water.SetFloat("_Smoothness", 0.985f); UnityEditor.EditorUtility.SetDirty(_water); k.SetPhysics(_water, SurfaceType.Concrete); } _ember = Ready("GlowEmber", SurfaceType.Dirt); _olive = Ready("PaintOlive", SurfaceType.Metal);
                _tile = Tint("BunkerTile", "WhiteTile", new Color(0.60f, 0.63f, 0.56f), SurfaceType.Tile); _tread = Tint("BunkerTread", "TreadPlate", new Color(0.45f, 0.46f, 0.47f), SurfaceType.Metal);
                var borrow = k.Borrow; k.Borrow = borrow.Append("Outpost").ToArray(); BunkerStair(); Quarters(); GeneratorHall(); TunnelNew(); TunnelOld(); VaultRoom(); OathRoom(); k.Borrow = borrow; // Outpost: its sandbags
                k.Group("Below_Papers"); Read("bunker", "Bunker", 49.56f, Deep + 1.55f, -6.55f, E); Read("bunker"); Read("tunnel"); Read("vault");
            }

            // ================================================================ shapes
            /// <summary>A wall across a room with a round opening: underside curved from 'spring' at both ends to 'crown' in the middle, solid up to 'top'. Heights above Deep.</summary>
            static void Arch(string n, Vector3 a, Vector3 b, float half, float spring, float crown, float top, Material m, int steps = 14)
            {
                var s = new Shape(); a.y = b.y = Deep; var along = (b - a).normalized; var len = Vector3.Distance(a, b); var side = Vector3.Cross(Vector3.up, along) * half; var rise = crown - spring; var rad = (len * len / 4 + rise * rise) / (2 * rise); var run = 0f; var up = Vector3.up;
                float H(float x) { var d = x - len / 2; return crown - rad + Mathf.Sqrt(Mathf.Max(0, rad * rad - d * d)); } Vector3 Nn(float x) => (along * -(x - len / 2) - up * Mathf.Sqrt(Mathf.Max(0.0001f, rad * rad - (x - len / 2) * (x - len / 2)))).normalized; Vector2 U(float x, float y) => new(x + a.x + a.z, y);
                for (var i = 0; i < steps; i++)
                {
                    float x0 = len * i / steps, x1 = len * (i + 1) / steps, y0 = H(x0), y1 = H(x1); Vector3 p = a + along * x0, q = a + along * x1; var l = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
                    s.Quad(m, new[] { p - side + up * y0, q - side + up * y1, q + side + up * y1, p + side + up * y0 }, new[] { Nn(x0), Nn(x1), Nn(x1), Nn(x0) }, new[] { new Vector2(run, 0), new Vector2(run + l, 0), new Vector2(run + l, half * 2), new Vector2(run, half * 2) }); run += l;
                    foreach (var o in new[] { -1f, 1f }) { var nn = side.normalized * o; s.Quad(m, new[] { p + side * o + up * y0, q + side * o + up * y1, q + side * o + up * top, p + side * o + up * top }, new[] { nn, nn, nn, nn }, new[] { U(x0, y0), U(x1, y1), U(x1, top), U(x0, top) }); }
                }
                s.Emit(n, k.SurfaceOf(m));
            }
            /// <summary>A long shallow vault under the ceiling of a lane, seen from below only. alongX: from a0 to a1 along x between walls at z c0 and c1.</summary>
            static void VaultOver(string n, bool alongX, float a0, float a1, float c0, float c1, float spring, float crown, Material m)
            {
                var s = new Shape(); var w = c1 - c0; var rise = crown - spring; var rad = (w * w / 4 + rise * rise) / (2 * rise); const int steps = 12; var run = 0f; float H(float x) { var d = x - w / 2; return crown - rad + Mathf.Sqrt(rad * rad - d * d); }
                Vector3 P(float a, float c, float h) => alongX ? V(a, Deep + h, c) : V(c, Deep + h, a); Vector3 Nn(float x) { var d = x - w / 2; var y = Mathf.Sqrt(rad * rad - d * d); return (alongX ? V(0, -y, -d) : V(-d, -y, 0)).normalized; }
                for (var i = 0; i < steps; i++) { float x0 = w * i / steps, x1 = w * (i + 1) / steps, h0 = H(x0), h1 = H(x1); var l = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (h1 - h0) * (h1 - h0)); s.Quad(m, new[] { P(a0, c0 + x0, h0), P(a1, c0 + x0, h0), P(a1, c0 + x1, h1), P(a0, c0 + x1, h1) }, new[] { Nn(x0), Nn(x0), Nn(x1), Nn(x1) }, new[] { new Vector2(a0, run), new Vector2(a1, run), new Vector2(a1, run + l), new Vector2(a0, run + l) }); run += l; }
                s.Emit(n, k.SurfaceOf(m));
            }
            /// <summary>Stones around an opening, or a blind arch on a wall: jambs and a round head, a little proud. at = middle at the floor on the wall, n = out of the wall.</summary>
            static void Stones(Vector3 at, Vector3 n, float w, float h, float rise, float proud = 0.05f)
            {
                var right = Vector3.Cross(Vector3.up, n); var q = Quaternion.LookRotation(n); const float t = 0.24f; var r = new System.Random((int)(at.x * 31 + at.z * 17)); foreach (var s in new[] { -1, 1 }) for (var y = 0f; y < h - 0.05f;) { var c = Mathf.Min(Rnd(r, 0.28f, 0.42f), h - y); var wide = t + (r.Next(2) == 0 ? 0.09f : 0); Part(_stone, at + right * (s * (w / 2 + wide / 2)) + Vector3.up * (y + c / 2) + n * (proud / 2 - 0.02f), V(wide, c - 0.012f, proud + 0.04f), q); y += c; }
                var rad = (w * w / 4 + rise * rise) / (2 * rise); var open = Mathf.Asin(Mathf.Min(1, w / 2 / rad)) * Mathf.Rad2Deg; var cnt = Mathf.Max(5, Mathf.RoundToInt(open * 2 * Mathf.Deg2Rad * rad / 0.26f) | 1); for (var i = 0; i < cnt; i++) { var d = Mathf.Lerp(-open, open, (i + 0.5f) / cnt); var turn = Quaternion.AngleAxis(-d, n); var key = i == cnt / 2; Part(_stone, at + Vector3.up * (h + rise - rad) + turn * Vector3.up * (rad + 0.14f) + n * (proud / 2 - 0.02f + (key ? 0.02f : 0)), V(open * 2 * Mathf.Deg2Rad * rad / cnt - 0.004f, key ? 0.36f : 0.28f, proud + 0.04f), turn * q); }
            }
            /// <summary>A puddle: flat, ragged, 5 mm above the floor.</summary>
            static void Puddle(float x, float z, float rx, float rz, int seed)
            {
                var r = new System.Random(seed); var s = new Shape(); const int n = 26; var at = V(x, Deep + 0.005f, z); var rad = new float[n]; for (var i = 0; i < n; i++) rad[i] = 1 + 0.16f * Mathf.Sin(i * 0.72f + seed) + 0.10f * Mathf.Sin(i * 1.45f + seed * 2) + Rnd(r, -0.05f, 0.05f); Vector3 P(int i) { i %= n; var a = i * Mathf.PI * 2 / n; return at + V(Mathf.Cos(a) * rx * rad[i], 0, Mathf.Sin(a) * rz * rad[i]); }
                for (var i = 0; i < n; i++) s.Tri(_water, at, P(i), P(i + 1), Vector3.up); var g = s.Emit("Puddle", null, 0); if (g) foreach (var m in g.GetComponentsInChildren<MeshRenderer>()) m.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            /// <summary>A heap of ash and coal in which something still glows. Flush afterwards.</summary>
            static void Embers(float x, float z, float size, int seed)
            {
                var r = new System.Random(seed); Lathe("Ember_Heap", V(x, Deep - 0.01f, z), mDirt, null, 14, (size, 0), (size * 0.72f, 0.07f * size), (size * 0.36f, 0.22f * size), (0.001f, 0.27f * size)); for (var i = 0; i < 26; i++) { var d = Mathf.Sqrt((float)r.NextDouble()) * size * 0.85f; var a = Rnd(r, 0, 6.28f); var h = 0.25f * size * (1 - d / size); var s = Rnd(r, 0.04f, 0.13f); Part(i % 3 == 0 && d < size * 0.6f ? _ember : _dark, V(x + Mathf.Cos(a) * d, Deep + h, z + Mathf.Sin(a) * d), V(s * Rnd(r, 1, 2.4f), s * 0.7f, s), Quaternion.Euler(Rnd(r, -30, 30), Rnd(r, 0, 360), Rnd(r, -30, 30))); }
                for (var i = 0; i < 3; i++) Part(_wood, V(x + Rnd(r, -0.2f, 0.2f), Deep + 0.2f * size, z + Rnd(r, -0.2f, 0.2f)), V(0.07f, 0.07f, size * Rnd(r, 0.9f, 1.5f)), Quaternion.Euler(Rnd(r, -16, 16), Rnd(r, 0, 360), Rnd(r, 0, 90)));
            }
            static void Cask(float x, float z, float yaw, bool solid = true)
            {
                if (k.HasProp("OakBarrel")) { k.Prop("OakBarrel", V(x, Deep, z), yaw, 1, solid); return; }
                Lathe("Barrel", V(x, Deep, z), _wood, solid ? SurfaceType.Wood : null, 16, (0, 0), (0.25f, 0), (0.30f, 0.22f), (0.315f, 0.45f), (0.30f, 0.68f), (0.25f, 0.9f), (0.24f, 0.87f), (0, 0.87f)); foreach (var (r, y) in new[] { (0.272f, 0.08f), (0.307f, 0.26f), (0.307f, 0.62f), (0.272f, 0.80f) }) Lathe("Hoop", V(x, Deep, z), mIron, null, 16, (r, y - 0.02f), (r + 0.006f, y), (r, y + 0.02f));
            }
            static void CaskLying(float x, float z, float yaw) { if (!Tip("OakBarrel", x, Deep, z, 90, yaw, 0, 1, true)) Cask(x, z, yaw); }
            /// <summary>Chain from a ring in the wall, down and a little out.</summary>
            static void Chain(Vector3 ring, Vector3 end, float yaw)
            {
                if (k.HasProp("ChainShackle")) { k.Prop("ChainShackle", V(ring.x, (ring.y + end.y) / 2, ring.z), yaw, 1, false); return; }
                var n = Mathf.RoundToInt(Vector3.Distance(ring, end) / 0.052f); var runs = new List<Vector3[]>(); for (var i = 0; i < n; i++) { var c = Vector3.Lerp(ring, end, (i + 0.5f) / n); var q = Quaternion.LookRotation(end - ring) * Quaternion.Euler(0, 0, i % 2 * 90 + 20); Vector3 K(float a, float b) => c + q * V(a, 0, b); runs.Add(new[] { K(-0.016f, -0.03f), K(0.016f, -0.03f), K(0.016f, 0.03f), K(-0.016f, 0.03f), K(-0.016f, -0.03f) }); }
                k.Pipes("Chain", 0.0065f, mIron, false, 5, runs.ToArray()); Part(mIron, ring, V(0.13f, 0.13f, 0.03f), Quaternion.Euler(0, yaw, 0));
            }
            static void Rib(string n, float x0, float x1, float z0, float z1, float y0, float y1, Material m) => Block(n, x0, x1, Deep + y0, Deep + y1, z0, z1, m, 0.02f);

            // ================================================================ shelter
            /// <summary>Shaft x 54.55..57.8: down from the East Wing. What one sees first, straight ahead, says where to go.</summary>
            static void BunkerStair()
            {
                k.Group("Bunker_Stair_Dress"); L("SignPower", 57.795f, Low + 1.72f, 9f, 270); L("SignShelter", 57.795f, Low + 2.0f, 9f, 270); L("AlarmLampRed", 57.79f, Low + 2.4f, 9f, 270); Tip("FireExtinguisher", 57.4f, Low, 9.4f, 90, 220, 0); L("SuitcaseOpen", 55.2f, Low, 9.45f, 20); L("ClothesPile", 57.3f, Low, 8.7f, 80, 0.8f);
                k.Pipes("Stair_Rail", 0.021f, _yellow, false, 8, new[] { V(54.66f, Deep + 0.95f, 0.75f), V(54.66f, Low + 0.92f, 8.1f) }, new[] { V(57.70f, Deep + 0.95f, 0.75f), V(57.70f, Low + 0.92f, 8.2f), V(57.70f, Low + 0.92f, 9.3f) }); k.Pipes("Stair_Pipes", 0.055f, mSteel, false, 10, new[] { V(57.68f, Low + 2.0f, 9.75f), V(57.68f, Low + 2.0f, 7.6f), V(57.68f, Deep + 2.75f, 0.5f), V(57.68f, Deep + 2.75f, -2.3f) });
                Mark(Blot.Smear, 54.555f, -2.4f, 5.6f, We, 20, 0.24f, 0.31f); Mark(Hurt.Slide, 54.555f, -3.3f, 3.9f, We, 9, 0.35f, 0.55f); Mark(Hurt.WaterA, 57.8f, -1.2f, 4.6f, Ea, 0, 2.6f, 3.0f); Mark(Blot.Pool, 56.6f, Deep, -0.1f, Dn, 0, 1.4f, 1.3f); Mark(Hurt.BloodBoots, 56.1f, Low, 9, Dn, 270, 1, 1.2f);
            }
            /// <summary>West room, x 40.2..49.25, z -7.8..5.8: where people were to sleep out the end of the world. Free: lever (40.2, 2), crate (45.2, 5.4), hatch at x 44.6 in the south.</summary>
            static void Quarters()
            {
                k.Group("Quarters_Dress"); foreach (var z in new[] { 1.05f, -2.05f, -6.3f }) Rib("Quarters_Beam", 40.18f, 49.27f, z - 0.16f, z + 0.16f, 2.94f, Top + 0.01f, mTunnel); Duct();
                P("BunkSteel", 44.15f, Deep, -1.65f, 90); P("BunkSteel", 45.1f, Deep, -1.55f, 268); P("BunkSteel", 48.76f, Deep, -2.15f, 90); P("BunkSteel", 47.75f, Deep, 0.1f, 76); P("BunkSteel", 47.95f, Deep, -7.33f, 0);
                P("RefectoryTable", 44.4f, Deep, 2.7f, 8, 0.85f); const float t = Deep + 0.815f; Tip("Telephone", 45.2f, t, 2.65f, 0, 190, 80); L("PlateStacks", 44.0f, t, 2.9f, 100, 0.7f); D("CandleHeap", 44.45f, t, 2.55f, 0, 0.7f); L("PapersB", 44.4f, t + 0.004f, 2.7f, 30, 0.35f); P("WoodChair", 43.9f, Deep, 3.6f, 170, 0.8f, false); Tip("WoodChair", 45.9f, Deep, 3.75f, 80, 220, 0, 0.8f); Tip("WoodChair", 43.1f, Deep, 1.5f, 0, 40, 92, 0.8f); L("TinsScatter", 45.4f, Deep, 1.7f, 40);
                P("SteelShelves", 40.48f, Deep, -1.45f, 90); P("SteelShelves", 40.48f, Deep, -0.3f, 86); var r = new System.Random(5); foreach (var z in new[] { -1.75f, -1.2f }) foreach (var y in new[] { 0.12f, 0.74f, 1.36f }) if (r.Next(4) > 0) L(r.Next(2) == 0 ? "CardboardBox" : "CartonOld", 40.5f, Deep + y, z, 90 + Rnd(r, -20, 20), 0.86f); for (var i = 0; i < 4; i++) Tip(i % 2 == 0 ? "CardboardBox" : "CartonOld", 42.2f + i * 0.35f, Deep, -0.6f + (i * 37 % 10) * 0.12f, i * 90, i * 50, 0, 0.86f);
                P("LockerRow", 47.75f, Deep, 5.38f, 180); P("BarrelBlue", 40.6f, Deep, -7.2f); Tip("BarrelBlue", 41.25f, Deep, -7.45f, 90, 84, 0, 1, true); Q("DoorLeafSteel", 42.2f, Deep, 5.76f, 180); L("PipesTorn", 42.8f, DeepCeil, -4.9f, 20, 0.9f); L("HazmatRail", 40.2f, Deep, 4.35f, 90);
                L("SignTunnel", 40.205f, Deep + 1.85f, -2.45f, 90); L("SignBunks", 49.245f, Deep + 1.95f, 1.35f, 270); L("SignGeneratorRoom", 49.245f, Deep + 1.95f, -6.35f, 270); L("SignDecontamination", 49.245f, Deep + 2.72f, 3f, 270);
                // The dead were laid in a row until there was nobody left to do it. The way to the tunnel was held from behind sandbags
                D("SheetBody", 46.65f, Deep, -2.4f, 4); L("BodySheetA", 47.35f, Deep, -4.05f, 176); L("BodySheetB", 46.9f, Deep, -5.0f, 184); L("BodyBag", 46.6f, Deep, -5.75f, 178); Bags("Bags_Wall2", 43.35f, -2.35f, 268, 2.25f); L("Bags_Pile", 43.2f, Deep, -5.3f, 80, 0.8f); L("BodyGuard", 42.0f, Deep, -4.6f, 120); L("GuardSpill", 43.0f, Deep, -3.0f, 30); L("Mattress", 43.3f, Deep + 0.01f, -4.6f, 64); L("BodySeated", 49.22f, Deep, -6.25f, 270); L("StretcherBlood", 42.6f, Deep, 4.1f, 4); L("MedicalWaste", 42.7f, Deep, 4.6f);
                L("PapersA", 42.4f, Deep + 0.012f, 3.0f, 15, 0.8f); L("Bucket", 41.0f, Deep, 1.05f); L("TeddyBear", 44.6f, Deep, -0.35f, 200); L("ShoesPile", 48.4f, Deep, 1.4f, 30); L("ClothesPile", 46.2f, Deep, 0.0f, 60); L("SuitcaseOpen", 43.2f, Deep, 0.1f, 100); L("SuitcaseShut", 46.4f, Deep, 5.2f, 20);
                Trail(42.6f, -3.6f, 40.9f, -4.1f, Deep, 41); Trail(46.0f, 2.6f, 48.8f, 3.1f, Deep, 44); Mark(Hurt.Hands, 40.205f, Deep + 1.2f, -5.55f, We, 12, 0.8f, 0.8f); Mark(Hurt.ShotsA, 40.205f, Deep + 1.5f, -6.4f, We, 0, 1.8f, 1.8f); Mark(Hurt.ShotsB, 40.205f, Deep + 1.7f, 0.4f, We, 3, 2, 2); Mark(Hurt.Claws, 49.245f, Deep + 1.3f, -6.9f, Ea, 0, 1.1f, 1.1f); Mark(Hurt.Claws, 42.2f, Deep + 1.35f, 5.62f, No, 0, 0.9f, 1.1f); Mark(Hurt.Hands, 42.25f, Deep + 0.75f, 5.62f, No, 180, 0.7f, 0.7f); Mark(Word.DoNotOpen, 42.2f, Deep + 2.0f, 5.62f, No, 0, 0.95f); foreach (var (x, y) in new[] { (41.25f, 1.75f), (41.2f, 1.4f), (43.05f, 1.6f) }) Part(_paper, V(x, Deep + y, 5.795f), V(0.21f, 0.29f, 0.004f), Quaternion.Euler(0, 0, x * 40 % 9 - 4)); Flush("Quarantine_Rules", false, 0); Mark(Blot.Spray, 49.245f, Deep + 1.5f, 0.2f, Ea, 0, 1.4f, 1.4f);
                Mark(Word.TallyB, 49.245f, Deep + 1.95f, -2.9f, Ea, 0, 1.2f); Mark(Word.TallyD, 49.245f, Deep + 2.1f, -1.7f, Ea, 2, 1.1f);
                L("PipeManifold", 45, Deep, -13.97f); Puddle(43.9f, -6.6f, 1.2f, 0.7f, 4); D("LampSwing", 42.3f, DeepCeil, 1.9f, 30); D("Drip", 43.9f, Deep, -6.4f, 0, 1, Top); D("Flies", 47.1f, Deep, -4.8f); Dirt("Quarters_Dirt", 40.3f, 49.2f, -7.7f, 5.7f, Deep, 300, 26, 0, 81, mConcrete); Cases(42.9f, Deep, -3.6f, 0.9f, 46, 6);
            }
            static void Duct()
            {
                Part(mSteel, 40.2f, 45.6f, Deep + 2.62f, Deep + 2.93f, -7.78f, -7.32f); Part(mSteel, V(47.3f, Deep + 2.42f, -7.5f), V(3.6f, 0.31f, 0.46f), Quaternion.Euler(0, 4, 9)); for (var x = 41.4f; x < 45.5f; x += 1.4f) Part(mSteel, x - 0.025f, x + 0.025f, Deep + 2.59f, Deep + 2.96f, -7.79f, -7.29f); Flush("Quarters_Duct", false, 0.008f);
                k.Pipes("Quarters_Pipes", 0.05f, _olive, false, 10, new[] { V(40.32f, Deep + 3.02f, 5.7f), V(40.32f, Deep + 3.02f, -7.2f) }, new[] { V(40.48f, Deep + 3.05f, 5.7f), V(40.48f, Deep + 3.05f, 0.4f), V(49.2f, Deep + 3.05f, 0.4f) });
            }

            /// <summary>
            /// East room, x 49.55..57.8: the generator on its plinth in the middle, its switchgear in the south, the way through the showers in the north. A yellow line leads from the foot of the stairs to the breaker (51.2, -7.63).
            /// The guards fell back to this machine: sandbags, cases, their armoury behind bars at the wall gun (49.55, 0).
            /// </summary>
            static void GeneratorHall()
            {
                k.Group("Generator_Hall"); foreach (var z in new[] { -2.05f, -6.3f }) Rib("Hall_Beam", 49.53f, 57.82f, z - 0.16f, z + 0.16f, 2.94f, Top + 0.01f, mTunnel); const float gx = 53.55f, gz = -3.15f;
                Block("Generator_Plinth", gx - 2.0f, gx + 2.0f, Deep, Deep + 0.13f, gz - 0.78f, gz + 0.78f, mConcrete, 0.02f); P("GeneratorBunker", gx, Deep + 0.13f, gz);
                for (var i = 0; i < 20; i++) foreach (var s in new[] { -1, 1 }) Part(i % 2 == 0 ? _yellow : _rubber, V(gx - 1.9f + i * 0.2f, Deep + 0.131f, gz + s * 0.73f), V(0.2f, 0.004f, 0.08f)); for (var i = 0; i < 7; i++) foreach (var s in new[] { -1, 1 }) Part(i % 2 == 0 ? _yellow : _rubber, V(gx + s * 1.95f, Deep + 0.131f, gz - 0.6f + i * 0.2f), V(0.08f, 0.004f, 0.2f)); Flush("Hazard", false, 0);
                // Exhaust into the ceiling, cables down the trench to the breaker, conduits up from it
                k.Pipes("Exhaust", 0.10f, mIron, false, 14, new[] { V(gx - 0.85f, Deep + 1.98f, gz - 0.05f), V(gx - 0.85f, Deep + 2.72f, gz - 0.05f), V(gx + 3.6f, Deep + 2.72f, gz - 0.05f), V(gx + 3.6f, Deep + 3.25f, gz - 0.05f) }); foreach (var x in new[] { 0.2f, 1.7f, 3.2f }) Part(mSteel, V(gx + x, Deep + 2.95f, gz - 0.05f), V(0.03f, 0.5f, 0.03f)); Part(_tread, 50.95f, 51.45f, Deep - 0.02f, Deep + 0.012f, -7.6f, gz - 0.2f); Part(_tread, 51.45f, 51.6f, Deep - 0.02f, Deep + 0.012f, gz - 0.7f, gz - 0.2f); Flush("Trench", false, 0.004f);
                k.Pipes("Power_Cables", 0.028f, _rubber, false, 8, Enumerable.Range(0, 3).Select(i => new[] { V(gx - 1.55f, Deep + 0.55f, gz - 0.2f + i * 0.12f), V(gx - 1.95f, Deep + 0.30f, gz - 0.25f + i * 0.1f), V(gx - 2.35f, Deep + 0.05f, gz - 0.45f - i * 0.08f) }).ToArray()); k.Pipes("Switch_Conduits", 0.035f, mSteel, false, 8, Enumerable.Range(0, 5).Select(i => new[] { V(50.8f + i * 0.2f, Deep + 1.9f, -7.72f), V(50.8f + i * 0.2f, Deep + 2.93f, -7.72f), V(50.8f + i * 0.2f, Deep + 2.93f, -6.2f) }).ToArray());
                Gear(50.08f, 0.82f, 1); Gear(52.35f, 0.88f, 2); Gear(53.25f, 0.88f, 3, true); Gear(54.15f, 0.88f, 4); L("SignPower", 51.2f, Deep + 2.22f, -7.68f); L("SignDanger", 53.7f, Deep + 2.32f, -7.795f);
                P("PipeManifold", 55.95f, Deep, -7.8f); P("Barrel", 57.4f, Deep, -7.3f); Tip("Barrel", 57.0f, Deep, -5.8f, 90, 12, 0, 1, true); L("Jerrycan", 56.8f, Deep, -7.05f, 30);
                void Line(float x0, float z0, float x1, float z1) => Part(_yellow, Mathf.Min(x0, x1) - 0.05f, Mathf.Max(x0, x1) + 0.05f, Deep - 0.01f, Deep + 0.003f, Mathf.Min(z0, z1) - 0.05f, Mathf.Max(z0, z1) + 0.05f); Line(56.2f, 0.4f, 56.2f, -5.2f); Line(56.2f, -5.2f, 51.2f, -5.2f); Line(51.2f, -5.2f, 51.2f, -6.1f); foreach (var s in new[] { -1, 1 }) Part(_yellow, V(51.2f + s * 0.16f, Deep - 0.003f, -5.98f), V(0.1f, 0.012f, 0.5f), Quaternion.Euler(0, s * 40, 0)); Flush("Way_To_The_Breaker", false, 0);
                // The last stand, facing the stairs
                Bags("Bags_Wall35", 53.2f, -0.5f, 3, 3.6f); L("Bags_Three", 55.15f, Deep, -6.6f, 20); L(k.HasProp("BodyGuardB") ? "BodyGuardB" : "BodyGuard", 53.9f, Deep, -4.5f, 12); L("BodySeated", 51.5f, Deep + 0.02f, gz + 0.35f, 270); L("GuardSpill", 52.2f, Deep, -4.6f, 160); L("VestGuard", 55.6f, Deep, -4.1f, 40); L("HelmetGuard", 54.7f, Deep, -1.2f, 200); L("ShieldGuard", 55.6f, Deep, -1.3f, 30); L("AmmoBox", 52.6f, Deep, -1.0f, 90); Cases(53.2f, Deep, -1.2f, 1.0f, 80, 7); Cases(51.6f, Deep, -5.9f, 0.8f, 34, 8);
                Cage(); // before the wall gun
                // Showers and suits
                P("DeconShower", 50.32f, Deep, 3f, 90); Part(_tile, 49.56f, 54.24f, Deep, Deep + 2.05f, 5.785f, 5.81f); Part(_tile, 54.235f, 54.26f, Deep, Deep + 2.05f, 0.62f, 5.8f); Part(_tile, 49.54f, 49.565f, Deep, Deep + 2.05f, 4.3f, 5.8f); Flush("Tiles", false, 0, 1); P("HazmatRail", 51.35f, Deep, 5.785f, 180); P("LockerRow", 53.8f, Deep, 2.55f, 270); L("SignDecontamination", 49.555f, Deep + 2.72f, 3, 90); Tip("MetalStool", 52.7f, Deep, 1.2f, 0, 0, 90); Part(mIron, 51.6f, 52.0f, Deep - 0.02f, Deep + 0.006f, 2.8f, 3.2f); Flush("Drain", false, 0.003f); Puddle(51.75f, 3f, 0.95f, 0.75f, 9); L("BodyBag", 52.6f, Deep, 5.2f, 176); L("MedicalWaste", 51.0f, Deep, 5.0f, 40);
                Crooked("DoorLeafSteel", 57.62f, Deep, -0.75f, 270, 4, -7); L("PapersB", 53.2f, Deep + 0.012f, -0.6f, 130, 0.7f); L("PipesTorn", 56.4f, DeepCeil, -1.0f, 80, 0.8f); Trail(52.2f, -5.9f, 53.9f, -5.0f, Deep, 46); Trail(55.6f, -0.3f, 56.3f, -3.6f, Deep, 47); Mark(Blot.Smear, 51.95f, Deep + 1.2f, -7.28f, So, 14, 0.24f, 0.31f); Mark(Hurt.Hands, 54.15f, Deep + 1.25f, -7.28f, So, -10, 0.7f, 0.7f); Mark(Hurt.Slide, 54.24f, Deep + 1.3f, 0.95f, Ea, -12, 0.35f, 0.55f); Mark(Blot.SootA, 56.95f, Deep + 3.19f, gz, Vector3.up, 0, 1.8f, 1.8f, 0.9f);
                Mark(Hurt.ShotsA, 57.8f, Deep + 1.6f, -5.6f, Ea, 0, 2.2f, 2.2f); Mark(Hurt.ShotsB, 57.8f, Deep + 1.5f, -1.2f, Ea, 4, 2, 2); Mark(Hurt.ShotGroup, 56.2f, Deep + 2.5f, 0.17f, No, 0, 1.2f, 1.2f); Mark(Hurt.WaterB, 50.5f, Deep + 1.7f, -7.8f, So, 0, 2, 2.8f); Mark(Hurt.Burn, 53.0f, Deep, -6.6f, Dn, 0, 2, 2);
                D("CableSparks", 53.4f, DeepCeil, -6.9f); D("Drip", 51.75f, Deep, 3f, 0, 1, Top); D("SmokeThin", 53.3f, Deep + 0.2f, -7.1f, 0, 0.8f); Dirt("Hall_Dirt", 49.6f, 57.7f, -7.2f, 0.4f, Deep, 280, 14, 0, 82, mConcrete); Dirt("Shower_Dirt", 49.6f, 54.2f, 0.6f, 5.7f, Deep, 90, 6, 0, 83, _tile);
            }
            /// <summary>The guards' armoury: a bay of bars around the wall gun, its door torn open. The space towards the showers is filled with crates.</summary>
            static void Cage()
            {
                foreach (var z in new[] { -0.98f, 0.98f }) { for (var i = 0; i <= 8; i++) Part(mIron, V(49.62f + i * 0.14f, Deep + 1.15f, z), V(0.022f, 2.3f, 0.022f)); foreach (var y in new[] { 0.1f, 1.2f, 2.28f }) Part(mIron, V(50.18f, Deep + y, z), V(1.18f, 0.04f, 0.035f)); }
                Part(mIron, V(50.77f, Deep + 2.3f, 0), V(0.05f, 0.05f, 2.0f)); var hinge = V(50.77f, Deep, -0.98f); var q = Quaternion.Euler(0, 78, 5); for (var i = 0; i <= 6; i++) Part(mIron, hinge + q * V(0, 1.1f, 0.04f + i * 0.14f), V(0.022f, 2.1f, 0.022f), q); foreach (var y in new[] { 0.08f, 1.1f, 2.12f }) Part(mIron, hinge + q * V(0, y, 0.46f), V(0.035f, 0.04f, 0.9f), q); Flush("Armoury_Bars", true, 0.004f);
                P("WoodCrateLong", 50.22f, Deep, 1.3f); P("WoodCrateLong", 50.2f, Deep, 1.78f, 3); P("WoodCrateLong", 50.25f, Deep + 0.46f, 1.5f, -8);
            }
            /// <summary>A wall of sandbags, breast high: the model of the Outpost, which has no collision of its own.</summary>
            static void Bags(string name, float x, float z, float yaw, float wide) { L(name, x, Deep, z, yaw); var c = k.Adopt(new GameObject("Bags_Solid")).AddComponent<BoxCollider>(); c.transform.SetPositionAndRotation(V(x, Deep + 0.53f, z), Quaternion.Euler(0, yaw, 0)); c.size = V(wide, 1.06f, 0.62f); c.sharedMaterial = CalibrationScene.Phys("S_Dirt"); }
            /// <summary>The scale of a dial with its red end, and its hand, which lies at the left as long as there is no current. In the burnt cabinet it hangs anyhow; the others are moved by ZmGenerator, so they stay things of their own below the breaker.</summary>
            static void Dial(Vector3 foot, Material black, Material red, bool burnt, float anyhow)
            {
                for (var i = 0; i <= 6; i++) { var a = Quaternion.Euler(0, 0, -50 + i * 16.7f); Part(i > 4 ? red : black, foot + a * V(0, 0.084f, 0), V(i > 4 ? 0.008f : 0.004f, i % 3 == 0 ? 0.016f : 0.010f, 0.002f), a); }
                if (burnt) { Part(black, foot + Quaternion.Euler(0, 0, anyhow) * V(0, 0.036f, 0), V(0.006f, 0.08f, 0.004f), Quaternion.Euler(0, 0, anyhow)); return; }
                var hand = new GameObject("Needle").transform; hand.SetParent(_breaker, false); hand.SetPositionAndRotation(foot, Quaternion.Euler(0, 0, -50)); var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = "Hand"; g.transform.SetParent(hand, false); g.transform.localPosition = V(0, 0.038f, 0.002f); g.transform.localScale = V(0.0065f, 0.088f, 0.003f); var m = g.GetComponent<MeshRenderer>(); m.sharedMaterial = black; m.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; m.receiveGI = ReceiveGI.LightProbes; UnityEditor.GameObjectUtility.SetStaticEditorFlags(g, 0);
            }
            /// <summary>A cabinet of the switchgear: steel, two doors, louvres, dials, lamps. open = its door stands open, burnt out.</summary>
            static void Gear(float x, float w, int seed, bool open = false)
            {
                var r = new System.Random(seed); const float z = -7.8f, d = 0.5f, h = 2.02f, f = z + d; k.Box("Switchgear", V(x, Deep + h / 2, z + d / 2), V(w, h, d), _olive, 0.015f); foreach (var s in new[] { -1, 1 })
                {
                    if (open && s > 0) { Part(_dark, V(x + w / 4, Deep + 0.72f, f + 0.004f), V(w / 2 - 0.05f, 1.25f, 0.012f)); Part(_olive, V(x + w / 2 - 0.02f, Deep + 0.70f, f + 0.18f), V(w / 2 - 0.05f, 1.25f, 0.02f), Quaternion.Euler(0, -74, 4)); for (var i = 0; i < 6; i++) Part(i % 2 == 0 ? _rubber : mBrass, V(x + w / 4 + Rnd(r, -0.12f, 0.12f), Deep + 0.3f + i * 0.15f, f + 0.02f), V(0.02f, 0.16f, 0.02f), Quaternion.Euler(0, 0, Rnd(r, -50, 50))); continue; }
                    Part(_olive, V(x + s * w / 4, Deep + 0.72f, f + 0.008f), V(w / 2 - 0.05f, 1.25f, 0.02f)); Part(mIron, V(x + s * 0.045f, Deep + 0.85f, f + 0.03f), V(0.02f, 0.14f, 0.03f)); for (var i = 0; i < 6; i++) Part(mIron, V(x + s * w / 4, Deep + 0.24f + i * 0.045f, f + 0.019f), V(w / 2 - 0.16f, 0.014f, 0.008f));
                }
                var black = Ready("PlasticBlack", SurfaceType.Metal); var enamel = Ready("Enamel", SurfaceType.Metal); var red = Ready("BulbRedOff", SurfaceType.Glass); Part(black, V(x, Deep + 1.66f, f + 0.006f), V(w - 0.1f, 0.5f, 0.02f)); for (var i = 0; i < 3; i++) { var gx = x + (i - 1) * w * 0.28f; Part(mSteel, V(gx, Deep + 1.76f, f + 0.022f), V(0.17f, 0.17f, 0.02f)); Part(enamel, V(gx, Deep + 1.76f, f + 0.034f), V(0.14f, 0.13f, 0.006f)); Dial(V(gx, Deep + 1.708f, f + 0.038f), black, red, open, Rnd(r, -50, 50)); Part(i == 0 ? _ember : red, V(gx - 0.04f, Deep + 1.56f, f + 0.025f), V(0.03f, 0.03f, 0.02f)); Part(mSteel, V(gx + 0.05f, Deep + 1.55f, f + 0.03f), V(0.022f, 0.07f, 0.03f), Quaternion.Euler(r.Next(2) * 50 - 25, 0, 0)); }
                Flush("Gear" + seed, false, 0.003f); if (open) Mark(Blot.SootA, x + w / 4, Deep + 1.7f, f + 0.02f, So, 0, 0.9f, 1.5f);
            }

            // ================================================================ tunnel
            static void Rails(params Vector3[][] runs) { foreach (var run in runs) for (var i = 0; i + 1 < run.Length; i++) { var a = run[i]; var b = run[i + 1]; var q = Quaternion.LookRotation(b - a); foreach (var s in new[] { -1, 1 }) Part(mIron, (a + b) / 2 + q * V(s * 0.3f, 0.012f, 0), V(0.045f, 0.045f, Vector3.Distance(a, b) + 0.02f), q); } Flush("Rails", false, 0.006f); }
            static Vector3[] Bend(float cx, float cz, float a0, float a1) => Enumerable.Range(0, 9).Select(i => { var a = Mathf.Lerp(a0, a1, i / 8f) * Mathf.Deg2Rad; return V(cx + 1.5f * Mathf.Cos(a), Deep, cz + 1.5f * Mathf.Sin(a)); }).ToArray();
            /// <summary>Pipes, main and cables along a lane from x0 to x1, up into the ceiling at the end where the old part begins.</summary>
            static void Lines(float x0, float x1, float z, float turn)
            {
                k.Pipes("Tunnel_Pipes", 0.075f, _olive, false, 12, new[] { V(x0, Deep + 2.86f, z + 1.42f), V(x1, Deep + 2.86f, z + 1.42f), V(x1, Deep + 3.25f, z + 1.42f) }); k.Pipes("Tunnel_Pipe_Red", 0.045f, Ready("EnamelRed", SurfaceType.Metal), false, 10, new[] { V(x0, Deep + 2.86f, z + 1.26f), V(x1 + turn, Deep + 2.86f, z + 1.26f), V(x1 + turn, Deep + 3.25f, z + 1.26f) }); k.Pipes("Tunnel_Main", 0.15f, mSteel, false, 14, new[] { V(x0, Deep + 2.62f, z + 1.32f), V(x1 - turn, Deep + 2.62f, z + 1.32f), V(x1 - turn, Deep + 3.3f, z + 1.32f) });
                var r = new System.Random((int)x0 + 900); var cable = new List<Vector3[]>(); var n = Mathf.RoundToInt(Mathf.Abs(x1 - x0) / 0.75f); for (var c = 0; c < 6; c++) cable.Add(Enumerable.Range(0, n + 1).Select(i => V(Mathf.Lerp(x0, x1, i / (float)n), Deep + 2.25f - c * 0.05f - (i % 4) switch { 0 => 0, 2 => 0.07f, _ => 0.05f } - Rnd(r, 0, 0.01f), z - 1.45f + c % 3 * 0.02f)).ToArray()); k.Pipes("Tunnel_Cables", 0.013f, _rubber, false, 6, cable.ToArray());
                for (var i = 1; i < Mathf.Abs(x1 - x0) / 2.9f; i++) { var x = x0 + Mathf.Sign(x1 - x0) * i * 2.9f; k.Pipes("Tunnel_Flange", 0.175f, mIron, false, 14, new[] { V(x - 0.03f, Deep + 2.62f, z + 1.32f), V(x + 0.03f, Deep + 2.62f, z + 1.32f) }); Part(mIron, V(x, Deep + 2.98f, z + 1.16f), V(0.03f, 0.46f, 0.012f)); } for (var i = 0; i <= n; i += 4) Part(mSteel, V(Mathf.Lerp(x0, x1, i / (float)n), Deep + 2.12f, z - 1.43f), V(0.05f, 0.34f, 0.14f)); Flush("Pipe_Clamps", false, 0.006f);
            }
            /// <summary>Concrete of 1950 on both sides: frames, pipes under the ceiling, rails of a small wagon, water that has found its way.</summary>
            static void TunnelNew()
            {
                k.Group("Tunnel_New"); void Frame(float x, float z) { Rib("Tunnel_Frame", x - 0.15f, x + 0.15f, z - 1.5f, z - 1.38f, 0, Top, mTunnel); Rib("Tunnel_Frame", x - 0.15f, x + 0.15f, z + 1.38f, z + 1.5f, 0, Top, mTunnel); Rib("Tunnel_Frame", x - 0.15f, x + 0.15f, z - 1.4f, z + 1.4f, 3.0f, Top + 0.01f, mTunnel); }
                foreach (var x in new[] { 39.0f, 36.4f, 31.2f, 25.5f, 19.4f, 15.72f }) Frame(x, -4); foreach (var x in new[] { -15.75f, -21.3f, -25.4f, -33.9f, -39.6f, -46.2f }) Frame(x, -6); Lines(39.8f, 16.1f, -4, 0.35f); Lines(-47.8f, -16.1f, -6, -0.35f);
                Rails(new[] { V(39.6f, Deep, -4), V(15.5f, Deep, -4) }, Bend(15.5f, -2.5f, 270, 180), new[] { V(14, Deep, -2.5f), V(14, Deep, 3.5f) }, Bend(12.5f, 3.5f, 0, 90), new[] { V(12.5f, Deep, 5), V(10.1f, Deep, 5) }, new[] { V(-47.6f, Deep, -6), V(-17.2f, Deep, -6) });
                foreach (var z in new[] { -6.3f, -5.7f }) Part(_wood, V(-17.0f, Deep + 0.25f, z), V(0.2f, 0.5f, 0.16f)); Part(_yellow, V(-17.0f, Deep + 0.46f, -6), V(0.16f, 0.16f, 1.0f)); Flush("Buffer", false, 0.01f);
                // Along the south wall, all of it under 60 cm deep: stores, and what the last ones dropped
                P("WoodCrateLong", 29.9f, Deep, -5.2f, 1); Tip("WoodCrateLong", 28.4f, Deep, -5.05f, 0, 8, 90); P("BarrelBlue", 36.9f, Deep, -5.15f); L("HandTruck", 33.0f, Deep, -5.15f); L("CementBag", 17.6f, Deep, -5.15f, 90); L("FireExtinguisher", 34.9f, Deep, -2.7f, 180); L("RubbleM", 23.0f + 1.4f, Deep, -5.2f, 0, 0.45f); L("RubbleS", 19.0f, Deep, -2.8f, 20); L("SuitcaseOpen", 31.9f, Deep, -5.1f, 170); L("ClothesPile", 32.3f, Deep, -4.6f, 20, 0.8f); L("BodyGuestMan", 18.0f, Deep, -5.0f, 4); L(k.HasProp("BodySeatedC") ? "BodySeatedC" : "BodySeated", 30.2f, Deep, -2.52f, 180);
                P("WoodCrateLong", -29.2f, Deep, -7.2f); L("HazmatRail", -38f, Deep, -7.49f); L("PipeManifold", -32f, Deep, -2.52f, 180, 0.9f); L("StretcherBlood", -27.0f, Deep, -7.0f, 4); L("BodyBag", -36.4f, Deep, -7.05f, 2); L("BodyBag", -34.6f - 0.6f, Deep, -4.95f, 178); L(k.HasProp("BodyGuardB") ? "BodyGuardB" : "BodyGuard", -44.0f, Deep, -7.0f, 176); L("GuardSpill", -43.2f, Deep, -6.4f); L("RubbleM", -18.6f, Deep, -7.0f, 0, 0.5f); L("RubbleS", -41.0f, Deep, -4.8f); Q("UtilityBox", 26.45f, Deep, -0.88f, 180, 0.9f);
                L("AlarmLampRed", 27, Deep + 2.62f, -2.52f, 180); L("AlarmLampRed", -32, Deep + 2.62f, -4.52f, 180); L("SignNoEntry", 18.2f, Deep + 1.75f, -5.495f); L("SignSituation", -44.9f, Deep + 1.75f, -4.505f, 180); L("SignShelter", 37.9f, Deep + 1.75f, -2.505f, 180);
                foreach (var (x, z, a, b, s) in new[] { (33.4f, -4.0f, 3.9f, 1.25f, 1), (27.0f, -4.3f, 1.5f, 0.8f, 2), (18.2f, -3.9f, 2.3f, 1.1f, 3), (-23f, -5.9f, 3.3f, 1.2f, 5), (-36.8f, -6.1f, 5.2f, 1.25f, 6), (-44.2f, -5.8f, 1.6f, 0.9f, 7) }) Puddle(x, z, a, b, s); D("Drip", 33.6f, Deep, -3.7f, 0, 1, Top); D("Drip", -24, Deep, -5.7f, 0, 1, Top); D("Drip", -37.6f, Deep, -6.4f, 0, 1, Top); D("LampSwing", 30.0f, DeepCeil, -4, 90); D("LampDying", -40.8f, DeepCeil, -6); D("ShadowPane", -32.0f, Deep, -2.53f, 180, 0.9f);
                Air("env/steam", V(20.4f, Deep + 2.55f, -2.75f), V(0, -0.6f, -1), 0.55f, 18); Air("env/steam", V(-41.2f, Deep + 2.55f, -4.75f), V(0, -0.6f, -1), 0.55f, 18);
                Mark(Hurt.Hands, 29.4f, Deep + 1.2f, -2.5f, No, 6, 0.8f, 0.8f); /* she slid down the wall here, and one hand tried to hold on */ Mark(Hurt.TrailA, 30.17f, Deep + 0.86f, -2.5f, No, 4, 0.62f, 0.95f); Mark(Hurt.PoolB, 30.42f, Deep, -2.92f, Dn, 200, 0.8f, 0.7f); Mark(Hurt.Slide, 30.62f, Deep + 1.16f, -2.5f, No, 5, 0.35f, 0.55f); Trail(27, -2.2f, 23.8f, -3.4f, Deep, 48); Trail(-30.6f, -5.4f, -27.6f, -6.8f, Deep, 49); Trail(-42.6f, -6.0f, -45.8f, -5.8f, Deep, 50); Mark(Hurt.ShotsA, 37.0f, Deep + 1.5f, -5.5f, So, 0, 2, 2); Mark(Hurt.ShotsB, -42.6f, Deep + 1.5f, -7.5f, So, 0, 2, 2); Mark(Hurt.Claws, -29.6f, Deep + 1.4f, -4.5f, No, 0, 1.2f, 1.2f); foreach (var (x, z, d) in new[] { (33.4f, -2.5f, No), (21.6f, -5.5f, So), (17.4f, -2.5f, No), (-23, -4.5f, No), (-37.4f, -4.5f, No), (-30.4f, -7.5f, So) }) Mark(x > 0 ? Hurt.WaterA : Hurt.WaterB, x, Deep + 1.55f, z, d, 0, 2.2f, 2.9f);
                 Mark(Word.Arrow, 34.7f, Deep + 1.6f, -2.5f, No, 90, 0.8f); L("PapersA", -35, Deep + 0.012f, -6.0f, 40, 0.6f); Dirt("Tunnel_Dirt_E", 15.6f, 39.6f, -5.45f, -2.55f, Deep, 260, 12, 0, 84, mConcrete); Dirt("Tunnel_Dirt_W", -47.6f, -15.6f, -7.45f, -4.55f, Deep, 300, 14, 0, 85, mConcrete); Cases(-43.4f, Deep, -5.8f, 0.8f, 40, 9); Cases(37.6f, Deep, -3.4f, 0.7f, 30, 10);
            }
            /// <summary>The first house: where the concrete stops one sees its broken edge, then brick, vaults, soot. The nearer to the vault, the more ash.</summary>
            static void TunnelOld()
            {
                k.Group("Tunnel_Old"); var br = mOldBrick; const float sp = 2.62f, cr = 3.16f;
                // Ribs stand clear of the lamps; over the blast door the vault lifts, its two lamps hang there
                void RibX(float x) { Arch("Old_Rib", V(x, 0, 3.5f), V(x, 0, 6.5f), 0.19f, 2.42f, 3.02f, Top, br); foreach (var z in new[] { 3.5f, 6.38f }) Rib("Old_Pilaster", x - 0.24f, x + 0.24f, z, z + 0.12f, 0, 2.44f, br); }
                void RibZ(float z, float c) { Arch("Old_Rib", V(c - 1.5f, 0, z), V(c + 1.5f, 0, z), 0.19f, 2.42f, 3.02f, Top, br); foreach (var x in new[] { c - 1.5f, c + 1.38f }) Rib("Old_Pilaster", x, x + 0.12f, z - 0.24f, z + 0.24f, 0, 2.44f, br); }
                foreach (var x in new[] { 9.6f, 6.35f, 2.75f, -2.75f, -5.95f, -9.7f }) RibX(x); foreach (var z in new[] { -2.12f, 1.9f }) RibZ(z, 14); foreach (var z in new[] { 2.4f, -1.6f, -4.1f }) RibZ(z, -14);
                VaultOver("Old_Vault_E", true, 2.75f, 12.5f, 3.5f, 6.5f, sp, cr, br); VaultOver("Old_Vault_M", true, -2.75f, 2.75f, 3.5f, 6.5f, 2.9f, 3.17f, br); VaultOver("Old_Vault_W", true, -12.5f, -2.75f, 3.5f, 6.5f, sp, cr, br); VaultOver("Old_Vault_NE", false, -2.12f, 3.5f, 12.5f, 15.5f, sp, cr, br); VaultOver("Old_Vault_NW", false, -4.1f, 3.5f, -15.5f, -12.5f, sp, cr, br);
                Cart(12.98f, -0.72f, 3); D("CandleHeap", 12.85f, Deep, 0.55f, 0, 0.8f); L("BrickHeap", 12.95f, Deep, -5.0f, 40, 0.34f); BrokenEdge(V(12.5f, Deep, -2.42f), V(15.5f, Deep, -2.42f), 41); BrokenEdge(V(-15.5f, Deep, -4.44f), V(-12.5f, Deep, -4.44f), 42);
                L("BrickHeap", 9.4f, Deep - 0.02f, 6.15f, 10, 0.4f); L("BrickHeap", -15.05f, Deep, 6.0f, 80, 0.36f); L("DebrisHeap", 15.05f, Deep - 0.03f, 6.1f, 0, 0.2f); L("DebrisHeap", -12.9f, Deep - 0.03f, -7.1f, 20, 0.17f);
                Cask(7.3f, 8.1f, 0, false); Cask(8.0f, 8.15f, 40, false); L("Bucket", 8.75f, Deep, 7.9f); L("BodySheetA", 8.0f, Deep, 7.2f, 5); foreach (var x in new[] { -8f, 8f }) Stones(V(x, Deep, 6.5f), So, 2.2f, 2.26f, 0.14f);
                // Around the blast door: steel set into old stone, a threshold striped in yellow; whoever wanted in did not get in
                foreach (var s in new[] { -1, 1 }) { Rib("Blast_Post", s > 0 ? 1.32f : -1.62f, s > 0 ? 1.62f : -1.32f, 3.5f, 3.62f, 0, 2.5f, mSteel); for (var i = 0; i < 6; i++) Part(mIron, V(s * 1.47f, Deep + 0.2f + i * 0.42f, 3.63f), V(0.06f, 0.06f, 0.04f)); } for (var i = 0; i < 14; i++) Part(i % 2 == 0 ? _yellow : _rubber, V(-1.3f + i * 0.2f, Deep + 0.002f, 3.86f), V(0.2f, 0.006f, 0.12f)); Flush("Blast_Frame", false, 0.004f);
                Mark(Hurt.Hands, 2.1f, Deep + 1.2f, 3.5f, So, 0, 0.8f, 0.8f); Mark(Hurt.Slide, -4.1f, Deep + 1.2f, 3.5f, So, 11, 0.35f, 0.55f); Mark(Hurt.Claws, 1.95f, Deep + 1.75f, 3.5f, So, 0, 1, 1); Mark(Blot.Pool, -4.1f, Deep, 4.1f, Dn, 0, 1.5f, 1.4f); L(k.HasProp("BodySeatedB") ? "BodySeatedB" : "BodySeated", -4.1f, Deep, 3.52f);
                foreach (var (x, z, a) in new[] { (5.2f, 4.2f, 10f), (-4.4f, 5.6f, 80f), (11.2f, 5.6f, 0f), (-10.8f, 4.3f, 200f), (13.4f, 1.4f, 90f), (-14.6f, -0.6f, 90f) }) Mark(Blot.AshDrift, x, Deep, z, Dn, a, 3, 2.2f); foreach (var x in new[] { 10.9f, 4.3f, -4.6f, -11.4f }) Mark(Blot.SootB, x, Deep + 1.6f, 6.5f, No, 0, 1.8f, 3.0f, 0.9f); Mark(Hurt.Claws, 11.5f, Deep + 1.35f, 6.5f, No, 9, 0.8f, 0.8f, 0.8f); Mark(Hurt.Claws, -4.0f, Deep + 1.3f, 6.5f, No, 0, 1.3f, 1.3f);
                L("Lantern", 9.0f, Deep, 7.6f); Puddle(14.6f, -0.7f, 0.55f, 0.9f, 8); D("WallHands", -12.52f, Deep, 0.4f, 270); D("SmokeThin", -15.0f, Deep, 5.9f, 0, 0.7f); Dirt("Old_Dirt", -12.4f, 12.4f, 3.65f, 6.4f, Deep, 300, 0, 0, 86, _dark); Dirt("Old_Dirt_E", 12.6f, 15.4f, -2.4f, 3.4f, Deep, 120, 0, 0, 87, mTunnel);
            }
            /// <summary>The small wagon of the tunnel, off its rails in the first bend: somebody was moving the dead with it.</summary>
            static void Cart(float x, float z, float yaw)
            {
                var o = V(x, Deep, z); var q = Quaternion.Euler(0, yaw, 3); void B(Material m, float cx, float cy, float cz, float sx, float sy, float sz) => Part(m, o + q * V(cx, cy, cz), V(sx, sy, sz), q); B(_wood, 0, 0.42f, 0, 0.72f, 0.05f, 1.55f); foreach (var s in new[] { -1, 1 }) { B(mIron, s * 0.33f, 0.36f, 0, 0.06f, 0.09f, 1.6f); foreach (var e in new[] { -0.5f, 0.5f }) for (var i = 0; i < 4; i++) Part(mIron, o + q * V(s * 0.3f, 0.17f, e), V(0.05f, 0.33f, 0.14f), q * Quaternion.Euler(i * 45, 0, 0)); B(mIron, 0, 0.75f, s * 0.77f, 0.70f, 0.04f, 0.04f); foreach (var e in new[] { -0.33f, 0.33f }) B(mIron, e, 0.6f, s * 0.77f, 0.04f, 0.32f, 0.04f); }
                Flush("Tunnel_Cart", true, 0.008f); L("BodySheetA", x, Deep + 0.46f, z - 0.16f, yaw + 88, 0.92f); L("BodySheetB", x + 0.03f, Deep + 0.47f, z + 0.17f, yaw + 272, 0.92f); L("BodyBag", x, Deep + 0.68f, z, yaw + 92, 0.9f);
            }
            /// <summary>One broken piece: a block whose corners are all pushed out of place.</summary>
            static void Chunk(Shape s, Material m, System.Random r, Vector3 at, float size)
            {
                var q = Quaternion.Euler(Rnd(r, 0, 360), Rnd(r, 0, 360), Rnd(r, 0, 360)); var c = new Vector3[8]; for (var i = 0; i < 8; i++) c[i] = at + q * V(((i & 1) == 0 ? -1 : 1) * Rnd(r, 0.25f, 0.62f), ((i & 2) == 0 ? -1 : 1) * Rnd(r, 0.15f, 0.42f), ((i & 4) == 0 ? -1 : 1) * Rnd(r, 0.2f, 0.55f)) * size;
                foreach (var (i, j, l, o) in new[] { (0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3) }) foreach (var (u, v, w) in new[] { (i, j, l), (i, l, o) }) { var n = Vector3.Cross(c[v] - c[u], c[w] - c[u]).normalized; if (Vector3.Dot(n, (c[u] + c[v] + c[w]) / 3 - at) < 0) n = -n; s.Tri(m, c[u], c[v], c[w], n); }
            }
            /// <summary>The mouth of the old part, from a to b across the lane: teeth of concrete still in the wall, most of it on the floor, bent rusty iron.</summary>
            static void BrokenEdge(Vector3 a, Vector3 b, int seed)
            {
                var r = new System.Random(seed); var bars = new List<Vector3[]>(); var s = new Shape(); var rust = Tint("Rebar", "RustyIron", new Color(0.24f, 0.13f, 0.08f), SurfaceType.Metal, 0.15f); float Small() => 0.05f + 0.20f * Mathf.Pow((float)r.NextDouble(), 2.4f);
                for (var i = 0; i < 46; i++) { var y = Rnd(r, 0, 3.15f); foreach (var (p, d) in new[] { (a, 1f), (b, -1f) }) { var z = Small(); Chunk(s, i % 5 == 0 ? mTunnel : mOldBrick /* pale concrete on the dark brick looked like crumpled paper in the air */, r, p + V(-d * z * 0.18f, y, Rnd(r, -0.24f, 0.22f)), z); if (r.Next(9) == 0) bars.Add(new[] { p + V(-d * 0.02f, y, 0), p + V(d * 0.07f, y + 0.02f, 0.10f), p + V(d * Rnd(r, 0.08f, 0.16f), y - Rnd(r, 0.02f, 0.12f), 0.17f), p + V(d * Rnd(r, 0.04f, 0.18f), y - Rnd(r, 0.12f, 0.3f), 0.22f) }); } }
                for (var i = 0; i < 40; i++) { var z = Small(); var at = V(Mathf.Lerp(a.x, b.x, (float)r.NextDouble()), Deep + 3.2f + z * 0.1f, a.z + Rnd(r, -0.24f, 0.2f)); Chunk(s, i % 5 == 0 ? mTunnel : mOldBrick, r, at, z); if (r.Next(9) == 0) bars.Add(new[] { at, at + V(0.02f, -0.10f, 0.08f), at + V(Rnd(r, -0.08f, 0.08f), -0.2f, 0.14f), at + V(Rnd(r, -0.16f, 0.16f), -Rnd(r, 0.26f, 0.38f), Rnd(r, 0.1f, 0.24f)) }); }
                for (var i = 0; i < 90; i++) { var z = Small() * 1.25f; var side = Mathf.Pow((float)r.NextDouble(), 1.7f) * 0.95f; Chunk(s, i % 3 == 0 ? mTunnel : mOldBrick, r, V(r.Next(2) == 0 ? a.x + side : b.x - side, Deep + z * 0.16f, a.z + Rnd(r, -0.9f, 0.9f) * (1.1f - side)), z); }
                s.Emit("Broken_Edge", null, 0); k.Pipes("Broken_Iron", 0.008f, rust, false, 5, bars.ToArray());
            }

            // ================================================================ vault and the walled-in room
            /// <summary>x -7.8..7.8, z -9..3. Four piers carry round arches; the Forge (0, -3.4) stands under the middle one. In the south wall somebody closed a gate with other brick.</summary>
            static void VaultRoom()
            {
                k.Group("Vault_Dress"); var br = mOldBrick; const float w = 7.8f, sp = 2.12f;
                foreach (var z in new[] { -0.2f, -6f }) { Arch("Vault_Arch", V(-3.2f, 0, z), V(3.2f, 0, z), 0.32f, sp, 3.02f, Top, br, 18); foreach (var s in new[] { -1, 1 }) { Arch("Vault_Arch", V(s * 4, 0, z), V(s * (w - 0.18f), 0, z), 0.32f, sp, 2.86f, Top, br); Rib("Vault_Pilaster", s > 0 ? w - 0.2f : -w, s > 0 ? w : -w + 0.2f, z - 0.36f, z + 0.36f, 0, Top, br); } }
                foreach (var s in new[] { -1, 1 }) { var x = s * 3.6f; Arch("Vault_Arch", V(x, 0, -5.6f), V(x, 0, -0.6f), 0.32f, sp, 2.98f, Top, br, 16); Arch("Vault_Arch", V(x, 0, -8.82f), V(x, 0, -6.4f), 0.32f, sp, 2.78f, Top, br); Arch("Vault_Arch", V(x, 0, 0.2f), V(x, 0, 2.82f), 0.32f, sp, 2.80f, Top, br); Rib("Vault_Pilaster", x - 0.36f, x + 0.36f, -9, -8.8f, 0, Top, br); Rib("Vault_Pilaster", x - 0.36f, x + 0.36f, 2.8f, 3, 0, Top, br); foreach (var z in new[] { -0.2f, -6f }) { Part(_stone, V(x, Deep + 0.09f, z), V(1.0f, 0.2f, 1.0f)); Part(_stone, V(x, Deep + sp - 0.06f, z), V(0.96f, 0.13f, 0.96f)); } }
                Flush("Pier_Stones", false, 0.02f, 0.5f);
                // The gate that was closed: its stones still show, and what was chained in front of it
                Stones(V(0, Deep, -9f), No, 2.26f, 1.95f, 0.62f, 0.07f); Flush("Gate_Stones", false, 0.012f); foreach (var x in new[] { -1.72f, 1.8f, 2.2f, 2.75f }) Chain(V(x, Deep + 1.9f, -8.985f), V(x, Deep + 0.8f, -8.9f), 0); Flush("Chain_Rings", false, 0.004f);
                Mark(Hurt.Claws, 0.4f, Deep + 1.1f, -9f, So, 0, 1.2f, 1.2f); foreach (var x in new[] { -5.2f, 5.0f }) Mark(Blot.SootA, x, Deep + 1.6f, -9f, So, 0, 2.2f, 3.1f); Mark(Blot.SootB, 0, Deep + 2.75f, -9f, So, 0, 2.6f, 1.0f, 0.9f);
                foreach (var (x, z, a) in new[] { (7.4f, -7.0f, 0f), (-7.35f, -3.25f, 30f), (-7.35f, -4.0f, 60f), (-7.4f, -4.75f, 0f), (4.95f, -8.55f, 15f), (5.65f, -8.6f, 80f) }) Cask(x, z, a); CaskLying(6.75f, -7.5f, 70); CaskLying(-6.65f, -5.2f, 20); Shelf(-5.65f, 1); Shelf(5.65f, 2);
                Embers(-7.05f, -8.15f, 0.72f, 1); Embers(7.05f, 2.15f, 0.7f, 2); Embers(4.4f, -7.7f, 0.5f, 3); Embers(-7.1f, 2.1f, 0.6f, 4); Flush("Vault_Coal", false, 0.006f); foreach (var (x, z, a) in new[] { (-1.6f, 1.2f, 0f), (2.2f, -7.4f, 90f), (-5.4f, -2.8f, 40f), (5.6f, 0.2f, 10f) }) Mark(Blot.AshDrift, x, Deep, z, Dn, a, 3, 2.4f);
                foreach (var (x, z, a) in new[] { (-7.74f, 0.55f, 90f), (-7.74f, 0.75f, 94f), (-7.74f, 0.98f, 86f), (-7.74f, -2.75f, 92f), (-5.5f, -8.94f, 2f), (-5.2f, -8.94f, -4f), (-4.9f, -8.94f, 3f) }) Rifle(x, z, a); Flush("Leaned_Rifles", false, 0.004f); foreach (var x in new[] { -6.0f, -4.4f }) Chain(V(x, Deep + 2.0f, -8.985f), V(x, Deep + 0.9f, -8.9f), 0); Embers(-6.9f, -6.9f, 0.45f, 5); Flush("Vault_Coal_Left", false, 0.006f); Mark(Blot.AshHeap, -5.6f, Deep, -7.6f, Dn, 0, 3, 3); L("BrickHeap", -2.0f, Deep - 0.02f, -8.4f, 0, 0.3f); L("Bucket", 2.9f, Deep, -8.5f); L("DebrisHeap", 6.6f, Deep - 0.04f, -8.4f, 30, 0.2f); L("BodyGuard", -5.0f, Deep, 1.4f, 210); L("GuardSpill", -4.4f, Deep, 0.6f, 60); Trail(-2.2f, 1.6f, -4.6f, 1.4f, Deep, 51); L(k.HasProp("BodySeatedC") ? "BodySeatedC" : "BodySeated", 7.78f, Deep, 0.7f, 270); Mark(Hurt.Slide, 7.8f, Deep + 1.2f, 0.7f, Ea, -9, 0.35f, 0.55f); Mark(Word.StillBurning, -7.8f, Deep + 1.8f, 1.2f, We, 0, 1.6f); D("AshRoom", 0, Deep, -3, 0, 0.75f); Dirt("Vault_Dirt", -7.7f, 7.7f, -8.9f, 2.9f, Deep, 320, 0, 0, 88, _dark); Cases(-3.4f, Deep, 1.4f, 1.0f, 40, 11);
            }
            /// <summary>A rifle of the guards leaned at a wall, muzzle up, a paper tag on it. yaw = away from the wall.</summary>
            static void Rifle(float x, float z, float yaw)
            {
                var o = V(x, Deep, z); var q = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-13, 0, 0); void B(Material m, float cx, float cy, float cz, float sx, float sy, float sz, float tilt = 0) => Part(m, o + Quaternion.Euler(0, yaw, 0) * V(0, 0, 0.26f) + q * V(cx, cy, cz), V(sx, sy, sz), q * Quaternion.Euler(tilt, 0, 0)); var black = Ready("Gunmetal", SurfaceType.Metal);
                B(black, 0, 0.13f, 0.02f, 0.035f, 0.26f, 0.10f, 6); B(black, 0, 0.42f, 0, 0.045f, 0.34f, 0.065f); B(black, 0, 0.36f, 0.07f, 0.028f, 0.12f, 0.05f, 24); B(black, 0, 0.5f, 0.08f, 0.026f, 0.06f, 0.15f); B(black, 0, 0.71f, 0, 0.05f, 0.26f, 0.05f); B(mSteel, 0, 0.95f, 0, 0.018f, 0.30f, 0.018f); B(_paper, 0.045f, 0.55f, 0.03f, 0.002f, 0.09f, 0.05f, 12);
            }
            /// <summary>Bottles, or what is left of them, at the north wall beside the blast door.</summary>
            static void Shelf(float x, int seed)
            {
                var r = new System.Random(seed); const float z = 2.98f, w = 1.7f, h = 1.75f, d = 0.34f; for (var i = 0; i <= 5; i++) Part(_wood, V(x, Deep + 0.06f + i * h / 5, z - d / 2), V(w, 0.035f, d), Quaternion.Euler(0, 0, i == 3 ? 4 : 0)); for (var i = 0; i <= 6; i++) if (i != 4) Part(_wood, V(x - w / 2 + i * w / 6, Deep + h / 2 + 0.04f, z - d / 2), V(0.035f, h + 0.1f, d)); Flush("Wine_Rack", true, 0.004f);
                var runs = new List<Vector3[]>(); for (var i = 0; i < 5; i++) for (var j = 0; j < 6; j++) if (r.Next(5) < 2) { var c = V(x - w / 2 + (j + 0.5f) * w / 6, Deep + 0.13f + i * h / 5, 0); runs.Add(new[] { c + V(0, 0, z - 0.03f), c + V(0, 0, z - 0.24f) }); runs.Add(new[] { c + V(0.04f, 0.075f, z - 0.03f), c + V(0.035f, 0.075f, z - 0.21f) }); } k.Pipes("Wine", 0.037f, Ready("GlassBlack", SurfaceType.Glass), false, 9, runs.ToArray());
            }
            /// <summary>A crack that runs up a wall from the floor, behind it the fire still burns. along = to which side it wanders. Flush afterwards.</summary>
            static void Crack(Vector3 at, Vector3 along, float h, int seed) { var r = new System.Random(seed); var p = at + Vector3.up * 0.5f; while (p.y < at.y + h) { var q = p + along * Rnd(r, -0.07f, 0.13f) + Vector3.up * Rnd(r, 0.07f, 0.16f); var u = (p.y - at.y) / h; Part(_ember, (p + q) / 2, V(0.022f * (1.15f - u), 0.03f, Vector3.Distance(p, q) * 1.1f), Quaternion.LookRotation(q - p, Vector3.Cross(q - p, along))); p = q; } }
            /// <summary>x -6..6, z -20.6..-9.4: closed since the night of the fire. The middle belongs to the stone, the braziers and whoever breaks in; all furniture is burnt and lies at the walls.</summary>
            static void OathRoom()
            {
                k.Group("Oath_Dress"); var r = new System.Random(1814); void Timber(Vector3 a, Vector3 b, float s) => Part(_wood, (a + b) / 2, V(s, s, Vector3.Distance(a, b)), Quaternion.LookRotation(b - a));
                foreach (var z in new[] { -11.3f, -13.2f, -15.1f, -17.0f }) Timber(V(-6, Deep + 3.05f, z), V(6, Deep + 3.05f, z), 0.28f); Timber(V(0.6f, Deep + 3.05f, -18.9f), V(6, Deep + 3.05f, -18.9f), 0.28f); foreach (var x in new[] { -3.4f, 3.4f }) Timber(V(x, Deep + 3.14f, -9.45f), V(x, Deep + 3.14f, -20.55f), 0.16f); Flush("Oath_Beams", false, 0.02f, 0.6f);
                // One beam came down in the south-west corner, others lean at the walls
                Timber(V(0.7f, Deep + 2.95f, -19.2f), V(-3.2f, Deep + 0.14f, -20.3f), 0.26f); Timber(V(-5.8f, Deep + 0.15f, -20.35f), V(-1.6f, Deep + 0.15f, -20.25f), 0.24f); Timber(V(-5.85f, Deep + 0.1f, -16.3f), V(-5.75f, Deep + 2.5f, -17.2f), 0.18f); Timber(V(5.8f, Deep + 0.1f, -12.5f), V(5.85f, Deep + 2.7f, -11.8f), 0.18f); Timber(V(2.2f, Deep + 0.12f, -20.35f), V(4.7f, Deep + 0.4f, -20.4f), 0.2f); Flush("Oath_Fallen", true, 0.02f, 0.5f);
                // Nobody climbs that beam. Under the ceiling a step of half a metre went through its 30 cm into the empty space below the whole house, and on one's belly out of the map. From where the dead no longer reach up, walls for people stand on it, and the space above this room is filled
                for (var i = 0; i < 7; i++) { var p = Vector3.Lerp(V(-3.2f, Deep + 0.14f, -20.3f), V(0.7f, Deep + 2.95f, -19.2f), 0.36f + i * 0.1f); p.y += 0.16f; k.Clip(V(p.x, (p.y + DeepCeil) / 2, p.z), V(0.46f, DeepCeil - p.y, 0.5f), -15.8f); }
                Clip(-6.2f, 6.4f, DeepCeil + 0.02f, Low - 0.32f, -20.8f, -9.4f);
                foreach (var z in new[] { -12.2f, -17.9f }) Stones(V(-6, Deep, z), Ea, 1.5f, 1.7f, 0.6f); foreach (var z in new[] { -11.4f, -15.0f }) Stones(V(6, Deep, z), We, 1.5f, 1.7f, 0.6f); foreach (var x in new[] { -3f, 3f }) Stones(V(x, Deep, -20.6f), No, 1.6f, 1.7f, 0.65f); Stones(V(0, Deep, -9.4f), So, 2.26f, 1.95f, 0.62f); Stones(V(6, Deep, -18.6f), We, 2.06f, 2.0f, 0.5f);
                // A plinth of old stones all round, and the ledge on which the newspaper lies
                void Course(bool alongX, float at, float a0, float a1, float n) { for (var row = 0; row < 2; row++) for (var a = a0 + (row == 0 ? 0 : -0.2f); a < a1;) { var l = Rnd(r, 0.42f, 0.78f); float s0 = Mathf.Max(a, a0), s1 = Mathf.Min(a + l, a1); if (s1 - s0 > 0.08f) PartOn(_stone, alongX, s0 + 0.004f, s1 - 0.004f, Deep + row * 0.24f, Deep + row * 0.24f + 0.232f, at - 0.02f * n, at + (0.05f + Rnd(r, 0, 0.012f)) * n); a += l; } }
                Course(true, -20.6f, -6, 6, 1); Course(false, -6, -20.6f, -9.4f, 1); Course(false, 6, -17.4f, -9.4f, -1); Course(true, -9.4f, -6, -1.42f, -1); Course(true, -9.4f, 1.42f, 6, -1); Flush("Oath_Stones", false, 0.012f); Block("Oath_Ledge", -6, -5.3f, Deep, Deep + 0.885f, -15.42f, -14.58f, _stone, 0.03f);
                // What they had carried down here, and those who carried it
                Tip("WoodChair", 4.9f, Deep, -9.95f, 82, 30, 0, 0.8f); Tip("WoodChair", -3.1f, Deep, -9.95f, 0, 80, 88, 0.8f); P("TrunkOld", 5.35f, Deep, -13.4f, 264); Cask(-5.5f, -13.6f, 0); Cask(5.5f, -16.4f, 30); L("Bucket", -5.4f, Deep, -14.2f); L("Bucket", 1.7f, Deep, -20.15f, 40); Tip("Bucket", -2.2f, Deep, -10.2f, 90, 130, 0); Crooked("PaintingCaptain", 5.2f, Deep + 0.62f, -20.3f, 340, 5, -12, 0.8f); L("BustHeadless", 1.95f, Deep, -9.9f, 200); Crack(V(-6, Deep, -19.2f), Vector3.back, 1.9f, 21); Crack(V(-4.6f, Deep, -20.6f), Ea, 2.2f, 22); Crack(V(5.1f, Deep, -9.4f), We, 2.3f, 23); Crack(V(-5.3f, Deep, -9.4f), Ea, 1.7f, 24); Crack(V(6, Deep, -13.0f), No, 2.1f, 25); Crack(V(0.2f, Deep, -20.6f), Ea, 1.6f, 26); Crack(V(-6, Deep, -13.4f), No, 1.8f, 27); Flush("Glowing_Cracks", false, 0);
                Embers(-5.0f, -19.6f, 0.8f, 11); Embers(5.15f, -10.2f, 0.75f, 12); Embers(-5.2f, -10.4f, 0.65f, 13); Embers(0.1f, -20.1f, 0.6f, 14); Embers(5.1f, -20.0f, 0.55f, 15); Flush("Oath_Coal", false, 0.006f);
                foreach (var (x, z, d) in new[] { (-3f, -20.6f, So), (3f, -20.6f, So), (-6f, -12.2f, We), (-6f, -17.9f, We), (6f, -11.4f, Ea), (6f, -15f, Ea) }) Mark(Blot.SootA, x, Deep + 1.9f, z, d, 0, 2.4f, 2.5f); foreach (var (x, z) in new[] { (-3.3f, -12f), (3.3f, -12f), (-3.3f, -18f), (3.3f, -18f), (0f, -15f) }) Mark(Blot.AshHeap, x, Deep, z, Dn, x * 40, 2.6f, 2.6f); Mark(Hurt.Claws, 0.9f, Deep + 1.3f, -9.4f, No, 4, 1.1f, 1.1f, 0.7f);
                D("AshRoom", 0, Deep, -15, 0, 0.75f); D("SmokeThin", -3.0f, Deep + 0.2f, -20.2f); Dirt("Oath_Dirt", -5.9f, 5.9f, -20.5f, -9.5f, Deep, 320, 0, 0, 89, _dark);
                // The forgotten stair: snow has come down it
                Mark(Blot.Snow, 7.6f, Deep, -18.6f, Dn, 270, 2.2f, 2.0f, 0.8f); L("SnowDriftA", 15.3f, Low, -18.6f, 90, 0.5f); L("Bucket", 7.0f, Deep, -17.7f);
            }
        }
    }
}
