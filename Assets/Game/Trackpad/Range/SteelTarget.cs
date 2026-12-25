using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A steel plate. Gongs swing on their chains, poppers fall and stand up again. The plate hangs from (or stands on) this transform, which is the hinge.</summary>
    public class SteelTarget : MonoBehaviour, IDamageable
    {
        public enum Kind { Swing, Fall }
        public Kind kind; [Tooltip("0 big and deep, 1 small and bright")] public float ring = 0.5f; public float standsUpAfter = 2.5f;
        public static event Action<SteelTarget, DamageInfo> Struck;
        /// <summary>Upright and worth shooting at.</summary>
        public bool IsAlive => kind == Kind.Swing || !_down;
        public int Hits { get; private set; }
        float _angle, _speed, _wake; bool _down; Quaternion _rest;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Struck = null;
        void Awake() => _rest = transform.localRotation;

        public void ApplyDamage(in DamageInfo info)
        {
            if (!IsAlive) return; Hits++; var push = Mathf.Sign(Vector3.Dot(info.Direction, transform.forward)); var kick = Mathf.Clamp(info.Amount, 20, 120);
            RangeSound.Ring(info.Point, ring, Mathf.Lerp(0.55f, 1f, kick / 120)); if (kind == Kind.Swing) _speed += push * kick * 1.6f; else { _down = true; _speed = -60 - kick; _wake = Time.time + standsUpAfter; }
            Struck?.Invoke(this, info);
        }

        void Update()
        {
            var dt = Time.deltaTime; if (kind == Kind.Swing)
            {
                if (_angle == 0 && _speed == 0) return; _speed += (-_angle * 70f - _speed * 1.1f) * dt; _angle = Mathf.Clamp(_angle + _speed * dt, -70, 70); if (Mathf.Abs(_angle) < 0.05f && Mathf.Abs(_speed) < 0.3f) _angle = _speed = 0;
                transform.localRotation = _rest * Quaternion.Euler(-_angle, 0, 0); return;
            }
            if (_down)
            {
                _speed -= 420 * dt; _angle += _speed * dt; if (_angle < -88) { _angle = -88; _speed = Mathf.Abs(_speed) > 60 ? -_speed * 0.22f : 0; } if (Time.time > _wake) { _down = false; Services.Audio.PlayImpact(SurfaceType.Metal, transform.position); }
            }
            else if (_angle < 0) { _angle = Mathf.MoveTowards(_angle, 0, 260 * dt); _speed = 0; } else return;
            transform.localRotation = _rest * Quaternion.Euler(-_angle, 0, 0);
        }
    }
}
