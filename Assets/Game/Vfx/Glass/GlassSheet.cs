using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>The drawn glass of one renderer of the map. Whole panes stay in its own mesh and look as they always did; a pane that is hit is taken out of it, and what stays in its frame in the end is collected in one mesh here.</summary>
    sealed class GlassSheet
    {
        public readonly MeshRenderer R; readonly MeshFilter _f; readonly GlassMesh _mesh; Mesh _own, _teeth; readonly GlassInk _ink = new(); MeshRenderer _left;
        public GlassSheet(MeshRenderer r, MeshFilter f, GlassMesh mesh) { R = r; _f = f; _mesh = mesh; }

        /// <summary>Takes the pane out of the picture of the map.</summary>
        public void Remove(in GlassFit f)
        {
            if (!R) return; if (!_own) { _own = Object.Instantiate(_mesh.Copy); _own.name = _mesh.Copy.name + " (broken)"; _own.MarkDynamic(); _f.sharedMesh = _own; }
            var size = _own.indexFormat == IndexFormat.UInt16 ? 2 : 4; for (var i = 0; i < f.Tris.Length; i += 4) if (size == 2) _own.SetIndexBufferData(Zero16, 0, f.Tris[i], 3, GlassInk.Quiet); else _own.SetIndexBufferData(Zero32, 0, f.Tris[i], 3, GlassInk.Quiet);
        }
        static readonly ushort[] Zero16 = new ushort[3]; static readonly uint[] Zero32 = new uint[3];

        /// <summary>The jagged rest of a pane, for good.</summary>
        public void Keep(GlassPane p, Material cracks)
        {
            if (!R) return; _ink.Pane(p, true); if (_ink.Empty) return;
            if (!_left) { _left = Like(R, "GlassTeeth", p.transform.parent, out var filter); _teeth = new Mesh { name = "GlassTeeth" }; _teeth.MarkDynamic(); filter.sharedMesh = _teeth; } var both = p.Look; Two[0] = both; Two[1] = cracks; _left.sharedMaterials = Two; _ink.Write(_teeth);
        }
        static readonly Material[] Two = new Material[2];

        /// <summary>A renderer that is lit like another one.</summary>
        public static MeshRenderer Like(MeshRenderer r, string name, Transform root, out MeshFilter f)
        {
            var g = new GameObject(name) { layer = r.gameObject.layer }; g.transform.SetParent(root, false); f = g.AddComponent<MeshFilter>(); var x = g.AddComponent<MeshRenderer>(); Copy(r, x); return x;
        }
        public static void Copy(MeshRenderer r, MeshRenderer x)
        {
            x.shadowCastingMode = r.shadowCastingMode; x.receiveShadows = r.receiveShadows; x.lightProbeUsage = r.lightProbeUsage; x.reflectionProbeUsage = r.reflectionProbeUsage; x.renderingLayerMask = r.renderingLayerMask; x.lightmapIndex = r.lightmapIndex; x.lightmapScaleOffset = r.lightmapScaleOffset; x.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }
        public void Dispose() { if (_own) Object.Destroy(_own); if (_teeth) Object.Destroy(_teeth); }
    }

    /// <summary>The picture of one cracked pane while it still stands. Pooled.</summary>
    sealed class GlassStar
    {
        readonly GameObject _g; readonly MeshRenderer _r; readonly Mesh _mesh; readonly Material[] _two = new Material[2]; static readonly GlassInk Ink = new();
        public GlassStar(Transform root) { _g = new GameObject("GlassCracks", typeof(MeshFilter), typeof(MeshRenderer)); _g.transform.SetParent(root, false); _r = _g.GetComponent<MeshRenderer>(); _mesh = new Mesh { name = "GlassCracks" }; _mesh.MarkDynamic(); _g.GetComponent<MeshFilter>().sharedMesh = _mesh; _g.SetActive(false); }
        public void Draw(GlassPane p, Material cracks) { if (!p.Sheet.R) return; Ink.Clear(); if (p.Now == GlassPane.State.Crazed) Ink.Crazed(p); else Ink.Pane(p, false); GlassSheet.Copy(p.Sheet.R, _r); _two[0] = p.Look; _two[1] = cracks; _r.sharedMaterials = _two; Ink.Write(_mesh); _g.SetActive(true); }
        public void Hide() { if (_g) _g.SetActive(false); }
        public void Dispose() { if (_mesh) Object.Destroy(_mesh); if (_g) Object.Destroy(_g); }
    }

    /// <summary>
    /// Builds the meshes: first the glass itself, in the pane's own material and with its own normals and texture coordinates, then what Hardscope/Fx/GlassCrack draws on it. What the numbers mean stands in HsGlass.hlsl.
    /// </summary>
    sealed class GlassInk
    {
        [StructLayout(LayoutKind.Sequential)] struct Vertex { public Vector3 P, N; public Vector4 T, A, B; }
        public const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
        static readonly VertexAttributeDescriptor[] Layout = { new(VertexAttribute.Position), new(VertexAttribute.Normal), new(VertexAttribute.Tangent, dimension: 4), new(VertexAttribute.TexCoord0, dimension: 4), new(VertexAttribute.TexCoord1, dimension: 4) };
        const float Line = 0, Edge = 1, Rim = 2, Net = 3;
        Vertex[] _v = new Vertex[512]; ushort[] _glass = new ushort[1024], _marks = new ushort[1024]; int _n, _g, _m; Vector3 _lo, _hi;

        public bool Empty => _n == 0;
        public void Clear() { _n = _g = _m = 0; }
        int Add(Vector3 p, Vector3 n, Vector4 t, Vector4 a, Vector4 b)
        {
            if (_n == _v.Length) Array.Resize(ref _v, _n * 2); if (_n == 0) _lo = _hi = p; _lo = Vector3.Min(_lo, p); _hi = Vector3.Max(_hi, p); _v[_n] = new Vertex { P = p, N = n, T = t, A = a, B = b }; return _n++;
        }
        static void Tri(ref ushort[] to, ref int n, int a, int b, int c) { if (n + 3 > to.Length) Array.Resize(ref to, to.Length * 2); to[n++] = (ushort)a; to[n++] = (ushort)b; to[n++] = (ushort)c; }

        public void Pane(GlassPane p, bool teeth)
        {
            var g = p.Cut; ref var f = ref p.Fit; if (_n > 60000) return; var dice = new GlassDice(p.GetHashCode()); var half = f.T * 0.5f;
            for (var c = 0; c < g.Count; c++)
            {
                if (g.Cells[c].Fate != GlassCut.Fate.Stands) continue; var at = c * GlassCut.Corners; var n = g.Cells[c].N;
                // Cracked glass no longer lies in one plane: every piece mirrors the place a little differently.
                var tilt = f.U * (dice.Bell() * 0.03f) + f.V * (dice.Bell() * 0.03f);
                for (var side = 0; side < (f.Double ? 2 : 1); side++)
                {
                    ref var face = ref side == 0 ? ref f.Front : ref f.Back; var s = side == 0 ? half : -half; var first = _n; for (var i = 0; i < n; i++) { var q = g.P[at + i]; Add(p.At(q) + f.N * s, (face.N + tilt).normalized, face.T, face.Uv(q), face.Uv2(q)); }
                    // Seen from outside the corners have to run the way the engine expects, or a one-sided pane vanishes.
                    for (var i = 1; i < n - 1; i++) if (side == 0) Tri(ref _glass, ref _g, first, first + i, first + i + 1); else Tri(ref _glass, ref _g, first, first + i + 1, first + i);
                }
                if (!teeth) continue;
                for (var i = 0; i < n; i++) { var a = g.P[at + i]; var b = g.P[at + (i + 1) % n]; if (!OnFrame(f, a, b)) Side(p, a, b, dice.Next()); }
            }
            if (teeth) return;
            for (var i = 0; i < g.CrackCount; i++) { ref var k = ref g.Cracks[i]; if (k.Shown <= 0f) continue; var end = k.Ring ? 1f : Mathf.Clamp01((k.Shown - k.From) / Mathf.Max(1e-4f, k.To - k.From)); Crack(p, k.A, Vector2.Lerp(k.A, k.B, end), k.From, Mathf.Lerp(k.From, k.To, end), k.Born, k.Ring ? 0.7f : 1f, dice.Next(), !k.Ring && end < 1f); }
            for (var c = 0; c < g.Count; c++) if (g.Cells[c].Fate == GlassCut.Fate.Out) { var at = c * GlassCut.Corners; var n = g.Cells[c].N; for (var i = 0; i < n; i++) { Vector2 a = g.P[at + i], b = g.P[at + (i + 1) % n]; var tip = false; for (var h = 0; h < g.HoleCount; h++) tip |= (a - g.Holes[h]).sqrMagnitude < 1e-7f || (b - g.Holes[h]).sqrMagnitude < 1e-7f; if (!tip) Side(p, b, a, dice.Next()); } }
            for (var h = 0; h < g.HoleCount; h++) Crushed(p, g.Holes[h], dice.Next());
        }
        static bool OnFrame(in GlassFit f, Vector2 a, Vector2 b) => Mathf.Abs(Mathf.Abs(a.x) - f.W / 2) < 6e-4f && Mathf.Abs(Mathf.Abs(b.x) - f.W / 2) < 6e-4f && a.x * b.x > 0 || Mathf.Abs(Mathf.Abs(a.y) - f.H / 2) < 6e-4f && Mathf.Abs(Mathf.Abs(b.y) - f.H / 2) < 6e-4f && a.y * b.y > 0;

        void Quad(int a) { Tri(ref _marks, ref _m, a, a + 1, a + 2); Tri(ref _marks, ref _m, a, a + 2, a + 3); }
        /// <summary>One crack: the shader widens it to a line of a few millimetres, at least a pixel.</summary>
        void Crack(GlassPane p, Vector2 a, Vector2 b, float from, float to, float born, float wide, float seed, bool thins)
        {
            ref var f = ref p.Fit; var d = (p.At(b) - p.At(a)).normalized; var first = _n; for (var i = 0; i < 4; i++) { var end = i is 1 or 2; Add(p.At(end ? b : a), f.N, new Vector4(d.x, d.y, d.z, i < 2 ? -1 : 1), new Vector4(Line, end ? to : from, born, seed), new Vector4(wide * 0.0011f, end && thins ? 0f : 1f, 0, 0)); } Quad(first);
        }
        /// <summary>The broken side of the glass, as thick as the glass is.</summary>
        void Side(GlassPane p, Vector2 a, Vector2 b, float seed)
        {
            ref var f = ref p.Fit; var half = Mathf.Max(f.T, 0.004f) * 0.5f; var d = (b - a).normalized; var o = f.U * d.y - f.V * d.x; var first = _n; for (var i = 0; i < 4; i++) { var end = i is 1 or 2; Add(p.At(end ? b : a) + f.N * (i < 2 ? -half : half), o, new Vector4(d.x, d.y, 0, i < 2 ? -1 : 1), new Vector4(Edge, end ? (b - a).magnitude : 0f, 0, seed), default); } Quad(first);
            Crack(p, a, b, 0, 0.01f, -100f, 1.3f, seed, false);
        }
        /// <summary>Glass ground to powder round a hole.</summary>
        void Crushed(GlassPane p, Vector2 h, float seed)
        {
            ref var f = ref p.Fit; const float r = 0.034f; var first = _n; for (var i = 0; i < 4; i++) { var q = new Vector2(i is 1 or 2 ? 1 : -1, i < 2 ? -1 : 1); Add(p.At(h + q * r), f.N, new Vector4(f.U.x, f.U.y, f.U.z, 1), new Vector4(Rim, q.x, q.y, seed), default); } Quad(first);
        }
        /// <summary>The whole pane as a net of cracks, see GlassCut.Net.</summary>
        public void Crazed(GlassPane p)
        {
            ref var f = ref p.Fit; var first = _n; ref var net = ref p.Net; for (var i = 0; i < 4; i++) { var q = new Vector2((i is 1 or 2 ? 0.5f : -0.5f) * f.W, (i < 2 ? -0.5f : 0.5f) * f.H); Add(p.At(q), f.N, new Vector4(p.Last.x, p.Last.y, p.Crazy, p.Falls), new Vector4(Net, q.x, q.y, net.X + net.Y * 256), new Vector4(f.W, f.H, net.Seed, 0)); } Quad(first);
        }

        public void Write(Mesh m)
        {
            m.Clear(false); m.SetVertexBufferParams(_n, Layout); m.SetVertexBufferData(_v, 0, 0, _n, 0, Quiet); m.SetIndexBufferParams(_g + _m, IndexFormat.UInt16); m.SetIndexBufferData(_glass, 0, 0, _g, Quiet); m.SetIndexBufferData(_marks, 0, _g, _m, Quiet);
            m.subMeshCount = 2; m.SetSubMesh(0, new SubMeshDescriptor(0, _g), Quiet); m.SetSubMesh(1, new SubMeshDescriptor(_g, _m), Quiet); m.bounds = new Bounds((_lo + _hi) / 2, _hi - _lo + Vector3.one * 0.05f);
        }
    }
}
