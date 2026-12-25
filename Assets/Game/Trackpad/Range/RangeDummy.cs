using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A rubber training torso on a sprung post. Counts as an enemy, so hitmarkers, headshots, medals and aim help behave as in a match. Lies flat until raised, tips over when "killed".</summary>
    public class RangeDummy : Actor
    {
        [Tooltip("Tips over around this")] public Transform hinge; public Transform head, chest; [Tooltip("Optional: the trolley it rides")] public RailMover rail;
        [Tooltip("Stands by itself and comes back after falling. Otherwise the drill raises it")] public bool standing; public float comesBackAfter = 1.6f;
        public static event Action<RangeDummy, KillInfo> Fell;
        public float RaisedAt { get; private set; }
        float _angle = -88, _speed, _wake; bool _up;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetEvents() => Fell = null;
        public override Vector3 EyePosition => head.position;
        public override Vector3 BodyCenter => chest.position - hinge.up * 0.18f;
        public override Vector3 AimDirection => transform.forward;
        /// <summary>Rubber: no blood, no cry of pain.</summary>
        public override SurfaceType Skin => SurfaceType.Fabric;
        public override Vector3 Velocity => rail ? rail.Velocity : Vector3.zero;

        protected override void Awake() { base.Awake(); DisplayName = "Training dummy"; Team = Team.Bravo; Health = 0; Pose(); if (standing) Raise(); }

        public void Raise() { if (_up) return; _up = true; ResetHealth(100); RaisedAt = Time.time; Services.Audio.PlayImpact(SurfaceType.Wood, transform.position); if (rail && standing) rail.running = true; }
        public void Lower() { if (!_up) return; _up = false; Health = 0; }
        protected override void OnDamaged(in DamageInfo info, bool killed) { if (!killed) _speed -= 70; }
        protected override void OnDeath(in KillInfo kill) { _up = false; _speed = -160; _wake = Time.time + comesBackAfter; if (rail) rail.running = false; Fell?.Invoke(this, kill); }

        void Update()
        {
            var dt = Time.deltaTime; if (dt <= 0) return;
            if (_up) { _speed += (-_angle * 520f - _speed * 30f) * dt; _angle += _speed * dt; }                                       // the spring brings it up in about a sixth of a second
            else { if (_angle > -88) { _speed -= 900 * dt; _angle += _speed * dt; if (_angle <= -88) { _angle = -88; _speed = 0; } } if (standing && Time.time > _wake) { _speed = 0; Raise(); } }
            Pose();
        }
        void Pose() { if (hinge) hinge.localRotation = Quaternion.Euler(-Mathf.Clamp(_angle, -88, 20), 0, 0); }
    }
}
