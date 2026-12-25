using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What each kind of bot carries, and who turns up for which mode.</summary>
    public static class BotKit
    {
        static readonly BotStyle[] Squad = { BotStyle.Sniper, BotStyle.Rusher, BotStyle.Objective, BotStyle.Flanker, BotStyle.Anchor, BotStyle.Rusher }, Siege = { BotStyle.Objective, BotStyle.Rusher, BotStyle.Objective, BotStyle.Sniper, BotStyle.Anchor, BotStyle.Flanker }, Marksmen = { BotStyle.Sniper, BotStyle.Flanker, BotStyle.Sniper, BotStyle.Rusher, BotStyle.Sniper, BotStyle.Objective };
        public static BotStyle StyleFor(GameMode mode, int seat) => (mode switch { GameMode.Domination => Siege, GameMode.SnipersOnly => Marksmen, _ => Squad })[seat % 6];

        /// <summary>For measuring: the same classes with bare guns.</summary>
        public static bool Bare;

        /// <summary>One bot's class for the whole match: guns and perks by temperament, parts and paint by temperament and level.</summary>
        public static Loadout For(BotStyle style, BotDifficulty level)
        {
            static T Any<T>(params T[] o) => o[Random.Range(0, o.Length)];
            var l = new Loadout { name = style.ToString(), lethal = Any(LethalType.Frag, LethalType.Frag, LethalType.Sticky), tactical = Any(TacticalType.Flash, TacticalType.Smoke), secondary = Any("p9", "p9", "r357") };
            switch (style)
            {
                case BotStyle.Rusher: l.primary = Any("smg9", "smg45", "smg9", "spx"); l.perks.AddRange(new[] { "swift", "sleight", "padded" }); break;
                case BotStyle.Anchor: l.primary = Any("lmg", "ak", "carbine"); l.perks.AddRange(new[] { "padded", "steady", "sleight" }); break;
                case BotStyle.Sniper: l.primary = Any("longbow", "longbow", "warden", "reaper"); l.perks.AddRange(new[] { "steady", "swift", "ghost" }); break;
                case BotStyle.Flanker: l.primary = Any("smg45", "carbine", "ak"); l.perks.AddRange(new[] { "ghost", "swift", "sleight" }); break;
                default: l.primary = Any("carbine", "ak", "carbine"); l.perks.AddRange(new[] { "padded", "sleight", "steady" }); break;
            }
            Dress(l, style, level); Paint(l, level); return l;
        }
        /// <summary>The same class for the man in the same seat on the other side, in paint of his own.</summary>
        public static Loadout Twin(Loadout of, BotDifficulty level) { var l = of.Clone(); Paint(l, level); return l; }

        /// <summary>What each kind likes on its gun; named twice, liked twice as much. What the gun does not take is left out: a sniper rifle keeps its scope, a shotgun is always bare.</summary>
        static string[] Likes(BotStyle s) => s switch
        {
            BotStyle.Rusher => new[] { "brake", "brake", "extended", "extended", "dot" }, BotStyle.Flanker => new[] { "suppressor", "suppressor", "suppressor", "suppressor", "dot", "extended" }, BotStyle.Anchor => new[] { "3x", "3x", "3x", "3x", "brake", "extended" },
            BotStyle.Sniper => new[] { "suppressor", "suppressor", "brake", "extended" }, _ => new[] { "holo", "holo", "dot", "extended", "brake", "suppressor" }
        };

        static readonly string[] Paints = Gear.Camos.Where(c => c.Headshots == 0).Select(c => c.Id).ToArray();
        /// <summary>About half of all bots carry a part, recruits seldom, veterans mostly.</summary>
        static void Dress(Loadout l, BotStyle style, BotDifficulty level)
        {
            var (any, more) = level switch { BotDifficulty.Recruit => (0.2f, 0.1f), BotDifficulty.Regular => (0.5f, 0.3f), BotDifficulty.Hardened => (0.6f, 0.4f), _ => (0.75f, 0.55f) };
            var gun = Arsenal.Get(l.primary); var on = l.primaryGear; if (!Gear.Parts.Any(p => p.Fits(gun))) { gun = Arsenal.Get(l.secondary); on = l.secondaryGear; }
            var likes = Likes(style).Where(id => Gear.Part(id).Fits(gun)).ToList();
            for (var chance = any; likes.Count > 0 && Random.value < chance; chance = more) { var p = Gear.Part(likes[Random.Range(0, likes.Count)]); on[p.Slot] = p.Id; likes.RemoveAll(id => Gear.Part(id).Slot == p.Slot); }
            if (l.primaryGear.muzzle == "suppressor" && l.secondary == "p9") l.secondaryGear.muzzle = "suppressor";   // whoever likes it quiet likes it quiet with the pistol too
            if (Bare) { l.primaryGear = new GunSetup(); l.secondaryGear = new GunSetup(); }
        }
        /// <summary>One in three wears paint, and only a veteran now and then gold.</summary>
        static void Paint(Loadout l, BotDifficulty level) => l.primaryGear.camo = l.secondaryGear.camo = Bare || Random.value >= 1f / 3f ? "" : level == BotDifficulty.Veteran && Random.value < 0.1f ? "gold" : Paints[Random.Range(0, Paints.Length)];
    }
}
