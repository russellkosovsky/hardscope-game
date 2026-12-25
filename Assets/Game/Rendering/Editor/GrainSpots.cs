using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// What a player sees with the nose against a wall. Walks every map, counts which materials come within reach of the eye, and takes pictures from there.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.GrainSpots.Survey --timeout 3000 -- -hsOut dir [-hsMaps MP_Drydock,...]    writes dir/spots.txt, dir/materials.txt and a picture of each spot
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.GrainSpots.Shoot  --timeout 3000 -- -hsOut dir -hsSpots file [-hsOnly name,name] [-hsWhat on]    the same places again, without and with the grain
    /// </summary>
    public static class GrainSpots
    {
        const int Layer = 31, W = 1728, H = 1117; const float Fov = 56.9f; // 80 degrees across, the game's own setting
        class Spot { public string name, scene, mat; public Vector3 pos; public float yaw, pitch; }
        class Hit { public Vector3 from, point, normal; public Material mat; public bool prone; }

        public static void Survey()
        {
            var dir = ScenarioRunner.Arg("-hsOut", ".swarm/closeup/before"); Directory.CreateDirectory(dir); var all = new List<Spot>(); var table = new StringBuilder();
            foreach (var scene in ScenarioRunner.Arg("-hsMaps", "MP_Drydock,MP_Outpost,ZM_Blackridge,MP_Highline").Split(','))
            {
                EditorSceneManager.OpenScene(Shots.Resolve(scene), OpenSceneMode.Single); var rnd = new System.Random(5); float R() => (float)rnd.NextDouble();
                var far = new HashSet<Renderer>(); foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude)) { var l = g.GetLODs(); var near = new HashSet<Renderer>(l.Length > 0 ? l[0].renderers : new Renderer[0]); foreach (var x in l.Skip(1)) foreach (var r in x.renderers) if (r && !near.Contains(r)) far.Add(r); }
                var solid = new Dictionary<Collider, (MeshRenderer r, Mesh m)>(); var density = new Dictionary<Material, List<(float area, float metres)>>();
                foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
                {
                    var mesh = r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null; if (!r.enabled || !mesh || far.Contains(r) || mesh.GetTopology(0) != MeshTopology.Triangles || r.sharedMaterials.All(m => !m || m.renderQueue > 2600)) continue;
                    var go = new GameObject("probe") { layer = Layer }; go.transform.SetParent(r.transform, false); var c = go.AddComponent<MeshCollider>(); c.sharedMesh = mesh; solid[c] = (r, mesh); CloseGrain.Sizes(r, mesh, density);
                }
                Physics.SyncTransforms(); var tri = NavMesh.CalculateTriangulation(); if (tri.indices.Length == 0) { var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(Path.GetDirectoryName(Shots.Resolve(scene)) + "/NavMesh_Nav.asset"); if (data) NavMesh.AddNavMeshData(data); tri = NavMesh.CalculateTriangulation(); }
                var sum = 0f; var upTo = new float[tri.indices.Length / 3]; Vector3 V(int i) => tri.vertices[tri.indices[i]]; for (var i = 0; i < upTo.Length; i++) upTo[i] = sum += Vector3.Cross(V(i * 3 + 1) - V(i * 3), V(i * 3 + 2) - V(i * 3)).magnitude;
                Material At(RaycastHit h) { var (r, m) = solid[h.collider]; for (var s = 0; s < m.subMeshCount; s++) { var d = m.GetSubMesh(s); if (h.triangleIndex * 3 >= d.indexStart && h.triangleIndex * 3 < d.indexStart + d.indexCount) return r.sharedMaterials.ElementAtOrDefault(Mathf.Min(s, r.sharedMaterials.Length - 1)); } return r.sharedMaterial; }
                var hits = new List<Hit>(); var grounds = new List<Hit>();
                for (var n = 0; n < 9000; n++)
                {
                    var t = System.Array.BinarySearch(upTo, R() * sum); if (t < 0) t = Mathf.Min(~t, upTo.Length - 1); float a = R(), b = R(); if (a + b > 1) { a = 1 - a; b = 1 - b; } var p = V(t * 3) + (V(t * 3 + 1) - V(t * 3)) * a + (V(t * 3 + 2) - V(t * 3)) * b;
                    if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var g, 1.2f, 1 << Layer)) { grounds.Add(new Hit { from = g.point + Vector3.up * 0.36f, point = g.point, normal = g.normal, mat = At(g), prone = true }); p = g.point; }
                    for (var k = 0; k < 12; k++) foreach (var prone in new[] { false, true })
                    {
                        var eye = p + Vector3.up * (prone ? 0.36f : 1.64f); var d = Quaternion.Euler(prone ? 0 : 8, k * 30 + n * 7, 0) * Vector3.forward; if (Physics.Raycast(eye, d, out var h, 0.9f, 1 << Layer)) hits.Add(new Hit { from = eye, point = h.point, normal = h.normal, mat = At(h), prone = prone });
                    }
                }
                hits.RemoveAll(h => !h.mat); grounds.RemoveAll(h => !h.mat); table.AppendLine($"# {scene}: {hits.Count} walls, {grounds.Count} floors");
                foreach (var (what, list) in new[] { ("wall", hits), ("floor", grounds) }) foreach (var g in list.GroupBy(h => h.mat).OrderByDescending(g => g.Count()).Where(g => g.Count() > list.Count * 0.004f)) table.AppendLine($"{what}\t{100f * g.Count() / list.Count:0.0}\t{100f * g.Count(h => h.prone) / g.Count():0}\t{g.Key.name}\t{g.Key.shader.name}\t{Size(g.Key)}\t{Metres(density, g.Key):0.00}\t{string.Join(" ", g.Key.shaderKeywords)}");
                // One place for each of the materials met most, standing and lying in turn; every fourth a floor.
                bool Free(Vector3 v) => !Physics.CheckSphere(v, 0.16f, 1 << Layer); Vector3 Mean(Vector3 v, Vector3 d) { var s = Vector3.zero; var side = Vector3.Cross(Vector3.up, d); for (var i = 0; i < 25; i++) if (Physics.Raycast(v + side * ((i % 5 - 2) * 0.13f) + Vector3.up * ((i / 5 - 2) * 0.1f), d, out var h, 1.2f, 1 << Layer)) s += h.normal; s.y = 0; return s.normalized; }
                var walls = hits.GroupBy(h => h.mat).OrderByDescending(g => g.Count()).Where(g => g.Key.renderQueue <= 2100).Take(16).ToList(); var no = 0; var used = new List<Vector3>();
                foreach (var g in walls)
                {
                    var prone = no % 3 == 2; foreach (var h in g.OrderBy(h => h.prone == prone ? 0 : 1).ThenBy(_ => rnd.Next()).Take(60))
                    {
                        var d = h.point - h.from; d.y = 0; d.Normalize(); var m = Mean(h.from, d); if (m == Vector3.zero) continue; var near = 0.34f + 0.05f * (no % 5); if (!Physics.Raycast(h.from, -m, out var w, 1.5f, 1 << Layer) || At(w) != g.Key) continue;
                        var eye = w.point + m * near; if (!Free(eye) || used.Any(u => (u - eye).sqrMagnitude < 4)) continue; used.Add(eye); var turn = no % 2 == 0 ? 27 : -27;
                        all.Add(new Spot { name = $"{Short(scene)}{no:00}_{(h.prone ? "lie" : "stand")}_{g.Key.name}", scene = scene, mat = g.Key.name, pos = eye, yaw = Quaternion.LookRotation(-m).eulerAngles.y + turn, pitch = h.prone ? 2 : 9 }); break;
                    }
                    no++;
                }
                foreach (var g in grounds.GroupBy(h => h.mat).OrderByDescending(g => g.Count()).Take(5)) { foreach (var h in g.OrderBy(_ => rnd.Next()).Take(60)) if (Free(h.from) && Physics.Raycast(h.from, Quaternion.Euler(0, 0, 0) * new Vector3(0.6f, -0.5f, 0.6f), out var w, 2f, 1 << Layer) && At(w) == g.Key) { all.Add(new Spot { name = $"{Short(scene)}{no:00}_floor_{g.Key.name}", scene = scene, mat = g.Key.name, pos = h.from, yaw = 45, pitch = 24 }); break; } no++; }
                Take(all.Where(s => s.scene == scene), dir, "");
            }
            File.WriteAllText(dir + "/materials.txt", table.ToString()); File.WriteAllLines(dir + "/spots.txt", all.Select(s => string.Join("|", s.name, s.scene, string.Join(",", new[] { s.pos.x, s.pos.y, s.pos.z, s.yaw, s.pitch }.Select(f => f.ToString("0.###", CultureInfo.InvariantCulture))), s.mat))); Debug.Log($"[HS] {all.Count} spots");
        }
        static string Short(string scene) => scene.Substring(3, 1).ToLowerInvariant();
        static string Size(Material m) { var t = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null; return t ? $"{t.width}x{t.height}\t{(m.HasProperty("_Mapping") && m.GetFloat("_Mapping") > 0 ? 0 : m.GetTextureScale("_BaseMap").x):0.##}" : "-\t-"; }

        static float Metres(Dictionary<Material, List<(float, float)>> d, Material m) => d.TryGetValue(m, out var l) && l.Count > 0 ? CloseGrain.Middle(l) : 0;

        static List<Spot> Read()
        {
            var only = ScenarioRunner.Arg("-hsOnly", "").Split(',').Where(x => x != "").ToArray(); return File.ReadAllLines(ScenarioRunner.Arg("-hsSpots")).Select(l => l.Split('|')).Select(p => { var f = p[2].Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); return new Spot { name = p[0], scene = p[1], pos = new Vector3(f[0], f[1], f[2]), yaw = f[3], pitch = f[4], mat = p[3] }; }).Where(s => only.Length == 0 || only.Any(s.name.StartsWith)).ToList();
        }
        public static void Shoot()
        {
            var dir = ScenarioRunner.Arg("-hsOut"); Directory.CreateDirectory(dir); var spots = Read();
            foreach (var g in spots.GroupBy(s => s.scene)) { EditorSceneManager.OpenScene(Shots.Resolve(g.Key), OpenSceneMode.Single); if (ScenarioRunner.Arg("-hsWhat", "both") != "on") { Shader.SetGlobalFloat("_HsGrainOff", 1); Take(g, dir, "_off"); } Shader.SetGlobalFloat("_HsGrainOff", 0); Take(g, dir, "_on"); }
        }
        /// <summary>
        /// What the grain costs on High: the same picture without and with it in turn, drawn three times as large as in the game so that the graphics chip is the brake, and counted back.
        ///   python3 -I quiet.py me -- python3 -I Tools/u.py method Hardscope.EditorTools.GrainSpots.Cost -- -hsSpots file -hsOnly d04,...
        /// "far" is the same place seen from 6 m further back. With a copy of an older shader in the project (-hsOld "Hardscope/Old/WorldLit") that one is measured as well.
        /// </summary>
        public static void Cost()
        {
            var old = Shader.Find(ScenarioRunner.Arg("-hsOld", "-")); QualitySettings.SetQualityLevel(2, true); var urp = UniversalRenderPipeline.asset; urp.renderScale = 1; const int w = 3264, h = 2110; const float share = 1886f * 1219 / (w * h); var world = Shader.Find("Hardscope/WorldLit");
            foreach (var g in Read().GroupBy(s => s.scene))
            {
                EditorSceneManager.OpenScene(Shots.Resolve(g.Key), OpenSceneMode.Single); var cam = new GameObject("GrainCamera").AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500; cam.fieldOfView = Fov; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; var rt = Capture.Target(w, h); cam.targetTexture = rt; var px = new Texture2D(1, 1);
                var mats = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).SelectMany(r => r.sharedMaterials).Where(m => m && m.shader == world).Distinct().ToArray();
                double Time(int n) { cam.Render(); cam.Render(); RenderTexture.active = rt; px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); var t = System.Diagnostics.Stopwatch.StartNew(); for (var i = 0; i < n; i++) cam.Render(); px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; return t.Elapsed.TotalMilliseconds / n; }
                foreach (var s in g) foreach (var back in new[] { 0f, 6f })
                {
                    var look = Quaternion.Euler(s.pitch, s.yaw, 0); cam.transform.SetPositionAndRotation(s.pos - look * Vector3.forward * back, look); var ways = old ? new[] { "old", "off", "on" } : new[] { "off", "on" }; var all = ways.ToDictionary(x => x, _ => new List<double>());
                    foreach (var way in ways) { Set(way); Time(10); }
                    for (var r = 0; r < 24; r++) foreach (var way in ways) { Set(way); all[way].Add(Time(12)); }
                    double Mid(string way) => all[way].OrderBy(x => x).ElementAt(all[way].Count / 2); double Gap(string a, string b) { var d = all[a].Zip(all[b], (x, y) => x - y).OrderBy(x => x).ToList(); return d[d.Count / 2] * share; }
                    Debug.Log($"[HS] cost {s.name} {(back > 0 ? "far" : "near")}: {string.Join(", ", ways.Select(x => $"{x} {Mid(x):0.00}"))} ms at {w}x{h}; at High's own size the grain adds {Gap("on", "off"):+0.000;-0.000} ms{(old ? $", against the old shader {Gap("on", "old"):+0.000;-0.000} ms" : "")}");
                }
                Set("on"); cam.targetTexture = null; rt.Release();
                void Set(string way) { Shader.SetGlobalFloat("_HsGrainOff", way == "on" ? 0 : 1); if (old) foreach (var m in mats) { var q = m.renderQueue; var want = way == "old" ? old : world; if (m.shader != want) { m.shader = want; m.renderQueue = q; } } }
            }
        }

        /// <summary>
        /// Does it shimmer? Each picture against the same one drawn at twice the size and averaged: what differs is what crawls when the player moves. In steps of 256, without and with the grain, from the spot and from further back.
        ///   python3 -I Tools/u.py method Hardscope.EditorTools.GrainSpots.Shimmer -- -hsSpots file -hsOnly d05,...
        /// </summary>
        public static void Shimmer()
        {
            UniversalRenderPipeline.asset.renderScale = 1;
            foreach (var g in Read().GroupBy(s => s.scene))
            {
                EditorSceneManager.OpenScene(Shots.Resolve(g.Key), OpenSceneMode.Single); var cam = new GameObject("GrainCamera").AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500; cam.fieldOfView = Fov; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                double Crawl()
                {
                    for (var i = 0; i < 6; i++) Capture.Render(cam, 320, 180, false); var a = Capture.Take(cam, W, H, false); var b = Capture.Take(cam, W * 2, H * 2, false); var p = a.GetPixels32(); var q = b.GetPixels32(); var sum = 0.0;
                    for (var y = 0; y < H; y++) for (var x = 0; x < W; x++) { var k = y * 2 * W * 2 + x * 2; sum += Mathf.Abs(p[y * W + x].g - (q[k].g + q[k + 1].g + q[k + W * 2].g + q[k + W * 2 + 1].g) / 4f); } Object.DestroyImmediate(a); Object.DestroyImmediate(b); return sum / (W * H);
                }
                foreach (var s in g) { var line = ""; var look = Quaternion.Euler(s.pitch, s.yaw, 0); foreach (var back in new[] { 0f, 0.6f, 1.2f, 1.8f }) { cam.transform.SetPositionAndRotation(s.pos - look * Vector3.forward * back, look); Shader.SetGlobalFloat("_HsGrainOff", 1); var off = Crawl(); Shader.SetGlobalFloat("_HsGrainOff", 0); line += $", {back:0.0} m back {off:0.00} -> {Crawl():0.00}"; } Debug.Log($"[HS] crawl {s.name}{line}"); }
            }
        }

        /// <summary>Materials from the table first, then Shoot.</summary>
        public static void Round() { CloseGrain.Apply(); Shoot(); }
        static void Take(IEnumerable<Spot> spots, string dir, string end)
        {
            var cam = new GameObject("GrainCamera").AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500; cam.cullingMask = ~(1 << 5); cam.fieldOfView = Fov; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var urp = UniversalRenderPipeline.asset; var scale = urp ? urp.renderScale : 1f; if (urp) urp.renderScale = 1f;
            foreach (var s in spots) { cam.transform.SetPositionAndRotation(s.pos, Quaternion.Euler(s.pitch, s.yaw, 0)); for (var i = 0; i < 6; i++) Capture.Render(cam, 320, 180, false); File.WriteAllBytes($"{dir}/{s.name}{end}.png", Capture.Render(cam, W, H, false)); }
            if (urp) urp.renderScale = scale; Object.DestroyImmediate(cam.gameObject);
        }
    }
}
