using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Lightning over the asylum (the rain itself is P_Rain, with its own lightning off). A strike is two or three uneven pulses that lift the moonlight and the clouds together, so window shadows jump across the floors;
    /// Weather.Thunder tells the audio and the trackpad when the thunder arrives. Cheap: nothing is drawn, only globals and one light change.
    /// </summary>
    public class BlackridgeStorm : MonoBehaviour
    {
        public Light moon;
        public Vector2 pause = new(9, 26);
        [Tooltip("How much a full strike multiplies the moonlight")] public float strength = 7f;
        static readonly int Flash = Shader.PropertyToID("_StormFlash");
        readonly float[] _at = new float[4], _amp = new float[4]; float _base, _next, _start = -99, _shown, _distance; Color _colour; Vector3 _from;

        void Start() { if (moon) { _base = moon.intensity; _colour = moon.color; } _next = Time.time + Random.Range(4f, 9f); }
        void OnDisable() { Shader.SetGlobalVector(Flash, Vector4.zero); if (moon && _base > 0) { moon.intensity = _base; moon.color = _colour; } }

        /// <summary>Strike now, 0 = overhead, 1 = far down the valley.</summary>
        public void Strike(float distance)
        {
            _start = Time.time; _distance = distance; var t = 0f; for (var i = 0; i < _at.Length; i++) { _at[i] = t; _amp[i] = i == 0 ? Random.Range(0.5f, 0.8f) : i == 1 ? 1f : Random.Range(0.15f, 0.7f); t += Random.Range(0.05f, 0.16f); }
            var a = Random.Range(-1.4f, 1.4f); _from = new Vector3(Mathf.Sin(a), 0.35f, Mathf.Cos(a)); _next = Time.time + Random.Range(pause.x, pause.y); Weather.RaiseThunder(0.3f + distance * 4f);
        }

        void Update()
        {
            var now = Time.time; if (now >= _next) Strike(Random.value);
            var f = 0f; for (var i = 0; i < _at.Length; i++) { var t = now - _start - _at[i]; if (t >= 0) f = Mathf.Max(f, _amp[i] * Mathf.Exp(-t * 11f)); } f *= 1f - _distance * 0.55f; if (f < 0.004f) f = 0;
            if (Mathf.Approximately(f, _shown)) return; _shown = f; Shader.SetGlobalVector(Flash, new Vector4(_from.x, _from.y, _from.z, f)); if (!moon) return; moon.intensity = _base * (1 + f * strength); moon.color = Color.Lerp(_colour, new Color(0.80f, 0.88f, 1f), f);
        }
    }
}
