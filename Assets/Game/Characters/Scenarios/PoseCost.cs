using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What the code of the bodies costs, without drawing: every LateUpdate of twelve soldiers, many times over, in microseconds per frame, and the memory they ask for in a real frame. Run it on the code before and after a change.</summary>
    public class PoseCost : Scenario
    {
        public override string Scene => "MP_Drydock";
        public override IEnumerator Run(ScenarioRunner t)
        {
            var cam = new GameObject("Eye").AddComponent<Camera>(); cam.transform.SetPositionAndRotation(new Vector3(26, 1.6f, 7), Quaternion.Euler(0, 45, 0)); Local.View = cam; var men = new List<DummyActor>(); var guns = new[] { "carbine", "ak", "spx", "longbow" };
            for (var i = 0; i < 12; i++) { Random.InitState(i); var a = DummyActor.Make("Soldier", new Vector3(26, 0, 7.4f) + Quaternion.Euler(0, 45, 0) * new Vector3(i % 4 * 1.2f - 1.8f, 0, 3 + i / 4 * 1.5f), 45, i, i % 2 == 0 ? Team.Alpha : Team.Bravo); a.Soldier.SetWeapon(WeaponCatalog.Get(guns[i % 4])); a.ResetHealth(1e6f); a.gameObject.AddComponent<Treadmill>(); men.Add(a); }
            yield return new WaitForSeconds(1f); var hit = new DamageInfo { Amount = 30, Zone = HitZone.Chest, Direction = Vector3.forward, Type = DamageType.Bullet };
            using var garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            foreach (var busy in new[] { false, true })
            {
                var times = new List<double>(); long most = 0; var bytes = new List<long>();
                for (var round = 0; round < 180; round++)
                {
                    if (busy && round % 15 == 0) foreach (var a in men) { hit.Point = a.transform.position + Vector3.up * 1.3f; a.Soldier.PlayFire(); a.Soldier.PlayHit(hit); if (round % 30 == 0) a.Soldier.PlayReload(2f); }
                    yield return null; if (round < 120) { if (round < 4) continue; most = System.Math.Max(most, garbage.LastValue); bytes.Add(garbage.LastValue); continue; }
                    var watch = Stopwatch.StartNew(); for (var n = 0; n < 20; n++) foreach (var a in men) a.Soldier.SendMessage("LateUpdate"); times.Add(watch.Elapsed.TotalMilliseconds * 1000 / 20);
                }
                times.Sort(); bytes.Sort(); t.Log($"twelve soldiers, {(busy ? "shooting, reloading and hit" : "walking")}: {times[times.Count / 2]:0} microseconds a frame in their LateUpdate, a tenth below {times[times.Count / 10]:0}; memory in a frame {bytes[bytes.Count / 2]} bytes, {most} at most");
            }
        }
    }
}
