using UnityEngine;

namespace Hardscope
{
    /// <summary>Where an actor has been over the last half second. Bots aim from here, so like people they always act on slightly old news.</summary>
    public class Track
    {
        const int N = 64; const float Step = 1f / 125f;
        readonly Vector3[] _feet = new Vector3[N]; readonly float[] _eye = new float[N], _time = new float[N]; int _head = -1, _count;
        public Actor Actor;

        public void Clear() { _head = -1; _count = 0; }
        public void Add(float time)
        {
            if (_count > 0 && time - _time[_head] < Step) return;
            var p = Actor.transform.position;
            if (_count > 0 && (p - _feet[_head]).sqrMagnitude > 9f) Clear(); // teleported
            _head = (_head + 1) % N; _feet[_head] = p; _eye[_head] = Actor.EyePosition.y - p.y; _time[_head] = time; if (_count < N) _count++;
        }
        public Vector3 Feet(float time) { At(time, out var f, out _); return f; }
        public void At(float time, out Vector3 feet, out float eye)
        {
            if (_count == 0) { feet = Actor.transform.position; eye = Actor.EyePosition.y - feet.y; return; }
            var newer = _head;
            for (var i = 0; i < _count; i++)
            {
                var k = (_head - i + N) % N;
                if (_time[k] <= time) { var t = newer == k ? 0f : Mathf.InverseLerp(_time[k], _time[newer], time); feet = Vector3.Lerp(_feet[k], _feet[newer], t); eye = Mathf.Lerp(_eye[k], _eye[newer], t); return; }
                newer = k;
            }
            feet = _feet[newer]; eye = _eye[newer];
        }
        /// <summary>Velocity as the eye judges it: averaged over a short window ending at time.</summary>
        public Vector3 Velocity(float time, float window = 0.09f) => (Feet(time) - Feet(time - window)) / window;
    }
}
