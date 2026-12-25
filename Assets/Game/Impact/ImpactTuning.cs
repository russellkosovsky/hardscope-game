namespace Hardscope
{
    /// <summary>What gives way to what. A higher rank is played first and may use more of the budget.</summary>
    public enum FeltRank { Faint, World, Reward, Blast, Hurt, Vital }

    /// <summary>One thing for the hand: a moment, a dying shake, or both together.</summary>
    public struct Felt
    {
        /// <summary>The cause, for logs and tests.</summary>
        public string Why;
        public FeltRank Rank;
        public HapticKind Kind; public float Strength;
        public RumbleLane Lane; public float Shake, Seconds;
        public float At;
        /// <summary>Played even when the player is dead or watching a replay: death itself and the result of the match.</summary>
        public bool Always;
    }

    /// <summary>Every number of the impact module. Strengths are 0-1, times in seconds, distances in metres.</summary>
    public static class ImpactTuning
    {
        // ---- The budget. Energy = strength squared times how long it lasts. ----
        /// <summary>The most that can be spent at once: about one close explosion.</summary>
        public const float Tank = 0.6f;
        /// <summary>Energy that comes back per second. This is the long-run limit on how much the pad moves for the world.</summary>
        public const float Refill = 0.3f;
        /// <summary>A dying shake carries less than a steady one of the same length.</summary>
        public const float ShakeShare = 0.4f;
        /// <summary>Weaker than this share of what was asked is not worth playing; hits are played at least this strong, vital things always in full.</summary>
        public const float LeastShare = 0.5f;
        /// <summary>What a rank must leave in the tank for those above it.</summary>
        public static float Reserve(FeltRank r) => r switch { FeltRank.Faint => 0.36f, FeltRank.World => 0.24f, FeltRank.Reward => 0.12f, FeltRank.Blast => 0.05f, _ => 0f };
        /// <summary>How long a moment itself lasts, for the budget.</summary>
        public static float Length(HapticKind k) => k switch { HapticKind.Death => 0.4f, HapticKind.RoundStart => 0.3f, HapticKind.Explosion => 0.25f, HapticKind.HurtHeavy => 0.12f, HapticKind.Medal => 0.08f, _ => 0.05f };

        // ---- Room for the important things. ----
        /// <summary>After an own shot, faint things are dropped and rewards wait this long, plus HandKick times the gun's kick.</summary>
        public const float HandQuiet = 0.05f, HandKick = 0.07f;
        /// <summary>What an own shot takes from the budget, times its kick squared. Never below what blasts must leave.</summary>
        public const float HandCost = 0.04f;
        /// <summary>The world shakes this much of its strength while the player is firing.</summary>
        public const float WorldUnderFire = 0.5f;
        /// <summary>After a hit, a blast or anything vital, lower ranks stay away this long.</summary>
        public const float HeavyQuiet = 0.1f;
        /// <summary>A reward waits at most this long for a quiet moment, then plays anyway.</summary>
        public const float LongestWait = 0.4f;
        /// <summary>Between two faint things, and between two of the world's.</summary>
        public const float FaintGap = 0.14f, WorldGap = 0.12f;
        /// <summary>Anything below this would not be felt.</summary>
        public const float Threshold = 0.06f;

        // ---- Being hit. ----
        /// <summary>Strength of a scratch, and the share of full health in one hit that counts as the strongest.</summary>
        public const float HurtLeast = 0.35f, HurtMostAt = 0.6f;
        /// <summary>A hit that takes this share of health, or comes from a big calibre, is a heavy one.</summary>
        public const float HeavyShare = 0.42f, HeavyCalibre = 1.2f;
        /// <summary>Hits add up: each leaves its share of health behind as pain, which halves in PainHalf and adds PainGain times itself to the next one.</summary>
        public const float PainHalf = 0.7f, PainGain = 0.5f;
        /// <summary>The second thud of a claw: how much later and how strong.</summary>
        public const float ClawGap = 0.09f, ClawSecond = 0.75f;
        /// <summary>Burning and electricity hurt many times a second; they are felt this often.</summary>
        public const float BurnGap = 0.25f;
        /// <summary>Between the three stings of a shock. The engine counts the same kind within 60 ms as one.</summary>
        public const float ShockGap = 0.065f;
        /// <summary>A fall that hurts, on top of the landing that the player module plays in the same frame.</summary>
        public const float FallShare = 0.4f;
        public static float Calibre(WeaponDef w) => !w ? 1f : w.weaponClass switch { WeaponClass.Pistol or WeaponClass.Smg => 0.85f, WeaponClass.Lmg => 1.1f, WeaponClass.Shotgun => 1.25f, WeaponClass.Sniper => 1.4f, _ => 1f };

        // ---- Blasts. ----
        /// <summary>A frag's blast radius. Others are bigger or smaller by the square root of theirs over this.</summary>
        public const float FragRadius = 7f;
        /// <summary>Fades to nothing at this many blast radii. With WorldLeast a frag is felt out to about 27 m. The game delays sound only beyond 45 m, so feel and sound arrive together.</summary>
        public const float BlastReach = 5f;
        /// <summary>How fast it fades with distance.</summary>
        public const float BlastFade = 1.5f;
        /// <summary>Weaker than this it is only the ground trembling, not a blast.</summary>
        public const float BlastNear = 0.25f;
        /// <summary>Every blast shakes this long, the strongest BlastRing longer. One that comes within BlastSoon of the last has no ring: the shells of a mortar strike land 0.35 to 0.7 s apart and are felt one by one.</summary>
        public const float BlastShake = 0.3f, BlastRing = 0.5f, BlastSoon = 1f;
        /// <summary>A radius from here on, or a camera shake this strong, is a nuke.</summary>
        public const float NukeRadius = 50f, NukeShake = 2f;

        // ---- Around the player. ----
        /// <summary>A bullet this close to the head is a flick in the hand: strength at the head, strength at that distance, and what a sniper's is multiplied by.</summary>
        public const float MissDistance = 1.4f, MissNear = 0.35f, MissFar = 0.12f, MissSniper = 1.5f;
        /// <summary>Camera shakes from the world (boss steps, gates, the press) times this.</summary>
        public const float WorldShake = 0.8f;
        /// <summary>Weaker shakes and blasts than this are left out: the engine plays even the faintest thing at a third of its strength, so a far tremor would feel nearer than it is.</summary>
        public const float WorldLeast = 0.1f;
        /// <summary>A camera shake this close to a blast or a moment of the same frame is its other half and is not felt twice.</summary>
        public const float SamePlace = 3f;
        /// <summary>A gunship passing over, felt once as it comes nearest: how near that must be, its strength right above, and how long the flutter lasts.</summary>
        public const float FlybyReach = 55f, FlybyStrength = 0.5f, FlybySeconds = 0.9f;
        /// <summary>Whoever is in the air this far above the player is an aircraft.</summary>
        public const float FlybyAbove = 10f;
        /// <summary>A flash that whitens at least this much is felt.</summary>
        public const float FlashLeast = 0.25f;
        /// <summary>Thunder at once, and thunder that takes ThunderLate to arrive.</summary>
        public const float ThunderClose = 0.2f, ThunderFar = 0.08f, ThunderLate = 3.4f;
        /// <summary>Crackle of a running trap: how near, how strong, and the shortest and longest pause.</summary>
        public const float TrapNear = 5f, TrapStrength = 0.28f, TrapGapLeast = 0.25f, TrapGapMost = 0.65f;
        /// <summary>The hand gets used to it: after this many seconds beside the trap the pauses are twice as long, after twice as many three times, and so on up to TrapSlowest.</summary>
        public const float TrapTire = 5f, TrapSlowest = 4f;

        // ---- Rewards. ----
        /// <summary>A medal comes this long after the kill it is for, so that both are felt. Medals within that time are one.</summary>
        public const float MedalDelay = 0.2f;
        /// <summary>The next medal waits until this long after the last one.</summary>
        public const float MedalGap = 0.4f;
        /// <summary>Points at which a medal is at its strongest.</summary>
        public const float MedalPoints = 150f;

        /// <summary>The wave of the Zombies' Nuke in the hand: seconds after the flash, blow, shake and how long that shake lasts. Nothing in the breath before it, then it swells while the ring is near and dies away with it.</summary>
        public static readonly (float at, float blow, float shake, float seconds)[] Ring = { (0f, 0.9f, 0.35f, 0.3f), (0.14f, 0f, 0.6f, 0.35f), (0.3f, 0f, 0.85f, 0.5f), (0.62f, 0f, 0.5f, 0.6f), (1.05f, 0f, 0.25f, 0.9f) };

        /// <summary>How a place's moments feel, and how far away. Reach 0 = wherever the player is.</summary>
        public static (Felt felt, float reach) Of(WorldMoment m) => m switch
        {
            // The main breaker slams shut under the hand and the mains run up; then every relay in the house is a click, fainter the farther it is.
            WorldMoment.PowerOn => (Make("power", HapticKind.Explosion, 0.8f, 0.45f, 1.4f, FeltRank.Reward), 0f),
            WorldMoment.PowerBank => (Make("relay", HapticKind.Reload, 0.8f, 0f, 0f, FeltRank.World), 60f),
            WorldMoment.TrapStart => (Make("trap", HapticKind.TriggerBreak, 0.6f, 0.4f, 0.3f, FeltRank.World), 12f),
            WorldMoment.CrateOpen => (Make("crate opens", HapticKind.Pickup, 0.5f, 0f, 0f, FeltRank.Reward), 6f),
            WorldMoment.RoundStroke => (Make("round stroke", HapticKind.Tick, 0.45f, 0f, 0f, FeltRank.Faint), 6f),
            WorldMoment.CrateTick => (Make("crate tick", HapticKind.Tick, 0.25f, 0f, 0f, FeltRank.Faint), 4f),
            WorldMoment.CrateReady => (Make("crate ready", HapticKind.Pickup, 0.8f, 0f, 0f, FeltRank.Reward), 6f),
            WorldMoment.CrateLeave => (Make("crate leaves", HapticKind.Land, 0.5f, 0.35f, 0.4f, FeltRank.World), 12f),
            WorldMoment.ForgeReady => (Make("forge ready", HapticKind.Pickup, 0.9f, 0.3f, 0.3f, FeltRank.Reward), 10f),
            WorldMoment.PowerUp => (Make("power-up", HapticKind.Pickup, 0.8f, 0f, 0f, FeltRank.Reward), 0f),
            WorldMoment.HoundStrike => (Make("hound", HapticKind.Explosion, 0.5f, 0.35f, 0.3f, FeltRank.World), 30f),
            WorldMoment.Nuke => (Make("zm nuke click", HapticKind.TriggerBreak, 0.8f, 0f, 0f, FeltRank.Vital), 0f),
            WorldMoment.NukeCountdown => (Make("nuke countdown", HapticKind.Land, 0.7f, 0f, 0f, FeltRank.Reward), 0f),
            _ => default
        };
        static Felt Make(string why, HapticKind kind, float strength, float shake, float seconds, FeltRank rank, RumbleLane lane = RumbleLane.World) => new() { Why = why, Kind = kind, Strength = strength, Shake = shake, Seconds = seconds, Rank = rank, Lane = lane };
    }
}
