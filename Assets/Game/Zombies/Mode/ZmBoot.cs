using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>Starts the mode whenever a map loads for a zombies match.</summary>
    static class ZmBoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; }

        static void Loaded(Scene scene, LoadSceneMode how)
        {
            if (how == LoadSceneMode.Additive || !MapInfo.Current || GameSession.Config.mode != GameMode.Zombies || ZombiesMode.Current) return;
            new GameObject("ZombiesMode").AddComponent<ZombiesMode>();
        }
    }
}
