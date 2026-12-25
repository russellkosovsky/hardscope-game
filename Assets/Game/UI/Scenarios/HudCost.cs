using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// What the interface costs while the player turns, fires and is told things: under 0.4 ms of CPU, and no garbage in any steady state. Garbage is read from the profiler's own counter as the
    /// difference between frames with the interface and frames without it; a control run proves the counter sees what it should. (GC.GetAllocatedBytesForCurrentThread is always 0 on this runtime.)
    /// </summary>
    public class HudCost : Scenario
    {
        public override string Scene => Stand.Scene;
        static byte[] _waste; readonly List<long> _sizes = new(128); long _typical;
        public override IEnumerator Run(ScenarioRunner t)
        {
            var cam = Stand.Cam(); var g = new FakeGame(cam); g.Mode = GameMode.Domination; foreach (var l in new[] { "A", "B", "C" }) g.Flags.Add(new FakeGame.Flag { Label = l, Position = Stand.At(l[0] * 7 - 460, 0, 9), Owner = Team.Alpha, Progress = 1 }); yield return new WaitForSeconds(1.5f);
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"); var step = 0;
            void Play() { step++; cam.transform.rotation = Quaternion.Euler(3, step * 0.9f, 0); HudState.SpreadDegrees = 2 + Mathf.PingPong(step * 0.1f, 3); HudState.TacSprintLeft = Mathf.PingPong(step * 0.01f, 1); g.TimeLeft -= Time.deltaTime; }
            // The median of 80 frames: a stray collection or log line says nothing about every frame.
            IEnumerator Typical(Action each) { _sizes.Clear(); for (var i = 0; i < 90; i++) { each(); yield return null; if (i >= 10) _sizes.Add(gc.LastValue); } _sizes.Sort(); _typical = _sizes[40]; }
            var sees = false; IEnumerator Compare(string what, Action each)
            {
                if (!sees) yield break;
                yield return Typical(each); var with = _typical; UiRoot.I.gameObject.SetActive(false); yield return Typical(each); var without = _typical; UiRoot.I.gameObject.SetActive(true); yield return null; t.Log($"{what}: {with} bytes in a typical frame with the interface, {without} without"); t.Expect(with - without <= 0, $"no garbage from the interface: {what}");
            }
            UiRoot.I.gameObject.SetActive(false); yield return Typical(Play); var quiet = _typical; yield return Typical(() => { Play(); _waste = new byte[1000]; }); UiRoot.I.gameObject.SetActive(true); sees = gc.Valid && _typical - quiet >= 1000; if (Application.isEditor) t.Expect(sees, $"the meter sees 1000 wasted bytes ({_typical - quiet})"); else if (!sees) t.Log("a finished game has no meter for garbage: that half of this part needs Tools/u.py");
            yield return Compare("turning", Play); yield return Compare("firing", () => { Play(); HudState.Mag = 12 + step / 5 % 18; });
            yield return Compare("a headshot every second", () => { Play(); if (step % 60 != 0) return; g.Hit(g.Actor, g[7], HitZone.Head, true); g.Kill(g.Actor, g[7], HitZone.Head, g.Rifle); GameEvents.RaiseScore(g.Actor, 100, "KILL"); GameEvents.RaiseMedal(g.Actor, "headshot", "HEADSHOT", 50); });
            var left = g.TimeLeft; yield return Compare("the last ten seconds", () => { Play(); g.TimeLeft = 1 + Mathf.PingPong(step * 0.05f, 8); }); g.TimeLeft = left;
            HudState.Mag = 4; HudState.StreakKills = 5; for (var i = 0; i < 2; i++) { var s = HudState.Streaks[i]; s.Ready = true; HudState.Streaks[i] = s; } yield return Compare("reload hint and two streaks ready", Play); HudState.Mag = 30; HudState.Prompt = "Pick up Longbow .338"; yield return Compare("holding use", () => { Play(); HudState.PromptHold = Mathf.PingPong(step * 0.03f, 1); }); HudState.Prompt = null; HudState.PromptHold = 0;
            HudState.Health = 20; HudState.ScopeOverlay = true; HudState.AdsProgress = 1; yield return Compare("scoped and hurt", () => { Play(); HudState.BreathLeft = Mathf.PingPong(step * 0.01f, 1); }); HudState.ScopeOverlay = false; HudState.AdsProgress = 0; HudState.Health = 100;
            HudState.Alive = false; HudState.LastDeath = new KillInfo { Killer = g[8], Victim = g.Actor, Final = new DamageInfo { Weapon = g.Sniper, Distance = 62 } }; HudState.RespawnIn = 2.5f; yield return Compare("dead", Play); HudState.Alive = true; HudState.LastDeath = null;
            g.Mode = GameMode.Zombies; HudState.Zombies = true; HudState.Round = 7; HudState.Points = 4200; HudState.Perks.AddRange(new[] { "ironhide", "quickhands" }); yield return new WaitForSeconds(6); yield return Compare("Zombies", () => { Play(); if (HudState.PowerUps.Count == 0) HudState.PowerUps.Add(new HudState.ActivePowerUp { Id = "deathblow", Title = "Deathblow", Duration = 30 }); var p = HudState.PowerUps[0]; p.Left = 10 + Mathf.PingPong(step * 0.1f, 10); HudState.PowerUps[0] = p; }); HudState.Zombies = false; HudState.PowerUps.Clear(); g.Mode = GameMode.Domination;

            // Time: one more HUD update and canvas rebuild per frame, on the clock.
            var watch = new System.Diagnostics.Stopwatch(); const int frames = 300; for (var i = 0; i < frames; i++)
            {
                Play(); HudState.Mag = 30 - i / 5 % 30; if (i % 5 == 0) GameEvents.RaiseShot(new ShotEvent { Shooter = g[7 + i % 4] }); if (i % 20 == 0) g.Hit(g.Actor, g[8], HitZone.Chest, false); if (i >= 50) watch.Start(); HudRoot.I.SendMessage("Update"); Canvas.ForceUpdateCanvases(); watch.Stop(); yield return null;
            }
            var ms = watch.Elapsed.TotalMilliseconds / (frames - 50); t.Log($"whole HUD with mesh rebuilds {ms:0.000} ms ({(Application.isEditor ? "editor, unoptimised" : "finished game")})"); t.Expect(ms < 0.4, "HUD under 0.4 ms per frame"); HudState.Clear();
        }
    }
}
