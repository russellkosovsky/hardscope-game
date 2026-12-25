using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>A dummy the size of a zombie sprints to every marker in the map, always to the nearest one left, and from every outside spawn to its window. Fails if it ever stops short or takes much longer than the path is long.</summary>
    public class BlackridgeWalk : Scenario
    {
        const float Speed = 7.4f;
        public override string Scene => "ZM_Blackridge";

        public override IEnumerator Run(ScenarioRunner t)
        {
            var cam = new GameObject("WalkCam").AddComponent<Camera>(); cam.fieldOfView = 62; Local.View = cam; foreach (var d in MapMarker.Find(MarkerType.ZmDoor)) foreach (Transform c in d.transform) c.gameObject.SetActive(false);
            var goals = new List<(string name, Vector3 at)>();
            foreach (var type in new[] { MarkerType.ZmPlayerSpawn, MarkerType.ZmRiser, MarkerType.ZmHoundSpawn, MarkerType.ZmPerk, MarkerType.ZmBox, MarkerType.ZmPower, MarkerType.ZmForge, MarkerType.ZmWallBuy, MarkerType.ZmBarrier }) foreach (var m in MapMarker.Find(type)) goals.Add(($"{type} {m.id} {m.zone}", m.transform.position + m.transform.forward * (type is MarkerType.ZmRiser or MarkerType.ZmHoundSpawn or MarkerType.ZmPlayerSpawn ? 0 : 1.2f)));
            var start = MapMarker.Find(MarkerType.ZmPlayerSpawn)[0].transform.position; NavMesh.SamplePosition(start, out var s, 2, NavMesh.AllAreas); var a = new GameObject("Walker").AddComponent<NavMeshAgent>(); a.Warp(s.position); a.speed = Speed; a.acceleration = 60; a.angularSpeed = 1200; a.radius = 0.4f; a.height = 1.9f; a.stoppingDistance = 0.1f;
            var walked = 0f; var bad = 0; var shots = 0; var total = goals.Count;
            while (goals.Count > 0)
            {
                var here = a.transform.position; var g = goals.OrderBy(x => (x.at - here).sqrMagnitude).First(); goals.Remove(g); var from = g.at; if (Physics.Raycast(g.at + Vector3.up * 0.6f, Vector3.down, out var floor, 5, 1)) from = floor.point;
                if (!NavMesh.SamplePosition(from, out var hit, 0.8f, NavMesh.AllAreas)) { t.Fail("no ground at " + g.name); bad++; continue; }
                var path = new NavMeshPath(); if (!a.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) { t.Fail("no way to " + g.name + " from " + here); bad++; continue; }
                var len = 0f; for (var i = 1; i < path.corners.Length; i++) len += Vector3.Distance(path.corners[i - 1], path.corners[i]); walked += len; a.SetPath(path); var limit = Time.time + len / Speed * 1.6f + 2.5f;
                while (Time.time < limit && (a.pathPending || a.isOnOffMeshLink || a.remainingDistance > 0.25f)) { var f = a.velocity.sqrMagnitude > 0.5f ? a.velocity.normalized : a.transform.forward; cam.transform.SetPositionAndRotation(a.transform.position + Vector3.up * 1.68f, Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(new Vector3(f.x, 0, f.z) + Vector3.up * 0.001f), 0.12f)); yield return null; }
                if ((a.transform.position - hit.position).magnitude > 1f) { t.Fail($"stopped {(a.transform.position - hit.position).magnitude:0.0} m short of {g.name} at {a.transform.position}"); bad++; a.Warp(hit.position); } else if (total % 9 == goals.Count % 9 && shots++ < 10) t.Shot($"walk_{shots:00}", cam);
            }
            t.Expect(bad == 0, $"walked {walked:0} m to {total} places without getting stuck");
            foreach (var m in MapMarker.Find(MarkerType.ZmBarrier))
                foreach (Transform c in m.transform)
                {
                    if (!NavMesh.SamplePosition(c.position, out var o, 1, NavMesh.AllAreas)) { t.Fail($"no ground at {m.id} {c.name}"); continue; } a.Warp(o.position); var foot = m.transform.TransformPoint(0, 0, -0.8f); foot.y = o.position.y; a.SetDestination(foot); var limit = Time.time + 6; yield return null; while (Time.time < limit && (a.pathPending || a.remainingDistance > 0.2f)) yield return null;
                    if (Vector2.Distance(new(a.transform.position.x, a.transform.position.z), new(foot.x, foot.z)) > 0.6f) t.Fail($"{m.id} {c.name} cannot reach its window");
                }
            t.Log("windows done");
            // To look at: rain rings on the puddles of the yard, none on the wet floors under a roof.
            foreach (var (name, at, yaw) in new[] { ("rain_yard", new Vector3(1f, 1.2f, 5f), 343f), ("rain_boiler", new Vector3(-18.6f, -1.3f, 8.2f), 270f), ("rain_hall", new Vector3(-6.6f, 1.2f, -2f), 88f) }) { cam.fieldOfView = 36; cam.transform.SetPositionAndRotation(at, Quaternion.Euler(27, yaw, 0)); yield return new WaitForSeconds(0.5f); t.Shot(name, cam); }
        }
    }
}
