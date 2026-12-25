using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope
{
    /// <summary>
    /// Muzzle flashes in one mesh: a star that faces the eye and tongues that lie along the barrel. Written once per shot, the shader does the burning. One copy lives in the world for everybody's guns,
    /// one in the gun camera, where it sticks to the player's own muzzle.
    /// </summary>
    public class FlashBatch
    {
        [StructLayout(LayoutKind.Sequential)] struct Vertex { public Vector3 At; public Vector4 Color, Quad, Way, Time; }
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
        readonly int _max; readonly Mesh _mesh; readonly NativeArray<Vertex> _v; readonly MeshRenderer _r; int _next; float _until;
        public readonly Transform T;

        public FlashBatch(string name, Material material, int max, int layer, Transform root)
        {
            _max = max; _v = new NativeArray<Vertex>(max * 4, Allocator.Persistent); _mesh = new Mesh { name = name }; _mesh.MarkDynamic();
            _mesh.SetVertexBufferParams(max * 4, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Color, dimension: 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, dimension: 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, dimension: 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord2, dimension: 4));
            var idx = new int[max * 6]; for (var i = 0; i < max; i++) { var o = i * 6; var b = i * 4; idx[o] = b; idx[o + 1] = b + 1; idx[o + 2] = b + 2; idx[o + 3] = b + 2; idx[o + 4] = b + 1; idx[o + 5] = b + 3; }
            _mesh.SetVertexBufferData(_v, 0, 0, _v.Length, 0, Quiet); _mesh.SetIndices(idx, MeshTopology.Triangles, 0, false); _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000);
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = layer }; T = g.transform; T.SetParent(root, false); g.GetComponent<MeshFilter>().sharedMesh = _mesh; _r = g.GetComponent<MeshRenderer>(); _r.sharedMaterial = material; _r.shadowCastingMode = ShadowCastingMode.Off; _r.receiveShadows = false; _r.lightProbeUsage = LightProbeUsage.Off; _r.reflectionProbeUsage = ReflectionProbeUsage.Off; _r.enabled = false;
        }
        public void Dispose() { if (_v.IsCreated) _v.Dispose(); if (_mesh) Object.Destroy(_mesh); }
        /// <summary>The gun is gone from the hands.</summary>
        public void Stop() { _until = 0f; _r.enabled = false; }
        /// <summary>Nothing burning, nothing drawn.</summary>
        public void Tick() { if (_r.enabled && Time.time >= _until) _r.enabled = false; }

        /// <summary>One shot. Position and rotation are the muzzle's, in this batch's own space.</summary>
        public void Add(in VfxLibrary.FlashKind k, Vector3 p, Quaternion r, float scale, Color tint)
        {
            var c = new Vector4(tint.r, tint.g, tint.b, k.heat); var life = 0.030f + 0.02f * k.star; _until = Mathf.Max(_until, Time.time + life * 1.2f); _r.enabled = true;   // two pictures at 60 a second, the first one white-hot, and an ember in the third
            for (var i = 0; i < k.tongues; i++)
            {
                var way = r * Quaternion.Euler(0, 0, Random.Range(0f, 360f)) * Quaternion.Euler(Random.Range(0f, k.spread), 0, 0) * Vector3.forward; var l = k.tongue * scale * Random.Range(0.7f, 1.1f);
                Quad(p, c, new Vector2(Random.Range(0, 4), 3), new Vector4(way.x, way.y, way.z, l), life * Random.Range(0.75f, 0.95f), l * 0.5f, 0);
            }
            // A star that may lie any way round is turned at random; the jets of a muzzle brake stay level with the gun.
            var up = r * Vector3.up; Quad(p + r * Vector3.forward * (k.star * scale * 0.12f), c, new Vector2(k.cell % 4 + Random.Range(0, k.cells), k.cell / 4), new Vector4(up.x, up.y, up.z, 0), life * Random.Range(0.9f, 1.1f), k.star * scale * Random.Range(0.44f, 0.56f), Random.Range(-k.roll, k.roll) * Mathf.Deg2Rad);
        }

        void Quad(Vector3 at, Vector4 color, Vector2 cell, Vector4 way, float life, float half, float roll)
        {
            var i = _next; _next = (_next + 1) % _max; var a = _v; var v = new Vertex { At = at, Color = color, Way = way, Time = new Vector4(Time.time, life, half, roll) };
            if (Random.value < 0.5f) cell.x = -1 - cell.x;   // every second one mirrored
            for (var j = 0; j < 4; j++) { v.Quad = new Vector4((j & 1) * 2 - 1, (j >> 1) * 2 - 1, cell.x, cell.y); a[i * 4 + j] = v; }
            _mesh.SetVertexBufferData(_v, i * 4, i * 4, 4, 0, Quiet);
        }
    }
}
