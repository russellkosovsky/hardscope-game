using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>One unit is 1/1080 of the screen height, less on screens too narrow for the layout, times the HUD size setting where asked.</summary>
    public class UiScaler : CanvasScaler
    {
        public bool useHudScale;
        public const float Height = 1080f, MinWidth = 1600f;
        protected override void HandleScaleWithScreenSize()
        {
            var s = GetComponent<Canvas>().renderingDisplaySize; if (s.x < 1 || s.y < 1) return;
            SetScaleFactor(Mathf.Min(s.y / Height, s.x / MinWidth) * (useHudScale ? Mathf.Clamp(GameSettings.Data.hudScale, 0.6f, 1.4f) : 1f)); SetReferencePixelsPerUnit(100);
        }
    }
}
