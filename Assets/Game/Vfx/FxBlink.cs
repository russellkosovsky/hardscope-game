using UnityEngine;

namespace Hardscope
{
    /// <summary>Shows an effect's meshes (a lightning strike) for a moment, twice, then hides them while the smoke plays on.</summary>
    public class FxBlink : MonoBehaviour
    {
        MeshRenderer[] _r; float _t;
        void OnEnable() { _r ??= GetComponentsInChildren<MeshRenderer>(true); _t = 0; }
        void Update() { _t += Time.deltaTime; var on = _t < 0.09f || _t > 0.20f && _t < 0.29f; foreach (var r in _r) r.enabled = on; }
    }
}
