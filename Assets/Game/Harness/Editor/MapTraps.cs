using System.Collections.Generic;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Is there a place on a map that a player can get into and not out of? On every map:   python3 -I Tools/u.py method Hardscope.EditorTools.MapTraps.All     add  -- -hsMap MP_Outpost  for one
    /// State of 23 December 2026: none. The shelf it names on Drydock, (10.4, 1.7, 16.7), is a false alarm: the player's own motor walks off it from each of 63 spots.
    /// </summary>
    public static class MapTraps
    {
        public static void All()
        {
            var only = ScenarioRunner.Arg("-hsMap"); var bad = 0;
            // First the finder itself: a pit with a crate beside it is one trap, the same pit without the crate is none, nobody gets in.
            var (with, without) = (Pit(true), Pit(false)); if (with != 1 || without != 0) { bad++; Debug.LogError($"[HS] CHECK the finder does not work: it sees {with} traps in a pit with a crate beside it and {without} in one without"); } else Debug.Log("[HS] the finder works: it sees the pit one can climb into, and not the one nobody reaches");
            foreach (var map in new[] { "Drydock/MP_Drydock", "Outpost/MP_Outpost", "Highline/MP_Highline", "Blackridge/ZM_Blackridge", "WhiteHouse/ZM_WhiteHouse" })
            {
                if (only != null && !map.EndsWith(only) || !System.IO.File.Exists($"Assets/Game/Maps/{map}.unity")) continue; EditorSceneManager.OpenScene($"Assets/Game/Maps/{map}.unity"); Debug.Log("[HS] ======== " + map);
                foreach (var m in Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude)) if (m.type is MarkerType.ZmDoor or MarkerType.ZmQuest) foreach (Transform c in m.transform) c.gameObject.SetActive(false); Physics.SyncTransforms(); // every door is open
                var from = Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude).Where(m => m.type is MarkerType.SpawnAlpha or MarkerType.SpawnBravo or MarkerType.SpawnAny or MarkerType.ZmPlayerSpawn).Select(m => m.transform.position).ToArray();
                Find(Object.FindFirstObjectByType<MapInfo>().playArea, from, s => { bad++; Debug.LogError("[HS] CHECK " + s); });
            }
            Debug.Log(bad == 0 ? "[HS] CHECK no traps" : $"[HS] CHECK {bad} traps");
        }

        static int Pit(bool crate)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); void Box(Vector3 at, Vector3 size) { var b = new GameObject("Pit").AddComponent<BoxCollider>(); b.transform.position = at; b.size = size; }
            Box(new Vector3(0, -0.5f, 0), new Vector3(20, 1, 20)); foreach (var s in new[] { -1, 1 }) { Box(new Vector3(s, 1.3f, 0), new Vector3(0.1f, 2.6f, 2.1f)); Box(new Vector3(0, 1.3f, s), new Vector3(2.1f, 2.6f, 0.1f)); } if (crate) Box(new Vector3(-1.6f, 0.5f, 0), Vector3.one);
            Physics.SyncTransforms(); var n = 0; Find(new Bounds(new Vector3(0, 3, 0), new Vector3(20, 8, 20)), new[] { new Vector3(8, 0, 8) }, _ => n++); return n;
        }

        /// <summary>
        /// Floods the map on a grid with a crouching player: walking joins neighbouring spots into areas, then every area is tried against the ones around it
        /// (walk off the edge, step up, vault, climb 1.9 m, drop any height, over whatever stands between). An area the spawns lead to that does not lead back is a trap. Jumps over a gap are not tried.
        /// </summary>
        public static void Find(Bounds area, Vector3[] spawns, System.Action<string> fail)
        {
            const float C = 0.25f, R = 0.3f, High = 1.15f; int nx = Mathf.CeilToInt(area.size.x / C), nz = Mathf.CeilToInt(area.size.z / C); const int mask = Layers.MoveMask; const QueryTriggerInteraction none = QueryTriggerInteraction.Ignore; Vector3 up = Vector3.up, low = up * R, top = up * (High - R);
            var spot = new List<Vector3>(); var col = new List<int>[nx * nz]; var root = new List<int>(); int Find(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
            for (var i = 0; i < nx; i++) for (var j = 0; j < nz; j++)
                {
                    var here = col[i * nz + j] = new List<int>(); foreach (var h in Physics.RaycastAll(new Vector3(area.min.x + (i + 0.5f) * C, area.max.y, area.min.z + (j + 0.5f) * C), Vector3.down, area.size.y, mask, none)) if (h.normal.y > 0.7f && h.collider.gameObject.layer != Layers.PlayerClip && !Physics.CheckCapsule(h.point + low + up * 0.04f, h.point + top, R - 0.03f, mask, none)) { root.Add(spot.Count); here.Add(spot.Count); spot.Add(h.point); }
                    foreach (var n in new[] { i > 0 ? (i - 1) * nz + j : -1, j > 0 ? i * nz + j - 1 : -1 }) if (n >= 0) foreach (var a in here) foreach (var b in col[n]) if (Mathf.Abs(spot[a].y - spot[b].y) < 0.42f) root[Find(a)] = Find(b);
                }
            var ways = new HashSet<(int, int)>(); bool Clear(Vector3 p, Vector3 d) => !Physics.CapsuleCast(p + low, p + top, R - 0.03f, d.normalized, d.magnitude, mask, none);
            for (var i = 0; i < nx; i++) for (var j = 0; j < nz; j++) foreach (var a in col[i * nz + j]) for (var w = 0; w < 8; w++) for (var s = 1; s <= 5; s++)
                            {
                                int u = i + s * System.Math.Sign(Mathf.RoundToInt(Mathf.Cos(w * 0.7854f) * 9)), v = j + s * System.Math.Sign(Mathf.RoundToInt(Mathf.Sin(w * 0.7854f) * 9)); if (u < 0 || v < 0 || u >= nx || v >= nz) break;
                                foreach (var b in col[u * nz + v])
                                {
                                    var key = (Find(a), Find(b)); var rise = spot[b].y - spot[a].y; if (key.Item1 == key.Item2 || rise > 1.9f || ways.Contains(key)) continue; Vector3 p = spot[a] + up * 0.04f, q = spot[b] + up * 0.04f, flat = new(q.x - p.x, 0, q.z - p.z);
                                    foreach (var lift in new[] { 0.01f, 0.42f, 1.15f, 1.9f }) if (lift >= rise && Clear(p, up * lift) && Clear(p + up * lift, flat) && Clear(p + up * lift + flat, q - (p + up * lift + flat))) { ways.Add(key); break; }
                                }
                            }
            HashSet<int> Flood(IEnumerable<int> from, bool back) { var got = new HashSet<int>(from); var todo = new Queue<int>(got); while (todo.Count > 0) { var c = todo.Dequeue(); foreach (var (a, b) in ways) { var (x, y) = back ? (b, a) : (a, b); if (x == c && got.Add(y)) todo.Enqueue(y); } } return got; }
            var home = spawns.Select(p => Find(Enumerable.Range(0, spot.Count).OrderBy(i => (spot[i] - p).sqrMagnitude).First())).Distinct().ToArray(); var into = Flood(home, false); var outOf = Flood(home, true); var areas = Enumerable.Range(0, spot.Count).GroupBy(Find).ToDictionary(g => g.Key, g => g.ToList()); var traps = into.Except(outOf).ToList();
            foreach (var t in traps) { var p = spot[areas[t][areas[t].Count / 2]]; Physics.Raycast(p + up * 0.3f, Vector3.down, out var under, 1, mask, none); fail($"a trap of {areas[t].Count * C * C:0.0} m2 at {p:0.0} on {(under.collider ? under.collider.name + (under.collider.transform.parent ? " in " + under.collider.transform.parent.name : "") : "?")}"); }
            Debug.Log($"[HS] traps: {traps.Count}; the player can stand on {spot.Count * C * C:0} m2 in {areas.Count} areas, {into.Count} of them reachable ({home.Sum(h => areas[h].Count) * C * C:0} m2 on foot alone)");
        }
    }
}
