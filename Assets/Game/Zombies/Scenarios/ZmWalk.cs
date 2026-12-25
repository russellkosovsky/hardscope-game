using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// The real player walks to every place of a map where somebody has something to do (machines, guns, windows, doors on both sides, ways in, things of the secret), by the ways the floor offers, with every door open and nobody about.
    /// Says where he hangs on something, on what, and which place he never reaches: the dead step onto everything up to 0.75 m, the player does not, so their floor leads through gaps that are none for him. Where he hangs he goes round (NightHands), as a person would.
    /// python3 -I Tools/app.py play ZmWalk .swarm/walk --seconds 900 -- -hsMap ZM_WhiteHouse     [-hsTries "x,y,z>x,y,z;..." only: does one get from here to there, running and jumping?]
    /// </summary>
    public class ZmWalk : Scenario
    {
        public override MatchConfig Config => ZmKit.Real();
        const float Held = 1.2f; readonly NavMeshPath _path = new();

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Hero, 30, "mode running"); var m = ZombiesMode.Current; var me = (PlayerActor)m.Hero; me.Invulnerable = true; m.StopAllCoroutines(); m.Undead.ClearAll(); m.Undead.Pending = 0; ZmBosses.Quiet = true;
            ZmKit.OpenEverything(m); ZmKit.OpenSecretRoom(); yield return new WaitForSeconds(9f); if (ScenarioRunner.Arg("-hsTries") is { } tries) { foreach (var one in tries.Split(';')) yield return Try(t, me, one); yield break; } var hands = new NightHands { Calm = true }; me.Source = hands; var goals = Goals(m); t.Log($"{goals.Count} places to go to"); var hung = new List<(Vector3 at, string what, float time)>(); var never = 0; var walked = 0f; var began = Time.time;
            foreach (var cam in Camera.allCameras) cam.enabled = false;
            while (goals.Count > 0)
            {
                // The nearest one next, by the way one has to walk.
                var from = me.transform.position; var best = -1; var least = float.MaxValue; for (var i = 0; i < goals.Count; i++) { if (least < (goals[i].at - from).magnitude) continue; var d = Length(from, goals[i].at); if (d >= 0 && d < least) { least = d; best = i; } }
                if (best < 0) { foreach (var g in goals) { never++; t.Log($"   NO WAY to {g.what} at {g.at:0.0} from {from:0.0}"); } break; }
                var goal = goals[best]; goals.RemoveAt(best); hands.Errand = goal.at; hands.LookAt = goal.at + Vector3.up; hands.Busy = 0; var end = Time.time + least / 3f + 30f; var anchor = me.transform.position; var since = Time.time; var told = false; var there = false;
                while (Time.time < end && !(there = Flat(goal.at - me.transform.position) < 0.8f && Mathf.Abs(goal.at.y - me.transform.position.y) < 1.2f))
                {
                    var at = me.transform.position; if (Flat(at - anchor) > 0.35f) { anchor = at; since = Time.time; told = false; }
                    else if (!told && Time.time - since > Held) { told = true; hung.Add((at, Touching(me, at), Time.time)); }
                    yield return null;
                }
                walked += least; if (there) continue; never++; t.Log($"   NEVER THERE: {goal.what} at {goal.at:0.0}, stands at {me.transform.position:0.0}, touches {Touching(me, me.transform.position)}"); me.Teleport(goal.at + Vector3.up * 0.05f, 0); hands.Forget(); yield return new WaitForSeconds(0.3f);
            }
            foreach (var g in hung.GroupBy(h => new Vector3(Mathf.Round(h.at.x), Mathf.Round(h.at.y), Mathf.Round(h.at.z))).OrderByDescending(g => g.Count())) t.Log($"   HANGS {g.Count()} x at {g.First().at:0.0}: touches {string.Join(" / ", g.Select(h => h.what).Distinct().Take(3))}");
            t.Log($"walked {walked:0} m in {Time.time - began:0} s, held up {hung.Count} times"); t.Expect(never == 0, $"the player gets to every place ({never} not)"); t.Expect(hung.Count == 0, $"and hangs on nothing for more than {Held} s ({hung.Count} times)");
        }

        /// <summary>"x,y,z>x,y,z": stands at the first, runs straight at the second and jumps at whatever stops him, eight seconds long. Does he get there?</summary>
        static IEnumerator Try(ScenarioRunner t, PlayerActor me, string one)
        {
            var p = one.Split('>').Select(a => a.Split(',').Select(f => float.Parse(f, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).Select(f => new Vector3(f[0], f[1], f[2])).ToArray(); var hands = new Runner(); me.Source = hands; me.Teleport(p[0] + Vector3.up * 0.05f, 0); yield return new WaitForSeconds(0.4f);
            var start = Time.time; var jumps = 0; var high = -99f; var slow = 0f; while (Time.time < start + 8f && (Flat(p[1] - me.transform.position) > 0.7f || Mathf.Abs(p[1].y - me.transform.position.y) > 1f))
            {
                var to = p[1] - me.transform.position; me.View.SetAim(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -5f); hands.Go = true; high = Mathf.Max(high, me.transform.position.y); slow = new Vector2(me.Velocity.x, me.Velocity.z).magnitude < 1.2f ? slow + Time.deltaTime : 0f; hands.Jump = slow > 0.15f && !hands.Jump; if (hands.Jump) { jumps++; slow = -0.5f; } yield return null;
            }
            hands.Go = false; var there = Flat(p[1] - me.transform.position) <= 0.7f; t.Log($"TRY {p[0]:0.0} to {p[1]:0.0}: {(there ? "gets there" : "DOES NOT GET THERE")} in {Time.time - start:0.0} s with {jumps} jumps, highest {high - p[0].y:0.0} m, stands at {me.transform.position:0.0}{(there ? "" : ", touches " + Touching(me, me.transform.position))}");
        }

        /// <summary>Two thumbs: forward at a run, and the jump key.</summary>
        sealed class Runner : ICommandSource
        {
            public bool Go, Jump; public void Read(ref PlayerCommand c, float dt) { var held = c; c = default; c.Move = Go ? Vector2.up : Vector2.zero; c.Sprint = held.Sprint; c.Sprint.Set(Go, Go && !held.Sprint.Held); c.Jump = held.Jump; c.Jump.Set(Jump, Jump && !held.Jump.Held); }
        }

        List<(Vector3 at, string what)> Goals(ZombiesMode m)
        {
            var all = new List<(Vector3 at, string what)>(); void Add(Vector3 p, string what) { if (Physics.Raycast(p + Vector3.up * 0.4f, Vector3.down, out var h, 3f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) p = h.point; if (NavMesh.SamplePosition(p, out var n, 1.2f, NavMesh.AllAreas) && !all.Any(a => (a.at - n.position).sqrMagnitude < 1f)) all.Add((n.position, what)); }
            foreach (var k in Object.FindObjectsByType<MapMarker>(FindObjectsInactive.Exclude).OrderBy(k => k.name, System.StringComparer.Ordinal).ThenBy(k => k.transform.position.x).Where(k => k.type is MarkerType.ZmPlayerSpawn or MarkerType.ZmWallBuy or MarkerType.ZmPerk or MarkerType.ZmForge or MarkerType.ZmPower or MarkerType.ZmBox or MarkerType.ZmBarrier or MarkerType.ZmRiser or MarkerType.ZmHoundSpawn or MarkerType.ZmTrap or MarkerType.ZmQuest && k.id != "fountain")) Add(k.transform.position + (k.type is MarkerType.ZmRiser or MarkerType.ZmHoundSpawn or MarkerType.ZmPlayerSpawn ? Vector3.zero : k.transform.forward * (k.type == MarkerType.ZmForge ? 1.9f : 1.2f)), $"{k.type} {k.id} {k.zone}".Trim());
            foreach (var g in m.Gates) foreach (var side in new[] { 1.4f, -1.4f }) Add(g.transform.TransformPoint(0, 0.2f, side), $"{g.name}, {(side > 0 ? "front" : "back")}"); return all;
        }
        float Length(Vector3 a, Vector3 b) { if (!NavMesh.SamplePosition(a, out var h, 1.5f, NavMesh.AllAreas) || !NavMesh.CalculatePath(h.position, b, NavMesh.AllAreas, _path) || _path.status != NavMeshPathStatus.PathComplete) return -1f; var c = _path.corners; var d = 0f; for (var i = 1; i < c.Length; i++) d += Vector3.Distance(c[i - 1], c[i]); return d; }
        static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }
        /// <summary>What the body leans against, above the ankles.</summary>
        static string Touching(Actor me, Vector3 at)
        {
            var hits = Physics.OverlapCapsule(at + Vector3.up * 0.5f, at + Vector3.up * 1.5f, 0.45f, 1 << Layers.Default | 1 << Layers.PlayerClip, QueryTriggerInteraction.Ignore).Where(c => c.transform.root != me.transform.root && c.bounds.max.y > at.y + 0.3f).ToArray();
            string Name(Collider c) { var x = c.transform; while (x.parent && x.parent.parent && !x.name.StartsWith("P_") && !x.name.StartsWith("Quest")) x = x.parent; return x.name.StartsWith("P_") || x.name.StartsWith("Quest") ? $"{x.name} at {x.position.x:0.0}/{x.position.z:0.0}" : $"{c.name} in {c.transform.parent?.name}"; }
            return hits.Length == 0 ? "nothing" : string.Join(", ", hits.Select(Name).Distinct().Take(4));
        }
    }
}
