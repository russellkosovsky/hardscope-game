using UnityEngine;

namespace Hardscope
{
    public struct DamageInfo
    {
        public float Amount;
        public DamageType Type;
        public HitZone Zone;
        public Vector3 Point, Direction, Normal;
        public Actor Attacker;
        public WeaponDef Weapon;
        public ShotFlags Flags;
        /// <summary>Metres from shooter to victim.</summary>
        public float Distance;
        /// <summary>Same id for every pellet and every body one trigger pull hits.</summary>
        public int ShotId;
        /// <summary>The collider that was struck (bone hitbox), if any.</summary>
        public Collider Collider;
        /// <summary>Impulse for ragdolls and debris.</summary>
        public float Force;
    }

    public struct KillInfo
    {
        public Actor Victim, Killer, Assister;
        public DamageInfo Final;
        public float Time;
        public bool Headshot => Final.Zone == HitZone.Head;
    }

    /// <summary>Anything a bullet or blast can hurt: actors, barrels, boards, targets.</summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        void ApplyDamage(in DamageInfo info);
    }
}
