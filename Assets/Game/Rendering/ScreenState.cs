using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope
{
    /// <summary>Lays the near-death and flashbang looks over the map's look, driven by HudState.</summary>
    public class ScreenState : MonoBehaviour
    {
        Volume _hurt, _flash; float _pain;
        void Awake() { var l = Resources.Load<ScreenLooks>("ScreenLooks"); if (!l) { enabled = false; return; } _hurt = Make(l.lowHealth, 50); _flash = Make(l.flash, 60); }
        Volume Make(VolumeProfile p, int priority) { var v = gameObject.AddComponent<Volume>(); v.isGlobal = true; v.priority = priority; v.sharedProfile = p; v.weight = 0; v.enabled = false; return v; }
        static void Set(Volume v, float w) { w = Mathf.Clamp01(w); var on = w > 0.004f; if (v.enabled != on) v.enabled = on; if (on) v.weight = w; }
        void LateUpdate()
        {
            var on = HudState.Visible && HudState.Alive && HudState.MaxHealth > 0; var left = on ? HudState.Health / HudState.MaxHealth : 1f; var want = Mathf.InverseLerp(0.55f, 0.12f, left); if (want > 0) want *= 0.9f + 0.1f * Mathf.Sin(Time.time * 6.5f);
            _pain = Smooth.Damp(_pain, want, want > _pain ? 0.05f : 0.25f, Time.deltaTime); Set(_hurt, _pain); Set(_flash, HudState.FlashAmount);
        }
    }
}
