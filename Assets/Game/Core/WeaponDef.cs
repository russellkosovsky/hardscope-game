using System;
using UnityEngine;

namespace Hardscope
{
    [Serializable] public struct DamagePoint { public float range, damage; public DamagePoint(float r, float d) { range = r; damage = d; } }

    /// <summary>Trigger weight (times the player's own firmness), reset (share of the press point), kick (0-1) and tail (seconds) of a gun in the hand.</summary>
    public readonly struct HandFeel { public readonly float Weight, Reset, Kick, Tail; public HandFeel(float weight, float reset, float kick, float tail) { Weight = weight; Reset = reset; Kick = kick; Tail = tail; } }

    /// <summary>Everything that makes one weapon different from another. Shared by the player, bots and both modes. Times in seconds, angles in degrees, distances in metres.</summary>
    [CreateAssetMenu(menuName = "Hardscope/Weapon")]
    public class WeaponDef : ScriptableObject
    {
        [Header("Identity")]
        public string id;
        public string displayName;
        public WeaponClass weaponClass;
        public Sprite icon;
        public bool isSecondary;
        [Tooltip("Can be picked for a loadout")] public bool inMultiplayer = true;

        [Header("Fire")]
        public FireMode fireMode;
        public float rpm = 700;
        public int burstCount = 3;
        public int pellets = 1;
        public int magSize = 30;
        public int reserveAmmo = 90;

        [Header("Damage")]
        public DamagePoint[] damageByRange = { new(0, 30), new(30, 30), new(55, 22) };
        public float headMul = 1.4f, neckMul = 1.2f, chestMul = 1f, stomachMul = 1f, armMul = 0.95f, legMul = 0.9f;
        [Tooltip("Centimetres of wood a bullet can pass through. See Surface.Resistance")] public float penetrationCm = 30;
        [Tooltip("How many bodies one bullet can pass through")] public int maxPierce = 1;
        public float maxRange = 400;

        [Header("Handling")]
        public float adsInTime = 0.22f;
        public float adsOutTime = 0.17f;
        public float sprintOutTime = 0.18f;
        public float drawTime = 0.45f;
        public float holsterTime = 0.28f;
        public float reloadTime = 2.0f;
        public float reloadEmptyTime = 2.5f;
        [Tooltip("Fraction of the reload at which ammo is in the gun; cancelling after this keeps the ammo")] public float reloadCommit = 0.7f;
        [Tooltip("Bolt / pump cycle after each shot")] public float rechamberTime;
        [Tooltip("Loads one round at a time (shotguns, revolvers)")] public bool shellReload;
        public float shellStartTime = 0.4f, shellLoopTime = 0.5f, shellEndTime = 0.45f;

        [Header("Mobility")]
        public float moveScale = 1f;
        public float adsMoveScale = 0.65f;

        [Header("Spread (cone half-angle)")]
        public float hipSpread = 2.2f;
        public float hipSpreadMax = 6f;
        public float spreadPerShot = 0.35f;
        public float spreadRecovery = 12f;
        public float moveSpreadAdd = 1.2f;
        public float airSpreadAdd = 1.5f;
        public float crouchSpreadMul = 0.75f;
        public float adsSpread = 0f;
        [Tooltip("Pellet cone for shotguns")] public float pelletSpread = 3f;

        [Header("Recoil (camera)")]
        [Tooltip("x = yaw right, y = pitch up, per shot. Loops over the last few entries when held")] public Vector2[] recoilPattern = { new(0, 0.5f) };
        public Vector2 recoilNoise = new(0.12f, 0.08f);
        public float hipRecoilMul = 0.8f;
        [Tooltip("Degrees per second the camera settles back when not firing")] public float recoilRecovery = 14f;
        [Header("Recoil (gun model): metres back, degrees up, degrees roll")]
        public Vector3 gunKick = new(0.03f, 1.2f, 0.8f);
        public float cameraShake = 0.25f;

        [Header("Feel in the trackpad")]
        [Tooltip("How hard this trigger is to pull, times the player's own firmness. 1 = normal, 0.8 = a light target trigger, 1.5 = a heavy double action")] [Range(0.7f, 1.6f)] public float triggerWeight = 1f;
        [Tooltip("How far the finger must ease off before the next shot, as a share of the press point. Higher = shorter reset")] [Range(0.35f, 0.8f)] public float triggerReset = 0.55f;
        [Tooltip("How hard each shot hits the hand, 0-1")] [Range(0, 1)] public float hapticKick = 0.4f;
        [Tooltip("Seconds the shot rings on in the hand after the hit")] [Range(0, 0.6f)] public float hapticTail = 0.05f;

        [Header("Aiming")]
        [Tooltip("Magnification while aiming. 1.25 for irons, 4-6 for scopes")] public float adsZoom = 1.3f;
        [Tooltip("Second magnification toggled while scoped. 0 = none")] public float adsZoom2 = 0f;
        public bool scopeOverlay;
        [Tooltip("ADS progress (0-1) at which the scope overlay appears")] public float scopeInAt = 0.7f;
        [Tooltip("ADS progress (0-1) from which shots use adsSpread")] public float accurateAt = 0.8f;
        public float swayDegrees = 0f;
        public float swayDelay = 0.6f;

        [Header("Projectile (launchers)")]
        public GameObject projectilePrefab;
        public float projectileSpeed = 60f;
        public float blastRadius = 0f, blastDamage = 0f;

        [Header("Presentation")]
        [Tooltip("Has a ViewmodelRig: arms + gun + clips")] public GameObject viewmodelPrefab;
        [Tooltip("Has a WorldWeapon: gun only, with LODs")] public GameObject worldPrefab;
        [Tooltip("Audio cue base, e.g. 'carbine' -> 'weapon/carbine/fire'")] public string audioId;
        public string muzzleFx = "muzzle/rifle";
        public string tracerFx = "tracer/default";
        public string shellFx = "shell/rifle";
        [Tooltip("Metres at which bots hear this")] public float loudness = 60f;

        [Header("Bots")]
        public Vector2 botRange = new(5, 40);
        public Vector2Int botBurst = new(3, 8);

        [Header("Zombies")]
        public int wallCost;
        public bool inCrate = true;
        public float boxWeight = 1f;
        public float zombiesDamageMul = 1f;
        public int zombiesReserve = 0;
        public string forgeName;
        public float forgeDamageMul = 2.2f, forgeMagMul = 1.5f, forgeReserveMul = 1.5f;

        /// <summary>Set by Gear.Fit on its copies, never saved: the gun as it comes, the parts on it, and whether it shoots quietly.</summary>
        [NonSerialized] public WeaponDef plain; [NonSerialized] public GunSetup parts; [NonSerialized] public bool quiet;
        /// <summary>Set by Tempering.Forge on its copies, never saved: the effect of the second forging, and the gun as it was before it.</summary>
        [NonSerialized] public Temper temper; [NonSerialized] public WeaponDef before;

        public float ShotInterval => 60f / Mathf.Max(1f, rpm);
        public bool IsSniper => weaponClass == WeaponClass.Sniper;

        /// <summary>What the hand gets from this gun. Read it here rather than from the fields, so that a Forge gun pulls a little heavier, hits a little harder and rings a little longer: gun.Feel(HudState.Upgraded).</summary>
        public HandFeel Feel(bool upgraded = false) => !upgraded ? new HandFeel(triggerWeight, triggerReset, hapticKick, hapticTail)
            : new HandFeel(Mathf.Max(triggerWeight, Mathf.Min(triggerWeight * 1.05f, triggerWeight > 1.2f ? 1.5f : 1.2f)), triggerReset, hapticKick * (1f + 0.35f * (1f - hapticKick)), hapticTail * 1.25f);

        public float DamageAt(float range)
        {
            var d = damageByRange;
            if (d == null || d.Length == 0) return 0;
            if (range <= d[0].range) return d[0].damage;
            for (var i = 1; i < d.Length; i++)
                if (range <= d[i].range) return Mathf.Lerp(d[i - 1].damage, d[i].damage, Mathf.InverseLerp(d[i - 1].range, d[i].range, range));
            return d[^1].damage;
        }

        public float ZoneMul(HitZone z) => z switch
        {
            HitZone.Head => headMul, HitZone.Neck => neckMul, HitZone.Stomach => stomachMul, HitZone.Arm => armMul, HitZone.Leg => legMul, _ => chestMul
        };
    }

    public enum VmAction { Idle, Fire, FireLast, Rechamber, Reload, ReloadEmpty, ReloadStart, ReloadLoop, ReloadEnd, Draw, Holster, Melee, Inspect, ThrowStart, ThrowEnd, Special,
        /// <summary>Optional. Idle with the action locked open: play instead of Idle while the magazine is empty.</summary>
        IdleEmpty }

    [Serializable] public struct VmClip
    {
        public VmAction action;
        public AnimationClip clip;
        [Tooltip("Named moments in seconds of clip time, e.g. magout, magin, bolt. Drives reload sounds")] public VmMoment[] moments;
    }
    [Serializable] public struct VmMoment { public string name; public float time; }
}
