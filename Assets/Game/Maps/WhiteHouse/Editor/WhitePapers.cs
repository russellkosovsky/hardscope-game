using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope.EditorTools
{
    /// <summary>Can one read it? Takes each sheet where it hangs in the saved scene, or hangs it at its place in BuildWhiteHouse.Readings (nothing is saved), checks wall, distance to the secret and free sight, and photographs each from 1.5 m, without power (R_), from the side (S_), with power (P_); then the ruin decals on plaster, silk, marble and snow in the map's own light.
    ///   u.py method Hardscope.EditorTools.WhitePapers.Look -- -hsOut dir [-hsOnly regex] [-hsPart read,marks]</summary>
    public static class WhitePapers
    {
        const string Scene = "Assets/Game/Maps/WhiteHouse/ZM_WhiteHouse.unity", Mats = "Assets/Game/Maps/WhiteHouse/Materials/M_";
        public static void Look()
        {
            EditorSceneManager.OpenScene(Scene); var dir = ScenarioRunner.Arg("-hsOut", ".swarm/papers"); Directory.CreateDirectory(dir); var only = new System.Text.RegularExpressions.Regex(ScenarioRunner.Arg("-hsOnly", ".")); var part = ScenarioRunner.Arg("-hsPart", "read,marks"); Physics.SyncTransforms();
            var cam = new GameObject("ShotCamera").AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 900; CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true; var urp = UniversalRenderPipeline.asset; var scale = urp.renderScale; urp.renderScale = 1;
            void Shot(string n, Vector3 from, Vector3 at, float fov = 58) { cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from)); cam.fieldOfView = fov; for (var i = 0; i < 6; i++) Capture.Render(cam, 320, 180, false); File.WriteAllBytes($"{dir}/{n}.png", Capture.Render(cam, 1280, 720, false)); }
            float Floor(Vector3 p) => Physics.Raycast(p, Vector3.down, out var h, 4, 1) ? h.point.y : p.y - 1.55f;
            if (part.Contains("read"))
            {
                var quest = Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude).Where(m => m.type == MarkerType.ZmQuest).ToArray(); var there = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Where(t => t.name.StartsWith("P_Paper") || t.name.StartsWith("Writing_")).ToLookup(t => t.name); WhiteHouseCheck.Power(false); var todo = BuildWhiteHouse.Readings.Where(r => only.IsMatch(r.Name)).ToArray();
                var spots = new List<(string n, Vector3 from, Vector3 at)>();
                foreach (var r in todo)
                {
                    var bad = new List<string>(); var hung = there["P_Paper" + r.Name].Concat(there["Writing_" + r.Name]).ToArray(); if (hung.Length > 1) bad.Add($"hangs {hung.Length} times"); if (hung.Length > 0) { var h0 = hung[0]; var to = r.Wide > 0 ? -h0.forward : h0.forward; if (r.Lie <= 0) { r.At = h0.position; r.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; } else r.At = h0.position; } else if (!BuildWhiteHouse.Put(r)) bad.Add("not made yet"); else bad.Add("not in the scene yet, shown at its place in the list"); var f = Quaternion.Euler(0, r.Yaw, 0) * Vector3.forward; var near = quest.OrderBy(q => Vector3.Distance(q.transform.position + Vector3.up * Mathf.Min(1.2f, q.size.y / 2), r.At)).First(); var d = Vector3.Distance(near.transform.position + Vector3.up * Mathf.Min(1.2f, near.size.y / 2), r.At); if (d < 0.9f) bad.Add($"{d:0.00} m to {near.id}");
                    if (r.Lie <= 0) { foreach (var x in new[] { -0.15f, 0.15f }) { var o = r.At + Quaternion.Euler(0, r.Yaw, 0) * Vector3.right * x; if (!Physics.Raycast(o + f * 0.6f, -f, out var h, 0.9f, 1)) bad.Add("no wall behind it"); else if (Mathf.Abs(h.distance - 0.6f) > 0.03f) bad.Add($"wall is {(h.distance - 0.6f) * 100:0} cm behind it: {h.collider.name}"); } }
                    var stand = r.At + f * (r.Lie > 0 ? 1.1f : 1.5f); var y = Floor(stand + Vector3.up * 0.3f) + 1.66f; stand.y = y; if (Physics.Linecast(stand, r.At + f * 0.08f + Vector3.up * (r.Lie > 0 ? 0.15f : 0), out var b, 1)) bad.Add("hidden by " + b.collider.name); if (Physics.CheckSphere(new Vector3(stand.x, y - 0.8f, stand.z), 0.3f, 1)) bad.Add("no room to stand in front of it");
                    Shot("R_" + r.Zone + "_" + r.Name, stand, r.At, 50); var side = r.At + Quaternion.Euler(0, 32, 0) * f * 3.4f; side.y = y; if (r.Lie <= 0) Shot("S_" + r.Zone + "_" + r.Name, side, r.At); spots.Add(("P_" + r.Zone + "_" + r.Name, stand, r.At)); Debug.Log($"[HS] READ {r.Zone} {r.Name}: {(bad.Count == 0 ? "ok" : string.Join("; ", bad))}");
                }
                WhiteHouseCheck.Power(true); foreach (var (n, from, at) in spots) Shot(n, from, at, 50);
            }
            if (part.Contains("marks"))
            {
                Material M(string n) => UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat"); Material a = M("RuinDecals"), w = M("Scrawls"); WhiteHouseCheck.Power(false);
                void Wall(int[] cells, Material m, Vector3 at, float yaw, float size) { var r = Quaternion.Euler(0, yaw, 0); for (var i = 0; i < cells.Length; i++) BuildWhiteHouse.Mark(m, 4, cells[i], at + r * Vector3.right * -(i - (cells.Length - 1) / 2f) * size * 1.02f, r * Vector3.back, 0, size, size); }
                void Down(int[] cells, Vector3 at, float size, float step) { for (var i = 0; i < cells.Length; i++) { var p = at + new Vector3((i - (cells.Length - 1) / 2f) * step, 0, 0); if (Physics.Raycast(p + Vector3.up, Vector3.down, out var h, 3, 1)) p = h.point; BuildWhiteHouse.Mark(a, 4, cells[i], p, Vector3.down, i * 40, size, size, 1, 0.3f); } }
                // plaster: Cross Hall, both sides; silk: Blue, Red, Green Room; marble floor; parquet; snow; brick and concrete below
                Wall(new[] { 4, 5, 11, 9 }, a, new Vector3(-10.4f, 1.5f, 2.35f), 180, 1.1f); Shot("M_plaster", new Vector3(-10.4f, 1.6f, -0.9f), new Vector3(-10.4f, 1.4f, 2.35f)); Wall(new[] { 6, 8, 12 }, a, new Vector3(-10.0f, 1.7f, -1.65f), 180, 1.4f); Shot("M_silkred", new Vector3(-9.8f, 1.6f, -4.7f), new Vector3(-10f, 1.6f, -1.65f)); Wall(new[] { 10, 11, 4 }, a, new Vector3(10f, 1.7f, -1.65f), 180, 1.3f); Shot("M_silkgreen", new Vector3(10f, 1.6f, -4.9f), new Vector3(10f, 1.6f, -1.65f));
                Down(new[] { 0, 2, 15, 14, 7 }, new Vector3(0, 0, 0.6f), 1.6f, 1.8f); Shot("M_marble", new Vector3(0, 1.7f, 4.2f), new Vector3(0, 0, 0.4f), 70); Down(new[] { 1, 3, 7, 13 }, new Vector3(18, 0, 4), 1.6f, 1.8f); Shot("M_parquet", new Vector3(18, 1.7f, 8), new Vector3(18, 0, 4), 65); Down(new[] { 0, 2, 15, 14, 6 }, new Vector3(-6, Lawn, -24), 1.6f, 1.8f); Shot("M_snow", new Vector3(-6, Lawn + 1.7f, -20.4f), new Vector3(-6, Lawn, -24), 70);
                Wall(new[] { 0, 6, 12 }, w, new Vector3(4.6f, 1.7f, 10.8f), 180, 1.3f); Shot("W_hall", new Vector3(3.6f, 1.6f, 7.4f), new Vector3(4.2f, 1.6f, 10.8f)); Wall(new[] { 2, 8, 14 }, w, new Vector3(-21.0f, 1.7f, 0.85f), 180, 1.5f); Shot("W_dining", new Vector3(-20.6f, 1.6f, -3), new Vector3(-21, 1.6f, 0.85f)); Wall(new[] { 7, 9, 3 }, w, new Vector3(20, Below + 1.6f, -5.5f), 0, 1.5f); Shot("W_tunnel", new Vector3(20, Below + 1.6f, -2.6f), new Vector3(20, Below + 1.6f, -5.5f), 75); Wall(new[] { 13, 1, 10 }, w, new Vector3(0, Below + 1.6f, 6.5f), 180, 1.5f); Shot("W_brick", new Vector3(0, Below + 1.6f, 3.9f), new Vector3(0, Below + 1.6f, 6.65f), 78); Wall(new[] { 4, 5, 15, 11 }, w, new Vector3(-45, Lawn + 1.7f, -3.8f), 0, 1.4f); Shot("W_corridor", new Vector3(-46f, Lawn + 1.6f, -0.6f), new Vector3(-45.6f, Lawn + 1.6f, -3.8f), 75);
            }
            urp.renderScale = scale; Object.DestroyImmediate(cam.gameObject);
        }
        const float Lawn = -1.2f, Below = -5.6f;
    }
}
