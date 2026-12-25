using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope.EditorTools
{
    /// <summary>Walks the map on paper: every marker reachable, every opening clear, every machine spot empty, every wall-buy on a bare wall.</summary>
    public static class BlackridgeCheck
    {
        static int _bad; static void Bad(string m) { _bad++; Debug.Log("[HS] CHECK " + m); }

        [MenuItem("Hardscope/Maps/Check Blackridge")]
        public static void Run() { EditorSceneManager.OpenScene("Assets/Game/Maps/Blackridge/ZM_Blackridge.unity"); Check(); }
        /// <summary>Build, check and photograph in one Unity start: -hsBake nav -hsOut dir -hsViews "name:x,y,z,yaw,pitch,fov;..." (a name starting with P_ is taken with the power on).</summary>
        public static void BuildAndShoot() { BuildBlackridge.Build(); Run(); LightmapUse(); Shoot(); BlackridgeSight.Run(); }
        /// <summary>Only the pictures and the sight lines, on the scene as it is.</summary>
        public static void Look() { Shoot(); BlackridgeSight.Run(); }
        public static void Shoot()
        {
            if (EditorSceneManager.GetActiveScene().name != "ZM_Blackridge") EditorSceneManager.OpenScene("Assets/Game/Maps/Blackridge/ZM_Blackridge.unity");
            var cam = new GameObject("ShotCamera").AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true; var urp = UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset; var scale = urp.renderScale; urp.renderScale = 1;
            var size = ScenarioRunner.Arg("-hsSize", "1600x900").Split('x').Select(int.Parse).ToArray(); var views = ScenarioRunner.Arg("-hsViews", "").Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries).Select(v => v.Split(':')).OrderBy(v => v[0].StartsWith("P_")).ToArray(); bool? on = null;
            foreach (var v in views)
            {
                var want = v[0].StartsWith("P_"); if (on != want) { Power(want); on = want; } var f = v[1].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); cam.transform.SetPositionAndRotation(new Vector3(f[0], f[1], f[2]), Quaternion.Euler(f.Length > 4 ? f[4] : 0, f[3], 0)); cam.fieldOfView = f.Length > 5 ? f[5] : 58;
                for (var i = 0; i < 8; i++) Capture.Render(cam, 320, 180, false); System.IO.File.WriteAllBytes($"{ScenarioRunner.Arg("-hsOut")}/{v[0]}.png", Capture.Render(cam, size[0], size[1], false));
            }
            urp.renderScale = scale; Object.DestroyImmediate(cam.gameObject); Debug.Log($"[HS] {views.Length} pictures");
        }
        public static void Power(bool on) { var dark = new MaterialPropertyBlock(); dark.SetColor("_EmissionColor", Color.black); foreach (var m in MapMarker.Find(MarkerType.ZmPowerLight)) { foreach (var l in m.GetComponentsInChildren<Light>(true)) l.enabled = on; foreach (var r in m.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(on ? null : dark); } }

        public static void Check()
        {
            _bad = 0; Physics.SyncTransforms(); var all = Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude); var start = all.First(m => m.type == MarkerType.ZmPlayerSpawn).transform.position;
            foreach (var m in all.OrderBy(m => m.name))
            {
                var t = m.transform; var p = t.position; var id = $"{m.type} {m.id} ({m.zone}) at {p}";
                switch (m.type)
                {
                    case MarkerType.ZmBarrier:
                        var size = m.size; Box(t, new Vector3(0, size.y / 2, 0), new Vector3(size.x - 0.06f, size.y - 0.06f, 0.6f), id + " opening"); Reach(start, t.TransformPoint(0, -m.transform.position.y + FloorBelow(p + t.forward * 0.9f), 0.9f), id + " inside", 0.5f); Box(t, new Vector3(0, 0.3f, 0.95f), new Vector3(1f, 1.8f, 1.3f), id + " landing");
                        if (t.childCount == 0) Bad(id + " has no spawn points");
                        foreach (Transform c in t) { var foot = t.TransformPoint(0, 0, -0.85f); foot.y = c.position.y; Reach(c.position, foot, id + " outside from " + c.name, 0.4f); var a = c.position + Vector3.up * 0.9f; var b = foot + Vector3.up * 0.9f; if (Physics.CapsuleCast(a - Vector3.up * 0.3f, a + Vector3.up * 0.7f, 0.3f, (b - a).normalized, out var h, Vector3.Distance(a, b), Layers.MoveMask)) Bad($"{id}: {h.collider.name} in the way from {c.name}"); }
                        break;
                    case MarkerType.ZmPerk: case MarkerType.ZmForge: case MarkerType.ZmBox: case MarkerType.ZmPower:
                        Box(t, new Vector3(0, m.size.y / 2 + 0.03f, 0), new Vector3(m.size.x, m.size.y, m.size.z) - Vector3.one * 0.04f, id); if (m.type != MarkerType.ZmForge && !Physics.Raycast(p + Vector3.up * 0.8f, -t.forward, m.size.z / 2 + 0.25f, 1)) Bad(id + " has no wall behind it"); Reach(start, p + t.forward * (m.size.z / 2 + 0.7f), id, 0.6f); break;
                    case MarkerType.ZmWallBuy:
                        foreach (var x in new[] { -0.62f, 0.62f }) foreach (var y in new[] { -0.28f, 0.28f }) if (!Physics.Raycast(t.TransformPoint(x, y, 0.3f), -t.forward, out var wh, 0.42f, 1) || wh.distance < 0.24f) Bad($"{id} wall is not bare or flat at {x},{y}"); Reach(start, new Vector3(p.x, FloorBelow(p + t.forward * 0.8f), p.z) + t.forward * 0.8f, id, 0.6f); break;
                    case MarkerType.ZmRiser: case MarkerType.ZmHoundSpawn: case MarkerType.ZmPlayerSpawn: case MarkerType.ZmTrap: case MarkerType.ZmDoor: Reach(start, p, id, m.param == "drop" ? 2.6f : 0.6f); break;
                }
            }
            StoriesClear(all);
            var lamps = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude); foreach (var l in lamps) if (l.lightmapBakeType == LightmapBakeType.Mixed && l.bakingOutput.isBaked && (l.bakingOutput.mixedLightingMode != MixedLightingMode.Shadowmask || l.bakingOutput.lightmapBakeType != LightmapBakeType.Mixed || l.bakingOutput.occlusionMaskChannel < 0)) Bad($"mixed lamp at {l.transform.position} found no free channel in the shadow mask: too many overlap, bake one of them");
            Debug.Log($"[HS] CHECK lights: {lamps.Count(l => l.lightmapBakeType == LightmapBakeType.Mixed)} mixed, {lamps.Count(l => l.lightmapBakeType == LightmapBakeType.Realtime)} live, {lamps.Count(l => l.lightmapBakeType == LightmapBakeType.Baked)} baked; {lamps.Count(l => l.lightmapBakeType != LightmapBakeType.Baked && l.shadows != LightShadows.None && !(l.GetComponentInParent<MapMarker>() is { type: MarkerType.ZmPowerLight }))} cast live shadows before the power, {lamps.Count(l => l.lightmapBakeType != LightmapBakeType.Baked && l.shadows != LightShadows.None)} after");
            // Places the undead cannot follow to. A lying player has to be stopped on the way.
            foreach (var x in new[] { -17.7f, -17f, -16.3f }) Sealed(new Vector3(x, 0.05f, -7.8f), new Vector3(x, 0.05f, -10.2f), "the space under the stairs");
            for (var y = 2.1f; y < 6.5f; y += 0.6f) foreach (var x in new[] { -19.4f, -18.1f, -16.4f }) Sealed(new Vector3(x, y, -10.7f), new Vector3(x, y, -12f), "the pit behind the half landing");
            for (var y = 4f; y < 6.6f; y += 0.6f) foreach (var x in new[] { 4.6f, 5.8f }) Sealed(new Vector3(x, y + 0.1f, 1.4f), new Vector3(7.9f, y + 0.1f, 4.2f), "the top of the lamp post");
            foreach (var f in FaceFight.Check()) Bad(f);
            Debug.Log(_bad == 0 ? $"[HS] CHECK ok: {all.Length} markers, {all.Count(m => m.type == MarkerType.ZmBarrier)} barriers, all clear and reachable" : $"[HS] CHECK found {_bad} problems");
        }
        /// <summary>The story layer has no collision, so physics cannot judge it: no vertex may lie in the space of a marker, or hang lower than 2.3 m where somebody can walk.</summary>
        static void StoriesClear(MapMarker[] all)
        {
            var root = GameObject.Find("Stories"); if (!root) { Bad("no story layer"); return; }
            var keep = new System.Collections.Generic.List<(Transform t, Vector3 c, Vector3 half, string what)>(); void Keep(MapMarker m, Vector3 c, Vector3 size) => keep.Add((m.transform, c, size / 2, $"{m.type} {m.id}"));
            foreach (var m in all) { var s = m.size; switch (m.type) { case MarkerType.ZmBarrier: Keep(m, new Vector3(0, s.y / 2, 0), new Vector3(1.78f, s.y + 0.1f, 0.6f)); Keep(m, new Vector3(0, 0.5f, 1), new Vector3(1.4f, 2.6f, 1.4f)); break; case MarkerType.ZmWallBuy: Keep(m, new Vector3(0, 0, 0.17f), new Vector3(1.4f, 0.7f, 0.4f)); break; case MarkerType.ZmPerk: case MarkerType.ZmForge: case MarkerType.ZmBox: case MarkerType.ZmPower: Keep(m, new Vector3(0, s.y / 2, 0), s + Vector3.one * 0.06f); break; case MarkerType.ZmDoor when m.param != "drop": Keep(m, new Vector3(0, s.y / 2, 0), new Vector3(s.x + 0.1f, s.y, 1.2f)); break; case MarkerType.ZmTrap: Keep(m, new Vector3(0, s.y / 2 - 0.1f, 0), s); keep.Add((m.transform.GetChild(0), Vector3.zero, new Vector3(0.3f, 0.4f, 0.4f), "trap switch")); break; } }
            var n = 0; var tris = 0L; var seen = new System.Collections.Generic.HashSet<string>(); void Once(string key, string what) { if (seen.Add(key)) Bad(what); }
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) if (r.lightmapIndex >= 0 && r.lightmapIndex < 60000 || r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) Once(r.name, $"story piece {r.name} takes lightmap or casts shadows");
            foreach (var f in root.GetComponentsInChildren<MeshFilter>()) { if (f.name.Contains("_LOD") && !f.name.EndsWith("_LOD0")) continue; tris += f.sharedMesh.triangles.Length / 3; foreach (var v in f.sharedMesh.vertices)
                {
                    var p = f.transform.TransformPoint(v); n++; foreach (var (t, c, half, what) in keep) { var l = t.InverseTransformPoint(p) - c; if (Mathf.Abs(l.x) < half.x && Mathf.Abs(l.y) < half.y && Mathf.Abs(l.z) < half.z) Once(f.name + what, $"story piece {f.name} reaches into {what} at {p}"); }
                    if (Physics.Raycast(p + Vector3.down * 0.01f, Vector3.down, out var h, 6, 1) && h.distance is > 0.12f and < 2.3f && NavMesh.SamplePosition(h.point, out var near, 0.3f, NavMesh.AllAreas) && new Vector2(near.position.x - h.point.x, near.position.z - h.point.z).magnitude < 0.02f) Once(f.name + "low", $"story piece {f.name} hangs {h.distance:0.0} m above a place to walk at {p}");
                } }
            Debug.Log($"[HS] CHECK stories: {root.GetComponentsInChildren<MeshRenderer>().Length} renderers, {tris} triangles, {n} points against {keep.Count} marker spaces");
        }
        /// <summary>Which meshes eat the lightmaps, in percent of one map, largest first.</summary>
        static void LightmapUse()
        {
            var use = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(r => r.lightmapIndex >= 0 && r.lightmapIndex < 60000).GroupBy(r => (r.transform.parent && r.transform.parent.name == "Mesh" ? r.transform.parent.parent.name : r.name).Split('_', ' ')[0] + (r.name.Contains("_") ? "_" + r.name.Split('_')[1] : "")).Select(g => (g.Key, n: g.Count(), a: g.Sum(r => r.lightmapScaleOffset.x * r.lightmapScaleOffset.y) * 100)).OrderByDescending(x => x.a).ToArray();
            Debug.Log($"[HS] lightmaps {LightmapSettings.lightmaps.Length}, used {use.Sum(x => x.a):0}% of one: " + string.Join(", ", use.Take(40).Select(x => $"{x.Key} x{x.n} {x.a:0.0}")));
        }

        static void Sealed(Vector3 from, Vector3 to, string what) { if (!Physics.CapsuleCast(from + Vector3.up * 0.22f, from + Vector3.up * 0.44f, 0.2f, (to - from).normalized, Vector3.Distance(from, to), Layers.MoveMask, QueryTriggerInteraction.Ignore)) Bad($"{what} is open from {from}"); }
        static float FloorBelow(Vector3 p) => Physics.Raycast(p + Vector3.up * 0.4f, Vector3.down, out var h, 5, 1) ? h.point.y : p.y;
        static void Box(Transform t, Vector3 c, Vector3 size, string what) { var hits = Physics.OverlapBox(t.TransformPoint(c), size / 2, t.rotation, Layers.MoveMask, QueryTriggerInteraction.Ignore).Where(h => !h.transform.IsChildOf(t)).ToArray(); if (hits.Length > 0) Bad($"{what} blocked by {string.Join(", ", hits.Take(4).Select(h => h.name))}"); }
        static void Reach(Vector3 a, Vector3 b, string what, float tol)
        {
            if (!NavMesh.SamplePosition(b, out var hb, tol, NavMesh.AllAreas)) { Bad($"{what}: no navigation at {b}"); return; } if (!NavMesh.SamplePosition(a, out var ha, 1, NavMesh.AllAreas)) { Bad($"{what}: no navigation at its start {a}"); return; }
            var path = new NavMeshPath(); if (!NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) Bad($"{what}: no complete path ({path.status})");
        }
    }
}
