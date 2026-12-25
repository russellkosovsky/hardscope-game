using UnityEngine;

namespace Hardscope
{
    /// <summary>A target that strafes left and right like a person holding A and D, a fixed distance in front of whoever is being measured. Cannot die.</summary>
    public class DummyActor : Actor
    {
        public Transform Watcher; public float Distance = 30f, Speed = 4.9f; float _side = 1f, _turn, _x; Vector3 _vel; SoldierVisual _body; public int Hits;
        public override Vector3 EyePosition => transform.position + Vector3.up * 1.62f; public override Vector3 AimDirection => Vector3.up; public override Vector3 Velocity => _vel;
        void Start() { _body = BodyPool.Get(this, 0); }
        public void Place() { _x = Random.Range(-3f, 3f); _turn = 0; Move(0.0001f); }
        void Update() => Move(Time.deltaTime);
        void Move(float dt)
        {
            if ((_turn -= dt) < 0) { _side = -_side; _turn = Random.Range(0.5f, 1.3f); } _vel.x = Mathf.MoveTowards(_vel.x, _side * Speed, 55f * dt); if (Mathf.Abs(_x) > 6f) _side = -Mathf.Sign(_x); _x += _vel.x * dt;
            transform.position = new Vector3(Watcher.position.x + _x, 0f, Watcher.position.z + Distance); Physics.SyncTransforms(); if (_body) { _body.SetLocomotion(_vel, true, Stance.Stand, false, false); _body.SetAim(Vector3.back, 1f); } Health = MaxHealth;
        }
        protected override void OnDamaged(in DamageInfo info, bool killed) { Hits++; Health = 1e6f; }
        protected override void OnDeath(in KillInfo kill) { }
    }
}
