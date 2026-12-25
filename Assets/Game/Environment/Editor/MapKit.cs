using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random = System.Random;

namespace Hardscope.EditorTools
{
    /// <summary>A hole in a wall. x = metres along the wall from its start, y = sill height.</summary>
    public struct Opening { public float X, Y, W, H; public Opening(float x, float y, float w, float h) { X = x; Y = y; W = w; H = h; } public static Opening Door(float x, float w = 1.2f, float h = 2.2f) => new(x, 0, w, h); public static Opening Window(float x, float w = 1.4f, float h = 1.2f, float sill = 1f) => new(x, sill, w, h); }

    /// <summary>
    /// Builds a map scene from code. UVs are world metres (so M_ surfaces tile at true size and line up between pieces), edges are chamfered so they catch light, everything is
    /// static, lightmap-unwrapped, and has a collider with the right PhysicsMaterial. Typical use:
    ///   var k = new MapKit("Drydock", "MP_Drydock"); var conc = k.Surface("ConcreteWet");
    ///   k.Slab("Quay", new Vector3(-30, 0, -20), new Vector3(30, 0, 20), 0.4f, conc);  k.Wall("Shed_N", a, b, 5, 0.3f, brick, plaster, Opening.Door(4));  k.Prop("Container20_Rust", pos, 90);
    ///   k.Finish("draft");
    /// </summary>
    public class MapKit
    {
        public readonly string Dir, SceneName; public readonly Transform Root; public readonly MapInfo Info; Transform _parent; readonly List<Mesh> _meshes = new(); readonly Dictionary<string, GameObject> _prefabs = new(); readonly Dictionary<Material, string> _surface = new(); readonly HashSet<string> _missing = new();
        public MapKit(string folder, string sceneName)
        {
            Dir = folder.StartsWith("Assets/") ? folder : "Assets/Game/Maps/" + folder; SceneName = sceneName; Directory.CreateDirectory(Dir); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Root = new GameObject(sceneName).transform; Info = Root.gameObject.AddComponent<MapInfo>(); _parent = Root;
        }
        /// <summary>Everything created until the next Group goes under this name.</summary>
        public Transform Group(string name, Transform under = null) { _parent = new GameObject(name).transform; _parent.SetParent(under ? under : Root, false); return _parent; }
        /// <summary>Puts what follows straight under an existing transform, for example the meshes of a door under its marker.</summary>
        public Transform Under(Transform t) => _parent = t;
        /// <summary>Puts an object you made yourself into the current group.</summary>
        public GameObject Adopt(GameObject g) { g.transform.SetParent(_parent, false); return g; }
        /// <summary>Other maps' folders whose props and surfaces this map uses as well, searched after its own and the shared ones. Costs no space, but their owners may change them.</summary>
        public string[] Borrow = Array.Empty<string>();
        IEnumerable<string> Homes(string kind, string name) => new[] { $"{Dir}/{kind}/{name}", $"Assets/Game/Environment/{kind}/{name}" }.Concat(Borrow.Select(b => $"Assets/Game/Maps/{b}/{kind}/{name}"));
        /// <summary>M_&lt;name&gt; from this map's Surfaces folder or the shared one.</summary>
        public Material Surface(string name)
        {
            foreach (var d in Homes("Surfaces", name))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"{d}/M_{name}.mat"); if (!m) continue;
                var j = $"{d}/surface.json"; if (File.Exists(j)) { var t = File.ReadAllText(j); var i = t.IndexOf("\"surface\"", StringComparison.Ordinal); if (i > 0) _surface[m] = "S_" + t.Substring(i).Split('"')[3]; }
                return m;
            }
            throw new Exception("No surface called " + name + ". Make it with Tools/assets/surface.py and run PropBuilder.BuildAll");
        }
        public void SetPhysics(Material m, SurfaceType s) => _surface[m] = "S_" + s;
        public SurfaceType SurfaceOf(Material m) => _surface.TryGetValue(m, out var s) && Enum.TryParse(s[2..], out SurfaceType t) ? t : SurfaceType.Concrete;

        // ---------------------------------------------------------------- geometry
        sealed class Geo
        {
            public readonly List<Vector3> V = new(), N = new(); public readonly List<Vector2> U = new(); public readonly List<List<int>> T = new(); public readonly List<Material> M = new();
            public int Sub(Material m) { var i = M.IndexOf(m); if (i < 0) { i = M.Count; M.Add(m); T.Add(new List<int>()); } return i; }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, Vector3 uvAxis, Material m)
            {
                var g = Vector3.Cross(b - a, c - a); if (g.sqrMagnitude < 1e-10f) g = Vector3.Cross(c - a, d - a); if (g.sqrMagnitude < 1e-10f) return;
                var i = V.Count; V.AddRange(new[] { a, b, c, d }); N.AddRange(new[] { na, nb, nc, nd }); foreach (var p in new[] { a, b, c, d }) U.Add(Planar(p, uvAxis));
                var t = T[Sub(m)]; if (Vector3.Dot(g, na + nb + nc + nd) >= 0) t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); else t.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Material m) => Quad(a, b, c, d, n, n, n, n, n, m);
            static Vector2 Planar(Vector3 p, Vector3 n) { var x = Mathf.Abs(n.x); var y = Mathf.Abs(n.y); var z = Mathf.Abs(n.z); return y >= x && y >= z ? new Vector2(p.x, p.z) : x >= z ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y); }
        }

        GameObject Emit(string name, Geo g, bool collide = true, PhysicsMaterial phys = null, bool lightmap = true, float lmScale = 1f)
        {
            // Geometry is authored in world space; move the pivot to the bounds' bottom centre.
            var b = new Bounds(g.V[0], Vector3.zero); foreach (var v in g.V) b.Encapsulate(v); var pivot = new Vector3(b.center.x, b.min.y, b.center.z);
            var mesh = new Mesh { name = name, indexFormat = g.V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; mesh.SetVertices(g.V.Select(v => v - pivot).ToList()); mesh.SetNormals(g.N); mesh.SetUVs(0, g.U); mesh.subMeshCount = g.T.Count;
            for (var i = 0; i < g.T.Count; i++) mesh.SetTriangles(g.T[i], i); mesh.RecalculateTangents(); mesh.RecalculateBounds(); if (lightmap) Unwrapping.GenerateSecondaryUVSet(mesh, new UnwrapParam { angleError = 0.08f, areaError = 0.15f, hardAngle = 60, packMargin = 0.012f }); _meshes.Add(mesh);
            var go = new GameObject(name); go.transform.SetParent(_parent, false); go.transform.SetPositionAndRotation(pivot, Quaternion.identity); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = g.M.ToArray(); r.receiveGI = lightmap ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes; r.scaleInLightmap = lmScale;
            if (collide) { var c = go.AddComponent<MeshCollider>(); c.sharedMesh = mesh; c.sharedMaterial = phys ? phys : Phys(g.M[0]); }
            GameObjectUtility.SetStaticEditorFlags(go, lightmap ? (StaticEditorFlags)~0 : (StaticEditorFlags)~0 & ~StaticEditorFlags.ContributeGI); return go;
        }
        PhysicsMaterial Phys(Material m) => CalibrationScene.Phys(m && _surface.TryGetValue(m, out var s) ? s : "S_Concrete");

        /// <summary>Chamfered box between two corners or by centre and size, optionally rotated about its centre.</summary>
        public GameObject Box(string name, Vector3 center, Vector3 size, Material m, float chamfer = 0.012f, Quaternion? rotation = null, bool collide = true, Material top = null, float lm = 1f)
        {
            var g = new Geo(); AddBox(g, center, size, m, chamfer, rotation ?? Quaternion.identity, top); var go = Emit(name, g, false, null, true, lm);
            if (collide) { if (rotation is { } q && q != Quaternion.identity) { var c = go.AddComponent<MeshCollider>(); c.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh; c.convex = true; c.sharedMaterial = Phys(m); } else { var c = go.AddComponent<BoxCollider>(); c.center = new Vector3(0, size.y / 2, 0); c.size = size; c.sharedMaterial = Phys(m); } }
            return go;
        }
        /// <summary>Many boxes in one mesh (planks, bricks, railings, trims): cheap to draw. Each: centre, size, rotation. lm 0 = lit by probes instead of a lightmap (best for small trims: many tiny charts waste lightmap space).</summary>
        public GameObject Boxes(string name, IEnumerable<(Vector3 c, Vector3 s, Quaternion q)> boxes, Material m, float chamfer = 0.008f, bool collide = true, float lm = 0.7f) { var g = new Geo(); foreach (var (c, s, q) in boxes) AddBox(g, c, s, m, chamfer, q, null); return Emit(name, g, collide, null, lm > 0, lm > 0 ? lm : 1); }

        static void AddBox(Geo g, Vector3 c, Vector3 s, Material m, float ch, Quaternion q, Material top)
        {
            var h = s / 2; ch = Mathf.Min(ch, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.6f); var ax = new[] { Vector3.right, Vector3.up, Vector3.forward };
            Vector3 P(Vector3 l) => c + q * l;
            for (var a = 0; a < 3; a++)
                for (var sg = -1; sg <= 1; sg += 2)
                {
                    var n = ax[a] * sg; var u = ax[(a + 1) % 3]; var v = ax[(a + 2) % 3]; var hu = h[(a + 1) % 3] - ch; var hv = h[(a + 2) % 3] - ch; var o = n * h[a];
                    g.Quad(P(o - u * hu - v * hv), P(o + u * hu - v * hv), P(o + u * hu + v * hv), P(o - u * hu + v * hv), q * n, a == 1 && sg > 0 && top ? top : m);
                }
            if (ch <= 0.0001f) return;
            for (var a = 0; a < 3; a++) // 12 edges
                for (var s1 = -1; s1 <= 1; s1 += 2)
                    for (var s2 = -1; s2 <= 1; s2 += 2)
                    {
                        int b = (a + 1) % 3, d = (a + 2) % 3; var n1 = ax[b] * s1; var n2 = ax[d] * s2; var l = ax[a] * (h[a] - ch); var e1 = n1 * h[b] + n2 * (h[d] - ch); var e2 = n1 * (h[b] - ch) + n2 * h[d];
                        g.Quad(P(e1 - l), P(e1 + l), P(e2 + l), P(e2 - l), q * n1, q * n1, q * n2, q * n2, q * n1, m);
                    }
            for (var x = -1; x <= 1; x += 2) for (var y = -1; y <= 1; y += 2) for (var z = -1; z <= 1; z += 2) // 8 corners
                    { var a1 = new Vector3(x * h.x, y * (h.y - ch), z * (h.z - ch)); var a2 = new Vector3(x * (h.x - ch), y * h.y, z * (h.z - ch)); var a3 = new Vector3(x * (h.x - ch), y * (h.y - ch), z * h.z); var nn = q * new Vector3(x, y, z).normalized; g.Quad(P(a1), P(a2), P(a3), P(a3), q * new Vector3(x, 0, 0), q * new Vector3(0, y, 0), q * new Vector3(0, 0, z), nn, nn, m); }
        }

        /// <summary>Horizontal slab between two corners; y of the corners is the walkable top. Holes are XZ rectangles (stairwells, hatches).</summary>
        public GameObject Slab(string name, Vector3 a, Vector3 b, float thickness, Material top, Material under = null, params Rect[] holes)
        {
            var lo = Vector3.Min(a, b); var hi = Vector3.Max(a, b); var xs = Cuts(lo.x, hi.x, holes.SelectMany(r => new[] { r.xMin, r.xMax })); var zs = Cuts(lo.z, hi.z, holes.SelectMany(r => new[] { r.yMin, r.yMax })); var g = new Geo(); under = under ? under : top; var y = a.y; var y0 = y - thickness;
            bool Solid(int i, int j) { if (i < 0 || j < 0 || i >= xs.Count - 1 || j >= zs.Count - 1) return false; var p = new Vector2((xs[i] + xs[i + 1]) / 2, (zs[j] + zs[j + 1]) / 2); return !holes.Any(r => r.Contains(p)); }
            for (var i = 0; i < xs.Count - 1; i++) for (var j = 0; j < zs.Count - 1; j++)
                {
                    if (!Solid(i, j)) continue; float x0 = xs[i], x1 = xs[i + 1], z0 = zs[j], z1 = zs[j + 1];
                    g.Quad(new(x0, y, z0), new(x0, y, z1), new(x1, y, z1), new(x1, y, z0), Vector3.up, top); g.Quad(new(x0, y0, z0), new(x1, y0, z0), new(x1, y0, z1), new(x0, y0, z1), Vector3.down, under);
                    if (!Solid(i - 1, j)) g.Quad(new(x0, y0, z0), new(x0, y0, z1), new(x0, y, z1), new(x0, y, z0), Vector3.left, under); if (!Solid(i + 1, j)) g.Quad(new(x1, y0, z0), new(x1, y, z0), new(x1, y, z1), new(x1, y0, z1), Vector3.right, under);
                    if (!Solid(i, j - 1)) g.Quad(new(x0, y0, z0), new(x0, y, z0), new(x1, y, z0), new(x1, y0, z0), Vector3.back, under); if (!Solid(i, j + 1)) g.Quad(new(x0, y0, z1), new(x1, y0, z1), new(x1, y, z1), new(x0, y, z1), Vector3.forward, under);
                }
            return Emit(name, g, true, Phys(top));
        }
        static List<float> Cuts(float lo, float hi, IEnumerable<float> extra) => extra.Where(x => x > lo + 0.001f && x < hi - 0.001f).Concat(new[] { lo, hi }).Distinct().OrderBy(x => x).ToList();

        /// <summary>Straight wall from a to b (XZ; a.y is the floor). Left side (seen walking a to b) uses 'left', the other 'right'. Openings get finished reveals.</summary>
        public GameObject Wall(string name, Vector3 a, Vector3 b, float height, float thickness, Material left, Material right = null, params Opening[] openings)
        {
            right = right ? right : left; var d = b - a; d.y = 0; var len = d.magnitude; d /= len; var nl = Vector3.Cross(d, Vector3.up); var g = new Geo(); var h = thickness / 2;
            var xs = Cuts(0, len, openings.SelectMany(o => new[] { o.X, o.X + o.W })); var ys = Cuts(0, height, openings.SelectMany(o => new[] { o.Y, o.Y + o.H }));
            Vector3 P(float x, float y, float s) => a + d * x + Vector3.up * y + nl * s;
            bool Solid(int i, int j) { if (i < 0 || j < 0 || i >= xs.Count - 1 || j >= ys.Count - 1) return false; float x = (xs[i] + xs[i + 1]) / 2, y = (ys[j] + ys[j + 1]) / 2; return !openings.Any(o => x > o.X && x < o.X + o.W && y > o.Y && y < o.Y + o.H); }
            for (var i = 0; i < xs.Count - 1; i++) for (var j = 0; j < ys.Count - 1; j++)
                {
                    if (!Solid(i, j)) continue; float x0 = xs[i], x1 = xs[i + 1], y0 = ys[j], y1 = ys[j + 1];
                    g.Quad(P(x0, y0, h), P(x1, y0, h), P(x1, y1, h), P(x0, y1, h), nl, left); g.Quad(P(x0, y0, -h), P(x0, y1, -h), P(x1, y1, -h), P(x1, y0, -h), -nl, right);
                    if (!Solid(i - 1, j)) g.Quad(P(x0, y0, h), P(x0, y1, h), P(x0, y1, -h), P(x0, y0, -h), -d, left); if (!Solid(i + 1, j)) g.Quad(P(x1, y0, h), P(x1, y0, -h), P(x1, y1, -h), P(x1, y1, h), d, left);
                    if (!Solid(i, j + 1)) g.Quad(P(x0, y1, h), P(x1, y1, h), P(x1, y1, -h), P(x0, y1, -h), Vector3.up, left); if (j > 0 && !Solid(i, j - 1)) g.Quad(P(x0, y0, h), P(x0, y0, -h), P(x1, y0, -h), P(x1, y0, h), Vector3.down, left);
                }
            return Emit(name, g, true, Phys(left));
        }

        /// <summary>Solid stairs rising from 'foot' in direction yaw. The collider is a smooth ramp so movement never jitters.</summary>
        public GameObject Stairs(string name, Vector3 foot, float yaw, float width, float rise, float run, Material m, float step = 0.18f, bool solid = true)
        {
            var q = Quaternion.Euler(0, yaw, 0); var n = Mathf.Max(1, Mathf.RoundToInt(rise / step)); var sh = rise / n; var sd = run / n; var g = new Geo();
            for (var i = 0; i < n; i++) { var top = sh * (i + 1); var hh = solid ? top : 0.05f; AddBox(g, foot + q * new Vector3(0, top - hh / 2, sd * (i + 0.5f)), new Vector3(width, hh, sd + 0.01f), m, 0.01f, q, null); }
            var go = Emit(name, g, false); var ramp = new Mesh { name = name + "_Ramp" }; float w = width / 2; var v = new[] { new Vector3(-w, 0, -sd * 0.5f), new Vector3(w, 0, -sd * 0.5f), new Vector3(w, rise, run - sd * 0.2f), new Vector3(-w, rise, run - sd * 0.2f), new Vector3(w, rise, run), new Vector3(-w, rise, run), new Vector3(-w, solid ? 0 : rise - 0.2f, run), new Vector3(w, solid ? 0 : rise - 0.2f, run) };
            ramp.vertices = v.Select(p => go.transform.InverseTransformPoint(foot + q * p)).ToArray(); ramp.triangles = new[] { 0, 3, 2, 0, 2, 1, 3, 5, 4, 3, 4, 2, 5, 6, 7, 5, 7, 4, 0, 6, 5, 0, 5, 3, 1, 2, 4, 1, 4, 7, 0, 1, 7, 0, 7, 6 }; ramp.RecalculateNormals(); ramp.RecalculateBounds(); _meshes.Add(ramp);
            var c = go.AddComponent<MeshCollider>(); c.sharedMesh = ramp; c.sharedMaterial = Phys(m); return go;
        }

        /// <summary>Round bar or pipe along points, with smooth joints.</summary>
        public GameObject Pipe(string name, float radius, Material m, bool collide, params Vector3[] pts) => Pipes(name, radius, m, collide, 10, pts);
        public GameObject Pipes(string name, float radius, Material m, bool collide, int sides, params Vector3[][] runs)
        {
            var g = new Geo(); var sub = g.Sub(m);
            foreach (var pts in runs)
            {
                var up = Vector3.zero; var along = 0f; var start = g.V.Count;
                for (var i = 0; i < pts.Length; i++)
                {
                    var t = ((i > 0 ? (pts[i] - pts[i - 1]).normalized : Vector3.zero) + (i < pts.Length - 1 ? (pts[i + 1] - pts[i]).normalized : Vector3.zero)).normalized; if (up == Vector3.zero) up = Mathf.Abs(t.y) > 0.9f ? Vector3.forward : Vector3.up; var r = Vector3.Cross(up, t).normalized; up = Vector3.Cross(t, r).normalized; if (i > 0) along += Vector3.Distance(pts[i], pts[i - 1]);
                    for (var s = 0; s <= sides; s++) { var a = s * Mathf.PI * 2 / sides; var n = r * Mathf.Cos(a) + up * Mathf.Sin(a); g.V.Add(pts[i] + n * radius); g.N.Add(n); g.U.Add(new Vector2(a * radius * 4, along)); }
                }
                for (var i = 0; i < pts.Length - 1; i++) for (var s = 0; s < sides; s++) { var a = start + i * (sides + 1) + s; var b = a + sides + 1; g.T[sub].AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            }
            return Emit(name, g, collide, null, radius > 0.12f, 0.5f);
        }
        public GameObject Pipes(string name, float radius, Material m, bool collide, int sides, Vector3[] pts) => Pipes(name, radius, m, collide, sides, new[] { pts });

        /// <summary>Anything else: hand in world-space triangles (3 vertices per triangle, clockwise seen from outside). UVs are planar metres.</summary>
        public GameObject Custom(string name, IList<Vector3> tris, Material m, bool collide = true) { var g = new Geo(); for (var i = 0; i + 2 < tris.Count; i += 3) { var n = Vector3.Cross(tris[i + 1] - tris[i], tris[i + 2] - tris[i]).normalized; g.Quad(tris[i], tris[i + 1], tris[i + 2], tris[i + 2], n, m); } return Emit(name, g, collide); }

        /// <summary>A mesh you made yourself (terrain, cloth, hull), vertices in the parent's space at 'pos'. Saved with the map. Give it uv2 to be lightmapped; without it the mesh is lit by probes.</summary>
        public GameObject Raw(string name, Mesh mesh, Material[] mats, Vector3 pos = default, SurfaceType? collide = null, float lm = 1f, Mesh collider = null)
        {
            mesh.name = name; _meshes.Add(mesh); if (collider) { collider.name = name + "_Collider"; _meshes.Add(collider); } var lit = mesh.HasVertexAttribute(VertexAttribute.TexCoord1);
            var go = new GameObject(name); go.transform.SetParent(_parent, false); go.transform.position = pos; go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = mats; r.receiveGI = lit ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes; r.scaleInLightmap = lm;
            if (collide is { } s) { var c = go.AddComponent<MeshCollider>(); c.sharedMesh = collider ? collider : mesh; c.sharedMaterial = CalibrationScene.Phys("S_" + s); }
            GameObjectUtility.SetStaticEditorFlags(go, lit ? (StaticEditorFlags)~0 : (StaticEditorFlags)~0 & ~StaticEditorFlags.ContributeGI); return go;
        }
        /// <summary>True when P_&lt;name&gt; exists for this map, so a build can fall back to simple geometry until the prop is made.</summary>
        public bool HasProp(string name) => Homes("Props", name).Any(d => File.Exists($"{d}/P_{name}.prefab"));
        /// <summary>Invisible collision from world-space triangles, for example a smooth ramp over a curved stair.</summary>
        public GameObject Collision(string name, IList<Vector3> tris, Material like, int layer = Layers.Default)
        {
            var mesh = new Mesh { name = name, vertices = tris.ToArray(), triangles = Enumerable.Range(0, tris.Count).ToArray() }; mesh.RecalculateNormals(); mesh.RecalculateBounds(); _meshes.Add(mesh);
            var go = new GameObject(name) { layer = layer, isStatic = true }; go.transform.SetParent(_parent, false); var c = go.AddComponent<MeshCollider>(); c.sharedMesh = mesh; c.sharedMaterial = Phys(like); return go;
        }
        /// <summary>Triangles of a solid piece of a ring (curved tier, drum base, round step) for Custom or Collision. Angles in degrees, 0 = +X, counter-clockwise seen from above. topEnd lets the top slope along the arc.</summary>
        public static List<Vector3> RingTris(Vector3 center, float r0, float r1, float y0, float y1, float a0, float a1, int sides, float? topEnd = null)
        {
            var t = new List<Vector3>(); Vector3 P(float r, float f, float y) { var a = Mathf.Lerp(a0, a1, f) * Mathf.Deg2Rad; return new Vector3(center.x + r * Mathf.Cos(a), center.y + y, center.z + r * Mathf.Sin(a)); }
            void Q(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => t.AddRange(new[] { a, b, c, a, c, d }); float Y(float f) => Mathf.Lerp(y1, topEnd ?? y1, f);
            for (var i = 0; i < sides; i++)
            {
                float f = i / (float)sides, g = (i + 1) / (float)sides; Q(P(r0, f, Y(f)), P(r0, g, Y(g)), P(r1, g, Y(g)), P(r1, f, Y(f))); Q(P(r0, f, y0), P(r1, f, y0), P(r1, g, y0), P(r0, g, y0));
                Q(P(r1, f, y0), P(r1, f, Y(f)), P(r1, g, Y(g)), P(r1, g, y0)); if (r0 > 0.001f) Q(P(r0, f, y0), P(r0, g, y0), P(r0, g, Y(g)), P(r0, f, Y(f)));
            }
            if (Mathf.Abs(Mathf.Abs(a1 - a0) - 360) > 0.01f) { Q(P(r0, 0, y0), P(r0, 0, Y(0)), P(r1, 0, Y(0)), P(r1, 0, y0)); Q(P(r0, 1, y0), P(r1, 1, y0), P(r1, 1, Y(1)), P(r0, 1, Y(1))); }
            return t;
        }

        // ---------------------------------------------------------------- dressing
        /// <summary>Places P_&lt;name&gt; (this map's Props folder, then the shared one). Missing props are reported once and skipped.</summary>
        public GameObject Prop(string name, Vector3 pos, float yaw = 0, float scale = 1, bool collide = true) => Prop(name, pos, Quaternion.Euler(0, yaw, 0), scale, collide);
        public GameObject Prop(string name, Vector3 pos, Quaternion rot, float scale = 1, bool collide = true)
        {
            if (!_prefabs.TryGetValue(name, out var pf)) { foreach (var d in Homes("Props", name)) if (pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{d}/P_{name}.prefab")) break; _prefabs[name] = pf; }
            if (!pf) { if (_missing.Add(name)) Debug.LogError($"[HS] missing prop {name}"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, _parent); go.transform.SetPositionAndRotation(pos, rot); go.transform.localScale = Vector3.one * scale; if (!collide) foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false; return go;
        }
        /// <summary>Drops props at random spots of an XZ rectangle, onto whatever is below, avoiding overlaps. Seeded, so rebuilds match.</summary>
        public int Scatter(string[] names, Rect area, float y, int count, int seed, float clearance = 0.3f, float minScale = 0.9f, float maxScale = 1.1f, bool collide = true, bool align = false)
        {
            Physics.SyncTransforms(); var r = new Random(seed); var n = 0;
            for (var i = 0; i < count * 4 && n < count; i++)
            {
                var p = new Vector3(area.x + (float)r.NextDouble() * area.width, y + 3, area.y + (float)r.NextDouble() * area.height); if (!Physics.Raycast(p, Vector3.down, out var h, 6, 1) || Physics.CheckSphere(h.point + Vector3.up * (clearance + 0.05f), clearance, 1)) continue;
                var q = Quaternion.Euler(0, (float)r.NextDouble() * 360, 0); if (align) q = Quaternion.FromToRotation(Vector3.up, h.normal) * q; Prop(names[r.Next(names.Length)], h.point, q, Mathf.Lerp(minScale, maxScale, (float)r.NextDouble()), collide); n++;
            }
            return n;
        }
        public DecalProjector Decal(Material m, Vector3 pos, Vector3 into, float roll, float w, float h, float depth = 0.4f) { var d = new GameObject("Decal").AddComponent<DecalProjector>(); d.transform.SetParent(_parent, false); d.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(into, Mathf.Abs(into.y) > 0.9f ? Quaternion.Euler(0, roll, 0) * Vector3.forward : Quaternion.AngleAxis(roll, into) * Vector3.up)); d.material = m; d.size = new Vector3(w, h, depth); d.pivot = Vector3.zero; d.drawDistance = 45; d.fadeScale = 0.8f; return d; }

        // ---------------------------------------------------------------- light, gameplay, bake
        public Light Sun(float pitch, float yaw, Color color, float intensity) { var l = new GameObject("Sun").AddComponent<Light>(); l.transform.SetParent(Root, false); l.type = LightType.Directional; l.transform.rotation = Quaternion.Euler(pitch, yaw, 0); l.color = color; l.intensity = intensity; l.shadows = LightShadows.Soft; l.lightmapBakeType = LightmapBakeType.Mixed; RenderSettings.sun = l; return l; }
        /// <summary>mode: Baked for fill, Mixed for a few hero lights, Realtime only if it must move or flicker.</summary>
        public Light Lamp(string name, Vector3 pos, Color color, float intensity, float range, LightmapBakeType mode = LightmapBakeType.Baked, LightType type = LightType.Point, Vector3? dir = null, float spot = 90, bool shadows = true) { var l = new GameObject(name).AddComponent<Light>(); l.transform.SetParent(_parent, false); l.transform.position = pos; if (dir is { } d) l.transform.rotation = Quaternion.LookRotation(d); l.type = type; l.color = color; l.intensity = intensity; l.range = range; l.spotAngle = spot; l.innerSpotAngle = spot * 0.55f; l.shadows = shadows ? LightShadows.Soft : LightShadows.None; l.lightmapBakeType = mode; return l; }
        public void Sky(string exrOrHdrPath, float rotation = 0, float exposure = 1) { var ti = (TextureImporter)AssetImporter.GetAtPath(exrOrHdrPath); if (ti.textureShape != TextureImporterShape.TextureCube) { ti.textureShape = TextureImporterShape.TextureCube; ti.maxTextureSize = 4096; ti.SaveAndReimport(); } var m = PropBuilder.Load(Dir, "M_Sky_" + SceneName, "Skybox/Cubemap"); m.SetTexture("_Tex", AssetDatabase.LoadAssetAtPath<Cubemap>(exrOrHdrPath)); m.SetFloat("_Rotation", rotation); m.SetFloat("_Exposure", exposure); RenderSettings.skybox = m; RenderSettings.ambientMode = AmbientMode.Skybox; EditorUtility.SetDirty(m); }
        public MapMarker Marker(MarkerType t, Vector3 pos, float yaw, string id = "", string zone = "", string param = "", int cost = 0, Vector3? size = null, float radius = 1) { var m = new GameObject($"{t}{(id.Length > 0 ? "_" + id : "")}").AddComponent<MapMarker>(); m.transform.SetParent(_parent, false); m.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); m.type = t; m.id = id; m.zone = zone; m.param = param; m.cost = cost; m.size = size ?? Vector3.one; m.radius = radius; return m; }
        /// <summary>Invisible wall for people, not bullets.</summary>
        public void Clip(Vector3 center, Vector3 size, float yaw = 0) { var g = new GameObject("Clip") { layer = Layers.PlayerClip }; g.transform.SetParent(_parent, false); g.transform.SetPositionAndRotation(center, Quaternion.Euler(0, yaw, 0)); g.AddComponent<BoxCollider>().size = size; }
        public ReflectionProbe Reflection(Vector3 center, Vector3 size, int res = 256, float blend = 1f) { var p = new GameObject("Reflection").AddComponent<ReflectionProbe>(); p.transform.SetParent(_parent, false); p.transform.position = center; p.size = size; p.boxProjection = true; p.mode = ReflectionProbeMode.Baked; p.resolution = res; p.blendDistance = blend; p.farClipPlane = 250; return p; }
        public Collider Indoor(Vector3 center, Vector3 size) { var g = new GameObject("Indoor") { layer = 2 }; g.transform.SetParent(Root, false); g.transform.position = center; var c = g.AddComponent<BoxCollider>(); c.size = size; c.isTrigger = true; Info.indoorVolumes = (Info.indoorVolumes ?? Array.Empty<Collider>()).Append(c).ToArray(); return c; }
        public Volume Look(string profileName) { var v = new GameObject("Look").AddComponent<Volume>(); v.transform.SetParent(Root, false); v.isGlobal = true; var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>($"Assets/Game/Rendering/Looks/{profileName}.asset"); if (!p) Debug.LogWarning($"[HS] look profile {profileName} has not landed yet"); v.sharedProfile = p; return v; }

        /// <summary>Saves meshes and scene, adds navigation and a probe volume, bakes ("none", "nav", "draft", "final"), and photographs the minimap.</summary>
        public void Finish(string bake = "draft")
        {
            var gp = $"{Dir}/{SceneName}_Geometry.asset"; AssetDatabase.DeleteAsset(gp); var holder = ScriptableObject.CreateInstance<MapMeshes>(); holder.name = SceneName + "_Geometry"; AssetDatabase.CreateAsset(holder, gp); Lighten(); foreach (var m in _meshes) AssetDatabase.AddObjectToAsset(m, gp);
            var nav = new GameObject("Nav").AddComponent<NavMeshSurface>(); nav.transform.SetParent(Root, false); nav.collectObjects = CollectObjects.All; nav.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders; nav.layerMask = Layers.MoveMask; nav.overrideVoxelSize = true; nav.voxelSize = 0.08f; nav.minRegionArea = 2;
            var pv = new GameObject("ProbeVolume").AddComponent<ProbeVolume>(); pv.transform.SetParent(Root, false); pv.mode = ProbeVolume.Mode.Local; pv.transform.position = Info.playArea.center; pv.size = Info.playArea.size;
            var path = $"{Dir}/{SceneName}.unity"; MapSceneCheck.Begin(path); // from here until the check passes the file on disk is half built
            var scene = EditorSceneManager.GetActiveScene(); EditorSceneManager.SaveScene(scene, path); if (bake != "none") MapBake.Bake(bake); if (bake is "draft" or "final") { Physics.SyncTransforms(); Debug.Log($"[HS] {FaceFight.Settle()} faces and props parted that lay in one plane"); } Minimap(); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); if (bake != "none") MapSceneCheck.Finish(path, bake != "nav");
            var tris = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude).Where(f => f.sharedMesh && !f.name.Contains("_LOD") | f.name.EndsWith("_LOD0")).Sum(f => (long)Enumerable.Range(0, f.sharedMesh.subMeshCount).Sum(s => f.sharedMesh.GetIndexCount(s)) / 3);
            Debug.Log($"[HS] {SceneName} saved: {_meshes.Count} built meshes, {UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude).Length} props, {tris / 1000}k triangles, {UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Length} lights, {UnityEngine.Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude).Length} markers");
        }
        /// <summary>Takes from the built meshes what no material of theirs reads: tangents without a normal map or a close-up grain that follows them.</summary>
        void Lighten()
        {
            var worn = new Dictionary<Mesh, HashSet<Material>>(); foreach (var f in Root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh && f.TryGetComponent<MeshRenderer>(out var r)) { if (!worn.TryGetValue(f.sharedMesh, out var l)) worn[f.sharedMesh] = l = new(); l.UnionWith(r.sharedMaterials.Where(m => m)); }
            bool Along(Material m) => !m.HasProperty("_BumpMap") && !m.shader.name.StartsWith("Universal Render Pipeline/Unlit") || m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") || m.HasProperty("_BumpMap2") && m.GetTexture("_BumpMap2") || m.HasProperty("_DetailNormalMap") && m.GetTexture("_DetailNormalMap") || m.HasProperty("_Grain") && m.GetFloat("_Grain") > 0;
            long points = 0, freed = 0; foreach (var m in _meshes) { points += m.vertexCount; if (m.HasVertexAttribute(VertexAttribute.Tangent) && worn.TryGetValue(m, out var l) && l.Count > 0 && !l.Any(Along)) { m.tangents = null; freed += m.vertexCount; } }
            Debug.Log($"[HS] geometry: {_meshes.Count} meshes, {points / 1000}k points, {freed / 1000}k of them without tangents now, {_meshes.Where(m => m.HasVertexAttribute(VertexAttribute.TexCoord1)).Sum(m => (long)m.vertexCount) / 1000}k with a second UV for the lightmap; the heaviest: {string.Join(", ", _meshes.OrderByDescending(m => m.vertexCount).Take(12).Select(m => $"{m.name} {m.vertexCount / 1000}k"))}");
        }
        void Minimap()
        {
            var r = Info.minimapRect; var g = new GameObject("MinimapCam"); var c = g.AddComponent<Camera>(); c.orthographic = true; c.orthographicSize = r.height / 2; c.aspect = r.width / r.height; c.transform.SetPositionAndRotation(new Vector3(r.center.x, 60, r.center.y), Quaternion.Euler(90, 0, 0)); c.farClipPlane = 120; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var h = 1024; var path = $"{Dir}/{SceneName}_Minimap.png"; File.WriteAllBytes(path, Capture.Render(c, Mathf.RoundToInt(h * c.aspect), h, false)); UnityEngine.Object.DestroyImmediate(g); AssetDatabase.ImportAsset(path); Info.minimap = AssetDatabase.LoadAssetAtPath<Texture2D>(path); EditorUtility.SetDirty(Info);
        }
    }
}
