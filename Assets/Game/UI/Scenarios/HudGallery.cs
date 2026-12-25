using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>One picture of the HUD per state.  python3 -I Tools/u.py play HudGallery .swarm/hud</summary>
    public class HudGallery : Scenario
    {
        public override string Scene => Stand.Scene;
        public static Camera Cam(Vector3 p, float yaw, float pitch) { var c = new GameObject("View").AddComponent<Camera>(); c.transform.SetPositionAndRotation(p, Quaternion.Euler(pitch, yaw, 0)); c.fieldOfView = 55; c.GetUniversalAdditionalCameraData().renderPostProcessing = true; return c; }

        /// <summary>Whatever the size of the HUD: the word for a good shot stands beside the crosshair and above the horizon, never on whoever is aimed at; announcements stay in the top sixth.</summary>
        static IEnumerator Clear(ScenarioRunner t)
        {
            var root = (RectTransform)HudRoot.I.Canvas.transform; var c = new Vector3[4]; GameEvents.Announce("ENEMY MORTAR STRIKE", "Halvard", AnnounceKind.Bad);
            foreach (var size in new[] { 0.6f, 1f, 1.4f })
            {
                GameSettings.Data.hudScale = size; yield return null; yield return null; GameEvents.RaiseMedal(Local.Actor, "multi3", "TRIPLE KILL", 100); yield return new WaitForSeconds(0.4f); var r = root.rect; var word = (RectTransform)root.Find("Always/Rewards/Rewards"); word.GetWorldCorners(c); var near = root.InverseTransformPoint(c[0]); var far = root.InverseTransformPoint(c[2]).x; var line = (RectTransform)root.Find("Always/Messages/Banner"); line.GetWorldCorners(c); var foot = root.InverseTransformPoint(c[0]).y;
                t.Expect(near.x > 0.1f * r.height && near.y > 0.02f * r.height && far <= r.width * 0.5f && foot > r.height * 0.5f - r.height / 5f * size, $"HUD size {size}: the word from {near.x / r.height:0.000} to {far / r.height:0.000} beside and {near.y / r.height:0.000} above the crosshair, in screen heights; announcement down to {0.5f - foot / r.height:0.000}");
            }
            GameSettings.Data.hudScale = 1; yield return null; yield return null;
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            var cam = Stand.Cam(); var g = new FakeGame(cam); var me = g.Actor; InputHints.Forced = Device.Trackpad; yield return new WaitForSeconds(3f); t.Shot("01_quiet");

            HudState.StreakKills = 4; var s = HudState.Streaks[0]; s.Ready = true; HudState.Streaks[0] = s; HudState.Mag = 7; HudState.TacSprintLeft = 0.4f; HudState.Sliding = true; HudState.TargetIsEnemy = true; HudState.TargetName = "Bristow"; HudState.SpreadDegrees = 4.4f;
            g.Kill(g[7], g[3], HitZone.Chest, g.Sniper); g.Kill(g[2], g[8], HitZone.Chest, null, DamageType.Explosion); g.Kill(g[9], g[9], HitZone.Chest, null, DamageType.Fall); g.Kill(me, g[7], HitZone.Head, g.Rifle, assist: g[2]); GameEvents.RaiseShot(new ShotEvent { Shooter = g[8] }); GameEvents.RaiseShot(new ShotEvent { Shooter = g[10] });
            g.Hit(me, g[7], HitZone.Head, true); GameEvents.RaiseScore(me, 100, "Bristow"); GameEvents.RaiseMedal(me, "quickscope", "Quickscope", 50); GameEvents.RaiseMedal(me, "multi3", "Triple kill", 75); GameEvents.RaiseMedal(me, "headshot", "Headshot", 25); GameEvents.RaiseScore(me, 150, "Bristow");
            yield return new WaitForSeconds(0.05f); t.Shot("02_hit_first_frames"); yield return new WaitForSeconds(0.45f); g.Hit(me, g[8], HitZone.Chest, false); yield return new WaitForSeconds(0.034f); t.Shot("03_action"); yield return Clear(t); yield return new WaitForSeconds(0.6f); t.Shot("03b_action", w: 1280, h: 800);

            HudState.Sliding = false; HudState.TargetIsEnemy = false; HudState.TargetName = null; HudState.TacSprintLeft = 1; HudState.Health = 30; HudState.Reloading = true; HudState.ReloadProgress = 0.55f; HudState.Recon = true; g.Hit(g[7], me, HitZone.Chest, false, 40); g.Hit(g[10], me, HitZone.Chest, false, 30); HudState.Prompt = "Pick up Longbow .338"; HudState.PromptHold = 0.65f;
            GameEvents.Announce("Recon online", "Enemies are on your map", AnnounceKind.Streak); yield return new WaitForSeconds(0.4f); t.Shot("04_hurt"); HudState.Health = 8; yield return new WaitForSeconds(1.2f); t.Shot("05_near_death"); HudState.Health = 100; HudState.Reloading = false; HudState.Prompt = null; HudState.PromptHold = 0;

            g.Mode = GameMode.Domination; g.ModeName = "Domination"; g.ScoreLimit = 200; g.A = 121; g.B = 164; g.TimeLeft = 27; HudState.Mag = 0; HudState.Reserve = 60;
            g.Flags.Add(new FakeGame.Flag { Label = "A", Position = Stand.At(-7, 0, 14), Owner = Team.Alpha, Progress = 1 }); g.Flags.Add(new FakeGame.Flag { Label = "B", Position = Stand.At(3, 0, 6), Owner = Team.None, Capturing = Team.Alpha, Progress = 0.6f }); g.Flags.Add(new FakeGame.Flag { Label = "C", Position = Stand.At(30, 0, -30), Owner = Team.Bravo, Progress = 1 });
            yield return new WaitForSeconds(3); t.Shot("06_domination"); t.Shot("06_wide", w: 2560, h: 1080); g.Flags.Clear(); g.Mode = GameMode.TeamDeathmatch;

            FakeGame.Arm(g.Sniper, 4, 25); HudState.ScopeOverlay = true; HudState.AdsProgress = 1; HudState.BreathLeft = 0.6f; yield return new WaitForSeconds(0.9f); g.Hit(me, g[9], HitZone.Chest, true); GameEvents.RaiseScore(me, 100, "Renko"); GameEvents.RaiseMedal(me, "longshot", "Longshot", 50); yield return new WaitForSeconds(0.2f); t.Shot("07_scoped"); HudState.ScopeOverlay = false; HudState.AdsProgress = 0;

            HudState.Alive = false; HudState.Health = 0; HudState.RespawnIn = 1.6f; HudState.LastDeath = new KillInfo { Killer = g[8], Victim = me, Final = new DamageInfo { Weapon = g.Sniper, Zone = HitZone.Head, Distance = 62 } }; yield return new WaitForSeconds(1.2f); t.Shot("08_death"); HudState.Alive = true; HudState.Health = 100; HudState.LastDeath = null;
            g.Phase = MatchPhase.Warmup; g.TimeLeft = 2.7f; yield return new WaitForSeconds(0.4f); t.Shot("09_countdown"); g.Phase = MatchPhase.Playing;
            g.ResultTitle = "VICTORY"; GameEvents.Announce("VICTORY", "Team Deathmatch", AnnounceKind.Victory); yield return new WaitForSeconds(0.6f); t.Shot("10b_result"); yield return new WaitForSeconds(3f);
            HudState.FlashAmount = 0.6f; yield return null; t.Shot("10_flash"); HudState.FlashAmount = 0;

            // Zombies
            g.Mode = GameMode.Zombies; HudState.Zombies = true; HudState.Streaks.Clear(); FakeGame.Arm(g.Rifle, 24, 180); cam.transform.SetPositionAndRotation(Stand.At(2, 1.7f, 2), Stand.Look(150, 8)); HudState.Points = 500; HudState.Round = 1; yield return new WaitForSeconds(1.35f); t.Shot("20_round_one"); yield return new WaitForSeconds(4);
            HudState.Perks.AddRange(new[] { "ironhide", "quickhands" }); for (var r = 2; r <= 7; r++) { HudState.Round = r; yield return null; } yield return new WaitForSeconds(2.2f); t.Shot("21_tally_drawing"); yield return new WaitForSeconds(3);
            HudState.Perks.AddRange(new[] { "hairtrigger", "secondwind", "fleetfoot", "deadeye" }); HudState.PowerUps.Add(new HudState.ActivePowerUp { Id = "deathblow", Title = "Deathblow", Left = 21, Duration = 30 }); HudState.PowerUps.Add(new HudState.ActivePowerUp { Id = "doublepay", Title = "Double Pay", Left = 8, Duration = 30 }); HudState.Prompt = "Open the dining hall, 1250 points"; HudState.Points = 12840;
            foreach (var p in new[] { 10, 10, 60, 100, -950 }) { GameEvents.RaiseScore(me, p, "Hit"); yield return new WaitForSeconds(0.09f); } HudState.Upgraded = true; GameEvents.Announce("Resupply", "", AnnounceKind.Good); yield return new WaitForSeconds(0.3f); t.Shot("22_zombies"); t.Shot("22_zombies_1440", w: 2560, h: 1440);
            HudState.Round = 27; HudState.PowerUps.Clear(); HudState.Prompt = null; HudState.Health = 20; HudState.DownedLeft = 6.2f; yield return new WaitForSeconds(4); t.Shot("23_downed");
            t.Log($"canvas units {((RectTransform)HudRoot.I.Canvas.transform).rect.size}"); HudState.Clear();
        }
    }

    /// <summary>The HUD over the brightest ground there is: what is readable here is readable anywhere.  python3 -I Tools/u.py play HudOnSand .swarm/sand</summary>
    public class HudOnSand : Scenario
    {
        public override string Scene => "MP_Outpost";
        public override IEnumerator Run(ScenarioRunner t)
        {
            var spot = MapMarker.Find(MarkerType.SpawnAlpha)[0].transform; var g = new FakeGame(HudGallery.Cam(spot.position + Vector3.up * 1.65f, spot.eulerAngles.y, 16)); var me = g.Actor; g.Mode = GameMode.Domination; g.ScoreLimit = 200; InputHints.Forced = Device.Trackpad;
            for (var i = 0; i < 3; i++) g.Flags.Add(new FakeGame.Flag { Label = "ABC"[i].ToString(), Position = spot.position + Quaternion.Euler(0, 50 * i - 30, 0) * spot.forward * (12 + 9 * i), Owner = (Team)i, Progress = 1 }); yield return new WaitForSeconds(2.5f); t.Shot("quiet");
            HudState.StreakKills = 5; for (var i = 0; i < 2; i++) { var s = HudState.Streaks[i]; s.Ready = true; HudState.Streaks[i] = s; } HudState.TacSprintLeft = 0.5f; HudState.Mag = 7; HudState.SpreadDegrees = 3.4f; g.Kill(g[7], g[3], HitZone.Chest, g.Sniper); g.Kill(g[2], g[8], HitZone.Chest, null, DamageType.Explosion); g.Kill(me, g[7], HitZone.Head, g.Rifle, assist: g[2]);
            g.Hit(me, g[7], HitZone.Head, false); GameEvents.RaiseScore(me, 100, "Bristow"); GameEvents.RaiseMedal(me, "quickscope", "Quickscope", 50); GameEvents.RaiseMedal(me, "headshot", "Headshot", 25); GameEvents.Announce("They took C", null, AnnounceKind.Bad); g.Hit(g[8], me, HitZone.Chest, false, 20); yield return new WaitForSeconds(0.55f); t.Shot("busy"); t.Shot("busy_1280", w: 1280, h: 800);
            InputHints.Forced = Device.Gamepad; yield return new WaitForSeconds(0.2f); t.Shot("gamepad"); InputHints.Forced = Device.Trackpad; FakeGame.Arm(g.Sniper, 4, 25); HudState.ScopeOverlay = true; HudState.AdsProgress = 1; HudState.BreathLeft = 0.6f; yield return new WaitForSeconds(1.2f); t.Shot("scoped"); HudState.Clear();
        }
    }
}
