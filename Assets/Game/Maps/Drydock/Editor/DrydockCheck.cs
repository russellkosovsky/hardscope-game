using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using static Hardscope.EditorTools.DrydockLayout;

namespace Hardscope.EditorTools
{
    /// <summary>Does the open map play? Markers on the navmesh, routes and their times, no spawn in sight of an enemy spawn. Run by every build, or alone with DrydockCheck.Only; DrydockCheck.Pictures renders the standard views.</summary>
    public static class DrydockCheck
    {
        const float Sprint = 7.4f;

        public static void Only() { EditorSceneManager.OpenScene("Assets/Game/Maps/Drydock/MP_Drydock.unity"); Physics.SyncTransforms(); Run(); }

        public static void Run()
        {
            var bad = 0; void Fail(string s) { bad++; if (bad < 60) Debug.LogError("[HS] CHECK " + s); }
            var alpha = MapMarker.Find(MarkerType.SpawnAlpha); var bravo = MapMarker.Find(MarkerType.SpawnBravo); var any = MapMarker.Find(MarkerType.SpawnAny); var flags = MapMarker.Find(MarkerType.Flag); var snipe = MapMarker.Find(MarkerType.Snipe); var cover = MapMarker.Find(MarkerType.Cover); var lanes = MapMarker.Find(MarkerType.Lane);
            Debug.Log($"[HS] markers: {alpha.Count} alpha, {bravo.Count} bravo, {any.Count} any, {flags.Count} flags, {snipe.Count} snipe, {cover.Count} cover, {lanes.Count} lane, {MapMarker.Find(MarkerType.HeliPath).Count} heli, {MapMarker.Find(MarkerType.IntroCamera).Count} intro");

            Vector3 On(MapMarker m) { if (NavMesh.SamplePosition(m.transform.position, out var h, 0.7f, NavMesh.AllAreas)) return h.position; Fail($"{m.name} at {m.transform.position:0.0} is off the navmesh"); return m.transform.position; }
            foreach (var m in alpha.Concat(bravo).Concat(any)) if (Physics.CheckCapsule(m.transform.position + Vector3.up * 0.45f, m.transform.position + Vector3.up * 1.5f, 0.34f, Layers.MoveMask)) Fail($"{m.name} at {m.transform.position:0.0} is inside something");
            foreach (var a in alpha) foreach (var b in bravo) if (Sees(a, b)) Fail($"spawn {a.transform.position:0.0} sees enemy spawn {b.transform.position:0.0}");

            var path = new NavMeshPath(); float Length(Vector3 a, Vector3 b) { if (!NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return -1; var l = 0f; for (var i = 1; i < path.corners.Length; i++) l += Vector3.Distance(path.corners[i - 1], path.corners[i]); return l; }
            var home = On(alpha[0]); foreach (var m in alpha.Concat(bravo).Concat(any).Concat(flags).Concat(snipe).Concat(cover).Concat(lanes)) if (Length(home, On(m)) < 0) Fail($"no route to {m.name} at {m.transform.position:0.0}");
            var sb = new StringBuilder("[HS] sprint seconds from spawns, best / average (alpha | bravo): ");
            void Time(string n, Vector3 to) { string S(List<MapMarker> from) { var t = from.Select(f => Length(f.transform.position, to) / Sprint).Where(x => x > 0).ToList(); return t.Count == 0 ? "none" : $"{t.Min():0.0}/{t.Average():0.0}"; } sb.Append($"{n} {S(alpha)} | {S(bravo)};  "); }
            Time("A", FlagA); Time("B", FlagB); Time("C", FlagC); Time("quay west nest", new Vector3(-32, 0, -23.8f)); Time("quay east nest", new Vector3(32, 0, -23.8f)); Time("crane", new Vector3(0, WalkY, RailS - 1.3f)); Time("office", new Vector3(0, MezzY, 13.8f)); Time("enemy base", alpha[4].transform.position); Time("enemy base", bravo[4].transform.position);
            Debug.Log(sb.ToString()); foreach (var f in FaceFight.Check()) Fail(f); Debug.Log(bad == 0 ? "[HS] CHECK all good" : $"[HS] CHECK {bad} problems");
        }

        static bool Sees(MapMarker a, MapMarker b)
        {
            foreach (var h in new[] { 1.0f, 1.65f }) foreach (var dx in new[] { -0.6f, 0f, 0.6f }) if (!Physics.Linecast(a.transform.position + new Vector3(dx, 1.68f, 0), b.transform.position + Vector3.up * h, Layers.SightMask, QueryTriggerInteraction.Ignore)) return true;
            return false;
        }

        /// <summary>name, position, yaw, pitch, vertical fov. Eye height is 1.68 m; places players really stand, plus overviews.</summary>
        public static readonly (string n, Vector3 p, float yaw, float pitch, float fov)[] Views =
        {
            ("01_quay_west", new(-32f, 1.68f, -23.4f), 88, 1, 50), ("02_quay_east", new(32f, 1.68f, -23.0f), 272, 1, 50), ("03_quay_mid_w", new(-14f, 1.68f, -22.4f), 72, 0, 55), ("04_quay_to_plaza", new(1f, 1.68f, -23.5f), 0, -6, 60),
            ("05_plaza_s", new(-0.6f, 1.68f, -11.9f), 8, -8, 62), ("06_plaza_w", new(-8.2f, 1.68f, -9.4f), 60, -8, 62), ("07_plaza_n", new(1.5f, 1.68f, 7.6f), 190, -6, 62), ("08_lane_s_w", new(-23.6f, 1.68f, -11.6f), 82, 0, 60), ("09_lane_n_e", new(23.4f, 1.68f, -0.9f), 268, 0, 60),
            ("10_dockroad_w", new(-24.8f, 1.68f, 7.6f), 95, 0, 58), ("11_dockroad_e", new(24.8f, 1.68f, 7.6f), 265, 0, 58), ("12_yard_a", new(-35.8f, 1.68f, 20f), 145, 0, 60), ("13_yard_a_flag", new(-36f, 1.68f, -13.6f), 25, 0, 60), ("14_yard_c", new(35.8f, 1.68f, 20f), 215, 0, 60),
            ("15_shed_w", new(-18.6f, 1.68f, 11.6f), 68, -3, 62), ("16_shed_aisle", new(-15.5f, 1.68f, 19.9f), 90, -1, 60), ("17_shed_n", new(16f, 1.68f, 23.8f), 250, -4, 62), ("18_office", new(-5f, 5.1f, 12.2f), 120, 4, 62), ("19_office_window", new(1.2f, 5.0f, 10.2f), 184, 4, 60), ("20_balcony", new(-6.9f, 5.08f, 13.8f), 68, 8, 62),
            ("21_crane_w", new(-3.5f, 9.68f, -8f), 262, 14, 62), ("22_crane_e", new(3.5f, 9.68f, 1f), 118, 14, 62), ("23_crane_s", new(-3.2f, 9.68f, -18f), 250, 12, 62), ("24_row2_top", new(-18.4f, 4.27f, -3.4f), 100, 4, 60), ("25_tunnel", new(-20.6f, 1.85f, -3.5f), 90, 0, 60), ("26_chute", new(14.4f, 1.68f, -11.6f), 60, -4, 62),
            ("35_sun", new(-20f, 1.68f, -22f), 235, -10, 60), ("36_ship", new(8f, 1.68f, -20f), 125, -6, 60), ("37_shed_mid", new(0f, 1.68f, 13.6f), 300, -4, 62), ("38_top_view", new(0f, 9.68f, 6.8f), 180, 14, 62),
            ("51_close_door", new(-16.7f, 1.68f, 2.9f), 243, 4, 60), ("52_close_wall", new(-10.9f, 1.68f, 7.0f), 332, 0, 60), ("53_crane_stair", new(-16.2f, 1.68f, -17.5f), 93, -20, 62), ("54_bollard", new(-12.6f, 1.3f, -23.2f), 215, 16, 55), ("55_trailer", new(-29.4f, 1.3f, 9.6f), 50, -4, 58), ("56_rack", new(-7.2f, 1.68f, 19.9f), 215, -2, 60), ("57_nest_east", new(35.8f, 1.68f, -17.4f), 220, 6, 62), ("58_under_mezz", new(4.6f, 1.68f, 12.6f), 262, -4, 62),
            ("61_water_quay", new(0.6f, 1.68f, -23.6f), 75, 14, 60), ("62_water_quay_low", new(0.6f, 0.40f, -23.6f), 75, 2, 60), ("63_water_yard", new(32.8f, 1.68f, 7.8f), 190, 12, 60), ("64_water_plaza", new(-0.6f, 1.68f, -5.6f), 14, 12, 60), ("65_wheels", new(-21.0f, 1.35f, 10.9f), 292, 16, 60), ("66_wheels_near", new(-22.0f, 0.95f, 11.3f), 300, 14, 60),
            ("71_west_quay", new(32, 1.68f, -23), 268, -3, 55), ("72_city", new(-3.2f, 9.68f, -18), 243, 0, 55), ("73_silos_n", new(-3.5f, 9.68f, 2), 352, -7, 55), ("74_yard_e", new(31, 1.68f, -3), 352, -8, 55), ("75_quay_east", new(-32, 1.68f, -23.4f), 98, -2, 50), ("76_south", new(-20, 1.68f, -24.6f), 190, -3, 60), ("77_roof_east", new(-18, 9.6f, 13), 72, -4, 55), ("78_bridge", new(-10, 1.68f, -24.8f), 142, -3, 60), ("79_yard_w", new(-35, 1.68f, -13.6f), 20, -8, 60), ("80_door", new(-17.15f, 1.55f, 2.27f), 254, 5, 40), // 71 to 79 the horizon on every side, 80 a door at arm's length
            ("90_overview_sw", new(-46f, 30f, -58f), 38, 30, 50), ("91_overview_ne", new(48f, 34f, 48f), 222, 34, 50), ("92_top", new(0, 92f, -1f), 0, 90, 34)
        };

        /// <summary>Preview.png, 1280 x 720, from the first intro camera.</summary>
        public static void Preview()
        {
            var at = MapMarker.Find(MarkerType.IntroCamera)[0].transform; var g = new GameObject("PreviewCamera"); var c = g.AddComponent<Camera>(); c.transform.SetPositionAndRotation(at.position, at.rotation); c.fieldOfView = 50; c.nearClipPlane = 0.05f; c.farClipPlane = 1500; c.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            for (var i = 0; i < 8; i++) Capture.Render(c, 320, 180, false); File.WriteAllBytes(DrydockAssets.Dir + "/Preview.png", Capture.Render(c, 1280, 720, false)); Object.DestroyImmediate(g); UnityEditor.AssetDatabase.ImportAsset(DrydockAssets.Dir + "/Preview.png");
        }

        /// <summary>Tools/u.py method Hardscope.EditorTools.DrydockCheck.Pictures -- -hsOut dir [-hsOnly 01,05] [-hsSize 1600x900]</summary>
        public static void Pictures() { EditorSceneManager.OpenScene("Assets/Game/Maps/Drydock/MP_Drydock.unity"); Shoot(ScenarioRunner.Arg("-hsOut", ".swarm/pics"), ScenarioRunner.Arg("-hsOnly")); }

        public static void Shoot(string dir, string only = null)
        {
            Directory.CreateDirectory(dir); var size = ScenarioRunner.Arg("-hsSize", "1600x900").Split('x').Select(int.Parse).ToArray(); var go = new GameObject("ShotCamera"); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500; cam.cullingMask = ~(1 << 5); var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.None;
            var urp = UniversalRenderPipeline.asset; var scale = urp ? urp.renderScale : 1; if (urp) urp.renderScale = 1; var want = only?.Split(',');
            foreach (var (n, p, yaw, pitch, fov) in Views)
            {
                if (want != null && !want.Any(n.StartsWith)) continue; go.transform.SetPositionAndRotation(p, Quaternion.Euler(pitch, yaw, 0)); cam.fieldOfView = fov; for (var i = 0; i < 6; i++) Capture.Render(cam, 320, 180, false);
                File.WriteAllBytes(Path.Combine(dir, n + ".png"), Capture.Render(cam, size[0], size[1], false));
            }
            foreach (var m in MapMarker.Find(MarkerType.IntroCamera)) { if (want != null && !want.Any(("4" + m.id).StartsWith)) continue; go.transform.SetPositionAndRotation(m.transform.position, m.transform.rotation); cam.fieldOfView = 50; for (var i = 0; i < 6; i++) Capture.Render(cam, 320, 180, false); File.WriteAllBytes(Path.Combine(dir, $"4{m.id}_intro.png"), Capture.Render(cam, size[0], size[1], false)); }
            if (urp) urp.renderScale = scale; Object.DestroyImmediate(go); Debug.Log("[HS] pictures in " + dir);
        }
    }
}
