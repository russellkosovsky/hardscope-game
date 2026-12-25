using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Who allocates every frame? Switches off one kind of component at a time and sees how much less garbage a frame makes. -hsGun lmg: with this gun.</summary>
    public class GarbageHunt : Scenario
    {
        public override string Scene => "Dev_Range";
        public override IEnumerator Run(ScenarioRunner t)
        {
            var p = ScriptedInput.Enter(out var h, new Vector3(-6, 0, 0), 0); if (ScenarioRunner.Arg("-hsGun") is { } gun) p.Spawn(new Vector3(-6, 0, 0), 0, new Loadout { primary = gun }); yield return new WaitForSeconds(2f);
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"); var sizes = new List<long>(256); double mean = 0;
            // Medians: a stray large frame says nothing about what happens every frame.
            IEnumerator Measure() { sizes.Clear(); for (var k = 0; k < 10; k++) yield return null; for (var k = 0; k < 60; k++) { yield return null; sizes.Add(gc.LastValue); } sizes.Sort(); mean = sizes[30]; }
            foreach (var busy in new[] { false, true })
            {
                h.Rest(); if (busy) { p.Modifiers.InfiniteAmmo = true; h.Fire = true; h.Move = Vector2.right * 0.2f; }
                yield return Measure(); var all = mean; t.Log($"{(busy ? "firing" : "standing")}: {all:0} bytes in a typical frame");
                foreach (var group in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude).Where(m => m.enabled && m is not ScenarioRunner && m is not PlayerActor && (m.GetType().Namespace ?? "").StartsWith("Hardscope")).GroupBy(m => m.GetType()).ToArray())
                {
                    var list = group.Where(m => m).ToArray(); foreach (var m in list) m.enabled = false; yield return Measure(); foreach (var m in list) if (m) m.enabled = true;
                    if (all - mean >= 8) t.Log($"  without {group.Key.Name} ({group.Key.Assembly.GetName().Name}, {list.Length}): {mean:0}, so it makes about {all - mean:0}");
                }
                yield return Measure(); t.Log($"  again with everything: {mean:0}");
            }
        }
    }
}
