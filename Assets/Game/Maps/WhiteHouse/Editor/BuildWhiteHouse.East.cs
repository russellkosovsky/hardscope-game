using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// The east, three weeks after the last evening. The guests' coats still hang there; whoever could not get away hid in the cinema and left the film running, others lived at a fire in the garden room until the glass gave way.
    /// Every room has one big thing in the middle to run around; walls and corners take the rest. Tools for both files (this one and .Below) are in EastSide.
    /// </summary>
    public static partial class BuildWhiteHouse
    {
        static partial void East() => EastSide.Above();

        static partial class EastSide
        {
            // ================================================================ tools
            static Vector3 V(float x, float y, float z) => new(x, y, z);
            /// <summary>Small, hanging or flat: nobody stumbles over it. Left out until the prop is there.</summary>
            static GameObject L(string name, float x, float y, float z, float yaw = 0, float scale = 1) => k.HasProp(name) ? Loose(k.Prop(name, V(x, y, z), yaw, scale, false)) : null;
            /// <summary>Out of the way of the navigation as well: that one may count colliders that are switched off.</summary>
            static GameObject Loose(GameObject g) { if (g) foreach (var c in g.GetComponentsInChildren<Collider>(true)) c.gameObject.layer = 2; return g; }
            /// <summary>Solid, left out until the prop is there.</summary>
            static GameObject Q(string name, float x, float y, float z, float yaw = 0, float scale = 1) => k.HasProp(name) ? k.Prop(name, V(x, y, z), yaw, scale, true) : null;
            /// <summary>On a wall, hanging crooked by 'roll' degrees.</summary>
            static void Crooked(string name, float x, float y, float z, float yaw, float roll, float pitch = 0, float scale = 1) { if (k.HasProp(name)) Loose(k.Prop(name, V(x, y, z), Quaternion.Euler(pitch, yaw, roll), scale, false)); }
            /// <summary>Turned over: laid down so that its lowest point is at y.</summary>
            static GameObject Tip(string name, float x, float y, float z, float pitch, float yaw, float roll, float scale = 1, bool collide = false)
            {
                if (!k.HasProp(name)) return null; var g = k.Prop(name, V(x, y, z), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(pitch, 0, roll), scale, collide); if (!g) return null; if (!collide) Loose(g); var low = float.MaxValue;
                foreach (var f in g.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh) foreach (var p in f.sharedMesh.vertices) low = Mathf.Min(low, f.transform.TransformPoint(p).y); if (low < float.MaxValue) g.transform.position += Vector3.up * (y - low - 0.004f); return g;
            }
            /// <summary>Materials/M_Decals.</summary>
            enum Blot { SootA, SootB, SootRound, SootCorner, Hand, Smear, Pool, Spray, AshHeap, AshDrift, Boots, Snow, FrostCornerA, FrostCornerB, FrostEdge, FrostStar }
            /// <summary>Materials/M_AshPrints.</summary>
            enum Print { HandA, HandB, HandC, HandD, BareL, BareR, ShoeL, ShoeR, Drag, SmearHand, SmallHands, Scratches, Arrow, Circle, Eagle, Key }
            /// <summary>Materials/M_RuinDecals.</summary>
            enum Hurt { PoolA, PoolB, TrailA, TrailB, Hands, Slide, Spray, Burn, ShotsA, ShotsB, ShotGroup, Claws, WaterA, WaterB, Leaves, BloodBoots }
            /// <summary>Materials/M_Scrawls: what people wrote on the walls.</summary>
            enum Word { TallyA, TallyB, TallyC, TallyD, Arrow, Cross, DoNotSleep, TheyHear, NoMoreRoom, WaterBelow, DeadInside, WeWaited, Quiet, StillBurning, DoNotOpen, NineLeft }
            static readonly Vector3 Dn = Vector3.down, No = Vector3.forward, So = Vector3.back, Ea = Vector3.right, We = Vector3.left;
            static Material _marks, _prints, _hurts, _words, _paper, _dust;
            static void Cell(Material m, int i, Vector3 at, Vector3 into, float roll, float w, float h, float fade, float depth) { if (!m) return; var p = k.Decal(m, at, into, roll, w, h, depth); p.uvScale = Vector2.one / 4; p.uvBias = new Vector2(i % 4 / 4f, 0.75f - i / 4 / 4f); p.fadeFactor = fade; p.drawDistance = 30; }
            static void Mark(Blot d, float x, float y, float z, Vector3 into, float roll, float w, float h, float fade = 1, float depth = 0.25f) => Cell(_marks, (int)d, V(x, y, z), into, roll, w, h, fade, depth);
            static void Mark(Hurt d, float x, float y, float z, Vector3 into, float roll, float w, float h, float fade = 1) => Cell(_hurts, (int)d, V(x, y, z), into, roll, w, h, fade, 0.25f);
            static void Mark(Print d, float x, float y, float z, Vector3 into, float roll, float w, float h, float fade = 1) => Cell(_prints, (int)d, V(x, y, z), into, roll, w, h, fade, 0.2f);
            static void Mark(Word d, float x, float y, float z, Vector3 into, float roll, float size, float fade = 1) => Cell(_words, (int)d, V(x, y, z), into, roll, size, size, fade, 0.2f);
            /// <summary>Somebody was dragged from a to b: a pool where it began, trails to where he is now.</summary>
            static void Trail(float x0, float z0, float x1, float z1, float y, int seed)
            {
                var r = new System.Random(seed); var d = new Vector2(x1 - x0, z1 - z0); var yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; if (_hurts) Mark(seed % 2 == 0 ? Hurt.PoolA : Hurt.PoolB, x0, y, z0, Dn, Rnd(r, 0, 360), 1.5f, 1.4f); else Mark(Blot.Pool, x0, y, z0, Dn, Rnd(r, 0, 360), 1.3f, 1.2f);
                if (_hurts) { var n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 1.5f)); for (var i = 0; i < n; i++) { var u = (i + 0.5f) / n; Mark(i % 2 == 0 ? Hurt.TrailA : Hurt.TrailB, x0 + d.x * u, y, z0 + d.y * u, Dn, yaw + Rnd(r, -5, 5), 1.0f, d.magnitude / n * 1.15f, 0.95f - 0.35f * u); } }
                else { var n = Mathf.Max(2, Mathf.RoundToInt(d.magnitude / 0.8f)); for (var i = 1; i <= n; i++) { var u = i / (float)n; Mark(Blot.Smear, x0 + d.x * u, y, z0 + d.y * u, Dn, yaw + 180 + Rnd(r, -10, 10), 0.6f, 1.15f, 0.95f - 0.5f * u); } }
            }
            static void Load() { Material M(string n) => UnityEditor.AssetDatabase.LoadAssetAtPath<Material>($"{Art}Materials/{n}.mat"); _marks = M("M_Decals"); _prints = M("M_AshPrints"); _hurts = M("M_RuinDecals"); _words = M("M_Scrawls"); _paper = Ready("PaperOld", SurfaceType.Dirt); _dust = Tint("PlasterCrumbs", "WhitePaint", new Color(0.50f, 0.48f, 0.43f), SurfaceType.Plaster, 0.1f); }
            static void Air(string id, Vector3 at, Vector3 to, float scale = 1, float range = 30) { var g = k.Adopt(new GameObject(id.Replace('/', '_'))); g.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to, Mathf.Abs(to.y) > 0.9f ? Vector3.forward : Vector3.up)); var f = g.AddComponent<FxAmbient>(); f.id = id; f.scale = scale; f.range = range; }
            /// <summary>Dirt of three weeks on a floor: crumbs of plaster thick at the walls, thin in the middle, papers, splinters. All flat and without colliders, one mesh per material.</summary>
            static void Dirt(string n, float x0, float x1, float z0, float z1, float y, int crumbs, int papers, int glass, int seed, Material stone = null)
            {
                var r = new System.Random(seed); (float x, float z) Edge() { var u = Mathf.Pow((float)r.NextDouble(), 2.2f) * 0.42f; if (r.Next(4) == 0) u = Rnd(r, 0.05f, 0.5f); var along = Rnd(r, 0, 1); return r.Next(4) switch { 0 => (Mathf.Lerp(x0, x1, u), Mathf.Lerp(z0, z1, along)), 1 => (Mathf.Lerp(x1, x0, u), Mathf.Lerp(z0, z1, along)), 2 => (Mathf.Lerp(x0, x1, along), Mathf.Lerp(z0, z1, u)), _ => (Mathf.Lerp(x0, x1, along), Mathf.Lerp(z1, z0, u)) }; }
                for (var i = 0; i < crumbs; i++) { var (x, z) = Edge(); var s = 0.015f + 0.085f * Mathf.Pow((float)r.NextDouble(), 3); Part(i % 5 == 0 && stone ? stone : _dust, V(x, y + s * 0.25f, z), V(s * Rnd(r, 0.8f, 1.7f), s * 0.6f, s), Quaternion.Euler(Rnd(r, -25, 25), Rnd(r, 0, 360), Rnd(r, -25, 25))); }
                for (var i = 0; i < papers; i++) Part(_paper, V(Rnd(r, x0, x1), y + 0.004f + 0.0004f * (i % 9), Rnd(r, z0, z1)), V(0.16f, 0.0015f, 0.226f), Quaternion.Euler(Rnd(r, -2, 2), Rnd(r, 0, 360), Rnd(r, -2, 2)));
                for (var i = 0; i < glass; i++) { var (x, z) = Edge(); var s = Rnd(r, 0.015f, 0.08f); Part(mGlass, V(x, y + 0.004f, z), V(s, 0.003f, s * Rnd(r, 0.4f, 1)), Quaternion.Euler(Rnd(r, -6, 6), Rnd(r, 0, 360), 0)); }
                Flush(n, false, 0);
            }
            /// <summary>Where somebody stood and fired: cartridge cases around him.</summary>
            static void Cases(float x, float y, float z, float reach, int n, int seed) { var r = new System.Random(seed); for (var i = 0; i < n; i++) { var a = Rnd(r, 0, 6.28f); var d = Mathf.Sqrt((float)r.NextDouble()) * reach; Part(mBrass, V(x + Mathf.Cos(a) * d, y + 0.006f, z + Mathf.Sin(a) * d), V(0.011f, 0.011f, 0.045f), Quaternion.Euler(0, Rnd(r, 0, 360), 0)); } Flush("Cases", false, 0); }
            /// <summary>Clothes of a winter gala: whatever colour the cloth had, it is now black, charcoal, brown or midnight blue. Metal stays.</summary>
            static GameObject Dye(GameObject g, int shift = 0)
            {
                if (!g) return null; var cloth = new[] { ("CoatBlack", 0.075f, 0.075f, 0.082f), ("CoatCharcoal", 0.15f, 0.15f, 0.155f), ("CoatBrown", 0.15f, 0.105f, 0.075f), ("CoatNight", 0.07f, 0.085f, 0.13f) }.Select(c => Tint(c.Item1, "LinenGrey", new Color(c.Item2, c.Item3, c.Item4) * 1.5f, SurfaceType.Dirt, 0.12f)).ToArray();
                foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { var m = r.sharedMaterials; for (var i = 0; i < m.Length; i++) if (m[i] && !new[] { "Chrome", "Steel", "Iron", "Brass", "Silver" }.Any(m[i].name.Contains)) m[i] = cloth[(i + shift) % cloth.Length]; r.sharedMaterials = m; } return g;
            }
            /// <summary>The same prop, every material darker and browner: leaves that froze, brass that went dull.</summary>
            static GameObject Wither(GameObject g, float r, float gg, float b)
            {
                if (!g) return null; foreach (var x in g.GetComponentsInChildren<MeshRenderer>()) { var m = x.sharedMaterials; for (var i = 0; i < m.Length; i++) if (m[i]) { var n = PropBuilder.Load(Dir("Materials"), $"M_H_Dead_{m[i].name.Replace("M_", "")}"); n.shader = m[i].shader; n.CopyPropertiesFromMaterial(m[i]); n.SetColor("_BaseColor", new Color(r, gg, b, m[i].HasProperty("_BaseColor") ? m[i].GetColor("_BaseColor").a : 1)); UnityEditor.EditorUtility.SetDirty(n); m[i] = n; } x.sharedMaterials = m; } return g;
            }
            /// <summary>Dropped coats: two kinds from whprops, taken in turn.</summary>
            static void Coats(float x, float y, float z, float yaw, float scale = 1) => Dye(L((_coat++ % 3) switch { 0 => "CoatHeapA", 1 => "CoatHeapB", _ => k.HasProp("CoatHeap") ? "CoatHeap" : "CoatHeapA" }, x, y, z, yaw, scale), _coat);
            static int _coat;

            // ================================================================ above
            public static void Above() { _coat = 0; Load(); Colonnade(); Theatre(); Cloakroom(); Exchange(); GardenRoom(); k.Group("East_Papers"); Read("east_wing"); }

            /// <summary>x 24..40, z 3.15..6.35. Things stand at the north wall between the two doors; 2 m stay free along the windows. The roof is open at x 33..35 (whshell's), nothing below it.</summary>
            static void Colonnade()
            {
                k.Group("East_Colonnade_Dress"); const float n = ColN - 0.15f, s = ColS + 0.15f; var r = new System.Random(3);
                L("RunnerRed", 30, Low + 0.006f, 4.62f, 88); L("RunnerRed", 38, Low + 0.006f, 4.62f, 94);
                Dye(P("CoatRailHalf", 32.1f, Low, n - 0.4f, 174)); Coats(35.5f, Low, n - 0.5f, 10); Coats(36.1f, Low + 0.1f, n - 0.75f, 130, 1.05f); Coats(35.9f, Low + 0.2f, n - 0.4f, 260, 0.9f); Coats(35.4f, Low, 4.9f, 30, 0.9f); Coats(31.0f, Low, 5.35f, 200, 0.9f); L("HatTop", 30.1f, Low, 5.2f); L("SignCloakRoom", 32.9f, Low + 1.9f, n + 0.005f, 180); L("SignTheatre", 31.3f, Low + 1.75f, n + 0.005f, 180); L("SignExit", 25.4f, 1.6f, n + 0.005f, 180);
                L("GarlandRail", 30, Low + 2.84f, n - 0.13f, 180); Crooked("GarlandRail", 37.6f, Low + 2.55f, n - 0.13f, 180, 17);
                P("Pedestal", 31.5f, Low, s + 0.2f); L(k.HasProp("BustHeadless") ? "BustHeadless" : "BustMarble", 31.5f, Low + 1.12f, s + 0.2f, 12); Tip("Pedestal", 36.2f, Low, s + 0.45f, 0, 24, 90); Tip("BustMarble", 37.0f, Low, 4.35f, 0, 40, 84); Tip("PlantPot", 28.9f, Low, s + 0.55f, 0, 215, 78); Tip("RopeStand", 38.4f, Low, 5.7f, 88, 32, 0);
                // The queue to the shelter: a lane of tape on the floor, arrows, and what was left standing when the line broke
                for (var i = 0; i < 9; i++) foreach (var z in new[] { 4.02f, 5.42f }) if ((i * 5 + (z > 5 ? 2 : 0)) % 7 != 0) Part(_paper, V(28.7f + i * 1.22f, Low + 0.012f, z + Rnd(r, -0.02f, 0.02f)), V(Rnd(r, 0.9f, 1.2f), 0.003f, 0.05f), Quaternion.Euler(0, Rnd(r, -2, 2), 0)); Flush("Queue_Tape", false, 0); foreach (var x in new[] { 29.6f, 32.4f, 36.0f, 38.8f }) Mark(Word.Arrow, x, Low, 4.72f, Dn, 90, 0.9f);
                for (var i = 0; i < 8; i++) { var x = 28.9f + i * 1.35f; if (x > 32.7f && x < 35.3f) continue; L(i % 3 == 0 ? "SuitcaseOpen" : "SuitcaseShut", x, Low, 5.6f + Rnd(r, -0.1f, 0.15f), Rnd(r, 60, 130), Rnd(r, 0.85f, 1.05f)); } L("BarbedWire", 29.9f, Low, s + 0.4f, 4); L("BarbedWire", 37.9f, Low, s + 0.4f, 176); Coats(37.8f, Low + 0.28f, s + 0.42f, 20, 0.7f);
                P("ConsoleCarved", 33.9f, Low, n - 0.32f, 176); Tip("ChairGala", 38.9f, Low, s + 0.5f, 0, 60, 92); Tip("Commode", 39.0f, Low, n - 0.35f, 90, 352, 0); L("BodyGuestMan", 36.9f, Low, 3.85f, 160); L("BodySeated", 31.9f, Low, s + 0.02f, 0); L("ClothesPile", 29.2f, Low, 4.1f, 70); L("ShoesPile", 38.6f, Low, 3.9f);
                L("RubbleS", 28.4f, Low, s + 0.35f, 40); L("RubbleM", 39.35f, Low, s + 0.35f, 10, 0.6f); L("PlasterSlabs", 35.6f, Low, s + 0.75f, 70, 0.8f); L("GlassShards", 30.2f, Low, s + 0.6f); L("GlassShards", 38, Low, s + 0.6f, 90);
                foreach (var (x, z, a, w) in new[] { (28.6f, 4.15f, 3f, 2.8f), (31.4f, 4.2f, 0f, 2.6f), (36.4f, 4.15f, -3f, 2.8f), (38.6f, 4.2f, 2f, 2.4f) } /* its straight side lies at the windows; across the way it was a ruled line */) Mark(Blot.Snow, x, Low, z, Dn, a, w, 2.2f, 0.95f);
                for (var i = 0; i < 6; i++) Mark(i > 2 && _hurts ? Hurt.BloodBoots : Hurt.Leaves, 29f + i * 1.35f, Low, 4.35f + Rnd(r, -0.25f, 0.25f), Dn, 90 + Rnd(r, -8, 8), 1.0f, 1.2f, 0.85f); for (var i = 0; i < 9; i++) Mark(i % 2 == 0 ? Print.BareL : Print.BareR, 37.4f - i * 0.72f, Low, 5.2f + (i % 2 == 0 ? -0.12f : 0.12f), Dn, 270 + Rnd(r, -10, 10), 0.42f, 0.42f, 0.8f);
                Mark(Blot.Smear, 36.35f, Low + 1.35f, n, No, 8, 0.24f, 0.31f); Mark(Hurt.Hands, 30.95f + 0.4f, Low + 1.15f, n, No, -10, 0.7f, 0.7f); Mark(Hurt.ShotsA, 34.6f, Low + 1.6f, n, No, 4, 1.8f, 1.8f);  Trail(36.6f, 5.3f, 38.6f, 6.0f, Low, 6);
                D("CurtainTornLow", 30.2f, Low, s); D("CurtainTornLow", 38.0f, Low, s); D("SnowIn", 27.6f, Low + 0.5f, s); Dirt("Colonnade_Dirt", 28, 39.7f, s, n, Low, 260, 16, 60, 71); Cases(29.4f, Low, 5.5f, 0.6f, 22, 1);
            }

            /// <summary>x 28..39.8, z 6.7..12.8. The screen on the east wall, what is left of five rows, the projector at the back, still running: people hid in here. The hatch at x 34 in the north wall and the stone eagle in the north-west corner stay free.</summary>
            static void Theatre()
            {
                k.Group("Theatre_Dress"); const float z = 9.75f, s = ColN + 0.2f, n = 12.8f; var r = new System.Random(8);
                // Screen and beam sleep until the power comes, the projector then runs on as if nothing had happened
                var here = k.Root.Find("Theatre_Dress"); Unit("Screen", V(39.3f, Low + 1.9f, z), true, _ => P("CinemaScreen", 39.72f, Low, z, 270)); Unit("Film_Beam", V(29.2f, Low + 1.5f, z), true, _ => Beam(V(28.62f, Low + 1.4f, z + 0.02f), V(39.45f, Low + 1.93f, z), 4.0f, 2.3f)); k.Under(here);
                for (var row = 0; row < 5; row++) for (var i = 0; i < 3; i++)
                    {
                        var x = 31.9f + row * 0.82f; var zz = 8.72f + i * 0.87f; if (row == 0 && i == 0 || row == 4 && i == 2 || row == 2 && i == 2) continue;
                        if (row == 3 && i == 1) Tip("CinemaSeat", x + 0.05f, Low, zz, 78, 90, 4, 1, true); else { P("CinemaSeat", x + Rnd(r, -0.03f, 0.03f), Low, zz, 90 + Rnd(r, -5, 5)); if ((row * 3 + i) % 4 != 1) Sitter(x, zz, row * 3 + i); }
                    }
                P("CinemaSeat", 36.7f, Low, 11.6f, 38); Tip("CinemaSeat", 38.9f, Low, 7.75f, 0, 150, 90); Tip("CinemaSeat", 30.75f, Low, 12.35f, 80, 170, 0, 1, true);
                // The projector on a chest of drawers, film all over the floor
                P("Commode", 28.32f, Low, z - 0.1f, 90); L("FilmProjector", 28.36f, Low + 1.05f, z + 0.02f, 90); L("FilmReels", 28.95f, Low, 8.75f, 30); Film(r, V(28.75f, Low, 9.1f), 1.1f, 46); Film(r, V(30.1f, Low, 10.3f), 0.8f, 30); Tip("MetalStool", 29.6f, Low, 8.1f, 0, 20, 90);
                foreach (var x in new[] { 36.5f, 38.75f }) Wither(L("WallFrameTall", x, Low + 0.45f, n, 180, 0.95f), 0.24f, 0.18f, 0.11f); HatchRags(r, 34, n - 0.03f); L("SignSilence", 31.3f, Low + 1.7f, s + 0.005f);
                // They lived between the seats: mattress, candles, tins; then somebody inside turned
                L("CampBed", 37.6f, Low, 12.3f, 2); L("Mattress", 36.4f, Low + 0.02f, 7.45f, 96); D("CandleHeap", 38.8f, Low, 12.0f); D("CandleHeap", 36.9f, Low, 8.6f, 60, 0.8f); L("TinsScatter", 38.2f, Low, 11.4f, 10); L("TeddyBear", 37.45f, Low + 0.46f, 12.3f, 160); P("TrunkOld", 36.0f, Low, 12.4f, 176); L("OilLamp", 36.05f, Low + 0.6f, 12.4f); Coats(38.55f, Low, 7.35f, 70); Coats(33.3f, Low, 7.75f, 10, 0.9f); L("SuitcaseOpen", 35.5f, Low, 7.6f, 200);
                L("BodyGuestWoman", 37.9f, Low, 9.0f, 74); L("BodySheetA", 32.4f, Low, 7.2f, 3); L(k.HasProp("BodySeatedB") ? "BodySeatedB" : "BodySeated", 38.9f, Low, s + 0.02f); Tip("CandelabraFloor", 30.9f, Low, 12.35f, 0, 25, 88); Tip("RopeStand", 35.6f, Low, 7.2f, 88, 160, 0); L("RubbleM", 39.2f, Low, 7.0f, 0, 0.5f); L("RubbleS", 28.5f, Low, 7.1f); L("PlasterSlabs", 34.9f, Low, 11.75f, 30, 0.9f); L("CablesHanging", 33.0f, LowCeil, 11.3f, 20);
                Trail(36.3f, 9.6f, 30.4f, 7.7f, Low, 14); Mark(Blot.Pool, 33.6f, Low, 10.5f, Dn, 60, 1.4f, 1.3f); Mark(Blot.Spray, 36.7f, Low, 10.2f, Dn, 60, 1.4f, 1.4f, 0.95f); Mark(Blot.Spray, 39.0f, Low + 1.7f, s, So, 30, 1.2f, 1.2f); Mark(Hurt.Slide, 36.2f, Low + 1.2f, s, So, 9, 0.35f, 0.55f); Mark(Blot.Smear, 31.45f, Low + 1.2f, s, So, 20, 0.24f, 0.31f); foreach (var (x, y) in new[] { (32.4f, 0.8f), (32.9f, 1.05f), (32.75f, 0.6f) }) Mark(Blot.Hand, x, Low + y, n, No, x * 90 % 50 - 25, 0.28f, 0.32f);
                 Mark(Hurt.ShotsB, 33.2f, Low + 1.9f, s, So, 0, 1.8f, 1.8f); D("DustRoom", 34, Low, z, 0, 0.9f); Dirt("Theatre_Dirt", 28.2f, 39.2f, s, n, Low, 240, 22, 30, 72); Cases(38.2f, Low, 8.6f, 0.8f, 26, 2);
            }
            /// <summary>One of the audience: a head and shoulders under a blanket in a seat that looks towards +x. They were shown one more film.</summary>
            static void Sitter(float x, float z, int seed)
            {
                var r = new System.Random(seed + 60); if (seed % 11 != 2 && seed != 7 && k.HasProp("BodySeatA")) { if (k.HasProp("BodySeatC")) { L(seed % 2 == 0 ? "BodySeatC" : "BodySeatD", x, Low, z, 90 + Rnd(r, -6, 6)); return; } L(seed % 2 == 0 ? "BodySeatA" : "BodySeatB", x, Low, z, 90 + Rnd(r, -6, 6)); return; } float lean = seed % 4 == 0 ? 0.24f : seed % 7 == 5 ? -0.22f : Rnd(r, -0.08f, 0.08f), nod = seed % 5 == 2 ? 0.24f : Rnd(r, 0.02f, 0.10f), tall = Rnd(r, -0.05f, 0.04f); var s = new Shape(); const int sides = 18, rows = 13; var m = Tint(seed % 3 == 0 ? "ShroudPale" : "Shroud", "LinenGrey", seed % 3 == 0 ? new Color(0.62f, 0.64f, 0.68f) : new Color(0.34f, 0.35f, 0.38f), SurfaceType.Dirt, 0.05f); var folds = Rnd(r, 0, 6.28f);
                // Outline from the lap up: half width (z), half depth (x), height, how far forward
                var line = new (float w, float d, float y, float f)[] { (0.33f, 0.30f, 0.36f, 0.14f), (0.33f, 0.29f, 0.48f, 0.12f), (0.30f, 0.22f, 0.60f, 0.06f), (0.27f, 0.17f, 0.75f, 0), (0.265f, 0.155f, 0.90f, 0), (0.255f, 0.145f, 1.00f, 0.01f), (0.21f, 0.13f, 1.07f, 0.02f), (0.125f, 0.11f, 1.12f, 0.03f), (0.105f, 0.115f, 1.18f, 0.05f), (0.105f, 0.125f, 1.26f, 0.06f), (0.095f, 0.115f, 1.33f, 0.06f), (0.06f, 0.07f, 1.375f, 0.055f), (0.001f, 0.001f, 1.385f, 0.055f) };
                Vector3 At(int i, int j) { var o = line[i]; var a = j % sides * Mathf.PI * 2 / sides; var fold = 1 + (0.13f * Mathf.Sin(a * 5 + folds + i * 0.35f) + 0.07f * Mathf.Sin(a * 9 + folds * 2 - i * 0.5f)) * Mathf.Clamp01((9 - i) / 5f) + 0.05f * Mathf.Sin(a * 4 + folds) * Mathf.Clamp01((i - 7) / 3f); var u = Mathf.Clamp01((o.y - 0.7f) / 0.7f); return V(x - 0.04f + o.f + nod * u * u * 1.4f + Mathf.Cos(a) * o.d * fold, Low + o.y + tall * u - nod * u * 0.25f, z + lean * u * 1.5f + Mathf.Sin(a) * o.w * fold); }
                Vector3 N(int i, int j) { var a = At(i, j + 1) - At(i, j + sides - 1); var b = At(Mathf.Min(i + 1, rows - 1), j) - At(Mathf.Max(i - 1, 0), j); var n = Vector3.Cross(b, a).normalized; return n.sqrMagnitude < 0.5f ? Vector3.up : n; }
                for (var i = 0; i + 1 < rows; i++) for (var j = 0; j < sides; j++) s.Quad(m, new[] { At(i, j), At(i, j + 1), At(i + 1, j + 1), At(i + 1, j) }, new[] { N(i, j), N(i, j + 1), N(i + 1, j + 1), N(i + 1, j) }, new[] { new Vector2(j * 0.1f, line[i].y), new Vector2(j * 0.1f + 0.1f, line[i].y), new Vector2(j * 0.1f + 0.1f, line[i + 1].y), new Vector2(j * 0.1f, line[i + 1].y) });
                s.Emit("Audience", null, 0);
            }
            /// <summary>What is left of a black curtain before the hatch at x: rags that let the dead through, but no longer the view.</summary>
            static void HatchRags(System.Random r, float x, float z)
            {
                var m = Tint("Blackout", "LinenGrey", new Color(0.055f, 0.05f, 0.055f), SurfaceType.Dirt, 0.05f); Part(mIron, V(x, Low + 2.52f, z), V(1.9f, 0.03f, 0.03f)); for (var i = 0; i < 15; i++) { var w = Rnd(r, 0.09f, 0.17f); var h = Rnd(r, 0.75f, 1.75f); if (i is 6 or 11) h *= 0.45f; var cx = x - 0.82f + i * 0.117f; for (var j = 0; j < 4; j++) Part(m, V(cx + Mathf.Sin(i * 2.1f + j) * 0.02f, Low + 2.5f - h * (j + 0.5f) / 4, z - 0.02f - 0.025f * Mathf.Sin(i * 1.7f + j * 1.3f)), V(w * (1 - j * 0.12f), h / 4 + 0.02f, 0.008f), Quaternion.Euler(Mathf.Cos(i * 1.7f + j * 1.3f) * 8, Mathf.Sin(i * 2.7f) * 24, Rnd(r, -3, 3))); }
                Flush("Hatch_Rags", false, 0);
            }
            /// <summary>Loops of film on the floor.</summary>
            static void Film(System.Random r, Vector3 at, float reach, int n)
            {
                var m = Ready("LacquerBlack", SurfaceType.Dirt); var p = at + V(0, 0.02f, 0); var dir = Rnd(r, 0, 360); var turn = 30f;
                for (var i = 0; i < n; i++) { if (i % 7 == 0) turn = Rnd(r, 14, 44) * (r.Next(3) == 0 ? -1 : 1); dir += turn; var step = Quaternion.Euler(0, dir, 0) * Vector3.forward * 0.075f; if ((p + step - at).magnitude > reach) { dir += 150; step = -step; } var up = 0.02f + 0.045f * Mathf.Abs(Mathf.Sin(i * 0.63f)); Part(m, V(p.x + step.x / 2, at.y + up, p.z + step.z / 2), V(0.0015f, 0.032f, 0.08f), Quaternion.Euler(Mathf.Cos(i * 0.63f) * -14, dir, Mathf.Sin(i * 0.4f) * 50)); p += step; }
                Flush("Film", false, 0);
            }
            /// <summary>The light on its way from the projector to the screen: five thin sheets that cross in its axis, brightest there and at the lens.</summary>
            static void Beam(Vector3 lens, Vector3 screen, float w, float h)
            {
                var m = PropBuilder.Load(Dir("Materials"), "M_FilmBeam", "Universal Render Pipeline/Particles/Unlit"); foreach (var (n, f) in new[] { ("_Surface", 1f), ("_Blend", 2f), ("_SrcBlend", 1f), ("_DstBlend", 1f), ("_SrcBlendAlpha", 1f), ("_DstBlendAlpha", 1f), ("_ZWrite", 0f), ("_Cull", 0f) }) m.SetFloat(n, f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3010; m.SetColor("_BaseColor", Color.black); m.Glow(new Color(0.80f, 0.88f, 1f) * 0.045f); m.SetTexture("_EmissionMap", Fade()); UnityEditor.EditorUtility.SetDirty(m);
                var v = new List<Vector3>(); var c = new List<Vector2>(); var t = new List<int>(); const int cuts = 8;
                for (var sheet = 0; sheet < 5; sheet++)
                {
                    var turn = (sheet * 36 + 12) * Mathf.Deg2Rad; var e0 = V(0, Mathf.Sin(turn), Mathf.Cos(turn)); var half = Mathf.Min(w / 2 / Mathf.Max(0.01f, Mathf.Abs(e0.z)), h / 2 / Mathf.Max(0.01f, Mathf.Abs(e0.y))); for (var i = 0; i <= cuts; i++)
                    {
                        var u = i / (float)cuts; var mid = Vector3.Lerp(lens, screen, u); foreach (var e in new[] { -1f, 0f, 1f }) { v.Add(mid + e0 * (e * (half * u + 0.03f))); c.Add(new Vector2(u, e * 0.5f + 0.5f)); }
                        if (i == cuts) break; var b = v.Count - 3; foreach (var q in new[] { 0, 1 }) t.AddRange(new[] { b + q, b + q + 1, b + q + 4, b + q, b + q + 4, b + q + 3 });
                    }
                }
                var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetUVs(0, c); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); mesh.RecalculateNormals(); foreach (var x in k.Raw("Film_Beam", mesh, new[] { m }).GetComponentsInChildren<MeshRenderer>()) { x.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; x.receiveGI = ReceiveGI.LightProbes; UnityEditor.GameObjectUtility.SetStaticEditorFlags(x.gameObject, 0); }
            }

            /// <summary>Brightness of the beam: along x from the lens to the screen, across y, nothing at the edges.</summary>
            static Texture2D Fade()
            {
                var path = Dir("Textures") + "/T_FilmBeam.png"; var x = new Texture2D(64, 32, TextureFormat.RGB24, false); for (var i = 0; i < 64; i++) for (var j = 0; j < 32; j++) { var across = Mathf.Abs(j / 31f * 2 - 1); var g = Mathf.Lerp(1f, 0.22f, Mathf.Sqrt(i / 63f)) * Mathf.SmoothStep(1, 0, across) * (0.85f + 0.15f * Mathf.PerlinNoise(j * 0.7f, 3)); x.SetPixel(i, j, new Color(g, g, g)); }
                if (!System.IO.File.Exists(path)) { System.IO.File.WriteAllBytes(path, x.EncodeToPNG()); UnityEditor.AssetDatabase.ImportAsset(path); var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path); ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = false; ti.SaveAndReimport(); } Object.DestroyImmediate(x); return UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }

            /// <summary>x 40.2..47.85, z 1.15..9.8. Two thick rows of black coats along x, one cannot see through; lanes of 1.6 to 1.8 m run around and between them, the middle one from door to door. One bulb hangs there. Free: Hair Trigger (40.7, 8), the window at x 45, three doors.</summary>
            static void Cloakroom()
            {
                k.Group("Cloakroom_Dress"); var r = new System.Random(21); foreach (var z in new[] { 3.32f, 5.98f }) for (var i = 0; i < 2; i++) { var bent = z > 5 && i == 1; Dye(k.Prop("CoatRailFull", V(43.12f + i * 1.86f, Low, z - 0.17f), Quaternion.Euler(0, Rnd(r, -2, 2), 0), 1, true), i); if (bent) Dye(Tip("CoatRailHalf", 45.0f, Low, z + 0.2f, -24, 184, 5), 2); else if (!Dye(D("CoatsSwing", 43.06f + i * 1.86f, Low, z + 0.17f, 180), i + 2)) Dye(P("CoatRailFull", 43.06f + i * 1.86f, Low, z + 0.17f, 180 + Rnd(r, -2, 2)), i + 2); var lane = z < 5 ? 0.44f : -0.44f; foreach (var o in new[] { -0.62f, 0.05f, 0.66f }) Shoes(43.1f + i * 1.86f + o, Low, z + lane * Rnd(r, 0.85f, 1), (z < 5 ? 0 : 180) + Rnd(r, -9, 9)); }
                P("CloakCounter", 42.8f, Low, 9.4f, 180); k.Clip(V(41.8f, Low + 2.5f, 9.42f), V(0.75f, 2.86f, 0.85f)); /* nobody stands on its west end: the nearest floor of the dead was outside, behind the wall. It must stay where it is: 0.4 m further east one leaps from it through the window at 45 and out of the map (MapTraps) */ L("SignCloakRoom", 42.8f, Low + 1.25f, 9.1f, 180, 0.9f); D("LampSwing", 44.1f, LowCeil, 4.55f, 20);
                Dye(Tip("CoatRailHalf", 46.75f, Low, 8.75f, 82, 200, 0)); Dye(Tip("CoatRailHalf", 41.35f, Low, 6.9f, 78, 300, 0), 1); foreach (var (x, z, a, c) in new[] { (46.6f, 7.7f, 0f, 1f), (46.8f, 3.6f, 130f, 0.9f), (41.0f, 6.4f, 220f, 0.95f), (47.2f, 9.2f, 80f, 1f), (45.6f, 2.0f, 40f, 0.9f), (42.6f, 7.7f, 300f, 1f), (41.2f, 3.0f, 160f, 0.85f) }) Coats(x, Low, z, a, c); L("HatTop", 42.0f, Low, 4.5f); L("HatTop", 43.6f, Low + 1.11f, 9.4f, 50);
                Tip("CoatStand", 41.2f, Low, 1.75f, 0, 70, 88); Tip("Ottoman", 40.75f, Low, 2.6f, 0, 40, 180); P("ConsoleCarved", 46.4f, Low, EMid + 0.48f, 4); D("CandleHeap", 46.1f, Low + 0.92f, EMid + 0.44f, 0, 0.7f); Tip("Telephone", 42.3f, Low + 1.11f, 9.4f, 0, 290, 80);
                // Somebody made a nest of the coats and died in it
                L("BodyGuestWoman", 46.7f, Low + 0.05f, 8.2f, 15); P("TrunkOld", 47.45f, Low, 7.1f, 262); L("SuitcaseShut", 40.9f, Low, 9.3f, 30); L("RubbleS", 47.4f, Low, 1.55f); L("CablesHanging", 42.1f, LowCeil, 8.1f, 70, 0.9f); 
                for (var i = 0; i < 170; i++) Part(_paper, V(43.6f + Rnd(r, -3.2f, 3.2f), Low + 0.005f, 4.6f + Rnd(r, -1.2f, 1.2f) + (i % 4 == 0 ? 3.2f : 0)), V(0.04f, 0.002f, 0.07f), Quaternion.Euler(0, Rnd(r, 0, 360), 0)); Flush("Tickets", false, 0);
                Mark(Blot.Boots, 41.1f, Low, 4.7f, Dn, 85, 1, 1.2f, 0.7f); Trail(45.3f, 7.4f, 47.0f, 5.6f, Low, 22); Mark(Blot.Smear, 42.65f, Low + 1.3f, EMid + 0.15f, So, 0, 0.24f, 0.31f); Mark(Blot.Spray, 47.85f, Low + 1.5f, 4.1f, Ea, 0, 1.3f, 1.3f); Mark(Hurt.Hands, 47.85f, Low + 1.15f, 6.85f, Ea, 14, 0.7f, 0.7f); Mark(Hurt.Claws, 41.6f, Low + 1.5f, EMid + 0.15f, So, 8, 1.1f, 1.1f);
                Mark(Blot.Snow, 45, Low, 9.0f, Dn, 180, 2.4f, 1.8f); Mark(Blot.Snow, 41.8f, Low, 9.1f, Dn, 180, 2.2f, 1.5f); D("SnowIn", 45, Low + 0.8f, ENorth - 0.2f, 180); Dirt("Cloakroom_Dirt", 40.3f, 47.8f, 1.2f, 9.75f, Low, 260, 14, 50, 73);
            }

            /// <summary>A pair of black shoes side by side, toes to yaw. Under the coats, as if somebody stood in them.</summary>
            static void Shoes(float x, float y, float z, float yaw) { var m = Ready("LacquerBlack", SurfaceType.Dirt); var q = Quaternion.Euler(0, yaw, 0); foreach (var s in new[] { -1, 1 }) { var o = V(x, y, z) + q * V(s * 0.062f, 0, 0); var t = q * Quaternion.Euler(0, s * 7, 0); Part(m, o + t * V(0, 0.012f, 0), V(0.085f, 0.022f, 0.28f), t); Part(m, o + t * V(0, 0.040f, 0.075f), V(0.082f, 0.045f, 0.12f), t * Quaternion.Euler(9, 0, 0)); Part(m, o + t * V(0, 0.062f, -0.055f), V(0.074f, 0.085f, 0.13f), t * Quaternion.Euler(-4, 0, 0)); } Flush("Shoes", false, 0.012f); }

            /// <summary>x 48.15..54.25, z 1.15..9.8: the old exchange, where somebody called for help until the end. Desks in a block, cable frames along the east wall; the board itself (quest) hangs in the north and is seen from both doors.</summary>
            static void Exchange()
            {
                k.Group("Exchange_Dress"); var r = new System.Random(33); P("SteelDesk", 51.05f, Low, 4.45f, 180); P("SteelDesk", 51.2f, Low, 5.44f, 6); P("ChairOffice", 50.6f, Low, 3.55f, 30); Tip("ChairOffice", 49.6f, Low, 7.0f, 84, 60, 0); Tip("ChairOffice", 52.6f, Low, 6.6f, 80, 230, 0);
                const float top = Low + 0.79f; L("Typewriter", 50.55f, top, 4.35f, 184); Tip("Typewriter", 52.6f, Low, 5.2f, 0, 8, 120); L("Telephone", 51.35f, top, 4.5f, 170); Tip("Telephone", 50.75f, top, 5.4f, 0, 60, 70); L("Telephone", 50.25f, top, 5.6f, 20); L("BookRow", 51.75f, top, 4.65f, 185, 0.9f); D("CandleHeap", 51.05f, top, 5.0f, 0, 0.6f); L("PapersB", 51.2f, top + 0.004f, 4.2f, 90, 0.35f);
                foreach (var (z, n) in new[] { (3.0f, 0) }) { P("SteelRack", 53.92f, Low, z, 270); for (var i = 0; i < 4; i++) for (var j = 0; j < 3; j++) if (r.Next(5) > 1) Part(j == n ? mSteel : mIron, V(53.86f + Rnd(r, -0.05f, 0.03f), Low + 0.42f + i * 0.44f, z - 0.29f + j * 0.29f), V(0.3f, Rnd(r, 0.16f, 0.27f), 0.22f), Quaternion.Euler(0, Rnd(r, -8, 8), 0)); }
                for (var i = 0; i < 7; i++) Part(i % 2 == 0 ? mSteel : mIron, V(Rnd(r, 52.9f, 53.8f), Low + 0.1f, Rnd(r, 5.7f, 7.6f)), V(0.3f, 0.2f, 0.22f), Quaternion.Euler(Rnd(r, -20, 20), Rnd(r, 0, 360), 0)); Flush("Relays", false, 0.006f);
                P("FilingCabinet", 48.55f, Low, 1.62f, 90); Tip("FilingCabinet", 49.3f, Low, 2.45f, 90, 70, 0, 1, true); L("SignExchange", 48.155f, Low + 2.75f, 5.4f, 90); L("SignShelter", 54.245f, Low + 2.66f, 9, 270); L("SignStaffOnly", 54.245f, Low + 1.65f, 7.75f, 270); Crooked("NewspaperFramed2", 49.35f, Low + 1.65f, EMid + 0.155f, 0, 14);
                // Cables hang out of the frames across the floor to the board
                k.Pipes("Exchange_Cables", 0.012f, Ready("Rubber", SurfaceType.Dirt), false, 6, new[] { V(53.7f, Low + 1.95f, 3.2f), V(53.3f, Low + 1.0f, 3.7f), V(52.9f, Low + 0.02f, 4.3f), V(52.6f, Low + 0.02f, 6.3f), V(52.9f, Low + 0.02f, 7.6f), V(52.2f, Low + 0.02f, 8.7f) }, new[] { V(54.2f, Low + 2.9f, 2.6f), V(53.6f, Low + 2.2f, 2.8f), V(53.7f, Low + 1.95f, 3.1f) });
                k.Pipes("Exchange_Cords", 0.007f, Ready("Rubber", SurfaceType.Dirt), false, 5, Enumerable.Range(0, 16).Select(i => { var x = 51.4f + (i / 15f - 0.5f) * 1.5f; var y = i % 4 == 1 ? Rnd(r, 0.72f, 0.95f) : 0.09f; var side = Rnd(r, -0.5f, 0.5f); var l = new List<Vector3> { V(x, Low + y, 9.46f), V(x + side * 0.05f, Low + y - 0.03f, 9.33f), V(x + side * 0.12f, Low + y * 0.55f, 9.24f), V(x + side * 0.2f, Low + 0.06f, 9.16f) }; var c = V(x + side * 0.5f, Low + 0.012f, 8.9f - Rnd(r, 0, 0.35f)); var turn = Rnd(r, 0, 6.28f); var rad = Rnd(r, 0.09f, 0.2f); for (var j = 0; j < 13; j++) l.Add(c + V(Mathf.Cos(turn + j * 0.62f) * rad * (1 + j * 0.05f), 0.002f * (i % 5), Mathf.Sin(turn + j * 0.62f) * rad * (0.8f + j * 0.04f))); return l.ToArray(); }).ToArray()); D("Papers", 49.6f, Low, 7.9f); D("CableSparks", 53.2f, LowCeil, 5.3f); L("BodySeated", 50.3f, Low, 3.9f + 0.02f, 180); L("PapersA", 49.8f, Low + 0.012f, 3.1f, 10, 0.8f); L("PapersB", 52.5f, Low + 0.012f, 7.9f, 70, 0.6f); L("PapersScatter", 51.6f, Low, 7.2f, 40); L("BookSpill", 49.2f, Low, 3.7f, 200, 0.4f); L("RubbleM", 49.0f, Low, 9.1f, 0, 0.6f); L("PlasterSlabs", 50.0f, Low, 6.9f, 130, 0.8f);
                Trail(50.5f, 8.7f, 53.6f, 9.1f, Low, 34); Mark(Blot.Smear, 53.9f, Low + 1.3f, 9.795f, No, 12, 0.24f, 0.31f); Mark(Blot.Spray, 49.1f, Low + 1.4f, 9.795f, No, 0, 1.4f, 1.4f); Mark(Blot.Pool, 50.4f, Low, 3.4f, Dn, 0, 1.2f, 1.1f); foreach (var (x, y, a) in new[] { (49.3f, 0.75f, -12f), (49.55f, 0.5f, 10f) }) Mark(Blot.Hand, x, Low + y, 9.795f, No, a, 0.28f, 0.32f); for (var i = 0; i < 4; i++) Mark((Word)i, 54.245f, Low + 1.35f + i % 2 * 0.5f, 6.25f + i / 2 * 0.62f + Rnd(r, -0.06f, 0.06f), Ea, Rnd(r, -7, 7), 0.5f, 0.7f); Mark(Word.WaterBelow, 48.155f, Low + 1.75f, 3.2f, We, -2, 1.3f); Mark(Word.Arrow, 48.155f, Low + 1.35f, 3.2f, We, 180, 0.8f);
                Dirt("Exchange_Dirt", 48.2f, 54.2f, 1.2f, 9.7f, Low, 220, 46, 20, 74); Cases(50.1f, Low, 8.4f, 0.7f, 24, 3);
            }

            static Material Leaf() => Tint("DeadLeaf", "LinenGrey", new Color(0.42f, 0.27f, 0.13f), SurfaceType.Dirt, 0.12f);
            /// <summary>One leaf of a dead palm: a rib that rises and breaks over, along it narrow leaflets that hang.</summary>
            static void Frond(Shape s, List<Vector3[]> ribs, Material m, System.Random r, Vector3 root, Vector3 dir, float len, float droop)
            {
                const int n = 11; var pts = new Vector3[n + 1]; var p = root; var pitch = Rnd(r, 38, 66); var flat = V(dir.x, 0, dir.z).normalized; var across = Vector3.Cross(Vector3.up, flat); for (var i = 0; i <= n; i++) { pts[i] = p; var a = (pitch - droop * i * i / (n * n) * 2.1f) * Mathf.Deg2Rad; p += (flat * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * (len / n); } ribs.Add(pts);
                for (var i = 2; i <= n; i++) foreach (var e in new[] { -1, 1 }) for (var j = 0; j < 2; j++)
                        {
                            if (r.Next(6) == 0) continue; var at = Vector3.Lerp(pts[i - 1], pts[i], j * 0.5f + 0.25f); var along = (pts[i] - pts[i - 1]).normalized; var l = len * 0.34f * Mathf.Sin(Mathf.PI * Mathf.Clamp(i / (n + 1f), 0.12f, 0.95f)) * Rnd(r, 0.7f, 1.15f); var tip = at + across * (e * l * 0.55f) + along * (l * 0.38f) + Vector3.down * (l * Rnd(r, 0.45f, 0.95f)); var mid = Vector3.Lerp(at, tip, 0.45f) + Vector3.up * (l * 0.1f); var w = along * 0.016f; var nn = Vector3.Cross(tip - at, along).normalized;
                            foreach (var o in new[] { 1, -1 }) { s.Tri(m, at, mid - w, mid + w, nn * o); s.Tri(m, mid - w, mid + w, tip, nn * o); }
                        }
            }
            /// <summary>A dead palm in a white tub, h metres high.</summary>
            static void Palm(float x, float z, float h, int seed)
            {
                var r = new System.Random(seed * 13 + 5); var bark = Ready("Bark", SurfaceType.Wood); Lathe("Palm_Tub", V(x, Low, z), Wood(), SurfaceType.Wood, 8, (0.001f, 0.02f), (0.24f, 0.02f), (0.29f, 0.44f), (0.31f, 0.44f), (0.31f, 0.49f), (0.265f, 0.49f), (0.265f, 0.42f), (0.001f, 0.45f)); var bend = V(Rnd(r, -0.22f, 0.22f), 0, Rnd(r, -0.22f, 0.22f)); var t = h * 0.62f; Vector3 At(float u) => V(x, Low + 0.42f + (t - 0.42f) * u, z) + bend * (u * u);
                k.Pipes("Palm_Stem", 0.045f, bark, false, 7, Enumerable.Range(0, 5).Select(i => At(i / 4f)).ToArray()); Crown(At(1), h * 0.58f, 11 + r.Next(4), r);
            }
            static Material Wood() => Tint("TubPaint", "WhitePaintRuin", new Color(0.55f, 0.55f, 0.50f), SurfaceType.Wood);
            static void Crown(Vector3 top, float len, int n, System.Random r) { var s = new Shape(); var ribs = new List<Vector3[]>(); var m = Leaf(); for (var i = 0; i < n; i++) Frond(s, ribs, m, r, top, Quaternion.Euler(0, i * 360f / n + Rnd(r, -16, 16), 0) * Vector3.forward, len * Rnd(r, 0.7f, 1.05f), Rnd(r, 75, 135)); s.Emit("Palm_Leaves", null, 0); k.Pipes("Palm_Ribs", 0.007f, m, false, 4, ribs.ToArray()); }
            /// <summary>A tub that was knocked over: earth, stem and crown lie along yaw.</summary>
            static void FallenPalm(float x, float z, float yaw, int seed)
            {
                var r = new System.Random(seed); var d = Quaternion.Euler(0, yaw, 0) * Vector3.forward; Lathe("Palm_Earth", V(x, Low - 0.01f, z), k.Surface("FrozenSoil"), null, 12, (0.55f, 0), (0.36f, 0.09f), (0.001f, 0.16f)); for (var i = 0; i < 8; i++) { var a = i * 45f; var q = Quaternion.LookRotation(d) * Quaternion.Euler(0, 0, a); Part(Wood(), V(x, Low + 0.30f, z) - d * 0.25f + q * V(0, 0.27f, 0), V(0.225f, 0.025f, 0.46f), q); } Flush("Palm_Tub_Fallen", false, 0.004f);
                k.Pipes("Palm_Stem", 0.045f, Ready("Bark", SurfaceType.Wood), false, 7, new[] { V(x, Low + 0.26f, z), V(x, Low + 0.24f, z) + d * 0.7f, V(x, Low + 0.32f, z) + d * 1.35f }); Crown(V(x, Low + 0.36f, z) + d * 1.4f, 1.0f, 9, r);
            }
            /// <summary>Dead climbers on a wall: stems that branch upwards, black leaves that never fell. n = out of the wall.</summary>
            static void Climber(Vector3 foot, Vector3 n, float wide, float high, int seed)
            {
                var r = new System.Random(seed * 7 + 3); var right = Vector3.Cross(Vector3.up, n); var runs = new List<Vector3[]>(); var s = new Shape(); var m = Tint("BlackIvy", "LinenGrey", new Color(0.085f, 0.075f, 0.055f), SurfaceType.Dirt, 0.2f); void Grow(float x, float y, float a, int left)
                {
                    var l = new List<Vector3>(); var steps = r.Next(7, 13); for (var i = 0; i < steps && y < high; i++) { l.Add(foot + right * x + Vector3.up * y + n * Rnd(r, 0.012f, 0.05f)); if (i > 1) for (var j = 0; j < 2; j++) { var c = l[^1] + right * Rnd(r, -0.09f, 0.09f) + Vector3.up * Rnd(r, -0.09f, 0.03f) + n * Rnd(r, 0.02f, 0.09f); var q = Quaternion.LookRotation(n) * Quaternion.Euler(Rnd(r, -50, 50), Rnd(r, -50, 50), Rnd(r, 0, 360)); var z = Rnd(r, 0.03f, 0.065f); foreach (var o in new[] { 1, -1 }) { s.Tri(m, c + q * V(-z, 0, 0), c + q * V(0, z * 1.2f, 0), c + q * V(z, 0, 0), q * Vector3.forward * o); s.Tri(m, c + q * V(-z, 0, 0), c + q * V(0, -z * 0.8f, 0), c + q * V(z, 0, 0), q * Vector3.forward * o); } } if (left > 0 && i > 2 && r.Next(3) == 0) Grow(x, y, a + Rnd(r, -55, 55), left - 1); a = Mathf.Clamp(a + Rnd(r, -24, 24), -75, 75); x = Mathf.Clamp(x + Mathf.Sin(a * Mathf.Deg2Rad) * 0.2f, -wide / 2, wide / 2); y += Mathf.Cos(a * Mathf.Deg2Rad) * 0.2f; } if (l.Count > 1) runs.Add(l.ToArray());
                }
                for (var i = 0; i < 4; i++) Grow(Rnd(r, -wide / 3, wide / 3), 0, Rnd(r, -25, 25), 3); k.Pipes("Climber", 0.008f, Ready("Bark", SurfaceType.Wood), false, 4, runs.ToArray()); s.Emit("Climber_Leaves", null, 0);
            }

            /// <summary>x 40.2..57.8, z -7.8..0.85. The last camp in a greenhouse gone wild and frozen: dead palms in two thickets, climbers, two sofas, a bench at the barrel fire (56.6, -0.4; whshell's, 1 m free around it). Green things in tubs, frozen black.</summary>
            static void GardenRoom()
            {
                k.Group("Garden_Dress"); const float n = EMid - 0.15f, s = ESouth + 0.2f;
                P(k.HasProp("SofaTorn") ? "SofaTorn" : "SofaGreen", 45.3f, Low, -5.0f, 8); Tip("SofaGreen", 46.6f, Low, -1.9f, 84, 160, 0, 1, true); D("CandleHeap", 45.2f, Low, -5.9f); if (!L("CampBed", 47.6f, Low, -5.7f, 20)) L("Mattress", 47.6f, Low + 0.01f, -5.7f, 20); L("TinsScatter", 46.4f, Low, -6.0f);
                // The greenhouse went wild, then it froze: two thickets one runs around, more at the walls and before the fire, whose light throws their shadows over everything
                var seed = 0; foreach (var (x, z, h) in new[] { (44.4f, -3.3f, 2.5f), (45.5f, -2.9f, 3.1f), (45.0f, -4.0f, 2.0f), (46.5f, -3.5f, 2.6f), (51.5f, -4.1f, 2.9f), (52.6f, -3.3f, 2.3f), (52.9f, -4.4f, 2.6f), (51.7f, -2.9f, 1.8f), (40.95f, 0.15f, 2.7f), (48.75f, 0.15f, 2.4f), (57.25f, -5.1f, 2.6f), (40.9f, -3.8f, 2.1f), (55.15f, 0.25f, 2.3f), (57.45f, 0.5f, 1.9f), (54.95f, -1.35f, 1.7f) }) Palm(x, z, h, seed++);
                FallenPalm(49.4f, -5.6f, 200, 31); FallenPalm(53.9f, -5.6f, 110, 32); foreach (var (x, z, d, w) in new[] { (42.2f, n, So, 1.6f), (46.2f, n, So, 1.8f), (49.6f, n, So, 1.4f), (53.4f, n, So, 1.8f), (56.4f, n, So, 1.8f) }) Climber(V(x, Low, z), d, w, 3.6f, seed++); Climber(V(EEast - 0.2f, Low, -4.4f), We, 1.6f, 3.7f, seed++); Climber(V(EEast - 0.2f, Low, 0.0f), We, 1.2f, 3.5f, seed++); Climber(V(EWest + 0.2f, Low, -3.8f), Ea, 1.6f, 3.6f, seed++);
                // At the fire; on the potting bench a radio in parts, its aerial goes out of the window
                P("BenchGarden", 54.9f, Low, -0.45f, 84); L("WaterCans", 51.0f, Low, -1.3f, 30); P("SteelDesk", 53.0f, Low, 0.32f, 180, 0.8f); L("OilLamp", 53.5f, Low + 0.63f, 0.3f); k.Pipes("Aerial", 0.004f, mBrass, false, 4, new[] { V(53.0f, Low + 0.7f, 0.2f), V(52.6f, Low + 2.6f, -0.2f), V(51.4f, Low + 3.4f, -3.4f), V(50.2f, Low + 3.0f, -7.2f), V(50.2f, Low + 2.7f, -8.4f) }); for (var i = 0; i < 16; i++) Part(i % 4 == 0 ? mBrass : i % 4 == 1 ? mSteel : i % 4 == 2 ? mGlass : mIron, V(52.35f + i * 0.075f, Low + 0.66f, 0.18f + (i * 7 % 5) * 0.07f), V(0.05f, i % 3 == 0 ? 0.09f : 0.04f, 0.04f), Quaternion.Euler(0, i * 47, 0)); Part(mIron, V(52.75f, Low + 0.74f, 0.42f), V(0.36f, 0.22f, 0.02f), Quaternion.Euler(-20, 6, 0)); Flush("Radio_Parts", false, 0.002f);  L("TeddyBear", 54.75f, Low + 0.45f, -0.75f, 80); L("SuitcaseOpen", 55.4f, Low, -1.8f, 200);
                // Panes that held keep their curtains as rags, the ones the dead came through have lost them
                Wither(L("CurtainLow", 50.2f, Low, s), 0.30f, 0.29f, 0.26f); D("CurtainTornLow", 47.4f, Low, s); D("CurtainTornLow", 55.8f, Low, s); D("CurtainTornLow", EWest + 0.2f, Low, -2, 90); D("SnowIn", 44.6f, Low + 0.8f, s); D("SnowIn", 53f, Low + 0.8f, s); L("SnowFloorA", 48.0f, Low, s, 0, 0.9f); L("SnowFloorA", 55.8f, Low, s);
                // Leaves, statues, pictures
                Wither(Tip("PlantPot", 43.0f, Low, -6.9f, 0, 100, 80), 0.24f, 0.19f, 0.13f); Wither(P("TopiaryCone", 42.0f, Low, 0.3f, 60), 0.26f, 0.19f, 0.12f); P("StatueReader", 47.35f, Low, -0.05f, 172, 0.92f); P("UrnStone", 57.35f, Low, -5.0f, 0, 0.9f);
                Crooked(k.HasProp("PaintingSlashed2") ? "PaintingSlashed2" : "PaintingFalls", 48.95f, Low + 2.0f, n, 180, -11); Crooked("PaintingRiver", 50.0f, Low + 0.45f, n - 0.16f, 180, 4, -14); L("SignGardenRoom", 45.55f, Low + 1.65f, n - 0.005f, 180); L("GarlandRail", 44f, Low + 2.86f, n - 0.13f, 180); Crooked("GarlandRail", 51.5f, Low + 2.5f, n - 0.13f, 180, -20);
                L("RubbleM", 41.0f, Low, -7.0f, 0, 0.7f); L("RubbleL", 57.0f, Low, -7.3f, 40, 0.36f); L("RubbleS", 50.6f, Low, 0.35f, 90); L("PlasterSlabs", 43.0f, Low, -1.6f); L("PlasterSlabs", 50.6f, Low, -6.3f, 200, 0.9f); L("CablesHanging", 49.4f, LowCeil, -2.6f); L("LeavesDrift", 42.4f, Low, -7.3f); L("LeavesDrift", 57.3f, Low, -1.4f, 270); foreach (var x in new[] { 47.4f, 53f }) L("GlassShards", x, Low, s + 0.8f, x * 40);
                L(k.HasProp("BodyGuestManB") ? "BodyGuestManB" : "BodyGuestMan", 48.6f, Low, -5.0f, 40); L(k.HasProp("BodyGuestWomanB") ? "BodyGuestWomanB" : "BodyGuestWoman", 52.3f, Low, -7.0f, 170); L("BodySeated", 43.0f, Low, n - 0.02f + 0.0f, 180); L("BodySheetB", 56.6f, Low, -6.1f, 80); Trail(48.8f, -4.6f, 52.3f, -6.9f, Low, 13); Trail(46.7f, -1.2f, 44.3f, 0.4f, Low, 15); Mark(Blot.Pool, 49.6f, Low, -3.6f, Dn, 60, 1.8f, 1.7f); Mark(Blot.Spray, 50.0f, Low, -3.0f, Dn, 220, 1.6f, 1.6f); Mark(Blot.Spray, 46.3f, Low + 1.5f, n, No, 10, 1.4f, 1.4f); Mark(Hurt.Slide, 43.0f, Low + 1.2f, n, No, -12, 0.35f, 0.55f); Mark(Hurt.ShotsA, 53.8f, Low + 1.6f, n, No, -4, 2, 2); Mark(Hurt.Claws, EEast - 0.2f, Low + 1.5f, 0.3f, Ea, 10, 1.1f, 1.1f); Mark(Hurt.Burn, 56.6f, Low, -0.4f, Dn, 0, 2, 2, 0.8f);
                Mark(Blot.Snow, 44.6f, Low, -6.6f, Dn, 0, 2.8f, 2.6f); Mark(Blot.Snow, 53, Low, -6.5f, Dn, 0, 3.0f, 2.8f); Mark(Blot.Snow, 57, Low, -2.6f, Dn, 270, 2.6f, 2.0f); Mark(Blot.Boots, 44.7f, Low, -5.6f, Dn, 0, 1, 1.2f, 0.9f); Mark(Blot.SootB, 56.7f, Low + 2.0f, n, No, 0, 1.6f, 2.6f); Mark(Word.TheyHear, 40.2f, Low + 1.9f, 0.0f - 0.35f, We, 0, 1.2f);
                Coats(56.3f, Low, -5.6f, 10); Coats(54.0f, Low, -1.35f, 100, 0.9f); Dirt("Garden_Dirt", 40.3f, 57.7f, s, n, Low, 520, 34, 150, 75); Cases(47.9f, Low, -2.0f, 0.9f, 36, 4); Cases(55.0f, Low, -3.7f, 0.6f, 18, 5);
            }
        }
    }
}
