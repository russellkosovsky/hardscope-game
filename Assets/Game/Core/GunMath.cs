using UnityEngine;

namespace Hardscope
{
    /// <summary>What a gun's numbers mean for a player: for tests, tables and the bars in the loadout screen.</summary>
    public static class GunMath
    {
        /// <summary>Hits at this range that take 100 health, all pellets on target.</summary>
        public static int Hits(WeaponDef g, float range, HitZone zone = HitZone.Chest) { var d = g.DamageAt(range) * g.ZoneMul(zone) * Mathf.Max(1, g.pellets); return d <= 0f ? 999 : Mathf.CeilToInt(100f / d - 1e-4f); }
        /// <summary>Seconds from the first hit to the last.</summary>
        public static float TimeToKill(WeaponDef g, float range) => (Hits(g, range) - 1) * (g.rechamberTime > 0f ? g.rechamberTime + 0.05f : g.ShotInterval);
        /// <summary>Seconds from the press to a shot that goes where the sights point.</summary>
        public static float TimeToAim(WeaponDef g) => g.adsInTime * g.accurateAt;
        /// <summary>Degrees the view has climbed after so many shots in one burst, sights up, standing.</summary>
        public static float Climb(WeaponDef g, int shots) { var p = g.recoilPattern; if (p == null || p.Length == 0) return 0f; var loop = Mathf.Min(4, p.Length); var sum = 0f; for (var i = 0; i < shots; i++) sum += p[i < p.Length ? i : p.Length - loop + (i - p.Length) % loop].y; return sum; }
        /// <summary>The farthest range at which it still kills with as few hits as up close.</summary>
        public static float FullPower(WeaponDef g, float until = 150f) { var best = Hits(g, 0f); for (var r = 0f; r < until; r += 0.5f) if (Hits(g, r) > best) return r; return until; }
    }
}
