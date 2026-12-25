using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>In a built app: launch to menu, menu to a living player on every map, the hitches of the first seconds of play, and texture memory.  HARDSCOPE -batchmode -scenario LoadTimes -hsOut dir</summary>
    public class LoadTimes : Scenario
    {
        public override IEnumerator Run(ScenarioRunner t)
        {
            t.Log($"launch to menu {Time.realtimeSinceStartup:0.0} s, textures {Mb(Texture.currentTextureMemory)} MB, tier {QualitySettings.names[QualitySettings.GetQualityLevel()]}, {SystemInfo.graphicsDeviceName}"); yield return new WaitForSecondsRealtime(float.Parse(ScenarioRunner.Arg("-hsMenu", "6")));
            GameSession.Loadout = new Loadout { primary = "carbine", secondary = "p9" }; var only = ScenarioRunner.Arg("-hsMaps", ""); var maps = MapCatalog.Instance.maps.Where(m => Application.CanStreamedLevelBeLoaded(m.scene) && (only.Length == 0 || only.Contains(m.scene))).ToList(); if (maps.Count > 1) maps.Add(maps[0]);
            foreach (var m in maps)
            {
                var t0 = Time.realtimeSinceStartup; GameSession.Start(new MatchConfig { mode = m.zombies ? GameMode.Zombies : GameMode.TeamDeathmatch, scene = m.scene, friendlyBots = m.zombies ? 0 : 5, enemyBots = m.zombies ? 0 : 6, difficulty = BotDifficulty.Regular }); yield return null; yield return null;
                var loaded = Time.realtimeSinceStartup - t0; while (!(Local.Actor && Local.Actor.IsAlive) && Time.realtimeSinceStartup - t0 < 60) { yield return null; if (Match.Current is { Phase: MatchPhase.Loading }) Match.Current.RequestSpawn(GameSession.Loadout); }
                var alive = Time.realtimeSinceStartup - t0; t.Expect(Local.Actor, m.scene + " has a player"); var slow = ""; var n = 0; var frames = 0; var a = Time.realtimeSinceStartup; var last = a;
                while (last - a < 20) { yield return null; var now = Time.realtimeSinceStartup; frames++; if (now - last > 0.025f && n++ < 14) slow += $" {(now - last) * 1000:0}@{now - a:0.0}s"; last = now; }
                t.Log($"{m.scene}: loaded {loaded:0.0} s, alive {alive:0.0} s, then {frames / 20f:0} fps, {n} frames over 25 ms:{slow}; textures {Mb(Texture.currentTextureMemory)} MB, heap {Mb((ulong)UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong())} MB");
            }
            var b = Time.realtimeSinceStartup; GameSession.ToMenu(); yield return null; yield return null; t.Log($"back to menu {Time.realtimeSinceStartup - b:0.0} s, textures {Mb(Texture.currentTextureMemory)} MB"); yield return new WaitForSecondsRealtime(3);
            foreach (var line in Held.Report()) t.Log("still held: " + line); System.GC.Collect(); yield return Resources.UnloadUnusedAssets(); t.Log($"after giving back what nobody holds: textures {Mb(Texture.currentTextureMemory)} MB");
        }
        static ulong Mb(ulong b) => b >> 20;
    }
}
