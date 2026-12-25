using UnityEngine;

namespace Hardscope
{
    /// <summary>A body with a name and a score, for photographing the interface.</summary>
    public class FakeActor : Actor
    {
        public bool Me; public float Yaw; public WeaponDef Gun;
        public override bool IsLocalPlayer => Me;
        public override Vector3 EyePosition => transform.position + Vector3.up * 1.6f;
        public override Vector3 AimDirection => Quaternion.Euler(0, Yaw, 0) * Vector3.forward;
        public override Vector3 Velocity => Vector3.zero;
        public override WeaponDef CurrentWeapon => Gun;
        protected override void OnDeath(in KillInfo kill) { }
    }
}
