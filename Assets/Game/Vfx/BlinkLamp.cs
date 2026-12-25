using UnityEngine;

namespace Hardscope
{
    /// <summary>The indicator of a car: on and off for ever, now and then it misses one. Lights below it go with the glowing faces.</summary>
    public class BlinkLamp : MonoBehaviour
    {
        public Renderer[] glow = System.Array.Empty<Renderer>(); public float every = 0.72f;
        Light[] _lights; bool _on = true;
        void Awake() => _lights = GetComponentsInChildren<Light>(true);
        void Update()
        {
            var t = Time.time / every; var on = t % 1f < 0.5f && (int)t % 13 != 7; if (on == _on) return; _on = on; foreach (var l in _lights) l.enabled = on; foreach (var r in glow) if (r) r.enabled = on;
        }
    }
}
