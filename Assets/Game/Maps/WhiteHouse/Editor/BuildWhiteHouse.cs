using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// ZM_WhiteHouse: the house of docs/WHITEHOUSE.md. Everything is built from the numbers here; run it again after any change.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.BuildWhiteHouse.Build -- -hsBake none|nav|draft|final
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.WhiteHouseCheck.BuildAndLook -- -hsBake nav -hsOut dir -hsViews "name:x,y,z,yaw,pitch,fov;..."
    /// Files: .Shell walls, floors, stairs. .Gameplay markers. .Surfaces materials. .Lighting. Dressers write one file each: .House .West .East .Below .Grounds (method of the same name).
    /// +X east, +Z north, metres.
    /// </summary>
    public static partial class BuildWhiteHouse
    {
        // ---- levels: walkable floor and ceiling of each storey
        const float State = 0, StateCeil = 4.8f, Up = 5.4f, UpCeil = 9.2f, Low = -1.2f, LowCeil = 2.8f, Deep = -5.6f, DeepCeil = -2.4f, Roof = 9.6f, WingRoof = 3.2f;
        // ---- the main block, wall centre lines. Outer walls 0.4, inner walls 0.3
        const float XH = 24, ZH = 11, Outer = 0.4f, Inner = 0.3f;
        const float CrossS = -1.5f, CrossN = 2.5f, XWing = 14, XHall = 7;
        // ---- the oval rooms: centre and inner radii
        static readonly Vector3 Blue = new(0, State, -7), Yellow = new(0, Up, -7), Oval = new(-45, Low, -9);
        const float BlueRx = 5.5f, BlueRz = 5.2f, OvalRx = 5.4f, OvalRz = 4.6f;
        // ---- south portico and balcony: half ellipse in front of the bow
        static readonly Vector3 Portico = new(0, 0, -11.2f); const float PortRx = 6.3f, PortRz = 5.6f, ZTerrace = -17.2f, XTerrace = 9.8f;
        // ---- wings
        const float WWest = -62, WEast = -40, WSouth = -13, WNorth = 9, WCorrN = 0, WCorrS = -3.95f, WCorrW = -54;
        const float EWest = 40, EEast = 58, ESouth = -8, ENorth = 10, EMid = 1, EStair = 54.4f, ColS = 3, ColN = 6.5f;
        // ---- lawn
        const float XLawn = 26, ZLawn = -50;

        static MapKit k;

        [MenuItem("Hardscope/Maps/Build White House")]
        public static void Build()
        {
            k = new MapKit("WhiteHouse", "ZM_WhiteHouse") { Borrow = new[] { "Blackridge" } }; var i = k.Info; if (!AssetDatabase.Contains(MonoScript.FromMonoBehaviour(i))) throw new Exception("[HS] this copy does not know its own scripts any more, the scene would be saved without markers. Run WhiteHouseCheck.Repair once"); i.displayName = "White House"; i.ambienceCue = WhAmbience; i.killY = -12;
            i.playArea = new Bounds(new Vector3(-2, 2f, -18.5f), new Vector3(122, 17, 66)); i.minimapRect = new Rect(-64, -52, 124, 68);
            _walls.Clear(); _ovals.Clear(); _parts.Clear();
            Surfaces(); Shell(); Architecture(); Gameplay(); Indoors();
            Ruin(); House(); Upper(); West(); East(); Below(); Grounds();
            var quick = ScenarioRunner.Arg("-hsSpeed", "1") == "1"; Lighting();
            foreach (var c in k.Root.GetComponentsInChildren<Collider>(true)) if (!c.enabled) UnityEngine.Object.DestroyImmediate(c); // props without collision: the navigation counts colliders that are only switched off
            foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { Art + "Materials" })) { var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)); if (m && m.HasProperty("_EmissionColor") && !m.IsKeywordEnabled("_EMISSION") && m.GetColor("_EmissionColor").maxColorComponent > 0) { m.SetColor("_EmissionColor", Color.black); EditorUtility.SetDirty(m); } } // what does not glow says so, land.py asks
            if (quick) Speed(k.Root);
            var bake = ScenarioRunner.Arg("-hsBake", "draft"); Texels(bake == "final");
            // The mirrors of the rooms are taken before the power, else its lamps would shine in every dark floor from the first minute on
            var asleep = new List<Light>(); void Dusk() { foreach (var m in k.Root.GetComponentsInChildren<MapMarker>(true)) if (m.type == MarkerType.ZmPowerLight) foreach (var l in m.GetComponentsInChildren<Light>(true)) if (l.enabled) { l.enabled = false; asleep.Add(l); } } void Dawn() { foreach (var l in asleep) if (l) l.enabled = true; Debug.Log($"[HS] mirrors taken while {asleep.Count} lamps of the power slept"); asleep.Clear(); }
            Lightmapping.bakeStarted += Dusk; Lightmapping.bakeCompleted += Dawn; try { k.Finish(bake); } finally { Lightmapping.bakeStarted -= Dusk; Lightmapping.bakeCompleted -= Dawn; if (asleep.Count > 0) throw new Exception("[HS] the bake ended without waking the lamps of the power"); }
            if (quick && (bake is "draft" or "final")) Sight();
        }
        const string WhAmbience = "amb/wh";

        // ---- one part each for the dressers, in a file of its own
        static partial void House(); static partial void West(); static partial void East(); static partial void Below(); static partial void Grounds();
        static partial void Architecture(); static partial void Texels(bool final); static partial void Nights(ZmEra e);

        // ================================================================ walls with openings
        /// <summary>Way: open. Shut: no hole, a closed door is painted on later. Glass: window, invisible wall in it. Broken: window with its lower sash gone, the undead climb in. Hatch: hole the undead climb in through, nothing above.</summary>
        public enum Gap { Way, Shut, Glass, Broken, Hatch, Breach, Bare }
        public struct Cut { public float C, W, H, Sill; public Gap Kind; /* Shut, and somebody else brings the door */ public bool NoLeaf; public float Top => Sill + H; }
        /// <summary>C = world position of the middle along the wall (or the angle in degrees in an oval room), height above the floor of the wall.</summary>
        static Cut Way(float c, float w = 1.8f, float h = 2.6f) => new() { C = c, W = w, H = h, Kind = Gap.Way };
        static Cut Shut(float c, float w = 1.2f, float h = 2.4f) => new() { C = c, W = w, H = h, Kind = Gap.Shut };
        static Cut Glass(float c, float w = 1.4f, float top = 3.6f, float sill = 0.8f) => new() { C = c, W = w, H = top - sill, Sill = sill, Kind = Gap.Glass };
        static Cut Broken(float c, float w = 1.4f, float top = 3.6f, float sill = 0.8f) => new() { C = c, W = w, H = top - sill, Sill = sill, Kind = Gap.Broken };
        static Cut Hatch(float c, float w = 1.4f, float h = 1.5f, float sill = 0.8f) => new() { C = c, W = w, H = h, Sill = sill, Kind = Gap.Hatch };
        /// <summary>A ragged hole knocked through the wall (nobody gets through, an invisible wall closes it), with the brick showing round it.</summary>
        static Cut Breach(float c, float w, float sill, float h) => new() { C = c, W = w, H = h, Sill = sill, Kind = Gap.Breach };
        /// <summary>The plaster has come off in a ragged patch, 3 cm deep, down to the brick. Only where nothing else is on the wall.</summary>
        static Cut Bare(float c, float w, float y, float h) => new() { C = c, W = w, H = h, Sill = y, Kind = Gap.Bare };
        const float Sash = 1.5f, Bar = 0.09f; // height of the hole in a Broken window, and the frame between it and the pane above

        /// <summary>A wall that has been built, for mouldings, windows and casings to find their openings. Plus = the side towards +z or +x.</summary>
        class Side { public string Name; public bool AlongX; public float At, A, B, Y, H, T; public Material Plus, Minus; public Cut[] Cuts; }
        static readonly List<Side> _walls = new();
        class OvalSide { public string Name; public Vector3 C; public float Rx, Rz, H, T; public Material In, Out; public Cut[] Cuts; }
        static readonly List<OvalSide> _ovals = new();

        static IEnumerable<(float y, float h)> Holes(Cut c) { if (c.Kind is Gap.Shut or Gap.Bare or Gap.Breach) yield break; if (c.Kind != Gap.Broken) { yield return (c.Sill, c.H); yield break; } yield return (c.Sill, Sash); if (c.H > Sash + Bar + 0.2f) yield return (c.Sill + Sash + Bar, c.H - Sash - Bar); }

        /// <summary>Wall along x at z. Openings by world x.</summary>
        static GameObject WX(string n, float z, float x0, float x1, float y, float h, float t, Material north, Material south, params Cut[] cuts) => Straight(n, true, z, x0, x1, y, h, t, north, south, cuts);
        /// <summary>Wall along z at x. Openings by world z.</summary>
        static GameObject WZ(string n, float x, float z0, float z1, float y, float h, float t, Material east, Material west, params Cut[] cuts) => Straight(n, false, x, z0, z1, y, h, t, east, west, cuts);
        static GameObject Straight(string n, bool alongX, float at, float a, float b, float y, float h, float t, Material plus, Material minus, Cut[] cuts)
        {
            _walls.Add(new Side { Name = n, AlongX = alongX, At = at, A = a, B = b, Y = y, H = h, T = t, Plus = plus, Minus = minus, Cuts = cuts });
            foreach (var c in cuts) foreach (var v in Holes(c)) if (c.Kind == Gap.Glass || c.Kind == Gap.Broken && v.y > c.Sill) k.Clip(On(alongX, c.C, y + v.y + v.h / 2, at), alongX ? new Vector3(c.W, v.h, 0.16f) : new Vector3(0.16f, v.h, c.W));
            // Stretches with a ruined piece are built of small cells, what lies between them of plain quads
            GameObject last = null; var from = a; void Run(float p, float q)
            {
                var o = cuts.Where(c => c.C > p && c.C < q).SelectMany(c => Holes(c).Select(v => new Opening(c.C - c.W / 2 - p, v.y, c.W, v.h))).ToArray();
                // Seen walking from a to b the left side is +z for a wall along x and -x for one along z.
                last = k.Wall(n, On(alongX, p, y, at), On(alongX, q, y, at), h, t, alongX ? plus : minus, alongX ? minus : plus, o);
            }
            foreach (var c in cuts.Where(c => c.Kind is Gap.Breach or Gap.Bare).OrderBy(c => c.C))
            {
                float c0 = Mathf.Max(from, c.C - c.W / 2 - 0.55f), c1 = Mathf.Min(b, c.C + c.W / 2 + 0.55f); foreach (var o in cuts) if (o.Kind is not (Gap.Breach or Gap.Bare or Gap.Shut)) { if (o.C < c.C) c0 = Mathf.Max(c0, o.C + o.W / 2 + 0.01f); else c1 = Mathf.Min(c1, o.C - o.W / 2 - 0.01f); }
                if (c0 > from + 0.01f) Run(from, c0); if (c.Kind == Gap.Breach) Blown(n, alongX, at, c0, c1, y, h, t, plus, minus, c); else Crumbled(n, alongX, at, c0, c1, y, h, t, plus, minus, c); from = c1;
            }
            if (from < b - 0.01f) Run(from, b); return last;
        }
        /// <summary>One long wall that runs past several rooms: every stretch (up to 'end') has its own finish on both sides.</summary>
        static void Long(string n, bool alongX, float at, float a, float y, float h, float t, (float end, Material plus, Material minus)[] rooms, params Cut[] cuts)
        {
            var i = 0; foreach (var (end, plus, minus) in rooms) { var a0 = a; Straight($"{n}_{i++}", alongX, at, a0, end, y, h, t, plus, minus, cuts.Where(c => c.C > a0 && c.C < end).ToArray()); a = end; }
        }
        static Vector3 On(bool alongX, float along, float y, float across) => alongX ? new Vector3(along, y, across) : new Vector3(across, y, along);

        // ================================================================ oval rooms
        static Vector3 OnOval(Vector3 c, float rx, float rz, float deg, float y = 0) { var a = deg * Mathf.Deg2Rad; return c + new Vector3(rx * Mathf.Cos(a), y, rz * Mathf.Sin(a)); }
        /// <summary>Out of an oval at an angle, level, length 1.</summary>
        static Vector3 OvalOut(float rx, float rz, float deg) { var a = deg * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a) / rx, 0, Mathf.Sin(a) / rz).normalized; }
        static float YawOf(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        /// <summary>Half the angle, in degrees, that a chord of this width takes at this angle.</summary>
        static float HalfAngle(float rx, float rz, float deg, float width) { var a = deg * Mathf.Deg2Rad; var speed = Mathf.Sqrt(rx * rx * Mathf.Sin(a) * Mathf.Sin(a) + rz * rz * Mathf.Cos(a) * Mathf.Cos(a)); return Mathf.Asin(Mathf.Min(1, width / 2 / speed)) * Mathf.Rad2Deg; }
        /// <summary>The angles at which an oval wall is cut: every opening is one flat chord, the rest is round in steps of about 0.35 m. cut = the opening between this angle and the next, or -1.</summary>
        static List<(float deg, int cut)> Stations(float rx, float rz, Cut[] cuts, float step = 0.35f)
        {
            var open = cuts.Select((c, i) => (c, i, half: HalfAngle(rx, rz, c.C, c.W))).OrderBy(x => x.c.C).ToArray(); var l = new List<(float, int)>();
            void Arc(float a, float b) { var n = Mathf.Max(1, Mathf.RoundToInt((b - a) * Mathf.Deg2Rad * (rx + rz) / 2 / step)); for (var i = 0; i < n; i++) l.Add((Mathf.Lerp(a, b, i / (float)n), -1)); }
            if (open.Length == 0) { Arc(0, 360); l.Add((360, -1)); return l; }
            for (var i = 0; i < open.Length; i++) { var o = open[i]; l.Add((o.c.C - o.half, o.i)); var next = open[(i + 1) % open.Length]; Arc(o.c.C + o.half, next.c.C - next.half + (i == open.Length - 1 ? 360 : 0)); }
            l.Add((open[0].c.C - open[0].half + 360, -1)); return l;
        }
        /// <summary>An oval wall with openings, truly round inside and outside. C of each opening = its angle: 0 east, 90 north.</summary>
        static GameObject OvalWall(string n, Vector3 c, float rx, float rz, float h, float t, Material inside, Material outside, params Cut[] cuts)
        {
            _ovals.Add(new OvalSide { Name = n, C = c, Rx = rx, Rz = rz, H = h, T = t, In = inside, Out = outside, Cuts = cuts });
            var s = new Shape(); var st = Stations(rx, rz, cuts); var run = 0f; var levels = cuts.SelectMany(Holes).SelectMany(v => new[] { v.y, v.y + v.h }).Append(0f).Append(h).Distinct().OrderBy(v => v).ToArray(); // cut at the same heights all round, or the lightmap falls into pieces at every window
            for (var i = 0; i < st.Count - 1; i++)
            {
                var (d0, cut) = st[i]; var d1 = st[i + 1].deg; var flat = cut >= 0; Vector3 a = OnOval(c, rx, rz, d0), b = OnOval(c, rx, rz, d1), n0 = OvalOut(rx, rz, d0), n1 = OvalOut(rx, rz, d1); var len = Vector3.Distance(a, b);
                if (flat) n0 = n1 = Vector3.Cross(Vector3.up, a - b).normalized * -Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, a - b), c - a));
                Vector3 oa = a + (flat ? n0 : Jamb(i, true) ?? n0) * t, ob = b + (flat ? n1 : Jamb(i, false) ?? n1) * t; Vector3? Jamb(int j, bool start) { var other = start ? (j > 0 ? j - 1 : st.Count - 2) : j < st.Count - 2 ? j + 1 : 0; if (st[other].cut < 0) return null; Vector3 p = OnOval(c, rx, rz, st[other].deg), q = OnOval(c, rx, rz, st[other + 1].deg); var m = Vector3.Cross(Vector3.up, q - p).normalized; return Vector3.Dot(m, p - c) > 0 ? m : -m; }
                Vector3 r0 = OvalOut(rx, rz, d0), r1 = OvalOut(rx, rz, d1); void Band(float from, float to) { for (var q = 0; q + 1 < levels.Length; q++) { float y0 = levels[q], y1 = levels[q + 1]; if (y0 < from - 0.001f || y1 > to + 0.001f) continue; Vector3 U(float y) => Vector3.up * y; s.Quad(inside, a + U(y0), b + U(y0), b + U(y1), a + U(y1), -r0, -r1, run, len, y0, y1); s.Quad(outside, oa + U(y0), ob + U(y0), ob + U(y1), oa + U(y1), r0, r1, run, len, y0, y1); } }
                if (!flat) Band(0, h);
                else
                {
                    var o = cuts[cut]; var y = 0f; var u = (b - a).normalized; foreach (var (hy, hh) in Holes(o)) { Band(y, hy); y = hy + hh; void Lie(float at, Vector3 up) => s.Flat(inside, a + Vector3.up * at, b + Vector3.up * at, ob + Vector3.up * at, oa + Vector3.up * at, up); if (hy > 0.01f) Lie(hy, Vector3.up); Lie(hy + hh, Vector3.down); s.Flat(inside, a + Vector3.up * hy, oa + Vector3.up * hy, oa + Vector3.up * y, a + Vector3.up * y, u); s.Flat(inside, b + Vector3.up * hy, ob + Vector3.up * hy, ob + Vector3.up * y, b + Vector3.up * y, -u); }
                    Band(y, h); if (o.Kind == Gap.Glass || o.Kind == Gap.Broken) foreach (var (hy, hh) in Holes(o)) if (o.Kind == Gap.Glass || hy > o.Sill) k.Clip((a + b) / 2 + n0 * t / 2 + Vector3.up * (hy + hh / 2), new Vector3(o.W, hh, 0.16f), YawOf(n0));
                }
                run += len;
            }
            return s.Emit(n, SurfaceType.Plaster);
        }
        /// <summary>Middle of an opening in an oval wall, on the floor, in the middle of the wall's thickness.</summary>
        static Vector3 InOval(Vector3 c, float rx, float rz, float t, float deg) => OnOval(c, rx, rz, deg) + OvalOut(rx, rz, deg) * (t / 2 - 0.04f);
        /// <summary>Oval (or part of one) slab; y of c is not used, top is the walkable height.</summary>
        static GameObject OvalSlab(string n, Vector3 c, float rx, float rz, float top, float thick, Material up, Material under, float a0 = 0, float a1 = 360)
        {
            var s = new Shape(); var m = Mathf.Max(8, Mathf.RoundToInt((a1 - a0) / 7.5f)); c.y = 0; Vector3 mid = c;
            for (var i = 0; i < m; i++)
            {
                float d0 = Mathf.Lerp(a0, a1, i / (float)m), d1 = Mathf.Lerp(a0, a1, (i + 1f) / m); Vector3 a = OnOval(c, rx, rz, d0), b = OnOval(c, rx, rz, d1), T = Vector3.up * top, B = Vector3.up * (top - thick);
                s.Tri(up, mid + T, a + T, b + T, Vector3.up); s.Tri(under, mid + B, a + B, b + B, Vector3.down); s.Quad(under, a + B, b + B, b + T, a + T, OvalOut(rx, rz, d0), OvalOut(rx, rz, d1), 0, Vector3.Distance(a, b), top - thick, top);
            }
            if (a1 - a0 < 359) { Vector3 a = OnOval(c, rx, rz, a0), b = OnOval(c, rx, rz, a1); var side = Vector3.Cross(Vector3.up, a - b).normalized; if (Vector3.Dot(side, OnOval(c, rx, rz, (a0 + a1) / 2) - c) > 0) side = -side; s.Flat(under, a + Vector3.up * (top - thick), b + Vector3.up * (top - thick), b + Vector3.up * top, a + Vector3.up * top, side); }
            return s.Emit(n, k.SurfaceOf(up));
        }

        /// <summary>A mesh of our own: quads that know which way they face, smooth where asked, UVs in metres.</summary>
        class Shape
        {
            readonly List<Vector3> v = new(), n = new(); readonly List<Vector2> uv = new(); readonly List<Material> m = new(); readonly List<List<int>> t = new();
            List<int> Sub(Material x) { var i = m.IndexOf(x); if (i < 0) { i = m.Count; m.Add(x); t.Add(new()); } return t[i]; }
            public int Count => v.Count;
            void Face(Material mat, Vector3[] p, Vector3[] nn, Vector2[] u) { var s = v.Count; v.AddRange(p); n.AddRange(nn); uv.AddRange(u); var turn = Vector3.zero; for (var i = 1; i + 1 < p.Length; i++) turn += Vector3.Cross(p[i] - p[0], p[i + 1] - p[0]); /* all of its triangles: in the middle of a disc the first one is a line, and pans and drums had no bottom */ var up = Vector3.Dot(turn, nn[0] + nn[1] + nn[2]) >= 0; var l = Sub(mat); for (var i = 1; i + 1 < p.Length; i++) { if ((p[i] - p[0]).sqrMagnitude < 1e-9f || (p[i + 1] - p[i]).sqrMagnitude < 1e-9f) continue; if (up) { l.Add(s); l.Add(s + i); l.Add(s + i + 1); } else { l.Add(s); l.Add(s + i + 1); l.Add(s + i); } } }
            /// <summary>Upright quad: a, b at the bottom, c above b, d above a, normals at a and b.</summary>
            public void Quad(Material mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, float u, float len, float y0, float y1) => Face(mat, new[] { a, b, c, d }, new[] { na, nb, nb, na }, new[] { new Vector2(u, y0), new Vector2(u + len, y0), new Vector2(u + len, y1), new Vector2(u, y1) });
            public void Quad(Material mat, Vector3[] p, Vector3[] nn, Vector2[] u) => Face(mat, p, nn, u);
            static Vector2 Planar(Vector3 p, Vector3 n) { float x = Mathf.Abs(n.x), y = Mathf.Abs(n.y), z = Mathf.Abs(n.z); return y >= x && y >= z ? new Vector2(p.x, p.z) : x >= z ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y); }
            public void Flat(Material mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 nn) => Face(mat, new[] { a, b, c, d }, new[] { nn, nn, nn, nn }, new[] { Planar(a, nn), Planar(b, nn), Planar(c, nn), Planar(d, nn) });
            /// <summary>A flat piece of any outline: points that share their corners, and triangles that all look along nn.</summary>
            public void Patch(Material mat, Vector3[] p, int[] tri, Vector3 nn) { var at = v.Count; v.AddRange(p); n.AddRange(p.Select(_ => nn)); uv.AddRange(p.Select(q => Planar(q, nn))); var l = Sub(mat); for (var i = 0; i < tri.Length; i += 3) { int a = tri[i], b = tri[i + 1], c = tri[i + 2]; var up = Vector3.Dot(Vector3.Cross(p[b] - p[a], p[c] - p[a]), nn) >= 0; l.Add(at + a); l.Add(at + (up ? b : c)); l.Add(at + (up ? c : b)); } }
            public void Tri(Material mat, Vector3 a, Vector3 b, Vector3 c, Vector3 nn) => Face(mat, new[] { a, b, c }, new[] { nn, nn, nn }, new[] { Planar(a, nn), Planar(b, nn), Planar(c, nn) });
            /// <summary>lm 0 = lit by probes, for mouldings and other small things.</summary>
            public GameObject Emit(string name, SurfaceType? collide, float lm = 1)
            {
                if (v.Count == 0) return null; var b = new Bounds(v[0], Vector3.zero); foreach (var p in v) b.Encapsulate(p); var o = new Vector3(b.center.x, b.min.y, b.center.z); var mesh = new Mesh { indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.SetVertices(v.Select(p => p - o).ToList()); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.subMeshCount = t.Count; for (var i = 0; i < t.Count; i++) mesh.SetTriangles(t[i], i); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                if (lm > 0) Unwrapping.GenerateSecondaryUVSet(mesh, new UnwrapParam { angleError = 0.08f, areaError = 0.15f, hardAngle = 60, packMargin = 0.012f }); return k.Raw(name, mesh, m.ToArray(), o, collide, lm > 0 ? lm : 1);
            }
        }

        // ================================================================ boxes, slabs, small parts
        static GameObject Floor(string n, float x0, float x1, float z0, float z1, float y, Material top, Material under = null, float t = 0.3f, params Rect[] holes) => k.Slab(n, new Vector3(x0, y, z0), new Vector3(x1, y, z1), t, top, under, holes);
        static Rect Hole(float x0, float x1, float z0, float z1) => Rect.MinMaxRect(x0, z0, x1, z1);
        static GameObject Block(string n, float x0, float x1, float y0, float y1, float z0, float z1, Material m, float chamfer = 0.012f) => k.Box(n, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), m, chamfer);
        static void Clip(float x0, float x1, float y0, float y1, float z0, float z1) => k.Clip(new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0));

        /// <summary>Small boxes are gathered with Part and drawn by Flush as one mesh per material. Call Flush at the end of every room.</summary>
        static readonly Dictionary<Material, List<(Vector3, Vector3, Quaternion)>> _parts = new();
        static void Part(Material m, Vector3 c, Vector3 s, Quaternion? q = null) { if (!_parts.TryGetValue(m, out var l)) _parts[m] = l = new(); l.Add((c, s, q ?? Quaternion.identity)); }
        static void Part(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => Part(m, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0)));
        static void PartOn(Material m, bool alongX, float a0, float a1, float y0, float y1, float c0, float c1) { if (alongX) Part(m, a0, a1, y0, y1, c0, c1); else Part(m, c0, c1, y0, y1, a0, a1); }
        /// <summary>lm 0 = lit by probes: right for mouldings, whose thousands of tiny charts would eat the lightmap.</summary>
        static List<GameObject> Flush(string name, bool collide = false, float chamfer = 0.005f, float lm = 0) { var made = _parts.Select(p => k.Boxes($"{name}_{p.Key.name[2..]}", p.Value, p.Key, chamfer, collide, lm)).ToList(); _parts.Clear(); return made; }

        /// <summary>P_&lt;name&gt; from WhiteHouse/Props, Environment/Props or Blackridge/Props.</summary>
        static GameObject P(string name, float x, float y, float z, float yaw = 0, float scale = 1, bool collide = true) => k.Prop(name, new Vector3(x, y, z), yaw, scale, collide);
        static float Rnd(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
    }
}
