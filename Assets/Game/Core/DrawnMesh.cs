using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope
{
    /// <summary>What is drawn in a map, as the processor can read it, also in the finished game where most meshes live only on the graphics card.</summary>
    public static class DrawnMesh
    {
        /// <summary>A mesh whose corners can be read: the mesh itself, or a copy fetched from the graphics card.</summary>
        static Mesh Readable(Mesh m)
        {
            if (m.isReadable) return m;
            var copy = new Mesh { name = m.name, indexFormat = m.indexFormat }; copy.SetVertexBufferParams(m.vertexCount, m.GetVertexAttributes());
            for (var s = 0; s < m.vertexBufferCount; s++) { using var b = m.GetVertexBuffer(s); var bytes = new byte[b.count * b.stride]; b.GetData(bytes); copy.SetVertexBufferData(bytes, 0, 0, bytes.Length, s); }
            using var idx = m.GetIndexBuffer(); var all = new byte[idx.count * idx.stride]; idx.GetData(all); copy.SetIndexBufferParams(idx.count, m.indexFormat); copy.SetIndexBufferData(all, 0, 0, all.Length);
            copy.subMeshCount = m.subMeshCount; for (var i = 0; i < m.subMeshCount; i++) copy.SetSubMesh(i, m.GetSubMesh(i), MeshUpdateFlags.DontRecalculateBounds); copy.bounds = m.bounds; return copy;
        }

        /// <summary>Only the triangles that stop the eye, or only those cut out of a sheet (soft: leaves, nets, wire). Null when there are none.</summary>
        public static Mesh Shape(Mesh mesh, Material[] mats, bool soft)
        {
            var parts = new List<int>(); for (var s = 0; s < mesh.subMeshCount; s++) if (mats.Length > 0 && Opaque(mats[Mathf.Min(s, mats.Length - 1)], out var isSoft) && isSoft == soft && mesh.GetTopology(s) == MeshTopology.Triangles) parts.Add(s);
            if (parts.Count == 0) return null; var src = Readable(mesh); var at = new List<Vector3>(src.vertices); var idx = new List<int>();
            foreach (var s in parts)
            {
                var t = src.GetTriangles(s, true); idx.AddRange(t); var m = mats[Mathf.Min(s, mats.Length - 1)];
                if (m.HasFloat("_Cull") && m.GetFloat("_Cull") == 0f) 
                    for (var i = 0; i + 2 < t.Length; i += 3)   // drawn from both sides, like cloth: a back, 2 mm behind
                    {
                        Vector3 a = at[t[i]], b = at[t[i + 1]], c = at[t[i + 2]]; var off = Vector3.Cross(b - a, c - a).normalized * -0.002f; var n = at.Count; at.Add(a + off); at.Add(c + off); at.Add(b + off); idx.Add(n); idx.Add(n + 1); idx.Add(n + 2);
                    }
            }
            var only = new Mesh { name = mesh.name, indexFormat = IndexFormat.UInt32, vertices = at.ToArray() }; only.SetTriangles(idx, 0); if (src != mesh) Object.Destroy(src); return only;
        }

        /// <summary>Everything that stands still and is drawn, once each: of things with several levels of detail only the finest.</summary>
        public static List<MeshRenderer> Standing()
        {
            var not = new HashSet<Renderer>(); var all = new List<MeshRenderer>();
            foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude)) { var l = g.GetLODs(); for (var i = 1; i < l.Length; i++) foreach (var r in l[i].renderers) if (r && System.Array.IndexOf(l[0].renderers, r) < 0) not.Add(r); }
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (!r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly || not.Contains(r) || r.gameObject.layer is not (Layers.Default or Layers.BulletClip or Layers.PlayerClip)) continue;
                if (r.name.EndsWith("Marks") || r.name.EndsWith("Prints")) continue;   // holes and tracks, made while one plays
                if (!r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh || r.GetComponentInParent<Rigidbody>() || r.GetComponentInParent<Animator>() || r.GetComponentInParent<Actor>()) continue; all.Add(r);
            }
            return all;
        }

        /// <summary>Does this material stop the eye? Glass, water, decals and flares do not.</summary>
        static bool Opaque(Material m, out bool soft) { soft = m && (m.renderQueue is >= 2450 and < 2900 || m.IsKeywordEnabled("_ALPHATEST_ON")); return m && m.renderQueue < 2900; }
    }
}
