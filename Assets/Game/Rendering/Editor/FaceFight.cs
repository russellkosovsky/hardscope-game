using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Finds drawn faces that lie in one plane, look the same way and cover each other. The depth buffer cannot tell them apart, so they flicker as soon as the camera moves. Three steps:
    /// Find compares all triangles of the open scene, Prove looks at every kind of find from places where players stand and measures how much of it really flickers, Settle parts what can be parted without a new bake
    /// (and draws decals back that end exactly in a surface).
    /// MapKit.Finish settles every build, and every map check ends with Check. By hand:
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.FaceFight.Survey -- -hsScenes MP_Drydock [-hsOut dir]     what is there, worst first, with pictures (one map per run, about 4 GB)
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.FaceFight.Repair -- -hsScenes MP_Drydock                  settle a finished map; its bake stays good
    /// What a model does with itself has to be repaired in the model.
    /// </summary>
    public static class FaceFight
    {
        /// <summary>Metres between two faces below which they fight. Measured with a near plane of 3 cm and 32 bit depth: none jumps from 0.03 mm on at 5 m, 0.2 mm at 20 m, 0.5 mm at 40 m.</summary>
        public const float Gap = 0.0005f;
        /// <summary>What may flicker in one place: square metres, and pixels of a screen 1117 high with a lens of 60 degrees (a patch of 16 by 16). Both must be passed to count: a hand's breadth on a ship far away is nothing.</summary>
        public const float Allowed = 0.01f, AllowedPixels = 250;
        /// <summary>Metres that Settle puts between two faces: enough at 40 m, and not one of the round numbers by which builders lay one thing on another.</summary>
        const float Step = 0.0013f;

        const float Cell = 0.5f, Along = 0.9998f, Crumb = 5e-5f; const int Ghost = 30;

        /// <summary>Two renderers that fight, or one that fights with itself (then for all its copies in the scene).</summary>
        public sealed class Fight
        {
            public MeshRenderer A, B; public Material MatA, MatB; public int Lod, Copies = 1, SeenCopies; public float Area, Near = 1e9f, Far, Eye = 1e9f; public bool Alike, Back; public Vector3 At, From, FarAt, FarFrom; public float FarEye;
            /// <summary>What jumps in one copy, in square metres and in pixels, and by how many of 255 steps. Filled by Prove.</summary>
            public float Flicker = -1, Pixels; public int Jump, Places, Shot; public bool Bad => Flicker > Allowed && Pixels > AllowedPixels; public readonly List<(Vector3 p, Vector3 n, float area)> Bits = new();
            /// <summary>Keeps the sum and the five largest pieces.</summary>
            internal void Add(float size, float near, float far, (Vector3, Vector3, float area) bit) { Area += size; Near = Mathf.Min(Near, near); Far = Mathf.Max(Far, far); var i = Bits.Count; while (i > 0 && Bits[i - 1].area < bit.area) i--; if (i < 5) Bits.Insert(i, bit); if (Bits.Count > 5) Bits.RemoveAt(5); }
            /// <summary>Square metres a player can see.</summary>
            public float Seen => Area * SeenCopies;
            public override string ToString() => $"{(Flicker < 0 ? "" : $"{Shot:000} {Flicker * 1e4f,6:0} cm2 flicker by {Jump,3}, {Places,3} places, {Pixels,6:0} px | ")}{Area * 1e4f,8:0} cm2{(Copies > 1 ? $" x {SeenCopies} of {Copies}" : "")}, {Near * 1000:0.000} to {Far * 1000:0.000} mm apart{(Lod > 0 ? $", LOD{Lod}" : "")}{(Back ? ", back" : "")}{(Alike ? ", look alike" : "")}{(SeenCopies > 0 ? $", seen from {Eye:0.0} m" : ", never seen")}: {Name(A)}{(A == B ? " with itself" : " + " + Name(B))} [{MatA.name}{(MatA == MatB ? "" : " + " + MatB.name)}] at {At:0.00}";
        }

        struct Tri { public Vector3 A, B, C, N; public int Part, First; public bool Back; }
        sealed class Shape { public Vector3[] V; public Vector2[] U; public int[][] T; }
        struct Part { public MeshRenderer R; public int Id, Sub, Levels; public Material M; public bool Both, Planar, One; public Shape S; public Vector2 Tiling; }

        // ---------------------------------------------------------------- what others call
        /// <summary>One line for every kind of place in the open scene that flickers.</summary>
        public static List<string> Check()
        {
            var kinds = Prove(Find(Gap)); var bad = kinds.Where(f => f.Bad).ToList(); var edges = Edges(false); Debug.Log($"[HS] faces in one plane: {kinds.Count} kinds in sight, {bad.Count} flicker; {edges.Count} decals end in a surface");
            return bad.Select(f => "faces in one plane: " + f).Concat(edges.Take(5).Select(d => $"decal {(d.material ? d.material.name : "")} at {d.transform.position:0.00} ends exactly in a surface and flickers there ({edges.Count} in all)")).ToList();
        }

        public static void Survey() { var s = ScenarioRunner.Arg("-hsScenes", "MP_Drydock"); EditorSceneManager.OpenScene(Shots.Resolve(s)); Physics.SyncTransforms(); Report(s, ScenarioRunner.Arg("-hsOut", ".swarm/faces")); }

        /// <summary>Writes what the open scene has into dir, with two pictures of every kind (a from near, b from far).</summary>
        public static void Report(string s, string dir)
        {
            Directory.CreateDirectory(dir); var clock = Stopwatch.StartNew(); var all = Find(Gap); var t = clock.Elapsed.TotalSeconds; var kinds = Prove(all, $"{dir}/{s}");
            File.WriteAllLines($"{dir}/{s}.txt", kinds.Select(f => f.ToString()).Concat(new[] { "", "never seen, or smaller than a hand:" }).Concat(all.Where(f => f.Flicker < 0).OrderByDescending(f => f.Area).Select(f => f.ToString())));
            Debug.Log($"[HS] FACES {s}: {all.Where(f => f.SeenCopies > 0).Sum(f => f.Seen):0.00} m2 in sight in {all.Where(f => f.Seen > Allowed).Sum(f => f.SeenCopies)} places over 100 cm2; {kinds.Count} kinds, {kinds.Count(f => f.Bad)} flicker, {kinds.Where(f => f.Bad).Sum(f => f.Flicker * f.Places):0.00} m2; {Edges(false).Count} decals end in a surface; {t:0} + {clock.Elapsed.TotalSeconds - t:0} s");
        }

        public static void Repair()
        {
            var s = ScenarioRunner.Arg("-hsScenes", "MP_Drydock"); var scene = EditorSceneManager.OpenScene(Shots.Resolve(s)); Physics.SyncTransforms(); var n = Settle(); if (n > 0) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); } Debug.Log($"[HS] {s}: {n} faces and props parted");
        }

        // ---------------------------------------------------------------- the search
        /// <summary>between: only what different things do to each other, and built meshes to themselves.</summary>
        public static List<Fight> Find(float gap, bool between = false)
        {
            var info = Object.FindFirstObjectByType<MapInfo>(); var area = info ? info.playArea : new Bounds(Vector3.zero, Vector3.one * 100); area.Expand(60);
            var parts = Parts(area, out var twins); if (between) for (var i = 0; i < parts.Length; i++) parts[i].One = Built(parts[i].R); var list = Pairs(parts, Triangles(parts, area, gap), area, gap);
            foreach (var f in list) { f.At = f.Bits[0].p; if (f.A == f.B) f.Copies = twins[f.A].Count; }
            GC.Collect(); See(list, twins); return list;
        }
        static int Lowest(int bits) { for (var i = 0; i < 31; i++) if ((bits >> i & 1) != 0) return i; return 0; }

        /// <summary>Everything drawn solid near the play area, one entry per material. Copies of one mesh share a list, and only the first is searched for fights with itself.</summary>
        static Part[] Parts(Bounds area, out Dictionary<MeshRenderer, List<MeshRenderer>> twins)
        {
            var levels = new Dictionary<Renderer, int>(); foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude)) { var l = g.GetLODs(); for (var i = 0; i < l.Length; i++) foreach (var r in l[i].renderers) if (r) levels[r] = (levels.TryGetValue(r, out var o) ? o : 0) | (i == l.Length - 1 ? -1 << i : 1 << i); }
            var parts = new List<Part>(); var shapes = new Dictionary<Mesh, Shape>(); var same = new Dictionary<(Mesh, Vector3, Material), List<MeshRenderer>>(); var kinds = new Dictionary<Material, (bool solid, bool both)>(); twins = new(); var id = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                var m = r.GetComponent<MeshFilter>() is { } f && f ? f.sharedMesh : null; if (!m || !r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly || !r.bounds.Intersects(area)) continue; var mats = r.sharedMaterials; if (mats.Length == 0) continue; id++;
                var key = (m, r.transform.lossyScale, mats[0]); var one = !same.TryGetValue(key, out var copies); if (one) same[key] = copies = new(); copies.Add(r); twins[r] = copies;
                for (var s = 0; s < m.subMeshCount; s++)
                {
                    var mat = mats[Mathf.Min(s, mats.Length - 1)]; if (!mat || m.GetTopology(s) != MeshTopology.Triangles) continue; if (!kinds.TryGetValue(mat, out var k)) kinds[mat] = k = Kind(mat); if (!k.solid) continue; if (!shapes.TryGetValue(m, out var shape)) shapes[m] = shape = Read(m);
                    parts.Add(new Part { R = r, Id = id, Sub = s, M = mat, S = shape, Both = k.both, One = one, Levels = levels.TryGetValue(r, out var l) ? l : -1, Planar = mat.shaderKeywords.Any(w => w.Contains("PLANAR")), Tiling = mat.HasProperty("_BaseMap") ? mat.GetTextureScale("_BaseMap") : Vector2.one });
                }
            }
            return parts.ToArray();
        }

        /// <summary>solid: writes depth, has no depth offset of its own and stays where the mesh says. both: drawn from both sides.</summary>
        static (bool, bool) Kind(Material m)
        {
            var path = AssetDatabase.GetAssetPath(m.shader); var text = path.EndsWith(".shader") && File.Exists(path) ? string.Join("\n", File.ReadLines(path).Where(l => !l.Contains("\"Meta\""))) : "";
            var moved = Regex.IsMatch(text, @"\bOffset\s+-?[\d\[]"); var both = m.HasProperty("_Cull") ? m.GetFloat("_Cull") < 0.5f : Regex.IsMatch(text, @"\bCull\s+Off\b"); return (m.renderQueue <= (int)RenderQueue.GeometryLast && !moved && !m.shader.name.EndsWith("/Moving"), both);
        }

        static Shape Read(Mesh m)
        {
            using var all = MeshUtility.AcquireReadOnlyMeshData(m); var d = all[0]; var s = new Shape { T = new int[d.subMeshCount][] }; using var v = new NativeArray<Vector3>(d.vertexCount, Allocator.TempJob); d.GetVertices(v); s.V = v.ToArray();
            if (d.HasVertexAttribute(VertexAttribute.TexCoord0)) { using var u = new NativeArray<Vector2>(d.vertexCount, Allocator.TempJob); d.GetUVs(0, u); s.U = u.ToArray(); }
            for (var i = 0; i < s.T.Length; i++) { using var t = new NativeArray<int>(d.GetSubMesh(i).indexCount, Allocator.TempJob); d.GetIndices(t, i); s.T[i] = t.ToArray(); }
            return s;
        }

        /// <summary>World triangles that can fight at all: those of the first copy of a mesh, and those that reach into the box of another renderer.</summary>
        static Tri[] Triangles(Part[] parts, Bounds area, float gap)
        {
            var box = parts.Select(p => { var b = p.R.bounds; b.Expand(gap * 2); return b; }).ToArray(); var to = parts.Select(p => p.R.localToWorldMatrix).ToArray(); var first = new int[parts.Length + 1]; Tri[] tris = null;
            void Take(int i)
            {
                var count = 0; void Add(in Tri x) { if (tris != null) tris[first[i] + count] = x; count++; }
                var p = parts[i]; var near = new List<Bounds>(); for (var j = 0; j < parts.Length; j++) if (parts[j].Id != p.Id && (parts[j].Levels & p.Levels) != 0 && box[j].Intersects(box[i])) near.Add(box[j]);
                if (!p.One && near.Count == 0) return; var t = p.S.T[p.Sub]; var m = to[i]; var flip = m.determinant < 0;
                for (var k = 0; k + 2 < t.Length; k += 3)
                {
                    Vector3 a = m.MultiplyPoint3x4(p.S.V[t[k]]), b = m.MultiplyPoint3x4(p.S.V[t[k + 1]]), c = m.MultiplyPoint3x4(p.S.V[t[k + 2]]); var n = Vector3.Cross(b - a, c - a); var l = n.magnitude; if (l < Crumb * 2) continue; n /= flip ? -l : l;
                    var lo = Vector3.Min(a, Vector3.Min(b, c)); var hi = Vector3.Max(a, Vector3.Max(b, c)); if (hi.x < area.min.x || hi.y < area.min.y || hi.z < area.min.z || lo.x > area.max.x || lo.y > area.max.y || lo.z > area.max.z) continue;
                    var use = p.One; for (var j = 0; !use && j < near.Count; j++) { Vector3 q = near[j].min, w = near[j].max; use = lo.x <= w.x && hi.x >= q.x && lo.y <= w.y && hi.y >= q.y && lo.z <= w.z && hi.z >= q.z; } if (!use) continue;
                    var x = new Tri { A = a, B = b, C = c, N = n, Part = i, First = k }; Add(x); if (p.Both) { x.N = -n; x.Back = true; Add(x); }
                }
                if (tris == null) first[i + 1] = count;
            }
            Parallel.For(0, parts.Length, Take); for (var i = 0; i < parts.Length; i++) first[i + 1] += first[i]; tris = new Tri[first[^1]]; Parallel.For(0, parts.Length, Take); return tris; // counted first: one array of the right size
        }

        /// <summary>Sorts the triangles by the side they face (six) into square columns, walks up each column and cuts the ones that meet with each other.</summary>
        static List<Fight> Pairs(Part[] parts, Tri[] tris, Bounds area, float gap)
        {
            var o = area.min; var side = Mathf.CeilToInt(Mathf.Max(area.size.x, Mathf.Max(area.size.y, area.size.z)) / Cell) + 1; var start = new int[6 * side * side + 1]; int Col(float x, int ax) => Mathf.Clamp((int)((x - o[ax]) / Cell), 0, side - 1);
            static int Main(Vector3 n) { float x = Mathf.Abs(n.x), y = Mathf.Abs(n.y), z = Mathf.Abs(n.z); var a = y >= x && y >= z ? 1 : x >= z ? 0 : 2; return a * 2 + (n[a] < 0 ? 1 : 0); }
            void Each(int i, Action<int> put)
            {
                ref var t = ref tris[i]; var top = Mathf.Abs(t.N[Main(t.N) / 2]);
                for (var a = 0; a < 3; a++)
                {
                    if (Mathf.Abs(t.N[a]) < top - 0.04f) continue; int u = (a + 1) % 3, v = (a + 2) % 3, u0 = Col(Mathf.Min(t.A[u], Mathf.Min(t.B[u], t.C[u])) - gap, u), u1 = Col(Mathf.Max(t.A[u], Mathf.Max(t.B[u], t.C[u])) + gap, u), v0 = Col(Mathf.Min(t.A[v], Mathf.Min(t.B[v], t.C[v])) - gap, v), v1 = Col(Mathf.Max(t.A[v], Mathf.Max(t.B[v], t.C[v])) + gap, v);
                    var k = (a * 2 + (t.N[a] < 0 ? 1 : 0)) * side * side; for (var x = u0; x <= u1; x++) for (var y = v0; y <= v1; y++) put(k + x * side + y);
                }
            }
            for (var i = 0; i < tris.Length; i++) Each(i, k => start[k + 1]++); for (var k = 0; k < start.Length - 1; k++) start[k + 1] += start[k];
            var items = new int[start[^1]]; var low = new float[items.Length]; var fill = (int[])start.Clone(); for (var i = 0; i < tris.Length; i++) { var n = i; Each(i, k => { var a = k / (side * side) / 2; var s = fill[k]++; items[s] = n; low[s] = Mathf.Min(tris[n].A[a], Mathf.Min(tris[n].B[a], tris[n].C[a])); }); }
            var all = new Dictionary<(int, int, bool, int, bool), Fight>();
            Parallel.For(0, start.Length - 1, () => new Dictionary<(int, int, bool, int, bool), Fight>(), (k, _, mine) =>
            {
                int s = start[k], e = start[k + 1]; if (e - s < 2) return mine; Array.Sort(low, items, s, e - s); int face = k / (side * side), a = face / 2, u = (a + 1) % 3, v = (a + 2) % 3, cu = k % (side * side) / side, cv = k % side;
                for (var x = s; x < e; x++)
                {
                    ref var p = ref tris[items[x]]; var high = Mathf.Max(p.A[a], Mathf.Max(p.B[a], p.C[a])) + gap; var pp = parts[p.Part];
                    for (var y = x + 1; y < e && low[y] <= high; y++)
                    {
                        ref var q = ref tris[items[y]]; if (Vector3.Dot(p.N, q.N) < Along) continue; var qp = parts[q.Part]; if ((pp.Levels & qp.Levels) == 0 || pp.Id == qp.Id && !pp.One || Main(items[x] < items[y] ? p.N : q.N) != face) continue;
                        float Lo(in Tri t, int i) => Mathf.Min(t.A[i], Mathf.Min(t.B[i], t.C[i])); if (Col(Mathf.Max(Lo(p, u), Lo(q, u)) - gap, u) != cu || Col(Mathf.Max(Lo(p, v), Lo(q, v)) - gap, v) != cv) continue; // met before in another column
                        if (!Cut(p, q, gap, out var size, out var near, out var far, out var at)) continue; Part g = pp, h = qp; if (g.Id > h.Id) (g, h) = (h, g); var key = (g.Id, h.Id, Alike(parts, p, q, at), Lowest(g.Levels & h.Levels), p.Back || q.Back);
                        if (!mine.TryGetValue(key, out var f)) mine[key] = f = new Fight { A = g.R, B = h.R, MatA = g.M, MatB = h.M, Alike = key.Item3, Lod = key.Item4, Back = key.Item5 }; f.Add(size, near, far, (at, p.N, size));
                    }
                }
                return mine;
            }, mine => { lock (all) foreach (var (key, f) in mine) if (!all.TryGetValue(key, out var o)) all[key] = f; else { foreach (var b in f.Bits) o.Add(0, f.Near, f.Far, b); o.Area += f.Area; } });
            return all.Values.ToList();
        }

        /// <summary>The part of q that covers p and is no further from it than gap.</summary>
        static bool Cut(in Tri p, in Tri q, float gap, out float size, out float near, out float far, out Vector3 at)
        {
            size = near = far = 0; at = default; Vector3 x = Vector3.Normalize(p.B - p.A), y = Vector3.Cross(p.N, x), o = p.A; Vector3 To(Vector3 w, Vector3 n) { var d = w - o; return new Vector3(Vector3.Dot(d, x), Vector3.Dot(d, y), Vector3.Dot(d, n)); }
            Span<Vector3> poly = stackalloc Vector3[12]; Span<Vector3> next = stackalloc Vector3[12]; var n = 3; poly[0] = To(q.A, p.N); poly[1] = To(q.B, p.N); poly[2] = To(q.C, p.N); if (Mathf.Min(poly[0].z, Mathf.Min(poly[1].z, poly[2].z)) > gap || Mathf.Max(poly[0].z, Mathf.Max(poly[1].z, poly[2].z)) < -gap) return false;
            Vector3 b = To(p.B, p.N), c = To(p.C, p.N); var turn = b.x * c.y - b.y * c.x > 0 ? 1f : -1f;
            for (var e = 0; e < 5 && n > 2; e++)
            {
                Vector4 f; if (e == 3) f = new Vector4(0, 0, -1, gap); else if (e == 4) f = new Vector4(0, 0, 1, gap); else { Vector3 s = e == 0 ? Vector3.zero : e == 1 ? b : c, t = e == 0 ? b : e == 1 ? c : Vector3.zero; var d = (t - s).normalized * turn; f = new Vector4(-d.y, d.x, 0, d.y * s.x - d.x * s.y); }
                var m = 0; for (var i = 0; i < n; i++) { Vector3 g = poly[i], h = poly[(i + 1) % n]; float u = f.x * g.x + f.y * g.y + f.z * g.z + f.w, v = f.x * h.x + f.y * h.y + f.z * h.z + f.w; if (u >= 0) next[m++] = g; if (u >= 0 != v >= 0) next[m++] = g + (h - g) * (u / (u - v)); }
                n = m; for (var i = 0; i < n; i++) poly[i] = next[i];
            }
            if (n < 3) return false; var mid = Vector3.zero; near = 1e9f; for (var i = 0; i < n; i++) { Vector3 g = poly[i], h = poly[(i + 1) % n]; size += (g.x * h.y - g.y * h.x) / 2; mid += g / n; near = Mathf.Min(near, Mathf.Abs(g.z)); far = Mathf.Max(far, Mathf.Abs(g.z)); }
            size = Mathf.Abs(size); at = o + x * mid.x + y * mid.y + p.N * Mathf.Max(0, mid.z); return size > Crumb;
        }

        /// <summary>Same material and same place in the texture: whichever wins, the picture is the same.</summary>
        static bool Alike(Part[] parts, in Tri a, in Tri b, Vector3 at)
        {
            Part p = parts[a.Part], q = parts[b.Part]; if (p.M != q.M) return false; if (p.Planar) return true;
            static Vector2 Uv(in Part p, in Tri t, Vector3 at) { if (p.S.U == null) return default; var i = p.S.T[p.Sub]; Vector3 v0 = t.B - t.A, v1 = t.C - t.A, v2 = at - t.A; float d00 = Vector3.Dot(v0, v0), d01 = Vector3.Dot(v0, v1), d11 = Vector3.Dot(v1, v1), d20 = Vector3.Dot(v2, v0), d21 = Vector3.Dot(v2, v1), k = 1 / (d00 * d11 - d01 * d01), v = (d11 * d20 - d01 * d21) * k, w = (d00 * d21 - d01 * d20) * k; Vector2 A = p.S.U[i[t.First]], B = p.S.U[i[t.First + 1]], C = p.S.U[i[t.First + 2]]; return A + (B - A) * v + (C - A) * w; }
            var d = Vector2.Scale(Uv(p, a, at) - Uv(q, b, at), p.Tiling); return Mathf.Abs(d.x - Mathf.Round(d.x)) < 0.004f && Mathf.Abs(d.y - Mathf.Round(d.y)) < 0.004f;
        }

        // ---------------------------------------------------------------- can anybody see it
        /// <summary>Metres from which a renderer is drawn, with a lens of 60 degrees.</summary>
        static (float near, float far) Shown(MeshRenderer r)
        {
            var g = r.GetComponentInParent<LODGroup>(); if (!g) return (0, 40); var l = g.GetLODs(); var scale = g.transform.lossyScale; var size = g.size * Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z))) * Mathf.Max(1, QualitySettings.lodBias) * 0.866f; float near = 40, far = 0;
            for (var i = 0; i < l.Length; i++) if (l[i].renderers.Contains(r)) { near = Mathf.Min(near, i == 0 ? 0 : size / l[i - 1].screenRelativeTransitionHeight); far = Mathf.Max(far, size / Mathf.Max(1e-3f, l[i].screenRelativeTransitionHeight)); } return (near, Mathf.Min(far, 40));
        }

        /// <summary>Looks from every fight to the places where players stand, past the drawn meshes around it and the solid world further away, and keeps the nearest and the farthest that see it.</summary>
        static void See(List<Fight> list, Dictionary<MeshRenderer, List<MeshRenderer>> twins)
        {
            var nav = NavMesh.CalculateTriangulation(); var rnd = new System.Random(3); var eyes = new List<Vector3>();
            for (var i = 0; i + 2 < nav.indices.Length; i += 3) { Vector3 a = nav.vertices[nav.indices[i]], b = nav.vertices[nav.indices[i + 1]], c = nav.vertices[nav.indices[i + 2]]; for (var k = Vector3.Cross(b - a, c - a).magnitude / 2 + rnd.NextDouble(); k >= 1; k--) { float u = (float)rnd.NextDouble(), v = (float)rnd.NextDouble(); if (u + v > 1) { u = 1 - u; v = 1 - v; } eyes.Add(a + (b - a) * u + (c - a) * v + Vector3.up * (rnd.NextDouble() < 0.3 ? 1.0f : 1.62f)); } }
            var spots = new List<(Fight f, Vector3 p, Vector3 n)[]>(); foreach (var f in list) foreach (var r in f.A == f.B ? twins[f.A] : new List<MeshRenderer> { f.A }) { var m = r.localToWorldMatrix * f.A.worldToLocalMatrix; spots.Add(f.Bits.Select(b => (f, m.MultiplyPoint3x4(b.p), m.MultiplyVector(b.n).normalized)).ToArray()); }
            var ghosts = new List<GameObject>(); var need = spots.SelectMany(s => s).Select(s => s.p).ToArray(); foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                var b = r.bounds; b.Expand(1); if (!r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly || r.name.Contains("_LOD") && !r.name.EndsWith("_LOD0") || !need.Any(b.Contains) || !(r.GetComponent<MeshFilter>() is { } f && f && f.sharedMesh)) continue;
                var g = new GameObject("Ghost") { layer = Ghost, hideFlags = HideFlags.HideAndDontSave }; g.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); g.transform.localScale = r.transform.lossyScale; g.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; ghosts.Add(g);
            }
            Physics.SyncTransforms(); var back = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true; bool Sees(Vector3 from, Vector3 e) { var d = e - from; var l = d.magnitude; return !Physics.Raycast(from, d / l, l, 1 << Ghost) && !Physics.Raycast(from, d / l, l, Layers.SightMask, QueryTriggerInteraction.Ignore); }
            try
            {
                foreach (var copy in spots)
                {
                    var f = copy[0].f; var (n0, f0) = Shown(f.A); var (n1, f1) = Shown(f.B); float lo = Mathf.Max(n0, n1), hi = Mathf.Min(f0, f1); foreach (var (_, p, n) in copy)
                    {
                        var from = p + n * 0.004f; var list2 = eyes.Select(e => (e, l: (e - p).magnitude)).Where(e => e.l >= lo && e.l <= hi && Vector3.Dot(e.e - p, n) > 0.03f * e.l).OrderBy(e => e.l).ToList(); var first = -1;
                        for (var i = 0; first < 0 && i < list2.Count; i += i < 60 ? 1 : 12) if (Sees(from, list2[i].e)) first = i; if (first < 0) continue; f.SeenCopies++; if (list2[first].l < f.Eye) { f.Eye = list2[first].l; f.At = p; f.From = list2[first].e; }
                        for (var i = 1; i < 30 && list2.Count - i > first; i++) if (Sees(from, list2[^i].e)) { if (list2[^i].l > f.FarEye) { f.FarEye = list2[^i].l; f.FarAt = p; f.FarFrom = list2[^i].e; } break; }
                        break;
                    }
                }
            }
            finally { Physics.queriesHitBackfaces = back; foreach (var g in ghosts) Object.DestroyImmediate(g); }
        }

        /// <summary>
        /// Photographs the largest find of every kind from its nearest and its farthest place, five times with the camera moved by hundredths of a millimetre, and counts what jumps. Returns the kinds, worst first.
        /// </summary>
        public static List<Fight> Prove(List<Fight> all, string pictures = null)
        {
            const int W = 640, H = 400; var kinds = all.Where(f => f.SeenCopies > 0 && f.Area > 2e-3f).GroupBy(f => (Regex.Replace(Name(f.A) + Name(f.B), @"[-\d]+", ""), f.MatA, f.MatB, f.Lod, f.Back, f.Alike)).Select(g => { var f = g.OrderByDescending(f => f.Area).First(); f.Places = g.Sum(x => x.SeenCopies); return f; }).ToList(); if (kinds.Count == 0) return kinds; if (pictures != null) Directory.CreateDirectory(pictures);
            var hidden = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Where(r => r.enabled && (r is ParticleSystemRenderer || r.sharedMaterials.Any(m => m && (m.renderQueue > (int)RenderQueue.GeometryLast || m.shader.name.EndsWith("Water") || m.shader.name.Contains("/Highline/"))))).ToList(); foreach (var r in hidden) r.enabled = false; // these move by themselves
            var urp = UniversalRenderPipeline.asset; var scale = urp.renderScale; urp.renderScale = 1; var cam = new GameObject("FaceFightCamera").AddComponent<Camera>(); cam.nearClipPlane = 0.03f; cam.farClipPlane = 1500; cam.cullingMask = ~(1 << 5); var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.None;
            var light = Capture.Target(W, H); var shown = Capture.Shown(W, H); var tex = new Texture2D(W, H, TextureFormat.RGBA32, false); Color32[] still = new Color32[W * H], moved = new Color32[W * H]; var jump = new int[W * H]; var rnd = new System.Random(5); float R() => ((float)rnd.NextDouble() - 0.5f) * 4e-5f;
            void Shoot(Color32[] into) { cam.targetTexture = light; cam.Render(); cam.targetTexture = null; Capture.Finish(light, shown, null); var a = RenderTexture.active; RenderTexture.active = shown; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = a; tex.GetPixelData<Color32>(0).CopyTo(into); }
            try
            {
                foreach (var f in kinds)
                {
                    var lods = new[] { f.A, f.B }.Select(r => r.GetComponentInParent<LODGroup>()).Where(l => l).Distinct().ToArray(); foreach (var l in lods) l.ForceLOD(f.Lod); f.Flicker = 0; foreach (var (eye, at) in f.FarEye > f.Eye + 2 ? new[] { (f.From, f.At), (f.FarFrom, f.FarAt) } : new[] { (f.From, f.At) })
                    {
                        var way = at - eye; if (way.magnitude < 0.3f) way = way.normalized * 0.3f; var from = at - way; var tan = Mathf.Clamp(Mathf.Clamp(Mathf.Sqrt(f.Area) * 0.6f, 0.12f, 1.6f) / way.magnitude, 0.035f, 0.75f); cam.fieldOfView = 2 * Mathf.Rad2Deg * Mathf.Atan(tan); cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(way));
                        Shoot(still); Shoot(still); if (pictures != null) File.WriteAllBytes($"{pictures}/{kinds.IndexOf(f):000}{(eye == f.From ? "a" : "b")}.jpg", tex.EncodeToJPG(75)); Array.Clear(jump, 0, jump.Length);
                        for (var k = 0; k < 5; k++) { cam.transform.position = from + new Vector3(R(), R(), R()); Shoot(moved); for (var i = 0; i < jump.Length; i++) { Color32 x = still[i], y = moved[i]; jump[i] = Mathf.Max(jump[i], Mathf.Max(Mathf.Abs(x.r - y.r), Mathf.Max(Mathf.Abs(x.g - y.g), Mathf.Abs(x.b - y.b)))); } }
                        int n = 0; long sum = 0; for (var y = 1; y < H - 1; y++) for (var x = 1; x < W - 1; x++) { var i = y * W + x; if (jump[i] < 8) continue; var near = 0; for (var v = -W; v <= W; v += W) for (var u = -1; u <= 1; u++) if (jump[i + v + u] >= 8) near++; if (near >= 5) { n++; sum += jump[i]; } } // single pixels are edges
                        if (n == 0) continue; var size = Mathf.Min(f.Area, n * Mathf.Pow(2 * tan * way.magnitude / H, 2) / Mathf.Max(0.25f, Mathf.Abs(Vector3.Dot(f.Bits[0].n, way.normalized)))); var pixels = n * Mathf.Pow(tan / 0.577f * 1117 / H, 2); if (pixels > f.Pixels) { f.Flicker = size; f.Pixels = pixels; f.Jump = (int)(sum / n); }
                    }
                    f.Shot = kinds.IndexOf(f); foreach (var l in lods) l.ForceLOD(-1);
                }
            }
            finally { foreach (var r in hidden) r.enabled = true; urp.renderScale = scale; foreach (var r in new[] { light, shown }) { r.Release(); Object.DestroyImmediate(r); } Object.DestroyImmediate(tex); Object.DestroyImmediate(cam.gameObject); }
            return kinds.OrderByDescending(f => f.Bad).ThenByDescending(f => f.Pixels).ToList();
        }

        // ---------------------------------------------------------------- repair
        /// <summary>
        /// Parts what lies in one plane, by a few millimetres, until nothing is left: of two built faces the smaller steps back into its own body (the edge of a ceiling behind the brick, not in front of it), of two props the smaller moves as a whole. Only what somebody can see, so the navmesh must be there.
        /// Lightmaps stay good. Fights inside a model are left: those belong into the model. Returns the number of moves.
        /// </summary>
        public static int Settle()
        {
            var moves = 0; for (var round = 1; round <= 8; round++)
            {
                var touched = new HashSet<Object>(); foreach (var g in Find(Gap, true).Where(f => f.Seen > 2e-3f).GroupBy(f => (f.A, f.B)).OrderByDescending(g => g.Sum(f => f.Area)))
                {
                    var (A, B) = g.Key; GameObject a = PrefabUtility.GetOutermostPrefabInstanceRoot(A.gameObject), b = PrefabUtility.GetOutermostPrefabInstanceRoot(B.gameObject); if (a && a == b) continue;
                    if (!a && !b) { if (!Built(A) || !Built(B)) continue; foreach (var f in g) foreach (var (p, n, _) in f.Bits) moves += StepBack(A, B, p, n, touched); continue; }
                    if (a && touched.Contains(a) || b && touched.Contains(b)) continue; float Size(MeshRenderer r) { var s = r.bounds.size; return s.x * s.y * s.z; } var who = !a ? b : !b ? a : Size(A) < Size(B) ? a : b;
                    var by = Vector3.zero; foreach (var f in g) foreach (var (_, n, _) in f.Bits) if (Mathf.Abs(Vector3.Dot(by.normalized, n)) < 0.5f) by += f.Back ? -n : n; // the back of a sheet goes under, a front comes forward
                    who.transform.position += by * (Step * round); PrefabUtility.RecordPrefabInstancePropertyModifications(who.transform); touched.Add(who); moves++;
                }
                Physics.SyncTransforms(); if (touched.Count == 0) break;
            }
            for (var i = 0; i < 3; i++) { var n = Edges(true).Count; moves += n; if (n == 0) break; } return moves;
        }

        /// <summary>
        /// Decals whose box ends exactly in a surface it does not lie on, such as dirt on a wall that reaches down to the ground: the ground's pixels fall in or out of the box by rounding, a strip along the wall flickers.
        /// part: shortens the reach by moving the box off that surface.
        /// </summary>
        static List<DecalProjector> Edges(bool part)
        {
            var found = new List<DecalProjector>(); foreach (var d in Object.FindObjectsByType<DecalProjector>(FindObjectsInactive.Exclude))
            {
                var t = d.transform; var size = d.size; if (d.scaleMode == DecalScaleMode.InheritFromHierarchy) size = Vector3.Scale(size, t.lossyScale); var mid = t.position + t.rotation * d.pivot; var move = Vector3.zero;
                for (var a = 0; a < 3; a++) for (var side = -1; side <= 1; side += 2)
                    {
                        Vector3 Ax(int i) => t.rotation * (i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward); int b = (a + 1) % 3, c = (a + 2) % 3, hits = 0; var n = Ax(a) * side; var face = mid + n * Mathf.Abs(size[a]) / 2;
                        for (var u = -2; u <= 2; u++) for (var v = -2; v <= 2; v++) if (Physics.Raycast(face + Ax(b) * (size[b] * u * 0.22f) + Ax(c) * (size[c] * v * 0.22f) - n * 0.004f, n, out var h, 0.008f, Layers.SightMask, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.distance - 0.004f) < Gap && Vector3.Dot(h.normal, n) < -Along) hits++;
                        if (hits >= 3) move -= n * Step;
                    }
                if (move == Vector3.zero) continue; found.Add(d); if (part) { t.position += move; if (PrefabUtility.IsPartOfPrefabInstance(t)) PrefabUtility.RecordPrefabInstancePropertyModifications(t); }
            }
            return found;
        }

        /// <summary>A mesh made by MapKit for this map, so that it may be changed.</summary>
        static bool Built(MeshRenderer r) { if (PrefabUtility.IsPartOfPrefabInstance(r)) return false; var m = r.GetComponent<MeshFilter>().sharedMesh; var path = AssetDatabase.GetAssetPath(m); return m.isReadable && (path == "" || path.EndsWith("_Geometry.asset")); }

        sealed class Face { public MeshRenderer R; public readonly HashSet<int> Corners = new(); public float Area; }

        /// <summary>Moves the smaller of the faces that meet at p back by a step, with everything of its own mesh that hangs on its corners.</summary>
        static int StepBack(MeshRenderer A, MeshRenderer B, Vector3 p, Vector3 n, HashSet<Object> touched)
        {
            var faces = new List<Face>(); foreach (var r in A == B ? new[] { A } : new[] { A, B }) faces.AddRange(Faces(r, p, n)); if (faces.Count < 2) return 0; var loser = faces.OrderBy(f => f.Area).First(); var mesh = loser.R.GetComponent<MeshFilter>().sharedMesh; touched.Add(mesh);
            var v = mesh.vertices; var rivals = new HashSet<int>(faces.Where(f => f != loser && f.R == loser.R).SelectMany(f => f.Corners)); var at = loser.Corners.Select(i => v[i]).ToArray(); var by = loser.R.transform.InverseTransformVector(n * Step); var moved = v.Select((x, i) => !rivals.Contains(i) && at.Any(c => (c - x).sqrMagnitude < 1e-8f) ? x - by : x).ToArray();
            mesh.vertices = moved; mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh); return 1;
        }

        /// <summary>The flat faces of a mesh in this plane that cover p: each is what hangs together over shared edges.</summary>
        static List<Face> Faces(MeshRenderer r, Vector3 p, Vector3 n)
        {
            var mesh = r.GetComponent<MeshFilter>().sharedMesh; var m = r.localToWorldMatrix; var v = mesh.vertices.Select(x => m.MultiplyPoint3x4(x)).ToArray(); var t = mesh.triangles; var flat = new List<int>(); var edges = new Dictionary<(Vector3Int, Vector3Int), List<int>>(); Vector3Int K(Vector3 x) => Vector3Int.RoundToInt(x * 2000);
            for (var i = 0; i < t.Length; i += 3) { Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]]; if (Mathf.Abs(Vector3.Dot(a - p, n)) > Gap * 1.2f || Mathf.Abs(Vector3.Dot(b - p, n)) > Gap * 1.2f || Mathf.Abs(Vector3.Dot(c - p, n)) > Gap * 1.2f) continue; var g = Vector3.Cross(b - a, c - a); if (g.sqrMagnitude < 1e-12f || Vector3.Dot(g.normalized, n) < Along) continue; flat.Add(i); for (var e = 0; e < 3; e++) { var k = (K(v[t[i + e]]), K(v[t[i + (e + 1) % 3]])); if (!edges.TryGetValue(k, out var l)) edges[k] = l = new(); l.Add(i); } }
            bool Over(int i) { for (var e = 0; e < 3; e++) { Vector3 a = v[t[i + e]], b = v[t[i + (e + 1) % 3]]; if (Vector3.Dot(Vector3.Cross(b - a, p - a), n) < -1e-4f * (b - a).magnitude) return false; } return true; }
            var found = new List<Face>(); var done = new HashSet<int>(); foreach (var s in flat.Where(Over))
            {
                if (!done.Add(s)) continue; var f = new Face { R = r }; var todo = new Stack<int>(); todo.Push(s); while (todo.Count > 0)
                {
                    var i = todo.Pop(); f.Area += Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).magnitude / 2; for (var e = 0; e < 3; e++) { f.Corners.Add(t[i + e]); if (edges.TryGetValue((K(v[t[i + (e + 1) % 3]]), K(v[t[i + e]])), out var next)) foreach (var k in next) if (done.Add(k)) todo.Push(k); } // a neighbour runs along the shared edge the other way
                }
                found.Add(f);
            }
            return found;
        }

        static string Name(MeshRenderer r) { var root = PrefabUtility.GetNearestPrefabInstanceRoot(r.gameObject); var t = root ? root.transform : r.transform; return (t.parent ? t.parent.name + "/" : "") + t.name + (root && root != r.gameObject ? "/" + r.name : ""); }
    }
}
