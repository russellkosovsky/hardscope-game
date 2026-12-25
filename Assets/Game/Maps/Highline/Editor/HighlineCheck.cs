using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.AI.Navigation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using static Hardscope.EditorTools.HighlineLayout;

namespace Hardscope.EditorTools
{
    /// <summary>Does the open map play? Markers on the navmesh, routes and their times, no spawn in sight of an enemy spawn. HighlineCheck.Only looks at the scene as it lies on disk, every build ends with it; HighlineCheck.Pictures renders the standard views.</summary>
    public static class HighlineCheck
    {
        const float Sprint = 7.4f;

        public static void Only()
        {
            EditorSceneManager.OpenScene("Assets/Game/Maps/Highline/MP_Highline.unity");
            Physics.SyncTransforms(); Run();
        }

        public static void Run()
        {
            var bad = 0; void Fail(string s) { bad++; if (bad < 60) Debug.LogError("[HS] CHECK " + s); }
            if (LightmapSettings.lightmaps.Length > 4) Fail($"{LightmapSettings.lightmaps.Length} lightmaps, four is the budget: lower BuildHighline.Texels");
            foreach (var p in Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Exclude)) if (Spoilt(UnityEditor.AssetDatabase.GetAssetPath(p.bakedTexture ? p.bakedTexture : p.customBakedTexture))) Fail($"glowing pixels in the reflection probe at {p.transform.position:0.0}: photograph them again with BuildHighline.Probes");
            // The shadow mask holds four overlapping Mixed lamps, the sun is one of them; the fifth gives almost no light, a different one after every bake.
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.lightmapBakeType == LightmapBakeType.Mixed && l.bakingOutput.isBaked && (l.bakingOutput.mixedLightingMode != MixedLightingMode.Shadowmask || l.bakingOutput.lightmapBakeType != LightmapBakeType.Mixed || l.bakingOutput.occlusionMaskChannel < 0)) Fail($"mixed lamp {l.name} at {l.transform.position:0.0} found no free channel in the shadow mask: too many overlap, bake one of them");
            var alpha = MapMarker.Find(MarkerType.SpawnAlpha); var bravo = MapMarker.Find(MarkerType.SpawnBravo); var any = MapMarker.Find(MarkerType.SpawnAny); var flags = MapMarker.Find(MarkerType.Flag); var snipe = MapMarker.Find(MarkerType.Snipe); var cover = MapMarker.Find(MarkerType.Cover); var lanes = MapMarker.Find(MarkerType.Lane);
            Debug.Log($"[HS] markers: {alpha.Count} alpha, {bravo.Count} bravo, {any.Count} any, {flags.Count} flags, {snipe.Count} snipe, {cover.Count} cover, {lanes.Count} lane, {MapMarker.Find(MarkerType.HeliPath).Count} heli, {MapMarker.Find(MarkerType.IntroCamera).Count} intro");

            Vector3 On(MapMarker m) { if (NavMesh.SamplePosition(m.transform.position, out var h, 0.7f, NavMesh.AllAreas)) return h.position; Fail($"{m.name} at {m.transform.position:0.0} is off the navmesh"); return m.transform.position; }
            foreach (var m in alpha.Concat(bravo).Concat(any)) if (Physics.CheckCapsule(m.transform.position + Vector3.up * 0.45f, m.transform.position + Vector3.up * 1.5f, 0.34f, Layers.MoveMask)) Fail($"{m.name} at {m.transform.position:0.0} is inside something");
            foreach (var a in alpha) foreach (var b in bravo) if (Sees(a, b)) Fail($"spawn {a.transform.position:0.0} sees enemy spawn {b.transform.position:0.0}");

            var path = new NavMeshPath(); float Length(Vector3 a, Vector3 b) { if (!NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return -1; var l = 0f; for (var i = 1; i < path.corners.Length; i++) l += Vector3.Distance(path.corners[i - 1], path.corners[i]); return l; }
            var home = On(alpha[0]); var far = alpha.Concat(bravo).Concat(any).Concat(flags).Concat(snipe).Concat(cover).Concat(lanes).Where(m => Length(home, On(m)) < 0).ToList();
            // They were placed before there was a floor to connect to.
            foreach (var l in Object.FindObjectsByType<NavMeshLink>(FindObjectsInactive.Exclude)) { l.UpdateLink(); Vector3 a = l.transform.TransformPoint(l.startPoint), b = l.transform.TransformPoint(l.endPoint); foreach (var (from, to) in new[] { (a, b), (b, a) }) { var d = Length(from, to); if (d < 0 || d > Vector3.Distance(a, b) + 1) Fail($"the link {from:0.0} -> {to:0.0} does not connect ({d:0.0} m)"); } }
            // What cannot be walked to must be a jump away: the same links the bots find when the map loads.
            NavLinks.Build(); foreach (var l in NavLinks.All) if (Mathf.Abs(l.To.y - l.From.y) < 0.6f && Physics.Linecast(l.To + Vector3.up * 1.35f, l.From + Vector3.up * 1.35f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) Fail($"a jump link leads out of something solid: {l.From:0.0} -> {l.To:0.0}");
            foreach (var m in far) if (Length(home, On(m)) < 0) Fail($"no route to {m.name} at {m.transform.position:0.0}"); else Debug.Log($"[HS] only by jumping: {m.name} at {m.transform.position:0.0}"); Debug.Log($"[HS] {NavLinks.All.Count} jump links: {string.Join(", ", NavLinks.All.Where(l => l.From.x > -0.5f).OrderBy(l => l.From.x).Select(l => $"{l.From:0.0}->{l.To:0.0}{(l.BothWays ? "=" : "")}"))}"); NavLinks.Clear();
            var sb = new StringBuilder("[HS] sprint seconds from spawns, best / average (alpha | bravo): ");
            void Time(string n, Vector3 to) { string S(List<MapMarker> from) { var t = from.Select(f => Length(f.transform.position, to) / Sprint).Where(x => x > 0).ToList(); return t.Count == 0 ? "none" : $"{t.Min():0.0}/{t.Average():0.0}"; } sb.Append($"{n} {S(alpha)} | {S(bravo)};  "); }
            Time("A", FlagA); Time("B", FlagB); Time("C", FlagC); Time("bridge", new Vector3(-2.4f, Up, 11.6f)); Time("scaffold", new Vector3(0, Up, -11)); Time("hung deck", new Vector3(0, Down, 3.4f)); Time("enemy base", alpha[4].transform.position); Time("enemy base", bravo[4].transform.position);
            Debug.Log(sb.ToString()); Sight(); MapTraps.Find(Object.FindFirstObjectByType<MapInfo>().playArea, new[] { alpha[0].transform.position }, Fail); foreach (var f in FaceFight.Check()) Fail(f); Debug.Log(bad == 0 ? "[HS] CHECK all good" : $"[HS] CHECK {bad} problems");
        }

        /// <summary>Is there a pixel in this picture that no lamp of the map can make? See BuildHighline.Photograph.</summary>
        public static bool Spoilt(string exr)
        {
            if (!exr.EndsWith(".exr")) return false; var x = new Texture2D(2, 2, TextureFormat.RGBAFloat, false); var bad = !x.LoadImage(File.ReadAllBytes(exr)) || x.GetPixels().Any(c => !(c.maxColorComponent < 500) || c.r > 30 && c.g < c.r * 0.02f); Object.DestroyImmediate(x); return bad;
        }

        /// <summary>Nothing pink: every renderer of the map has a material whose shader works, and the map's own shaders compile the way the finished game asks for them, with and without fog, occlusion and marks (the editor alone never tries most of these).</summary>
        public static void Shaders()
        {
            EditorSceneManager.OpenScene("Assets/Game/Maps/Highline/MP_Highline.unity"); var bad = 0; void Fail(string s) { bad++; Debug.LogError("[HS] CHECK " + s); }
            foreach (var g in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).SelectMany(r => r.sharedMaterials.Select(m => (r, m))).Where(x => !x.m || !x.m.shader || !x.m.shader.isSupported || UnityEditor.ShaderUtil.ShaderHasError(x.m.shader)).GroupBy(x => x.m ? x.m.name + ", " + (x.m.shader ? x.m.shader.name : "no shader") : "no material")) Fail($"pink: {g.Key} on {g.Count()} renderers, one is {g.First().r.name} at {g.First().r.bounds.center:0}");
            string[] scene = { "_MAIN_LIGHT_SHADOWS_CASCADE", "_CLUSTER_LIGHT_LOOP", "_ADDITIONAL_LIGHT_SHADOWS", "_SHADOWS_SOFT", "_REFLECTION_PROBE_BLENDING", "_REFLECTION_PROBE_BOX_PROJECTION", "_REFLECTION_PROBE_ATLAS", "SHADOWS_SHADOWMASK", "PROBE_VOLUMES_L1" }, screen = { "_SCREEN_SPACE_OCCLUSION", "_DBUFFER_MRT3" }; var tried = 0;
            foreach (var n in new[] { "City", "Moving", "Lights", "Cloth" }) foreach (var fog in new[] { new[] { "_FOG_ANALYTIC" }, new[] { "_FOG_VOLUMETRIC", "_VOLUMETRIC_FOG" } }) foreach (var full in new[] { true, false }) foreach (var clear in n == "Cloth" ? new[] { true, false } : new[] { false })
            {
                var keys = scene.Concat(fog).Concat(full ? screen : new string[0]).Concat(clear ? new[] { "_CLEAR" } : new string[0]).ToArray(); var shader = Shader.Find("Hardscope/Highline/" + n); if (!shader) { Fail("no shader " + n); continue; }
                foreach (var stage in new[] { UnityEditor.Rendering.ShaderType.Vertex, UnityEditor.Rendering.ShaderType.Fragment }) { tried++; var got = UnityEditor.ShaderUtil.GetShaderData(shader).GetSubshader(0).GetPass(0).CompileVariant(stage, keys, UnityEditor.Rendering.ShaderCompilerPlatform.Metal, UnityEditor.BuildTarget.StandaloneOSX, true); if (!got.Success) Fail($"{n} {stage} does not compile with {string.Join(" ", fog)}{(full ? " " + string.Join(" ", screen) : "")}{(clear ? " _CLEAR" : "")}: {string.Join("; ", got.Messages.Select(m => m.message).Distinct().Take(2))}"); }
            }
            Debug.Log($"[HS] CHECK shaders: {tried} programs tried, {bad} problems");
        }

        /// <summary>Plan of every level, coloured by how far you can see from there (blue 10 m, green 30, red 55 and more), and what a man-sized target is seen from.</summary>
        static void Sight()
        {
            const int s = 14; var tex = new Texture2D(72 * s, 34 * s * 3, TextureFormat.RGB24, false); var fill = new Color32[tex.width * tex.height]; for (var i = 0; i < fill.Length; i++) fill[i] = new Color32(16, 18, 24, 255); tex.SetPixels32(fill); var stats = new StringBuilder("[HS] longest view, median by level: ");
            foreach (var (y, row) in new[] { (Up, 2), (0f, 1), (Down, 0) })
            {
                var all = new List<float>(); for (var i = 0; i < 144; i++) for (var j = 0; j < 68; j++)
                    {
                        var p = new Vector3(-36 + (i + 0.5f) / 2, y, -17 + (j + 0.5f) / 2); if (!NavMesh.SamplePosition(p, out var h, 0.5f, NavMesh.AllAreas) || Mathf.Abs(h.position.x - p.x) > 0.26f || Mathf.Abs(h.position.z - p.z) > 0.26f || Mathf.Abs(h.position.y - y) > 0.4f) continue;
                        var far = 0f; for (var r = 0; r < 60; r++) { var d = Quaternion.Euler(0, r * 6, 0) * Vector3.forward; far = Mathf.Max(far, Physics.Raycast(h.position + Vector3.up * 1.68f, d, out var hit, 90, Layers.SightMask, QueryTriggerInteraction.Ignore) ? hit.distance : Reach(h.position, d)); } all.Add(far);
                        var c = far < 30 ? Color.Lerp(new Color(0.1f, 0.25f, 0.75f), new Color(0.2f, 0.8f, 0.3f), (far - 8) / 22) : Color.Lerp(new Color(0.2f, 0.8f, 0.3f), new Color(1f, 0.22f, 0.1f), (far - 30) / 25); for (var u = 0; u < s / 2; u++) for (var v = 0; v < s / 2; v++) tex.SetPixel(i * s / 2 + u, row * 34 * s + j * s / 2 + v, c);
                    }
                all.Sort(); if (all.Count > 0) stats.Append($"{y:0} m: {all[all.Count / 2]:0} (max {all[^1]:0}, {all.Count / 4} m2);  ");
            }
            Directory.CreateDirectory(".swarm"); File.WriteAllBytes(".swarm/sight.png", tex.EncodeToPNG()); Object.DestroyImmediate(tex); Debug.Log(stats.ToString());
        }
        /// <summary>A ray that leaves the map only counts as far as the map reaches.</summary>
        static float Reach(Vector3 p, Vector3 d) => Mathf.Min(d.x > 0.001f ? (Outer - p.x) / d.x : d.x < -0.001f ? (-Outer - p.x) / d.x : 90, d.z > 0.001f ? (Half - p.z) / d.z : d.z < -0.001f ? (-Half - p.z) / d.z : 90);

        static bool Sees(MapMarker a, MapMarker b)
        {
            foreach (var h in new[] { 1.0f, 1.65f }) foreach (var dx in new[] { -0.6f, 0f, 0.6f }) if (!Physics.Linecast(a.transform.position + new Vector3(dx, 1.68f, 0), b.transform.position + Vector3.up * h, Layers.SightMask, QueryTriggerInteraction.Ignore)) return true;
            return false;
        }

        /// <summary>name, position, yaw, pitch, vertical fov. Eye height is 1.68 m; places players really stand, plus overviews.</summary>
        public static readonly (string n, Vector3 p, float yaw, float pitch, float fov)[] Views =
        {
            ("01_deck_w", new(-7.4f, 1.68f, 2.4f), 100, 3, 60), ("02_deck_e", new(7.4f, 1.68f, -5.2f), 292, 2, 60), ("03_mast", new(-3.4f, 1.68f, -4.8f), 60, -14, 62), ("04_gangway_e", new(12.4f, 1.68f, 2.2f), 262, 4, 60), ("05_platform_jump", new(-12.4f, 1.68f, -3.7f), 88, 6, 62),
            ("06_bridge_w", new(-14.6f, 5.68f, 11.8f), 92, 3, 55), ("07_bridge_gap", new(3.4f, 5.68f, 11.6f), 270, 14, 62), ("08_upper_e", new(23.6f, 5.68f, 11.2f), 250, 3, 60), ("09_upper_w_edge", new(-13.9f, 5.68f, 3.2f), 118, 12, 62), ("10_scaffold_top", new(-3.8f, 5.68f, -10.4f), 28, 6, 62),
            ("11_walk_w", new(-12.6f, 1.68f, -12.4f), 90, 1, 58), ("12_walk_mid", new(5.6f, 1.68f, -12.2f), 312, -4, 62), ("13_south_aisle_w", new(-26.6f, 1.68f, -14.4f), 86, 0, 58), ("14_south_aisle_e", new(16.4f, 1.68f, -11.4f), 80, 0, 62), ("15_core_front_w", new(-15.2f, 1.68f, 2.8f), 236, -4, 62),
            ("16_core_passage", new(-26.6f, 1.68f, -2.2f), 90, 0, 60), ("17_north_aisle_e", new(26.6f, 1.68f, 12.6f), 262, 0, 60), ("18_north_aisle_w", new(-17f, 1.68f, 14.4f), 220, 0, 62), ("19_hall_w", new(-32.8f, 1.68f, 12.8f), 170, 0, 62), ("20_hall_e", new(32.6f, 1.68f, -12.6f), 340, -2, 62),
            ("21_lower_w", new(-26.8f, -2.32f, -13.4f), 66, 0, 60), ("22_lower_edge_e", new(14.2f, -2.32f, -8.6f), 300, 4, 62), ("23_hung_deck", new(-7f, -2.32f, 1f), 96, 0, 62), ("24_catwalk", new(12.6f, -2.32f, -1.6f), 270, 8, 60), ("25_north_platform", new(-4.2f, 1.68f, 9.4f), 76, -12, 62), ("26_look_down", new(9.4f, 1.68f, 2.9f), 320, 52, 65),
            ("27_cabin_roof", new(24.2f, 4.27f, -11.4f), 292, 3, 60), ("28_look_up", new(-9.6f, 1.68f, 2.2f), 80, -42, 68),
            ("90_overview_sw", new(-44f, 30f, -46f), 42, 30, 50), ("91_overview_ne", new(46f, 24f, 42f), 226, 24, 50), ("92_top", new(0, 92f, 0), 0, 90, 26),
            ("93_scope_roof", new(-4.2f, 1.68f, 13.3f), 329.1f, 31.8f, 12), ("94_scope_windows", new(4.5f, 1.68f, 13.2f), 7.4f, 0, 12), ("95_scope_crossing", new(0.3f, 1.68f, -13.3f), 180, 41.1f, 12), ("96_street_n", new(-1.5f, 1.68f, 13.2f), 2, 22, 62), ("97_city_s", new(-2f, 1.68f, -13.2f), 205, 12, 62), ("98_dusk", new(30.2f, 1.75f, 11.8f), 165, -3, 60) // F28 of the review, the picture the owner loves: every change of light is judged here first
        };

        /// <summary>What the decals cost: the same views with and without them, by turns, so that other work on this Mac hits both alike. -hsCost 01,20 picks the views.</summary>
        public static void DecalCost()
        {
            EditorSceneManager.OpenScene("Assets/Game/Maps/Highline/MP_Highline.unity"); QualitySettings.SetQualityLevel(2, true); var all = Object.FindObjectsByType<DecalProjector>(FindObjectsInactive.Exclude); var cam = new GameObject("CostCamera").AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 3000; cam.cullingMask = ~(1 << 5); cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; var rt = Capture.Target(1728, 1117); cam.targetTexture = rt; var px = new Texture2D(1, 1);
            void Sync() { RenderTexture.active = rt; px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); px.Apply(); RenderTexture.active = null; } double Mid(List<double> l) { l.Sort(); return l[l.Count / 2]; }
            foreach (var (n, p, yaw, pitch, fov) in Views)
            {
                if (!ScenarioRunner.Arg("-hsCost", "01,20").Split(',').Any(n.StartsWith)) continue; cam.transform.SetPositionAndRotation(p, Quaternion.Euler(pitch, yaw, 0)); cam.fieldOfView = fov; var half = new List<double>(); var full = new List<double>(); var bare = new List<double>(); var ms = new double[3];
                for (var r = 0; r < 50; r++) { for (var s = 0; s < 3; s++) { for (var i = 0; i < all.Length; i++) all[i].enabled = s == 2 || s == 1 && i % 2 == 0; for (var i = 0; i < 4; i++) cam.Render(); Sync(); var w = System.Diagnostics.Stopwatch.StartNew(); for (var i = 0; i < 12; i++) cam.Render(); Sync(); ms[s] = w.Elapsed.TotalMilliseconds / 12; } bare.Add(ms[0]); half.Add(ms[1] - ms[0]); full.Add(ms[2] - ms[0]); }
                Debug.Log($"[HS] decals {n}: {bare.Count} rounds, {Mid(bare):0.00} ms without; {all.Length / 2} projectors {Mid(half):+0.00;-0.00} ms, {all.Length} projectors {Mid(full):+0.00;-0.00} ms (middle of the differences, quarter to three quarters {full[full.Count / 4]:+0.00;-0.00} to {full[full.Count * 3 / 4]:+0.00;-0.00})");
            }
            cam.targetTexture = null; rt.Release();
        }

        /// <summary>Tools/u.py method Hardscope.EditorTools.HighlineCheck.Pictures -- -hsOut dir [-hsOnly 01,05] [-hsSize 1600x900] [-hsLook 1 = with the look as it is in LookBuilder now]</summary>
        public static void Pictures() { if (ScenarioRunner.Arg("-hsLook") != null) { LookBuilder.Highline(); UnityEditor.AssetDatabase.SaveAssets(); } EditorSceneManager.OpenScene("Assets/Game/Maps/Highline/MP_Highline.unity"); Shoot(ScenarioRunner.Arg("-hsOut", ".swarm/pics"), ScenarioRunner.Arg("-hsOnly")); if (ScenarioRunner.Arg("-hsCost") != null) DecalCost(); }

        public static void Shoot(string dir, string only = null)
        {
            Directory.CreateDirectory(dir); var size = ScenarioRunner.Arg("-hsSize", "1600x900").Split('x').Select(int.Parse).ToArray(); var go = new GameObject("ShotCamera"); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 3000; cam.cullingMask = ~(1 << 5); var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.None;
            var urp = UniversalRenderPipeline.asset; var scale = urp ? urp.renderScale : 1; if (urp) urp.renderScale = 1; var want = only?.Split(',');
            foreach (var (n, p, yaw, pitch, fov) in Views)
            {
                if (want != null && !want.Any(n.StartsWith)) continue; go.transform.SetPositionAndRotation(p, Quaternion.Euler(pitch, yaw, 0)); cam.fieldOfView = fov; for (var i = 0; i < 6; i++) Capture.Render(cam, 320, 180, false); for (var i = 0; i < 2; i++) Capture.Render(cam, size[0], size[1], false); // puddles mirror the frame before, and only one of the same size
                File.WriteAllBytes(Path.Combine(dir, n + ".png"), Capture.Render(cam, size[0], size[1], false));
            }
            if (urp) urp.renderScale = scale; Object.DestroyImmediate(go); Debug.Log("[HS] pictures in " + dir);
        }
    }
}
