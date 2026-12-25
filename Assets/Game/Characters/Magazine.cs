using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The magazine of a soldier's gun, as a thing of its own while he changes it. The gun's model has it built in, and the same model without it is there too, for long magazines (Core/GearModels.cs): while it is out the gun wears that one,
    /// and the magazine itself is cut out of the first, once for each kind of gun. A long magazine is a piece of its own already and only has to move.
    /// </summary>
    sealed class Magazine
    {
        static readonly Dictionary<Mesh, Mesh> Cut = new(); static readonly MaterialPropertyBlock Block = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Cut.Clear();

        Transform _gun, _it, _old; bool _own; Vector3 _home; Quaternion _seat; readonly List<(MeshFilter Shown, Mesh Full, Mesh Bare)> _gunMeshes = new(); Vector3 _fallAt, _fallSpeed; Quaternion _fallTurn; float _fell = -9f;
        public bool Out { get; private set; }
        /// <summary>A pistol's empty magazine drops by itself; the others are taken out by hand.</summary>
        public bool Falls { get; private set; }

        /// <summary>Null when the gun has none that can be taken out.</summary>
        public static Magazine Of(WorldWeapon gun, WeaponDef def)
        {
            var box = System.Array.Find(GunTakes.Magazines, b => b.Gun == def.id); if (!gun || box.Gun == null) return null; var m = new Magazine { _gun = gun.transform, Falls = def.weaponClass == WeaponClass.Pistol }; var meshes = gun.GetComponentsInChildren<MeshFilter>(true);
            foreach (var t in gun.GetComponentsInChildren<Transform>(true)) if (t.name == GearModels.Mount(GearSlot.Magazine) && t.childCount > 0) { m._it = t.GetChild(0); m._home = m._gun.InverseTransformPoint(m._it.position); m._seat = Quaternion.Inverse(m._gun.rotation) * m._it.rotation; return m; }
            for (var lod = 0; lod < 2; lod++)
            {
                var shown = System.Array.Find(meshes, f => f.name == $"{def.id}_LOD{lod}"); if (!shown) return null; var full = shown.sharedMesh; var worn = System.Array.Find(meshes, f => f != shown && f.sharedMesh == full) is { } other ? other.name : shown.name;
                var bare = System.Array.Find(meshes, f => f.name == worn.Insert(worn.LastIndexOf("_LOD", System.StringComparison.Ordinal), "_noMagazine")); if (!bare) return null; m._gunMeshes.Add((shown, full, bare.sharedMesh));
            }
            var from = m._gunMeshes[0].Shown.transform; if (!Cut.TryGetValue(m._gunMeshes[0].Full, out var piece)) Cut[m._gunMeshes[0].Full] = piece = Piece(m._gunMeshes[0].Full, m._gun.worldToLocalMatrix * from.localToWorldMatrix, box.Low, box.High); if (!piece) return null;
            m._own = true; m._seat = Quaternion.identity; m._it = Make("Magazine", m._gun, piece, from.gameObject.layer); return m;
        }
        static Transform Make(string name, Transform on, Mesh mesh, int layer) { var g = new GameObject(name) { layer = layer }; g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>(); g.SetActive(false); return g.transform; }

        /// <summary>Puts it where a hand holds it. at, turn: where the gun's own space would be, had the gun gone along with its magazine.</summary>
        public void Hold(Vector3 at, Quaternion turn, bool seen)
        {
            if (!Out) { Out = true; if (_own) { foreach (var (shown, _, bare) in _gunMeshes) shown.sharedMesh = bare; Paint(_it); } } if (_it.gameObject.activeSelf != seen) _it.gameObject.SetActive(seen); _it.SetPositionAndRotation(at + turn * _home, turn * _seat);
        }
        /// <summary>Back in the gun.</summary>
        public void Seat()
        {
            if (!Out) return; Out = false; _it.SetPositionAndRotation(_gun.TransformPoint(_home), _gun.rotation * _seat); _it.gameObject.SetActive(!_own); if (_own) foreach (var (shown, full, _) in _gunMeshes) shown.sharedMesh = full;
        }
        void Paint(Transform t) { var from = _gunMeshes[0].Shown.GetComponent<MeshRenderer>(); var r = t.GetComponent<MeshRenderer>(); r.sharedMaterial = from.sharedMaterial; from.GetPropertyBlock(Block); r.SetPropertyBlock(Block); }

        /// <summary>He dies while it is out: the gun falls without it.</summary>
        public void Lose() { if (Out) _it.gameObject.SetActive(false); }

        /// <summary>The empty one falls to the ground and lies there for a while.</summary>
        public void Drop(Vector3 speed)
        {
            if (!_own) return; if (!_old) _old = Make("Magazine", null, _it.GetComponent<MeshFilter>().sharedMesh, _it.gameObject.layer); Paint(_old); _fell = Time.time; _fallAt = _gun.position; _fallTurn = _gun.rotation; _fallSpeed = speed - _gun.up * 0.6f; _landed = default; _old.gameObject.SetActive(true); Fall(_gun.position.y - 9f);
        }
        public void Fall(float floor)
        {
            if (!_old || !_old.gameObject.activeSelf) return; var t = Time.time - _fell; if (t > 4f) { _old.gameObject.SetActive(false); return; }
            var c = _old.GetComponent<MeshFilter>().sharedMesh.bounds.center; var at = _fallAt + _fallTurn * c + _fallSpeed * t + Physics.gravity * (0.5f * t * t); var turn = _fallTurn * Quaternion.Euler(150f * t, 0f, 60f * t);
            if (_landed != default || at.y < floor + 0.02f) { if (_landed == default) { _landed = new Vector3(at.x, floor + 0.014f, at.z); _lies = Quaternion.LookRotation(turn * Vector3.forward, Vector3.up); _lies = Quaternion.Euler(0f, _lies.eulerAngles.y, 90f); } at = _landed; turn = _lies; }
            _old.SetPositionAndRotation(at - turn * c, turn);
        }
        Vector3 _landed; Quaternion _lies;
        public void Clear() { Seat(); if (_old) _old.gameObject.SetActive(false); }
        public void Destroy() { if (_old) Object.Destroy(_old.gameObject); }

        /// <summary>The parts of a mesh that lie wholly inside a box, corners welded where they touch.</summary>
        static Mesh Piece(Mesh from, Matrix4x4 to, Vector3 low, Vector3 high)
        {
            if (!from.isReadable) return null; const float Slack = 0.002f; var v = from.vertices; var tri = from.triangles; var root = new int[v.Length]; var outside = new bool[v.Length]; var same = new Dictionary<Vector3Int, int>(v.Length);
            for (var i = 0; i < v.Length; i++) { v[i] = to.MultiplyPoint3x4(v[i]); var key = Vector3Int.RoundToInt(v[i] * 20000f); if (!same.TryGetValue(key, out root[i])) same[key] = root[i] = i; }
            int Top(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
            for (var i = 0; i < tri.Length; i += 3) { var a = Top(tri[i]); root[Top(tri[i + 1])] = a; root[Top(tri[i + 2])] = a; }
            for (var i = 0; i < v.Length; i++) { var p = v[i]; if (p.x < low.x - Slack || p.y < low.y - Slack || p.z < low.z - Slack || p.x > high.x + Slack || p.y > high.y + Slack || p.z > high.z + Slack) outside[Top(i)] = true; }
            var n = from.normals; var tan = from.tangents; var uv = from.uv; var index = new Dictionary<int, int>(); var pv = new List<Vector3>(); var pn = new List<Vector3>(); var pt = new List<Vector4>(); var pu = new List<Vector2>(); var pi = new List<int>();
            for (var i = 0; i < tri.Length; i += 3)
            {
                if (outside[Top(tri[i])]) continue; for (var k = 0; k < 3; k++) { var o = tri[i + k]; if (!index.TryGetValue(o, out var at)) { index[o] = at = pv.Count; pv.Add(v[o]); pn.Add(to.MultiplyVector(n[o]).normalized); if (tan.Length > 0) { var w = to.MultiplyVector(tan[o]).normalized; pt.Add(new Vector4(w.x, w.y, w.z, tan[o].w)); } pu.Add(uv[o]); } pi.Add(at); }
            }
            if (pi.Count == 0) return null; var mesh = new Mesh { name = "Magazine" }; mesh.SetVertices(pv); mesh.SetNormals(pn); if (pt.Count > 0) mesh.SetTangents(pt); mesh.SetUVs(0, pu); mesh.SetTriangles(pi, 0); mesh.RecalculateBounds(); mesh.UploadMeshData(true); return mesh;
        }
    }
}
