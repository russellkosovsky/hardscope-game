using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope.EditorTools
{
    /// <summary>What makes one know the house: white stone, pilasters, hoods over the windows, balustrade round the roof, the round portico; inside cornices, panelling, door cases, marble borders.</summary>
    public static partial class BuildWhiteHouse
    {
        static Material mBrass;

        static partial void Architecture()
        {
            mBrass = Own("Brass", SurfaceType.Metal); k.Group("Cases"); Cases(); Mouldings(); Ceilings(); Inlays(); Facade(); Parapets(); Rooftop();
        }

        // ================================================================ inside
        static void Mouldings()
        {
            k.Group("Mouldings"); const float o = 0.2f, i = 0.15f; const Finish G = Finish.Grand, P = Finish.Plain, O = Finish.Office;
            Room("Halls", 0, StateCeil, G, (-XWing + i, CrossS + i), (XWing - i, CrossS + i), (XWing - i, CrossN - i), (XHall - i, CrossN - i), (XHall - i, ZH - o), (-XHall + i, ZH - o), (-XHall + i, CrossN - i), (-XWing + i, CrossN - i));
            Room("Dining", 0, StateCeil, G, -XH + o, -XWing - i, -ZH + o, 1 - i); Room("Red", 0, StateCeil, G, -XWing + i, -6.12f, -ZH + o, CrossS - i); Room("Green", 0, StateCeil, G, 6.12f, XWing - i, -ZH + o, CrossS - i); Room("Ball", 0, StateCeil, G, XWing + i, XH - o, -ZH + o, ZH - o); Room("Blue_Room", StateCeil, G);
            Room("Stair", 0, StateCeil, O, XHall + i, 10.45f, CrossN + i, 3.9f); Room("Centre", Up, UpCeil, P, -20 + i, 20 - i, CrossS + i, CrossN - i); Room("Bedroom", Up, UpCeil, P, 12 + i, 22 - i, -ZH + o, CrossS - i); Room("Dressing", Up, UpCeil, P, 6.12f, 12 - i, -ZH + o, CrossS - i); Room("Nursery", Up, UpCeil, P, -12 + i, -6.12f, -ZH + o, CrossS - i); Room("Yellow_Room", UpCeil, P);
            Room("Press", Low, LowCeil, O, -50 + i, WEast - o, WCorrN + i, WNorth - o); Room("Roosevelt", Low, LowCeil, P, WWest + o, WCorrW - i, -4.1f + i, WNorth - o); Room("Cabinet", Low, LowCeil, P, WWest + o, WCorrW - i, WSouth + o, -4.1f - i); Room("Oval_Office", LowCeil, P);
            Room("Corridor", Low, LowCeil, O, (WCorrW + i, WSouth + o), (-51.02f, WSouth + o), (-51.02f, WCorrS + i), (WEast - o, WCorrS + i), (WEast - o, WCorrN - i), (WCorrW + i, WCorrN - i));
            Room("Cloak", Low, LowCeil, P, EWest + o, 48 - i, EMid + i, ENorth - o); Room("Switch", Low, LowCeil, P, 48 + i, EStair - i, EMid + i, ENorth - o); Room("Garden", Low, LowCeil, P, EWest + o, EEast - o, ESouth + o, EMid - i);
        }
        static void Ceilings()
        {
            k.Group("Ceilings"); const float c = StateCeil; Rib("Rib_Hall", c, -5.9f, 5.9f, 4, 9.6f); Rib("Rib_Hall2", c, -5.5f, 5.5f, 4.4f, 9.2f); for (var x = -12.2f; x < 12; x += 4.9f) Rib("Rib_Cross", c, x, x + 4.6f, -0.6f, 1.6f);
            Rib("Rib_Dining", c, -22.7f, -15.3f, -9.7f, -0.4f); Rib("Rib_Dining2", c, -22.2f, -15.8f, -9.2f, -0.9f); Rib("Rib_Red", c, -12.7f, -7.3f, -9.7f, -2.8f); Rib("Rib_Green", c, 7.3f, 12.7f, -9.7f, -2.8f); foreach (var z in new[] { -7.1f, 0f, 7.1f }) { Rib("Rib_Ball", c, 15.4f, 22.6f, z - 3.1f, z + 3.1f); RibOval("Rib_Ball2", c, new Vector3(19, 0, z), 1.6f, 1.6f); }
            RibOval("Rib_Blue", c, Blue, 4.3f, 4); RibOval("Rib_Blue2", c, Blue, 1.1f, 1.1f); RibOval("Rib_Yellow", UpCeil, Yellow, 4.4f, 4.1f); RibOval("Rib_Oval", LowCeil, Oval, 4.3f, 3.5f); RibOval("Rib_Oval2", LowCeil, Oval, 1.2f, 1.2f);
            // Tiled ceilings of the offices
            foreach (var (x0, x1, z0, z1) in new[] { (-49.85f, -40.2f, 0.15f, 8.8f), (-53.85f, -40.2f, -3.8f, -0.15f) }) { for (var x = x0 + 0.6f; x < x1; x += 1.2f) Part(mTrim, x - 0.012f, x + 0.012f, LowCeil - 0.012f, LowCeil + 0.01f, z0, z1); for (var z = z0 + 0.6f; z < z1; z += 1.2f) Part(mTrim, x0, x1, LowCeil - 0.010f, LowCeil + 0.01f, z - 0.012f, z + 0.012f); }
            Flush("Office_Grid", false, 0);
        }
        /// <summary>A band of black marble round the two halls, two hands from the wall.</summary>
        static void Inlays()
        {
            k.Group("Inlays"); var black = Own("MarbleBlack", SurfaceType.Tile); var s = new Shape(); var o = new[] { (-XWing + 0.15f, CrossS + 0.15f), (XWing - 0.15f, CrossS + 0.15f), (XWing - 0.15f, CrossN - 0.15f), (XHall - 0.15f, CrossN - 0.15f), (XHall - 0.15f, ZH - 0.2f), (-XHall + 0.15f, ZH - 0.2f), (-XHall + 0.15f, CrossN - 0.15f), (-XWing + 0.15f, CrossN - 0.15f) }.Select(p => new Vector3(p.Item1, 0, p.Item2)).ToArray();
            Sweep(s, black, o, true, 0, new[] { (0.62f, 0.002f), (0.62f, 0.004f), (0.38f, 0.004f), (0.38f, 0.002f) }); s.Emit("Marble_Border", null, 0);
        }

        // ================================================================ outside
        static readonly (float, float)[] Entablature = { (0, -0.75f), (0.05f, -0.75f), (0.05f, -0.6f), (0.09f, -0.58f), (0.09f, -0.42f), (0.07f, -0.40f), (0.07f, -0.10f), (0.14f, -0.06f), (0.14f, 0.06f), (0.42f, 0.08f), (0.44f, 0.20f), (0.52f, 0.28f), (0.54f, 0.34f), (0, 0.36f) }, Belt = { (0, 0), (0.05f, 0.01f), (0.05f, 0.16f), (0.1f, 0.2f), (0.1f, 0.25f), (0, 0.28f) }, WingCornice = { (0, -0.35f), (0.03f, -0.35f), (0.03f, -0.12f), (0.16f, -0.08f), (0.2f, 0.02f), (0.2f, 0.06f), (0, 0.08f) }, Cap = { (-0.09f, 0), (-0.09f, 0.05f), (0.09f, 0.05f), (0.09f, 0) };

        /// <summary>Round the main block on the outer faces, with the south portico as a bow. Outside is on the right.</summary>
        static List<Vector3> Outline(float grow, float bow)
        {
            float x = XH + 0.2f + grow, z = ZH + 0.2f + grow; var l = new List<Vector3> { new(-x, 0, z), new(-x, 0, -z) }; float rx = PortRx + bow, rz = PortRz + bow; var a = Mathf.Asin(Mathf.Clamp((z + Portico.z) / rz, 0, 0.9f)) * Mathf.Rad2Deg; for (var i = 0; i <= 24; i++) l.Add(OnOval(Portico, rx, rz, Mathf.Lerp(180 + a, 360 - a, i / 24f))); l.Add(new(x, 0, -z)); l.Add(new(x, 0, z)); return l;
        }
        /// <summary>What an opening wears outside: a stone surround, a sill, over the windows of the state floor a hood, by turns pointed and round.</summary>
        static void Outside(in Frame f, in Cut c, int s, Shape ped, string wall)
        {
            float w = c.W / 2, y0 = c.Sill, y1 = c.Top, face = s * f.H; var door = c.Sill < 0.05f; var hole = c.Kind is Gap.Broken; var state = f.O.y is > -0.5f and < 4; var wide = 0.17f; var d = hole ? 0.03f : 0.05f; if (c.Kind == Gap.Shut) return;
            foreach (var t in new[] { -1, 1 }) Put(f, mOut, t * (w - 0.004f), t * (w + wide), y0, y1, face, face + s * d); Put(f, mOut, -w - wide, w + wide, y1, y1 + wide, face, face + s * (d + 0.002f)); if (!door) { Put(f, mOut, -w - wide - 0.05f, w + wide + 0.05f, y0 - 0.12f, y0 + 0.012f, face, face + s * (hole ? 0.03f : 0.12f)); if (!hole) foreach (var t in new[] { -1, 1 }) Put(f, mOut, t * (w + 0.02f), t * (w + 0.14f), y0 - 0.34f, y0 - 0.12f, face, face + s * 0.09f); }
            if (!state || wall == "Blue_Room") { Put(f, mOut, -w - wide - 0.04f, w + wide + 0.04f, y1 + wide, y1 + wide + 0.07f, face, face + s * (d + 0.08f)); return; }
            foreach (var t in new[] { -1, 1 }) Put(f, mOut, t * (w + 0.03f), t * (w + 0.16f), y1 + wide - 0.16f, y1 + wide + 0.12f, face, face + s * 0.17f); Put(f, mOut, -w - wide - 0.08f, w + wide + 0.08f, y1 + wide + 0.12f, y1 + wide + 0.18f, face, face + s * 0.22f); Pediment(ped, mOut, f, w + wide + 0.12f, y1 + wide + 0.18f, 0.36f, s, 0.24f, Mathf.RoundToInt(Mathf.Abs(f.O.x + f.O.z) / 3.4f) % 2 == 0);
        }

        static void Facade()
        {
            k.Group("Facade"); _pilasters.Clear(); var s = new Shape(); var top = Outline(0, 0.15f); Sweep(s, mOut, top, true, Roof, Entablature.Select(p => (p.Item1, p.Item2)).ToArray(), -1); Teeth(mOut, top, true, Roof - 0.01f, 0.14f, 0.2f, 0.11f, 0.13f, 0.36f, -1); s.Emit("Entablature", null, 0.5f); Flush("Modillions", false, 0);
            // Belt between the storeys and a base, along the walls that people see
            s = new Shape(); foreach (var side in new[] { -1, 1 }) { var line = side < 0 ? new[] { new Vector3(-XH - 0.2f, 0, ZH), new Vector3(-XH - 0.2f, 0, -ZH - 0.2f), new Vector3(-3.9f, 0, -ZH - 0.2f) } : new[] { new Vector3(3.9f, 0, -ZH - 0.2f), new Vector3(XH + 0.2f, 0, -ZH - 0.2f), new Vector3(XH + 0.2f, 0, ZH) }; Sweep(s, mOut, line, false, Up - 0.62f, Belt, -1); }
            s.Emit("Belts", null, 0.5f);
            // Ionic pilasters over both storeys
            foreach (var x in new[] { 6.65f, 9.85f, 13.65f, 17.4f, 20.7f, 23.85f }) foreach (var e in new[] { -1, 1 }) Pilaster(new Frame { O = new Vector3(e * x, 0, -ZH - 0.2f), N = Vector3.back }, 0.6f, Roof - 0.75f); foreach (var e in new[] { -1, 1 }) foreach (var z in new[] { -10.85f, -7.2f, -3.6f, 2.4f, 7, 10.85f }) Pilaster(new Frame { O = new Vector3(e * (XH + 0.2f), z is 2.4f or 7 ? 3.4f : 0, z), N = Vector3.right * e }, 0.6f, Roof - 0.75f);
            var shade = new Shape(); foreach (var (f, w, h) in _pilasters) { var x = w / 2; Hull(shade, f, -x - 0.05f, x + 0.05f, 0, 0.16f, 0.155f); Hull(shade, f, -x + 0.01f, x - 0.01f, 0.16f, h - 0.34f, 0.09f); Hull(shade, f, -x - 0.09f, x + 0.09f, h - 0.34f, h, 0.165f); } _pilasters.Clear();
            Shades("Pilasters", shade, Flush("Pilasters", false, 0.01f, 0.35f));
            // Balustrade round the roof
            Balustrade("Roof_Balustrade", Outline(-0.25f, -0.1f), true, Roof + 0.36f, 0.95f, 2.7f, 0.3f, mOut, p => p.z < 0 && p.x > 13 || p.z < 0 && p.x is > -12.4f and < -9.8f || p.x < -20 && p.z is > 3 and < 6);
        }
        static readonly List<(Frame f, float w, float h)> _pilasters = new();
        /// <summary>Something fine and more than 7 m long is drawn into the moon's four shadow maps in every picture. In its place a plain thing throws the shadow, a little smaller than the fine one so that this does not lie in it; nobody sees it.</summary>
        static void Shades(string n, Shape plain, IEnumerable<GameObject> fine)
        {
            foreach (var r in fine.Where(g => g).SelectMany(g => g.GetComponentsInChildren<MeshRenderer>())) r.shadowCastingMode = ShadowCastingMode.Off; var o = plain.Emit(n + "_Shade", null, 0); if (!o) return;
            o.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly; GameObjectUtility.SetStaticEditorFlags(o, StaticEditorFlags.ContributeGI); Debug.Log($"[HS] {n}: {o.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3} triangles throw its shadow");
        }
        static Material _shade; static Material Shade { get { if (_shade) return _shade; _shade = PropBuilder.Load(Dir("Materials"), "M_H_Shade"); _shade.SetFloat("_Cull", 0); _shade.doubleSidedGI = true; EditorUtility.SetDirty(_shade); return _shade; } }
        /// <summary>The front, the sides and the top of a box on the face of a wall.</summary>
        static void Hull(Shape s, Frame f, float x0, float x1, float y0, float y1, float deep)
        {
            var side = Vector3.Cross(Vector3.up, f.N); Vector3 P(float x, float y, float d) => f.O + side * x + Vector3.up * y + f.N * d; s.Flat(Shade, P(x0, y0, deep), P(x1, y0, deep), P(x1, y1, deep), P(x0, y1, deep), f.N); foreach (var x in new[] { x0, x1 }) s.Flat(Shade, P(x, y0, 0), P(x, y0, deep), P(x, y1, deep), P(x, y1, 0), side); s.Flat(Shade, P(x0, y1, 0), P(x1, y1, 0), P(x1, y1, deep), P(x0, y1, deep), Vector3.up);
        }
        /// <summary>Two upright faces crossing each other: from the side a bar, from above nothing.</summary>
        static void Cross(Shape s, Vector3 foot, Vector3 along, float w, float h) { var side = Vector3.Cross(Vector3.up, along); foreach (var d in new[] { along, side }) { var a = d * w / 2; s.Flat(Shade, foot - a, foot + a, foot + a + Vector3.up * h, foot - a + Vector3.up * h, Vector3.Cross(d, Vector3.up)); } }

        /// <summary>O at its foot on the face of the wall, N out of the wall.</summary>
        static void Pilaster(Frame f, float w, float top)
        {
            var h = top - f.O.y; var x = w / 2; f.H = 0; _pilasters.Add((f, w, h)); Put(f, mOut, -x - 0.06f, x + 0.06f, 0, 0.16f, 0, 0.17f); Put(f, mOut, -x - 0.03f, x + 0.03f, 0.16f, 0.28f, 0, 0.14f); Put(f, mOut, -x, x, 0.28f, h - 0.42f, 0, 0.1f); foreach (var t in new[] { -0.6f, -0.2f, 0.2f, 0.6f }) Put(f, mOut, x * t - 0.03f, x * t + 0.03f, 0.5f, h - 0.62f, 0.1f, 0.112f); Put(f, mOut, -x - 0.02f, x + 0.02f, h - 0.42f, h - 0.36f, 0, 0.13f); foreach (var t in new[] { -1, 1 }) { Put(f, mOut, t * (x - 0.12f), t * (x + 0.1f), h - 0.33f, h - 0.11f, 0, 0.17f); Put(f, mOut, t * (x - 0.06f), t * (x + 0.04f), h - 0.27f, h - 0.17f, 0.17f, 0.19f); } Put(f, mOut, -x + 0.12f, x - 0.12f, h - 0.3f, h - 0.16f, 0, 0.14f); Put(f, mOut, -x - 0.1f, x + 0.1f, h - 0.11f, h, 0, 0.18f);
        }
        /// <summary>Pedestals, turned balusters and a rail along a line.</summary>
        static void Balustrade(string n, List<Vector3> path, bool closed, float y, float h, float bay, float every, Material m, System.Func<Vector3, bool> gone = null)
        {
            if (gone != null) { var parts = Standing(path, closed, gone); for (var i = 0; i < parts.Count; i++) Balustrade($"{n}_{i}", parts[i], false, y, h, bay, every, m); return; }
            var s = new Shape(); Sweep(s, m, path, closed, y, new[] { (-0.13f, 0f), (0.13f, 0f), (0.13f, 0.14f), (-0.13f, 0.14f), (-0.13f, 0f) }); Sweep(s, m, path, closed, y + h - 0.13f, new[] { (-0.12f, 0f), (0.12f, 0f), (0.15f, 0.05f), (0.15f, 0.13f), (-0.15f, 0.13f), (-0.15f, 0.05f), (-0.12f, 0f) }); var rails = s.Emit(n + "_Rails", null, 0.4f); var shade = new Shape(); foreach (var (y0, y1, w) in new[] { (0f, 0.14f, 0.12f), (h - 0.12f, h - 0.01f, 0.13f) }) Sweep(shade, Shade, path, closed, y + y0, new[] { (-w, 0f), (w, 0f), (w, y1 - y0), (-w, y1 - y0), (-w, 0f) });
            var left = 0f; for (var i = 0; i < path.Count - (closed ? 0 : 1); i++)
            {
                var a = path[i]; var b = path[(i + 1) % path.Count]; var len = Vector3.Distance(a, b); var d = (b - a) / len; var q = Quaternion.LookRotation(d); if (len > bay) { var c = Mathf.RoundToInt(len / bay); for (var j = 0; j <= c; j++) { Part(m, a + d * (len * j / c) + Vector3.up * (y + h / 2), new Vector3(0.36f, h + 0.02f, 0.36f), q); Cross(shade, a + d * (len * j / c) + Vector3.up * y, d, 0.36f, h); } }
                for (var t = left; t < len; t += every) { var p = a + d * t + Vector3.up * y; if (len > bay && Mathf.Abs(Mathf.Repeat(t + len / Mathf.RoundToInt(len / bay) / 2, len / Mathf.RoundToInt(len / bay)) - len / Mathf.RoundToInt(len / bay) / 2) < 0.24f) continue; Part(m, p + Vector3.up * 0.21f, new Vector3(0.14f, 0.14f, 0.14f), q); Part(m, p + Vector3.up * (0.14f + (h - 0.27f) * 0.36f), new Vector3(0.16f, (h - 0.27f) * 0.42f, 0.16f), q); Part(m, p + Vector3.up * (h * 0.66f), new Vector3(0.085f, h * 0.42f, 0.085f), q); Cross(shade, p + Vector3.up * 0.14f, d, 0.12f, h - 0.26f); } left = every - Mathf.Repeat(len - left, every);
            }
            Shades(n, shade, Flush(n, false, 0.02f, 0.25f).Append(rails));
        }
        /// <summary>The parts of a line that still stand, looked at every 20 cm.</summary>
        static List<List<Vector3>> Standing(List<Vector3> path, bool closed, System.Func<Vector3, bool> gone)
        {
            var all = new List<List<Vector3>>(); List<Vector3> now = null; var n = path.Count; for (var i = 0; i < (closed ? n : n - 1); i++) { Vector3 a = path[i], b = path[(i + 1) % n]; var steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 0.2f)); for (var j = 0; j <= steps; j++) { var p = Vector3.Lerp(a, b, j / (float)steps); if (gone(p)) { if (now is { Count: > 1 }) all.Add(now); now = null; continue; } now ??= new List<Vector3> { p }; if (now[^1] == p) continue; if (now.Count > 1 && Vector3.Dot((now[^1] - now[^2]).normalized, (p - now[^1]).normalized) > 0.9999f) now[^1] = p; else now.Add(p); } } if (now is { Count: > 1 }) all.Add(now); return all;
        }
        static void Parapets()
        {
            k.Group("Parapets"); void Wing(string n, float x0, float x1, float z0, float z1) { var p = new List<Vector3> { new(x0, 0, z1), new(x0, 0, z0), new(x1, 0, z0), new(x1, 0, z1) }; var s = new Shape(); Sweep(s, mOut, p, true, WingRoof - 0.05f, WingCornice, -1); Sweep(s, mOut, p, true, WingRoof, new[] { (0f, 0f), (0f, 0.6f), (0.06f, 0.62f), (0.06f, 0.7f), (-0.3f, 0.7f), (-0.3f, 0f) }, -1); s.Emit(n + "_Parapet", null, 0.4f); }
            Wing("West", WWest - 0.2f, WEast + 0.2f, WSouth - 0.2f, WNorth + 0.2f); Wing("East", EWest - 0.2f, EEast + 0.2f, ESouth - 0.2f, ENorth + 0.2f); Wing("Theatre", 27.8f, 40.2f, 6.6f, 13.2f);
            var o = new Shape(); var c = Oval; c.y = 0; Sweep(o, mOut, Enumerable.Range(0, 49).Select(i => OnOval(c, OvalRx + Inner, OvalRz + Inner, 215 + i * 3.6f)).ToArray(), false, WingRoof - 0.05f, WingCornice, -1); Sweep(o, mOut, Enumerable.Range(0, 49).Select(i => OnOval(c, OvalRx + Inner, OvalRz + Inner, 215 + i * 3.6f)).ToArray(), false, WingRoof, new[] { (0f, 0f), (0f, 0.6f), (0.06f, 0.62f), (0.06f, 0.7f), (-0.3f, 0.7f), (-0.3f, 0f) }, -1); o.Emit("Oval_Parapet", null, 0.4f);
            // Colonnades: a beam over the columns and a balustrade on the roof
            foreach (var s in new[] { -1, 1 }) { float a = s < 0 ? -40 : XH, b = s < 0 ? -XH : 40; Block("Colonnade_Beam", a + 0.2f, b - 0.2f, LowCeil - 0.35f, LowCeil, ColS - 0.24f, ColS + 0.24f, mOut); var sh = new Shape(); Sweep(sh, mOut, new[] { new Vector3(a + 0.2f, 0, ColS - 0.4f), new Vector3(b - 0.2f, 0, ColS - 0.4f) }, false, WingRoof - 0.05f, WingCornice, -1); sh.Emit("Colonnade_Cornice", null, 0.4f); Balustrade("Colonnade_Balustrade", new List<Vector3> { new(a + 0.4f, 0, ColS - 0.2f), new(b - 0.4f, 0, ColS - 0.2f) }, false, WingRoof, 0.8f, 2.6f, 0.26f, mOut); }
        }
        /// <summary>A low roof behind the balustrade and the four chimneys.</summary>
        static void Rooftop()
        {
            k.Group("Rooftop"); var s = new Shape(); float x0 = XH - 3, z0 = ZH - 2.6f, x1 = XH - 7, z1 = 2.5f, y0 = Roof, y1 = Roof + 1.9f; Vector3 V(float x, float y, float z) => new(x, y, z); foreach (var e in new[] { -1, 1 }) { s.Flat(mRoofing, V(-x0, y0, e * z0), V(x0, y0, e * z0), V(x1, y1, e * z1), V(-x1, y1, e * z1), new Vector3(0, 4, e * 1.4f).normalized); s.Flat(mRoofing, V(e * x0, y0, -z0), V(e * x0, y0, z0), V(e * x1, y1, z1), V(e * x1, y1, -z1), new Vector3(e * 1.4f, 4, 0).normalized); } s.Flat(mRoofing, V(-x1, y1, -z1), V(x1, y1, -z1), V(x1, y1, z1), V(-x1, y1, z1), Vector3.up); s.Emit("Hip_Roof", null, 0.2f);
            foreach (var x in new[] { -15.5f, 15.5f }) foreach (var z in new[] { -4.4f, 4.4f }) { Block("Chimney", x - 1.1f, x + 1.1f, Roof, Roof + 3, z - 0.5f, z + 0.5f, mOut, 0.03f); Block("Chimney_Cap", x - 1.25f, x + 1.25f, Roof + 3, Roof + 3.18f, z - 0.65f, z + 0.65f, mOut, 0.04f); for (var i = -1; i <= 1; i++) Block("Chimney_Pot", x + i * 0.6f - 0.16f, x + i * 0.6f + 0.16f, Roof + 3.18f, Roof + 3.6f, z - 0.16f, z + 0.16f, mOldBrick, 0.03f); }
        }
    }
}
