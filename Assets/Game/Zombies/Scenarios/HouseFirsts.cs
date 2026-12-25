using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// Everything that happens for the first time in a night, one after the other in front of the real player, and which picture came late because of it: doors, power, each kind of undead, bosses, traps, events, the forge. Then the same night again, -hsNights times, and what the game's memory did.
    ///   python3 -I Tools/app.py play HouseFirsts .swarm/firsts --fixed 0 --seconds 600 -- -hsMap ZM_WhiteHouse -hsScreen 3456x2234 -hsNights 3
    /// -hsCode 0: the game's own code is not compiled beforehand, as it would be at the menu (CodeWarmup).
    /// "work" = processor time of the main thread for that picture, true on a busy Mac too. "clock" = by the clock on the wall, which also has the first compiling of a GPU program and everybody else's work in it: compare with the usual picture beside it.
    /// </summary>
    public class HouseFirsts : Scenario
    {
        public override MatchConfig Config => ZmKit.Real();
        [DllImport("libSystem.dylib")] static extern ulong clock_gettime_nsec_np(int clock); static double Cpu => clock_gettime_nsec_np(16) / 1e6;
        const float Late = 25f;
        class Moment { public string What; public float Work, Clock, Usual; public int Lates, Pictures, Gcs; }
        readonly List<Moment> _all = new(); readonly List<float> _usual = new(); Moment _now; double _cpu, _wall; int _gc;

        /// <summary>Once per picture, from the end of one to the end of the next.</summary>
        void Tick()
        {
            var c = Cpu; var w = Time.realtimeSinceStartupAsDouble; var gc = GC.CollectionCount(0); if (_now != null && _wall > 0)
            {
                var work = (float)(c - _cpu); var clock = (float)(w - _wall) * 1000; _now.Pictures++; _now.Work = Mathf.Max(_now.Work, work); if (clock > _now.Clock) { _now.Clock = clock; } if (work > Late) _now.Lates++; _now.Gcs += gc - _gc;
                _usual.Add(clock); if (_usual.Count > 240) _usual.RemoveAt(0); if (_now.Pictures % 60 == 1) { var s = _usual.OrderBy(x => x).ToArray(); _now.Usual = s[s.Length / 2]; }
            }
            _cpu = c; _wall = w; _gc = gc;
        }
        void Do(string what) { _now = new Moment { What = what, Usual = _now?.Usual ?? 0 }; _all.Add(_now); }

        public override IEnumerator Run(ScenarioRunner t)
        {
            t.Expect(StandInScreen.On, "every picture is drawn (-hsScreen 3456x2234)"); if (!StandInScreen.On) yield break; if (ScenarioRunner.Arg("-hsCode") != "0") CodeWarmup.Finish(); StandInScreen.After += Tick; var nights = int.Parse(ScenarioRunner.Arg("-hsNights", "3")); var mem = new List<long>();
            for (var n = 1; n <= nights; n++)
            {
                if (n > 1) { _now = null; GameSession.Config = ZmKit.Real(); var op = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(ZmKit.Map); yield return op; }
                yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Hero, 60, "a night begins"); yield return new WaitForSeconds(2); _all.Clear(); yield return Night(t, n);
                _now = null; ZombiesMode.Current.Undead.ClearAll(); yield return new WaitForSecondsRealtime(1); GC.Collect(); yield return Resources.UnloadUnusedAssets(); yield return null; var now = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() + UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver(); mem.Add(now); t.Log($"after night {n}: {now >> 20} MB together; {HouseCost.Memory()}; {Counts()}");
            }
            StandInScreen.After -= Tick; if (mem.Count > 2) t.Expect(mem[^1] - mem[1] < 40L << 20, $"nights do not add up: {(mem[^1] - mem[1]) / 1048576f:0} MB more after the last night than after the second");
        }
        static string Counts() => $"{Resources.FindObjectsOfTypeAll<Material>().Length} materials, {Resources.FindObjectsOfTypeAll<Mesh>().Length} meshes, {Resources.FindObjectsOfTypeAll<Texture>().Length} textures, {Resources.FindObjectsOfTypeAll<GameObject>().Length} things, {Resources.FindObjectsOfTypeAll<AudioClip>().Length} sounds";

        static Vector3 Floor(Vector3 p) => NavMesh.SamplePosition(p, out var h, 3, NavMesh.AllAreas) ? h.position : p;
        /// <summary>The player stands at "from" and looks at "to".</summary>
        static void Stand(PlayerActor me, Vector3 from, Vector3 to) { from = Floor(from); me.Teleport(from + Vector3.up * 0.05f, 0); var d = Quaternion.LookRotation(to - (from + Vector3.up * 1.6f)).eulerAngles; me.View.SetAim(d.y, -Mathf.DeltaAngle(0, d.x)); }

        IEnumerator Night(ScenarioRunner t, int n)
        {
            var m = ZombiesMode.Current; var me = (PlayerActor)m.Hero; me.Invulnerable = true; ZmBosses.Quiet = true; m.StopAllCoroutines(); m.Undead.ClearAll(); m.Undead.Pending = 0; m.Refund(500000); m.Player.GiveWeapon(WeaponCatalog.Get("carbine")); Do("nothing"); yield return new WaitForSeconds(4);
            foreach (var g in m.Gates.Where(g => g.Key == ZmGate.Lock.Money).ToList()) { var f = g.transform; Stand(me, f.position + f.forward * 2.6f, f.position + Vector3.up); yield return new WaitForSeconds(0.6f); Do("door " + g.Zones); g.Open(me.transform.position); yield return new WaitForSeconds(2.2f); }
            Do("the power comes on"); m.TurnPowerOn(); yield return new WaitForSeconds(9); foreach (var g in m.Gates.Where(g => !g.IsOpen).ToList()) { Do("door " + g.Zones); g.Open(me.transform.position); yield return new WaitForSeconds(1.5f); } ZmBlastDoor.OpenNow(); yield return new WaitForSeconds(2);
            var start = MapMarker.Find(MarkerType.ZmPlayerSpawn)[0].transform; var at = Floor(start.position); Stand(me, at, at + start.forward * 4 + Vector3.up * 1.4f); m.SkipTo(12); typeof(ZombiesMode).GetProperty("Round").SetValue(m, 12); yield return new WaitForSeconds(1);
            foreach (var kind in new[] { UndeadKind.Walker, UndeadKind.Hound, UndeadKind.Brute, UndeadKind.Detail, UndeadKind.Burster, UndeadKind.Wailer })
            {
                Do("first " + kind); var z = m.Undead.Spawn(kind, m.HealthOf(kind), m.GaitOf(kind)); if (!z) { t.Log("nobody came as " + kind); continue; } z.HuntFrom(Floor(at + start.forward * 5)); yield return new WaitForSeconds(kind == UndeadKind.Wailer ? 6 : 3); if (z && z.IsAlive) { Do(kind + " dies"); z.ApplyDamage(new DamageInfo { Amount = 1e6f, Attacker = me, Weapon = me.CurrentWeapon, Type = DamageType.Bullet, Zone = HitZone.Head, Point = z.BodyCenter, Direction = start.forward, Normal = -start.forward, Force = 60 }); yield return new WaitForSeconds(2.5f); }
            }
            Do("24 at once"); for (var i = 0; i < 24; i++) m.Undead.Spawn(UndeadKind.Walker, 1e5f, UndeadGait.Jog); yield return new WaitForSeconds(5); m.Undead.ClearAll();
            foreach (var id in new[] { "butler", "gardener", "general" }) { var mark = MapMarker.Find(MarkerType.ZmBoss).FirstOrDefault(b => b.id == id); if (!mark) continue; var p = mark.transform.position; Stand(me, p + mark.transform.forward * 7, p + Vector3.up * 1.4f); yield return new WaitForSeconds(1); Do("boss " + id); var boss = ZmBosses.Summon(id, p, mark.transform.rotation); yield return new WaitForSeconds(16); Do(id + " leaves"); if (boss) boss.Withdraw(); yield return new WaitForSeconds(2.5f); if (ZmBosses.Here) yield return new WaitForSeconds(3); m.Undead.ClearAll(); }
            foreach (var trap in Object.FindObjectsByType<ZmTrap>(FindObjectsInactive.Exclude)) { Stand(me, trap.transform.position + trap.transform.forward * 2, trap.Centre + Vector3.up); yield return new WaitForSeconds(0.5f); Do("trap " + trap.name); trap.Interact(me); yield return new WaitForSeconds(5); }
            foreach (var perk in Object.FindObjectsByType<ZmPerkMachine>(FindObjectsInactive.Exclude)) { Stand(me, perk.transform.position + perk.transform.forward * 1.6f, perk.transform.position + Vector3.up); yield return new WaitForSeconds(0.4f); Do("tonic " + perk.name); perk.Interact(me); yield return new WaitForSeconds(3.5f); }
            if (Object.FindAnyObjectByType<ZmForge>() is { } forge) { Stand(me, forge.transform.position + forge.transform.forward * 1.9f, forge.transform.position + Vector3.up); yield return new WaitForSeconds(0.4f); Do("the forge"); forge.Interact(me); yield return new WaitForSeconds(6); forge.Interact(me); yield return new WaitForSeconds(2); }
            { var box = m.Crates.Active; Stand(me, box.transform.position + box.transform.forward * 1.7f, box.transform.position + Vector3.up); yield return new WaitForSeconds(0.4f); Do("the crate"); box.Interact(me); yield return new WaitForSeconds(6); }
            Stand(me, at, at + start.forward * 4 + Vector3.up * 1.4f); foreach (var id in new[] { "blackout", "siege", "whiteout", "dinnerbell" }) { if (m.Events.Find(id) is not { } e) continue; Do("event " + id); m.Events.Begin(e); yield return new WaitForSeconds(5); Do("event " + id + " ends"); m.Events.End(); yield return new WaitForSeconds(3); }
            if (ZmEra.Current) { var lawn = MapMarker.Find(MarkerType.ZmBoss).FirstOrDefault(b => b.id == "general"); if (lawn) Stand(me, lawn.transform.position + Vector3.back * 6, lawn.transform.position + Vector3.up * 3); foreach (var e in new[] { ZmEra.Era.Then, ZmEra.Era.Dawn, ZmEra.Era.Now }) { Do("night of " + e); ZmEra.Current.Go(e, 2); yield return new WaitForSeconds(5); } }
            var walk = MapMarker.Find(MarkerType.ZmPerk).Concat(MapMarker.Find(MarkerType.ZmRiser)).GroupBy(x => x.zone).Select(g => g.First()).ToArray(); foreach (var w in walk) { Do("looks round in " + w.zone); Stand(me, w.transform.position + w.transform.forward * 1.5f, w.transform.position + w.transform.forward * 5 + Vector3.up); for (var i = 0; i < 90; i++) { me.View.SetAim(i * 4, 0); yield return null; } }
            var late = _all.Where(x => x.Work > Late || x.Clock > x.Usual + Late).OrderByDescending(x => x.Work).ToArray(); foreach (var x in late) t.Log($"night {n}: {x.What,-34} | work {x.Work,6:0.0} ms, {x.Lates} pictures over {Late:0} | clock {x.Clock,6:0} ms (usual {x.Usual:0}) | {x.Gcs} collections");
            t.Log($"night {n}: {_all.Count} moments, {late.Length} with a late picture, {_all.Sum(x => x.Lates)} pictures with more than {Late:0} ms of work"); if (n == 1) File.WriteAllBytes(Path.Combine(t.OutDir, "last.jpg"), StandInScreen.Look());
        }
    }
}
