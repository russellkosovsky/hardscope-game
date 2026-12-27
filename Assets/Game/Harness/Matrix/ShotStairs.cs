using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// The owner's case: scoped in on an enemy through a flight of stairs with gaps in it, the bullet has to arrive. On every map with such stairs, both ways, from places people can stand; the bullet is the real one of a sniper rifle.
    /// Behind solid stairs the bullet must not arrive. Bots see through the same gaps.
    ///   python3 -I Tools/app.py play ShotStairs dir --seconds 300 [-- -hsMaps MP_Drydock] [-hsOldShapes 1: as it was]
    /// </summary>
    public class ShotStairs : Scenario
    {
        const int Eye = 30, Wire = 29; const QueryTriggerInteraction No = QueryTriggerInteraction.Ignore; public override string Scene => GameSession.MenuScene;

        public override IEnumerator Run(ScenarioRunner t)
        {
            ShotShapes.Off = ScenarioRunner.Arg("-hsOldShapes", "0") == "1"; var gun = WeaponCatalog.Instance.weapons.First(w => w && w.IsSniper);
            foreach (var map in ScenarioRunner.Arg("-hsMaps", ShotSight.Maps).Split(','))
            {
                yield return ShotSight.Load(map); ShotSight.Draw(t); yield return null; Random.InitState(3); int open = 0, hit = 0, through = 0, sees = 0, shut = 0, leaks = 0, flights = 0; var worst = ""; var me = Dummy.Place(Vector3.up * -50f); me.Team = Team.Alpha; foreach (var c in me.GetComponentsInChildren<Collider>()) c.enabled = false; var him = Dummy.Place(Vector3.up * -60f, 1e6f);
                foreach (var ramp in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Exclude).Where(c => c.sharedMesh && c.sharedMesh.name.EndsWith("Ramp") && c.gameObject.layer is Layers.Default or Layers.Hull).ToArray())
                {
                    var b = ramp.bounds; if (b.size.y < 0.8f) continue; var before = open; var near = new List<Vector3>(); for (var i = 0; i < 400 && near.Count < 60; i++) { var p = b.center + new Vector3(Random.Range(-9f, 9f), Random.Range(-b.extents.y - 1f, b.extents.y + 1f), Random.Range(-9f, 9f)); if (NavMesh.SamplePosition(p, out var h, 1f, NavMesh.AllAreas)) near.Add(h.position); }
                    for (var k = 0; k < 4000 && near.Count > 5 && open - before < 25; k++)
                    {
                        var from = near[Random.Range(0, near.Count)] + Vector3.up * 1.65f; var feet = near[Random.Range(0, near.Count)]; var to = feet + Vector3.up * (k % 2 == 0 ? 1.68f : 1.25f); var d = to - from; var len = d.magnitude; if (len < 2.5f) continue; d /= len;
                        if (!ramp.Raycast(new Ray(from, d), out var on, len - 0.4f)) continue; var blocked = Physics.SphereCast(from, 0.012f, d, out _, len, 1 << Eye | 1 << Wire, No); if (blocked && (shut > 300 || !Physics.Raycast(from, d, len, 1 << Eye, No))) continue;
                        him.transform.position = feet; Physics.SyncTransforms(); var r = Ballistics.Fire(new Shot { Shooter = me, Weapon = gun, Origin = from, VisualOrigin = from, Direction = d, Flags = ShotFlags.Ads | ShotFlags.Scoped, ShotId = Ballistics.NextShotId() });
                        if (blocked) { shut++; if (r.Hits > 0 && (him.Last.Flags & ShotFlags.Wallbang) == 0) leaks++; continue; }
                        open++; if (r.Hits > 0 && (him.Last.Flags & ShotFlags.Wallbang) == 0) hit++; else { if (r.Hits > 0) through++; if (worst == "") worst = $"first: {ShotSight.Path(ramp.transform)} from {from:0.0} to {to:0.0}, the bullet ends at {r.End:0.0}"; }
                        if (Glass.Look(from, d, len, Layers.SightMask, out _)) { } else sees++;
                    }
                    if (open > before) flights++; yield return null;
                }
                him.transform.position = Vector3.up * -60f; t.Log($"STAIRS|{map}|flights one can see through or past {flights}|lines that see the enemy {open}|hit {hit}|only as if through a wall {through}|bots see {sees}|hidden {shut}|hit all the same {leaks}");
                if (open == 0) { t.Log(map + ": no stairs with gaps"); continue; } t.Expect(hit >= open * 0.98f && sees >= open * 0.98f && leaks <= shut * 0.02f, $"{map}: {hit} of {open} bullets arrive where the eye sees the enemy through a flight of stairs {worst}");
            }
        }
    }
}
