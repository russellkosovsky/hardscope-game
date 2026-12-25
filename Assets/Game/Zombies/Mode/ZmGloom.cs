using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>The light of the whole picture sinks for a moment and comes back, as if the house held its breath.</summary>
    public sealed class ZmGloom : MonoBehaviour
    {
        Volume _volume; VolumeProfile _profile; float _t = 99f, _wait, _deep, _down, _hold, _up;

        public static ZmGloom Create(Transform parent)
        {
            var g = new GameObject("Gloom").AddComponent<ZmGloom>(); g.transform.SetParent(parent, false); g._profile = ScriptableObject.CreateInstance<VolumeProfile>(); var c = g._profile.Add<ColorAdjustments>(); c.postExposure.Override(-1.5f); c.saturation.Override(-45f);
            g._volume = g.gameObject.AddComponent<Volume>(); g._volume.isGlobal = true; g._volume.priority = 60f; g._volume.sharedProfile = g._profile; g._volume.weight = 0f; g.enabled = false; return g;
        }

        /// <summary>After wait seconds, so deep (0 to 1), so long down, so long there, so long up again.</summary>
        public void Sink(float wait, float deep, float down, float hold, float up) { (_wait, _deep, _down, _hold, _up) = (wait, deep, down, hold, up); _t = 0f; enabled = true; }

        void Update()
        {
            _t += Time.deltaTime; var t = _t - _wait; _volume.weight = _deep * Mathf.SmoothStep(0f, 1f, t / _down) * (1f - Mathf.SmoothStep(0f, 1f, (t - _down - _hold) / _up)); if (t > _down + _hold + _up) { _volume.weight = 0f; enabled = false; }
        }
        void OnDestroy() { if (_profile) Destroy(_profile); }
    }
}
