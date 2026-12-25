using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope
{
    /// <summary>Tracers or vapour lines in one mesh. Written once per shot; the shader does the flying.</summary>
    public class StreakBatch
    {
        [StructLayout(LayoutKind.Sequential)] struct Vertex { public Vector3 Corner; public Vector4 Color, From, To, P; }
        readonly int _max; readonly Mesh _mesh; readonly NativeArray<Vertex> _v; int _next;
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

        public StreakBatch(string name, Material material, int max, Transform root)
        {
            _max = max; _v = new NativeArray<Vertex>(max * 4, Allocator.Persistent); _mesh = new Mesh { name = name }; _mesh.MarkDynamic();
            _mesh.SetVertexBufferParams(max * 4, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Color, dimension: 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, dimension: 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, dimension: 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord2, dimension: 4));
            var idx = new int[max * 6]; for (var i = 0; i < max; i++) { var o = i * 6; var b = i * 4; idx[o] = b; idx[o + 1] = b + 1; idx[o + 2] = b + 2; idx[o + 3] = b + 2; idx[o + 4] = b + 1; idx[o + 5] = b + 3; }
            _mesh.SetVertexBufferData(_v, 0, 0, _v.Length, 0, Quiet); _mesh.SetIndices(idx, MeshTopology.Triangles, 0, false); _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000);
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(root, false); g.GetComponent<MeshFilter>().sharedMesh = _mesh; var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
        public void Dispose() { if (_v.IsCreated) _v.Dispose(); if (_mesh) Object.Destroy(_mesh); }

        public void Add(Vector3 from, Vector3 to, float speed, float length, float width, Vector4 color, float life)
        {
            var i = _next; _next = (_next + 1) % _max; var a = _v; var v = new Vertex { Color = color, From = new Vector4(from.x, from.y, from.z, speed), To = new Vector4(to.x, to.y, to.z, length), P = new Vector4(Time.time, width, Random.value * 10f, life) };
            for (var j = 0; j < 4; j++) { v.Corner = new Vector3((j & 1) * 2 - 1, j >> 1, 0); a[i * 4 + j] = v; }
            _mesh.SetVertexBufferData(_v, i * 4, i * 4, 4, 0, Quiet);
        }
    }
}
