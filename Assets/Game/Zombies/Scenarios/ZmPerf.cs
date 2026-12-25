using System.Collections;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Cost of a full house: 24 sprinters chasing a hero who keeps running, with every door of the map open (-hsMap).</summary>
    public class ZmPerf : Scenario
    {
        public override MatchConfig Config => ZmKit.Match(ZmKit.Map);
        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => ZmKit.Mode && ZmKit.Mode.Phase == MatchPhase.Playing, 8, "mode running"); var m = ZmKit.Mode; var h = ZmKit.Hero; h.Invulnerable = true; ZmKit.OpenEverything(m);
            // The first plain round from 14 on in which the map lets 24 in at once.
            var round = 14; while (round < 30 && (m.Numbers.AtOnce(round) < ZmRules.MaxAlive || m.Numbers.HasRhythm && m.Numbers.SlotOf(round) is not (ZmSlot.Ordinary or ZmSlot.Meaner))) round++; m.SkipTo(round); yield return t.Until(() => m.Undead.Alive.Count >= ZmRules.MaxAlive, 90, $"24 alive (round {round})");
            var watch = System.Diagnostics.Stopwatch.StartNew(); m.Undead.Warm(); t.Log($"a full house of bodies takes {watch.ElapsedMilliseconds} ms to build"); var stage = new GameObject("Stage").transform; var slowest = 0f; var total = 0f;
            foreach (var w in WeaponCatalog.Instance.weapons) { watch.Restart(); ZmGun.Show(w, stage, false); var ms = (float)watch.Elapsed.TotalMilliseconds; total += ms; slowest = Mathf.Max(slowest, ms); } Object.Destroy(stage.gameObject); t.Log($"crate exhibits: {total:0.0} ms for all, slowest {slowest:0.0} ms");
            var spots = MapMarker.Find(MarkerType.ZmPerk).Concat(MapMarker.Find(MarkerType.ZmBarrier)).Select(k => k.transform.position + k.transform.forward * 2f).ToArray(); using var tick = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, UndeadDirector.TickMarkerName, 600); using var main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 600); using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 600);
            var end = Time.time + 25f; var shot = 0; while (Time.time < end) { if (!h.Walking) h.WalkTo(spots[Random.Range(0, spots.Length)]); if (Time.time > end - 18f + shot * 7f && shot < 3) ZmKit.Watch(t, "horde" + shot++, h.transform.position - h.transform.forward * 2.5f, 6f, 1.8f); yield return null; }
            // The mode's own garbage: many ticks inside one frame, measured against a frame without them.
            using var own = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"); yield return null; yield return null; var idle = own.LastValue; for (var k = 0; k < 300; k++) m.Undead.Tick(1e-5f, Time.time); yield return null; t.Log($"garbage per AI tick: {(own.LastValue - idle) / 300f:0} bytes");
            float Mean(ProfilerRecorder r) => r.Count == 0 ? 0 : (float)r.ToArray().Average(s => (double)s.Value); float Worst(ProfilerRecorder r) => r.Count == 0 ? 0 : (float)r.ToArray().OrderBy(s => s.Value).ElementAt((int)(r.Count * 0.98f)).Value;
            t.Log($"24 undead: AI {Mean(tick) / 1e6f:0.00} ms mean, {Worst(tick) / 1e6f:0.00} ms 98%; main thread {Mean(main) / 1e6f:0.0} ms; garbage {Mean(gc) / 1024f:0.0} KB a frame; longest stuck {m.Undead.LongestStuck:0.0}s, requeued {m.Undead.Requeued}"); t.Expect(Worst(tick) / 1e6f < 2.5f, "AI under 2.5 ms"); t.Expect(m.Undead.LongestStuck < 10f, "nobody lost");
        }
    }
}
