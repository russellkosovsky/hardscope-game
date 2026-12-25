using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// Is there a place in the furnished house where a boss cannot get at somebody who just stands there? Every place where one of them enters, then places drawn at random: floors, and the tops of furniture one can climb. Lists the slowest, fails where no blow lands.
    /// -hsMap ZM_WhiteHouse -hsWho butler,gardener,general -hsPlaces 60 (of each sort) -hsPatience 45 (seconds)
    /// </summary>
    public class ZmBossReach : SecretRun
    {
        struct Place { public Vector3 At; public string What; }
        /// <summary>Somebody who does nothing at all.</summary>
        sealed class Asleep : ICommandSource { public void Read(ref PlayerCommand c, float dt) => c = default; }
        ZmBoss _b; readonly List<(float took, string line)> _slow = new(); int _none;

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return Begin(t); if (!Me) yield break; ZmKit.OpenEverything(M); if (S.Wall) S.Wall.Open(0.1f); if (S.Stair) S.Stair.Open(0.1f); ZmBosses.Quiet = true; ZmDread.Asleep = true; Me.Source = new Asleep(); yield return Wait(12f); Physics.SyncTransforms();
            var n = int.Parse(ScenarioRunner.Arg("-hsPlaces", "60")); var floors = Floors(n); var tops = Tops(n); T.Log($"{floors.Count} places on the floor, {tops.Count} on furniture");
            foreach (var who in ScenarioRunner.Arg("-hsWho", "butler,gardener,general").Split(','))
            {
                foreach (var m in MapMarker.Find(MarkerType.ZmBoss)) if (m.id == who) yield return Enters(who, m);
                _slow.Clear(); _none = 0; yield return Call(who, floors[0].At); foreach (var p in floors.Concat(tops)) yield return Stands(who, p); T.Log($"{who}: the slowest"); foreach (var (_, line) in _slow.OrderByDescending(x => x.took).Take(12)) T.Log("   " + line); T.Expect(_none == 0, $"{who}: nobody is safe from him just by standing there ({_none} of {floors.Count + tops.Count} places)"); if (_b) _b.Withdraw();
            }
        }

        void Empty() { M.Undead.ClearAll(); M.Undead.Pending = 1; }
        IEnumerator Call(string who, Vector3 near) { if (ZmBosses.Here) ZmBosses.Here.Withdraw(); yield return null; _b = ZmBosses.Summon(who, near, Quaternion.identity); if (!_b) { T.Fail(who + " did not come"); yield break; } for (var end = Time.time + 8f; Time.time < end && _b.State != ZmBoss.Mind.Fighting;) { Empty(); yield return null; } }

        /// <summary>He steps out at his marker and walks to somebody eight metres off.</summary>
        IEnumerator Enters(string who, MapMarker m)
        {
            var at = m.transform.position; var hero = at; var best = 0f; for (var i = 0; i < 24; i++) if (NavMesh.SamplePosition(at + Quaternion.Euler(0, i * 15f, 0) * Vector3.forward * 8f, out var h, 1.5f, NavMesh.AllAreas) && Mathf.Abs(h.position.y - at.y) < 1.5f && Fits(h.position) && (h.position - at).magnitude is var d && d > best) { best = d; hero = h.position; }
            Me.Teleport(hero + Vector3.up * 0.03f, 0f); yield return null; yield return Call(who, at); if (!_b) yield break; var off = Vector3.Distance(at, _b.transform.position); var from = Time.time; var blows = _b.BlowsLanded; while (Time.time < from + 30f && _b.BlowsLanded == blows) { Empty(); yield return null; }
            T.Expect(_b.BlowsLanded > blows, $"{who} enters in {m.zone} at {at:0.0} ({off:0.0} m beside his marker) and has hit somebody {best:0.0} m away after {Time.time - from:0} s (came up elsewhere {_b.Moved} times {_b.WhyMoved}; he is {_b.State}, doing {_b.Doing}, {_b.transform.position - Me.transform.position:0.0} away, longest without a step {_b.LongestIdle:0.0} s)");
        }

        IEnumerator Stands(string who, Place p)
        {
            var patience = float.Parse(ScenarioRunner.Arg("-hsPatience", "45")); if (!_b || !_b.IsAlive) { T.Fail(who + " is gone"); yield break; } Me.Teleport(p.At + Vector3.up * 0.03f, 0f); var from = Time.time; var blows = _b.BlowsLanded; var moved = _b.Moved; while (Time.time < from + patience && _b.BlowsLanded == blows) { Empty(); yield return null; }
            var took = Time.time - from; var hit = _b.BlowsLanded > blows; var way = _b.transform.position - Me.transform.position; var line = $"{took:0} s{(hit ? "" : " NEVER")}: {p.What} in {M.HeroZone} at {p.At:0.0} (stands {Me.transform.position:0.0}, ground {M.HeroGround:0.0}, perch {M.HeroPerch:0.0}); he is {_b.State}, {way:0.0} away, came up elsewhere {_b.Moved - moved} times {(_b.Moved > moved ? _b.WhyMoved : "")}"; _slow.Add((took, line)); if (hit) yield break; _none++; T.Log($"   {who} " + line); if (_none <= 6) ZmKit.Watch(T, $"{who}_never_{_none}", Me.transform.position, 6f, 2.2f);
        }

        // ---- Places ----

        static bool Fits(Vector3 feet) => !Physics.CheckCapsule(feet + Vector3.up * 0.42f, feet + Vector3.up * 1.45f, 0.3f, Layers.MoveMask, QueryTriggerInteraction.Ignore);
        /// <summary>The snow on the terraces belongs to the dead alone.</summary>
        static bool Terrace(Vector3 p) => p.y > -0.6f && p.y < 1f && p.z < -11.2f && Mathf.Abs(p.x) > 9f;
        List<Place> Floors(int n)
        {
            var mesh = NavMesh.CalculateTriangulation(); var sum = new float[mesh.indices.Length / 3]; var all = 0f; for (var i = 0; i < sum.Length; i++) { var a = mesh.vertices[mesh.indices[i * 3]]; sum[i] = all += Vector3.Cross(mesh.vertices[mesh.indices[i * 3 + 1]] - a, mesh.vertices[mesh.indices[i * 3 + 2]] - a).magnitude / 2f; }
            var l = new List<Place>(); var path = new NavMeshPath(); for (var tries = 0; tries < n * 30 && l.Count < n; tries++)
            {
                var k = System.Array.BinarySearch(sum, Random.value * all); if (k < 0) k = ~k; if (k >= sum.Length) continue; var a = mesh.vertices[mesh.indices[k * 3]]; var b = mesh.vertices[mesh.indices[k * 3 + 1]]; var c = mesh.vertices[mesh.indices[k * 3 + 2]]; var u = Random.value; var v = Random.value; if (u + v > 1f) { u = 1f - u; v = 1f - v; } var p = a + (b - a) * u + (c - a) * v;
                if (!NavMesh.SamplePosition(p, out var h, 0.5f, NavMesh.AllAreas) || Terrace(h.position) || !Fits(h.position) || !NavMesh.CalculatePath(M.HeroGround, h.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete || l.Any(x => (x.At - h.position).sqrMagnitude < 4f)) continue; l.Add(new Place { At = h.position, What = "floor" });
            }
            return l;
        }
        /// <summary>What one can jump or climb on to: flat, 0.35 to 1.4 m above floor that is no more than an arm's length away.</summary>
        List<Place> Tops(int n)
        {
            var l = new List<Place>(); var path = new NavMeshPath(); var floors = Floors(n * 6).Select(p => p.At).ToList(); for (var tries = 0; tries < n * 400 && l.Count < n; tries++)
            {
                var from = floors[Random.Range(0, floors.Count)] + Quaternion.Euler(0, Random.value * 360f, 0) * Vector3.forward * Random.Range(0.4f, 3f); if (!Physics.Raycast(from + Vector3.up * 1.7f, Vector3.down, out var h, 1.4f, 1 << Layers.Default, QueryTriggerInteraction.Ignore) || h.normal.y < 0.9f) continue; var up = h.point.y - from.y; if (up is < 0.35f or > 1.4f || !Fits(h.point) || Terrace(h.point)) continue;
                if (!NavMesh.SamplePosition(new Vector3(h.point.x, from.y, h.point.z), out var floor, 1.6f, NavMesh.AllAreas) || Mathf.Abs(floor.position.y - from.y) > 0.4f || !NavMesh.CalculatePath(M.HeroGround, floor.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete || l.Any(x => (x.At - h.point).sqrMagnitude < 2.5f)) continue; l.Add(new Place { At = h.point, What = $"{up:0.0} m up on {h.collider.name}" });
            }
            return l;
        }
    }
}
