using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope
{
    /// <summary>All marks of one atlas in a single mesh: one draw call, no per-frame work except for marks on things that move. The oldest mark is replaced when full.</summary>
    public class DecalBatch
    {
        [StructLayout(LayoutKind.Sequential)] struct Vertex { public Vector3 P; public Color32 C; public Vector4 R0, R1, R2, Uv, T; }
        struct Mark { public Transform On; public Matrix4x4 Local, Last; }
        readonly int _max, _grid; readonly Mesh _mesh; readonly NativeArray<Vertex> _v; readonly Mark[] _marks; int _next, _moving;
        static readonly Vector3[] Corner = { new(-.5f, -.5f, -.5f), new(.5f, -.5f, -.5f), new(.5f, .5f, -.5f), new(-.5f, .5f, -.5f), new(-.5f, -.5f, .5f), new(.5f, -.5f, .5f), new(.5f, .5f, .5f), new(-.5f, .5f, .5f) };
        static readonly int[] Tris = { 0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7, 0, 1, 5, 0, 5, 4, 3, 7, 6, 3, 6, 2, 0, 4, 7, 0, 7, 3, 1, 2, 6, 1, 6, 5 };
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

        public DecalBatch(string name, Material material, int max, int grid, Transform root)
        {
            _max = max; _grid = grid; _marks = new Mark[max]; _v = new NativeArray<Vertex>(max * 8, Allocator.Persistent); _mesh = new Mesh { name = name }; _mesh.MarkDynamic();
            _mesh.SetVertexBufferParams(max * 8, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, dimension: 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, dimension: 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord2, dimension: 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord3, dimension: 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord4, dimension: 4));
            var idx = new int[max * 36]; for (var i = 0; i < idx.Length; i++) idx[i] = i / 36 * 8 + Tris[i % 36];
            _mesh.SetVertexBufferData(_v, 0, 0, _v.Length, 0, Quiet); _mesh.indexFormat = IndexFormat.UInt32; _mesh.SetIndices(idx, MeshTopology.Triangles, 0, false); _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000);
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(root, false); g.GetComponent<MeshFilter>().sharedMesh = _mesh; var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }
        public void Dispose() { if (_v.IsCreated) _v.Dispose(); if (_mesh) Object.Destroy(_mesh); }

        /// <summary>rotation: +Z out of the surface, +Y up in the picture.</summary>
        public void Add(int cell, Vector3 p, Quaternion rotation, float size, float depth, Color32 tint, float life, float grow, Transform on)
        {
            var i = _next; _next = (_next + 1) % _max; var m = Matrix4x4.TRS(p, rotation, new Vector3(size, size, depth)); var s = 1f / _grid;
            ref var k = ref _marks[i]; if (k.On) _moving--; k.On = on; if (on) { _moving++; k.Last = on.localToWorldMatrix; k.Local = on.worldToLocalMatrix * m; }
            // Row 0 of the picture is at the top of the texture.
            Write(i, m, tint, new Vector4(cell % _grid * s, 1f - (cell / _grid + 1) * s, s, s), new Vector4(Time.time, life, grow, 0));
        }
        void Write(int i, in Matrix4x4 m, Color32 c, Vector4 uv, Vector4 t)
        {
            var inv = m.inverse; Vector4 r0 = inv.GetRow(0), r1 = inv.GetRow(1), r2 = inv.GetRow(2); var a = _v;
            for (var j = 0; j < 8; j++) a[i * 8 + j] = new Vertex { P = m.MultiplyPoint3x4(Corner[j]), C = c, R0 = r0, R1 = r1, R2 = r2, Uv = uv, T = t };
            _mesh.SetVertexBufferData(_v, i * 8, i * 8, 8, 0, Quiet);
        }
        public void Tick()
        {
            if (_moving <= 0) return;
            for (var i = 0; i < _max; i++)
            {
                ref var k = ref _marks[i]; if (ReferenceEquals(k.On, null)) continue;
                var old = _v[i * 8];
                if (!k.On || !k.On.gameObject.activeInHierarchy) { k.On = null; _moving--; Write(i, Matrix4x4.identity, old.C, old.Uv, Vector4.zero); continue; }
                var now = k.On.localToWorldMatrix; if (now == k.Last) continue; k.Last = now; Write(i, now * k.Local, old.C, old.Uv, old.T);
            }
        }
        public void Clear() { for (var i = 0; i < _marks.Length; i++) _marks[i] = default; _moving = 0; var a = _v; for (var i = 0; i < a.Length; i++) a[i] = default; _mesh.SetVertexBufferData(_v, 0, 0, _v.Length, 0, Quiet); }
    }
}
