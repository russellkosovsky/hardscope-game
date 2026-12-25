using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>After somebody has dressed or ruined a room: is every thing of the secrets still there to be reached, to be used and to be seen from where one passes? One line a thing; -hsShots 1: two pictures of each, from the side of the room and from close by.</summary>
    public class ZmQuestPlaces : SecretRun
    {
        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return Begin(t); if (!Me) yield break; M.TurnPowerOn(); foreach (var g in M.Gates.ToList()) g.Open(Me.transform.position); ZmBlastDoor.OpenNow(); if (S.Wall) S.Wall.Open(0.1f); if (S.Stair) S.Stair.Open(0.1f); yield return Wait(12f);      // the first round begins with a dark breath, no time for pictures
            var shots = ScenarioRunner.Arg("-hsShots", "0") == "1"; var start = QuestBoss.Reachable(M, MapMarker.Find(MarkerType.ZmPlayerSpawn)[0].transform.position); var path = new NavMeshPath();
            foreach (var m in MapMarker.Find(MarkerType.ZmQuest).OrderBy(m => m.id))
            {
                if (m.id is "fountain" or "ashdoor" or "oathexit" or "blastdoor" || m.id.StartsWith("standard")) continue; var at = S.Mark(m.id); var high = at.Size.y < 0.75f ? at.Size.y / 2f : m.id.StartsWith("clock") ? 1.75f : m.id.StartsWith("eyes") ? 1.6f : m.id == "portrait" ? 1.9f : m.id.StartsWith("hearth") ? 0.4f : Mathf.Min(1.3f, at.Size.y * 0.7f); if (m.id == "eyes_prize") high = 1.35f; if (m.id == "wallmap") high = 0f; var mid = at.Point(0, high, m.id == "wallmap" ? 0.08f : m.id.StartsWith("hearth") ? 0.05f : Mathf.Max(0.1f, at.Size.z + 0.06f));
                // Where a person can stand to use it, and whether he gets there from the start on his feet.
                Vector3? stand = null; for (var far = 0.7f; far < 1.7f && stand == null; far += 0.2f) for (var a = 0f; a <= 60f && stand == null; a += 20f) foreach (var s in new[] { 1f, -1f })
                {
                    var p = at.At + Quaternion.Euler(0, a * s, 0) * at.Out * far; if (!Physics.Raycast(new Vector3(p.x, mid.y + 0.2f, p.z), Vector3.down, out var floor, 3f, 1 << Layers.Default, QueryTriggerInteraction.Ignore) || !NavMesh.SamplePosition(floor.point, out var h, 0.6f, NavMesh.AllAreas) || Flat(h.position - p) > 0.3f) continue;
                    if (Physics.CheckCapsule(h.position + Vector3.up * 0.5f, h.position + Vector3.up * 1.5f, 0.28f, Layers.MoveMask, QueryTriggerInteraction.Ignore) || Physics.Linecast(h.position + Vector3.up * 1.62f, mid, Layers.SightMask, QueryTriggerInteraction.Ignore) || !NavMesh.CalculatePath(start, h.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue; stand = h.position; break;
                }
                T.Expect(stand != null, $"{m.id}: one can walk to it, stand before it and see it");
                // From how many places of the room, three to seven metres off, does one see it?
                var seen = 0; var all = 0; Vector3? view = null; for (var a = -60f; a <= 60f; a += 15f) for (var far = 3f; far <= 7f; far += 1f) { var p = at.At + Quaternion.Euler(0, a, 0) * at.Out * far; if (!NavMesh.SamplePosition(new Vector3(p.x, (stand ?? at.At).y, p.z), out var h, 0.5f, NavMesh.AllAreas) || stand != null && NavMesh.Raycast(stand.Value, h.position, out _, NavMesh.AllAreas) && far > 5f) continue; all++; if (Physics.Linecast(h.position + Vector3.up * 1.62f, mid, Layers.SightMask, QueryTriggerInteraction.Ignore)) continue; seen++; if (view == null || Mathf.Abs(far - 4.5f) + Mathf.Abs(a) * 0.02f < Vector3.Distance(view.Value, at.At + at.Out * 4.5f)) view = h.position; }
                T.Log($"PLACE\t{m.id}\tseen from {seen} of {all} places"); if (all > 3) T.Expect(seen * 3 >= all, $"{m.id}: seen from a third of the room at least ({seen} of {all})");
                if (!shots) continue; if (view != null) yield return Look($"p_{m.id}_a", view.Value, mid); if (stand != null) yield return Look($"p_{m.id}_b", stand.Value, mid);
            }
        }
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
