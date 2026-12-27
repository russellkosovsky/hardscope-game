using System.Collections;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A match with the real player prefab in it: class pick, countdown, death, kill cam, respawn, streaks, final kill, end screen.</summary>
    public class PlayerInMatch : Scenario
    {
        public override MatchConfig Config => new() { mode = GameMode.TeamDeathmatch, scene = "MP_Outpost", friendlyBots = 5, enemyBots = 6, difficulty = BotDifficulty.Regular, scoreLimit = 110, timeLimit = 600 };
        public override IEnumerator Run(ScenarioRunner t)
        {
            var m = MultiplayerMatch.Current; t.Expect(m, "match started"); if (!m) yield break; t.Expect(m.Phase == MatchPhase.Loading, "waits for a class"); yield return new WaitForSeconds(0.3f); t.Shot("0_class_select", null, 1280, 720);
            Match.Current.RequestSpawn(new Loadout { primary = "longbow", secondary = "p9", perks = { "swift", "steady", "scavenger" } }); yield return null; yield return null; var me = Local.Actor;
            t.Expect(m.Phase == MatchPhase.Warmup && me && me.IsAlive, "picked a class: alive, counting down"); if (!me) yield break; t.Expect(me.CurrentWeapon && me.CurrentWeapon.id == "longbow", "with the rifle that was asked for"); t.Expect(m.Everyone.Count == 12 && m.Everyone.Contains(me), "twelve in the match"); t.Expect(me.Team == Team.Alpha, "on Alpha");
            var from = me.transform.position; yield return new WaitForSeconds(2f); t.Shot("1_countdown", null, 1280, 720); t.Expect((me.transform.position - from).magnitude < 0.3f, "held in place"); Match.Current.RequestSpawn(new Loadout { primary = "carbine", secondary = "p9", perks = { "swift", "scavenger" } }); yield return null; yield return null; t.Expect(me.CurrentWeapon.id == "carbine", "class can change during the countdown");
            yield return t.Until(() => m.Phase == MatchPhase.Playing, 8f, "play begins"); yield return new WaitForSeconds(1.5f); t.Shot("2_play", null, 1280, 720);
            Local.Player.Teleport(BotWorld.Instance.Lanes[BotWorld.Instance.Lanes.Count / 2].Position, 90); var killer = default(KillInfo?); void Dead(Actor a, KillInfo k) => killer = k; me.Died += Dead; yield return t.Until(() => killer != null, 240f, "somebody finds a player who stands still"); me.Died -= Dead; if (killer == null) yield break;
            var at = Time.time; t.Log($"killed by {(killer.Value.Killer ? killer.Value.Killer.DisplayName : "nobody")}"); var cam = false; var replay = m.GetComponent<Replay>(); while (!me.IsAlive && Time.time - at < 11f) { if (replay.Playing && !cam && Time.time - at > 1.6f) { cam = true; t.Shot("3_kill_cam", null, 1280, 720); } yield return null; }
            t.Log($"back after {Time.time - at:0.0} s, kill cam {cam}, respawn clock {HudState.RespawnIn:0.0}"); t.Expect(me.IsAlive && Time.time - at < 6f, "respawned when the kill cam was over"); t.Expect(Local.View && Local.View.enabled && Local.View == Local.Player.Camera, "looking through the player's own eyes again"); t.Expect(me.Invulnerable, "with a second of protection"); yield return new WaitForSeconds(1.3f); t.Expect(!me.Invulnerable, "which wears off");
            m.Streaks.Grant(me, 0); t.Expect(HudState.Streaks[0].Ready, "recon ready on the HUD"); m.Streaks.Use(me, 0, null); yield return null; yield return null; t.Expect(HudState.Recon && !HudState.Streaks[0].Ready, "and running"); m.Streaks.Grant(me, 2); m.Streaks.Use(me, 2, null);
            for (var i = 0; i < 5; i++) { var foe = BotWorld.Instance.Bots.Find(b => b.IsAlive && b.Team == Team.Bravo); if (foe && me.IsAlive) { foe.EndProtection(); foe.ApplyDamage(new DamageInfo { Amount = 500, Attacker = me, Weapon = me.CurrentWeapon, Type = DamageType.Bullet, Zone = HitZone.Head, Distance = 45, Point = foe.BodyCenter, Direction = Vector3.forward, Force = 40 }); } yield return new WaitForSeconds(0.7f); }
            t.Shot("4_multikill", null, 1280, 720); t.Log($"player {me.Stats.Kills} kills, score {me.Stats.Score}, streak on the HUD {HudState.StreakKills}, medals {string.Join(",", m.Medals.Given.Keys)}");
            // By class, not by what is in the hands: whoever has not died yet since the player changed class still carries the old one.
            var guns = new[] { Team.Alpha, Team.Bravo }.Select(side => string.Join(" ", m.Everyone.Where(a => a.Team == side).Select(a => a is BotActor ? m.ClassOf(a).primary : GameSession.Loadout.primary).OrderBy(x => x))).ToArray(); t.Expect(guns[0] == guns[1], $"both sides carry the same guns, the player's included ({guns[0]} against {guns[1]})");
            yield return t.Until(() => replay.Playing && Mathf.Max(m.ScoreOf(Team.Alpha), m.ScoreOf(Team.Bravo)) >= 110, 900f, "final kill"); yield return new WaitForSeconds(1.2f); t.Shot("5_final_kill", null, 1280, 720);
            yield return t.Until(() => m.Phase == MatchPhase.Ended, 20f, "match ended: " + m.ResultTitle); yield return new WaitForSeconds(1.5f); t.Shot("6_end", null, 1280, 720); t.Expect(m.ResultTitle is "VICTORY" or "DEFEAT", "with a result for the player");
        }
    }
}
