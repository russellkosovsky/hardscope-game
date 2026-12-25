using UnityEngine;

namespace Hardscope
{
    /// <summary>Stands still and says it is the player of this Mac. For tests without a real one.</summary>
    public class StandInHero : Actor
    {
        public WeaponDef Gun; public Vector3 Aim = Vector3.forward; public int Hurts, Deaths;
        public override bool IsLocalPlayer => true;
        public override Vector3 EyePosition => transform.position + Vector3.up * 1.62f; public override Vector3 AimDirection => Aim; public override Vector3 Velocity => Vector3.zero; public override WeaponDef CurrentWeapon => Gun;
        protected override void OnDamaged(in DamageInfo info, bool killed) => Hurts++;
        protected override void OnDeath(in KillInfo kill) => Deaths++;
    }
}
