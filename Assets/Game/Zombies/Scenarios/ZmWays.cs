using System.Collections;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>One way at a time, closely: where the floor leads from here to there, where the player's hands get to on it, and what they touch. For places where a walk through the secret hangs.
    /// python3 -I Tools/app.py play ZmWays .swarm/ways --seconds 400 -- -hsMap ZM_WhiteHouse -hsWays "21.5,5.4,-2>41.7,-5.6,2;-4,5.4,0>-15.6,5.4,0.5"</summary>
    public class ZmWays : SecretRun
    {
        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return Begin(t); if (!Me) yield break; M.TurnPowerOn(); foreach (var g in M.Gates.ToList()) g.Open(Me.transform.position); ZmBlastDoor.OpenNow(); if (S.Wall) S.Wall.Open(0.1f); if (S.Stair) S.Stair.Open(0.1f); yield return Wait(12f); Hands.Calm = true; var path = new NavMeshPath();
            foreach (var way in ScenarioRunner.Arg("-hsWays", "").Split(';').Where(w => w.Contains('>')))
            {
                var ends = way.Split('>').Select(e => e.Split(',').Select(n => float.Parse(n, CultureInfo.InvariantCulture)).ToArray()).Select(n => new Vector3(n[0], n[1], n[2])).ToArray(); var from = ends[0]; var to = ends[1]; Me.Teleport(from + Vector3.up * 0.05f, 0f); yield return Wait(0.5f); from = Me.transform.position;
                if (NavMesh.SamplePosition(from, out var a, 2f, NavMesh.AllAreas) && NavMesh.SamplePosition(to, out var b, 2f, NavMesh.AllAreas) && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path)) t.Log($"WAY {from:0.0} to {to:0.0}: {path.status}, {string.Join(" ", path.corners.Take(14).Select(c => c.ToString("0.0")))}"); else t.Log($"WAY {from:0.0} to {to:0.0}: none");
                Hands.Forget(); Hands.Errand = to; Hands.LookAt = to + Vector3.up; var end = Time.time + 45f; var told = 0f; var last = from; while (Time.time < end && Vector3.Distance(Me.transform.position, to) > 1f) { Hands.Errand = to; Sweep(); if (Time.time > told) { told = Time.time + 1f; var at = Me.transform.position; t.Log($"   {45f - end + Time.time:0} s at {at:0.0}{((at - last).magnitude < 0.5f ? $"  touches {Round()}" : "")}"); last = at; } yield return null; }
                t.Expect(Vector3.Distance(Me.transform.position, to) <= 1f, $"he gets from {from:0.0} to {to:0.0}"); Hands.Errand = null;
            }
        }
    }
}
