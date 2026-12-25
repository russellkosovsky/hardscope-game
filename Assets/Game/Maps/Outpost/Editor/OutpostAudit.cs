using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope.EditorTools
{
    /// <summary>Measures how the map plays: spawns out of sight of each other, every marker reachable, run times, and a picture of how far you can see from every spot.</summary>
    public static class OutpostAudit
    {
        [MenuItem("Hardscope/Maps/Audit Outpost")]
        public static void Run()
        {
            EditorSceneManager.OpenScene(Shots.Resolve("MP_Outpost")); Physics.SyncTransforms(); var eye = Vector3.up * 1.68f; var bad = 0; void Bad(string m) { bad++; Debug.Log("[HS] AUDIT " + m); }
            var all = Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude); var a = all.Where(m => m.type == MarkerType.SpawnAlpha).ToArray(); var b = all.Where(m => m.type == MarkerType.SpawnBravo).ToArray(); var flags = all.Where(m => m.type == MarkerType.Flag).OrderBy(m => m.id).ToArray();
            bool Sees(Vector3 p, Vector3 q) => !Physics.Linecast(p, q, Layers.SightMask, QueryTriggerInteraction.Ignore);
            foreach (var p in a) foreach (var q in b) if (Sees(p.transform.position + eye, q.transform.position + eye)) Bad($"spawns see each other: {p.transform.position} {q.transform.position}");
            foreach (var g in all.GroupBy(m => m.type)) Debug.Log($"[HS] markers {g.Key}: {g.Count()}");
            var home = a[0].transform.position; NavMesh.SamplePosition(home, out var start, 1f, -1); var path = new NavMeshPath();
            foreach (var m in all.Where(m => m.type is not (MarkerType.HeliPath or MarkerType.IntroCamera)))
            {
                if (!NavMesh.SamplePosition(m.transform.position, out var h, 0.7f, -1)) { Bad($"{m.name} at {m.transform.position} is off the navmesh"); continue; }
                if (!NavMesh.CalculatePath(start.position, h.position, -1, path) || path.status != NavMeshPathStatus.PathComplete) Bad($"{m.name} at {m.transform.position} cannot be reached");
                if (Physics.CheckCapsule(m.transform.position + Vector3.up * 0.55f, m.transform.position + Vector3.up * (m.type == MarkerType.Cover ? 0.9f : 1.5f), 0.3f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) Bad($"{m.name} at {m.transform.position} is inside something");
            }
            float Length(Vector3 p, Vector3 q) { NavMesh.SamplePosition(p, out var s, 1.5f, -1); NavMesh.SamplePosition(q, out var e, 1.5f, -1); NavMesh.CalculatePath(s.position, e.position, -1, path); var l = 0f; for (var i = 1; i < path.corners.Length; i++) l += Vector3.Distance(path.corners[i - 1], path.corners[i]); return l; }
            foreach (var f in flags) Debug.Log($"[HS] flag {f.id}: Alpha {a.Average(s => Length(s.transform.position, f.transform.position)) / 7.4f:0.0} s, Bravo {b.Average(s => Length(s.transform.position, f.transform.position)) / 7.4f:0.0} s of sprinting");
            Debug.Log($"[HS] spawn to spawn: {a.Average(s => b.Average(t => Length(s.transform.position, t.transform.position))) / 7.4f:0.0} s");
            // How far you can see, standing, from each square metre.
            const int n = 66, scale = 8; var tex = new Texture2D(n * scale, n * scale, TextureFormat.RGB24, false); var longest = new List<(float d, Vector3 p, float yaw)>(); var mean = 0f; var count = 0;
            for (var i = 0; i < n; i++) for (var j = 0; j < n; j++)
                {
                    var p = new Vector3(i - n / 2 + 0.5f, 0, j - n / 2 + 0.5f); var c = new Color(0.06f, 0.06f, 0.08f);
                    if (NavMesh.SamplePosition(OutpostGround.At(p.x, p.z), out var h, 0.6f, -1) && Mathf.Abs(h.position.x - p.x) < 0.5f && Mathf.Abs(h.position.z - p.z) < 0.5f)
                    {
                        float far = 0, sum = 0, fy = 0; for (var r = 0; r < 72; r++) { var d = Quaternion.Euler(0, r * 5, 0) * Vector3.forward; var l = Physics.Raycast(h.position + eye, d, out var hit, 90, Layers.SightMask, QueryTriggerInteraction.Ignore) ? hit.distance : 90; sum += l; if (l > far) { far = l; fy = r * 5; } }
                        c = Color.Lerp(Color.Lerp(new Color(0.1f, 0.25f, 0.7f), new Color(0.2f, 0.8f, 0.3f), far / 30f), new Color(1f, 0.25f, 0.1f), (far - 30) / 30f); longest.Add((far, h.position, fy)); mean += sum / 72; count++;
                    }
                    for (var u = 0; u < scale; u++) for (var v = 0; v < scale; v++) tex.SetPixel(i * scale + u, j * scale + v, c);
                }
            foreach (var m in all) { var q = m.transform.position; var col = m.type switch { MarkerType.SpawnAlpha => Color.cyan, MarkerType.SpawnBravo => Color.magenta, MarkerType.Flag => Color.yellow, MarkerType.Snipe => Color.white, MarkerType.Cover => Color.black, _ => Color.clear }; if (col.a > 0) for (var u = -2; u <= 2; u++) for (var v = -2; v <= 2; v++) tex.SetPixel(Mathf.RoundToInt((q.x + n / 2f) * scale) + u, Mathf.RoundToInt((q.z + n / 2f) * scale) + v, col); }
            Directory.CreateDirectory(".swarm/audit"); File.WriteAllBytes(".swarm/audit/sight.png", tex.EncodeToPNG());
            longest.Sort((x, y) => y.d.CompareTo(x.d)); Debug.Log($"[HS] walkable {count} m2, mean view {mean / count:0.0} m, median longest view {longest[longest.Count / 2].d:0.0} m, longest {string.Join("; ", longest.Take(3).Select(l => $"{l.d:0} m at {l.p:0.0} yaw {l.yaw:0}"))}");
            bad += Spawns();
            foreach (var f in Standing()) Bad(f);
            foreach (var f in FaceFight.Check()) Bad(f);
            Debug.Log(bad == 0 ? "[HS] AUDIT PASS" : $"[HS] AUDIT {bad} problems");
        }

        /// <summary>Things that are held from the side or from above, or that lie on wire and cloth.</summary>
        static readonly System.Text.RegularExpressions.Regex Held = new("^(P_)?(CamoNet|DoorSteel|SlitFrame|Hatch|GateSteel|BarrierArm|Extinguisher|PowerBox|UtilityBox|BenchVice|Razor|Tent_|Shrub)"), Planted = new("^(P_)?(PoleWood|DeskLamp)"); // planted: stands on one small foot, which only has to be there
        /// <summary>
        /// What stands needs something under it, all the way round its middle: ground, a floor or another thing, touched or sunk into. So a pile that leans out over the trench is found, and a house on a slope that only its uphill side touches.
        /// Everything you can see is turned into collision for this, because what collides here is mostly plain boxes. Looks at placed props and models and at the houses in the valley, not at built walls.
        /// </summary>
        public static List<string> Standing()
        {
            const int layer = 31, cells = 16; const float reach = 0.05f; var bad = new List<string>(); var made = new List<GameObject>(); var owner = new Dictionary<Collider, Transform>(); var things = new Dictionary<Transform, List<MeshFilter>>();
            var groups = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude); var owned = new HashSet<Renderer>(groups.SelectMany(g => g.GetLODs()).SelectMany(l => l.renderers).Where(r => r));
            void Take(Transform root, IEnumerable<Renderer> rs) { foreach (var r in rs) if (r && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh && r.sharedMaterial && r.sharedMaterial.renderQueue < 2900) { if (!things.TryGetValue(root, out var l)) things[root] = l = new(); l.Add(f); } }
            foreach (var g in groups) Take(g.transform, g.GetLODs()[0].renderers); foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude)) if (r.enabled && !owned.Contains(r)) Take(r.transform, new[] { r });
            foreach (var (root, fs) in things) foreach (var f in fs) { var g = new GameObject("standing") { layer = layer }; made.Add(g); g.transform.SetPositionAndRotation(f.transform.position, f.transform.rotation); g.transform.localScale = f.transform.lossyScale; var c = g.AddComponent<MeshCollider>(); c.sharedMesh = f.sharedMesh; owner[c] = root; }
            Physics.SyncTransforms(); var hits = new RaycastHit[64]; var seen = 0;
            foreach (var (root, fs) in things)
            {
                var mesh = AssetDatabase.GetAssetPath(fs[0].sharedMesh); if (Held.IsMatch(root.name) || !(mesh.EndsWith(".fbx") || root.name == "House")) continue; seen++;
                var p = fs.SelectMany(f => f.sharedMesh.vertices.Select(f.transform.TransformPoint)).ToArray(); var lo = p.Aggregate(Vector3.Min); var hi = p.Aggregate(Vector3.Max); var size = hi - lo; var foot = new Dictionary<int, Vector3>();
                foreach (var v in p) { var key = Mathf.Min(cells - 1, (int)((v.x - lo.x) / Mathf.Max(size.x, 0.01f) * cells)) * cells + Mathf.Min(cells - 1, (int)((v.z - lo.z) / Mathf.Max(size.z, 0.01f) * cells)); if (!foot.TryGetValue(key, out var o) || v.y < o.y) foot[key] = v; }
                var under = new List<Vector2>(); var air = 9f; var mid = new Vector2(p.Average(v => v.x), p.Average(v => v.z)); var feet = foot.Values.ToList();
                for (var i = 0; i < cells * cells; i++) // corners alone miss a flat box that lies across a smaller one
                { var o = new Vector3(lo.x + size.x * (i % cells + 0.5f) / cells, lo.y - 0.05f, lo.z + size.z * (i / cells + 0.5f) / cells); var first = 99f; for (var j = Physics.RaycastNonAlloc(o, Vector3.up, hits, size.y + 0.1f, 1 << layer) - 1; j >= 0; j--) if (owner[hits[j].collider] == root) first = Mathf.Min(first, hits[j].distance); if (first < 99) feet.Add(o + Vector3.up * first); }
                foreach (var v in feet)
                { var near = 9f; var deep = hi.y + 0.01f - v.y; for (var i = Physics.RaycastNonAlloc(v + Vector3.up * deep, Vector3.down, hits, deep + 2, 1 << layer) - 1; i >= 0; i--) if (owner[hits[i].collider] != root) near = Mathf.Min(near, Mathf.Max(0, hits[i].distance - deep)); if (near < reach) under.Add(new Vector2(v.x, v.z) - mid); if (v.y < lo.y + 0.1f) air = Mathf.Min(air, near); }
                var lean = 0f; for (var a = 0; a < 16; a++) { var d = new Vector2(Mathf.Sin(a * Mathf.PI / 8), Mathf.Cos(a * Mathf.PI / 8)); lean = Mathf.Max(lean, under.Count == 0 ? 9 : -under.Max(q => Vector2.Dot(q, d))); }
                if (under.Count == 0 || lean > 0.03f + 0.03f * size.y && !Planted.IsMatch(root.name)) bad.Add(under.Count == 0 ? $"{root.name} at {root.position:0.0} hangs in the air, {(air > 2 ? "over 2" : air.ToString("0.00"))} m over what is below" : $"{root.name} at {root.position:0.0} leans out over nothing: its middle is {lean:0.00} m beyond what carries it");
            }
            foreach (var g in made) Object.DestroyImmediate(g); Debug.Log($"[HS] {seen} things looked at from below, {bad.Count} stand on nothing"); return bad;
        }

        /// <summary>Nobody may start inside something: standing room, and no roof right above (a hollow wreck is empty inside).</summary>
        static int Spawns()
        {
            var bad = 0; Physics.SyncTransforms(); foreach (var m in Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude)) if (m.type is MarkerType.SpawnAlpha or MarkerType.SpawnBravo or MarkerType.SpawnAny && !Free(m.transform.position, 0.35f)) { bad++; Debug.Log($"[HS] {m.name} at {m.transform.position:0.0} stands inside something"); }
            return bad;
        }
        static bool Free(Vector3 p, float r) => !Physics.CheckCapsule(p + Vector3.up * (r + 0.15f), p + Vector3.up * 1.6f, r, Layers.MoveMask, QueryTriggerInteraction.Ignore) && !Physics.Raycast(p + Vector3.up * 0.3f, Vector3.up, 1.9f, Layers.MoveMask, QueryTriggerInteraction.Ignore) && !Within(p + Vector3.up, r);
        /// <summary>Inside the box around something as big as a car, whether or not it has collision there.</summary>
        static bool Within(Vector3 p, float margin) => Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Any(r => { var s = r.bounds.size; if (Mathf.Min(s.x, Mathf.Min(s.y, s.z)) < 1.2f || Mathf.Max(s.x, s.z) > 9 || r.name.Contains("Net")) return false; var b = r.localBounds; var k = r.transform.lossyScale; b.Expand(new Vector3(margin / Mathf.Abs(k.x), margin / Mathf.Abs(k.y), margin / Mathf.Abs(k.z)) * 2); return b.Contains(r.transform.InverseTransformPoint(p)); });
        /// <summary>What the bake costs and whether it holds: size of the lightmaps, who fills them, and Mixed lamps that found no free channel in the shadow mask (those light almost nothing).</summary>
        public static void Light()
        {
            var maps = LightmapSettings.lightmaps; long Bytes(Texture2D t) => t ? UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t) : 0;
            Debug.Log($"[HS] lightmaps: {string.Join(", ", maps.Select(m => $"{m.lightmapColor.width}x{m.lightmapColor.height}"))}; {maps.Sum(m => Bytes(m.lightmapColor) + Bytes(m.lightmapDir) + Bytes(m.shadowMask)) / 1048576f:0.0} MB");
            var by = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(r => r.lightmapIndex >= 0 && r.lightmapIndex < maps.Length).GroupBy(r => r.name.Split('_')[0]).Select(g => (g.Key, n: g.Count(), px: g.Sum(r => r.lightmapScaleOffset.x * r.lightmapScaleOffset.y * maps[r.lightmapIndex].lightmapColor.width * maps[r.lightmapIndex].lightmapColor.height))).OrderByDescending(x => x.px).ToArray();
            Debug.Log($"[HS] lightmap texels: {by.Sum(x => x.px) / 1e6f:0.00} M; most: {string.Join(", ", by.Take(12).Select(x => $"{x.Key} x{x.n} {x.px / 1000:0}k"))}");
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.lightmapBakeType == LightmapBakeType.Mixed && l.bakingOutput.occlusionMaskChannel < 0) Debug.Log($"[HS] {l.name} at {l.transform.position} is Mixed but has no channel");
        }

        /// <summary>What each view asks of the graphics card: triangles and draws after detail levels (no occlusion), shadow casters nearby, and the props that cost most.</summary>
        public static void Cost(string views)
        {
            var bias = 2f; var groups = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude); var owned = new HashSet<Renderer>(groups.SelectMany(g => g.GetLODs()).SelectMany(l => l.renderers).Where(r => r)); var loose = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(r => r.enabled && !owned.Contains(r)).ToArray();
            static long Tris(Renderer r) { var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) return 0; long n = 0; for (var i = 0; i < f.sharedMesh.subMeshCount; i++) n += f.sharedMesh.GetIndexCount(i) / 3; return n; }
            foreach (var v in views.Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                var p = v.Split(':'); var n = p[1].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); var eye = new Vector3(n[0], n[1], n[2]); var cam = new GameObject("CostCam").AddComponent<Camera>(); cam.transform.SetPositionAndRotation(eye, Quaternion.Euler(n[4], n[3], 0)); cam.fieldOfView = n[5]; cam.aspect = 16f / 9; cam.farClipPlane = 1500; var planes = GeometryUtility.CalculateFrustumPlanes(cam); var tan = Mathf.Tan(n[5] * 0.5f * Mathf.Deg2Rad);
                long tris = 0, shadow = 0; int draws = 0, casters = 0; var by = new Dictionary<string, long>(); void Add(Renderer r, string name) { var t = Tris(r); if (GeometryUtility.TestPlanesAABB(planes, r.bounds)) { tris += t; draws += r.sharedMaterials.Length; by[name] = by.TryGetValue(name, out var o) ? o + t : t; } if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off && Vector3.Distance(r.bounds.ClosestPoint(eye), eye) < 80) { shadow += t; casters += r.sharedMaterials.Length; } }
                foreach (var r in loose) Add(r, r.name.Split('_')[0]);
                foreach (var g in groups) { var h = g.size * Mathf.Abs(g.transform.lossyScale.x) / (Vector3.Distance(g.transform.TransformPoint(g.localReferencePoint), eye) * 2 * tan) * bias; foreach (var l in g.GetLODs()) if (h >= l.screenRelativeTransitionHeight) { foreach (var r in l.renderers) if (r) Add(r, g.name); break; } }
                Object.DestroyImmediate(cam.gameObject); Debug.Log($"[HS] cost {p[0]}: {tris / 1000}k triangles, {draws} draws; shadows {shadow / 1000}k, {casters} casters; most: {string.Join(", ", by.OrderByDescending(x => x.Value).Take(8).Select(x => $"{x.Key} {x.Value / 1000}k"))}");
            }
        }
    }
}
