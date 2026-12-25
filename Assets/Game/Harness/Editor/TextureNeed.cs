using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// How sharp every texture has to be. For each one: the texels a metre it has where it is worn most stretched, against the pixels a metre the screen shows from the nearest place where somebody can stand. 1 = one texel for one pixel, 4 = the two largest steps of it are never drawn.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.TextureNeed.Write -- -hsOut file.tsv      share, width, height, uses, texture, by whom
    /// A texture whose shader lays it out in a way this does not know is reported with share 0 and must be left alone. Guns, people, effects and menus are not looked at.
    /// </summary>
    public static class TextureNeed
    {
        /// <summary>Pixels a metre, one metre from the eye: tier High draws 1918 pixels across a lens of 80 degrees. Nobody is taken to look from nearer than Near.</summary>
        const float Pixels = 1143, Near = 1f;
        sealed class Use { public float share = float.MaxValue; public string by = ""; public int uses; }
        static readonly Dictionary<string, Use> Found = new(); static readonly Dictionary<(Mesh, int), float> Dense = new();
        static Dictionary<Vector2Int, List<Vector3>> _eyes;

        public static void Write()
        {
            Found.Clear(); Dense.Clear(); var file = ScenarioRunner.Arg("-hsOut", ".swarm/need.tsv"); SceneList.Sync(false);
            foreach (var scene in EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path))
            {
                EditorSceneManager.OpenScene(scene); var name = Path.GetFileNameWithoutExtension(scene); Stand(); Physics.SyncTransforms();
                foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Look(r, Reach(r.bounds), name);
                foreach (var d in UnityEngine.Object.FindObjectsByType<DecalProjector>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (d.material) Wear(d.material, _ => Mathf.Sqrt(Mathf.Abs(d.uvScale.x * d.uvScale.y) / Mathf.Max(1e-4f, d.size.x * d.size.y)), Reach(new Bounds(d.transform.position, Vector3.one * 0.2f)), $"{name}/{d.name}");
                Debug.Log($"[HS] texture need: {name}, {_eyes?.Sum(e => e.Value.Count) ?? 0} places to stand, {Found.Count} textures so far");
            }
            _eyes = null; foreach (var p in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.Contains("/Resources/"))) foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponentsInChildren<Renderer>(true)) Look(r, Near, Path.GetFileNameWithoutExtension(p));
            File.WriteAllLines(file, Found.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => { var t = AssetDatabase.LoadAssetAtPath<Texture>(f.Key); return string.Format(CultureInfo.InvariantCulture, "{0:0.00}\t{1}\t{2}\t{3}\t{4}\t{5}", f.Value.share, t.width, t.height, f.Value.uses, f.Key, f.Value.by); })); Debug.Log($"[HS] texture need: {Found.Count} textures in {file}");
        }

        /// <summary>Where one can stand: the floor the undead and bots walk on, a point every 0.7 m, at eye height.</summary>
        static void Stand()
        {
            _eyes = null; var t = NavMesh.CalculateTriangulation(); if (t.indices.Length == 0) return; _eyes = new();
            void Add(Vector3 p) { p.y += 1.62f; var k = Cell(p); if (!_eyes.TryGetValue(k, out var l)) _eyes[k] = l = new(); foreach (var q in l) if ((q - p).sqrMagnitude < 0.2f) return; l.Add(p); }
            for (var i = 0; i < t.indices.Length; i += 3)
            {
                Vector3 a = t.vertices[t.indices[i]], b = t.vertices[t.indices[i + 1]] - a, c = t.vertices[t.indices[i + 2]] - a; int nb = Mathf.Clamp(Mathf.CeilToInt(b.magnitude / 0.7f), 1, 200), nc = Mathf.Clamp(Mathf.CeilToInt(c.magnitude / 0.7f), 1, 200);
                for (var x = 0; x <= nb; x++) for (var y = 0; y <= nc; y++) { float u = x / (float)nb, v = y / (float)nc; if (u + v <= 1.0001f) Add(a + b * u + c * v); }
            }
        }
        static Vector2Int Cell(Vector3 p) => new(Mathf.FloorToInt(p.x / 4), Mathf.FloorToInt(p.z / 4));
        /// <summary>From the nearest eye to these bounds. Whoever aims through a sight sees far things three times as large.</summary>
        static float Reach(Bounds b)
        {
            if (_eyes == null || _eyes.Count == 0) return Near; var best = 1e9f; Vector2Int lo = Cell(b.min), hi = Cell(b.max);
            for (var ring = 0; ring < 60 && best > 1e8f; ring++) for (var x = lo.x - ring - 1; x <= hi.x + ring + 1; x++) for (var z = lo.y - ring - 1; z <= hi.y + ring + 1; z++) { if (ring > 0 && x > lo.x - ring - 1 && x < hi.x + ring + 1 && z > lo.y - ring - 1 && z < hi.y + ring + 1) continue; if (_eyes.TryGetValue(new(x, z), out var l)) foreach (var p in l) best = Mathf.Min(best, b.SqrDistance(p)); }
            return Mathf.Max(Near, Mathf.Sqrt(best) / 3f, Mathf.Min(Mathf.Sqrt(best), 3f));
        }

        static void Look(Renderer r, float reach, string where)
        {
            var mesh = r is SkinnedMeshRenderer s ? s.sharedMesh : r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null; var ms = r.sharedMaterials; var ls = r.transform.lossyScale; var scale = Mathf.Pow(Mathf.Max(1e-9f, Mathf.Abs(ls.x * ls.y * ls.z)), 1 / 3f);
            for (var i = 0; i < ms.Length; i++) if (ms[i]) { var sub = i; Wear(ms[i], mesh ? _ => Density(mesh, Mathf.Min(sub, mesh.subMeshCount - 1)) / scale : null, reach, $"{where}/{r.name}"); }
        }

        public sealed class Shot { public string scene, texture, by; public Vector3 eye, at; }
        /// <summary>For each of these textures and each scene that wears it: the nearest place from which somebody standing sees it clearly. For pictures before and after a change.</summary>
        public static List<Shot> Shots(ICollection<string> textures, Action<string, List<Shot>> inScene, string only = "")
        {
            var all = new List<Shot>(); SceneList.Sync(false); foreach (var scene in EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path))
            {
                if (!System.Text.RegularExpressions.Regex.IsMatch(scene, only) || !AssetDatabase.GetDependencies(scene, true).Any(textures.Contains)) continue; Dense.Clear(); EditorUtility.UnloadUnusedAssetsImmediate(); GC.Collect(); EditorSceneManager.OpenScene(scene); Stand(); Physics.SyncTransforms(); var uses = new Dictionary<string, List<(MeshRenderer r, int sub)>>(); var some = new System.Random(7); var place = Path.GetFileNameWithoutExtension(scene);
                if (_eyes == null) { var seen = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(c => c.cullingMask != 1 << 5).Select((c, i) => new Shot { scene = place, texture = "camera" + i, eye = c.transform.position, at = c.transform.position + c.transform.forward, by = c.name }).ToList(); inScene(place, seen); all.AddRange(seen); continue; } // the menu: what its own cameras see
                foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).OrderBy(r => r.name + r.transform.position)) { if (!r.enabled || r.name.EndsWith("_LOD1") || r.name.EndsWith("_LOD2")) continue; var ms = r.sharedMaterials; for (var i = 0; i < ms.Length; i++) if (ms[i]) foreach (var t in ms[i].GetTexturePropertyNames().Select(ms[i].GetTexture).Where(t => t).Select(AssetDatabase.GetAssetPath).Distinct().Where(textures.Contains)) { if (!uses.TryGetValue(t, out var l)) uses[t] = l = new(); l.Add((r, i)); } }
                var here = new List<Shot>(); foreach (var (t, l) in uses)
                {
                    Shot best = null; var far = 3.6f; foreach (var (r, sub) in l.OrderBy(_ => some.Next()).Take(60))
                    {
                        var m = r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null; if (!m || far < 1.25f) continue; var v = m.vertices; var ix = m.GetTriangles(Mathf.Min(sub, m.subMeshCount - 1)); if (ix.Length < 3) continue; var w = r.transform.localToWorldMatrix;
                        for (var k = 0; k < 80; k++)
                        {
                            var a = some.Next(ix.Length / 3) * 3; Vector3 p = w.MultiplyPoint3x4(v[ix[a]]), q = w.MultiplyPoint3x4(v[ix[a + 1]]), o = w.MultiplyPoint3x4(v[ix[a + 2]]), c = (p + q + o) / 3, n = Vector3.Cross(q - p, o - p).normalized; if (w.determinant < 0) n = -n; var cell = Cell(c);
                            for (var x = -1; x <= 1; x++) for (var z = -1; z <= 1; z++) if (_eyes.TryGetValue(cell + new Vector2Int(x, z), out var es)) foreach (var e in es) { var d = e - c; var len = d.magnitude; if (len < 0.9f || len >= far || Vector3.Dot(n, d / len) < 0.42f || Physics.Linecast(e, c + n * 0.04f)) continue; far = len; best = new Shot { scene = Path.GetFileNameWithoutExtension(scene), texture = t, eye = e, at = c, by = $"{r.name} {len.ToString("0.0", CultureInfo.InvariantCulture)} m" }; }
                        }
                    }
                    if (best != null) here.Add(best);
                }
                inScene(Path.GetFileNameWithoutExtension(scene), here); all.AddRange(here); Debug.Log($"[HS] {Path.GetFileNameWithoutExtension(scene)}: {here.Count} of {uses.Count} textures seen from near");
            }
            _eyes = null; return all;
        }

        /// <summary>UV units a metre of a mesh, taken where it is stretched most (only a fifth of its surface is worse).</summary>
        static float Density(Mesh m, int sub)
        {
            if (Dense.TryGetValue((m, sub), out var known)) return known; var v = m.vertices; var uv = m.uv; var t = m.GetTriangles(sub); var all = new List<(float d, float a)>(); if (uv.Length == v.Length) for (var i = 0; i < t.Length; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2]; var area = Vector3.Cross(v[b] - v[a], v[c] - v[a]).magnitude; Vector2 p = uv[b] - uv[a], q = uv[c] - uv[a]; var flat = Mathf.Abs(p.x * q.y - p.y * q.x); if (area > 1e-9f && flat > 1e-9f) all.Add((Mathf.Sqrt(flat / area), area));
            }
            var share = all.Sum(x => x.a) * 0.2f; var at = 0f; var d = 0f; foreach (var (x, a) in all.OrderBy(x => x.d)) { d = x; at += a; if (at >= share) break; }
            return Dense[(m, sub)] = d;
        }

        static readonly HashSet<string> First = new() { "_BaseMap", "_MainTex", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap", "_EmissionMap", "_MasMap" }, Second = new() { "_BaseMap2", "_BumpMap2", "_MetallicGlossMap2" }, Fixed = new() { "_WorldNoise", "_GrainMap", "_Noise", "_GrimeMap" };
        static readonly HashSet<string> Known = new() { "Universal Render Pipeline/Lit", "Hardscope/WorldLit", "Shader Graphs/Decal", "Hardscope/Character", "Hardscope/Cutout", "Hardscope/PowerUp", "Universal Render Pipeline/Unlit", "Universal Render Pipeline/Simple Lit" };
        static void Wear(Material m, Func<int, float> density, float reach, string by)
        {
            foreach (var p in m.GetTexturePropertyNames())
            {
                var t = m.GetTexture(p); if (!t || Fixed.Contains(p)) continue; var path = AssetDatabase.GetAssetPath(t); if (!path.StartsWith("Assets/Game/") || !m.shader) continue; if (!Found.TryGetValue(path, out var u)) Found[path] = u = new Use(); u.uses++; var name = m.shader.name; var d = 0f;
                if (density != null && (Known.Contains(name) || name.EndsWith("Cutout")))
                {
                    var st = m.HasProperty("_BaseMap") ? m.GetTextureScale("_BaseMap") : Vector2.one; var plane = name == "Hardscope/WorldLit" && m.GetFloat("_Mapping") > 0.5f;
                    if (Second.Contains(p)) d = plane ? 1 / m.GetFloat("_MetersPerTile2") : density(0) * m.GetFloat("_MetersPerTile2"); else if (First.Contains(p) || name == "Shader Graphs/Decal") d = plane ? 1 / m.GetFloat("_MetersPerTile") : density(0) * Mathf.Sqrt(Mathf.Abs(st.x * st.y)); else if (p.StartsWith("_Detail")) { var ds = m.HasProperty("_DetailAlbedoMap") ? m.GetTextureScale("_DetailAlbedoMap") : Vector2.one; d = name == "Hardscope/WorldLit" ? density(0) * m.GetFloat("_DetailTile") : density(0) * Mathf.Sqrt(Mathf.Abs(ds.x * ds.y)); }
                    if (d <= 0 && (First.Contains(p) || Second.Contains(p))) continue; // one single texel for the whole surface: any size will do
                }
                var share = d <= 0 ? 0 : d * Mathf.Sqrt((float)t.width * t.height) * reach / Pixels; if (share < u.share) { u.share = share; u.by = $"{by} {m.shader.name.Split('/').Last()}.{p} {reach.ToString("0.0", CultureInfo.InvariantCulture)} m"; }
            }
        }
    }
}
