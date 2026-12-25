using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Second review: every mode twice in a row with a full crew and a player who comes back with another class each time, attachments and camos drawn by lot, kills with whatever is in the hand and calls every streak. Looks for what goes wrong between lives and matches; exceptions fail it too.</summary>
    public class ReviewSoak : Scenario
    {
        static MatchConfig With(GameMode mode) => new() { mode = mode, scene = mode == GameMode.Domination ? "MP_Outpost" : "MP_Drydock", friendlyBots = 5, enemyBots = 6, scoreLimit = mode == GameMode.Domination ? 60 : 0, timeLimit = 75, playerTeam = mode == GameMode.TeamDeathmatch ? Team.Bravo : Team.Alpha };
        public override MatchConfig Config => With(GameMode.TeamDeathmatch);
        readonly System.Random _luck = new(7); readonly HashSet<string> _said = new(); int _exceptions, _lives, _changed; string _first;

        T Any<T>(IReadOnlyList<T> of) => of[_luck.Next(of.Count)];
        GunSetup Setup(WeaponDef gun) { string Part(GearSlot s) { var all = Gear.For(gun, s).ToList(); return all.Count == 0 || _luck.NextDouble() < 0.3 ? "" : Any(all).Id; } return new GunSetup { sight = Part(GearSlot.Sight), muzzle = Part(GearSlot.Muzzle), magazine = Part(GearSlot.Magazine), camo = _luck.NextDouble() < 0.7 ? Any(Gear.Camos).Id : "" }; }
        Loadout Class()
        {
            var one = WeaponCatalog.Get(Any(new[] { "carbine", "ak", "smg9", "smg45", "lmg", "longbow", "warden", "reaper", "spx" })); var two = WeaponCatalog.Get(Any(new[] { "p9", "r357", "sawnoff" }));
            return new Loadout { primary = one.id, secondary = two.id, primaryGear = Setup(one), secondaryGear = Setup(two), lethal = Any(new[] { LethalType.Frag, LethalType.Sticky }), tactical = Any(new[] { TacticalType.Flash, TacticalType.Smoke }), perks = { "ghost", "scavenger", "sleight" } };
        }
        void Heard(string text, string stack, LogType type) { if (type is LogType.Exception or LogType.Assert) { _exceptions++; _first ??= text + " " + stack.Split('\n').FirstOrDefault(); } }
        void Wrong(ScenarioRunner t, bool wrong, string what) { if (wrong && _said.Add(what)) t.Fail(what); }

        public override IEnumerator Run(ScenarioRunner t)
        {
            Application.logMessageReceived += Heard; var first = true;
            foreach (var mode in new[] { GameMode.TeamDeathmatch, GameMode.Domination, GameMode.FreeForAll, GameMode.SnipersOnly, GameMode.GunGame })
                for (var round = 0; round < 2; round++)
                {
                    if (!first) yield return ReviewAll.Load(round == 0 ? () => GameSession.Start(With(mode)) : GameSession.Restart); first = false; _said.Clear(); _lives = _changed = 0; yield return Match(t, mode);
                }
            yield return ReviewAll.Load(GameSession.ToMenu); Application.logMessageReceived -= Heard; t.Expect(_exceptions == 0, $"no exception in ten matches ({_exceptions}{(_first == null ? "" : ", first: " + _first)})"); t.Expect(Time.timeScale == 1f, "time runs at its own pace at the end");
        }

        IEnumerator Match(ScenarioRunner t, GameMode mode)
        {
            yield return t.Until(() => MultiplayerMatch.Current, 10f, mode + " exists"); yield return new WaitForSeconds(0.3f); var m = MultiplayerMatch.Current; var worn = Class(); m.RequestSpawn(worn); yield return t.Until(() => m.Phase == MatchPhase.Playing && Local.Player != null, 15f, mode + " is on");
            var p = (PlayerActor)Local.Player; p.Source = new ScriptedInput(); p.Command = default; var was = false; var next = Time.time + 2f; var streak = 0; var begun = Time.time; var asked = -9f; var late = 0f; var guns = p.GunView.GetComponentsInChildren<ViewmodelRig>(true).Length;
            while (m && m.Phase == MatchPhase.Playing && Time.time - begun < 130f)
            {
                yield return null; if (!m || Local.Player == null) break; var alive = p.IsAlive; var ended = !string.IsNullOrEmpty(m.ResultTitle);
                if (alive && !was)
                {
                    _lives++; late = Time.time; var gun = p.CurrentWeapon; var bare = mode is GameMode.GunGame; Wrong(t, !gun, mode + ": a life without a gun"); if (gun && !bare) { var want = mode == GameMode.SnipersOnly && !Arsenal.IsSniper(worn.primary) ? "longbow" : worn.primary; Wrong(t, gun.id != want, $"{mode}: came back with {gun.id}, the class says {want}"); var paint = gun.id == worn.primary ? worn.primaryGear.camo : ""; Wrong(t, (gun.parts?.camo ?? "") != (paint ?? ""), $"{mode}: the paint is not the class's"); }
                    Wrong(t, HudState.Mag != HudState.MagSize && Time.time - begun > 1f, $"{mode}: a new life begins with {HudState.Mag} of {HudState.MagSize} rounds"); Wrong(t, HudState.FlashAmount > 0f, mode + ": a new life begins blinded"); Wrong(t, p.Health < p.MaxHealth, mode + ": a new life begins hurt");
                }
                was = alive; if (!ended) { Wrong(t, alive && Local.View != p.Camera, mode + ": alive, but the picture is another's"); Wrong(t, Mathf.Abs(Time.timeScale - 1f) > 0.01f, $"{mode}: time runs at {Time.timeScale}"); }
                if (alive && HudState.Weapon && HudState.Weapon != p.CurrentWeapon) Wrong(t, true, mode + ": the HUD shows another gun"); var rigs = p.GunView.GetComponentsInChildren<ViewmodelRig>(true).Length; if (rigs > 2) Wrong(t, Time.time - late > 1f, $"{mode}: {rigs} guns in the hands"); guns = Mathf.Max(guns, rigs);
                if (!alive && !ended && Time.time - asked > 5f) { asked = Time.time; if (mode != GameMode.GunGame) { worn = Class(); _changed++; } m.RequestSpawn(worn); }
                if (!alive || Time.time < next || ended) continue; next = Time.time + 1.1f; Actor who = null; foreach (var a in m.Everyone) if (a.IsAlive && a != p && p.IsHostileTo(a) && !a.Invulnerable) { who = a; if (_luck.NextDouble() < 0.4) break; } if (!who) continue; var g = p.CurrentWeapon; if (!g) continue;
                var way = (who.BodyCenter - p.EyePosition).normalized; who.ApplyDamage(new DamageInfo { Amount = 400f, Type = g.weaponClass == WeaponClass.Melee ? DamageType.Melee : DamageType.Bullet, Zone = Any(new[] { HitZone.Head, HitZone.Chest, HitZone.Stomach, HitZone.Leg, HitZone.Arm }), Attacker = p, Weapon = g, Point = who.BodyCenter, Direction = way, Normal = -way, Distance = 20f, ShotId = Time.frameCount });
                for (var i = 0; i < 3; i++) if (m.Streaks.IsReady(p, i)) m.Streaks.Use(p, i, i == 1 ? who.transform.position : null); if (++streak == 6) p.GiveWeapon(Gear.Fit(WeaponCatalog.Get(g.id), Setup(g))); if (streak % 7 == 3) { p.Invulnerable = false; p.ApplyDamage(new DamageInfo { Amount = 1e5f, Type = DamageType.Bullet, Zone = HitZone.Chest, Attacker = who.IsAlive ? who : m.Everyone.First(a => a != p && a.IsAlive), Weapon = g, Point = p.BodyCenter, Direction = -way, Normal = way, Distance = 20f }); }
            }
            t.Expect(m && m.Phase == MatchPhase.Ended, $"{mode} runs to its end ({m?.ResultTitle}, {_lives} lives, {_changed} other classes, {m?.Rules.ScoreOf(Team.Alpha)} to {m?.Rules.ScoreOf(Team.Bravo)}, {Resources.FindObjectsOfTypeAll<WorldWeapon>().Length} guns in the world)"); yield return new WaitForSeconds(0.5f);
        }
    }
}
