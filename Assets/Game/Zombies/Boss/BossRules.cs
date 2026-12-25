using UnityEngine;

namespace Hardscope
{
    /// <summary>The numbers of the bosses, in one place. Pure functions.</summary>
    public static class BossRules
    {
        /// <summary>Nothing a boss does hits sooner than this after it can be seen and heard.</summary>
        public const float LeastWarning = 0.7f;
        /// <summary>What a blow costs. The hero has 150, with Ironhide 250: two mistakes hurt, the third one puts them down.</summary>
        public const float Blow = 65f, Hard = 72f, Grasp = 50f, Ember = 12f;
        /// <summary>The first visit finds a hero without Ironhide: his blows cost less until round 10, so that it takes four.</summary>
        public static float Force(int round) => round < 10 ? 0.75f : 1f;
        /// <summary>After a blow of his the next one of the boss does nothing for so long: roots and shears never land together.</summary>
        public const float Mercy = 0.75f;
        public const int Points = 1000, FirstButler = 7, FirstGardener = 12, Every = 5, Both = 27;

        /// <summary>Who comes in this round by himself: round 7 the Butler, 12 the Gardener, then every fifth round one of them by turns, from 27 on both.</summary>
        public static (bool butler, bool gardener) Due(int round)
        {
            if (round < FirstButler || (round - FirstButler) % Every != 0) return (false, false); if (round >= Both) return (true, true); var first = (round - FirstButler) / Every % 2 == 0; return (first, !first);
        }
        /// <summary>Two at once share it: each has so much of what he has alone.</summary>
        public const float Together = 0.62f;
        /// <summary>Whoever came by himself gives up after so long and is gone: somebody with a pistol can run and live.</summary>
        public const float Patience = 210f;

        /// <summary>Grows by 7 % a round, slower than the dead (10 %): a better gun must be worth its price.</summary>
        public static float Health(UndeadKind kind, int round) => kind switch
        {
            UndeadKind.Butler => 2000f * Growth(round, FirstButler),
            UndeadKind.Gardener => 4800f * Growth(round, FirstGardener),
            _ => 9000f * Growth(round, 14)
        };
        static float Growth(int round, int from) => Mathf.Clamp(Mathf.Pow(1.07f, round - from), 0.75f, 8f);

        /// <summary>What a blow takes, as a share of a boss's whole health, for everything that kills the others at once. Below 0: it is no such thing and counts by itself.</summary>
        public static float Share(in DamageInfo d, bool deathblow)
        {
            if ((d.Flags & ShotFlags.Ash) != 0) return 0.12f;                                             // the Nuke
            if ((d.Flags & ShotFlags.Temper) != 0) return d.Type switch { DamageType.Fire => 0.0015f, DamageType.Electric => 0.002f, DamageType.Explosion => 0.002f, _ => 0f };      // the effect of a twice forged gun, about twice a second
            if (d.Type == DamageType.Electric && !d.Attacker) return 0.008f;                              // a trap, four times a second
            if (deathblow && d.Type != DamageType.Fire) return 0.011f;                                    // every bullet a good hit
            return -1f;
        }
        /// <summary>One trigger pull, one grenade, never takes more than this share.</summary>
        public const float MostAtOnce = 0.05f;

        /// <summary>However strong the gun: what comes in faster than this counts for a quarter, and of that no more than Over of the rate. So a forged gun shortens the fight to about a minute, but does not skip it. As a share: at once, and a second. The General is open for eight seconds at a time only, so it is less with him; the Butler hides behind his tray half of the time, so it is more.</summary>
        public static (float start, float rate) Flood(UndeadKind kind) => kind switch { UndeadKind.General => (0.04f, 0.0055f), UndeadKind.Gardener => (0.06f, 0.014f), _ => (0.08f, 0.02f) };
        public const float FloodRest = 0.25f, Over = 0.4f;

        /// <summary>While a boss is here fewer others are.</summary>
        public const int Others = 2;
        /// <summary>Seconds between two of them: enough to keep one moving, not so many that nobody gets to shoot at him.</summary>
        public const float OthersEvery = 12f;
    }
}
