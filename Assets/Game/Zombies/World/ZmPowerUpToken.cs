using UnityEngine;

namespace Hardscope
{
    /// <summary>A power-up lying in the world: floats and turns, but always shows the player its face; blinks when its time is nearly up. Its light belongs to the model, see BuildZmPowerUps.</summary>
    public class ZmPowerUpToken : MonoBehaviour
    {
        public ZmPowerUp Kind { get; private set; }
        /// <summary>So far it turns away from the player to either side, in degrees.</summary>
        const float Turn = 42f;
        float _dies, _yaw; Transform _model; IAudioLoop _hum; Vector3 _at;

        public static ZmPowerUpToken Create(ZmPowerUp p, Transform root)
        {
            var go = new GameObject("PowerUp " + p); go.transform.SetParent(root, false); var t = go.AddComponent<ZmPowerUpToken>(); t.Kind = p;
            t._model = ZmArt.Spawn("PowerUp_" + p, go.transform, Vector3.one * 0.35f, ZmPowerUps.Lights[(int)p]).transform;
            return t;
        }

        public void Show(Vector3 at)
        {
            _at = at + Vector3.up * 0.95f; transform.position = _at; gameObject.SetActive(true); _dies = Time.time + ZmRules.PowerUpLife; _model.gameObject.SetActive(true);
            _hum = Services.Audio.PlayLoop(Cues.ZmPowerUpLoop, _at, transform); Services.Audio.PlayAt(Cues.ZmPowerUpSpawn, _at);
        }

        public bool Touches(Actor hero) { var d = hero.transform.position + Vector3.up - _at; return d.x * d.x + d.z * d.z < 1.3f * 1.3f && Mathf.Abs(d.y) < 1.8f; }

        /// <summary>For tests: its time is up now.</summary>
        public void Expire() => _dies = 0f;

        /// <summary>True once its time is up.</summary>
        public bool Tick(float dt, float now)
        {
            // Far off it is drawn up to half as large again, or its shape could not be read across the yard.
            var view = Local.View; if (view) { var to = view.transform.position - _at; to.y = 0f; var far = to.magnitude; if (far > 0.1f) _yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; _model.localScale = Vector3.one * Mathf.Lerp(1f, 1.5f, Mathf.InverseLerp(5f, 16f, far)); }
            transform.position = _at + Vector3.up * (Mathf.Sin(now * 2.2f) * 0.07f); _model.localRotation = Quaternion.Euler(0, _yaw + Turn * Mathf.Sin(now * 1.7f + _at.x), 0);
            var left = _dies - now; var on = left > 8f || Mathf.Repeat(left, left > 3f ? 0.7f : 0.3f) > (left > 3f ? 0.2f : 0.12f); if (_model.gameObject.activeSelf != on) _model.gameObject.SetActive(on);
            return left <= 0f;
        }

        public void Hide(bool taken)
        {
            _hum?.Stop(taken ? 0.05f : 0.4f); _hum = null; gameObject.SetActive(false);
        }
    }
}
