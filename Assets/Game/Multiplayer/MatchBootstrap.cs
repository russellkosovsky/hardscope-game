using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>Starts a match whenever a map loads and the session asks for a multiplayer mode.</summary>
    public static class MatchBootstrap
    {
        static MatchConfig _untouched;
        /// <summary>Tests that want an empty map set this.</summary>
        public static bool Off;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { Off = false; _untouched = GameSession.Config; SceneManager.sceneLoaded -= OnScene; SceneManager.sceneLoaded += OnScene; }

        static void OnScene(Scene scene, LoadSceneMode mode)
        {
            if (Off || mode != LoadSceneMode.Single || !MapInfo.Current || GameSession.Config.mode == GameMode.Zombies || scene.name == GameSession.MenuScene && !GameSession.Config.spectate) return;
            // The firing range is a map too, and is started with a plain config, but it runs itself.
            if (scene.name == MenuHooks.PracticeScene) return;
            // A test scenario that sets no match of its own wants the map to itself.
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-scenario") >= 0 && ReferenceEquals(GameSession.Config, _untouched)) return;
            new GameObject("Match").AddComponent<MultiplayerMatch>();
        }
    }
}
