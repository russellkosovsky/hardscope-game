using UnityEngine;

namespace Hardscope
{
    /// <summary>Makes a lamp misbehave. Put it on the lamp; it drives the lights below it and the emission of the renderers you list together, so bulb and light always agree.</summary>
    public class LampFlicker : MonoBehaviour
    {
        public enum Kind { SodiumHum, FluorescentStutter, Dying, Fire }
        public Kind kind = Kind.SodiumHum;
        [Range(0, 1)] public float amount = 1f;
        [Tooltip("Renderers whose material emission follows the light")] public Renderer[] glow;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        Light[] _lights; float[] _full; Color[] _glow; MaterialPropertyBlock _block; float _seed, _next, _level = 1f, _shown = -1f;

        void Awake()
        {
            _lights = GetComponentsInChildren<Light>(true); _full = new float[_lights.Length]; for (var i = 0; i < _full.Length; i++) _full[i] = _lights[i].intensity;
            glow ??= System.Array.Empty<Renderer>(); _glow = new Color[glow.Length]; for (var i = 0; i < glow.Length; i++) _glow[i] = glow[i] && glow[i].sharedMaterial && glow[i].sharedMaterial.HasProperty(Emission) ? glow[i].sharedMaterial.GetColor(Emission) : Color.black;
            _block = new MaterialPropertyBlock(); _seed = Mathf.Abs(transform.position.x * 7.3f + transform.position.z * 3.1f) % 100f;
        }

        void Update()
        {
            var t = Time.time + _seed;
            switch (kind)
            {
                case Kind.SodiumHum: _level = 0.96f + 0.04f * Mathf.PerlinNoise(t * 9f, _seed); break;
                case Kind.Fire: _level = 0.68f + 0.45f * Mathf.PerlinNoise(t * 7f, _seed) + 0.12f * Mathf.PerlinNoise(t * 23f, _seed); break;
                case Kind.FluorescentStutter: if (Time.time >= _next) { var off = _level > 0.5f && Random.value < 0.5f; _level = off ? Random.Range(0f, 0.25f) : 1f; _next = Time.time + (off ? Random.Range(0.03f, 0.09f) : Random.value < 0.25f ? Random.Range(1.5f, 6f) : Random.Range(0.04f, 0.2f)); } break;
                case Kind.Dying: if (Time.time >= _next) { _level = _level > 0.1f ? 0.02f : Random.Range(0.35f, 0.9f); _next = Time.time + (_level > 0.1f ? Random.Range(0.05f, 0.5f) : Random.Range(0.3f, 4f)); } break;
            }
            var v = Mathf.Lerp(1f, _level, amount); if (Mathf.Abs(v - _shown) < 0.004f) return; _shown = v;
            for (var i = 0; i < _lights.Length; i++) if (_lights[i]) _lights[i].intensity = _full[i] * v;
            for (var i = 0; i < glow.Length; i++) if (glow[i]) { _block.SetColor(Emission, _glow[i] * v); glow[i].SetPropertyBlock(_block); }
        }
    }
}
