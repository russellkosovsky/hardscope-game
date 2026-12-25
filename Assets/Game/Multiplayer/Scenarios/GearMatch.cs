using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Attachments in a real match: class, death, kill cam, respawn, a bot with parts, and the modes that take them off.</summary>
    public class GearMatch : Scenario
    {
        public override MatchConfig Config => new() { mode = GameMode.TeamDeathmatch, scene = "MP_Drydock", friendlyBots = 1, enemyBots = 3, difficulty = BotDifficulty.Recruit, scoreLimit = 75 };
        public override IEnumerator Run(ScenarioRunner t)
        {
            var mine = new Loadout { primary = "carbine", secondary = "p9", primaryGear = new GunSetup { sight = "holo", muzzle = "suppressor", magazine = "extended" }, secondaryGear = new GunSetup { muzzle = "brake" } }; var shots = new List<ShotEvent>(); void Heard(ShotEvent e) => shots.Add(e);
            yield return t.Until(() => MultiplayerMatch.Current, 10f, "a match"); yield return new WaitForSeconds(0.4f); Match.Current.RequestSpawn(mine); yield return t.Until(() => Match.Current.Phase == MatchPhase.Playing && Local.Player != null, 15f, "play"); var m = MultiplayerMatch.Current; var me = Local.Actor; me.Invulnerable = true; GameEvents.ShotFired += Heard;
            bool Kept() => me.CurrentWeapon is { } w && w.id == "carbine" && w.quiet && w.parts.sight == "holo" && HudState.MagSize == 45; t.Expect(Kept(), $"spawned with the parts of the class ({HudState.MagSize} rounds)"); yield return new WaitForSeconds(1.2f); t.Shot("1_mine");

            var bot = m.Everyone.OfType<BotActor>().First(b => b.IsAlive && b.IsHostileTo(me)); bot.Invulnerable = true; bot.Loadout = bot.Loadout.Clone(); bot.Loadout.primary = "ak"; bot.Loadout.primaryGear = new GunSetup { sight = "3x", muzzle = "suppressor", magazine = "extended" }; bot.Spawn(bot.transform.position, 0, bot.Loadout, 0f); bot.Invulnerable = true;
            t.Expect(bot.CurrentWeapon.quiet && bot.Gun.Mag == 45, $"a bot carries the parts of its class ({bot.Gun.Mag} rounds)"); var until = Time.time + 25f; while (!shots.Any(s => s.Shooter == bot) && Time.time < until) { bot.Senses.Reset(); yield return new WaitForSeconds(0.5f); }
            var his = shots.Where(s => s.Shooter == bot).ToList(); if (his.Count > 0) t.Expect(his.All(s => (s.Flags & ShotFlags.Suppressed) != 0), $"{his.Count} quiet shots of the bot"); else t.Log("the bot found nobody to shoot at");

            me.Invulnerable = false; me.ApplyDamage(new DamageInfo { Amount = 1e6f, Type = DamageType.Bullet, Attacker = bot, Weapon = bot.CurrentWeapon, Point = me.BodyCenter, Direction = bot.transform.forward, Normal = -bot.transform.forward, Zone = HitZone.Chest }); yield return new WaitForSeconds(2.2f); t.Shot("2_killcam"); t.Expect(HudState.LastDeath is { } k && k.Final.Weapon.id == "ak" && k.Final.Weapon.quiet, "killed by the gun with its parts");
            yield return t.Until(() => me.IsAlive, 20f, "respawn"); me.Invulnerable = true; yield return null; yield return null; t.Expect(Kept(), "parts are still there after dying"); GameEvents.ShotFired -= Heard;

            var snipe = new SnipersOnly(); var bow = snipe.Fit(me, new Loadout { primary = "longbow", primaryGear = new GunSetup { sight = "holo", muzzle = "brake", magazine = "extended" } }); t.Expect(bow.primaryGear.sight == "" && bow.primaryGear.muzzle == "brake" && bow.primaryGear.magazine == "extended", "Snipers Only keeps muzzle and magazine"); t.Expect(snipe.Fit(me, mine).primaryGear.Bare && mine.primaryGear.muzzle == "suppressor", "and hands out a plain Longbow to everyone else");
            var ladder = new GunGame(); ladder.Bind(m); ladder.Begin(); t.Expect(ladder.Fit(me, mine).primaryGear.Bare, "Gun Game: guns as they come");
        }
    }
}
