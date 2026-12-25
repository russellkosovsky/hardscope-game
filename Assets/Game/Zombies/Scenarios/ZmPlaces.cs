using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// Stands a hero in every part of the map (-hsMap), first with only the start open, then with the first doors open, then everywhere, and lets the round's own rules send walkers, hounds and a Brute.
    /// Everybody must get to the hero, soon, and from a place that makes sense. Ends with a list of how often each way in was used. -hsOnly islands: only which floor is cut off, in seconds.
    /// </summary>
    public class ZmPlaces : Scenario
    {
        public override MatchConfig Config => ZmKit.Match(ZmKit.Map);
        readonly Dictionary<string, int> _used = new(); readonly List<string> _lost = new();

        static string Name(ZmSpawnPoint p) => p.Window ? p.Window.name[8..] : $"{(p.Hounds ? "hound" : "riser")} {p.Zone} {p.Position.x:0}/{p.Position.z:0}";

        public override IEnumerator Run(ScenarioRunner t)
        {
            var quick = ScenarioRunner.Arg("-hsOnly") == "islands"; yield return t.Until(() => ZmKit.Mode && ZmKit.Mode.Phase == MatchPhase.Playing, 8, "mode running"); var m = ZmKit.Mode; var hero = ZmKit.Hero; hero.Invulnerable = true; m.SkipTo(12); m.StopAllCoroutines(); m.Undead.ClearAll();
            m.Undead.Lost = z => _lost.Add($"{z.Kind} at {z.transform.position:0.0} {(z.Kind == UndeadKind.Walker ? z.Gait.ToString() : "")} stuck {z.StuckFor:0.0} s, hero at {hero.transform.position:0.0}");
            // Where a person stands: in front of everything there is to buy, at every window, on every patch the dead rise from.
            var spots = new List<(Vector3 at, string zone)>();
            foreach (var k in new[] { MarkerType.ZmPlayerSpawn, MarkerType.ZmWallBuy, MarkerType.ZmPerk, MarkerType.ZmForge, MarkerType.ZmPower, MarkerType.ZmBox, MarkerType.ZmBarrier, MarkerType.ZmRiser, MarkerType.ZmHoundSpawn })
                foreach (var mk in MapMarker.Find(k))
                {
                    var p = mk.transform.position + (k is MarkerType.ZmRiser or MarkerType.ZmHoundSpawn or MarkerType.ZmPlayerSpawn ? Vector3.zero : mk.transform.forward * (k == MarkerType.ZmForge ? 1.9f : 1.3f)); if (Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var h, 3f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) p = h.point;
                    if (!NavMesh.SamplePosition(p, out var n, 1.2f, NavMesh.AllAreas) || spots.Any(s => (s.at - n.position).sqrMagnitude < 9f)) continue; spots.Add((n.position, mk.zone));
                }
            foreach (var g in m.Gates) foreach (var side in new[] { 1.3f, -1.3f }) if (NavMesh.SamplePosition(g.transform.TransformPoint(0, 0.2f, side), out var n, 1.2f, NavMesh.AllAreas) && !spots.Any(s => (s.at - n.position).sqrMagnitude < 4f)) spots.Add((n.position, m.Numbers.ZoneAt(n.position, g.Zones.Split(',')[side > 0 ? 1 : 0]))); // where the map says what is where, that is better than the side of a door
            foreach (var s in spots) { var way = Path(s.at, spots[0].at); if (way < 0f && m.Zones.IsOpen(s.zone)) t.Log($"   an island for the dead: {s.zone} {s.at:0.0}"); }
            if (quick) { ZmKit.OpenEverything(m); ZmKit.OpenSecretRoom(); yield return new WaitForSeconds(3f); Islands(t, m, spots); yield break; }
            yield return Pass(t, m, hero, "only the start open", spots);
            foreach (var g in ZmKit.FirstDoors(m)) g.Open(hero.transform.position); yield return new WaitForSeconds(3f); yield return Pass(t, m, hero, "the first doors open", spots);
            ZmKit.OpenEverything(m); ZmKit.OpenSecretRoom(); yield return new WaitForSeconds(3f); Islands(t, m, spots); yield return Pass(t, m, hero, "all open", spots);
            t.Log("ways in, how often: " + string.Join(", ", _used.OrderByDescending(u => u.Value).Select(u => $"{u.Key} {u.Value}"))); var never = m.SpawnPoints.Select(Name).Where(n => !_used.ContainsKey(n)).ToArray(); t.Log("never used: " + (never.Length == 0 ? "none" : string.Join(", ", never))); m.Undead.Lost = null;
        }

        /// <summary>With every door open: floor that is cut off, where a person would stand and where the dead begin. Whoever comes in there never gets out, whoever stands there is never reached.</summary>
        void Islands(ScenarioRunner t, ZombiesMode m, List<(Vector3 at, string zone)> spots)
        {
            var cut = 0; var told = new HashSet<Vector3Int>(); void Look(string what, Vector3 at, string zone) { if (!m.Zones.IsOpen(zone) || Path(at, spots[0].at) >= 0f) return; cut++; var room = NavMesh.SamplePosition(at, out var h, 2f, NavMesh.AllAreas) && NavMesh.FindClosestEdge(h.position, out var e, NavMesh.AllAreas) ? e.distance : -1f; t.Log($"   CUT OFF: {what} {zone} {at:0.0}, {(room < 0f ? "no floor within 2 m" : $"{room:0.0} m from the edge of its floor")}"); if (told.Add(Vector3Int.RoundToInt(at))) foreach (var line in Around(at)) t.Log("      beside it: " + line); }
            foreach (var s in spots) Look("standing place", s.at, s.zone); foreach (var p in m.SpawnPoints) Look("way in " + Name(p), p.Window ? p.Window.transform.position + p.Window.transform.forward * 1.2f : p.Position, p.Zone); t.Expect(cut == 0, $"no floor is cut off ({cut} of {spots.Count} standing places and {m.SpawnPoints.Count} ways in are)");
        }

        /// <summary>What stands within three metres and is high enough to be walked round, with the floor it takes.</summary>
        static IEnumerable<string> Around(Vector3 at)
        {
            string Of(Component c) { var x = c.transform; while (x.parent && x.parent.parent && !x.name.StartsWith("P_") && !x.name.StartsWith("Quest")) x = x.parent; return x.name.StartsWith("P_") || x.name.StartsWith("Quest") ? $"{x.name} ({c.name}) at {x.position.x:0.00}/{x.position.z:0.00}" : $"{c.name} in {c.transform.parent?.name}"; }
            string Floor(Bounds b) => $"x {b.min.x:0.00} to {b.max.x:0.00}, z {b.min.z:0.00} to {b.max.z:0.00}, {b.min.y - at.y:0.0} to {b.max.y - at.y:0.0} m high";
            foreach (var c in Physics.OverlapSphere(at + Vector3.up * 0.9f, 3f, 1 << Layers.Default, QueryTriggerInteraction.Ignore).OrderBy(c => c.name)) if (c.bounds.max.y > at.y + 0.35f && c.bounds.min.y < at.y + 1.8f && c.bounds.size.x < 5f && c.bounds.size.z < 5f) yield return $"{Of(c)}: {Floor(c.bounds)}";
            foreach (var o in Object.FindObjectsByType<NavMeshObstacle>(FindObjectsInactive.Exclude)) if ((o.transform.position - at).sqrMagnitude < 12f) yield return $"obstacle {Of(o)}: size {o.size:0.0}, carving {o.carving}";
        }

        IEnumerator Pass(ScenarioRunner t, ZombiesMode m, ZmTestHero hero, string what, List<(Vector3 at, string zone)> spots)
        {
            t.Log("--- " + what); var firsts = new List<float>(); var lasts = new List<float>(); var missing = 0;
            foreach (var (at, zone) in spots)
            {
                if (!m.Zones.IsOpen(zone)) continue;
                m.Undead.ClearAll(); m.Undead.Pending = 0; m.Undead.ResetStats(); _lost.Clear(); hero.Teleport(at, 0f); yield return new WaitForSeconds(0.2f);
                // The mode measures the walk from one way in per picture. Nobody but this hero jumps across the map: let it finish, or they come from where he was before.
                for (var i = 0; i < m.SpawnPoints.Count + 2; i++) yield return null;
                var there = new Dictionary<ZombieActor, float>();
                // Ten of them around one person fill a corridor: whoever stands behind those who have arrived, close enough to touch them, has arrived too.
                bool InCrowd(ZombieActor z) => (z.transform.position - at).magnitude < 5f && there.Keys.Any(o => o && o != z && (o.transform.position - at).magnitude < (z.transform.position - at).magnitude && (o.transform.position - z.transform.position).magnitude < 1.8f);
                var came = new List<(ZombieActor z, float born, float from, string way)>(); var start = Time.time; var next = start; var until = start + 45f; var worst = 0f;
                while (Time.time < until && (came.Count < 11 || there.Count < came.Count))
                {
                    if (came.Count < 11 && Time.time >= next)
                    {
                        var kind = came.Count < 8 ? UndeadKind.Walker : came.Count < 10 ? UndeadKind.Hound : UndeadKind.Brute; var z = m.Undead.Spawn(kind, 1e6f, kind == UndeadKind.Hound ? UndeadGait.Sprint : kind == UndeadKind.Brute ? UndeadGait.Walk : ZmRules.Gait(12, Random.value));
                        if (z) { var p = m.SpawnPoints.OrderBy(s => s.Window ? (z.Window == s.Window ? 0f : 1e6f) : (s.Position - z.transform.position).sqrMagnitude).First(); var way = Name(p); _used[way] = _used.GetValueOrDefault(way) + 1; came.Add((z, Time.time, Path(z.Window ? z.Window.Landing(z) : z.transform.position, at), way)); if (kind == UndeadKind.Brute) until = Mathf.Max(until, Time.time + Mathf.Min(came[^1].from, 150f) / 1.4f + 10f); next = Time.time + 0.5f; } else next = Time.time + 0.2f;
                    }
                    foreach (var c in came) if (!there.ContainsKey(c.z) && (c.z.State == ZombieActor.Mind.Attacking || (c.z.transform.position - at).magnitude < 3.2f || InCrowd(c.z))) there[c.z] = Time.time - c.born;
                    worst = Mathf.Max(worst, m.Undead.LongestStuck); yield return null;
                }
                var late = came.Where(c => !there.ContainsKey(c.z)).ToArray(); missing += late.Length; var none = came.Count > 0 && came.All(c => c.from < 0f); if (none) t.Fail($"{what}: no complete way leads to {zone} {at:0.0}, from none of {came.Count} ways in. The dead only get near it"); var walk = there.Where(k => k.Key.Kind == UndeadKind.Walker).Select(k => k.Value).ToArray(); if (walk.Length > 0) { firsts.Add(walk.Min()); lasts.Add(walk.Max()); }
                t.Log($"{zone,-10} {at.x,5:0.0} {at.y,4:0.0} {at.z,5:0.0}: walkers there after {(walk.Length > 0 ? $"{walk.Min():0} to {walk.Max():0} s" : "never")}, hounds {string.Join("/", there.Where(k => k.Key.Kind == UndeadKind.Hound).Select(k => k.Value.ToString("0")))}, Brute {string.Join("", there.Where(k => k.Key.Kind == UndeadKind.Brute).Select(k => k.Value.ToString("0")))}; from {string.Join(", ", came.GroupBy(c => c.way).Select(g => $"{g.Key} ({(g.First().from < 0f ? "no way" : $"{g.First().from:0} m")})"))}{(worst > 2f ? $"; stuck up to {worst:0.0} s" : "")}");
                foreach (var c in late) t.Log($"   NOT THERE: {c.z.Kind} {c.z.State} from {c.way}, now at {c.z.transform.position:0.0}, stuck {c.z.StuckFor:0.0}"); foreach (var l in _lost) t.Log("   PULLED BACK: " + l);
            }
            t.Expect(missing == 0, $"{what}: everybody reaches the hero ({missing} did not)"); if (firsts.Count > 0) t.Log($"{what}: first walker after {firsts.Average():0.0} s on average, {firsts.Max():0.0} at worst; last after {lasts.Average():0.0}, {lasts.Max():0.0} at worst");
        }

        static float Path(Vector3 a, Vector3 b)
        {
            var p = new NavMeshPath(); if (!NavMesh.SamplePosition(a, out var h, 2f, NavMesh.AllAreas) || !NavMesh.CalculatePath(h.position, b, NavMesh.AllAreas, p) || p.status != NavMeshPathStatus.PathComplete) return -1f;
            var d = 0f; for (var i = 1; i < p.corners.Length; i++) d += Vector3.Distance(p.corners[i - 1], p.corners[i]); return d;
        }
    }
}
