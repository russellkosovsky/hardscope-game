using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>Tools of the architect: mouldings that run round a room and stop at every opening, door cases, sash windows, panelled doors. Walls remember their openings, so all of this finds its place by itself.</summary>
    public static partial class BuildWhiteHouse
    {
        // ================================================================ mouldings
        /// <summary>A moulding along a path. Profile points are (distance from the wall, height), from bottom to top. Inside is on the left of the path; side -1 puts it on the right.</summary>
        static void Sweep(Shape s, Material m, IList<Vector3> path, bool closed, float y, (float d, float h)[] p, int side = 1)
        {
            var n = path.Count; var segs = closed ? n : n - 1; if (segs < 1) return; var dir = new Vector3[segs]; var nor = new Vector3[segs]; for (var i = 0; i < segs; i++) { dir[i] = (path[(i + 1) % n] - path[i]).normalized; nor[i] = Vector3.Cross(dir[i], Vector3.up) * side; }
            (Vector3 miter, Vector3 face) At(int seg, bool end) { var o = end ? seg + 1 : seg - 1; if (closed) o = (o + segs) % segs; if (o < 0 || o >= segs) return (nor[seg], nor[seg]); var dot = Vector3.Dot(nor[seg], nor[o]); var sum = nor[seg] + nor[o]; return (sum / Mathf.Max(0.35f, 1 + dot), dot > 0.88f ? sum.normalized : nor[seg]); }
            var run = 0f;
            for (var i = 0; i < segs; i++)
            {
                var a = path[i]; var b = path[(i + 1) % n]; var len = Vector3.Distance(a, b); var (ma, fa) = At(i, false); var (mb, fb) = At(i, true); var v = 0f;
                for (var j = 0; j + 1 < p.Length; j++)
                {
                    var (d0, h0) = p[j]; var (d1, h1) = p[j + 1]; var l = Mathf.Sqrt((d1 - d0) * (d1 - d0) + (h1 - h0) * (h1 - h0)); if (l < 1e-5f) continue; float across = (h1 - h0) / l, upward = (d0 - d1) / l; Vector3 na = (fa * across + Vector3.up * upward).normalized, nb = (fb * across + Vector3.up * upward).normalized;
                    s.Quad(m, new[] { a + ma * d0 + Vector3.up * (y + h0), b + mb * d0 + Vector3.up * (y + h0), b + mb * d1 + Vector3.up * (y + h1), a + ma * d1 + Vector3.up * (y + h1) }, new[] { na, nb, nb, na }, new[] { new Vector2(run, v), new Vector2(run + len, v), new Vector2(run + len, v + l), new Vector2(run, v + l) }); v += l;
                }
                run += len;
            }
            if (closed) return; foreach (var (at, nn, f) in new[] { (path[0], nor[0], -dir[0]), (path[n - 1], nor[segs - 1], dir[segs - 1]) }) for (var j = 1; j + 1 < p.Length; j++) { Vector3 P(int q) => at + nn * p[q].d + Vector3.up * (y + p[q].h); if (Vector3.Cross(P(j) - P(0), P(j + 1) - P(0)).sqrMagnitude > 1e-10f) s.Tri(m, P(0), P(j), P(j + 1), f); }
        }

        // Profiles: (distance from the wall, height)
        static readonly (float, float)[] SkirtingTall = { (0.028f, 0), (0.028f, 0.17f), (0.022f, 0.18f), (0.02f, 0.2f), (0.008f, 0.225f), (0, 0.225f) }, SkirtingLow = { (0.02f, 0), (0.02f, 0.11f), (0.008f, 0.13f), (0, 0.13f) };
        static readonly (float, float)[] DadoRail = { (0.008f, 0.70f), (0.02f, 0.715f), (0.02f, 0.735f), (0.034f, 0.75f), (0.034f, 0.772f), (0, 0.772f) }, Wainscot = { (0.008f, 0.12f), (0.008f, 0.71f) };
        /// <summary>Cornices hang from the ceiling: height 0 is the ceiling.</summary>
        static readonly (float, float)[] CorniceGrand = { (0, -0.52f), (0.02f, -0.51f), (0.02f, -0.36f), (0.045f, -0.34f), (0.045f, -0.325f), (0.05f, -0.24f), (0.12f, -0.235f), (0.13f, -0.20f), (0.17f, -0.15f), (0.235f, -0.12f), (0.24f, -0.07f), (0.27f, -0.03f), (0.27f, 0) }, CornicePlain = { (0, -0.2f), (0.015f, -0.195f), (0.02f, -0.15f), (0.05f, -0.10f), (0.095f, -0.06f), (0.11f, -0.03f), (0.11f, 0) }, CeilingRib = { (-0.07f, 0), (-0.06f, -0.03f), (-0.025f, -0.035f), (0, -0.055f), (0.025f, -0.035f), (0.06f, -0.03f), (0.07f, 0) };

        /// <summary>Parts of a wall line where something runs unbroken between heights y0 and y1 above the floor. Joined round corners.</summary>
        static List<(List<Vector3> path, bool closed)> Runs(IList<Vector2> room, float y, float y0, float y1, float casing)
        {
            var pieces = new List<List<Vector3>>(); var n = room.Count; var whole = true;
            for (var i = 0; i < n; i++)
            {
                Vector2 a = room[i], b = room[(i + 1) % n]; var ax = Mathf.Abs(a.y - b.y) < 0.001f; float s0 = ax ? a.x : a.y, s1 = ax ? b.x : b.y, at = ax ? a.y : a.x; var fwd = s1 > s0; float lo = Mathf.Min(s0, s1), hi = Mathf.Max(s0, s1); var gaps = new List<(float, float)>();
                foreach (var w in _walls.Where(w => w.AlongX == ax && Mathf.Abs(w.At - at) < w.T / 2 + 0.05f && w.Y - 0.1f < y + 1 && w.Y + w.H > y + 1)) foreach (var c in w.Cuts) { var c0 = w.Y - y + c.Sill; if (c0 < y1 - 0.005f && c0 + c.H > y0 + 0.005f && c.C + c.W / 2 > lo && c.C - c.W / 2 < hi) gaps.Add((c.C - c.W / 2 - casing, c.C + c.W / 2 + casing)); }
                var free = new List<(float, float)>(); var at0 = lo; foreach (var (g0, g1) in gaps.OrderBy(g => g.Item1)) { if (g0 > at0 + 0.02f) free.Add((at0, g0)); at0 = Mathf.Max(at0, g1); } if (hi > at0 + 0.02f) free.Add((at0, hi)); if (gaps.Count > 0) whole = false; if (!fwd) free.Reverse();
                Vector3 P(float s) => ax ? new Vector3(s, 0, at) : new Vector3(at, 0, s);
                foreach (var (f0, f1) in free) { float p0 = fwd ? f0 : f1, p1 = fwd ? f1 : f0; var last = pieces.LastOrDefault(); if (last != null && (last[^1] - P(p0)).sqrMagnitude < 1e-5f) last.Add(P(p1)); else pieces.Add(new List<Vector3> { P(p0), P(p1) }); }
            }
            if (whole) return new() { (room.Select(p => new Vector3(p.x, 0, p.y)).ToList(), true) };
            if (pieces.Count > 1 && (pieces[^1][^1] - pieces[0][0]).sqrMagnitude < 1e-5f) { pieces[^1].AddRange(pieces[0].Skip(1)); pieces.RemoveAt(0); } return pieces.Select(p => (p, false)).ToList();
        }
        /// <summary>The wall is flat where it has an opening, so a moulding above a window follows the chord there and is not swallowed by the wall.</summary>
        static List<(List<Vector3> path, bool closed)> OvalRuns(OvalSide o, float y0, float y1)
        {
            var st = Stations(o.Rx, o.Rz, o.Cuts); Vector3 P(float d) { var v = OnOval(o.C, o.Rx, o.Rz, d); v.y = 0; return v; } bool Gone(int cut) => cut >= 0 && o.Cuts[cut].Kind != Gap.Shut && o.Cuts[cut].Sill < y1 - 0.005f && o.Cuts[cut].Top > y0 + 0.005f;
            if (!st.Any(s => Gone(s.cut))) return new() { (st.Take(st.Count - 1).Select(s => P(s.deg)).ToList(), true) };
            var first = st.FindIndex(s => Gone(s.cut)); var n = st.Count - 1; var all = new List<(List<Vector3>, bool)>(); List<Vector3> now = null; for (var i = 1; i <= n; i++) { var j = (first + i) % n; now ??= new List<Vector3>(); now.Add(P(st[j].deg)); if (Gone(st[j].cut)) { if (now.Count > 1) all.Add((now, false)); now = null; } } return all;
        }

        /// <summary>Takes pieces out of a moulding: about 'share' of its length, in lengths of 0.3 to 1.8 m. The same seed takes the same pieces, so the teeth go with their cornice.</summary>
        static List<(List<Vector3> path, bool closed)> Gnaw(List<(List<Vector3> path, bool closed)> runs, int seed, float share)
        {
            var rng = new System.Random(seed); var all = new List<(List<Vector3>, bool)>(); foreach (var (path, closed) in runs)
            {
                var p = closed ? path.Append(path[0]).ToList() : path; var now = new List<Vector3> { p[0] }; var keep = true; var left = Rnd(rng, 0.6f, 6);
                for (var i = 0; i + 1 < p.Count; i++) { var a = p[i]; var len = Vector3.Distance(a, p[i + 1]); var d = (p[i + 1] - a) / len; var t = 0f; while (len - t > left) { t += left; var at = a + d * t; if (keep) { now.Add(at); if (now.Count > 1) all.Add((now, false)); now = null; } else now = new List<Vector3> { at }; keep = !keep; left = keep ? Rnd(rng, 1.2f, 2.1f / share * 0.9f) : Rnd(rng, 0.3f, 1.8f); } left -= len - t; if (keep) now.Add(p[i + 1]); }
                if (keep && now is { Count: > 1 }) all.Add((now, false));
            }
            foreach (var (path, _) in all) for (var i = path.Count - 1; i > 0; i--) if ((path[i] - path[i - 1]).sqrMagnitude < 1e-6f) path.RemoveAt(i); all.RemoveAll(x => x.Item1.Count < 2); return all;
        }

        public enum Finish { Grand, Plain, Office }
        /// <summary>Skirting, dado, cornice of a room. Points = the inner faces of the walls, counter-clockwise seen from above.</summary>
        static void Room(string n, float y, float ceil, Finish style, params (float x, float z)[] pts) { var p = pts.Select(v => new Vector2(v.x, v.z)).ToList(); Mould(n, y, ceil, style, (y0, y1, c) => Runs(p, y, y0, y1, c)); }
        static void Room(string n, float y, float ceil, Finish style, float x0, float x1, float z0, float z1) => Room(n, y, ceil, style, (x0, z0), (x1, z0), (x1, z1), (x0, z1));
        static void Room(string oval, float ceil, Finish style) { var o = _ovals.First(v => v.Name == oval); Mould(oval, o.C.y, ceil, style, (y0, y1, c) => OvalRuns(o, y0, y1)); }
        static void Mould(string n, float y, float ceil, Finish style, Func<float, float, float, List<(List<Vector3> path, bool closed)>> runs)
        {
            var s = new Shape(); var h = ceil - y; void Run((float d, float h)[] p, float at, float y0, float y1, Material m, float casing = 0.15f) { foreach (var (path, closed) in Gnaw(runs(y0, y1, casing), n.GetHashCode() + (int)(y0 * 10), y0 > 1.5f ? 0.16f : 0.11f)) Sweep(s, m, path, closed, at, p); }
            Run(style == Finish.Grand ? SkirtingTall : SkirtingLow, y, 0.01f, 0.2f, mTrim);
            if (style != Finish.Office) { Run(Wainscot, y, 0.12f, 0.7f, mTrim); Run(DadoRail, y, 0.7f, 0.772f, mTrim); foreach (var (path, closed) in runs(0.2f, 0.75f, 0.15f)) Panels(path, closed, y); }
            Run(style == Finish.Grand ? CorniceGrand : CornicePlain, ceil, h - 0.5f, h, mTrim, 0); if (style == Finish.Grand) foreach (var (path, closed) in Gnaw(runs(h - 0.5f, h, 0), n.GetHashCode() + (int)((h - 0.5f) * 10), 0.16f)) Teeth(mTrim, path, closed, ceil - 0.30f, 0.045f, 0.05f, 0.06f, 0.055f, 0.115f, 1);
            s.Emit(n + "_Mouldings", null, 0); Flush(n + "_Joinery", false, 0);
        }
        /// <summary>Flat frames on the wainscot, one about every metre.</summary>
        static void Panels(List<Vector3> path, bool closed, float y)
        {
            for (var i = 0; i < path.Count - (closed ? 0 : 1); i++)
            {
                var a = path[i]; var b = path[(i + 1) % path.Count]; var len = Vector3.Distance(a, b); if (len < 0.7f) continue; var d = (b - a) / len; var nn = Vector3.Cross(d, Vector3.up); var q = Quaternion.LookRotation(nn); var c = Mathf.Max(1, Mathf.RoundToInt(len / 1.15f)); var w = len / c;
                for (var j = 0; j < c; j++) { var m = a + d * (w * (j + 0.5f)) + Vector3.up * (y + 0.455f) + nn * 0.0085f; float hw = w / 2 - 0.1f, hh = 0.17f; foreach (var s in new[] { -1, 1 }) { Part(mTrim, m + Vector3.up * (s * hh), new Vector3(hw * 2 + 0.028f, 0.028f, 0.009f), q); Part(mTrim, m + d * (s * hw), new Vector3(0.028f, hh * 2, 0.009f), q); } }
            }
        }
        /// <summary>A row of small blocks under a cornice.</summary>
        static void Teeth(Material m, List<Vector3> path, bool closed, float y, float from, float depth, float high, float wide, float every, int side)
        {
            for (var i = 0; i < path.Count - (closed ? 0 : 1); i++) { var a = path[i]; var b = path[(i + 1) % path.Count]; var len = Vector3.Distance(a, b); var d = (b - a) / len; var nn = Vector3.Cross(d, Vector3.up) * side; var q = Quaternion.LookRotation(nn); var c = Mathf.Max(1, Mathf.RoundToInt(len / every)); for (var j = 0; j < c; j++) Part(m, a + d * (len * (j + 0.5f) / c) + nn * (from + depth / 2) + Vector3.up * y, new Vector3(wide, high, depth), q); }
        }
        /// <summary>Plaster rib on a ceiling, a closed rectangle.</summary>
        static void Rib(string n, float ceil, float x0, float x1, float z0, float z1) { var s = new Shape(); Sweep(s, mTrim, new[] { new Vector3(x0, 0, z0), new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), new Vector3(x0, 0, z1) }, true, ceil, CeilingRib); s.Emit(n, null, 0); }
        static void RibOval(string n, float ceil, Vector3 c, float rx, float rz) { var s = new Shape(); c.y = 0; Sweep(s, mTrim, Enumerable.Range(0, 64).Select(i => OnOval(c, rx, rz, i * 5.625f)).ToArray(), true, ceil, CeilingRib); s.Emit(n, null, 0); }

        // ================================================================ openings
        /// <summary>An opening seen from its middle: O on the floor of its wall in the middle of the wall, N towards the Plus side, H half the wall.</summary>
        struct Frame { public Vector3 O, N; public float H; public Vector3 R => Vector3.Cross(Vector3.up, N); }
        static void Put(in Frame f, Material m, float x0, float x1, float y0, float y1, float d0, float d1) => Part(m, f.O + f.R * ((x0 + x1) / 2) + Vector3.up * ((y0 + y1) / 2) + f.N * ((d0 + d1) / 2), new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(d1 - d0)), Quaternion.LookRotation(f.N));
        static System.Random _wear = new(5);
        /// <summary>A piece of joinery as it is now: one in seven is gone, some hang askew.</summary>
        static void Worn(in Frame f, Material m, float x0, float x1, float y0, float y1, float d0, float d1)
        {
            var luck = _wear.NextDouble(); if (luck < 0.10) return; if (luck > 0.17 || y1 - y0 > 1 && luck > 0.18) { Put(f, m, x0, x1, y0, y1, d0, d1); return; }
            var tilt = Rnd(_wear, -7, 7); var q = Quaternion.LookRotation(f.N) * Quaternion.Euler(0, 0, tilt); Part(m, f.O + f.R * ((x0 + x1) / 2) + Vector3.up * ((y0 + y1) / 2 - 0.03f) + f.N * ((d0 + d1) / 2 + Mathf.Sign(d1 - d0) * 0.012f), new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(d1 - d0)), q);
        }
        static IEnumerable<(Frame f, Cut c, Material plus, Material minus, string wall, bool oval)> Openings()
        {
            foreach (var w in _walls) foreach (var c in w.Cuts) yield return (new Frame { O = On(w.AlongX, c.C, w.Y, w.At), N = w.AlongX ? Vector3.forward : Vector3.right, H = w.T / 2 }, c, w.Plus, w.Minus, w.Name, false);
            foreach (var o in _ovals) foreach (var c in o.Cuts) { var half = HalfAngle(o.Rx, o.Rz, c.C, c.W); Vector3 a = OnOval(o.C, o.Rx, o.Rz, c.C - half), b = OnOval(o.C, o.Rx, o.Rz, c.C + half); var nn = Vector3.Cross(b - a, Vector3.down).normalized; if (Vector3.Dot(nn, a - o.C) < 0) nn = -nn; yield return (new Frame { O = (a + b) / 2 + nn * o.T / 2, N = nn, H = o.T / 2 }, c, o.Out, o.In, o.Name, true); }
        }
        static bool Bare(Material m) => m == mOldBrick || m == mBunker || m == mTunnel || m == mConcrete || m == mHedge;

        /// <summary>Linings, architraves, pediments, sills and windows of every opening built so far.</summary>
        static void Cases()
        {
            _wear = new System.Random(5);
            foreach (var g in Openings().Where(o => o.wall != "Hedge" && !(o.c.Kind == Gap.Way && o.c.Sill > 0.5f) && o.c.Kind is not (Gap.Breach or Gap.Bare)).GroupBy(o => (o.f.O.y > 4 ? "Up" : o.f.O.y < -3 ? "Deep" : o.f.O.y < -0.5f ? "Wing" : "State") + (o.f.O.x < -24.5f ? "W" : o.f.O.x < -3.9f ? "A" : o.f.O.x < 3.9f ? "B" : o.f.O.x < 24.5f ? "C" : "E")))
            {
                var glass = new Shape(); var ped = new Shape(); foreach (var (f, c, plus, minus, wall, oval) in g)
                {
                    float w = c.W / 2, y0 = c.Sill, y1 = c.Top, h = f.H; var door = c.Sill < 0.05f; const float l = 0.018f; var bare = Bare(plus) && Bare(minus); var deep = f.O.y < -3; var lining = deep ? mSteel : mTrim;
                    if (c.Kind != Gap.Shut) { foreach (var s in new[] { -1, 1 }) Put(f, lining, s * w, s * (w - l), y0, y1, -h - 0.003f, h + 0.003f); Put(f, lining, -w, w, y1 - l, y1, -h - 0.003f, h + 0.003f); if (!door) Put(f, lining, -w, w, y0, y0 + 0.012f, -h - 0.003f, h + 0.003f); }
                    foreach (var s in new[] { 1, -1 })
                    {
                        var m = s > 0 ? plus : minus; if (m == mOldBrick || m == mHedge || wall == "Hall_E" && s > 0) continue; var face = s * h; var outside = m == mOut; var hole = c.Kind is Gap.Broken or Gap.Hatch; // planks need their room: nothing deeper than 3 cm beside them
                        if (Bare(m)) { foreach (var t in new[] { -1, 1 }) Put(f, mSteel, t * w, t * (w + 0.09f), door ? 0 : y0 - 0.09f, y1 + 0.09f, face, face + s * 0.02f); Put(f, mSteel, -w, w, y1, y1 + 0.09f, face, face + s * 0.02f); if (!door) Put(f, mSteel, -w, w, y0 - 0.09f, y0, face, face + s * 0.02f); continue; }
                        if (outside) { Outside(f, c, s, ped, wall); continue; }
                        var grand = f.O.y is > -0.5f and < 4; var wide = 0.13f; var d = hole ? 0.026f : oval ? 0.06f : 0.04f;
                        foreach (var t in new[] { -1, 1 }) { Worn(f, mTrim, t * (w - 0.004f), t * (w + wide), y0, y1, face, face + s * d); Worn(f, mTrim, t * (w + wide - 0.03f), t * (w + wide), y0, y1 + wide, face, face + s * (d + (hole ? 0.002f : 0.014f))); } Worn(f, mTrim, -w - wide, w + wide, y1, y1 + wide - 0.004f, face, face + s * (d + 0.001f));
                        if (!door) Worn(f, mTrim, -w - wide - 0.03f, w + wide + 0.03f, y0 - 0.05f, y0 + 0.013f, face - s * 0.02f, face + s * (hole ? 0.03f : 0.075f));
                        if (door && grand && c.W > 1.55f) { Worn(f, mTrim, -w - wide, w + wide, y1 + wide, y1 + wide + 0.2f, face, face + s * (d - 0.01f)); Worn(f, mTrim, -w - wide - 0.05f, w + wide + 0.05f, y1 + wide + 0.2f, y1 + wide + 0.25f, face, face + s * (d + 0.07f)); if (_wear.NextDouble() < 0.62) Pediment(ped, mTrim, f, w + wide + 0.09f, y1 + wide + 0.25f, 0.34f, s, d + 0.09f, false); }
                        else if (!hole && !oval) { Worn(f, mTrim, -w - wide - 0.03f, w + wide + 0.03f, y1 + wide - 0.004f, y1 + wide + 0.04f, face, face + s * (d + 0.04f)); }
                    }
                    if (c.Kind is Gap.Glass or Gap.Broken) { var big = c.H > 3 || c.Sill < 0.2f; Window(f, w, y0, y1, big ? 5 : 4, c.Kind == Gap.Broken, glass); }
                    if (c.Kind == Gap.Shut && !c.NoLeaf) foreach (var s in new[] { 1, -1 }) { var m = s > 0 ? plus : minus; if (m == mOldBrick || m == mOut || wall == "Hall_E" && s > 0) continue; var yaw = YawOf(f.N * s); var n2 = c.W > 1.55f ? 2 : 1; for (var q = 0; q < n2; q++) { var e = n2 == 1 ? 0 : q * 2 - 1; var g0 = k.Prop("DoorLeafMahogany", f.O + f.N * (s * h) + Vector3.Cross(Vector3.up, f.N * s) * (e * w / 2), yaw + (e > 0 ? 180 : 0), 1, false); g0.name = "Shut_Door"; g0.transform.localScale = new Vector3(c.W / n2 - 0.006f, (y1 - 0.01f) / 2.6f, 1); } }
                }
                ped.Emit($"Pediments_{g.Key}", null, 0); var pane = glass.Emit($"Glass_{g.Key}", null, 0); if (pane) { pane.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; UnityEditor.GameObjectUtility.SetStaticEditorFlags(pane, UnityEditor.StaticEditorFlags.BatchingStatic | UnityEditor.StaticEditorFlags.OccludeeStatic); } Flush($"Cases_{g.Key}", false, 0);
            }
        }
        /// <summary>Triangle, or a flat arch, over a door or window.</summary>
        static void Pediment(Shape sh, Material m, in Frame f, float half, float y, float high, int s, float deep, bool round)
        {
            var o = f.O; var r = f.R; var nn = f.N * s; var h = f.H; Vector3 P(float x, float up, float d) => o + r * x + Vector3.up * (y + up) + nn * (h + d); var top = new List<Vector2>(); if (round) for (var i = 0; i <= 10; i++) { var t = i / 10f * 2 - 1; top.Add(new Vector2(t * half, high * (1 - t * t) * 0.92f + 0.05f)); } else { top.Add(new Vector2(-half, 0.05f)); top.Add(new Vector2(0, high)); top.Add(new Vector2(half, 0.05f)); }
            // The sloping cornice, 7 cm thick, stands out; the field behind it lies back.
            for (var i = 0; i + 1 < top.Count; i++) { Vector2 a = top[i], b = top[i + 1]; const float t = 0.07f; var up = Vector3.Cross(P(b.x, b.y, 0) - P(a.x, a.y, 0), nn).normalized; if (up.y < 0) up = -up; sh.Flat(m, P(a.x, a.y - t, deep), P(b.x, b.y - t, deep), P(b.x, b.y, deep), P(a.x, a.y, deep), nn); sh.Flat(m, P(a.x, a.y, 0), P(b.x, b.y, 0), P(b.x, b.y, deep), P(a.x, a.y, deep), up); sh.Flat(m, P(a.x, a.y - t, 0.02f), P(b.x, b.y - t, 0.02f), P(b.x, b.y - t, deep), P(a.x, a.y - t, deep), -up); sh.Flat(m, P(a.x, 0, 0.02f), P(b.x, 0, 0.02f), P(b.x, Mathf.Max(0.001f, b.y - t), 0.02f), P(a.x, Mathf.Max(0.001f, a.y - t), 0.02f), nn); }
            foreach (var e in new[] { -1, 1 }) sh.Flat(m, P(e * half, 0, 0), P(e * half, 0, deep), P(e * half, 0.05f, deep), P(e * half, 0.05f, 0), r * e);
        }
        /// <summary>Two sashes with glazing bars, three weeks after the end: panes gone or in splinters, bars broken out, some windows torn out whole, some boarded up. The lower sash of a 'broken' one is always missing: there the undead climb in, and planks need the room.</summary>
        static void Window(in Frame f, float w, float y0, float y1, int rows, bool broken, Shape glass)
        {
            var rng = new System.Random(Mathf.RoundToInt(f.O.x * 23 + f.O.z * 5 + f.O.y * 41)); const float t = 0.05f; var fr = f; float x0 = -w + 0.018f, x1 = w - 0.018f; void Bit(float a, float b, float c, float d, float deep, float turn = 0) => Part(mTrim, fr.O + fr.R * ((a + b) / 2) + Vector3.up * ((c + d) / 2), new Vector3(b - a, d - c, deep), Quaternion.LookRotation(fr.N) * Quaternion.Euler(0, 0, turn));
            var lo = broken ? y0 + Sash : y0 + 0.01f; var mid = broken ? y0 + Sash + Bar : (y0 + y1) / 2; Bit(x0, x0 + t, lo, y1, 0.07f); Bit(x1 - t, x1, lo, y1, 0.07f); Bit(x0, x1, y1 - t, y1, 0.07f); if (broken) Bit(x0, x1, lo + 0.004f, mid, 0.09f); else Bit(x0, x1, lo, lo + 0.08f, 0.07f);
            var fate = rng.NextDouble(); var boarded = !broken && f.O.x > -39 && fate < 0.14; var torn = !boarded && fate < 0.32; if (!broken && !torn) Bit(x0, x1, mid - 0.03f, mid + 0.03f, 0.085f);
            float g0 = broken ? mid : lo + 0.08f, g1 = y1 - t; var ny = broken ? Mathf.Max(1, Mathf.RoundToInt((g1 - g0) / 0.52f)) : rows; float gh = (g1 - g0) / ny, gw = (x1 - x0 - 2 * t) / 3; Vector3 V(float x, float y) => fr.O + fr.R * x + Vector3.up * y;
            // Bars break where they are weakest: what is left of each still hangs on its frame, from one end or from both
            int[] Ends(int count, int cells) => Enumerable.Range(0, count).Select(_ => rng.NextDouble() < (torn ? 0.12 : 0.55) ? cells : rng.Next(0, torn ? 2 : cells)).ToArray(); int[] low = Ends(3, ny), high = Ends(3, ny), left = Ends(ny + 1, 3), right = Ends(ny + 1, 3);
            for (var i = 0; i < 3; i++) for (var j = 0; j < ny; j++)
                {
                    float a = x0 + t + i * gw, b = a + gw, c = g0 + j * gh, d = c + gh; if (i > 0 && (j < low[i] || j >= ny - high[i])) Bit(a - 0.011f, a + 0.011f, c, d, 0.035f); if (j > 0 && Mathf.Abs(c - mid) > 0.08f && (i < left[j] || i >= 3 - right[j])) Bit(a, b, c - 0.011f, c + 0.011f, 0.034f);
                    if (torn) continue; var luck = rng.NextDouble(); void Tri(Vector3 p, Vector3 q, Vector3 r) { glass.Tri(mGlass, p, q, r, fr.N); glass.Tri(mGlass, p - fr.N * 0.002f, q - fr.N * 0.002f, r - fr.N * 0.002f, -fr.N); } if (luck < 0.26) { Tri(V(a, c), V(b, c), V(b, d)); Tri(V(a, c), V(b, d), V(a, d)); continue; } if (luck > 0.74) continue;
                    foreach (var (cx, cy, sx, sy) in new[] { (a, c, 1, 1), (b, c, -1, 1), (a, d, 1, -1), (b, d, -1, -1) }) if (rng.NextDouble() < 0.66) { float p = gw * Rnd(rng, 0.25f, 0.85f) * sx, q = gh * Rnd(rng, 0.2f, 0.8f) * sy, e = gw * Rnd(rng, 0.1f, 0.3f) * sx, g = gh * Rnd(rng, 0.1f, 0.3f) * sy; Tri(V(cx, cy), V(cx + p, cy), V(cx + e, cy + g)); Tri(V(cx, cy), V(cx + e, cy + g), V(cx, cy + q)); }
                }
            if (boarded) { var n = Mathf.RoundToInt((y1 - y0) / 0.3f); for (var i = 0; i < n; i++) if (rng.NextDouble() > 0.12) { var y = Mathf.Lerp(y0, y1, (i + 0.5f) / n); Part(mTimber, fr.O + Vector3.up * (y + Rnd(rng, -0.03f, 0.03f)) + fr.R * Rnd(rng, -0.05f, 0.05f) - fr.N * ((f.H + 0.05f + i % 2 * 0.022f) * (InsideIsMinus(fr) ? 1 : -1)), new Vector3(2 * w + Rnd(rng, 0.1f, 0.42f), Rnd(rng, 0.13f, 0.2f), 0.022f), Quaternion.LookRotation(fr.N) * Quaternion.Euler(0, 0, Rnd(rng, -7, 7))); } }
        }
        static bool InsideIsMinus(in Frame f) { var o = f.O; var n = f.N; var x = Mathf.Abs(o.x) < 25 ? 0 : o.x < 0 ? -51 : 49; var z = Mathf.Abs(o.x) < 25 ? 0 : 0f; return Vector3.Dot(new Vector3(x, 0, z) - o, n) < 0; }
        /// <summary>Six panels, one leaf. O = its foot in the middle, N = the side it is seen from; hinge -1 or 1 = where the knob is not.</summary>
        static void Leaf(in Frame f, float w, float h, Material m, int hinge)
        {
            const float t = 0.016f; float s = 0.12f, x = w / 2; var fr = f; void B(float a, float b, float c, float d, float e) => Put(fr, m, a, b, c, d, 0, e); B(-x, x, 0.01f, h, t); B(-x, -x + s, 0.01f, h, t * 2.2f); B(x - s, x, 0.01f, h, t * 2.2f); B(-s / 2, s / 2, 0.01f, h, t * 2.2f); foreach (var (a, b) in new[] { (0.01f, 0.22f), (h * 0.37f, h * 0.37f + 0.16f), (h * 0.79f, h * 0.79f + 0.11f), (h - 0.12f, h) }) B(-x, x, a, b, t * 2.1f);
            foreach (var (a, b) in new[] { (0.22f, h * 0.37f), (h * 0.37f + 0.16f, h * 0.79f), (h * 0.79f + 0.11f, h - 0.12f) }) foreach (var e in new[] { -1, 1 }) { float p0 = e < 0 ? -x + s : s / 2, p1 = e < 0 ? -s / 2 : x - s; B(p0 + 0.045f, p1 - 0.045f, a + 0.045f, b - 0.045f, t * 1.7f); }
            Put(fr, mBrass, hinge * (x - 0.095f), hinge * (x - 0.035f), h * 0.37f - 0.02f, h * 0.37f + 0.2f, t * 2.2f, t * 2.5f); Put(fr, mBrass, hinge * (x - 0.09f), hinge * (x - 0.04f), h * 0.37f + 0.07f, h * 0.37f + 0.12f, t * 2.5f, t * 2.5f + 0.055f);
        }
    }
}
