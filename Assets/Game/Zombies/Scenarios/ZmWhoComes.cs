using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>The White House, part by part, in round 10 with every door open: does the kind come that the part is known for, from a place that makes sense, not before the player's eyes, and does everybody arrive. First the boxes of the sheet against the markers of the map. -hsZones "lawn,tunnel" picks.</summary>
    public class ZmWhoComes : Scenario
    {
        public override MatchConfig Config => ZmKit.Match(ZmKit.WhiteHouse);

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => ZmKit.Mode && ZmKit.Mode.Phase == MatchPhase.Playing, 20, "mode running"); var m = ZmKit.Mode; var h = ZmKit.Hero; h.Invulnerable = true; var n = m.Numbers; t.Expect(n.areas.Length > 10, "the map has its sheet"); if (n.areas.Length == 0) yield break;
            var wrong = new List<string>(); foreach (var p in m.SpawnPoints) { var at = p.Inside + Vector3.up * 0.1f; var zone = n.ZoneAt(at, "nowhere"); if (zone != p.Zone) wrong.Add($"{(p.At ? p.At.name : p.Window.name)} at {at:0.0} is {p.Zone}, the sheet says {zone}"); } t.Expect(wrong.Count == 0, $"{m.SpawnPoints.Count} ways in lie in the part they name"); foreach (var w in wrong) t.Log("   " + w);
            m.SkipTo(10); m.StopAllCoroutines(); m.Undead.ClearAll(); ZmKit.OpenEverything(m); ZmKit.OpenSecretRoom(); yield return new WaitForSeconds(8f); var only = ScenarioRunner.Arg("-hsZones"); var round = typeof(ZombiesMode).GetProperty("Round"); var horde = typeof(ZombiesMode).GetMethod("Horde", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            // One kind may come anywhere in the bad hours (ZmSheet.roams); it belongs nowhere and everywhere then.
            var roams = n.roams.Is != null && n.roams.from <= 10 && (n.roams.to == 0 || n.roams.to >= 10) ? n.roams.Is : null; if (roams != null) t.Log($"a {roams.kind} may come anywhere in this round");
            foreach (var a in n.areas)
            {
                if (only != null && !only.Split(',').Contains(a.zone)) continue; m.StopAllCoroutines(); m.Undead.ClearAll(); m.Gas.Clear(); yield return null;
                // Stand where the dead of this part come out, so it is floor for sure.
                var spots = m.SpawnPoints.Where(p => p.Zone == a.zone).Select(p => p.Inside).ToList(); if (spots.Count == 0) { t.Log($"{a.zone}: no way in of its own"); if (!NavMesh.SamplePosition(a.Rooms[0].center, out var mid, 6f, NavMesh.AllAreas)) continue; spots.Add(mid.position); }
                h.Teleport(spots[spots.Count / 2], 0); yield return new WaitForSeconds(1.2f); t.Expect(m.HeroZone == a.zone, $"{a.zone}: the hero knows where he is ({m.HeroZone})"); round.SetValue(m, 10); m.StartCoroutine((IEnumerator)horde.Invoke(m, null));
                var from = new Dictionary<string, int>(); var kinds = new Dictionary<UndeadKind, int>(); var here = new Dictionary<ZombieActor, float>(); var there = new HashSet<ZombieActor>(); var times = new List<float>(); var start = Time.time; var popped = 0; m.Undead.ResetStats(); var worst = 0f;
                while (Time.time < start + 45f)
                {
                    foreach (var z in m.Undead.Alive.ToList())
                    {
                        if (!z.IsAlive) continue; if (!here.ContainsKey(z))
                        {
                            here[z] = Time.time; kinds[z.Kind] = kinds.GetValueOrDefault(z.Kind) + 1; var p = m.SpawnPoints.OrderBy(q => ((q.Window ? q.Window.transform.position : q.At.position) - z.transform.position).sqrMagnitude).First(); var key = $"{p.Zone}{(p.Only != 0 ? " (walks in)" : p.Window ? " window" : "")}"; from[key] = from.GetValueOrDefault(key) + 1;
                            if (p.Only != 0 && z.State == ZombieActor.Mind.Hunting && (z.transform.position - h.transform.position).magnitude < 5f) popped++;
                        }
                        worst = Mathf.Max(worst, z.StuckFor); var near = (z.transform.position - h.transform.position).magnitude < (z.Kind == UndeadKind.Wailer ? ZmRules.WailFar + 1f : 3f); if (near && Time.time > here[z] + 0.5f) { if (there.Add(z)) times.Add(Time.time - here[z]); if (z.Kind == UndeadKind.Wailer && Time.time < here[z] + 15f) continue; here.Remove(z); there.Remove(z); z.ApplyDamage(new DamageInfo { Amount = 1e7f, Type = DamageType.Fire, Flags = ShotFlags.Ash, Zone = HitZone.Chest, Direction = Vector3.up }); }
                    }
                    yield return null;
                }
                var mix = string.Join(", ", kinds.OrderBy(k => k.Key).Select(k => $"{k.Value} {k.Key}")); t.Log($"{a.zone}: {mix}; from {string.Join(", ", from.Select(k => $"{k.Value} {k.Key}"))}; {times.Count} arrive after {(times.Count > 0 ? times.Average() : 0):0} s on average ({(times.Count > 0 ? times.Max() : 0):0} at worst); pulled back {m.Undead.Requeued}, longest stuck {worst:0.0} s");
                t.Expect(times.Count >= 8, $"{a.zone}: they get there"); t.Expect(popped == 0, $"{a.zone}: nobody appears in front of the player"); t.Expect(kinds.Keys.All(k => k == UndeadKind.Walker || a.Kind != null && k == a.Kind.Is || roams != null && k == roams.Is), $"{a.zone}: nobody who belongs elsewhere"); if (a.Kind != null) t.Expect(kinds.ContainsKey(a.Kind.Is), $"{a.zone}: a {a.who} came"); t.Shot("zone_" + a.zone);
            }
            m.StopAllCoroutines(); m.Undead.ClearAll();
        }
    }
}
