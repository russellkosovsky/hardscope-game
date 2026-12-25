using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Two minutes of a bot match through the hand: hits, near misses, blasts, a flash, death, medals, streaks, the nuke and the result. Writes match_timeline.txt.</summary>
    public class ImpactInMatch : Scenario
    {
        public override MatchConfig Config => new() { mode = GameMode.TeamDeathmatch, scene = "MP_Outpost", friendlyBots = 5, enemyBots = 6, difficulty = BotDifficulty.Regular, scoreLimit = 400, timeLimit = 900 };
        static bool Spot(Actor me, out Vector3 at, out float yaw)
        {
            at = default; yaw = 0f; var best = 15f; foreach (var b in BotWorld.Instance.Bots) if (b.IsAlive && b.IsHostileTo(me)) foreach (var l in BotWorld.Instance.Lanes) { var off = Mathf.Abs(Vector3.Distance(l.Position, b.transform.position) - 25f); if (off >= best || Physics.Linecast(l.Position + Vector3.up * 1.6f, b.EyePosition, Layers.SightMask, QueryTriggerInteraction.Ignore)) continue; best = off; at = l.Position; yaw = Quaternion.LookRotation(b.transform.position - l.Position).eulerAngles.y; }
            return best < 15f;
        }
        public override IEnumerator Run(ScenarioRunner t)
        {
            var m = MultiplayerMatch.Current; t.Expect(m, "match started"); if (!m) yield break; var hand = new FeltRecorder(); hand.Begin(); yield return new WaitForSeconds(0.3f);
            Match.Current.RequestSpawn(new Loadout { primary = "carbine", secondary = "p9", perks = { "scavenger" } }); yield return t.Until(() => m.Phase == MatchPhase.Playing, 12f, "play begins"); var me = Local.Actor; if (!me) { t.Fail("no player"); yield break; }
            // Always in the thick of it: whenever nothing has hit the player for a while, off to a spot about 25 m from an enemy.
            var end = Time.time + 120f; var quiet = 0f;
            while (Time.time < end)
            {
                if (!me.IsAlive) quiet = Time.time + 0.5f; else if (Time.time > quiet && Time.time - me.LastDamageTime > 8f && Spot(me, out var at, out var yaw)) { quiet = Time.time + 8f; hand.Note("-- into the open"); Local.Player.Teleport(at, yaw); }
                yield return null;
            }

            // What a match of two minutes may not bring by itself. No enemy hurts the player while it is shown (the spawn protection would end by itself).
            yield return t.Until(() => me.IsAlive && Local.View == Local.Player.Camera, 10f, "alive for the show"); me.DamageFilter = (_, d) => d.Attacker ? 0f : d.Amount; me.Invulnerable = false; hand.Shooting = false; yield return new WaitForSeconds(2f);
            foreach (var type in new[] { DamageType.Fall, DamageType.Melee, DamageType.Fire, DamageType.Electric }) { hand.Note($"-- {type}"); me.ApplyDamage(new DamageInfo { Amount = 12f, Type = type, Point = me.BodyCenter, Direction = Vector3.forward }); yield return new WaitForSeconds(1f); }
            hand.Note("-- a defeat, announced only"); GameEvents.Announce("DEFEAT", "", AnnounceKind.Defeat); yield return new WaitForSeconds(2f);
            foreach (var d in new[] { 3f, 12f, 25f }) { hand.Note($"-- frag at {d:0} m"); Ballistics.Explode(me.EyePosition + Vector3.forward * d, 7f, 0f, null, null); Services.Vfx.Shake(me.EyePosition + Vector3.forward * d, 1f, 28f); yield return new WaitForSeconds(2f); }
            hand.Note("-- flash"); Local.Player.Flash(0.9f, 2.5f); yield return new WaitForSeconds(4f);
            var foe = BotWorld.Instance.Bots.Find(b => b.Team != me.Team); hand.Note("-- mortar strike"); m.Streaks.Use(foe, 1, me.transform.position + Vector3.right * 8f); yield return new WaitForSeconds(8f);
            hand.Note("-- gunship"); m.Streaks.Use(foe, 2, null); yield return new WaitForSeconds(40f);
            hand.Note("-- streak ready"); m.Streaks.Grant(me, 0); yield return new WaitForSeconds(1.5f); hand.Note("-- medal"); GameEvents.RaiseMedal(me, "quickscope", "Quickscope", 50); GameEvents.RaiseMedal(me, "multi3", "Triple kill", 75); yield return new WaitForSeconds(1f);
            hand.Note("-- our nuke"); m.Streaks.Use(me, 3, null); yield return t.Until(() => m.Phase == MatchPhase.Ended, 40f, "match ended: " + m.ResultTitle); yield return new WaitForSeconds(1f); hand.End(); hand.Report(t, "match");
            foreach (var w in new[] { "bullet", "death", "near miss", "blast", "far blast", "fly-by", "flash", "fall", "knife", "burn", "shock", "defeat", "medal", "streak ready", "nuke countdown", "nuke", "victory" }) t.Expect(hand.Felt(w), "felt: " + w);
        }
    }
}
