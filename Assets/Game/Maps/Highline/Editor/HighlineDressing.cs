using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Hardscope.EditorTools.HighlineLayout;
using Random = System.Random;

namespace Hardscope.EditorTools
{
    /// <summary>Everything that is not architecture: cover, site clutter, netting, glazing, lamps, marks and signs.</summary>
    public static partial class BuildHighline
    {
        static Random _r = new(1); static void Seed(int s) => _r = new Random(s); static float R(float a, float b) => a + (float)_r.NextDouble() * (b - a);

        // ---------------------------------------------------------------- cover: decides how the map plays, so heights are kept to 1.0-1.1 m (slide, vault) or over 1.9 m (hide)
        static void Stack(float x, float y, float z, float yaw, params string[] props) { foreach (var p in props) { k.Prop(p, V(x, y, z), yaw + R(-3, 3)); y += p switch { "PalletCartons" => 1.52f, "PalletCartonsLow" => 1.18f, "PalletSacks" => 1.01f, "PalletDrums" => 1.03f, "PalletTubs" => 1.09f, "PalletStack" => 1.05f, "Pallet" => 0.15f, _ => 1f }; } }
        static void Cover()
        {
            k.Group("Cover"); Seed(5);
            foreach (var s in Sides)
            {
                // mid deck: something to slide behind every five metres
                k.Prop("BeamStack", V(s * 5.0f, 0, -0.5f), 90 + R(-2, 2)); k.Prop("BigBag", V(s * 4.8f, 0, -4.7f), 8 * s); k.Prop("BigBag", V(s * 5.95f, 0, -4.9f), 24 * s); Stack(s * 3.0f, 0, 2.7f, s * 8, s < 0 ? "PalletCartonsLow" : "BlockPallet");
                // hung deck
                Stack(s * 5.2f, Down, -1.9f, 0, "PalletTubs"); Stack(s * 2.6f, Down, 1.8f, 5, "PalletSacks");
                // south walk
                Stack(s * 7.4f, 0, -13.05f, 0, "PalletStack"); Stack(s * 2.6f, 0, -11.75f, 90, "PalletSacks"); Stack(s * 2.2f, Up, -12.8f, 0, "PalletSacks");
                // north platform
                Stack(s * 3.9f, 0, 12.6f, 0, "PalletTubs");
                // tower floor, north aisle
                Stack(s * 15.2f, 0, 13.9f, 90, "PalletCartons"); k.Prop("Skip", V(s * 18.3f, 0, 11.8f), 12 * s); Stack(s * 21.6f, 0, 14.0f, 90, "PalletDrums"); k.Prop("BeamStack", V(s * 15.9f, 0, 9.0f), 90); k.Prop("BlockPallet", V(s * 21.8f, 0, 9.6f), 90); k.Prop("BlockPallet", V(s * 21.9f, 0, 10.85f), 86);
                // in front of the core
                k.Prop("BoardStack", V(s * 16.2f, 0, 0.2f), 90); Stack(s * 14.5f, 0, -1.5f, 90, "PalletSacks"); Stack(s * 17.7f, 0, 3.1f, 0, "PalletStack", "PalletSacks");
                // south aisle: a site cabin with steps to its roof
                k.Prop("Container20_closed_" + (s < 0 ? "White" : "Grey"), V(s * 22.9f, 0, -9.6f), 90); NoWalk(V(s * 22.9f, 0.9f, -9.6f), V(2.5f, 2.2f, 6.1f)); Stack(s * 20.9f, 0, -8.3f, 90, "PalletStack"); k.Prop("BeamStack", V(s * 17.8f, 0, -10.8f), 90); Stack(s * 15.2f, 0, -9.0f, 90, "PalletDrums"); k.Prop("BigBag", V(s * 14.9f, 0, -14.5f), 10); k.Prop("BigBag", V(s * 16.0f, 0, -14.7f), 40); Stack(s * 18.4f, 0, -15.0f, 90, "PalletCartonsLow");
                // upper floor
                k.Prop("BeamStack", V(s * 17.0f, Up, 10.6f), 90); Stack(s * 16.2f, Up, 3.95f, 0, "PalletStack"); k.Prop("BlockPallet", V(s * 20.6f, Up, 12.55f), 0); k.Prop("Skip", V(s * 23.6f, Up, 8.6f), 20); foreach (var x in new[] { 21.3f, 23.8f }) k.Prop("WallForm", V(s * x, Up, 14.0f), 0);
                // lower floor
                Stack(s * 14.9f, Down, -8.6f, 90, "PalletTubs"); Stack(s * 15.7f, Down, -1.8f, 0, "PalletSacks"); k.Prop("BeamStack", V(s * 21.9f, Down, -9.2f), 90); Stack(s * 23.6f, Down, -13.8f, 90, "PalletDrums");
                // hall
                Stack(s * 28.0f, 0, 7.4f, 0, "PalletCartons"); k.Prop("GlassRack", V(s * 28.5f, 0, -5.6f), 90); Stack(s * 33.2f, 0, -10.9f, 90, "PalletSacks");
            }
            Stack(0, 0, 11.75f, 0, "PalletStack", "PalletDrums"); Stack(0.05f, 0, 10.55f, 0, "PalletStack"); // the climb back to the bridge
        }

        // ---------------------------------------------------------------- helpers
        static readonly List<(Vector3, Vector3, Quaternion)> _bulbs = new(); static readonly List<Vector3[]> _wires = new();
        static Vector3[] Hanging(Vector3 a, Vector3 b, float sag) => Enumerable.Range(0, 13).Select(i => { var t = i / 12f; return Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t)); }).ToArray();
        static void Cable(Vector3 a, Vector3 b, float sag) => _wires.Add(Hanging(a, b, sag));
        /// <summary>A string of site bulbs. Every second one is a baked lamp.</summary>
        static void Festoon(Vector3 a, Vector3 b, int bulbs, float power = 9, float sag = 0.25f, float range = 9)
        {
            Cable(a, b, sag); for (var i = 0; i < bulbs; i++) { var t = (i + 0.5f) / bulbs; var p = Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t)); _wires.Add(new[] { p, p + Vector3.down * 0.12f }); _bulbs.Add((p + Vector3.down * 0.16f, V(0.07f, 0.10f, 0.07f), Yaw(R(0, 90)))); if (i % 2 == 0) k.Lamp("Bulb", p + Vector3.down * 0.3f, new Color(1f, 0.76f, 0.50f), power, range); }
        }
        static void GroundCable(Vector3 a, Vector3 b, float wander) => _wires.Add(Enumerable.Range(0, 21).Select(i => { var t = i / 20f; var o = Vector3.Cross(Vector3.up, (b - a).normalized); return Vector3.Lerp(a, b, t) + o * (wander * Mathf.Sin(t * 8 + wander * 5) * Mathf.Sin(t * Mathf.PI)); }).ToArray());
        /// <summary>Tripod lamp looking along yaw, with its light. Live with shadows, or baked: the shadow mask holds four overlapping lamps, and the sun, the two floods and one work light on each tower floor fill it.</summary>
        static void WorkLight(Vector3 p, float yaw, float power, float range, bool shadows) { k.Prop("WorkLight", p, yaw + 180); var f = Yaw(yaw) * Vector3.forward; k.Lamp("WorkLamp", p + Vector3.up * 2.0f + f * 0.15f, new Color(1f, 0.88f, 0.70f), power, range, shadows ? LightmapBakeType.Mixed : LightmapBakeType.Baked, LightType.Spot, (f + Vector3.down * 0.22f).normalized, 108); }
        /// <summary>Small things that must never be in the way: dropped when they touch something or stand on a marker, and the build says so.</summary>
        static void Loose(string n, Vector3 at, float yaw, float scale = 1)
        {
            var g = k.Prop(n, at, yaw, scale); if (!g) return; Physics.SyncTransforms(); var b = new Bounds(at, Vector3.zero); foreach (var r in g.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); var mine = g.GetComponentsInChildren<Collider>();
            var hit = Physics.OverlapBox(b.center + Vector3.up * 0.05f, Vector3.Max(b.extents * 0.86f - Vector3.up * 0.05f, Vector3.one * 0.03f), Quaternion.identity, Layers.MoveMask, QueryTriggerInteraction.Ignore).FirstOrDefault(c => !mine.Contains(c) && c.transform.root == k.Root); var near = _marks.FirstOrDefault(m => Mathf.Abs(m.y - at.y) < 1.2f && b.SqrDistance(m + Vector3.up * 0.6f) < 0.5f * 0.5f);
            if (hit || near != default) { Debug.Log($"[HS] left out {n} at {at:0.0}: {(hit ? "touches " + hit.name : "on a marker")}"); Object.DestroyImmediate(g); }
        }
        static Vector3[] _marks;

        // ---------------------------------------------------------------- the site
        static void Light()
        {
            // The last fire of the sunset lies along the south horizon and rakes under the slabs; everything else is blue sky and site lamps.
            k.Sun(SunPitch, SunYaw, new Color(1f, 0.68f, 0.42f), 1.7f); k.Sky(Dir + "/Sky/T_Sky_Highline.hdr", SkyTurn, SkyLight); k.Look("Look_Highline");
        }
        static void Dress()
        {
            _bulbs.Clear(); _wires.Clear(); Seed(17); var id = Quaternion.identity; _marks = MapMarker.Find(MarkerType.SpawnAlpha).Concat(MapMarker.Find(MarkerType.SpawnBravo)).Concat(MapMarker.Find(MarkerType.SpawnAny)).Concat(MapMarker.Find(MarkerType.Lane)).Concat(MapMarker.Find(MarkerType.Snipe)).Concat(MapMarker.Find(MarkerType.Flag)).Select(m => m.transform.position).ToArray();
            foreach (var s in Sides)
            {
                k.Group(s < 0 ? "SiteWest" : "SiteEast"); Vector3 P(float x, float y, float z) => V(s * x, y, z); var face = s > 0 ? 90f : -90f; // curtain wall looks to the gap
                // glazing already hung: the storeys below us, the closed half of the lower floor, the outside of the hall
                for (var i = 0; i < 10; i++) { k.Prop("Curtain", P(12.86f, -8f, -14.1f + i * 3.06f), face, 1, false); if (i > 4) k.Prop("Curtain", P(12.9f, Down, 2.6f + (i - 5) * 3.02f), face); }
                for (var i = 0; i < 8; i++) if (i is not (3 or 6)) k.Prop("Curtain", P(34.32f, 0, -12.2f + i * 3.04f), -face);
                k.Prop("Hoist", P(35.5f, 0, -3.6f), -face, 1, false); k.Prop("CoreForm", P((CoreIn + CoreOut) / 2, 0, 0), s > 0 ? 0 : 180);
                // netting on the open sides
                foreach (var z in new[] { -Half + 0.05f, Half - 0.05f }) for (var i = 0; i < 7; i++) { if (i == (z < 0 ? 2 : 4) || i == 1 && z < 0 && s > 0) continue; var x0 = 13.2f + i * 3f; Net(P(x0, 0.02f, z), P(x0 + 3f, 0.02f, z), 2.9f, s * (z < 0 ? 0.2f : -0.2f)); k.Pipe("NetPost", 0.03f, steel, false, P(x0, 0, z), P(x0, 3.1f, z)); }
                for (var i = 0; i < 5; i++) { if (i == 2) continue; var x0 = 13.2f + i * 2.7f; Net(P(x0, Up + 0.02f, Half - 0.02f), P(x0 + 2.7f, Up + 0.02f, Half - 0.02f), 2.4f, -s * 0.24f); k.Pipe("NetPost", 0.03f, steel, false, P(x0, Up, Half - 0.02f), P(x0, Up + 2.6f, Half - 0.02f)); }
                Net(P(ScaffoldX, Up + 0.05f, -13.62f), P(0, Up + 0.05f, -13.62f), 1.9f, s * 0.2f); Net(P(12.8f, 0.05f, -13.62f), P(6.4f, 0.05f, -13.62f), 1.05f, s * 0.1f);
                // reinforcement left standing for the next storey
                foreach (var x in ColumnX) { k.Prop("Starters", P(x, 2.8f, -15.5f), 0); foreach (var z in ColumnZ) k.Prop("Starters", P(x, Up + (x < 14 ? 1.1f : 3.2f), z), 90); } for (var i = 0; i < 4; i++) k.Prop("SlabBars", P(14.6f + i * 3f + (i > 1 ? 4.4f : 0), Up - 0.06f, UpperS), 0);
                // steel props under the fresh slab
                foreach (var (x, z) in new[] { (17.0f, 15.2f), (18.4f, 15.2f), (21.0f, 15.4f), (22.6f, 15.4f), (24.2f, 15.4f), (25.7f, 13.2f) }) { k.Pipes("Shore", 0.03f, steel, false, 8, new[] { P(x, 0, z), P(x, 2.1f, z) }); k.Pipes("Shore", 0.022f, steel, false, 8, new[] { P(x, 2.0f, z), P(x, 3.63f, z) }); k.Boxes("ShorePlate", new[] { (P(x, 0.006f, z), V(0.16f, 0.012f, 0.16f), id), (P(x, 3.64f, z), V(0.16f, 0.012f, 0.16f), id), (P(x, 2.06f, z), V(0.09f, 0.08f, 0.09f), id) }, dark, 0, false); Solid("Shore", P(x, 1.8f, z), V(0.07f, 3.6f, 0.07f), SurfaceType.Metal); }
                // services: concrete pump pipe, risers, conduit along the core
                k.Prop("PumpPipe", P(18.2f, 0, 4.75f), s < 0 ? 0 : 180, 1, false); var back = CoreOut + 0.24f; k.Pipe("Riser", 0.055f, M("PaintRed"), false, P(back, 0, 1.6f), P(back, 3.6f, 1.6f)); k.Pipe("Riser", 0.04f, steel, false, P(back - 0.02f, 0, 1.3f), P(back - 0.02f, 3.6f, 1.3f)); foreach (var z in new[] { 1.3f, 1.6f }) k.Box("Clamp", P(back, 1.9f, z), V(0.14f, 0.05f, 0.16f), dark, 0.004f, null, false);
                k.Pipe("Tray", 0.045f, steel, false, P(13.4f, 3.42f, 7.2f), P(26.3f, 3.42f, 7.2f)); k.Pipe("Duct", 0.17f, steel, false, P(25.3f, 3.35f, 2.4f), P(25.3f, 3.35f, 15.4f)); k.Pipe("LowTray", 0.05f, steel, false, P(13.4f, Down + 3.4f, -11.2f), P(26.3f, Down + 3.4f, -11.2f)); k.Pipe("LowDuct", 0.2f, steel, false, P(25.4f, Down + 3.3f, -15f), P(25.4f, Down + 3.3f, 0.6f));
                // lift doors boarded up
                foreach (var (x, f) in new[] { (CoreIn - 0.19f, 1), (CoreOut + 0.19f, -1) }) foreach (var z in f > 0 ? new[] { 0.5f } : new[] { 0.4f, 3.1f }) { k.Box("LiftBoard", P(x, 1.12f, z), V(0.03f, 2.24f, 1.5f), M("Floor"), 0.004f, null, false); k.Boxes("LiftBar", new[] { 0.5f, 1.1f, 1.75f }.Select(h => (P(x - f * 0.03f, h, z), V(0.04f, 0.10f, 1.7f), id)), planks, 0.004f, false); }

                Clutter(s, P);
                // lamps
                Festoon(P(26.2f, 3.45f, 9.8f), P(13.6f, 3.45f, 9.8f), 6, 7); Festoon(P(17f, 3.45f, 13.4f), P(26.2f, 3.45f, 13.4f), 4, 8); Festoon(P(14f, Down + 3.45f, -8.0f), P(26.2f, Down + 3.45f, -8.0f), 5, 8); Festoon(P(14.0f, Down + 3.4f, -13.4f), P(33.4f, Down + 3.4f, -13.4f), 6, 7); Festoon(P(8.2f, 1.9f, 1.05f), P(13f, 2.3f, 1.05f), 3, 5, 0.15f, 6); foreach (var x in new[] { 8.05f, 13.05f }) k.Pipe("LampPole", 0.02f, steel, false, P(x, 0, 1.05f), P(x, x < 9 ? 1.95f : 2.35f, 1.05f));
                k.Prop("TubeLight", P(21.2f, 2.5f, -2.3f), 90, 1, false); k.Lamp("Passage", P(21.2f, 2.35f, -2.3f), new Color(0.78f, 0.92f, 1f), 9, 7); foreach (var z in new[] { -7.6f, -0.4f, 7.0f, 13.0f }) { var y = z < 2 ? 2.45f : 3.1f; k.Prop("SecurityLight", P(Partition + 0.14f, y, z), s > 0 ? 90 : 270, 1, false); k.Lamp("HallLamp", P(Partition + 0.6f, y - 0.1f, z), new Color(1f, 0.86f, 0.66f), 26, 10, LightmapBakeType.Baked, LightType.Spot, V(s * 0.7f, -1, 0), 125); }
                WorkLight(P(26.02f, 0, -15.3f), -s * 70, 110, 17, true); WorkLight(P(26.0f, Up, 4.4f), -s * 50, 100, 19, false); WorkLight(P(25.6f, Down, -3.4f), s * 200, 70, 14, false); WorkLight(P(14.0f, 0, 14.9f), s * 150, 60, 14, false);
                k.Lamp("CabinLamp", P(21.5f, 2.3f, -10.4f), new Color(1f, 0.72f, 0.42f), 14, 6); k.Prop("WallLamp", P(21.66f, 2.3f, -10.4f), s > 0 ? 270 : 90, 1, false);
            }

            // ---- between the towers
            k.Group("SiteGap"); const float under = 3.75f;
            Festoon(V(-7.8f, -0.75f, 1.6f), V(7.8f, -0.75f, 1.6f), 7, 8, 0.12f, 8); Festoon(V(-ScaffoldX, under, -11.4f), V(ScaffoldX, under, -11.4f), 5, 7, 0.1f, 7); Festoon(V(-ScaffoldX, 6.2f, -13.55f), V(ScaffoldX, 6.2f, -13.55f), 5, 6, 0.3f, 7); Festoon(V(-4.9f, 2.4f, 13.5f), V(4.9f, 2.4f, 13.5f), 5, 6, 0.2f, 7); foreach (var x in new[] { -4.92f, 4.92f }) k.Pipe("LampPole", 0.02f, steel, false, V(x, 0, 13.55f), V(x, 2.45f, 13.55f));
            foreach (var (x, z, tx, tz) in new[] { (-0.9f, -0.9f, -5f, -7f), (0.9f, -0.9f, 5f, -7f), (0.9f, 0.9f, 6f, 7f), (-0.9f, 0.9f, -6f, 7f) }) { var look = Quaternion.LookRotation(V(tx, -11.5f, tz)); var at = V(x * 1.25f, 12.2f, z * 1.25f); k.Box("FloodBody", at, V(0.5f, 0.4f, 0.24f), dark, 0.03f, look, false); k.Box("FloodFace", at + look * V(0, 0, 0.13f), V(0.42f, 0.32f, 0.01f), M("LampWork"), 0, look, false); k.Lamp("Flood", at + look * V(0, 0, 0.3f), new Color(1f, 0.91f, 0.78f), 330, 27, z < 0 ? LightmapBakeType.Mixed : LightmapBakeType.Baked, LightType.Spot, look * Vector3.forward, 96); }
            foreach (var (n, x, y, z, yaw, sc) in new (string, float, float, float, float, float)[]
            {
                ("PowerBox", 1.7f, 0, 1.4f, 210, 1), ("ToolChest", -7.3f, 0, 5.2f, 90, 1), ("BarrelBlue", 7.4f, 0, 5.3f, 20, 1), ("Jerrycan", -7.4f, 0, -5.4f, 40, 1), ("CementBag", -1.9f, 0, 3.8f, 20, 1), ("CementBag", -1.8f, 0.14f, 3.85f, 60, 1), ("PlasticTub", 1.5f, 0, 3.7f, 15, 1), ("CableReel", -7.0f, Down, 4.6f, 70, 0.62f), ("LpgTank", 7.2f, Down, 5.4f, 0, 1), ("LpgTank", 6.8f, Down, 5.5f, 60, 1), ("StorageCart", 0.2f, Down, -2.3f, 90, 1), ("Jerrycan", -4.5f, 0, 9.3f, 80, 1), ("BarrelBlue", 4.5f, 0, 9.3f, 0, 1), ("Pallet", -3.2f, 0, 9.8f, 25, 1), ("TrashBag", 10.4f, 0, -10.1f, 10, 0.8f), ("PlasticTub", -10.4f, 0, -13.1f, 30, 1), ("Pallet", 0.2f, Up, -10.3f, 8, 1), ("HandTruck", -2.9f, 0, -10.0f, 200, 1), ("Pallet", 2.6f, 0, -5.3f, 12, 1)
            }) Loose(n, V(x, y, z), yaw, sc);
            GroundCable(V(1.6f, 0.015f, 1.5f), V(7.9f, 0.015f, 1.4f), 0.35f); GroundCable(V(1.6f, 0.015f, 1.6f), V(-1.5f, 0.015f, -5.9f), 0.5f); Cable(V(-0.9f, 11.9f, 0.9f), V(-13.6f, 8.6f, 10.4f), 0.9f); Cable(V(0.9f, 11.9f, 0.9f), V(13.6f, 8.6f, 10.4f), 0.8f); Cable(V(0.9f, 7.2f, -0.9f), V(ScaffoldX, 6.25f, -13.5f), 0.7f); Cable(V(-ScaffoldX, 6.25f, -13.5f), V(-13.7f, 3.8f, -15.5f), 0.5f); Cable(V(ScaffoldX, 6.25f, -13.5f), V(13.7f, 3.8f, -15.5f), 0.6f);
            Rooms(); Wind(); void Fx(string id, Vector3 at, Vector3 to, float scale, float range = 45) { var f = k.Adopt(new GameObject(id.Replace('/', '_'))).AddComponent<FxAmbient>(); f.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to)); f.id = id; f.scale = scale; f.range = range; }
            Fx("env/sparks", V(-19.6f, Up + 1.2f, 15.2f), Vector3.back, 0.8f); Fx("env/steam", V(25.4f, Down + 3.0f, -15.4f), Vector3.back, 1f); Fx("env/steam", V(-14.5f, 9.3f, -1f), Vector3.up, 1.2f, 60);
            k.Boxes("BulbGlass", _bulbs, bulb, 0.02f, false, 0); foreach (var part in _wires.Select((w, i) => (w, i)).GroupBy(p => p.i / 24)) k.Pipes("Wires", 0.011f, M("Rubber"), false, 5, part.Select(p => p.w).ToArray());
        }

        static void Clutter(int s, System.Func<float, float, float, Vector3> P)
        {
            void Put(string n, float x, float y, float z, float yaw, float scale = 1) => Loose(n, P(x, y, z), s > 0 ? yaw : -yaw, scale);
            Put("RebarBundle", 22.8f, 0, -14.6f, 2); Put("RebarBundle", 33.2f, 0, -6.4f, 88); Put("RebarBundle", 21.9f, Up, 10.9f, 2); Put("SiteToilet", 27.28f, 0, -12.5f, 270); Put("Generator", 28.9f, 0, -12.4f, 0); Put("CableReel", 28.0f, 0, 12.9f, 40, 0.7f); Put("PowerBox", 18.0f, 0, -3.9f, 90); Put("PowerBox", 23.4f, Up, 4.95f, 180); Put("UtilityBox", 26.1f, 0, -5.4f, 270); Put("UtilityBoxSmall", 18.28f, Down, -3.0f, 270);
            Put("ToolChest", 26.0f, 0, 6.6f, 270); Put("PalletTruck", 21.4f, 0, 7.6f, 60); Put("HandTruck", 24.3f, 0, 9.3f, 250); Put("StorageCart", 25.9f, Down, -8.0f, 90); Put("AirconUnit", 25.8f, Down, 0.45f, 180); Put("AirconUnit", 24.75f, Down, 0.45f, 180); Put("FireExtinguisher", 18.2f, 0, -0.75f, 270); Put("FireExtinguisher", 26.25f, 0, 7.6f, 270); Put("WetFloorSign", 24.7f, 0, -4.9f, 70);
            Put("BarrelBlue", 13.8f, 0, 7.4f, 0); Put("BarrelBlue", 25.9f, 0, -7.4f, 40); Put("Barrel", 25.2f, 0, -7.0f, 80); Put("LpgTank", 24.4f, 0, 5.2f, 10); Put("PropaneTank", 24.7f, 0, 4.8f, 60); Put("Jerrycan", 20.4f, 0, 7.1f, 15); Put("CementBag", 17.0f, 0, 13.2f, 80); Put("CementBag", 17.1f, 0.15f, 13.1f, 100); Put("CementBag", 16.6f, 0, 12.6f, 10); Put("PlasticTub", 19.6f, 0, 13.2f, 33); Put("PlasticTub", 25.6f, Up, 9.4f, 12);
            Put("TrashBag", 26.0f, 0, 15.4f, 0); Put("TrashBag", 25.5f, 0, 15.6f, 80); Put("Pallet", 20.4f, 0, 15.2f, 5); Put("Pallet", 25.3f, 0, -0.6f, 80); Put("Pallet", 19.2f, Up, 9.6f, 30); Put("Pallet", 20.6f, Down, -14.6f, 12); Put("MetalStool", 22.9f, 2.6f, -7.4f, 0); Put("Jerrycan", 22.1f, 2.6f, -7.1f, 50);
            Put("Tyre", 26.0f, Down, -1.6f, 0, 0.8f); Put("TrashBag", 13.9f, Down, -14.6f, 40); Put("Barrel", 20.6f, Down, -15.4f, 40); Put("Barrel", 21.3f, Down, -15.3f, 10); Put("LpgTank", 26.1f, Up, 12.0f, 0); Put("BlockPallet", 30.6f, 0, -12.6f, 5);
            GroundCable(P(17.8f, 0.012f, -3.8f), P(25.9f, 0.012f, -15.0f), 0.5f); GroundCable(P(23.6f, Up + 0.012f, 5.3f), P(25.9f, Up + 0.012f, 4.7f), 0.35f); GroundCable(P(25.7f, Down + 0.012f, -3.6f), P(18.5f, Down + 0.012f, -5.0f), 0.4f);
        }

        // ---------------------------------------------------------------- marks, dirt, signs
        /// <summary>Far away nobody sees a stain: the bigger the picture, the further it is drawn.</summary>
        static float Reach(float w, float h) => Mathf.Clamp(Mathf.Max(w, h) * 11, 18, 70);
        static void Ink(string n, float x, float y, float z, float yaw, float w, float h) => k.Decal(D(n), V(x, y + 0.1f, z), Vector3.down, yaw, w, h, 0.35f).drawDistance = Mathf.Min(Reach(w, h), 32);
        static void Hang(string n, Vector3 at, Vector3 into, float w, float h, float depth = 0.3f, float reach = 0) => k.Decal(D(n), at, into, 0, w, h, depth).drawDistance = reach > 0 ? reach : Reach(w, h);
        static Material D(string n) { var m = HighlineAssets.Decal(n); if (!m) throw new System.Exception("no decal " + n); return m; }
        /// <summary>The picture ends inside the plate, or it would show mirrored on the back.</summary>
        static void Sign(string n, Vector3 at, Vector3 face, float w, float h) { k.Box("SignPlate", at, V(w, h, 0.024f), M("PaintWhite"), 0.002f, Quaternion.LookRotation(face), false); Hang(n, at + face * 0.026f, -face, w, h, 0.05f, 42); }
        static void Decals()
        {
            k.Group("Decals"); Seed(23); Vector3 N = Vector3.forward, S = Vector3.back; const float front = CoreIn - 0.17f, rear = CoreOut + 0.17f, wall = Partition;
            foreach (var s in Sides)
            {
                Vector3 inw = V(-s, 0, 0), outw = V(s, 0, 0); float X(float x) => s * x;
                // poured walls of the core: shutter joints on every face, floor numbers, runs of rust and rain
                foreach (var y in new[] { Down + 1f, 1f, 3f, 5f, 7f }) { foreach (var x in new[] { 20.4f, 22.7f }) { Hang("FormMarks", V(X(x), y, CoreZ), S, 4f, 2f); Hang("FormMarks", V(X(x), y, -CoreZ), N, 4f, 2f); } Hang("FormMarks", V(X(front), y, 2.4f), outw, 4f, 2f); Hang("FormMarks", V(X(rear), y, 2.4f), inw, 4f, 2f); if (y > 2.5f) { Hang("FormMarks", V(X(front), y, -2.2f), outw, 4f, 2f); Hang("FormMarks", V(X(rear), y, -2.2f), inw, 4f, 2f); } }
                Hang("Level38", V(X(front), 1.75f, -0.75f), outw, 1.05f, 0.84f); Hang("Level38", V(X(22.9f), 1.75f, CoreZ), S, 1.4f, 1.1f); Hang("Level38", V(X(rear), 1.75f, 1.75f), inw, 1.2f, 0.96f); Hang("Level39", V(X(22.9f), Up + 1.8f, CoreZ), S, 1.5f, 1.2f); Hang("Level37", V(X(front), Down + 1.8f, -2.4f), outw, 1.4f, 1.1f); Hang(s < 0 ? "TowerWest" : "TowerEast", V(X(front), 5.2f, 0), outw, 6.4f, 1.1f);
                foreach (var (x, i) in new[] { (19.3f, 1), (21.8f, 2), (23.3f, 3) }) { Hang("RustRun" + i, V(X(x), 2.4f, -CoreZ), N, 0.6f, 2.4f); Hang("RustRun" + i, V(X(x), 6.2f, CoreZ), S, 0.7f, 2.6f); } foreach (var z in new[] { -3f, 0.4f, 3.2f }) { Hang("RunsDark", V(X(front), 6.8f, z), outw, 2.6f, 2.2f); Hang("RustRun2", V(X(front), 4.6f, z + 0.8f), outw, 0.6f, 2.6f); }
                for (var i = 0; i < 5; i++) { if (i > 0) Hang("WallFoot", V(X(front), 0.42f, -2.8f + i * 1.7f), outw, 1.9f, 0.85f); Hang("WallFoot", V(X(19.4f + i * 1.0f), 0.42f, CoreZ), S, 1.6f, 0.85f); Hang("WallFoot", V(X(wall + 0.1f), 0.42f, -7.4f + i * 2.4f), inw, 2.6f, 0.85f); Hang("WallFoot", V(X(wall - 0.1f), 0.42f, -7f + i * 2.4f), outw, 2.6f, 0.85f); Hang("RunsDark", V(X(wall + 0.1f), 2.9f, -7f + i * 3.6f), inw, 2.4f, 1.5f); }
                // floors
                foreach (var (x, y, z, yaw) in new[] { (17.4f, 0f, 8.6f, 90f), (21.4f, 0f, 12.2f, 0f), (16.4f, 0f, -12.4f, 180f), (18.4f, Up, 8.0f, 90f), (23.4f, Up, 6.4f, 0f), (18.4f, Down, -9.6f, 0f), (30.8f, 0f, 6.4f, 90f) }) Ink(R(0, 1) < 0.5f ? "SetOut1" : "SetOut2", X(x), y, z, yaw + R(-1, 1), 5.4f, 2.7f);
                foreach (var (x, y, z, w) in new[] { (29.6f, 0f, -11.4f, 1.7f), (21.4f, 0f, 7.6f, 1.4f), (16.6f, Down, -5.6f, 1.6f), (25.0f, 0f, -13.2f, 1.6f) }) Ink(R(0, 1) < 0.5f ? "Oil1" : "Oil2", X(x), y, z, R(0, 360), w, w); foreach (var (x, y, z) in new[] { (15.6f, 0f, -7.2f), (23.4f, 0f, 14.6f), (16.0f, Up, 14.2f), (31.6f, 0f, 9.4f) }) k.Decal(D("Cracks"), V(X(x), y + 0.1f, z), Vector3.down, R(0, 360), 2.4f, 2.4f, 0.35f).fadeFactor = 0.4f;
                // painted edges: orange line and words wherever the rail is open
                foreach (var (z, l, y) in new[] { (-6.7f, 2.9f, 0f), (-0.6f, 3.1f, 0f), (2.8f, 1.5f, Up), (-3.8f, 2.4f, Down) }) Ink("LineOrange", X(Edge + 0.55f), y, z, 90, l, 0.34f); Ink("LineOrange", X(15.75f), Up, UpperS + 0.35f, 0, 5.4f, 0.34f); Ink("EdgeText", X(Edge + 1.15f), 0, -6.6f, s * 90, 1.9f, 0.4f); Ink("EdgeText", X(15.6f), Up, UpperS + 0.95f, 180, 1.9f, 0.4f); Ink("Hatch", X(11.8f), 0.0f, -3.7f, 90, 2.6f, 1.6f); Ink("LineOrange", X(DeckX - 0.5f), 0, -3.4f, 90, 4.6f, 0.3f); Ink("Arrow", X(14.6f), 0, 2.2f, -s * 90, 0.7f, 2.1f);
                foreach (var (x, y, z, yaw, l) in new[] { (wall + 0.35f, 0f, -4f, s * 90f, 6f), (wall + 0.35f, 0f, 7f, s * 90f, 5f), (wall - 0.3f, 0f, -3f, -s * 90f, 8f), (21.2f, 0f, 4.85f, 0f, 5.4f), (22.9f, Up, 4.85f, 0f, 2.6f), (18.0f, 0f, 1f, -s * 90f, 6f), (20.0f, Down, -15.6f, 0f, 9f), (20.0f, Down, 0.6f, 180f, 9f) }) Ink("GroundEdge", X(x), y, z, yaw + 180, l, 0.7f);
                // signs
                Sign("SignFall", V(X(Edge + 0.12f), 0.82f, 5.0f), outw, 0.62f, 0.45f); Sign("SignFall", V(X(Edge + 0.12f), 0.82f, -9.6f), outw, 0.62f, 0.45f); Sign("SignFall", V(X(Edge + 0.12f), Up + 0.82f, 6.4f), outw, 0.62f, 0.45f); Sign("SignPlatform", V(X(front - 0.02f), 1.75f, -4.0f), inw, 0.72f, 0.43f); Sign("SignStair", V(X(23.2f), 2.35f, CoreZ + 0.02f), N, 0.8f, 0.31f); Sign("SignStair", V(X(22.9f), 2.1f, -CoreZ - 0.02f), S, 0.8f, 0.31f); Sign("SignRules", V(X(wall + 0.13f), 1.75f, 6.2f), outw, 0.95f, 0.95f); Sign("SignPpe", V(X(wall + 0.13f), 1.75f, 0.6f), outw, 0.95f, 1.04f); Sign("Paper", V(X(wall + 0.12f), 1.55f, 5.4f), outw, 0.34f, 0.47f);
                Sign("Banner", V(X(16.0f), Up - 0.62f, UpperS - 0.04f), S, 4.6f, 1.08f);
            }
            Traces(); Ink("Oil1", -2.4f, 0, -4.4f, 40, 1.4f, 1.4f); foreach (var x in new[] { -1.02f, 1.02f }) Hang("CraneTag", V(x, 2.6f, 0), V(-Mathf.Sign(x), 0, 0), 0.9f, 0.48f, 0.4f);
        }
    }
}
