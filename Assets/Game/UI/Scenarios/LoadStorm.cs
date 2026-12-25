using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using UnityEngine;
using UnityEngine.Jobs;

namespace Hardscope
{
    /// <summary>
    /// Does the game ever hang for good on the loading card? Loads and sweeps again and again with sounds running. Writes a beat while it is alive: Tools/hangwatch.py runs several of these, sees a game that stops and takes its stacks.
    ///   -hsPart caught: a sweep comes while a worker is in the middle of a job (hangs every time without SweepGuard); loads: -hsLoads of them through the card, between menu and maps; sweeps: one after the other in a live match;
    ///   switches: bare scene switches as fast as they go, with a lot of moving things that live through them and -hsBusy threads that keep the processor full: only the engine's own jobs. Without -hsPart: the first two.
    ///   -hsFirst 1: a job is at work from before the first scene of the game until well after it: the sweep that comes with the start. -hsBare 1: without SweepGuard, to see whether Unity still needs it.
    /// </summary>
    public class LoadStorm : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        static readonly string[] Maps = { "MP_Drydock", "MP_Outpost", "ZM_Blackridge" }, Bangs = { Cues.StreakHeliGun, Cues.ZmArc, Cues.StreakMortar, Cues.ShellDrop };
        Heartbeat _beat; readonly Transform[] _movers = new Transform[8]; int _loads, _sweeps;

        /// <summary>What a busy Mac makes of any short engine job by taking its processor away in the middle: a job on an object that lives through loads, still at work when the sweep comes.</summary>
        struct Slow : IJobParallelForTransform
        {
            public static volatile int State, On; public float Seconds;
            public void Execute(int i, TransformAccess t) { On = Thread.CurrentThread.ManagedThreadId; State = 1; var end = Stopwatch.GetTimestamp() + (long)(Seconds * Stopwatch.Frequency); while (Stopwatch.GetTimestamp() < end) { } State = 2; }
        }

        static TransformAccessArray _early; static Unity.Jobs.JobHandle _earlyJob;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void First()
        {
            if (ScenarioRunner.Arg("-scenario") != nameof(LoadStorm)) return; SweepGuard.Off = ScenarioRunner.Arg("-hsBare") != null; if (ScenarioRunner.Arg("-hsFirst") == null) return;
            var root = new GameObject("Held from the start"); Object.DontDestroyOnLoad(root); _early = new TransformAccessArray(new[] { root.transform }); _earlyJob = new Slow { Seconds = 8 }.Schedule(_early); Unity.Jobs.JobHandle.ScheduleBatchedJobs(); while (Slow.State == 0) Thread.Sleep(1);
            UnityEngine.Debug.Log($"[HS] a worker is in the middle of a job before the first scene: {Slow.On != Thread.CurrentThread.ManagedThreadId}"); UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, _) => UnityEngine.Debug.Log($"[HS] scene {s.name} is there after {Time.realtimeSinceStartup:0.0} s, job state {Slow.State}");
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            if (_early.isCreated) { t.Log($"the first scene came through, {Time.realtimeSinceStartup:0.0} s after the start, job state {Slow.State}"); _earlyJob.Complete(); _early.Dispose(); }
            var part = ScenarioRunner.Arg("-hsPart", ""); t.Log(SweepGuard.Off ? "WITHOUT the guard" : "with the guard");
            _beat = new GameObject("Beat").AddComponent<Heartbeat>(); Object.DontDestroyOnLoad(_beat.gameObject); _beat.File = Path.Combine(t.OutDir, "beat"); for (var i = 0; i < _movers.Length; i++) { var g = new GameObject("Mover" + i); Object.DontDestroyOnLoad(g); _movers[i] = g.transform; }
            var kept = SweepGuard.Kept; var roots = kept.GetRootGameObjects(); t.Expect(kept.rootCount == roots.Length, $"all {kept.rootCount} objects that live through loads are known: {string.Join(", ", roots.Select(r => r.name))}");
            if (!SweepGuard.Off) { var heap = System.GC.GetTotalMemory(false); var w = Stopwatch.StartNew(); for (var i = 0; i < 10000; i++) SweepGuard.Settle(); t.Log($"the guard takes {w.Elapsed.TotalMilliseconds / 10:0.00} us a frame"); t.Expect(System.GC.GetTotalMemory(false) - heap < 20000, "and leaves no garbage"); }
            if (part is "" or "caught") yield return Caught(t); if (part is "" or "loads") yield return Loads(t); if (part == "sweeps") yield return Sweeps(t); if (part == "switches") yield return Switches(t); Tally(t);
        }
        void Tally(ScenarioRunner t) => t.Log($"tally: {_loads} loads, {_sweeps} sweeps, {Time.frameCount} frames, {Time.realtimeSinceStartup:0} s");

        IEnumerator Caught(ScenarioRunner t)
        {
            var root = new GameObject("Held by a job"); Object.DontDestroyOnLoad(root); using var on = new TransformAccessArray(new[] { root.transform });
            for (var i = 0; i < 5; i++)
            {
                Slow.State = 0; var job = new Slow { Seconds = 0.6f }.Schedule(on); Unity.Jobs.JobHandle.ScheduleBatchedJobs(); var wait = Stopwatch.StartNew(); while (Slow.State == 0 && wait.ElapsedMilliseconds < 5000) Thread.Sleep(1);
                t.Expect(Slow.State == 1 && Slow.On != Thread.CurrentThread.ManagedThreadId, "a worker is in the middle of a job"); _beat.Note("a sweep while a worker is in the middle of a job"); var sweep = Resources.UnloadUnusedAssets(); while (!sweep.isDone) yield return null; _sweeps++; job.Complete(); t.Log($"sweep {i} came through after {wait.ElapsedMilliseconds} ms");
            }
            Object.Destroy(root);
        }

        /// <summary>Bangs and loops all over the place, on things that live through loads.</summary>
        void Noise()
        {
            for (var i = 0; i < _movers.Length; i++) _movers[i].position = new Vector3(Mathf.Sin(Time.realtimeSinceStartup * (1 + i)) * 20, 2, Mathf.Cos(Time.realtimeSinceStartup * (1 + i)) * 20);
            var a = Services.Audio; if (Time.frameCount % 4 == 0) a.PlayAt(Bangs[Time.frameCount / 4 % Bangs.Length], _movers[Time.frameCount % _movers.Length].position, 1, 1, _movers[Time.frameCount % _movers.Length]);
            if (Time.frameCount % 120 == 0) foreach (var c in new[] { Cues.FireLoop, Cues.StreakHeliLoop, Cues.ZmTrap }) a.PlayLoop(c, Vector3.zero, _movers[Time.frameCount / 120 % _movers.Length]);
        }
        IEnumerator Noise(float seconds) { var end = Time.realtimeSinceStartup + seconds; while (Time.realtimeSinceStartup < end) { Noise(); yield return null; } }

        IEnumerator Enter(ScenarioRunner t, string map)
        {
            var z = map.StartsWith("ZM"); GameSession.Loadout = new Loadout { primary = "carbine", secondary = "p9" }; GameSession.Start(new MatchConfig { mode = z ? GameMode.Zombies : GameMode.TeamDeathmatch, scene = map, friendlyBots = z ? 0 : 5, enemyBots = z ? 0 : 6, difficulty = BotDifficulty.Regular }); yield return Behind(t, map);
            var end = Time.realtimeSinceStartup + 60; while (!(Local.Actor && Local.Actor.IsAlive) && Time.realtimeSinceStartup < end) { Noise(); yield return null; if (Match.Current is { Phase: MatchPhase.Loading }) Match.Current.RequestSpawn(GameSession.Loadout); } t.Expect(Local.Actor, map + " has a player");
        }
        /// <summary>Follows a load until the card is gone.</summary>
        IEnumerator Behind(ScenarioRunner t, string where) { _beat.Note($"load {_loads + 1}, to {where}"); var from = Time.realtimeSinceStartup; while (LoadingCard.Up) { Noise(); yield return null; } _loads++; _sweeps += 2; var took = Time.realtimeSinceStartup - from; if (took > 20) t.Log($"load {_loads} to {where} took {took:0.0} s"); _beat.Note($"in {where} after {_loads} loads"); }

        IEnumerator Loads(ScenarioRunner t)
        {
            LoadingCard.Install(); var most = int.Parse(ScenarioRunner.Arg("-hsLoads", "12")); var play = float.Parse(ScenarioRunner.Arg("-hsPlay", "3"), System.Globalization.CultureInfo.InvariantCulture); yield return Noise(2); var before = Texture.currentTextureMemory / 1048576f; var told = false; t.Log($"menu before any match: {before:0} MB of textures");
            for (var i = 0; _loads < most; i++)
            {
                var map = Maps[i % Maps.Length]; yield return Enter(t, map); yield return Noise(play); GameSession.ToMenu(); yield return Behind(t, "the menu"); var mb = Texture.currentTextureMemory / 1048576f; t.Log($"menu after {map}: {mb:0} MB of textures"); if (mb > before + 60 && !told) { told = true; foreach (var l in Held.Report(12)) t.Log("held: " + l); } if (i % 5 == 4) Tally(t); yield return Noise(0.5f);
            }
        }

        IEnumerator Switches(ScenarioRunner t)
        {
            var root = new GameObject("Crowd").transform; Object.DontDestroyOnLoad(root.gameObject); var box = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(box.GetComponent<Collider>()); box.transform.SetParent(root, false); for (var i = 1; i < 6000; i++) { var b = Object.Instantiate(box, root).transform; b.localPosition = new Vector3(i % 80, i / 80 % 10, i / 800) * 2; b.localScale = Vector3.one * 0.1f; }
            var stop = false; for (var i = int.Parse(ScenarioRunner.Arg("-hsBusy", "0")); i > 0; i--) new Thread(() => { while (!stop) { } }) { IsBackground = true }.Start();
            var end = Time.realtimeSinceStartup + t.Seconds; var next = 0f; while (Time.realtimeSinceStartup < end)
            {
                var load = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(ScenarioRunner.Arg("-hsMap", GameSession.MenuScene)); while (!load.isDone) { root.position += Vector3.up * 0.001f; yield return null; } _loads++; _sweeps++; _beat.Note($"switch {_loads}");
                if (Time.realtimeSinceStartup > next) { next = Time.realtimeSinceStartup + 60; Tally(t); }
            }
            stop = true; Object.Destroy(root.gameObject);
        }

        IEnumerator Sweeps(ScenarioRunner t)
        {
            LoadingCard.Install(); yield return Enter(t, ScenarioRunner.Arg("-hsMap", Maps[0])); var end = Time.realtimeSinceStartup + t.Seconds; var next = 0f;
            while (Time.realtimeSinceStartup < end) { var sweep = Resources.UnloadUnusedAssets(); while (!sweep.isDone) { Noise(); yield return null; } _sweeps++; _beat.Note("sweep " + _sweeps); if (Time.realtimeSinceStartup > next) { next = Time.realtimeSinceStartup + 60; Tally(t); } }
        }
    }
}
