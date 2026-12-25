using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// Keeps the game from hanging for good on a load (Unity 6000.7). Unity ends every scene switch, and every frame, with a small job that still holds the moving objects under DontDestroyOnLoad (RendererUpdateManager.UpdateAll leaves its ClearJob running).
    /// Its sweep for unused assets, one with every scene and one with every Resources.UnloadUnusedAssets, stops all threads that ever ran C#, job workers too, and only then waits for that job (MarkAudioSourceOneShotDependencies).
    /// If the Mac took the worker's processor away in the middle of it, the worker now stands still for ever, and the game with it. So these jobs are finished right before a sweep can begin. LoadStorm shows the hang without this, and none with it.
    /// </summary>
    public static class SweepGuard
    {
        static readonly List<GameObject> _roots = new(64); static Scene _kept;
        /// <summary>For LoadStorm only: does Unity still need this?</summary>
        public static bool Off;
        /// <summary>Everything that lives through loads: what the sweep will look at.</summary>
        public static Scene Kept => _kept;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            var go = new GameObject("Sweep guard"); UnityEngine.Object.DontDestroyOnLoad(go); _kept = go.scene; SceneManager.sceneLoaded -= AfterSwitch; SceneManager.sceneLoaded += AfterSwitch;
            var loop = PlayerLoop.GetCurrentPlayerLoop(); var early = Array.FindIndex(loop.subSystemList, s => s.type == typeof(EarlyUpdate)); var list = new List<PlayerLoopSystem>(loop.subSystemList[early].subSystemList); list.RemoveAll(s => s.type == typeof(SweepGuard));
            list.Insert(Math.Max(0, list.FindIndex(s => s.type == typeof(EarlyUpdate.UpdatePreloading))), new PlayerLoopSystem { type = typeof(SweepGuard), updateDelegate = Settle }); loop.subSystemList[early].subSystemList = list.ToArray(); PlayerLoop.SetPlayerLoop(loop);
        }
        static void AfterSwitch(Scene s, LoadSceneMode m) => Settle(); // the sweep that belongs to a load may follow in the same breath

        /// <summary>Asking an object where it is waits for every job that holds it or anything below it.</summary>
        public static void Settle() { if (Off || !_kept.IsValid()) return; _kept.GetRootGameObjects(_roots); foreach (var g in _roots) _ = g.transform.position; }
    }
}
