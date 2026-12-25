using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope
{
    /// <summary>Finds the panes of a map: flat sheets in meshes with a see-through glass material, however many share a mesh, and the colliders that belong to them. Runs once while the map loads.</summary>
    static class GlassFinder
    {
        /// <summary>Glass that stays whole although it has a collider of glass: it is cover, or people stand on it. By the name of its object.</summary>
        public static readonly string[] Whole = { "P_GlassRack" };
        /// <summary>Safety glass by the name of the object. Everything else is window glass. A GlassHint has the last word.</summary>
        static readonly string[] Safety = { "Curtain", "Door", "Car", "Van", "Truck" };

        static readonly Dictionary<Mesh, GlassMesh> Read = new(); static readonly Collider[] Near = new Collider[16];

        /// <summary>Adds the panes below these objects to the list, and to said the glass that stays whole.</summary>
        public static void Find(IEnumerable<GameObject> below, Transform root, List<GlassPane> panes, List<string> said)
        {
            Read.Clear(); var groups = new Dictionary<BoxCollider, List<GlassPane>>(); var renderers = new List<MeshRenderer>(); var mats = new List<Material>(); Physics.SyncTransforms(); var hidden = 0;
            foreach (var g in below) if (g.activeInHierarchy) { g.GetComponentsInChildren(false, renderers); foreach (var r in renderers) Look(r); }
            foreach (var (box, own) in groups) Split(box, own);
            foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude)) if (c.enabled && c.gameObject.layer == Layers.Default && !c.isTrigger && Surface.Of(c) == SurfaceType.Glass && !c.TryGetComponent<GlassPane>(out _)) said.Add(c.name);
            if (hidden > 0) said.Add($"{hidden} sheets behind other colliders"); Read.Clear();

            void Look(MeshRenderer r)
            {
                if (!r.enabled || r.gameObject.layer != Layers.Default) return; r.GetSharedMaterials(mats); GlassSheet sheet = null;
                for (var s = 0; s < mats.Count; s++)
                {
                    var m = mats[s]; if (!m || m.renderQueue < 2900 || !m.name.Contains("Glass") || m.name.StartsWith("M_Zm") || !r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh || s >= f.sharedMesh.subMeshCount) continue;
                    if (!Read.TryGetValue(f.sharedMesh, out var mesh)) Read[f.sharedMesh] = mesh = new GlassMesh(f.sharedMesh); sheet ??= new GlassSheet(r, f, mesh);
                    foreach (var fit in mesh.Panes(s, r.localToWorldMatrix))
                    {
                        BoxCollider box = null; var solid = false; var hits = Physics.OverlapBoxNonAlloc(fit.O, new Vector3(0.01f, 0.01f, 0.01f), Near, Quaternion.identity, 1 << Layers.Default | 1 << Layers.BulletClip, QueryTriggerInteraction.Ignore);
                        for (var i = 0; i < hits; i++) if (Near[i] is BoxCollider b && Surface.Of(b) == SurfaceType.Glass) box = b; else solid = true;
                        if (box ? Stays(box.transform) : solid || Stays(r.transform)) { if (!box) hidden++; continue; }
                        var hint = r.GetComponentInParent<GlassHint>(); if (box && !hint) hint = box.GetComponentInParent<GlassHint>(); if (hint && hint.kind == GlassHint.Kind.Never) continue;
                        var g = new GameObject("GlassPane") { layer = box ? Layers.Default : Layers.BulletClip }; g.transform.SetParent(root, false); g.transform.SetPositionAndRotation(fit.O, Quaternion.LookRotation(fit.N, fit.V)); var c = g.AddComponent<BoxCollider>(); c.size = new Vector3(fit.W, fit.H, Mathf.Max(fit.T, 0.02f)); g.AddComponent<SurfaceTag>().type = SurfaceType.Glass;
                        var pane = g.AddComponent<GlassPane>(); pane.Set(sheet, fit, c, m, hint ? hint.kind == GlassHint.Kind.Safety || hint.kind == GlassHint.Kind.Auto && IsSafety(r.transform) : IsSafety(r.transform), hint ? hint.hits : 0); pane.Passable = hint && hint.passable; panes.Add(pane);
                        if (!box) continue; if (!groups.TryGetValue(box, out var own)) groups[box] = own = new List<GlassPane>(); own.Add(pane);
                    }
                }
            }
        }
        static bool Stays(Transform t) { for (; t; t = t.parent) foreach (var n in Whole) if (t.name.StartsWith(n)) return true; return false; }
        static bool IsSafety(Transform t) { for (; t; t = t.parent) foreach (var n in Safety) if (t.name.Contains(n)) return true; return false; }

        /// <summary>
        /// One box of glass stood for a whole window with its bars. Now every pane has its own, the bars and panels between them are metal, and the old box only keeps bodies out, as it always did. An opening that is
        /// meant to be gone through lets go of them with its glass.
        /// </summary>
        static void Split(BoxCollider box, List<GlassPane> own)
        {
            var a = own[0].Fit; var t = box.transform; Vector3 lo = Vector3.one * 1e9f, hi = -lo; for (var i = 0; i < 8; i++) { var p = t.TransformPoint(box.center + Vector3.Scale(box.size, new Vector3((i & 1) - 0.5f, (i >> 1 & 1) - 0.5f, (i >> 2) - 0.5f))) - a.O; var q = new Vector3(Vector3.Dot(p, a.U), Vector3.Dot(p, a.V), Vector3.Dot(p, a.N)); lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q); }
            for (var axis = 0; axis < 2; axis++)
            {
                var from = lo[axis];
                while (from < hi[axis] - 0.004f)
                {
                    // The next stretch along this axis that no pane reaches into.
                    float next = hi[axis], end = from; foreach (var p in own) { var d = p.Fit.O - a.O; var mid = Vector3.Dot(d, axis == 0 ? a.U : a.V); var half = (axis == 0 ? p.Fit.W : p.Fit.H) / 2; if (mid + half <= from + 1e-3f) continue; if (mid - half <= from + 1e-3f) { end = Mathf.Max(end, mid + half); continue; } next = Mathf.Min(next, mid - half); }
                    if (end > from) { from = end; continue; } var wide = next - from; if (wide > 0.004f) Bar(axis, from + wide / 2, wide); from = next;
                }
            }
            foreach (var p in own) p.Shut = box; box.gameObject.layer = Layers.PlayerClip; if (own.Count > 1) foreach (var p in own) p.Passable = false;

            void Bar(int axis, float at, float wide)
            {
                var mid = (lo + hi) / 2; mid[axis] = at; var size = hi - lo; size[axis] = wide; var g = new GameObject("GlassFrame") { layer = wide > 0.3f ? Layers.Default : Layers.BulletClip }; g.transform.SetParent(own[0].transform.parent, false);
                g.transform.SetPositionAndRotation(a.O + a.U * mid.x + a.V * mid.y + a.N * mid.z, Quaternion.LookRotation(a.N, a.V)); g.AddComponent<BoxCollider>().size = size; g.AddComponent<SurfaceTag>().type = SurfaceType.Metal;
            }
        }
    }

    /// <summary>What a mesh with glass in it looks like to the processor, also when the build keeps it only on the graphics card.</summary>
    sealed class GlassMesh
    {
        public readonly Mesh Copy; public readonly Vector3[] V, N; public readonly Vector4[] T; public readonly Vector2[] Uv, Uv2; readonly int[] _weld; readonly Dictionary<int, List<int[]>> _parts = new();
        public GlassMesh(Mesh m)
        {
            Copy = m.isReadable ? m : Fetch(m); V = Copy.vertices; N = Copy.normals; T = Copy.tangents; Uv = Copy.uv; Uv2 = Copy.uv2; _weld = new int[V.Length]; var at = new Dictionary<Vector3Int, int>();
            for (var i = 0; i < V.Length; i++) { var k = Vector3Int.RoundToInt(V[i] * 5000f); if (!at.TryGetValue(k, out var w)) at[k] = w = i; _weld[i] = w; }
        }
        static Mesh Fetch(Mesh m)
        {
            var copy = new Mesh { name = m.name + " (glass)", indexFormat = m.indexFormat }; copy.SetVertexBufferParams(m.vertexCount, m.GetVertexAttributes());
            for (var s = 0; s < m.vertexBufferCount; s++) { using var b = m.GetVertexBuffer(s); var bytes = new byte[b.count * b.stride]; b.GetData(bytes); copy.SetVertexBufferData(bytes, 0, 0, bytes.Length, s); }
            using var idx = m.GetIndexBuffer(); var all = new byte[idx.count * idx.stride]; idx.GetData(all); copy.SetIndexBufferParams(idx.count, m.indexFormat); copy.SetIndexBufferData(all, 0, 0, all.Length); copy.subMeshCount = m.subMeshCount; for (var i = 0; i < m.subMeshCount; i++) copy.SetSubMesh(i, m.GetSubMesh(i), MeshUpdateFlags.DontRecalculateBounds); copy.bounds = m.bounds; return copy;
        }
        /// <summary>The panes of one material. Mostly each is a loose part of the mesh; in the sash windows of Blackridge they touch, and each is two triangles with their longest side in common.</summary>
        public IEnumerable<GlassFit> Panes(int sub, Matrix4x4 world)
        {
            const float least = 0.12f; var two = new int[8];
            foreach (var part in Parts(sub))
            {
                if (part.Length <= 4 * 60 && GlassFit.Try(this, part, world, out var fit)) { if (Mathf.Min(fit.W, fit.H) >= least) yield return fit; continue; }
                var half = new Dictionary<(int, int), int>();
                for (var i = 0; i < part.Length; i += 4)
                {
                    var k = Longest(part, i); if (!half.TryGetValue(k, out var other)) { half[k] = i; continue; } System.Array.Copy(part, other, two, 0, 4); System.Array.Copy(part, i, two, 4, 4);
                    if (GlassFit.Try(this, two, world, out fit) && Mathf.Min(fit.W, fit.H) >= least) { half.Remove(k); fit.Tris = (int[])two.Clone(); yield return fit; }
                }
            }
        }
        (int, int) Longest(int[] t, int i)
        {
            var best = 0f; var key = (0, 0); for (var k = 0; k < 3; k++) { int a = _weld[t[i + 1 + k]], b = _weld[t[i + 1 + (k + 1) % 3]]; var d = (V[a] - V[b]).sqrMagnitude; if (d > best) { best = d; key = a < b ? (a, b) : (b, a); } } return key;
        }
        /// <summary>The loose parts of one material, each as triples of vertices with their place in the index buffer first: start, a, b, c.</summary>
        List<int[]> Parts(int sub)
        {
            if (_parts.TryGetValue(sub, out var known)) return known; var t = Copy.GetTriangles(sub); var start = (int)Copy.GetIndexStart(sub); var up = new int[V.Length]; for (var i = 0; i < up.Length; i++) up[i] = i; int Top(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
            for (var i = 0; i < t.Length; i += 3) { var a = Top(_weld[t[i]]); up[Top(_weld[t[i + 1]])] = a; up[Top(_weld[t[i + 2]])] = a; }
            var parts = new Dictionary<int, List<int>>(); for (var i = 0; i < t.Length; i += 3) { var a = Top(_weld[t[i]]); if (!parts.TryGetValue(a, out var l)) parts[a] = l = new List<int>(); l.Add(start + i); l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]); }
            var made = new List<int[]>(); foreach (var l in parts.Values) made.Add(l.ToArray()); return _parts[sub] = made;
        }
    }

    /// <summary>A flat rectangular sheet in the world: middle, axes (U level, V up the pane, N out of it), size, and how its picture lies on it.</summary>
    struct GlassFit
    {
        public Vector3 O, U, V, N; public float W, H, T; public int[] Tris; public Face Front, Back; public bool Double;
        /// <summary>Normal, tangent and both sets of texture coordinates at a point of the pane.</summary>
        public struct Face { public Vector3 N; public Vector4 T; public Vector2 A, Au, Av, B, Bu, Bv; public Vector4 Uv(Vector2 p) => A + Au * p.x + Av * p.y; public Vector4 Uv2(Vector2 p) => B + Bu * p.x + Bv * p.y; }

        public static bool Try(GlassMesh m, int[] part, in Matrix4x4 world, out GlassFit f)
        {
            f = default; var best = 0f; var bestAt = -1; for (var i = 0; i < part.Length; i += 4) { var x = Vector3.Cross(world.MultiplyVector(m.V[part[i + 2]] - m.V[part[i + 1]]), world.MultiplyVector(m.V[part[i + 3]] - m.V[part[i + 1]])); if (x.sqrMagnitude > best) { best = x.sqrMagnitude; bestAt = i; f.N = x.normalized; } }
            if (bestAt < 0 || best < 1e-8f) return false; if (Mathf.Abs(f.N.y) > 0.7f) { if (f.N.y < 0) f.N = -f.N; } else if (m.N.Length > 0 && Vector3.Dot(world.MultiplyVector(m.N[part[bestAt + 1]]), f.N) < 0) f.N = -f.N;
            f.U = Mathf.Abs(f.N.y) > 0.98f ? Vector3.right : Vector3.Cross(Vector3.up, f.N).normalized; f.V = Vector3.Cross(f.N, f.U); var o = world.MultiplyPoint3x4(m.V[part[bestAt + 1]]); Vector3 lo = Vector3.one * 1e9f, hi = -lo; float front = 0, back = 0; int fa = -1, ba = -1;
            for (var i = 0; i < part.Length; i += 4)
            {
                for (var k = 1; k < 4; k++) { var d = world.MultiplyPoint3x4(m.V[part[i + k]]) - o; var q = new Vector3(Vector3.Dot(d, f.U), Vector3.Dot(d, f.V), Vector3.Dot(d, f.N)); lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q); }
                var a = Vector3.Cross(world.MultiplyVector(m.V[part[i + 2]] - m.V[part[i + 1]]), world.MultiplyVector(m.V[part[i + 3]] - m.V[part[i + 1]])) * 0.5f; var s = m.N.Length > 0 ? Vector3.Dot(world.MultiplyVector(m.N[part[i + 1]]).normalized, f.N) : 1f; if (Mathf.Abs(s) < 0.9f) continue; if (s > 0) { front += a.magnitude; fa = i; } else { back += a.magnitude; ba = i; }
            }
            var size = hi - lo; if (size.z > 0.06f || fa < 0 && ba < 0) return false; var flat = size.x * size.y; if (Mathf.Abs(Mathf.Max(front, back) - flat) > flat * 0.03f) return false;
            var mid = (lo + hi) / 2; f.O = o + f.U * mid.x + f.V * mid.y + f.N * mid.z; f.W = size.x; f.H = size.y; f.T = size.z; f.Tris = part; f.Double = fa >= 0 && ba >= 0; if (fa < 0) (fa, ba) = (ba, fa); f.Front = Lay(m, part, fa, world, f); f.Back = f.Double ? Lay(m, part, ba, world, f) : f.Front; return true;
        }
        static Face Lay(GlassMesh m, int[] part, int i, in Matrix4x4 world, in GlassFit f)
        {
            int a = part[i + 1], b = part[i + 2], c = part[i + 3]; Vector2 At(int k, in Matrix4x4 w, in GlassFit g) { var d = w.MultiplyPoint3x4(m.V[k]) - g.O; return new Vector2(Vector3.Dot(d, g.U), Vector3.Dot(d, g.V)); }
            Vector2 p = At(a, world, f), q = At(b, world, f) - p, r = At(c, world, f) - p; var det = GlassCut.Cross(q, r); var x = new Face { N = m.N.Length > 0 ? world.MultiplyVector(m.N[a]).normalized : f.N, T = new Vector4(f.U.x, f.U.y, f.U.z, 1) }; if (Mathf.Abs(det) < 1e-9f) return x;
            void Map(Vector2[] uv, out Vector2 o, out Vector2 u, out Vector2 v) { o = u = v = default; if (uv.Length == 0) return; Vector2 e = uv[b] - uv[a], g = uv[c] - uv[a]; u = (e * r.y - g * q.y) / det; v = (g * q.x - e * r.x) / det; o = uv[a] - u * p.x - v * p.y; }
            Map(m.Uv, out x.A, out x.Au, out x.Av); Map(m.Uv2, out x.B, out x.Bu, out x.Bv); return x;
        }
    }
}
