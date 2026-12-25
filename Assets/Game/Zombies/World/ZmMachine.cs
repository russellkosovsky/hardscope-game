using UnityEngine;

namespace Hardscope
{
    /// <summary>On the root of a machine model: the lamps and glowing parts that go dark without power, and the named places logic needs.</summary>
    public class ZmMachine : MonoBehaviour
    {
        public Light[] lamps;
        [Tooltip("Renderers with emission that follow the power")] public Renderer[] glowing;
        [Tooltip("Where a gun, bottle or lever sits")] public Transform slot;
        [Tooltip("Moving part: lid, lever, press, fan")] public Transform mover;
        [Tooltip("Dying-lamp flicker, 0 = steady")] public float flicker = 0.12f;

        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        float[] _full; Color[][] _emission; MaterialPropertyBlock _block; float _level = -1f, _target, _seed; bool _buzz; public bool Powered => _target > 0f;

        void Awake()
        {
            lamps ??= System.Array.Empty<Light>(); glowing ??= System.Array.Empty<Renderer>(); _seed = Random.value * 100f; _block = new MaterialPropertyBlock(); _full = new float[lamps.Length]; for (var i = 0; i < lamps.Length; i++) _full[i] = lamps[i].intensity;
            _emission = new Color[glowing.Length][]; for (var i = 0; i < glowing.Length; i++) { var mats = glowing[i].sharedMaterials; _emission[i] = new Color[mats.Length]; for (var j = 0; j < mats.Length; j++) _emission[i][j] = mats[j] && mats[j].HasProperty(Emission) ? mats[j].GetColor(Emission) : Color.black; }
        }

        public void SetPowered(bool on, bool atOnce = false) { _target = on ? 1f : 0f; enabled = true; if (atOnce || _level < 0f) Apply(_level = _target); }
        /// <summary>The mains come back: like an old sign it buzzes twice, catches, flares and settles, in the time of the sound zm/neon.</summary>
        public void Catch() { if (Powered) return; SetPowered(true); _buzz = _level < 1f; }
        static float Buzz(float u) => u < 0.05f ? 0.9f : u < 0.2f ? 0.03f : u < 0.26f ? 1f : u < 0.42f ? 0.06f : Mathf.Lerp(1.6f, 1f, (u - 0.42f) / 0.45f);

        void Update()
        {
            if (_level < 0f) return;
            // Coming on: a few stutters, then warm. After that a small irregular shimmer.
            _level = Mathf.MoveTowards(_level, _target, Time.deltaTime / (_target > 0 ? _buzz ? 1.1f : 0.9f : 0.15f)); _buzz &= Powered && _level < 1f; var t = Time.time * 13f + _seed;
            var shimmer = 1f - flicker * Mathf.PerlinNoise(t * 0.35f, _seed) - (Mathf.PerlinNoise(t * 0.12f, _seed + 7f) > 0.78f ? flicker * 2.5f * Mathf.PerlinNoise(t * 2f, 3f) : 0f);
            Apply(_buzz ? Buzz(_level) : _level * (_level < 1f && Mathf.PerlinNoise(t, 1.3f) < 0.45f ? 0.15f : shimmer)); if (_level <= 0f && _target <= 0f) { Apply(0f); enabled = false; }
        }

        void Apply(float k)
        {
            for (var i = 0; i < lamps.Length; i++) { lamps[i].intensity = _full[i] * k; if (lamps[i].enabled != k > 0.01f) lamps[i].enabled = k > 0.01f; }
            for (var i = 0; i < glowing.Length; i++) for (var j = 0; j < _emission[i].Length; j++) { if (_emission[i][j] == Color.black) continue; _block.SetColor(Emission, _emission[i][j] * k); glowing[i].SetPropertyBlock(_block, j); }
        }
    }
}
