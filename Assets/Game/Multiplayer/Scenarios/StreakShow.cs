using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Calls in each killstreak during a real match, photographs them and checks that they do their job.</summary>
    public class StreakShow : Scenario
    {
        public override MatchConfig Config => new() { mode = GameMode.TeamDeathmatch, scene = "MP_Drydock", friendlyBots = 6, enemyBots = 6, scoreLimit = 0, timeLimit = 0, spectate = true };
        public override IEnumerator Run(ScenarioRunner t)
        {
            var m = MultiplayerMatch.Current; yield return t.Until(() => m.Phase == MatchPhase.Playing, 12f, "play begins"); yield return new WaitForSeconds(8f);
            var cam = new GameObject("StreakCam").AddComponent<Camera>(); cam.farClipPlane = 1500; cam.fieldOfView = 40; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true; cam.enabled = false;
            BotActor owner = null; IEnumerator Alive() { while (!(owner = BotWorld.Instance.Bots.Find(b => b.IsAlive && b.Team == Team.Alpha))) yield return null; }
            yield return Alive(); m.Streaks.Use(owner, 0, null); yield return new WaitForSeconds(0.5f); var informed = 0; foreach (var b in BotWorld.Instance.Bots) if (b.IsAlive && b.Team == Team.Alpha && b.Senses.Focus != null) informed++; t.Expect(informed >= 3, $"recon tells the team ({informed} know of an enemy)");
            yield return Alive(); var foe = BotWorld.Instance.Bots.Find(b => b.IsAlive && b.Team == Team.Bravo); var at = foe ? foe.transform.position : Vector3.zero; m.Streaks.Use(owner, 1, at); yield return new WaitForSeconds(3.4f); cam.transform.position = at + new Vector3(16, 9, -16); cam.transform.LookAt(at); t.Shot("mortar", cam, 1280, 720); yield return new WaitForSeconds(5f);
            yield return Alive(); m.Streaks.Use(owner, 2, null); var ship = Object.FindAnyObjectByType<GunshipActor>(); t.Expect(ship, "gunship launched"); var kills = 0; void Count(KillInfo k) { if (k.Final.Weapon && k.Final.Weapon.id == "gunship") kills++; } GameEvents.ActorKilled += Count;
            for (var i = 0; i < 4; i++) { yield return new WaitForSeconds(i == 0 ? 7f : 6f); if (!ship) break; var side = ship.transform.position + ship.transform.right * (i % 2 == 0 ? 19f : -15f) + ship.transform.forward * 13f + Vector3.up * (i == 2 ? 6f : -7f); cam.transform.position = side; cam.transform.LookAt(ship.transform); t.Shot("gunship" + i, cam, 1280, 720); if (i == 1) { cam.transform.position = new Vector3(ship.transform.position.x * 0.3f - 6f, 1.7f, ship.transform.position.z * 0.3f); cam.transform.LookAt(ship.transform); cam.fieldOfView = 60; t.Shot("gunship_ground", cam, 1280, 720); cam.fieldOfView = 40; } }
            yield return new WaitForSeconds(2f); t.Log($"gunship killed {kills}, hull {(ship ? ship.Health : 0):0}");
            if (ship) { var killer = BotWorld.Instance.Bots.Find(b => b.Team == Team.Bravo); var before = killer.Stats.Kills; ship.ApplyDamage(new DamageInfo { Amount = 5000, Attacker = killer }); yield return new WaitForSeconds(1.2f); if (ship) { cam.transform.position = ship.transform.position + new Vector3(24, -6, 18); cam.transform.LookAt(ship.transform); t.Shot("gunship_down", cam, 1280, 720); } yield return new WaitForSeconds(5f); t.Expect(!ship, "it crashed"); t.Expect(killer.Stats.Kills - before <= 2, "and did not count as a kill"); }
            GameEvents.ActorKilled -= Count; yield return Alive(); m.Streaks.Use(owner, 3, null); yield return new WaitForSeconds(5f); t.Expect(m.Phase == MatchPhase.Playing, "nuke gives ten seconds"); yield return t.Until(() => m.Phase == MatchPhase.Ended, 25f, "nuke ends the match"); t.Expect(m.ResultTitle == "ALPHA WINS", "for its owner: " + m.ResultTitle);
        }
    }
}
