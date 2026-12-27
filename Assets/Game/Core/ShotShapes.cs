using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// Bullets and eyes meet what is drawn. Many things of the maps have a plain shape for bodies that is blunter than their picture: a smooth ramp in a flight of steps, a box round a railing, a pallet or a tent.
    /// While a map loads these shapes go to the layer Hull, where feet, bodies, grenades and floors find them as before, and the picture gets a collider of its own on the layer Drawn, only for bullets and sight.
    /// Measured by the scenario ShotSight. Things with a script of their own (panes, barriers, machines) keep what they have.
    /// </summary>
    public static class ShotShapes
    {
        /// <summary>For tests: maps as they were.</summary>
        public static bool Off;
        const int NoTouch = 1 << Layers.Hitbox | 1 << Layers.Viewmodel | 1 << Layers.PlayerClip | 1 << Layers.BulletClip | 1 << Layers.Interact;   // whom the layer Default does not touch either

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Off = false; SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; }
        static void Loaded(Scene s, LoadSceneMode _) { if (!Off && (s.name.StartsWith("MP_") || s.name.StartsWith("ZM_"))) { Fit(); Debug.Log($"[HS] shapes on {s.name}: {Report}"); } }

        static string Report;
        static void Fit()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); var own = new Dictionary<Transform, List<MeshRenderer>>(); var loose = new List<MeshRenderer>();
            foreach (var r in DrawnMesh.Standing()) { var p = Prop(r.transform); if (!p) { loose.Add(r); continue; } if (!own.TryGetValue(p, out var l)) own[p] = l = new(); l.Add(r); }
            var wanted = new Dictionary<MeshRenderer, Collider>(); var plain = new List<(Collider c, List<MeshRenderer> of)>();
            foreach (var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude))
            {
                if (!c.enabled || c.isTrigger || c.gameObject.layer != Layers.Default || c.attachedRigidbody || c is TerrainCollider || Surface.Of(c) == SurfaceType.Glass || Scripted(c.transform)) continue;
                var mesh = c as MeshCollider; var ramp = mesh && mesh.sharedMesh && mesh.sharedMesh.name.EndsWith("Ramp", StringComparison.Ordinal); if (mesh && !mesh.convex && !ramp) continue;
                var prop = Prop(c.transform); var of = new List<MeshRenderer>();
                if (prop) { if (own.TryGetValue(prop, out var l)) of.AddRange(l); }
                else if (c.TryGetComponent<MeshRenderer>(out var self) && self.enabled) { if (!ramp) continue; of.Add(self); }   // a plain box that is drawn as a box
                else { var b = c.bounds; foreach (var r in loose) if (r.bounds.Intersects(b) && !r.TryGetComponent<Collider>(out _)) of.Add(r); foreach (var l in own.Values) foreach (var r in l) if (r.bounds.Intersects(b)) of.Add(r); }
                if (of.Count == 0) continue; plain.Add((c, of)); foreach (var r in of) wanted.TryAdd(r, c);
            }
            var shapes = new Dictionary<(Mesh, Material), Mesh>(); var bake = new List<EntityId>(); long tris = 0; var bad = new HashSet<MeshRenderer>(); var good = new HashSet<MeshRenderer>(); var todo = new List<(MeshRenderer r, Mesh m, PhysicsMaterial of)>(); var hulls = 0;
            foreach (var (r, c) in wanted)
            {
                if (r.TryGetComponent<MeshCollider>(out var has) && !has.convex && has.gameObject.layer == Layers.Default && !has.sharedMesh.name.EndsWith("Ramp", StringComparison.Ordinal)) { good.Add(r); continue; }
                var mesh = r.GetComponent<MeshFilter>().sharedMesh; var mats = r.sharedMaterials; var key = (mesh, mats.Length > 0 ? mats[0] : null);
                if (!shapes.TryGetValue(key, out var shape)) { try { shape = DrawnMesh.Shape(mesh, mats, false); } catch (Exception) { bad.Add(r); continue; } shapes[key] = shape; if (shape) { bake.Add(shape.GetEntityId()); tris += shape.GetIndexCount(0) / 3; } }
                if (shape) { good.Add(r); todo.Add((r, shape, c.sharedMaterial)); }
            }
            foreach (var (c, of) in plain) if (of.Exists(good.Contains) && !of.Exists(bad.Contains)) { Hull(c); hulls++; }   // what cannot be read keeps its plain shape for everything
            var flat = new HashSet<string>(); var read = clock.ElapsedMilliseconds; Parallel.For(0, bake.Count, i => Physics.BakeMesh(bake[i], false));
            foreach (var (r, m, c) in todo) { var g = new GameObject("Drawn") { layer = Layers.Drawn }; g.transform.SetParent(r.transform, false); var d = g.AddComponent<MeshCollider>(); d.excludeLayers = ~0; d.sharedMaterial = c; d.sharedMesh = m; if (d.bounds.size.sqrMagnitude < 1e-8f) flat.Add(r.name); }
            Report = $"{hulls} plain shapes only for bodies, {todo.Count} pictures for bullets, {bake.Count} meshes, {tris} triangles, {bad.Count} unreadable, {read} ms read, {clock.ElapsedMilliseconds} ms in all{(flat.Count > 0 ? ", no shape: " + string.Join(", ", flat) : "")}";
        }

        /// <summary>Moves a collider to the layer of the hulls: with its object, or, where that object is drawn too, to one of its own, so that mirrors and lamps still see the picture.</summary>
        static void Hull(Collider c)
        {
            if (c.TryGetComponent<Renderer>(out _))
            {
                var g = new GameObject(c.name); g.transform.SetParent(c.transform, false); Collider to;
                if (c is BoxCollider b) { var n = g.AddComponent<BoxCollider>(); n.center = b.center; n.size = b.size; to = n; }
                else if (c is MeshCollider m) { var n = g.AddComponent<MeshCollider>(); n.convex = m.convex; n.cookingOptions = m.cookingOptions; n.sharedMesh = m.sharedMesh; to = n; }
                else if (c is CapsuleCollider k) { var n = g.AddComponent<CapsuleCollider>(); n.center = k.center; n.radius = k.radius; n.height = k.height; n.direction = k.direction; to = n; }
                else if (c is SphereCollider s) { var n = g.AddComponent<SphereCollider>(); n.center = s.center; n.radius = s.radius; to = n; }
                else { UnityEngine.Object.DestroyImmediate(g); return; }
                to.sharedMaterial = c.sharedMaterial; UnityEngine.Object.DestroyImmediate(c); c = to;
            }
            c.gameObject.layer = Layers.Hull; c.excludeLayers |= NoTouch;
        }

        /// <summary>The prop this is a part of, or null.</summary>
        static Transform Prop(Transform t) { Transform found = null; for (; t; t = t.parent) if (t.name.StartsWith("P_", StringComparison.Ordinal)) found = t; return found; }
        static bool Scripted(Transform t) { for (; t && t.parent; t = t.parent) foreach (var m in t.GetComponents<MonoBehaviour>()) if (m && m is not SurfaceTag) return true; return t && t.name.StartsWith("P_GlassRack", StringComparison.Ordinal); }
    }
}
