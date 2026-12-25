using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using static Hardscope.EditorTools.HighlineLayout;

namespace Hardscope.EditorTools
{
    /// <summary>Rooms with a use, left an hour ago with the last hoist: the site office in the west hall, the stores in the east hall, hats and vests behind the north doors, masons on the lower floor, a welder on the hung deck, and something to read at every door.
    /// Models: Tools/maps/highline/rooms.py. Boards and papers: Tools/maps/highline/papers.py. Numbers are for the east side; the west is its mirror image.</summary>
    public static partial class BuildHighline
    {
        const float Wall = Partition + 0.1f, RoofZ = -3.3f; // face of the partition towards the hall; middle of the roof over office and stores, 11 m long and 2.5 m deep

        // ---------------------------------------------------------------- boards and papers: one mesh and one material for all of a room
        enum Kind { Sheet, Plate, Blade } // paper on something; a sign with a thickness; a sign to be read from both sides
        static readonly List<(Vector3 at, Vector3 face, float w, float h, Rect uv, Kind kind)> _boards = new(); static Dictionary<string, Rect> _papers;
        static void Board(string n, Vector3 at, Vector3 face, float w, float h, Kind kind = Kind.Plate)
        {
            _papers ??= File.ReadAllLines(Dir + "/Textures/papers.txt").Select(l => l.Split(' ')).ToDictionary(c => c[0], c => { float I(int i) => int.Parse(c[i]) / 2048f; return new Rect(I(1), 1 - I(2) - I(4), I(3), I(4)); });
            if (!_papers.TryGetValue(n, out var uv)) throw new System.Exception("no paper " + n + ", see Tools/maps/highline/papers.py"); _boards.Add((at, face.normalized, w, h, uv, kind));
        }
        static void Boards()
        {
            var blank = _papers["Blank"]; var m = M("Papers");
            foreach (var room in _boards.GroupBy(b => (Mathf.RoundToInt(b.at.x / 14), Mathf.RoundToInt(b.at.y / 5))))
            {
                var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
                void Quad(Vector3 c, Vector3 right, Vector3 up, Rect r) { var q = v.Count; v.AddRange(new[] { c - right - up, c - right + up, c + right + up, c + right - up }); u.AddRange(new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), new Vector2(r.xMax, r.yMin) }); t.AddRange(new[] { q, q + 1, q + 2, q, q + 2, q + 3 }); }
                foreach (var (at, face, w, h, uv, kind) in room)
                {
                    var right = Vector3.Cross(Vector3.up, -face) * (w / 2); var up = Vector3.up * (h / 2); var d = kind == Kind.Sheet ? 0.003f : 0.011f; Quad(at + face * d, right, up, uv); if (kind == Kind.Sheet) continue;
                    Quad(at - face * d, -right, up, kind == Kind.Blade ? uv : blank); foreach (var s in Sides) { Quad(at + right * s, -face * (d * s), up, blank); Quad(at + up * s, right, -face * (d * s), blank); }
                }
                var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetUVs(0, u); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds(); k.Raw("Boards", mesh, new[] { m }, lm: 0).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            _boards.Clear();
        }
        static void Post(Vector3 foot, float h) => k.Pipe("SignPost", 0.024f, steel, false, foot, foot + Vector3.up * h);

        // ---------------------------------------------------------------- lines: hoses in colour, cable in coils
        static readonly List<Vector3[]> _red = new(), _blue = new();
        static Vector3[] Wind(Vector3 a, Vector3 b, float wander, float turn) => Enumerable.Range(0, 25).Select(i => { var t = i / 24f; return Vector3.Lerp(a, b, t) + Vector3.Cross(Vector3.up, (b - a).normalized) * (wander * Mathf.Sin(t * turn + wander * 7) * Mathf.Sin(t * Mathf.PI)); }).ToArray();
        /// <summary>A coil that lies on the floor, or hangs on a wall when axis is not up.</summary>
        static Vector3[] Coil(Vector3 at, Vector3 axis, float r, int turns, int seed) { var q = Quaternion.FromToRotation(Vector3.up, axis); return Enumerable.Range(0, turns * 14 + 1).Select(i => { var a = i / 14f * Mathf.PI * 2; var rr = r * (0.88f + 0.12f * Mathf.Sin(a * 0.37f + seed)); return at + q * new Vector3(Mathf.Cos(a) * rr + 0.02f * Mathf.Sin(a * 0.21f + seed), 0.012f + 0.010f * (i / 14), Mathf.Sin(a) * rr); }).ToArray(); }

        static void Rooms()
        {
            _boards.Clear(); _red.Clear(); _blue.Clear(); Seed(61); Vector3 N = Vector3.forward, S = Vector3.back;
            foreach (var s in Sides)
            {
                var east = s > 0; k.Group(east ? "Stores" : "Office"); Vector3 P(float x, float y, float z) => V(s * x, y, z); Vector3 outw = V(s, 0, 0), inw = V(-s, 0, 0); float Y(float yaw) => east ? yaw : -yaw;
                void Put(string n, float x, float y, float z, float yaw, float scale = 1) => Loose(n, P(x, y, z), Y(yaw), scale);        // stands on the floor, dropped if in the way
                void Set(string n, float x, float y, float z, float yaw, float scale = 1) => k.Prop(n, P(x, y, z), Y(yaw), scale, false); // on a desk, a shelf, a wall: touches nobody
                // a roof along the wall. Nobody stands on it: it would look over the wall into the south aisle.
                k.Prop(east ? "CanopySheet" : "CanopyTarp", P(Wall, 0, RoofZ), Y(90)); k.Clip(P(28.05f, 4.0f, RoofZ - 0.2f), V(2.6f, 2.2f, 10.8f)); NoWalk(P(27.95f, 3.5f, RoofZ), V(3f, 1.5f, 11.8f));
                var name = east ? "Stores" : "Office"; foreach (var z in new[] { RoofZ - 5.56f, RoofZ + 5.56f }) Board(name, P(27.85f, 2.43f, z), N, 1.9f, 0.356f, Kind.Blade); Board(name, P(29.2f, east ? 2.98f : 3.38f, RoofZ), outw, 3f, 0.5625f);
                if (east) Stores(); else Office();

                // both halls: bulbs from wall to wall, the way in and out
                float[] zs = { 11.4f, 8.0f, 4.7f, 1.4f, -2.0f, -5.4f, -8.8f, -12.2f }; for (var i = 0; i < zs.Length - 1; i++) Garland(P(i % 2 == 0 ? 26.75f : 34.2f, 3.55f, zs[i]), P(i % 2 == 0 ? 34.2f : 26.75f, 3.55f, zs[i + 1]), 7, 0.38f);
                foreach (var (n, z, blade) in new[] { ("N", 11f, 9.72f), ("M", 3.3f, 4.5f), ("S", -10f, -11.32f) }) { Board("Door" + n, P(Wall + 0.012f, 2.72f, z), outw, 1.92f, 0.30f); Board(n, P(Wall + 0.32f, 3.05f, blade), N, 0.52f, 0.52f, Kind.Blade); Board(name, P(Partition - 0.112f, 2.72f, z), inw, 1.76f, 0.33f); }
                foreach (var (n, z, d) in new[] { ("Up39", 15.72f, S), ("Down37", -15.72f, N) }) { Post(P(32.6f, 0, z), 2.35f); Board(n, P(32.6f, 2.05f, z) + d * 0.04f, d, 0.56f, 0.56f); }
                Board("Hoist", P(34.2f, 1.9f, -0.95f), inw, 1.1f, 0.55f); Lay("KeepClear", s * 32.6f, 0, -2.4f, s * 270, 2.4f, 0.6f);

                // behind the north door: nobody goes on without a hat
                k.Group(east ? "GearEast" : "GearWest"); k.Prop("GearHooks", P(23.81f, 0, 11.25f), Y(90)); Board("Gear", P(23.812f, 1.88f, 9.45f), outw, 1.1f, 0.55f); Board("DoorN", P(23.812f, 2.24f, 11.25f), outw, 1.28f, 0.20f); Board("Note4", P(23.803f, 1.36f, 9.2f), outw, 0.21f, 0.297f, Kind.Sheet); Board("Note5", P(23.803f, 1.33f, 9.47f), outw, 0.21f, 0.297f, Kind.Sheet); Board("Note2", P(23.803f, 1.37f, 9.74f), outw, 0.21f, 0.297f, Kind.Sheet);

                // the masons on the lower floor, the way up
                k.Group(east ? "MasonsEast" : "MasonsWest"); k.Prop("BlockRow", P(17.0f, Down, -12.9f), Y(90)); foreach (var (x, y, z, a) in new[] { (18.35f, 0f, -14.2f, 80f), (18.4f, 0.15f, -14.15f, 95f), (18.1f, 0f, -14.75f, 10f) }) Put("CementBag", x, Down + y, z, a);
                Lay("Splash1", s * 17.75f, Down, -12.6f, 40, 1.7f, 1.7f); Lay("Splash2", s * 16.6f, Down, -11.7f, 130, 1.2f, 1.2f); Board("Up38", P(18.312f, Down + 1.95f, -3.7f), inw, 0.5f, 0.5f); Board("Up38", P(28.3f, Down + 1.95f, -12.212f), S, 0.5f, 0.5f); Board("DoorS", P(26.0f, Down + 2.75f, -11.99f), S, 1.0f, 0.156f);
                for (var i = 0; i < 3; i++) k.Pipe("DuctPiece", 0.2f, steel, false, P(20.2f + i * 0.12f, Down + 0.2f + (i == 2 ? 0.35f : 0), i == 2 ? 0.40f : 0.58f - i * 0.41f), P(22.1f + i * 0.10f, Down + 0.2f + (i == 2 ? 0.35f : 0), i == 2 ? 0.40f : 0.58f - i * 0.41f));
                _wires.Add(Coil(P(24.7f, Down, -9.7f), Vector3.up, 0.3f, 6, 3)); _wires.Add(Wind(P(24.7f, Down + 0.012f, -9.4f), P(25.7f, Down + 0.012f, -3.7f), 0.3f, 7));

                // cables along the catwalk and coils on its rail
                k.Group("CatwalkLines"); _wires.Add(Wind(P(13.3f, Down + 0.014f, -0.80f), P(7.4f, Down + 0.014f, -0.72f), 0.06f, 9)); _red.Add(Wind(P(13.3f, Down + 0.012f, -0.90f), P(7.2f, Down + 0.012f, -0.9f), 0.05f, 11)); _wires.Add(Coil(P(9.6f, Down + 0.80f, -0.70f), S, 0.21f, 7, 5)); _blue.Add(Coil(P(11.3f, Down + 0.78f, -2.50f), N, 0.23f, 6, 8));

                void Office()
                {
                    // the plan on the table under a hammer, a flask, the radio; a desk; the jacket somebody forgot
                    k.Prop("PlanTable", P(Wall + 0.03f, 0, 0.72f), Y(90)); Put("PlasticChair", 28.35f, 0, 0.25f, 318); k.Prop("OfficeDesk", P(27.12f, 0, -3.0f), Y(90)); Set("Laptop", 27.05f, 0.79f, -3.05f, 90, 0.8f); Set("DeskLamp", 26.95f, 0.79f, -2.25f, 60, 0.75f); Set("Binder", 27.2f, 0.79f, -3.65f, 70); Set("Binder", 27.16f, 0.82f, -3.62f, 100);
                    Set("PlasticChair", 28.05f, 0, -3.05f, 262); Set("Jacket", 28.05f, 0, -3.05f, 82); Set("WallClock", Wall + 0.03f, 2.2f, -4.35f, 90);
                    k.Prop("MetalRack", P(26.93f, 0, -8.05f), Y(90)); foreach (var (n, y, z, a, c) in new[] { ("BookRow", 1.42f, -8.2f, 90f, 1f), ("BookRow", 0.92f, -7.85f, 90f, 1f), ("CartonOld", 0.44f, -8.2f, 84f, 0.8f), ("CardboardBox", 0.92f, -8.3f, 95f, 0.7f), ("Binder", 1.42f, -7.8f, 100f, 1f), ("Toolbox", 0.44f, -7.8f, 90f, 0.9f) }) Set(n, 26.95f, y, z, a, c); Put("TrashCan", 27.05f, 0, -7.25f, 0);
                    Board("White", P(Wall + 0.012f, 1.72f, -3.05f), outw, 1.44f, 1.08f); Board("Program", P(Wall + 0.012f, 1.66f, -1.42f), outw, 1.5f, 1.0f); Board("PlanB", P(Wall + 0.004f, 1.68f, -5.35f), outw, 1.19f, 0.84f, Kind.Sheet); foreach (var (n, y, z) in new[] { ("Note4", 1.80f, -6.25f), ("Note5", 1.76f, -6.52f), ("Note1", 1.42f, -6.32f) }) Board(n, P(Wall + 0.003f, y, z), outw, 0.21f, 0.297f, Kind.Sheet);
                    // lunch at the north door
                    k.Prop("LunchBench", P(Wall + 0.02f, 0, 8.55f), Y(90), 0.85f); Board("PlanA", P(Wall + 0.012f, 1.72f, 8.35f), outw, 1.7f, 1.2f);
                }
                void Stores()
                {
                    var goods = new[] { new[] { "CardboardBox", "CardboardBox" }, new[] { "PlasticTub", "CratePlastic" }, new[] { "MetalCrateOld" }, new[] { "CartonOld", "Toolbox" }, new[] { "CratePlastic", "CratePlastic", "CratePlastic" }, new[] { "CardboardBox", "Bucket" } }; string[] tags = { "M8", "CableL", "SealL", "BladeL", "PpeL" }; var pick = 0;
                    for (var i = 0; i < 4; i++)
                    {
                        var z = -3.85f + i * 1.17f; k.Prop("SteelShelves", P(26.88f, 0, z), Y(90));
                        foreach (var y in new[] { 0.14f, 0.64f, 1.14f, 1.66f })
                        {
                            var row = goods[pick++ * 5 % goods.Length]; if (pick is 6 or 12) continue; // two boards are empty: somebody was here
                            for (var j = 0; j < row.Length; j++) { var n = row[j]; Set(n, 26.88f, y, z + (j - (row.Length - 1) / 2f) * (row.Length > 2 ? 0.34f : 0.47f) + R(-0.03f, 0.03f), 90 + R(-7, 7), n switch { "PlasticTub" => 0.78f, "MetalCrateOld" => 0.95f, "Bucket" => 0.75f, _ => 0.92f }); }
                            Board(tags[pick % tags.Length], P(27.145f, y - 0.03f, z + R(-0.25f, 0.25f)), outw, 0.17f, 0.048f, Kind.Sheet);
                        }
                    }
                    // the counter: book, lamp, a chair pushed back; crates and long goods along the wall
                    k.Prop("OfficeDesk", P(28.5f, 0, -1.1f), Y(270)); Set("Binder", 28.45f, 0.79f, -1.3f, 285); Set("Clipboard", 28.55f, 0.79f, -0.8f, 250); Set("DeskLamp", 28.35f, 0.79f, -1.85f, 120, 0.75f); Set("RadioOld", 28.45f, 0.79f, -0.35f, 60, 0.6f); Set("PlasticChair", 27.75f, 0, -2.75f, 60);
                    k.Prop("WoodCrateLong", P(27.0f, 0, -7.95f), Y(90)); k.Prop("WoodCrateLong", P(26.98f, 0.46f, -7.9f), Y(87)); Set("Toolbox", 27.0f, 0.92f, -7.7f, 80); Set("HandTruck", 27.05f, 0, -7.05f, 80); Board("Note1", P(Wall + 0.003f, 1.62f, -7.6f), outw, 0.21f, 0.297f, Kind.Sheet); Board("Program", P(Wall + 0.012f, 1.7f, 1.55f), outw, 0.9f, 0.6f); Board("Note2", P(28.985f, 0.55f, -1.4f), outw, 0.21f, 0.297f, Kind.Sheet);
                    k.Prop("LongGoods", P(Wall, 0, 7.05f), Y(90), 0.85f); foreach (var (z, r, i) in new[] { (-5.0f, 0.25f, 1), (-5.62f, 0.22f, 2), (-6.2f, 0.27f, 3) }) (i == 2 ? _red : _wires).Add(Coil(P(Wall + 0.02f, 1.75f, z), outw, r, 7, i));
                    k.Prop("Pallet", P(32.2f, 0, 0.95f), Y(8)); foreach (var (x, y, z, a) in new[] { (31.95f, 0.15f, 0.75f, 5f), (32.45f, 0.15f, 1.1f, 80f), (32.0f, 0.49f, 0.8f, 15f) }) k.Prop("CardboardBox", P(x, y, z), Y(a));
                }
            }

            // ---- the welder's corner on the hung deck; the crates with his brackets on the other side
            k.Group("Welder"); k.Prop("WeldBench", V(-2.9f, Down, -2.86f), 0); k.Prop("WeldScreen", V(-2.9f, Down, -2.93f), 0, 1, false); k.Prop("GasCart", V(-1.45f, Down, -2.5f), 200); k.Prop("BenchVice", V(-3.55f, Down + 0.9f, -2.4f), 180, 1, false); Loose("MetalStool", V(-3.1f, Down, -1.75f), 20); k.Prop("Toolbox", V(-4.05f, Down, -2.45f), 70, 1, false);
            _red.Add(Wind(V(-1.6f, Down + 0.012f, -2.35f), V(-2.6f, Down + 0.012f, -2.0f), 0.25f, 9).Concat(new[] { V(-2.75f, Down + 0.45f, -2.12f), V(-2.72f, Down + 0.93f, -2.25f) }).ToArray()); _blue.Add(Wind(V(-1.5f, Down + 0.012f, -2.3f), V(-2.7f, Down + 0.012f, -1.9f), 0.32f, 8).Concat(new[] { V(-2.84f, Down + 0.45f, -2.1f), V(-2.8f, Down + 0.93f, -2.25f) }).ToArray());
            // read on the way in from both catwalks; a tube over the bench, baked only
            foreach (var s in Sides) { Board("HotWork", V(s * 7.9f, Down + 2.5f, -1.6f), V(s, 0, 0), 1.1f, 0.55f); foreach (var z in new[] { -2.05f, -1.15f }) k.Pipe("SignLine", 0.006f, steel, false, V(s * 7.9f, Down + 2.77f, z), V(s * 7.9f, -0.55f, z)); }
            k.Prop("TubeLight", V(-2.9f, Down + 2.55f, -2.2f), 0, 1, false); foreach (var x in new[] { -3.3f, -2.5f }) k.Pipe("LampLine", 0.006f, steel, false, V(x, Down + 2.57f, -2.2f), V(x, -0.55f, -2.2f)); k.Lamp("BenchLamp", V(-2.9f, Down + 2.42f, -2.15f), new Color(1f, 0.90f, 0.74f), 12, 7);
            k.Prop("WoodCrateLong", V(2.9f, Down, -2.6f), 0); k.Prop("WoodCrateLong", V(2.95f, Down + 0.46f, -2.6f), 3); Post(V(0, Down, 5.88f), 2.3f); Board("Up38", V(0, Down + 2.0f, 5.84f), S, 0.5f, 0.5f);
            // three lines slung under the beams, one of them comes down to him; his lead to the reel
            for (var l = 0; l < 3; l++) for (var i = 0; i < 6; i++) (l == 1 ? _red : _wires).Add(Hanging(V(-7.8f + i * 2.6f, -0.62f, -2.30f - l * 0.09f), V(-5.2f + i * 2.6f, -0.62f, -2.30f - l * 0.09f), 0.10f + 0.03f * ((i * 3 + l * 5) % 4)));
            _wires.Add(new[] { V(-2.6f, -0.62f, -2.3f), V(-2.45f, -1.4f, -2.42f), V(-2.35f, -2.4f, -2.5f), V(-2.3f, Down + 0.6f, -2.3f), V(-2.45f, Down + 0.45f, -2.24f) }); _wires.Add(Wind(V(-2.6f, Down + 0.012f, -2.2f), V(-6.6f, Down + 0.012f, 4.2f), 0.5f, 8));

            k.Group("RoomLines"); foreach (var (runs, m) in new[] { (_red, M("PaintRed")), (_blue, M("Paint_Blue")) }) k.Pipes("Hoses", 0.011f, m, false, 5, runs.ToArray()); Boards();
        }
        /// <summary>Bulbs on a line, without lamps.</summary>
        static void Garland(Vector3 a, Vector3 b, int bulbs, float sag) { Cable(a, b, sag); for (var i = 0; i < bulbs; i++) { var t = (i + 0.5f) / bulbs; var p = Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t)); _wires.Add(new[] { p, p + Vector3.down * 0.12f }); _bulbs.Add((p + Vector3.down * 0.16f, V(0.07f, 0.10f, 0.07f), Yaw(i * 23))); } }
    }
}
