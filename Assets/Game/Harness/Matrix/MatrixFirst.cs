using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Hardscope
{
    /// <summary>
    /// Two more kinds for the plan, both need -hsScreen, so that every picture is really drawn:
    /// first@MP_Drydock: menu, loading and the first two minutes of somebody who has just got the game, in real time (-hsFixed 0). Tools/coldstart.py runs it with an empty shader cache and lists what made it stutter.
    /// tour@MP_Drydock: every gun, effect, killstreak, body and page once, as fast as the Mac can. Tools/warmup.sh records the GPU programs with it.
    /// </summary>
    public partial class Matrix
    {
        delegate void Frame(int n, string what); delegate IntPtr Give();
        [DllImport("libSystem.dylib")] static extern IntPtr dlsym(IntPtr lib, string name);
        static string _doing = ""; Frame _frame; IntPtr _picture; int _seen;
        /// <summary>Tells the watcher inside the measured game (Tools/native/shaderwatch) when each picture begins.</summary>
        void Clock()
        {
            if (_frame != null) return; var f = dlsym(new IntPtr(-2), "hs_frame"); if (f == IntPtr.Zero) return; _frame = Marshal.GetDelegateForFunctionPointer<Frame>(f); _picture = Marshal.GetDelegateForFunctionPointer<Give>(dlsym(new IntPtr(-2), "hs_picture"))();
            StandInScreen.Before += () => GL.IssuePluginEvent(_picture, ++_seen); StandInScreen.After += () => _frame(_seen, (LoadingCard.Up ? "loading" : In(GameSession.MenuScene) ? "menu" : Match.Current?.Phase.ToString() ?? "scene") + " " + _doing);
        }
        void Do(string what) { _doing = what; _t.Log($"{Time.realtimeSinceStartup:0.0} s: {what}"); }

        IEnumerator First(string map, bool all)
        {
            if (!StandInScreen.On) { Bad("needs -hsScreen 3456x2234"); yield break; } Clock(); var zm = map.StartsWith("ZM_"); Do("menu"); yield return Real(all ? 1 : 4);
            if (zm && all) yield return Shop(map); if (zm) { yield return ToMainMenu(); yield return Nights(map); yield return Real(1); yield return Click("Start"); yield return Until(() => In(map) && ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing, 60, "night begins"); }
            else { yield return StartFromMenu(all ? GameMode.Domination : GameMode.TeamDeathmatch, map, 200, 900); yield return Deploy(0, false); }
            var me = Local.Actor as PlayerActor; if (!me || Match.Current == null) { Bad("no match"); yield break; }
            var z = ZombiesMode.Current; var m = MultiplayerMatch.Current; var hands = Take(); if (zm) hands.KeepAway = 5f; var hurt = 0f; me.DamageFilter = (_, d) => { hurt += d.Amount; return all || me.Health - d.Amount < 15f ? 0f : d.Amount; };
            Do("play"); var began = Time.time; if (all) yield return Everything(me, z, m); else yield return Minutes(me, z, m, hands);
            _t.Log($"played {Time.time - began:0} s, {me.Stats.Kills} kills, {me.Stats.Deaths} deaths, {hurt:0} damage, {StandInScreen.Pictures} pictures"); System.IO.File.WriteAllBytes(System.IO.Path.Combine(_t.OutDir, _tag + ".jpg"), StandInScreen.Look());
            if (!all || zm) { Do("back to the menu"); GameSession.ToMenu(); yield return Arrive(); } yield return Real(1); Time.timeScale = 1;
        }

        /// <summary>What only a map with bosses has: its own kinds of undead with what they do and how they fall, every boss with his moves, the four events, the night of 1814 and the morning after.</summary>
        IEnumerator Household(PlayerActor me, ZombiesMode z)
        {
            z.StopAllCoroutines(); z.Undead.ClearAll(); z.Undead.Pending = 0; ZmBosses.Quiet = true; z.TurnPowerOn(); Vector3 Near(int k) => UnityEngine.AI.NavMesh.SamplePosition(me.transform.position + Quaternion.Euler(0, k * 40 - 40, 0) * new Vector3(me.AimDirection.x, 0, me.AimDirection.z).normalized * 5, out var h, 3, UnityEngine.AI.NavMesh.AllAreas) ? h.position : me.transform.position;
            for (var kind = UndeadKind.Detail; kind <= UndeadKind.Wailer; kind++)
            {
                if (z.Numbers.Of(kind) == null) continue; Do("undead " + kind); var some = new List<ZombieActor>(); for (var i = 0; i < 3; i++) { var a = z.Undead.Spawn(kind, 200, UndeadGait.Walk); if (a) { a.HuntFrom(Near(i)); some.Add(a); } } yield return new WaitForSeconds(7);
                foreach (var a in some) if (a && a.IsAlive) { a.ApplyDamage(new DamageInfo { Amount = 9999, Attacker = me, Weapon = me.CurrentWeapon, Type = DamageType.Bullet, Zone = HitZone.Chest, Point = a.BodyCenter, Direction = me.AimDirection, Force = 60 }); yield return new WaitForSeconds(0.8f); } yield return new WaitForSeconds(2);
            }
            foreach (var id in MapMarker.Find(MarkerType.ZmBoss).Select(b => b.id).Distinct().ToArray()) { var b = MapMarker.Find(MarkerType.ZmBoss).First(x => x.id == id).transform; Do("boss " + id); yield return Stand(me, Reach(b.position + b.forward * 6), b.position + Vector3.up * 1.5f); var boss = ZmBosses.Summon(id, b.position, b.rotation); yield return new WaitForSeconds(24); if (boss) boss.Withdraw(); yield return new WaitForSeconds(4); z.Undead.ClearAll(); }
            foreach (var id in new[] { "dinnerbell", "blackout", "siege", "whiteout" }) if (z.Events.Find(id) is { } e) { Do("event " + id); z.Events.Begin(e); yield return new WaitForSeconds(6); z.Events.End(); yield return new WaitForSeconds(2); }
            if (ZmEra.Current) foreach (var era in new[] { ZmEra.Era.Then, ZmEra.Era.Dawn, ZmEra.Era.Now }) { Do("night of " + era); ZmEra.Current.Go(era, 1); foreach (var b in MapMarker.Find(MarkerType.ZmBoss)) { yield return Stand(me, Reach(b.transform.position), b.transform.position + b.transform.forward * 5 + Vector3.up * 2); yield return new WaitForSeconds(1.2f); } }
        }
        static Vector3 Reach(Vector3 p) => UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 4, UnityEngine.AI.NavMesh.AllAreas) ? h.position : p;

        IEnumerator Dies(PlayerActor me, MultiplayerMatch m)
        {
            Do("dies, kill cam"); var by = Actor.All.FirstOrDefault(a => a.IsAlive && a is BotActor && a.IsHostileTo(me)); if (!by) yield break; var keep = me.DamageFilter; me.DamageFilter = null; me.Invulnerable = false;
            me.ApplyDamage(new DamageInfo { Amount = 900, Attacker = by, Weapon = by.CurrentWeapon, Type = DamageType.Bullet, Zone = HitZone.Chest, Point = me.BodyCenter, Direction = (me.BodyCenter - by.EyePosition).normalized, Distance = 20, Force = 40 }); var end = Time.time + 14; while (m && !me.IsAlive && Time.time < end) yield return null; me.DamageFilter = keep; Do("play");
        }

        /// <summary>What a newcomer meets in two minutes. Everything goes through the game's own ways: the hands walk, aim, fire, reload and throw, the bots shoot back.</summary>
        IEnumerator Minutes(PlayerActor me, ZombiesMode z, MultiplayerMatch m, AutoHands hands)
        {
            var length = float.Parse(ScenarioRunner.Arg("-hsPlay", "115")); var t0 = Time.time; var guns = new Queue<string>(z ? new[] { "sawnoff", "smg9", "ak", "arc", "lmg" } : new[] { "smg45", "longbow", "spx", "ak", "r357", "lmg", "gl6" }); var next = 12f; var thrown = 0; var streak = 0; var died = 0; var step = 0;
            while (Time.time - t0 < length && Match.Current is { Phase: MatchPhase.Playing })
            {
                var s = Time.time - t0;
                if (s > next && guns.Count > 0) { next += z ? 18 : 13; var g = guns.Dequeue(); if (WeaponCatalog.Get(g) is { } w) { Do("picks up " + g); me.GiveWeapon(w); } }
                if (s > 9 + thrown * 11) { thrown++; me.RefillAmmo(true); Do("grenades full"); }
                if (m && s > 22 + streak * 24 && streak < 3) { Do("killstreak " + streak); m.Streaks.Grant(me, streak); m.Streaks.Use(me, streak, me.transform.position + me.AimDirection * 25f); streak++; }
                if (m && s > 30 + died * 40 && died < 2 && me.IsAlive) { died++; yield return Dies(me, m); hands.Forget(); }
                if (z && step == 0 && s > 25) { step++; Do("doors and power"); z.Refund(20000); foreach (var g in z.Gates.ToList()) g.Open(me.transform.position); z.TurnPowerOn(); }
                if (z && step == 1 && s > 40) { step++; Do("round 4"); z.SkipTo(4); }
                if (z && step == 2 && s > 55) { step++; Do("a perk and the box"); foreach (var p in Object.FindObjectsByType<ZmPerkMachine>(FindObjectsInactive.Exclude).Take(2)) p.Interact(me); z.Crates.Active.Interact(me); }
                if (z && step >= 3 && step < 7 && s > 60 + (step - 3) * 10) { var p = new[] { ZmPowerUp.DoublePay, ZmPowerUp.Deathblow, ZmPowerUp.Nuke, ZmPowerUp.Barricade }[step - 3]; step++; Do("power-up " + p); z.PowerUps.Collect(p, me.transform.position); }
                yield return null;
            }
        }

        IEnumerator Stand(PlayerActor me, Vector3 at, Vector3 look) { var d = Quaternion.LookRotation(look - (at + Vector3.up * 1.6f)).eulerAngles; me.Teleport(at, d.y); yield return null; me.View.SetAim(d.y, -Mathf.DeltaAngle(0, d.x)); yield return null; }

        /// <summary>Somewhere to stand in front of or behind a pane with a free view of it.</summary>
        static bool Before(GlassPane g, out Vector3 at)
        {
            foreach (var far in new[] { 3f, -3f, 5f, -5f }) if (UnityEngine.AI.NavMesh.SamplePosition(g.Centre + g.Normal * far, out var h, 5f, UnityEngine.AI.NavMesh.AllAreas) && (!Physics.Linecast(h.position + Vector3.up * 1.6f, g.Centre, out var hit, 1 << Layers.Default, QueryTriggerInteraction.Ignore) || (hit.point - g.Centre).magnitude < 0.6f)) { at = h.position; return true; }
            at = default; return false;
        }

        /// <summary>Three panes from 3 m: cracks from bullets, then pieces from a blast.</summary>
        IEnumerator Glass(PlayerActor me)
        {
            Do("glass"); var n = 0; foreach (var g in Object.FindObjectsByType<GlassPane>(FindObjectsInactive.Exclude).Where(g => g.IsAlive && g.Width > 0.5f && g.Height > 0.5f).OrderBy(g => (g.Centre - me.EyePosition).sqrMagnitude).ToArray())
            {
                if (n >= 3) break; if (!g || !!Before(g, out var h)) continue; n++; yield return Stand(me, h, g.Centre); var gun = WeaponCatalog.Get("carbine");
                for (var i = 0; i < 4; i++) { var from = me.EyePosition; Ballistics.Fire(new Shot { Shooter = me, Weapon = gun, Origin = from, Direction = (g.Centre + Random.insideUnitSphere * 0.2f - from).normalized, VisualOrigin = from + Vector3.down * 0.1f, DamageMul = 0.2f, ShotId = Ballistics.NextShotId() }); yield return new WaitForSeconds(0.45f); }
                Ballistics.Explode(g.Centre + g.Normal * 0.5f, 3f, 100f, me, null); yield return new WaitForSeconds(2.4f);
            }
            _t.Log($"glass: {n} panes shot");
        }

        /// <summary>Everything the map is made of: ten places far from each other, all round with a very wide lens, near and coarse models, all tiers; and every flag, machine and gate from close by.</summary>
        IEnumerator Around(PlayerActor me, ZombiesMode z, MultiplayerMatch m)
        {
            Do("round the map"); T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude); if (z) { z.Undead.ClearAll(); z.TurnPowerOn(); }
            var spots = (z ? z.SpawnPoints.Where(p => p.At).Select(p => p.At.position).Concat(All<ZmPerkMachine>().Select(p => p.transform.position + p.transform.forward * 2f)).Concat(z.Gates.Select(g => g.transform.position)) : BotWorld.Instance.Lanes.Concat(BotWorld.Instance.Covers).Select(l => l.Position)).ToList(); var stops = new List<Vector3> { me.transform.position };
            while (stops.Count < 11 && spots.Count > 0) { var far = spots.OrderByDescending(p => stops.Min(q => (p - q).sqrMagnitude)).First(); stops.Add(far); spots.Remove(far); }
            var bias = QualitySettings.lodBias; StandInScreen.Lens = 135; StandInScreen.Turn = 3;
            foreach (var at in stops) for (var side = 0; side < 3; side++) { yield return Stand(me, at, at + new Vector3(0, 1.4f, 0) + Quaternion.Euler(0, side * 120, 0) * Vector3.forward * 5f); for (var i = 0; i < 26; i++) { QualitySettings.lodBias = i < 13 ? 20 : 1; yield return null; } }
            QualitySettings.lodBias = bias; StandInScreen.Lens = 0; var near = (m ? m.Objectives.Select(f => f.Position + Vector3.up * 2f) : All<ZmPerkMachine>().Select(p => p.transform.position + Vector3.up).Concat(All<ZmForge>().Select(p => p.transform.position + Vector3.up)).Concat(z.Barriers.Take(4).Select(b => b.transform.position + Vector3.up))).ToList();
            foreach (var p in near) for (var k = 0; k < 8; k++) if (UnityEngine.AI.NavMesh.SamplePosition(p + Quaternion.Euler(0, k * 45, 0) * Vector3.forward * 4f, out var h, 2.5f, UnityEngine.AI.NavMesh.AllAreas) && !Physics.Linecast(h.position + Vector3.up * 1.6f, p, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) { yield return Stand(me, h.position, p); for (var i = 0; i < 26; i++) yield return null; break; }
            StandInScreen.Turn = int.Parse(ScenarioRunner.Arg("-hsTurn", "0")); _t.Log($"looked round from {stops.Count} places, {near.Count} things from close by");
        }

        /// <summary>For recordings: everything there is, several times over, because the quality tiers take turns.</summary>
        IEnumerator Everything(PlayerActor me, ZombiesMode z, MultiplayerMatch m)
        {
            var lib = Resources.FindObjectsOfTypeAll<VfxLibrary>().First(); var cues = lib.effects.Concat(lib.bursts).Where(e => e).Select(e => e.id).Distinct().ToList(); var guns = WeaponCatalog.Instance.weapons.Where(w => w).ToList(); var surfaces = (SurfaceType[])Enum.GetValues(typeof(SurfaceType)); var zones = new[] { HitZone.Head, HitZone.Chest, HitZone.Leg };
            _t.Log($"tour: {guns.Count} guns, {cues.Count} effects"); var hold = z ? 1.6f : 2.4f; var length = Mathf.Max(guns.Count * hold, cues.Count * 4 * 0.12f) + 4; var t0 = Time.time; int gun = 0, cue = 0, streak = 0, kind = 0, other = 0;
            while (Time.time - t0 < length && Match.Current is { Phase: MatchPhase.Playing })
            {
                var s = Time.time - t0; var eye = me.EyePosition; var see = me.AimDirection; var right = Vector3.Cross(Vector3.up, see).normalized; var spot = Physics.Raycast(eye, see, out var hit, 7f, 1 << Layers.Default, QueryTriggerInteraction.Ignore) ? hit.point - see * 0.6f : eye + see * 6f;
                if (gun < s / hold) { var w = guns[gun % guns.Count]; var set = new GunSetup { camo = gun % 3 == 0 ? "" : Gear.Camos[gun % Gear.Camos.Length].Id }; foreach (GearSlot g in Enum.GetValues(typeof(GearSlot))) { var fits = Gear.For(w, g).ToList(); if (fits.Count > 0) set[g] = fits[gun % fits.Count].Id; } Do("gun " + w.id); me.GiveWeapon(gun % 2 == 0 ? Gear.Fit(w, set) : w, z && gun % 3 == 2); me.RefillAmmo(true); gun++; }
                if (cue < s / 0.12f) { var id = cues[cue % cues.Count]; if (!id.Contains("nuke") || cue > cues.Count * 3) Services.Vfx.Play(id, spot + right * ((cue % 5 - 2) * 0.5f), Quaternion.LookRotation(-see)); Services.Vfx.Impact(surfaces[cue % surfaces.Length], hit.collider ? hit.point + right * (cue % 7 * 0.1f) : spot, hit.collider ? hit.normal : Vector3.up, see); Services.Vfx.Blood(spot, -see, see, zones[cue % 3], cue % 4 == 0); cue++; }
                if (other < s / 2.5f) { other++; if (other % 4 == 1) me.Flash(0.8f, 1.2f); if (other % 4 == 2) me.Heal(1); if (other % 4 == 3) foreach (var g in Object.FindObjectsByType<GlassPane>(FindObjectsInactive.Exclude).OrderBy(g => (g.transform.position - eye).sqrMagnitude).Take(3)) Ballistics.Explode(g.transform.position, 1.5f, 20f, me, null); }
                if (m && streak < 3 && s > 4 + streak * 9) { m.Streaks.Grant(me, streak); m.Streaks.Use(me, streak, me.transform.position + see * 20f); streak++; }
                if (z && s > kind * 1.5f && z.Undead.Alive.Count < 20) { var a = z.Undead.Spawn((UndeadKind)(kind % 3), 60, (UndeadGait)(kind % 3)); if (a) a.HuntFrom(me.transform.position + Quaternion.Euler(0, kind * 47, 0) * Vector3.forward * 6f); kind++; if (kind % 5 == 0) z.PowerUps.Collect((ZmPowerUp)(kind / 5 % 6), me.transform.position); }
                yield return null;
            }
            Do("explosions"); foreach (var id in cues.Where(c => c.StartsWith("explosion/") && !c.Contains("nuke"))) for (var i = 0; i < 4; i++) { Services.Vfx.Explosion(me.EyePosition + me.AimDirection * 6f + Vector3.down, 5f, id); if (i == 0) Ballistics.Explode(me.EyePosition + me.AimDirection * 6f + Vector3.down, 5f, 0f, me, null); yield return new WaitForSeconds(0.45f); }
            if (z && MapMarker.Find(MarkerType.ZmBoss).Count > 0) yield return Household(me, z); var walk = me.Source; me.Source = new Push(); yield return Glass(me); yield return Around(me, z, m); me.Source = walk;
            foreach (var share in new[] { 0.6f, 0.3f, 0.1f }) { me.DamageFilter = null; me.ApplyDamage(new DamageInfo { Amount = Mathf.Max(0, me.Health - me.MaxHealth * share), Type = DamageType.Bullet, Point = me.BodyCenter, Direction = -me.AimDirection }); yield return new WaitForSeconds(2.2f); } me.DamageFilter = (_, _) => 0f; me.Heal(1000);
            if (m) { yield return Dies(me, m); yield return PauseTest(); UiRoot.I.Board.Forced = true; yield return new WaitForSeconds(2.2f); UiRoot.I.Board.Forced = false; m.Streaks.Grant(me, 3); m.Streaks.Use(me, 3, null); Do("the nuke ends the match"); yield return Until(() => MenuHost.I.Showing<EndScreen>(), 60, "end screen"); yield return Real(3); yield return Click("Main menu"); yield return Real(1); yield break; }
            yield return PauseTest(); me.DamageFilter = null; Do("down"); me.ApplyDamage(new DamageInfo { Amount = 9999, Type = DamageType.Melee, Direction = Vector3.forward }); yield return new WaitForSeconds(4); if (z.Phase == MatchPhase.Playing) me.ApplyDamage(new DamageInfo { Amount = 9999, Type = DamageType.Melee, Direction = Vector3.forward }); yield return Until(() => MenuHost.I.Showing<EndScreen>() || !z, 40, "end screen"); yield return Real(3);
        }
    }
}
