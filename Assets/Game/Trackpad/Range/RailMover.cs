using UnityEngine;

namespace Hardscope
{
    /// <summary>A trolley on a rail between two points. Steady runs with a pause at the ends, or the quick changes of mind of a strafing man.</summary>
    public class RailMover : MonoBehaviour
    {
        public Vector3 from, to; public float speed = 2f, pause = 0.4f; public bool nervous; public bool running = true;
        public Vector3 Velocity { get; private set; }
        float _at, _dir = 1, _wait, _turn, _v;

        void Awake() { var len = Vector3.Distance(from, to); _at = len > 0 ? Mathf.Clamp01(Vector3.Distance(from, transform.localPosition) / len) : 0; }
        void Update()
        {
            var dt = Time.deltaTime; var run = to - from; var len = run.magnitude; if (len < 0.01f || dt <= 0) return; _wait -= dt; _turn -= dt;
            if (nervous && _turn <= 0) { _turn = Random.Range(0.35f, 1.4f); if (Random.value < 0.6f) _dir = -_dir; }
            if (_at >= 1 && _dir > 0 || _at <= 0 && _dir < 0) { _dir = -_dir; if (!nervous) _wait = pause; _v = 0; }
            var want = running && _wait <= 0 ? speed * _dir : 0; _v = Mathf.MoveTowards(_v, want, (nervous ? 55f : 9f) * dt); _at = Mathf.Clamp01(_at + _v * dt / len);
            var before = transform.localPosition; transform.localPosition = from + run * _at; var step = transform.localPosition - before; Velocity = (transform.parent ? transform.parent.TransformVector(step) : step) / dt;
        }
    }
}
