using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Profiling;

namespace Hardscope
{
    /// <summary>Counts what bots and match allocate while a real match runs, by stepping their updates by hand. Quiet frames must allocate nothing; shots, deaths and spawns may, but rarely and little.</summary>
    public class BotsGarbage : Scenario
    {
        public override MatchConfig Config => new() { mode = GameMode.Domination, scene = "MP_Outpost", friendlyBots = 6, enemyBots = 6, scoreLimit = 0, timeLimit = 0, spectate = true };
        sealed class Step { public string Name; public Action Run; public int Quiet, Dirty, Worst, Busy, BusyBlocks; public double Ms; }

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => Match.Current is { Phase: MatchPhase.Playing }, 15f, "a match is running"); yield return new WaitForSeconds(10f);
            var m = MultiplayerMatch.Current; var steps = new List<Step>(); void Take(MonoBehaviour b, string method) { b.enabled = false; steps.Add(new Step { Name = b.GetType().Name + "." + method, Run = (Action)Delegate.CreateDelegate(typeof(Action), b, b.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)) }); }
            Take(m, "Update"); Take(m.Streaks, "Update"); Take(BotWorld.Instance, "Update"); Take(m.GetComponent<Replay>(), "LateUpdate");
            var events = 0; void Shot(ShotEvent e) => events++; void Kill(KillInfo k) => events++; void Hurt(DamageEvent e) => events++; void Medal(MedalEvent e) => events++; void Say(AnnounceEvent e) => events++; GameEvents.ShotFired += Shot; GameEvents.ActorKilled += Kill; GameEvents.ActorDamaged += Hurt; GameEvents.MedalEarned += Medal; GameEvents.Announced += Say;
            var gc = Recorder.Get("GC.Alloc"); gc.enabled = false; gc.FilterToCurrentThread(); var clock = new System.Diagnostics.Stopwatch(); var alive = 0;
            for (var f = 0; f < 3600; f++)
            {
                var count = 0; foreach (var b in BotWorld.Instance.Bots) if (b.IsAlive) count++; var spawned = count > alive; alive = count;
                foreach (var s in steps)
                {
                    events = 0; clock.Restart(); gc.enabled = true; s.Run(); gc.enabled = false; clock.Stop(); s.Ms += clock.Elapsed.TotalMilliseconds; var blocks = gc.sampleBlockCount;
                    if (events > 0 || spawned) { s.Busy++; s.BusyBlocks += blocks; continue; }
                    s.Quiet++; if (blocks > 0) { s.Dirty++; s.Worst = Mathf.Max(s.Worst, blocks); }
                }
                yield return null;
            }
            gc.CollectFromAllThreads(); GameEvents.ShotFired -= Shot; GameEvents.ActorKilled -= Kill; GameEvents.ActorDamaged -= Hurt; GameEvents.MedalEarned -= Medal; GameEvents.Announced -= Say;
            foreach (var s in steps) t.Log($"{s.Name}: {s.Ms / (s.Quiet + s.Busy):0.000} ms a frame; quiet frames that allocated {s.Dirty} of {s.Quiet} (worst {s.Worst} blocks); busy frames {(s.Busy > 0 ? (float)s.BusyBlocks / s.Busy : 0):0.0} blocks each over {s.Busy}");
            t.Expect(steps.Sum(s => s.Dirty) <= steps.Sum(s => s.Quiet) / 50, "quiet frames allocate nothing (2 % allowed for choices that happen a few times a second)"); t.Expect(steps.Sum(s => s.Ms) / 3600 < 1.5, "all bots and the match inside 1.5 ms");
        }
    }
}
