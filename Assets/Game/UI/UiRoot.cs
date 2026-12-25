using UnityEngine;

namespace Hardscope
{
    /// <summary>Everything the interface keeps alive across scenes. Creates itself before the first scene loads.</summary>
    public class UiRoot : MonoBehaviour
    {
        public static UiRoot I { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!UiTheme.I) { Debug.LogError("Interface assets are missing: run Hardscope/UI/Build Assets"); return; }
            var go = new GameObject("Interface"); DontDestroyOnLoad(go); go.AddComponent<UiRoot>();
        }
        void Awake() { I = this; Classes.Publish(); if (GameSettings.Persist) LoadingCard.Install(); GameSettings.Changed += InputHints.Forget; gameObject.AddComponent<HudRoot>(); gameObject.AddComponent<MenuHost>(); Board = new ScoreOverlay(transform); }
        public ScoreOverlay Board { get; private set; }
        void Update() { InputHints.Poll(); EndScreen.Watch(); Earned.Watch(); Played.Watch(); Board.Tick(UiTime.Delta); }
    }
}
