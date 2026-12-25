using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>A dummy runs the navmesh between every spawn, flag, lane, cover and sniping marker of HIGHLINE and must arrive everywhere without wading through walls. Then it crosses every link of the map both ways, and no jump the bots find may lead to a place without a way back.</summary>
    public class HighlineWalk : Scenario
    {
        public override string Scene => "MP_Highline";
        public override IEnumerator Run(ScenarioRunner t)
        {
            var stops = new List<MapMarker>(); foreach (var type in new[] { MarkerType.SpawnAlpha, MarkerType.Flag, MarkerType.SpawnBravo, MarkerType.Lane, MarkerType.SpawnAny, MarkerType.Snipe, MarkerType.Cover }) stops.AddRange(MapMarker.Find(type));
            // far apart in sequence, so the runs cross the whole map
            stops = stops.Select((m, i) => (m, i)).OrderBy(x => x.i * 7919L % 1009).Select(x => x.m).ToList(); t.Expect(stops.Count > 100, $"{stops.Count} places to visit");
            NavMesh.SamplePosition(stops[0].transform.position, out var start, 1f, NavMesh.AllAreas); var go = new GameObject("Dummy"); go.transform.position = start.position; var a = go.AddComponent<NavMeshAgent>(); a.speed = 7.4f; a.acceleration = 60; a.angularSpeed = 900; a.radius = 0.4f; a.height = 1.8f; a.autoBraking = false; a.stoppingDistance = 0.3f;
            var cam = new GameObject("WalkCam").AddComponent<Camera>(); cam.fieldOfView = 58; Local.View = cam; int reached = 0, inside = 0, frames = 0; var metres = 0f; var shots = 0;
            for (var i = 1; i < stops.Count; i++)
            {
                if (!NavMesh.SamplePosition(stops[i].transform.position, out var goal, 0.8f, NavMesh.AllAreas) || !a.SetDestination(goal.position)) { t.Fail($"{stops[i].name} {stops[i].transform.position:0.0} is off the navmesh"); continue; }
                var end = Time.time + 40f; var last = go.transform.position; var still = 0f; yield return null;
                while (Time.time < end && (a.pathPending || a.remainingDistance > 0.5f))
                {
                    yield return null; var p = go.transform.position; metres += Vector3.Distance(p, last); still = Vector3.Distance(p, last) < 0.005f ? still + Time.deltaTime : 0; last = p; frames++;
                    if (Physics.CheckCapsule(p + Vector3.up * 0.75f, p + Vector3.up * 1.45f, 0.24f, Layers.MoveMask, QueryTriggerInteraction.Ignore) && inside++ < 12) t.Log($"tight at {p:0.0}");
                    cam.transform.SetPositionAndRotation(p + Vector3.up * 1.68f, Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(a.velocity.sqrMagnitude > 1 ? new Vector3(a.velocity.x, 0, a.velocity.z) : go.transform.forward), 0.1f)); if (still > 3f) break;
                }
                if (Vector3.Distance(go.transform.position, goal.position) < 1.2f) reached++; else { t.Fail($"stuck at {go.transform.position:0.0} on the way to {stops[i].name} {goal.position:0.0}"); a.Warp(goal.position); }
                if (i % 24 == 0 && shots++ < 6) t.Shot($"walk{i:000}");
            }
            t.Expect(reached == stops.Count - 1, $"reached {reached} of {stops.Count - 1}, {metres / 1000:0.0} km"); t.Expect(inside < frames * 0.01f, $"clear of walls ({inside} tight frames of {frames})");
            // the map's own jumps, there and back
            var home = MapMarker.Find(MarkerType.SpawnAlpha)[0].transform.position; var path = new NavMeshPath(); bool Way(Vector3 from, Vector3 to) => NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
            var links = Object.FindObjectsByType<NavMeshLink>(FindObjectsInactive.Exclude); var crossed = 0; foreach (var l in links) foreach (var there in new[] { true, false })
                {
                    Vector3 p = l.transform.TransformPoint(there ? l.startPoint : l.endPoint), q = l.transform.TransformPoint(there ? l.endPoint : l.startPoint); a.Warp(p); yield return null; a.SetDestination(q); var end = Time.time + Vector3.Distance(p, q) / a.speed + 0.8f; var over = false; while (Time.time < end) { over |= a.isOnOffMeshLink; yield return null; }
                    if (over && Vector3.Distance(go.transform.position, q) < 0.8f) crossed++; else t.Fail($"the jump {p:0.0} -> {q:0.0} {(over ? "stops at" : "is not used, dummy at")} {go.transform.position:0.0}");
                }
            t.Expect(links.Length >= 5 && crossed == links.Length * 2, $"crossed {crossed} of {links.Length * 2} jumps of the map");
            // and the ones the bots find by themselves
            NavLinks.Build(); var dead = NavLinks.All.Where(l => !Way(home, l.From) || !Way(l.To, home)).ToList(); foreach (var l in dead.Take(8)) t.Log($"no way to or from {l.From:0.0} -> {l.To:0.0}"); t.Expect(NavLinks.All.Count > 20 && dead.Count == 0, $"{NavLinks.All.Count} jumps found by the bots, {dead.Count} without a way back"); NavLinks.Clear();
            // no team spawn in sight of an enemy one
            var seen = 0; foreach (var x in MapMarker.Find(MarkerType.SpawnAlpha)) foreach (var y in MapMarker.Find(MarkerType.SpawnBravo)) if (!Physics.Linecast(x.transform.position + Vector3.up * 1.68f, y.transform.position + Vector3.up * 1.5f, Layers.SightMask, QueryTriggerInteraction.Ignore)) seen++; t.Expect(seen == 0, $"{seen} spawn pairs see each other");
        }
    }
}
