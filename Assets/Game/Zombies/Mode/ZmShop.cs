using System;
using System.Globalization;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What a map sells and for how much (ZmSheet.shop). What stands here holds for a map that says nothing, and is how Blackridge has always been: guns where its markers are, a crate that never learns, one step of the Forge.</summary>
    [Serializable]
    public sealed class ZmShop
    {
        /// <summary>The guns on the walls. With a list here the map's own markers only say where: one with the same gun and zone wins over "at".</summary>
        public Wall[] walls = Array.Empty<Wall>();
        /// <summary>at: "x y z yaw", the middle of the gun on the wall. look: "" chalk, "stand" on a board of its own, "cage" behind bars. ammo: price of filling it up, 0 = half the gun.</summary>
        [Serializable] public sealed class Wall { public string gun, zone, at, look; public int cost, ammo; }
        /// <summary>The guns are drawn on the walls like signs, for a newcomer who does not know what the white lines are: larger than life, with a thick line, the price in chalk above, and they glow a little as one comes near (ZmSign). Without it: life size and nothing else, as on Blackridge.</summary>
        public bool signs;
        /// <summary>The light over the crate, by which one finds it.</summary>
        public string crateLight = "zm/box_light";
        /// <summary>Doors and tonics that cost something else here than their marker or the tonic itself says. what: the two zones of the door as its marker has them, or the tonic's id.</summary>
        public Price[] prices = Array.Empty<Price>(); [Serializable] public sealed class Price { public string what; public int cost; }
        public int PriceOf(string what, int usual) => Array.Find(prices, p => p.what == what)?.cost ?? usual;
        /// <summary>Guns that hit the dead harder on this map than their own numbers say.</summary>
        public Force[] force = Array.Empty<Force>(); [Serializable] public sealed class Force { public string gun; public float mul = 1f, once, twice; }
        /// <summary>once, twice: what the Forge makes of this gun's damage the first and the second time, 0 = as with every other (twice, four times). For a gun that is a wonder from the start. Returns the factor on top of what the forged gun does by itself.</summary>
        public float Forged(WeaponDef gun, int step) { if (!gun || step <= 0) return 1f; foreach (var f in force) if (f.gun == gun.id) return step == 1 ? f.once > 0f ? f.once / gun.forgeDamageMul : 1f : f.twice > 0f ? f.twice / (gun.forgeDamageMul * Tempering.Damage) : 1f; return 1f; }
        /// <summary>What the ARC-9's arc still has after each jump, 0 = as the gun has it.</summary>
        public float arcHands;
        /// <summary>Filling up a gun that has been in the Forge once, twice.</summary>
        public int forgedAmmo = 4500, temperedAmmo = 4500;
        /// <summary>From this round on the Forge takes a gun a second time, 0 = never; what that costs, and what another effect does.</summary>
        public int forgeAgainFrom; public int forgeAgain = 15000, drawAgain = 2500;
        /// <summary>Seconds a finished gun lies in the Forge before it keeps it.</summary>
        public float forgeWaits = ZmForge.WaitSeconds;
        /// <summary>The crate gives better guns with every round and every zone opened, and never three duds in a row.</summary>
        public bool crateLearns;
        /// <summary>A cabinet that fills up any gun: "x y z yaw" of its back edge on the floor, "" = none; and what it takes for a plain one that hangs on no wall.</summary>
        public string locker = ""; public int crateAmmo = 1000;

        public static (Vector3 at, float yaw) Place(string text) { var n = Array.ConvertAll(text.Split(' ', StringSplitOptions.RemoveEmptyEntries), x => float.Parse(x, CultureInfo.InvariantCulture)); return (new Vector3(n[0], n[1], n[2]), n[3]); }
        public Wall Of(string gun) => Array.Find(walls, w => w.gun == gun);
        public float Mul(string gun) { foreach (var f in force) if (f.gun == gun) return f.mul; return 1f; }

        /// <summary>Points for filling up this gun. step: how often it has been in the Forge.</summary>
        public int Ammo(WeaponDef gun, int step, int wallCost = 0)
        {
            var wonder = ZmRules.CrateTier(gun.id) == 3 && Of(gun.id) == null && step > 0 ? 1.4f : 1f; if (step > 0) return Mathf.RoundToInt((step > 1 ? temperedAmmo : forgedAmmo) * wonder / 100f) * 100;
            var w = Of(gun.id); if (w != null && w.ammo > 0) return w.ammo; var cost = wallCost > 0 ? wallCost : w?.cost ?? 0; return cost > 0 ? Mathf.Max(50, cost / 2 / 10 * 10) : crateAmmo;
        }
    }
}
