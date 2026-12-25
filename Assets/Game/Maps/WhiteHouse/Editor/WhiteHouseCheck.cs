using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Walks the White House on paper: every marker on the navigation and free, every zone reached when its doors are open and not before, no way under 1.5 m, headroom; draws the plan of each storey; takes pictures.
    ///   u.py method Hardscope.EditorTools.WhiteHouseCheck.BuildAndLook -- -hsBake nav|draft|final|none -hsOut dir -hsViews "name:x,y,z,yaw,pitch,fov;..."   (P_ in front: power on; T_: 1814; D_: the morning after)
    ///   u.py method Hardscope.EditorTools.WhiteHouseCheck.Look ...   the scene as it is, without building
    /// </summary>
    public static class WhiteHouseCheck
    {
        const string Scene = "Assets/Game/Maps/WhiteHouse/ZM_WhiteHouse.unity"; static int _bad; static void Bad(string m) { _bad++; Debug.Log("[HS] CHECK " + m); }

        /// <summary>Once a copy of the project had lost the link between Core's scripts and their files: markers were saved without a script. Importing them again helps.</summary>
        public static void Repair() { AssetDatabase.ImportAsset("Assets/Game/Core", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive); AssetDatabase.Refresh(); var g = new GameObject(); Debug.Log("[HS] MapMarker is linked to its file: " + AssetDatabase.Contains(MonoScript.FromMonoBehaviour(g.AddComponent<MapMarker>()))); }
        public static void BuildAndLook() { JustBuild(); Look(); }
        /// <summary>Without pictures and check. A bake and 134 pictures in one editor come to 18 GB, the memory guard allows 16: take Look in a second start.</summary>
        public static void JustBuild() { if (ScenarioRunner.Arg("-hsLookToo", "0") == "1") LookBuilder.WhiteHouse(); if (ScenarioRunner.Arg("-hsDreadToo", "0") == "1") DreadBuilder.Build(); WhiteHouseProps.New(); BuildWhiteHouse.Build(); }
        public static void Look() { EditorSceneManager.OpenScene(Scene); Shoot(); if (ScenarioRunner.Arg("-hsPlan", "1") == "1") Plan(); Check(); Traps(); }
        /// <summary>Places one gets into and not out of, with every door open. Last, because it takes the doors away.</summary>
        static void Traps()
        {
            foreach (var m in Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude)) if (m.type is MarkerType.ZmDoor or MarkerType.ZmQuest) foreach (Transform c in m.transform) c.gameObject.SetActive(false); Physics.SyncTransforms(); var n = 0; MapTraps.Find(Object.FindFirstObjectByType<MapInfo>().playArea, MapMarker.Find(MarkerType.ZmPlayerSpawn).Select(m => m.transform.position).ToArray(), s => { n++; Debug.Log("[HS] CHECK " + s); }); Debug.Log(n == 0 ? "[HS] CHECK no traps" : $"[HS] CHECK {n} traps");
        }
        [MenuItem("Hardscope/Maps/Check White House")] public static void Run() { EditorSceneManager.OpenScene(Scene); Check(); }

        // ---------------------------------------------------------------- pictures
        public static void Shoot(string dir = null)
        {
            dir ??= ScenarioRunner.Arg("-hsOut");
            var views = ScenarioRunner.Arg("-hsViews", "").Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries).Select(v => v.Split(':')).OrderBy(v => v[0].StartsWith("T_") ? 2 : v[0].StartsWith("D_") ? 3 : v[0].StartsWith("P_") ? 1 : 0).ToArray(); var night = ZmEra.Era.Now; if (views.Length == 0) return;
            var cam = new GameObject("ShotCamera").AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true; var urp = UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset; var scale = urp.renderScale; urp.renderScale = 1;
            var size = ScenarioRunner.Arg("-hsSize", "1600x900").Split('x').Select(int.Parse).ToArray(); bool? on = null; foreach (var p in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude)) p.Simulate(4, false, true); Directory.CreateDirectory(dir);
            foreach (var v in views)
            {
                var era = v[0].StartsWith("T_") ? ZmEra.Era.Then : v[0].StartsWith("D_") ? ZmEra.Era.Dawn : ZmEra.Era.Now; if (era != night) { BuildWhiteHouse.Preview(era); night = era; } var want = !char.IsLower(v[0][0]); if (on != want) { Power(want); on = want; } var f = v[1].Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); cam.transform.SetPositionAndRotation(new Vector3(f[0], f[1], f[2]), Quaternion.Euler(f.Length > 4 ? f[4] : 0, f[3], 0)); cam.fieldOfView = f.Length > 5 ? f[5] : 58;
                for (var i = 0; i < 8; i++) Capture.Render(cam, 320, 180, false); File.WriteAllBytes($"{dir}/{v[0]}.png", Capture.Render(cam, size[0], size[1], false));
            }
            urp.renderScale = scale; Object.DestroyImmediate(cam.gameObject); Power(true); if (night != ZmEra.Era.Now) BuildWhiteHouse.Preview(ZmEra.Era.Now); Debug.Log($"[HS] {views.Length} pictures");
        }
        public static void Power(bool on) { var dark = new MaterialPropertyBlock(); dark.SetColor("_EmissionColor", Color.black); foreach (var m in MapMarker.Find(MarkerType.ZmPowerLight)) { foreach (var l in m.GetComponentsInChildren<Light>(true)) l.enabled = on; foreach (var r in m.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(on ? null : dark); } }

        /// <summary>Each storey cut open 1.9 m above its floor and seen from above, 16 pixels a metre, and plan.json with all markers. Tools/maps/whitehouse/plan.py draws them on it.</summary>
        static void Plan()
        {
            var dir = ScenarioRunner.Arg("-hsOut"); Directory.CreateDirectory(dir); var cam = new GameObject("PlanCamera").AddComponent<Camera>(); cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.1f, 0.1f, 0.12f); UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = false;
            const float x0 = -72, x1 = 68, z0 = -60, z1 = 22, px = 16; cam.orthographicSize = (z1 - z0) / 2; cam.aspect = (x1 - x0) / (z1 - z0);
            foreach (var (n, y, deep) in new[] { ("ground", 0f, 3.6f), ("upper", 5.4f, 2.2f), ("deep", -5.6f, 2.2f) }) { cam.transform.SetPositionAndRotation(new Vector3((x0 + x1) / 2, y + 1.9f, (z0 + z1) / 2), Quaternion.Euler(90, 0, 0)); cam.nearClipPlane = 0.01f; cam.farClipPlane = deep; File.WriteAllBytes($"{dir}/plan_{n}.png", Capture.Render(cam, (int)((x1 - x0) * px), (int)((z1 - z0) * px), false)); }
            Object.DestroyImmediate(cam.gameObject); var s = new StringBuilder("["); string F(float f) => f.ToString("0.###", CultureInfo.InvariantCulture);
            foreach (var m in Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude).OrderBy(m => m.name)) { var p = m.transform.position; var from = m.type == MarkerType.ZmBarrier ? string.Join(",", m.transform.Cast<Transform>().Select(t => $"[{F(t.position.x)},{F(t.position.z)}]")) : ""; s.Append($"{{\"type\":\"{m.type}\",\"id\":\"{m.id}\",\"zone\":\"{m.zone}\",\"param\":\"{m.param}\",\"cost\":{m.cost},\"x\":{F(p.x)},\"y\":{F(p.y)},\"z\":{F(p.z)},\"yaw\":{F(m.transform.eulerAngles.y)},\"w\":{F(m.size.x)},\"d\":{F(m.size.z)},\"r\":{F(m.radius)},\"from\":[{from}]}},\n"); }
            File.WriteAllText(dir + "/plan.json", s.ToString().TrimEnd(',', '\n') + "]");
        }

        // ---------------------------------------------------------------- the check
        static bool IsGate(MapMarker m) => m.GetComponent<NavMeshModifier>(); // doors that shut, the secret's own among them
        public static void Check()
        {
            _bad = 0; Physics.SyncTransforms();  var all = Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude); var start = all.First(m => m.type == MarkerType.ZmPlayerSpawn).transform.position;
            foreach (var m in all.OrderBy(m => m.name))
            {
                var t = m.transform; var p = t.position; var id = $"{m.type} {m.id} ({m.zone}) at {p}"; if (string.IsNullOrEmpty(m.zone) && m.type is not (MarkerType.IntroCamera or MarkerType.ZmPowerLight)) Bad(id + " has no zone");
                switch (m.type)
                {
                    case MarkerType.ZmBarrier:
                        var size = m.size; Box(t, new Vector3(0, size.y / 2, 0), new Vector3(size.x - 0.06f, size.y - 0.06f, 0.6f), id + " opening"); Reach(start, t.TransformPoint(0, -p.y + FloorBelow(p + t.forward * 0.9f), 0.9f), id + " inside", 0.5f); Box(t, new Vector3(0, 0.3f, 0.95f), new Vector3(1f, 1.8f, 1.3f), id + " landing"); if (t.childCount == 0) Bad(id + " has no spawn points");
                        foreach (Transform c in t) { var foot = t.TransformPoint(0, 0, -0.85f); foot.y = c.position.y; Reach(c.position, foot, id + " outside from " + c.name, 0.4f); var a = c.position + Vector3.up * 0.9f; var b = foot + Vector3.up * 0.9f; if (Physics.CapsuleCast(a - Vector3.up * 0.3f, a + Vector3.up * 0.7f, 0.3f, (b - a).normalized, out var h, Vector3.Distance(a, b), Layers.MoveMask)) Bad($"{id}: {h.collider.name} in the way from {c.name}"); if (Way(start, c.position)) Bad($"{id}: {c.name} can be reached on foot from inside"); }
                        break;
                    case MarkerType.ZmPerk: case MarkerType.ZmForge: case MarkerType.ZmBox: case MarkerType.ZmPower:
                        Box(t, new Vector3(0, m.size.y / 2 + 0.03f, 0), m.size - Vector3.one * 0.04f, id); if (m.type != MarkerType.ZmForge && m.zone != "lawn" && !Physics.Raycast(p + Vector3.up * 0.8f, -t.forward, m.size.z / 2 + 0.25f, 1)) Bad(id + " has no wall behind it"); Reach(start, p + t.forward * (m.size.z / 2 + 0.7f), id, 0.6f); break;
                    case MarkerType.ZmWallBuy:
                        foreach (var x in new[] { -0.62f, 0.62f }) foreach (var y in new[] { -0.28f, 0.28f }) if (!Physics.Raycast(t.TransformPoint(x, y, 0.3f), -t.forward, out var wh, 0.42f, 1) || wh.distance < 0.24f) Bad($"{id} wall is not bare or flat at {x},{y}"); Reach(start, new Vector3(p.x, FloorBelow(p + t.forward * 0.8f), p.z) + t.forward * 0.8f, id, 0.6f); break;
                    case MarkerType.ZmDoor: Reach(start, p, id, m.param == "drop" ? 2.6f : 0.6f); if (m.param != "drop") Width(m, id); break;
                    case MarkerType.ZmQuest: if (m.id == "fountain") break; if (m.id == "bowl") Box(t, new Vector3(0, 0.09f, 0.15f), new Vector3(0.28f, 0.11f, 0.28f), id + ", the bowl itself"); /* it once stood inside the stove, and a way to it is no proof that one sees it */ if (IsGate(m)) { Reach(start, p, id, 0.6f); Width(m, id); } else Reach(start, new Vector3(p.x, FloorBelow(p + t.forward * 0.9f), p.z) + t.forward * 0.9f, id, 0.7f); break;
                    case MarkerType.ZmRiser: case MarkerType.ZmHoundSpawn: case MarkerType.ZmPlayerSpawn: case MarkerType.ZmTrap: case MarkerType.ZmBoss: Reach(start, p, id, 0.6f); Head(p, id); break;
                }
            }
            Clash(all); Zones(all, start); if (ScenarioRunner.Arg("-hsFaces", "0") == "1") foreach (var f in FaceFight.Check()) Bad(f);
            Debug.Log(_bad == 0 ? $"[HS] CHECK ok: {all.Length} markers, {all.Count(m => m.type == MarkerType.ZmBarrier)} barriers, {all.Count(IsGate)} doors, all clear and reachable" : $"[HS] CHECK found {_bad} problems");
        }
        /// <summary>Two things that want the same place.</summary>
        static void Clash(MapMarker[] all)
        {
            var solid = all.Where(m => m.type is MarkerType.ZmPerk or MarkerType.ZmForge or MarkerType.ZmBox or MarkerType.ZmPower or MarkerType.ZmBarrier or MarkerType.ZmDoor or MarkerType.ZmWallBuy or MarkerType.ZmQuest && m.param != "drop" && m.id != "fountain").ToArray();
            Bounds B(MapMarker m) { var s = m.size; var q = m.type == MarkerType.ZmQuest && !IsGate(m) ? new Vector3(0, s.y / 2, s.z / 2) : m.type == MarkerType.ZmWallBuy ? Vector3.zero : new Vector3(0, s.y / 2, 0); var room = m.type is MarkerType.ZmDoor or MarkerType.ZmBarrier ? 1.1f : 0; var b = new Bounds(m.transform.TransformPoint(q), Vector3.zero); foreach (var x in new[] { -1, 1 }) foreach (var z in new[] { -1, 1 }) foreach (var y in new[] { -1, 1 }) b.Encapsulate(m.transform.TransformPoint(q + new Vector3(x * s.x / 2, y * s.y / 2, z * (s.z / 2 + room)))); return b; }
            for (var i = 0; i < solid.Length; i++) for (var j = i + 1; j < solid.Length; j++) if (B(solid[i]).Intersects(B(solid[j])) && !(solid[i].id is "desk" or "phone" && solid[j].id is "desk" or "phone")) Bad($"{solid[i].name} and {solid[j].name} stand in each other's way at {solid[i].transform.position}");
        }
        /// <summary>Opens the doors one by one, bakes the navigation anew each time, and compares what can be walked to with what the rules call open.</summary>
        static void Zones(MapMarker[] all, Vector3 start)
        {
            foreach (var s in Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Exclude)) s.RemoveData(); var gates = all.Where(IsGate).ToArray(); var joins = all.Where(m => m.type == MarkerType.ZmDoor && !IsGate(m)).ToArray();
            var marks = gates.Select(g => new NavMeshBuildMarkup { root = g.transform, ignoreFromBuild = true }).ToList(); var src = new List<NavMeshBuildSource>(); var area = new Bounds(new Vector3(0, 0, -20), new Vector3(170, 30, 110)); NavMeshBuilder.CollectSources(area, Layers.MoveMask, NavMeshCollectGeometry.PhysicsColliders, 0, marks, src);
            var set = NavMesh.GetSettingsByIndex(0); set.overrideVoxelSize = true; set.voxelSize = 0.08f; set.minRegionArea = 2; var places = all.Where(m => m.type is MarkerType.ZmRiser or MarkerType.ZmHoundSpawn or MarkerType.ZmBoss).ToArray(); var opened = new List<MapMarker>(); var told = new HashSet<(MapMarker, bool)>(); var expected = new HashSet<string>();
            while (true)
            {
                expected.Clear(); expected.Add("hall"); for (var again = true; again;) { again = false; foreach (var m in joins.Concat(opened)) { var z = m.zone.Split(','); if (expected.Contains(z[0]) && expected.Add(z[1])) again = true; if (m.param != "drop" && expected.Contains(z[1]) && expected.Add(z[0])) again = true; } }
                var now = new List<NavMeshBuildSource>(src); foreach (var g in gates.Where(g => !opened.Contains(g))) now.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = new Vector3(g.size.x + 0.4f, g.size.y, Mathf.Max(0.5f, g.size.z)), transform = Matrix4x4.TRS(g.transform.position + Vector3.up * g.size.y / 2, g.transform.rotation, Vector3.one), area = 1 });
                var data = NavMeshBuilder.BuildNavMeshData(set, now, area, Vector3.zero, Quaternion.identity); var h = NavMesh.AddNavMeshData(data); var got = new HashSet<string>(); var names = string.Join(" ", opened.Select(o => o.id));
                foreach (var m in places) { var there = Way(start, m.transform.position); if (there) got.Add(m.zone); if (there && !expected.Contains(m.zone) && told.Add((m, true))) Bad($"with [{names}] one can walk to {m.type} {m.zone} at {m.transform.position}, though {m.zone} is shut"); if (!there && expected.Contains(m.zone) && told.Add((m, false))) Bad($"with [{names}] nobody gets to {m.type} {m.zone} at {m.transform.position}, the way ends at {End(start, m.transform.position)}"); }
                NavMesh.RemoveNavMeshData(h); Object.DestroyImmediate(data); Debug.Log($"[HS] CHECK {opened.Count} doors open ({opened.LastOrDefault()?.id}): {string.Join(" ", got.OrderBy(x => x))}");
                var next = gates.Where(g => !opened.Contains(g) && (g.param == "inside" ? expected.Contains(g.zone.Split(',')[0]) : g.zone.Split(',').Any(expected.Contains))).OrderBy(g => g.param == "power").ThenBy(g => g.type == MarkerType.ZmQuest).ThenBy(g => g.cost).FirstOrDefault(); if (!next) break; opened.Add(next);
            }
            foreach (var g in gates.Where(g => !opened.Contains(g))) Bad($"{g.id} is never reached"); foreach (var s in Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Exclude)) s.AddData();
        }
        static void Width(MapMarker m, string what) { if (m.size.x < 1.5f) Bad($"{what} is {m.size.x} m wide, the dead need 1.5"); if (m.size.y < 2.2f) Bad($"{what} is only {m.size.y} m high"); foreach (var s in new[] { -1, 1 }) { var a = m.transform.TransformPoint(0, 1, 0); foreach (var h in Physics.SphereCastAll(a, 0.5f, m.transform.forward * s, m.size.z / 2 + 1.2f, Layers.MoveMask)) if (!h.transform.IsChildOf(m.transform)) Bad($"{what}: {h.collider.name} stands {h.distance:0.0} m in front of it"); } }
        static void Head(Vector3 p, string what) { if (Physics.Raycast(p + Vector3.up * 0.2f, Vector3.up, out var h, 2.1f, Layers.MoveMask)) Bad($"{what}: {h.collider.name} hangs at {h.distance + 0.2f:0.0} m"); }
        static float FloorBelow(Vector3 p) => Physics.Raycast(p + Vector3.up * 0.4f, Vector3.down, out var h, 5, 1) ? h.point.y : p.y;
        static void Box(Transform t, Vector3 c, Vector3 size, string what) { var hits = Physics.OverlapBox(t.TransformPoint(c), size / 2, t.rotation, Layers.MoveMask, QueryTriggerInteraction.Ignore).Where(h => !h.transform.IsChildOf(t)).ToArray(); if (hits.Length > 0) Bad($"{what} blocked by {string.Join(", ", hits.Take(4).Select(h => h.name))}"); }
        /// <summary>How far one comes on the way there.</summary>
        static Vector3 End(Vector3 a, Vector3 b) { if (!NavMesh.SamplePosition(a, out var ha, 1, NavMesh.AllAreas) || !NavMesh.SamplePosition(b, out var hb, 1, NavMesh.AllAreas)) return a; var p = new NavMeshPath(); NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, p); return p.corners.Length > 0 ? p.corners[^1] : a; }
        static bool Way(Vector3 a, Vector3 b) { if (!NavMesh.SamplePosition(a, out var ha, 1, NavMesh.AllAreas) || !NavMesh.SamplePosition(b, out var hb, 0.7f, NavMesh.AllAreas)) return false; var path = new NavMeshPath(); return NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete; }
        static void Reach(Vector3 a, Vector3 b, string what, float tol)
        {
            if (!NavMesh.SamplePosition(b, out var hb, tol, NavMesh.AllAreas)) { Bad($"{what}: no navigation at {b}"); return; } if (!NavMesh.SamplePosition(a, out var ha, 1, NavMesh.AllAreas)) { Bad($"{what}: no navigation at its start {a}"); return; }
            var path = new NavMeshPath(); if (!NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) Bad($"{what}: no complete path ({path.status})");
        }
    }
}
