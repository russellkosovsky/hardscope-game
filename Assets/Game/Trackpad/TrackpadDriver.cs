using UnityEngine;

namespace Hardscope
{
    /// <summary>Keeps the service ticking in menus and between scenes. Runs before everything else, so every reader in a frame sees the same touches.</summary>
    [DefaultExecutionOrder(-30000)]
    public class TrackpadDriver : MonoBehaviour
    {
        void Update() => TrackpadService.Instance?.Tick();
        void OnApplicationPause(bool paused) { if (paused) TrackpadService.Instance?.Suspend(); }
        void OnApplicationFocus(bool focused) { if (!focused) TrackpadService.Instance?.Suspend(); }
        void OnDestroy() => TrackpadService.Instance?.Close();
    }
}
