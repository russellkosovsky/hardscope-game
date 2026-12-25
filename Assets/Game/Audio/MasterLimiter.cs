using UnityEngine;

namespace Hardscope
{
    /// <summary>Last stage before the speakers: a look-ahead limiter on the listener, so any number of guns can fire without clipping.</summary>
    public class MasterLimiter : MonoBehaviour
    {
        const float Ceiling = 0.89f, Knee = 0.7f; const int Look = 96, Mask = 127;   // -1 dBFS; 2 ms at 48 kHz
        readonly float[] _delay = new float[128 * 8], _peaks = Ones(128); int _at; float _gain = 1f, _release = 1f - Mathf.Exp(-1f / (0.12f * 48000f));   // ready before Awake: the audio thread does not wait for it
        /// <summary>Largest gain reduction since last read, in decibels (for tests and tuning).</summary>
        public float WorstReduction { get { var g = _worst; _worst = 1f; return -20f * Mathf.Log10(g); } }
        float _worst = 1f;

        static float[] Ones(int n) { var a = new float[n]; for (var i = 0; i < n; i++) a[i] = 1f; return a; }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (channels > 8) return;
            var n = data.Length / channels;
            for (var i = 0; i < n; i++)
            {
                var peak = 0f; var o = i * channels;
                for (var c = 0; c < channels; c++) { var v = data[o + c]; if (v != v) v = 0f; var a = v < 0 ? -v : v; if (a > peak) peak = a; var d = (_at & Mask) * 8 + c; var held = _delay[(_at - Look & Mask) * 8 + c]; _delay[d] = v; data[o + c] = held; }
                // Gentle knee first, then a hard ceiling: output level for this input peak.
                var need = peak <= Knee ? 1f : (Knee + (Ceiling - Knee) * (1f - 1f / (1f + (peak - Knee) / (Ceiling - Knee)))) / peak;
                _peaks[_at & Mask] = need; _at++;
                var min = need; if (need < 1f || _gain < 0.9999f) for (var k = 1; k <= Look; k += 1) { var p = _peaks[_at - 1 - k & Mask]; if (p < min) min = p; }
                // Reach the needed gain within the look-ahead, recover slowly.
                _gain += min < _gain ? (min - _gain) * 0.06f : (min - _gain) * _release; var g = _gain;
                if (g < _worst) _worst = g;
                for (var c = 0; c < channels; c++) { var v = data[o + c] * g; data[o + c] = v > 0.98f ? 0.98f : v < -0.98f ? -0.98f : v; }
            }
        }
    }
}
