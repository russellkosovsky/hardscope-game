using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// Everything that falls. The whole flight of a piece is worked out when it lets go: a parabola to the sill or the ground, a hop, rest. The graphics card then finds every piece's place from the clock, so thousands of them
    /// cost the processor nothing per frame. Two meshes, two draw calls: pieces with up to eight corners and pieces with up to four. The oldest are replaced, and fade before that.
    /// </summary>
    sealed class GlassPieces
    {
        public const int Large = 2048, Small = 14336, Bursts = 256; const float G = 9.81f, Never = 1e6f;
        [StructLayout(LayoutKind.Sequential)]
        struct Piece
        {
            public Vector3 P0; public float T0; /// <summary>Seconds after T0: first contact, second contact, end.</summary>
            public Vector3 V0; public float T1; public Quaternion Q0; public Vector3 W0; public float T2; public Vector3 P1; public float End; public Vector3 V1; public float Thick; public Quaternion Q2; public Vector3 W1; public float Slide;
            /// <summary>Kind: 0 a sharp piece, seen before it lets go; 1 a die of safety glass and 2 a splinter, not seen before; 3 a die that stays in the frame.</summary>
            public float Kind, Seed, Burst, Serial; /// <summary>Corners about the middle, two halves of 16 bits each, two metres to either side.</summary>
            public uint C0, C1, C2, C3, C4, C5, C6, C7;
        }
        [StructLayout(LayoutKind.Sequential)] struct Burst { public Vector4 Colour; public float Fade, Smooth, /// <summary>Counts on for ever, so that pieces of long ago do not come back when their place in the list is used again.</summary>
            Serial, None; }

        /// <summary>What the pieces of one pane have in common.</summary>
        public struct Fall { public Vector3 O, U, V, N; public float Half, Thick, Now, /// <summary>Drawn so much smaller than they were cut: dice of a net that had to be coarse because many panes go at once.</summary>
            Small; public GlassGround Ground; public int Id; /// <summary>Metres a second along the way of whatever broke it: for all, more near the hit, within so many metres.</summary>
            public Vector3 Way; public float All, Near, Reach; public Vector2 Hit; public bool Radial; public Vector3 From; }

        sealed class Pool
        {
            public readonly Piece[] P; readonly GraphicsBuffer _gpu; public int Head, Dirty, Dirt; readonly Mesh _mesh; public readonly MeshRenderer R; public readonly Material M;
            public Pool(string name, int max, int corners, Material m, GraphicsBuffer bursts, Transform root)
            {
                P = new Piece[max]; for (var i = 0; i < max; i++) P[i].End = -1f; _gpu = new GraphicsBuffer(GraphicsBuffer.Target.Structured, max, Marshal.SizeOf<Piece>()); _gpu.SetData(P); M = new Material(m) { name = name }; M.SetBuffer("_Pieces", _gpu); M.SetBuffer("_Bursts", bursts); M.SetInteger("_Corners", corners);
                // A corner knows its piece, its place in the outline and which side it belongs to: 0 front, 1 back, 2 to 5 the four corners of a side.
                var face = corners * 2; var each = face + corners * 4; var v = new Vector3[max * each]; var one = new int[(corners - 2) * 6 + corners * 6]; var n = 0; for (var i = 1; i < corners - 1; i++) { one[n++] = 0; one[n++] = i + 1; one[n++] = i; one[n++] = corners; one[n++] = corners + i; one[n++] = corners + i + 1; }
                for (var i = 0; i < corners; i++) { var a = face + i * 4; one[n++] = a; one[n++] = a + 1; one[n++] = a + 2; one[n++] = a; one[n++] = a + 2; one[n++] = a + 3; }
                var idx = new int[max * one.Length]; for (var p = 0; p < max; p++) { for (var i = 0; i < corners; i++) { v[p * each + i] = new Vector3(p, i, 0); v[p * each + corners + i] = new Vector3(p, i, 1); for (var k = 0; k < 4; k++) v[p * each + face + i * 4 + k] = new Vector3(p, i, 2 + k); } for (var i = 0; i < one.Length; i++) idx[p * one.Length + i] = p * each + one[i]; }
                _mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; _mesh.SetVertices(v); _mesh.SetIndices(idx, MeshTopology.Triangles, 0, false); _mesh.UploadMeshData(true);
                var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(root, false); g.GetComponent<MeshFilter>().sharedMesh = _mesh; R = g.GetComponent<MeshRenderer>(); R.sharedMaterial = M; R.shadowCastingMode = ShadowCastingMode.Off; R.lightProbeUsage = LightProbeUsage.BlendProbes; R.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; R.enabled = false;
            }
            public void Send() { if (Dirt == 0) return; var n = Mathf.Min(Dirt, P.Length); var first = Mathf.Min(n, P.Length - Dirty); _gpu.SetData(P, Dirty, Dirty, first); if (n > first) _gpu.SetData(P, 0, 0, n - first); Dirt = 0; }
            public void Dispose() { _gpu.Dispose(); if (_mesh) Object.Destroy(_mesh); if (M) Object.Destroy(M); if (R) Object.Destroy(R.gameObject); }
        }

        readonly Pool _large, _small; readonly Burst[] _bursts = new Burst[Bursts]; readonly Bounds[] _where = new Bounds[Bursts]; readonly float[] _born = new float[Bursts]; readonly Vector3[] _floor = new Vector3[Bursts]; readonly GraphicsBuffer _burstData; int _next, _serial; bool _burstDirty; readonly GlassCut _once = new(); float _look;
        public int Made { get; private set; }

        public GlassPieces(Material m, Transform root)
        {
            _burstData = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Bursts, Marshal.SizeOf<Burst>()); for (var i = 0; i < Bursts; i++) _born[i] = -Never; _burstData.SetData(_bursts);
            _large = new Pool("GlassPieces", Large, GlassCut.Corners, m, _burstData, root); _small = new Pool("GlassDice", Small, 4, m, _burstData, root);
        }
        public void Dispose() { _large.Dispose(); _small.Dispose(); _burstData.Dispose(); }
        public void Clear() { for (; _waits > 0; _waits--, _head = (_head + 1) % _landings.Length) if (_landings[_head].F.Ground != null) { _landings[_head].F.Ground.Waits--; _landings[_head].F.Ground = null; } foreach (var p in new[] { _large, _small }) { for (var i = 0; i < p.P.Length; i++) p.P[i] = new Piece { End = -1f }; p.Dirty = 0; p.Dirt = p.P.Length; p.Send(); p.R.enabled = false; p.Head = 0; } for (var i = 0; i < Bursts; i++) _born[i] = -Never; }

        /// <summary>One pane is about to come down. The colour and shine of its glass go with the pieces.</summary>
        public int Begin(Color colour, float smooth, Bounds where, float floor) { var i = _next; _next = (_next + 1) % Bursts; _bursts[i] = new Burst { Colour = colour, Fade = Never * 2, Smooth = smooth, Serial = _serial = _serial % 1000000 + 1 }; _floor[i] = new Vector3(where.center.x, floor, where.center.z); where.Expand(new Vector3(6, 1, 6)); where.Encapsulate(where.center + Vector3.down * 6f); _where[i] = where; _born[i] = Time.time; _burstDirty = true; Shown(); return i; }

        // ---- letting go
        /// <summary>One cut piece of a pane lets go after so many seconds. Pieces larger than a hand break once more where they land.</summary>
        public void Drop(in Fall f, GlassCut cut, int cell, float wait, ref GlassDice dice)
        {
            ref var c = ref cut.Cells[cell]; var centre = f.O + f.U * c.Mid.x + f.V * c.Mid.y; var d = c.Mid - f.Hit; var near = Mathf.Exp(-d.sqrMagnitude / (f.Reach * f.Reach)); var way = f.Radial ? (centre - f.From).normalized : f.Way; var across = Vector3.Dot(way, f.N);
            var v = way * (f.All * dice.Range(0.6f, 1.25f) + f.Near * near * dice.Range(0.7f, 1.3f)) + f.N * (dice.Bell() * 0.75f) + f.U * (dice.Bell() * 0.3f + d.x * near * 1.5f) + f.V * (dice.Bell() * 0.12f + (d.y > 0 ? d.y * near : 0f)); var push = v.magnitude;
            // It topples over its lower edge, faster the harder it was pushed.
            var w = f.U * ((across >= 0 ? 1f : -1f) * dice.Range(0.6f, 3.2f) * (1f + push * 0.5f)) + new Vector3(dice.Bell(), dice.Bell(), dice.Bell()) * (1.5f + push * 1.8f); Fly(f, cut, cell, centre, Quaternion.LookRotation(f.N, f.V), v, w, f.Now + wait, 0, c.Area > 0.0016f, f.Ground.Sill, ref dice);
        }

        void Fly(in Fall f, GlassCut cut, int cell, Vector3 p, Quaternion q, Vector3 v, Vector3 w, float from, int kind, bool breaks, float sill, ref GlassDice dice)
        {
            ref var c = ref cut.Cells[cell]; var round = Mathf.Sqrt(c.Area) * 0.5f; var x = new Piece { P0 = p, T0 = from, V0 = v, Q0 = q, W0 = w, Thick = f.Thick, Kind = kind, Seed = dice.Next(), Burst = f.Id, Serial = _bursts[f.Id].Serial, End = Never };
            // It cannot fly further than the nearest wall on its side.
            var nv = Vector3.Dot(v, f.N); var side = Vector3.Dot(p - f.O, f.N) + nv; var clear = f.Ground.Clear(side) - 0.06f; var held = false;
            var exact = kind != 1 && !f.Ground.Level(side); float y = Level(f.Ground, p, v, round * 0.55f, exact, out var t1); if (Mathf.Abs(nv) * t1 > clear) { x.V0 = v -= f.N * (nv - Mathf.Sign(nv) * clear / t1 * dice.Range(0.6f, 1f)); y = Level(f.Ground, p, v, round * 0.55f, exact, out t1); }
            if (sill > GlassGround.None && p.y > sill + round * 0.5f) { var ts = Time1(p.y - sill - round * 0.3f, v.y); if (ts < t1 && Mathf.Abs(Vector3.Dot(p - f.O + v * ts, f.N)) < f.Ground.SillDeep) { t1 = ts; y = sill + round * 0.3f; held = true; } }
            // Between the cheeks of the window there is no room to go sideways.
            if (held || f.Ground.Ledge(p + v * t1)) { var along = Vector3.Dot(p + v * t1 - f.O, f.U); var most = f.Half * dice.Range(0.8f, 1f); if (Mathf.Abs(along) > most) x.V0 = v -= f.U * ((along - Mathf.Sign(along) * most) / Mathf.Max(t1, 0.02f)); }
            if (y <= GlassGround.None) { x.T1 = x.T2 = x.End = 3.2f; Put(f, x, cut, cell); return; }
            var p1 = p + v * t1; p1.y = y; var q1 = Turn(w * t1) * q; var speed = new Vector3(v.x, v.y - G * t1, v.z); x.T1 = t1; x.P1 = p1;
            if (breaks) { x.T2 = x.End = t1; Put(f, x, cut, cell); if (kind == 1) Again(f, cut, cell, p1, q1, speed, from + t1, kind, held, ref dice); else Later(f, cut, cell, p1, q1, speed, from + t1, held, ref dice); return; }

            var side2 = Vector3.Dot(p1 - f.O, f.N) >= 0 ? 1f : -1f; var a = dice.Next() * 6.283f; var loose = held ? dice.Range(0.3f, 1.1f) : dice.Range(0.1f, 0.55f); var v1 = new Vector3(v.x * 0.35f + Mathf.Cos(a) * loose, Mathf.Min(-speed.y * dice.Range(0.10f, 0.28f), 1.6f), v.z * 0.35f + Mathf.Sin(a) * loose); if (held) v1 += f.N * (side2 * dice.Range(0.25f, 0.8f));
            var rest = f.Ground.At(p1 + v1 * 0.25f); if (rest > y + 0.15f) rest = y - round * 0.55f;   // it does not climb on what stands beside it, but may hop off a ledge
            var lift = f.Thick * 0.5f + dice.Range(0.001f, 0.009f); var ground = (rest <= GlassGround.None ? y - 30f : rest) + lift; var t2 = Time1(p1.y - ground, v1.y);
            var over = Mathf.Abs(Vector3.Dot(v1, f.N)) * t2; var room = clear - Mathf.Abs(Vector3.Dot(p1 - f.O, f.N)); if (over > Mathf.Max(0.02f, room)) v1 -= f.N * (Vector3.Dot(v1, f.N) * (1f - Mathf.Max(0.02f, room) / over));
            // What is really under the place where it will lie? It comes down exactly there, however long that takes.
            if (exact && !f.Ground.Even(p1 + v1 * t2)) { var at = p1 + v1 * t2; at.y = p1.y + 0.03f; var real = GlassGround.Under(at); if (Mathf.Abs(real - rest) > 0.01f) { rest = real; ground = (rest <= GlassGround.None ? y - 30f : rest) + lift; var t = Time1(p1.y - ground, v1.y); v1.x *= t2 / t; v1.z *= t2 / t; t2 = t; } }
            var lies = Quaternion.AngleAxis(dice.Bell() * (round > 0.03f ? 5f : 2f), new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))) * Quaternion.LookRotation(dice.Next() < 0.5f ? Vector3.up : Vector3.down, new Vector3(Mathf.Sin(a * 3f), 0, Mathf.Cos(a * 3f)));
            if (kind == 1 && dice.Next() < 0.5f) lies = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), Vector3.up);
            var turn = q1 * Quaternion.Inverse(lies); if (turn.w < 0) turn = new Quaternion(-turn.x, -turn.y, -turn.z, -turn.w); turn.ToAngleAxis(out var angle, out var axis); if (float.IsInfinity(axis.x)) axis = Vector3.up; angle *= Mathf.Deg2Rad; if (t2 > 0.22f && round < 0.06f) angle += 6.283f;
            x.V1 = v1; x.T2 = t1 + t2; x.Q2 = lies; x.W1 = axis * angle; x.Slide = rest <= GlassGround.None ? 0f : Mathf.Min(0.18f, new Vector2(v1.x, v1.z).magnitude * dice.Range(0.02f, 0.14f)); if (rest <= GlassGround.None) x.End = x.T2; Put(f, x, cut, cell);
        }
        static float Time1(float down, float up) => (up + Mathf.Sqrt(up * up + 2f * G * Mathf.Max(0.0005f, down))) / G;
        /// <summary>Height and time of the first contact. exact: with a ray for this one piece; a thousand dice make do with the samples taken beside the pane.</summary>
        static float Level(GlassGround g, Vector3 p, Vector3 v, float above, bool exact, out float t)
        {
            var y = g.At(p); if (y <= GlassGround.None) y = g.At(p + v * 0.7f); if (y <= GlassGround.None) { t = 3.2f; return GlassGround.None; }
            t = Time1(p.y - y - above, v.y); var z = g.At(p + v * t); if (z <= GlassGround.None) { t = 3.2f; return z; } if (z != y) t = Time1(p.y - z - above, v.y); if (!exact || g.Even(p + v * t)) return z + above;
            var at = p + v * t; at.y = p.y + 0.02f; z = GlassGround.Under(at); if (z <= GlassGround.None) { t = 3.2f; return z; } t = Time1(p.y - z - above, v.y); return z + above;
        }
        static Quaternion Turn(Vector3 w) { var a = w.magnitude; if (a < 1e-5f) return Quaternion.identity; var s = Mathf.Sin(a * 0.5f) / a; return new Quaternion(w.x * s, w.y * s, w.z * s, Mathf.Cos(a * 0.5f)); }

        // ---- pieces that will go to splinters where they land. Nobody sees the splinters before that, so there is time to work them out, a few every frame.
        struct Landing { public Fall F; public Vector3 P, Speed; public Quaternion Q; public float At; public bool Held; public GlassDice Dice; }
        readonly Landing[] _landings = new Landing[GlassCut.MaxCells]; readonly GlassCut _waiting = new(); int _head, _waits;
        void Later(in Fall f, GlassCut cut, int cell, Vector3 p, Quaternion q, Vector3 speed, float at, bool held, ref GlassDice dice)
        {
            if (_waits == _landings.Length) Next(); var i = (_head + _waits++) % _landings.Length; _landings[i] = new Landing { F = f, P = p, Q = q, Speed = speed, At = at, Held = held, Dice = new GlassDice((int)(dice.Next() * 16777216f)) }; f.Ground.Waits++;
            Array.Copy(cut.P, cell * GlassCut.Corners, _waiting.P, i * GlassCut.Corners, cut.Cells[cell].N); _waiting.Cells[i] = cut.Cells[cell];
        }
        void Next() { Land(_head); _head = (_head + 1) % _landings.Length; _waits--; }
        void Land(int i) { ref var l = ref _landings[i]; if (l.F.Ground == null) return; Again(l.F, _waiting, i, l.P, l.Q, l.Speed, l.At, 0, l.Held, ref l.Dice); l.F.Ground.Waits--; l.F.Ground = null; }
        /// <summary>First those that land within the next frames, then as many as there is time for.</summary>
        public void Work(long end)
        {
            if (_waits == 0) return; var soon = Time.time + 0.05f; for (var k = 0; k < _waits; k++) { var i = (_head + k) % _landings.Length; if (_landings[i].At < soon) Land(i); } while (_waits > 0 && System.Diagnostics.Stopwatch.GetTimestamp() < end) Next();
        }

        /// <summary>A piece has hit something hard and goes to splinters that hop away from there.</summary>
        void Again(in Fall f, GlassCut cut, int cell, Vector3 p, Quaternion q, Vector3 speed, float at, int kind, bool held, ref GlassDice dice)
        {
            var area = cut.Cells[cell].Area; var cuts = kind == 1 ? 2 : area > 0.03f ? 6 : area > 0.012f ? 4 : area > 0.005f ? 3 : 2; _once.Whole(cut, cell); for (var i = 0; i < cuts; i++) { var most = 0; for (var k = 1; k < _once.Count; k++) if (_once.Cells[k].Area > _once.Cells[most].Area) most = k; var a = dice.Next() * 6.283f; var way = _once.Longest(most, out var far); _once.Split(most, _once.Cells[most].Mid + way * (far * dice.Bell() * 0.2f), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.5f + new Vector2(-way.y, way.x)); }
            var mid = cut.Cells[cell].Mid; var hard = Mathf.Clamp(-speed.y, 0.5f, 7f);
            for (var i = 0; i < _once.Count; i++)
            {
                var d = _once.Cells[i].Mid - mid; var off = q * new Vector3(d.x, d.y, 0); var o = p + off; var out1 = new Vector3(off.x, 0, off.z).normalized; var v = new Vector3(speed.x, 0, speed.z) * dice.Range(0.25f, 0.6f) + out1 * (hard * dice.Range(0.05f, 0.24f)) + new Vector3(dice.Bell(), 0, dice.Bell()) * 0.5f; v.y = hard * dice.Range(0.06f, 0.34f); if (held) v += f.N * ((Vector3.Dot(p - f.O, f.N) + dice.Bell() * 0.05f >= 0 ? 1f : -1f) * dice.Range(0.2f, 0.9f));
                o.y = Mathf.Max(o.y, p.y - 0.02f); Fly(f, _once, i, o, q, v, new Vector3(dice.Bell(), dice.Bell(), dice.Bell()) * (4f + hard * 3f), at, kind == 1 ? 1 : 2, false, GlassGround.None, ref dice);
            }
        }

        // ---- safety glass
        /// <summary>One die of the net lets go. small: seconds until it does.</summary>
        public void Die(in Fall f, in GlassCut.Net net, int i, int j, float wait, bool breaks, ref GlassDice dice)
        {
            _die.Whole(net.Corner(i, j), net.Corner(i + 1, j), net.Corner(i + 1, j + 1), net.Corner(i, j + 1)); var mid = _die.Cells[0].Mid; var d = mid - f.Hit; var near = Mathf.Exp(-d.sqrMagnitude / (f.Reach * f.Reach)); var p = f.O + f.U * mid.x + f.V * mid.y; var way = f.Radial ? (p - f.From).normalized : f.Way;
            var v = way * (f.All * dice.Range(0.4f, 1.3f) + f.Near * near * dice.Range(0.4f, 1.4f)) + f.N * (dice.Bell() * 0.5f) + f.U * (dice.Bell() * 0.22f) + f.V * (dice.Bell() * 0.2f - 0.15f); Fly(f, _die, 0, p, Quaternion.LookRotation(f.N, f.V), v, new Vector3(dice.Bell(), dice.Bell(), dice.Bell()) * 9f, f.Now + wait, 1, breaks, f.Ground.Sill, ref dice);
        }
        readonly GlassCut _die = new();
        /// <summary>One die at the rim that the frame holds on to.</summary>
        public void Stay(in Fall f, in GlassCut.Net net, int i, int j, ref GlassDice dice)
        {
            _die.Whole(net.Corner(i, j), net.Corner(i + 1, j), net.Corner(i + 1, j + 1), net.Corner(i, j + 1)); var mid = _die.Cells[0].Mid; var p = f.O + f.U * mid.x + f.V * mid.y; var q = Quaternion.LookRotation(f.N, f.V) * Quaternion.Euler(dice.Bell() * 9f, dice.Bell() * 9f, dice.Bell() * 9f);
            Put(f, new Piece { P0 = p, P1 = p, Q0 = q, Q2 = q, T0 = Never * 4, T1 = Never, T2 = Never, End = Never, Thick = f.Thick, Kind = 3, Seed = dice.Next(), Burst = f.Id, Serial = _bursts[f.Id].Serial }, _die, 0);
        }

        // ---- the buffers
        void Put(in Fall f, in Piece x, GlassCut cut, int cell)
        {
            var n = cut.Cells[cell].N; var pool = n > 4 ? _large : _small; var i = pool.Head; pool.Head = (i + 1) % pool.P.Length; if (pool.Dirt == 0) pool.Dirty = i; pool.Dirt++; Made++;
            // Whoever lies where the next few hundred go starts to fade now.
            ref var ahead = ref pool.P[(i + pool.P.Length / 6) % pool.P.Length]; if (ahead.End > 0f && ahead.Serial != x.Serial && ahead.Serial == _bursts[(int)ahead.Burst].Serial) Fade((int)ahead.Burst, Time.time);
            var most = n > 4 ? 8 : 4; var at = cell * GlassCut.Corners; var mid = cut.Cells[cell].Mid; for (var k = 0; k < most; k++) { var d = cut.P[at + Mathf.Min(k, n - 1)] - mid; if (f.Small > 0f) d *= f.Small; Pack[k] = (uint)(ushort)(short)Mathf.Clamp(d.x * 16383f, -32767f, 32767f) | (uint)(ushort)(short)Mathf.Clamp(d.y * 16383f, -32767f, 32767f) << 16; }
            ref var p = ref pool.P[i]; p = x; p.C0 = Pack[0]; p.C1 = Pack[1]; p.C2 = Pack[2]; p.C3 = Pack[3]; p.C4 = Pack[4]; p.C5 = Pack[5]; p.C6 = Pack[6]; p.C7 = Pack[7];
        }
        static readonly uint[] Pack = new uint[8];
        void Fade(int burst, float at) { ref var b = ref _bursts[burst]; if (b.Fade <= at) return; b.Fade = at; _burstDirty = true; }

        /// <summary>Once per frame. Nothing to do as long as nothing has broken.</summary>
        public void Tick()
        {
            _large.Send(); _small.Send(); if (_burstDirty) { _burstData.SetData(_bursts); _burstDirty = false; } if (!_large.R.enabled || Time.time < _look) return; _look = Time.time + 0.5f;
            // After a while they go when nobody looks, and in the end even if somebody does.
            var view = Local.View; var any = false; for (var i = 0; i < Bursts; i++)
            {
                var age = Time.time - _born[i]; if (_born[i] < 0f || Time.time > _bursts[i].Fade + 1.5f) { if (_born[i] >= 0f) { _born[i] = -Never; Shown(); } continue; } any = true; if (age < 14f || !view) continue;
                var to = _where[i].center - view.transform.position; if (age > 70f || to.sqrMagnitude > 45f * 45f || Vector3.Dot(to, view.transform.forward) < -_where[i].extents.magnitude) Fade(i, Time.time);
            }
            if (!any) _large.R.enabled = _small.R.enabled = false;
        }
        /// <summary>Is there broken glass under somebody's feet here?</summary>
        public bool Under(Vector3 feet)
        {
            for (var i = 0; i < Bursts; i++) { if (_born[i] < 0f || Time.time < _born[i] + 0.8f || Time.time > _bursts[i].Fade) continue; var d = feet - _floor[i]; if (Mathf.Abs(d.y) < 0.35f && d.x * d.x + d.z * d.z < 1.5f) return true; }
            return false;
        }
        void Shown()
        {
            var all = new Bounds(); var any = false; for (var i = 0; i < Bursts; i++) if (_born[i] >= 0f) { if (any) all.Encapsulate(_where[i]); else all = _where[i]; any = true; } _large.R.enabled = _small.R.enabled = any; if (any) _large.R.bounds = _small.R.bounds = all;
        }
        public void Show(bool on) => _large.R.forceRenderingOff = _small.R.forceRenderingOff = !on;
        /// <summary>How many are flying or lying about now.</summary>
        public int Alive { get { var n = 0; foreach (var p in _large.P) if (Lives(p)) n++; foreach (var p in _small.P) if (Lives(p)) n++; return n; } }
        bool Lives(in Piece p) => p.End > 0f && p.Serial == _bursts[(int)p.Burst].Serial && Time.time < p.T0 + p.End && Time.time < _bursts[(int)p.Burst].Fade + 1f;
        /// <summary>Lowest, highest and furthest place at which a piece comes to rest, for the checks: below ground, in the air, through a wall?</summary>
        internal void Rests(Action<Vector3> each) { foreach (var pool in new[] { _large, _small }) foreach (var p in pool.P) if (Lives(p) && p.End >= Never && Time.time > p.T0 + p.T2) { var t = p.T2 - p.T1; each(p.P1 + p.V1 * t + Vector3.down * (0.5f * G * t * t)); } }
    }
}
