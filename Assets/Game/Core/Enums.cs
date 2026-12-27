using System;
using UnityEngine;

namespace Hardscope
{
    public enum Team { None = 0, Alpha = 1, Bravo = 2, Undead = 3 }
    public enum HitZone { Chest, Head, Neck, Stomach, Arm, Leg }
    public enum DamageType { Bullet, Melee, Explosion, Fire, Electric, Fall, World, Gas }
    public enum SurfaceType { Concrete, Metal, Wood, Dirt, Sand, Gravel, Grass, Plaster, Brick, Tile, Glass, Water, Fabric, Flesh }
    public enum Stance { Stand, Crouch, Prone }
    public enum FireMode { Auto, Semi, Burst, Bolt, Pump, Stream }
    public enum WeaponClass { AssaultRifle, Smg, Sniper, Shotgun, Lmg, Pistol, Launcher, Special, Melee }
    public enum GameMode { TeamDeathmatch, FreeForAll, Domination, SnipersOnly, GunGame, Zombies }
    public enum BotDifficulty { Recruit, Regular, Hardened, Veteran }
    public enum MatchPhase { Loading, Warmup, Playing, Ended }
    public enum LethalType { None, Frag, Sticky }
    public enum TacticalType { None, Flash, Smoke }

    /// <summary>How a shot was taken. Set by the shooter, read by medals, scoring and VFX.</summary>
    [Flags]
    public enum ShotFlags
    {
        None = 0, Ads = 1, Scoped = 2, QuickScope = 4, NoScope = 8, Airborne = 16, Sliding = 32, Spin360 = 64,
        Suppressed = 128, FirstPerson = 256, Upgraded = 512, Deathblow = 1024, Wallbang = 2048, Collateral = 4096,
        /// <summary>The wave of the Zombies' Nuke: whoever dies of it is thrown away and burns to ash in the air.</summary>
        Ash = 8192,
        /// <summary>Damage to things (panes) by a bullet that was fired on another Mac: it leaves marks, but what breaks is that Mac's word.</summary>
        Echo = 16384,
        /// <summary>What the effect of a twice forged gun does, not its bullet: pays nothing by itself, starts no other effect, and is a small share of a boss.</summary>
        Temper = 32768
    }

    public static class Layers
    {
        public const int Default = 0, Player = 6, Actor = 7, Hitbox = 8, Viewmodel = 9, Ragdoll = 10, Debris = 11,
            Projectile = 12, PlayerClip = 13, BulletClip = 14, Interact = 15,
            /// <summary>Hull: a plain shape around something with gaps (ramp of a stair, box of a railing), for bodies and whatever falls. Drawn: its picture, for bullets and eyes. See ShotShapes.</summary>
            Hull = 17, Drawn = 18;

        /// <summary>Static world that blocks movement (geometry + invisible player clips).</summary>
        public const int MoveMask = 1 << Default | 1 << Hull | 1 << PlayerClip;
        /// <summary>Floors, walls and ceilings for whatever stands, falls or lies on them.</summary>
        public const int SolidMask = 1 << Default | 1 << Hull;
        /// <summary>What a bullet can strike.</summary>
        public const int BulletMask = 1 << Default | 1 << Drawn | 1 << Hitbox | 1 << BulletClip;
        /// <summary>What blocks line of sight (AI vision, explosions).</summary>
        public const int SightMask = 1 << Default | 1 << Drawn;
        public const int InteractMask = 1 << Interact;

        public static readonly (int layer, string name)[] Names =
        {
            (Player, "Player"), (Actor, "Actor"), (Hitbox, "Hitbox"), (Viewmodel, "Viewmodel"), (Ragdoll, "Ragdoll"), (Debris, "Debris"),
            (Projectile, "Projectile"), (PlayerClip, "PlayerClip"), (BulletClip, "BulletClip"), (Interact, "Interact")
        };
    }
}
