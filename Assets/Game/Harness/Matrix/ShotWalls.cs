using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// Shooting through walls: enemies up to 25 m away whom one does not see. How many of them does each kind of gun reach, with how much of its damage, and which walls (material, thickness) are in the way? And what a shot costs.
    ///   python3 -I Tools/app.py play ShotWalls dir --seconds 300 [-- -hsMaps MP_Drydock] [-hsOldShapes 1: as it was]
    /// </summary>
    public class ShotWalls : Scenario
    {
        const QueryTriggerInteraction No = QueryTriggerInteraction.Ignore; public override string Scene => GameSession.MenuScene;

        public override IEnumerator Run(ScenarioRunner t)
        {
            ShotShapes.Off = ScenarioRunner.Arg("-hsOldShapes", "0") == "1";
            foreach (var map in ScenarioRunner.Arg("-hsMaps", ShotSight.Maps).Split(','))
            {
                yield return ShotSight.Load(map); Random.InitState(5); var me = Dummy.Place(Vector3.up * -50f); me.Team = Team.Alpha; foreach (var c in me.GetComponentsInChildren<Collider>()) c.enabled = false; var him = Dummy.Place(Vector3.up * -60f, 1e5f);
                var lines = new List<(Vector3 from, Vector3 feet, Vector3 d)>(); var tri = NavMesh.CalculateTriangulation(); var walls = new Dictionary<string, int>(); Vector3 Any() => tri.vertices[tri.indices[Random.Range(0, tri.indices.Length)]];
                for (var k = 0; k < 200000 && lines.Count < 1500; k++)
                {
                    var a = Any(); if (!NavMesh.SamplePosition(a + new Vector3(Random.Range(-25f, 25f), Random.Range(-1f, 1f), Random.Range(-25f, 25f)), out var h, 1.5f, NavMesh.AllAreas) || !NavMesh.SamplePosition(a + new Vector3(Random.Range(-2f, 2f), 0, Random.Range(-2f, 2f)), out var g, 1f, NavMesh.AllAreas)) continue;
                    var from = g.position + Vector3.up * 1.65f; var to = h.position + Vector3.up * 1.25f; var d = to - from; var len = d.magnitude; if (len is < 2f or > 25f) continue; d /= len; if (!Physics.Raycast(from, d, out var on, len, Layers.SightMask, No)) continue; lines.Add((from, h.position, d));
                    // One wall only? Then say which: from the other side the way back meets it too.
                    if (Physics.Raycast(to, -d, out var back, len, Layers.SightMask, No)) { var thick = len - on.distance - back.distance; if (thick is >= 0f and < 0.6f) { var key = $"{Surface.Of(on.collider)} {(thick < 0.02f ? "to 2" : thick < 0.06f ? "to 6" : thick < 0.13f ? "to 13" : thick < 0.21f ? "to 21" : thick < 0.36f ? "to 36" : "to 60")} cm"; walls[key] = walls.GetValueOrDefault(key) + 1; } }
                }
                t.Log($"WALLS|{map}|{lines.Count} hidden enemies|behind one thing only: " + string.Join(", ", walls.OrderByDescending(w => w.Value).Take(10).Select(w => $"{w.Key} {w.Value}")));
                var look = System.Diagnostics.Stopwatch.StartNew(); for (var k = 0; k < 20; k++) foreach (var (from, _, d) in lines) Physics.Raycast(from, d, 25f, Layers.SightMask, No); t.Log($"LOOK|{map}|{look.Elapsed.TotalMilliseconds * 1000 / Mathf.Max(1, 20 * lines.Count):0.00} microseconds a look");
                foreach (var id in new[] { "p9", "smg9", "carbine", "ak", "lmg", "longbow", "reaper" })
                {
                    var gun = WeaponCatalog.Get(id); if (!gun) continue; int hits = 0, n = 0; var left = 0f; var clock = new System.Diagnostics.Stopwatch();
                    foreach (var (from, feet, d) in lines)
                    {
                        him.transform.position = feet; Physics.SyncTransforms(); him.Last = default; clock.Start(); var r = Ballistics.Fire(new Shot { Shooter = me, Weapon = gun, Origin = from, VisualOrigin = from, Direction = d, ShotId = Ballistics.NextShotId() }); clock.Stop();
                        him.ResetHealth(1e5f); if (r.Hits > 0 && (him.Last.Flags & ShotFlags.Wallbang) != 0) { hits++; left += him.Last.Amount / (gun.DamageAt(him.Last.Distance) * gun.ZoneMul(him.Last.Zone)); } if (++n % 300 == 0) yield return null;
                    }
                    t.Log($"THROUGH|{map}|{id}|{100f * hits / Mathf.Max(1, lines.Count):0.0} % of the hidden reached|{100f * left / Mathf.Max(1, hits):0} % of the damage left|{clock.Elapsed.TotalMilliseconds / Mathf.Max(1, n):0.000} ms a shot");
                }
                him.transform.position = Vector3.up * -60f;
            }
        }
    }
}
