using System;
using UnityEngine;
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Hardscope.Vfx.Tests")]

namespace Hardscope
{
    /// <summary>Small random numbers that come out the same every time from the same seed, here and in the shader (HsGlass.hlsl).</summary>
    public struct GlassDice
    {
        uint _s;
        public GlassDice(int seed) { _s = (uint)seed * 2654435761u ^ 0x9E3779B9u; if (_s == 0) _s = 1; }
        public float Next() { _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5; return (_s >> 8) * (1f / 16777216f); }
        public float Range(float a, float b) => a + (b - a) * Next();
        /// <summary>Around 0, seldom near -1 or 1.</summary>
        public float Bell() => Next() + Next() - 1f;
    }

    /// <summary>
    /// One pane in pieces. Flat geometry in metres about the middle of the pane, nothing of the engine in it. Every cut is a straight line through one convex piece, so the pieces always cover exactly the pane:
    /// nothing is lost, nothing lies outside the frame. Holes throw radial cracks that end at older cracks, rings join them, and what falls later falls along those lines.
    /// </summary>
    public sealed class GlassCut
    {
        public const int Corners = 8, MaxCells = 256, MaxCracks = 420, MaxHoles = 12; const int MaxRays = 16, MaxRings = 4; const float Tiny = 1e-6f;
        public enum Fate : byte { Stands, Falls, Out }
        public struct Cell { public int N; public float Area; public Vector2 Mid; public Fate Fate; /// <summary>One of its sides lies on the frame.</summary>
            public bool Rim; }
        /// <summary>A crack from A to B. It ran from the hole, From metres away from it at A and To at B, and has got as far as Shown so far. Ring: across the way.</summary>
        public struct Crack { public Vector2 A, B; public float From, To, Shown, Born; public bool Ring; }

        public readonly Vector2[] P = new Vector2[MaxCells * Corners]; public readonly Cell[] Cells = new Cell[MaxCells]; public readonly Crack[] Cracks = new Crack[MaxCracks]; public readonly Vector2[] Holes = new Vector2[MaxHoles];
        public int Count, CrackCount, HoleCount;
        readonly Vector2[] _frame = new Vector2[Corners]; int _sides; float _narrow; static readonly Vector2[] L = new Vector2[Corners * 2], R = new Vector2[Corners * 2];
        static readonly float[] Angle = new float[MaxRays], Long = new float[MaxRays], Seen = new float[MaxRays]; static readonly float[,] Ring = new float[MaxRings, MaxRays];

        // ---- whole
        public void Whole(float width, float height) { L[0] = new(-width / 2, -height / 2); L[1] = new(width / 2, -height / 2); L[2] = new(width / 2, height / 2); L[3] = new(-width / 2, height / 2); Whole(L, 4); }
        /// <summary>outline: convex, against the clock.</summary>
        public void Whole(Vector2[] outline, int n)
        {
            Count = CrackCount = HoleCount = 0; _sides = n; Array.Copy(outline, _frame, n); Array.Copy(outline, 0, P, 0, n); Count = 1; Cells[0] = default; Measure(0, n);
            _narrow = float.MaxValue; for (var i = 0; i < n; i++) { var d = (outline[(i + 1) % n] - outline[i]).normalized; var most = 0f; for (var j = 0; j < n; j++) most = Mathf.Max(most, Cross(d, outline[j] - outline[i])); _narrow = Mathf.Min(_narrow, most); }
        }
        /// <summary>A single piece of another pane, to be broken once more.</summary>
        public void Whole(GlassCut from, int cell) { Array.Copy(from.P, cell * Corners, L, 0, from.Cells[cell].N); Whole(L, from.Cells[cell].N); }

        /// <summary>A single die. Short, because a pane has more than a thousand.</summary>
        public void Whole(Vector2 a, Vector2 b, Vector2 c, Vector2 d) { Count = 1; CrackCount = HoleCount = _sides = 0; P[0] = a; P[1] = b; P[2] = c; P[3] = d; Cells[0] = new Cell { N = 4, Mid = (a + b + c + d) * 0.25f, Area = (Cross(b - a, c - a) + Cross(c - a, d - a)) * 0.5f }; }

        void Measure(int c, int n)
        {
            ref var x = ref Cells[c]; x.N = n; var at = c * Corners; float a = 0, mx = 0, my = 0; var o = P[at]; x.Rim = false;
            for (var i = 1; i < n - 1; i++) { var p = P[at + i] - o; var q = P[at + i + 1] - o; var k = p.x * q.y - p.y * q.x; a += k; mx += k * (p.x + q.x); my += k * (p.y + q.y); }
            x.Area = a * 0.5f; x.Mid = a > Tiny * Tiny ? o + new Vector2(mx, my) / (3f * a) : o; for (var i = 0; i < n && !x.Rim; i++) x.Rim = OnFrame(P[at + i], P[at + (i + 1) % n]);
        }
        bool OnFrame(Vector2 a, Vector2 b) { for (var i = 0; i < _sides; i++) { var o = _frame[i]; var d = (_frame[(i + 1) % _sides] - o).normalized; if (Mathf.Abs(Cross(d, a - o)) < 4e-4f && Mathf.Abs(Cross(d, b - o)) < 4e-4f) return true; } return false; }
        public static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        static Vector2 Dir(float a) => new(Mathf.Cos(a), Mathf.Sin(a));

        // ---- one straight cut
        /// <summary>Cuts one piece along the line through p. What lies to the left of d keeps its number, what lies to the right gets the number that comes back. -1: the line does not cross it, or only shaves it.</summary>
        public int Split(int c, Vector2 p, Vector2 d, float least = 2e-6f)
        {
            if (Count >= MaxCells) return -1; var n = Cells[c].N; var at = c * Corners; int l = 0, r = 0;
            for (var i = 0; i < n; i++)
            {
                var a = P[at + i]; var b = P[at + (i + 1) % n]; float sa = Cross(d, a - p), sb = Cross(d, b - p); if (Mathf.Abs(sa) < Tiny) sa = 0; if (Mathf.Abs(sb) < Tiny) sb = 0;
                if (sa >= 0) L[l++] = a; if (sa <= 0) R[r++] = a;
                if (sa > 0 && sb < 0 || sa < 0 && sb > 0) { var x = a + (b - a) * (sa / (sa - sb)); L[l++] = x; R[r++] = x; }
            }
            if (l < 3 || r < 3 || l > Corners || r > Corners || Size(L, l) < least || Size(R, r) < least) return -1;
            var fate = Cells[c].Fate; Array.Copy(L, 0, P, at, l); Measure(c, l); var o = Count++; Array.Copy(R, 0, P, o * Corners, r); Cells[o] = default; Cells[o].Fate = fate; Measure(o, r); return o;
        }
        static float Size(Vector2[] v, int n) { var a = 0f; for (var i = 1; i < n - 1; i++) a += Cross(v[i] - v[0], v[i + 1] - v[0]); return a * 0.5f; }

        public int At(Vector2 p)
        {
            for (var c = 0; c < Count; c++) { if (Cells[c].Fate != Fate.Stands) continue; var at = c * Corners; var n = Cells[c].N; var inside = true; for (var i = 0; i < n && inside; i++) inside = Cross(P[at + (i + 1) % n] - P[at + i], p - P[at + i]) >= -Tiny; if (inside) return c; }
            return -1;
        }
        float ToEdge(int c, Vector2 p, Vector2 d)
        {
            var at = c * Corners; var n = Cells[c].N; var far = float.MaxValue;
            for (var i = 0; i < n; i++) { var a = P[at + i]; var e = P[at + (i + 1) % n] - a; var k = Cross(d, e); if (k <= Tiny * Tiny) continue; var t = Cross(a - p, e) / k; if (t >= 0f && t < far) far = t; }
            return far == float.MaxValue ? 0f : far;
        }

        // ---- a hole
        /// <summary>
        /// Something goes through the pane at h: a hole of that radius, cracks outwards, rings between them. A radius of next to nothing is a pane that only cracked, from a blast. reach: how far most cracks run before they stop, in metres; the rest of their line is a weak spot that only opens later.
        /// Returns how many small pieces fall out of the hole itself (they are Out), or -1 when there is no glass here.
        /// </summary>
        public int Hit(Vector2 h, float radius, float reach, float now, ref GlassDice dice)
        {
            var c = At(h); if (c < 0) return -1; var weak = CrackCount > 0; Open(now); if (HoleCount < MaxHoles && radius > 0.003f) Holes[HoleCount++] = h;
            var size = Mathf.Sqrt(Cells[c].Area); if (size < radius * 5f) { Cells[c].Fate = Fate.Falls; return 0; }   // a splinter: it just goes
            var rays = Mathf.Clamp(Mathf.RoundToInt(6f + size * 7f + dice.Bell() * 1.5f), weak ? 5 : 7, 13); var first = dice.Next() * 6.283f; var step = 6.283185f / rays;
            for (var i = 0; i < rays; i++) Angle[i] = first + step * (i + (i == 0 ? 0f : dice.Bell() * 0.36f));
            // The first line goes right through, so one ray has to lie opposite it.
            var across = 1; for (var i = 2; i < rays; i++) if (Mathf.Abs(Angle[i] - first - Mathf.PI) < Mathf.Abs(Angle[across] - first - Mathf.PI)) across = i; Angle[across] = first + Mathf.PI;
            var whole = 0; for (var i = 0; i < rays; i++) { Long[i] = ToEdge(c, h, Dir(Angle[i])); var all = dice.Next() < 0.34f || Long[i] < reach * 0.7f || whole == 0 && i > rays - 3; if (all) whole++; Seen[i] = all ? Long[i] : reach * dice.Range(0.35f, 1.15f); Seen[i] = Mathf.Min(Seen[i], Long[i]); }
            var rings = 1; for (var j = 0; j < MaxRings; j++) { var at = j == 0 ? radius : j == 1 ? radius * dice.Range(2.6f, 3.8f) : j == 2 ? reach * dice.Range(0.26f, 0.38f) : reach * dice.Range(0.75f, 1.05f); if (j > 0 && at < size * 0.8f) rings = j + 1; for (var i = 0; i < rays; i++) Ring[j, i] = at * (1f + dice.Bell() * (j == 0 ? 0.18f : 0.24f)); }

            var right = Split(c, h, Dir(first), 1e-7f); if (right < 0) return 0; var gone = 0;
            for (var i = 0; i < rays; i++) if (CrackCount < MaxCracks) Cracks[CrackCount++] = new Crack { A = h + Dir(Angle[i]) * Mathf.Min(radius, Long[i]), B = h + Dir(Angle[i]) * Long[i], From = Mathf.Min(radius, Long[i]), To = Long[i], Shown = Seen[i], Born = now };
            for (var i = 0; i < rays; i++)
            {
                // Walk round against the clock: the wedge between this ray and the next is cut off to the right of the next one.
                var next = (i + 1) % rays; var rest = i < across ? c : right; int wedge; if (next == across || next == 0) wedge = rest; else { wedge = Split(rest, h, Dir(Angle[next]), 1e-7f); if (wedge < 0) wedge = rest; }
                var outer = wedge;
                for (var j = 0; j < rings; j++)
                {
                    float ra = Ring[j, i], rb = Ring[j, next]; if (ra > Long[i] * 0.97f || rb > Long[next] * 0.97f) break; if (j > 0 && dice.Next() > (j == 1 ? 0.85f : j == 2 ? 0.72f : 0.5f)) continue;
                    var a = h + Dir(Angle[i]) * ra; var b = h + Dir(Angle[next]) * rb; var o = Split(outer, a, (b - a).normalized, 1e-7f); if (o < 0) continue;
                    if (j == 0) { Cells[outer].Fate = Fate.Out; gone++; }
                    else if (CrackCount < MaxCracks) { var seen = ra < Seen[i] && rb < Seen[next]; Cracks[CrackCount++] = new Crack { A = a, B = b, From = ra, To = rb, Shown = seen ? Mathf.Max(ra, rb) + 1f : 0f, Born = now, Ring = true }; }
                    outer = o;
                }
            }
            return gone;
        }
        /// <summary>Every crack that had stopped runs on to its end.</summary>
        public void Open(float now)
        {
            for (var i = 0; i < CrackCount; i++) { ref var k = ref Cracks[i]; var end = Mathf.Max(k.From, k.To); if (k.Shown >= end - 1e-4f) continue; k.Born = now - Mathf.Max(k.Shown, Mathf.Min(k.From, k.To)) / Speed; k.Shown = end + 1f; }
        }
        /// <summary>Metres a second at which cracks are seen to run. The real thing is a hundred times faster and would be there from one picture to the next.</summary>
        public const float Speed = 14f;

        // ---- down it comes
        /// <summary>Breaks what is too large to fall in one piece, across its longest side, not quite square.</summary>
        public void Shatter(float largest, ref GlassDice dice)
        {
            for (var c = 0; c < Count; c++)
            {
                if (Cells[c].Fate != Fate.Stands) continue;
                for (var go = 0; go < 6 && Count < MaxCells - 32; go++)
                {
                    var along = Longest(c, out var far); ref var x = ref Cells[c]; if (x.Area < largest && far * far < x.Area * 14f || x.Area < largest * 0.12f) break; var turn = 1.5708f + dice.Bell() * 0.75f;
                    var d = new Vector2(along.x * Mathf.Cos(turn) - along.y * Mathf.Sin(turn), along.x * Mathf.Sin(turn) + along.y * Mathf.Cos(turn)); if (Split(c, x.Mid + along * (far * dice.Bell() * 0.16f), d) < 0) break;
                }
            }
        }
        public Vector2 Longest(int c, out float length)
        {
            var at = c * Corners; var n = Cells[c].N; var best = 0f; var way = Vector2.right; for (var i = 0; i < n; i++) for (var j = i + 1; j < n; j++) { var d = P[at + j] - P[at + i]; var s = d.sqrMagnitude; if (s > best) { best = s; way = d; } }
            length = Mathf.Sqrt(best); return length > 0 ? way / length : Vector2.right;
        }
        /// <summary>Everything lets go, except jagged teeth along the frame: share says how often one stays, 0 to 1.</summary>
        public void LetGo(float share, ref GlassDice dice)
        {
            var n = Count;
            for (var c = 0; c < n; c++)
            {
                if (Cells[c].Fate != Fate.Stands) continue; Cells[c].Fate = Fate.Falls; if (!Cells[c].Rim) continue;
                var at = c * Corners; var k = Cells[c].N; Vector2 a = default, b = default; var len = 0f; var sides = 0; for (var i = 0; i < k; i++) { var p = P[at + i]; var q = P[at + (i + 1) % k]; if (!OnFrame(p, q)) continue; sides++; var l = (q - p).sqrMagnitude; if (l > len) { len = l; a = p; b = q; } }
                len = Mathf.Sqrt(len); var chance = share * (sides > 1 ? 1.5f : 1f) * (Mathf.Abs(b.y - a.y) < 0.3f * len && a.y < 0 ? 1.3f : 0.9f); if (len < 0.008f || dice.Next() > chance) continue;
                // The line runs along the frame, leaning, so that a point is left on one side of it.
                var e = (b - a) / len; var inward = new Vector2(-e.y, e.x); var depth = Mathf.Min(dice.Range(0.012f, 0.05f) + len * dice.Range(0.05f, 0.3f), 0.13f, _narrow * 0.2f); var lean = dice.Range(0.25f, 0.85f) * (dice.Next() < 0.5f ? -1f : 1f); var d = new Vector2(e.x * Mathf.Cos(lean) - e.y * Mathf.Sin(lean), e.x * Mathf.Sin(lean) + e.y * Mathf.Cos(lean));
                var mid = (a + b) * 0.5f + inward * depth; if (depth > 0.8f * Deep(c, a, inward)) { if (Cells[c].Area < 0.004f) Cells[c].Fate = Fate.Stands; continue; }
                var o = Split(c, mid, d); if (o < 0) continue; var left = Cross(d, (a + b) * 0.5f - mid) > 0f; Cells[left ? c : o].Fate = Fate.Stands;
            }
        }
        float Deep(int c, Vector2 o, Vector2 inward) { var at = c * Corners; var most = 0f; for (var i = 0; i < Cells[c].N; i++) most = Mathf.Max(most, Vector2.Dot(P[at + i] - o, inward)); return most; }

        // ---- safety glass
        /// <summary>The net of cracks in a pane of safety glass: a grid whose inner corners are shaken out of place. The shader draws it with the same numbers.</summary>
        public struct Net
        {
            public int X, Y, Seed; public float W, H;
            public static Net For(float w, float h, int pieces, int seed) { var s = Mathf.Sqrt(w * h / Mathf.Max(4, pieces)); return new Net { W = w, H = h, X = Mathf.Clamp(Mathf.RoundToInt(w / s), 2, 250), Y = Mathf.Clamp(Mathf.RoundToInt(h / s), 2, 250), Seed = seed & 1023 }; }
            public static uint Hash(int i, int j, int seed) { unchecked { var h = (uint)i * 73856093u ^ (uint)j * 19349663u ^ (uint)seed * 83492791u; h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15; return h; } }
            public Vector2 Corner(int i, int j)
            {
                var h = Hash(i, j, Seed); var x = i + (i == 0 || i == X ? 0f : ((h & 0xFFFF) / 65535f - 0.5f) * 0.72f); var y = j + (j == 0 || j == Y ? 0f : ((h >> 16) / 65535f - 0.5f) * 0.72f); return new Vector2((x / X - 0.5f) * W, (y / Y - 0.5f) * H);
            }
        }
    }
}
