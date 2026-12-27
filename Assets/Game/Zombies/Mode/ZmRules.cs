using UnityEngine;

namespace Hardscope
{
    /// <summary>The numbers of the mode. Pure functions, so they can be tested and tuned in one place.</summary>
    public static class ZmRules
    {
        /// <summary>With friends: so many at most at once; how many more come for two, three and four; seconds on the floor before one is out, seconds a friend kneels beside one, and what it pays.</summary>
        public const int MostAlive = 32, LiftPoints = 100; public const float BleedSeconds = 40f, LiftSeconds = 3f;
        public static float More(int people) => people switch { < 2 => 1f, 2 => 1.6f, 3 => 2.1f, _ => 2.6f };
        public const int MaxAlive = 24, Planks = 6, StartPoints = 500, FirstBruteRound = 10;
        public const int HitPoints = 10, KillPoints = 60, HeadshotPoints = 100, KnifePoints = 130, BoardPoints = 10, NukePoints = 400, BarricadePoints = 200, BrutePoints = 500;
        /// <summary>The special ones of a map (ZmSheet). Clean: the weakness was played, a head for the Detail, the middle of the breath for the Wailer. Cloud: a Burster's gas took three others.</summary>
        public const int SpecialPoints = 150, CleanPoints = 300, VestPoints = 50, HushPoints = 50, CloudPoints = 250;
        public const float PlayerHealth = 150f, IronhideHealth = 250f, WalkerDamage = 45f, HoundDamage = 40f, BruteDamage = 95f, DetailDamage = 60f, WailerDamage = 30f;
        public const float DownSeconds = 5f, PowerUpSeconds = 30f, PowerUpLife = 26f;
        /// <summary>Seconds between two blows of a horde: they land one after another.</summary>
        public const float StrikeGap = 0.22f;
        /// <summary>Bullets to the head hurt the undead this much more than WeaponDef.headMul already says.</summary>
        public const float HeadMul = 2f;

        /// <summary>The quiet after a round, to buy and to mend: short at first, when there is neither money nor much broken.</summary>
        public static float Breather(int round) => round switch { 1 => 7f, 2 => 9f, _ => 11f };
        /// <summary>From the number in the middle of the screen until the first one sets out; and how many of the first come from far away.</summary>
        public const float LeadIn = 3.5f; public const int FromAfar = 3;

        public static float Health(int round) => round < 10 ? 50f + 100f * round : 950f * Mathf.Pow(1.1f, round - 9);

        /// <summary>Undead in a normal round: 6, 8, 13, 18, 24, 27, 28, 28, 29, 33, then growing.</summary>
        public static int Count(int round)
        {
            var mul = Mathf.Max(1f, round / 5f) * (round >= 10 ? round * 0.15f : 1f);
            var n = 24 + (int)(3f * mul + 0.001f);
            return round switch { 1 => (int)(n * 0.25f), 2 => (int)(n * 0.3f), 3 => n / 2, 4 => (int)(n * 0.7f), 5 => (int)(n * 0.9f), _ => n };
        }

        public static float SpawnDelay(int round) => Mathf.Max(0.12f, 2f * Mathf.Pow(0.95f, round - 1));

        public const float RunFrom = 6f, RunAll = 14f, JogFrom = 3f, JogAll = 7f;
        /// <summary>Walkers early, joggers from round 4, nothing but joggers in round 7, then sprinters: every other one in round 10, all of them from 14. A person on a trackpad shoots a jogger while walking backwards, from a sprinter they have to run; so the sprinters come slowly. roll is 0-1.</summary>
        public static UndeadGait Gait(int round, float roll, float runFrom = RunFrom, float runAll = RunAll, float jogFrom = JogFrom, float jogAll = JogAll)
        {
            var sprint = Mathf.InverseLerp(runFrom, runAll, round); var jog = Mathf.InverseLerp(jogFrom, jogAll, round);
            if (roll < sprint) return UndeadGait.Sprint;
            roll = (roll - sprint) / Mathf.Max(0.001f, 1f - sprint);
            if (roll < jog) return UndeadGait.Jog;
            return (roll - jog) / Mathf.Max(0.001f, 1f - jog) < 0.65f - 0.2f * round ? UndeadGait.Shamble : UndeadGait.Walk;
        }

        /// <summary>Metres per second the mode wants; bodies play their clip a little faster or slower to match.</summary>
        public static float Speed(UndeadGait g) => g switch { UndeadGait.Shamble => 0.95f, UndeadGait.Walk => 1.6f, UndeadGait.Jog => 3.4f, UndeadGait.Sprint => 5.4f, _ => 1.15f };

        public static int HoundCount(int nth) => Mathf.Min(6 + 3 * (nth - 1), 20);
        public static int HoundsAlive(int nth) => Mathf.Min(2 + nth, 6);
        public static float HoundHealth(int round) => Mathf.Min(Health(round) * 0.6f, 1600f);
        /// <summary>First at round 5 or 6, then every four or five rounds.</summary>
        public static int NextHoundRound(int last, float roll) => (last == 0 ? 5 : last + 4) + (roll < 0.5f ? 0 : 1);

        public static float BruteHealth(int round) => Health(round) * 5f;
        public static int Brutes(int round, int roundsSinceLast, float roll, int first = FirstBruteRound)
        {
            if (first <= 0 || round < first) return 0;
            return round == first || roundsSinceLast >= 3 || roll < 0.45f ? Mathf.Min(1 + (round - first) / 7, 4) : 0;
        }

        public static int RepairCap(int round) => Mathf.Min(500, 50 * round);

        // ---- The special ones ----
        /// <summary>The Detail walks fast and never runs; the others in no hurry.</summary>
        public const float DetailSpeed = 2.2f, BursterSpeed = 1.5f, WailerSpeed = 1.4f;
        /// <summary>Seconds from the lifted arm to his blow, and how long before it he is set: he turns and follows no more, so a step aside is enough.</summary>
        public const float DetailWarn = 0.7f, DetailSet = 0.4f;
        /// <summary>His vest: how much of a hit to the body comes through while it holds, and after how many times his own health in hits it breaks.</summary>
        public const float VestLets = 0.25f, VestHolds = 0.8f;
        /// <summary>Metres from which a Burster starts to swell, seconds until he bursts, metres of the burst, and what is left of the player's health by it: near, at the edge.</summary>
        public const float SwellFrom = 2.3f, SwellFor = 1.2f, BurstReach = 3.2f, BurstNear = 50f, BurstEdge = 12f;
        /// <summary>The cloud: metres, seconds, damage a second to the player, how fast one still walks in it; and what burst and cloud do to the dead, in healths of an ordinary one of the round (the cloud a second).</summary>
        public const float GasReach = 3f, GasFor = 5f, GasDamage = 14f, GasSlow = 0.6f, BurstOnDead = 0.7f, GasOnDead = 0.25f;
        /// <summary>The Wailer: how far off she stands, seconds she breathes in, screams, is out of breath when she was hit, waits for the next; seconds without lamps, metres of dark, seconds the others run.</summary>
        public const float WailNear = 9f, WailFar = 17f, BreathFor = 1.5f, ScreamFor = 1.6f, ChokeFor = 2.2f, WailAgain = 16f, DarkFor = 6f, DarkReach = 16f, FrenzyFor = 4.5f;
        /// <summary>What a burst does to the player so far away.</summary>
        public static float Burst(float metres) => metres > BurstReach ? 0f : Mathf.Lerp(BurstNear, BurstEdge, Mathf.InverseLerp(1f, BurstReach, metres));

        /// <summary>Chance that a kill drops a power-up; the budget per round is DropsPerRound.</summary>
        public const float DropChance = 0.028f;
        /// <summary>The same for one whose weakness was played.</summary>
        public const float CleanDrop = 0.12f;
        public const int DropsPerRound = 4;

        // ---- The crate that learns ----
        /// <summary>What a gun out of the crate is worth: 0 what hangs near the start, 1 a fair gun, 2 a strong one, 3 one that no wall sells. Below 2 it is a dud.</summary>
        public static int CrateTier(string gun) => gun switch { "arc" or "inferno" => 3, "ak" or "lmg" or "reaper" or "gl6" => 2, "smg9" or "spx" or "carbine" or "longbow" => 1, _ => 0 };
        public const int MostDuds = 2;
        /// <summary>0 at the start, where every gun has its own weight and no more, to 1: a late round and the whole house open.</summary>
        public static float CrateLuck(int round, float open) => 0.6f * Mathf.InverseLerp(3f, 18f, round) + 0.4f * Mathf.Clamp01(open);
        public static float CrateWeight(int tier, float luck) => Mathf.Lerp(1f, tier switch { 0 => 0.15f, 1 => 0.5f, 2 => 1.5f, _ => 2.5f }, luck);
    }
}
