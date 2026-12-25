using UnityEngine;

namespace Hardscope
{
    /// <summary>While the last kill is shown through somebody else's eyes, the player's own crosshair, ammunition and stance have no business on the screen. Runs after the player has written the HUD state and before the HUD reads it.</summary>
    [DefaultExecutionOrder(-100)]
    public class ReplayHud : MonoBehaviour
    {
        void Update() { HudState.Alive = false; HudState.ScopeOverlay = false; HudState.TargetIsEnemy = false; HudState.TargetName = null; }
    }
}
