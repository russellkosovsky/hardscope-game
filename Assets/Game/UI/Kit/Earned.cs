using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Headshots per gun, for camos that are earned. Counted while a match runs and added to the player's record when it is over or left. Only the player's own, and only soldiers:
    /// bots, Zombies and the range do not count.
    /// </summary>
    public static class Earned
    {
        static readonly Dictionary<string, int> Fresh = new(); static IMatch _in;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Start() { Fresh.Clear(); Now.Clear(); _in = null; GameEvents.ActorKilled -= Count; GameEvents.ActorKilled += Count; Application.quitting -= Bank; Application.quitting += Bank; }

        public static int Headshots(string gun) => GameSettings.Data.gunHeadshots.Find(g => g.gun == gun)?.count ?? 0;
        public static bool Open(CamoDef camo, string gun) => camo == null || Headshots(gun) >= camo.Headshots;
        /// <summary>The guns that turned gold in the match that has just ended.</summary>
        public static readonly List<string> Now = new();
        /// <summary>Its gold has been earned and nobody has looked at it yet. The class page marks the way there.</summary>
        public static bool IsNew(string gun) => GameSettings.Data.gunHeadshots.Exists(g => g.gun == gun && g.news);
        public static void Seen(string gun) { if (GameSettings.Data.gunHeadshots.Find(g => g.gun == gun) is { news: true } n) n.news = false; }
        /// <summary>"Gold earned: VK-4 Carbine, P9", or nothing.</summary>
        public static string Line(IEnumerable<string> guns) { var names = string.Join(", ", guns.Select(WeaponCatalog.Get).Where(w => w).Select(w => w.displayName)); return names == "" ? "" : "Gold earned: " + names; }
        public static string News => Line(GameSettings.Data.gunHeadshots.Where(g => g.news).Select(g => g.gun));

        static void Count(KillInfo k)
        {
            if (!k.Headshot || !k.Killer || !k.Killer.IsLocalPlayer || !k.Victim || !k.Victim.IsHostileTo(k.Killer) || k.Final.Type != DamageType.Bullet || !k.Final.Weapon) return;
            if (Match.Current == null || Match.Current.Mode == GameMode.Zombies || GameSession.Config.scene == MenuHooks.PracticeScene) return;
            var id = k.Final.Weapon.id; Fresh.TryGetValue(id, out var n); Fresh[id] = n + 1;
        }
        /// <summary>Once per frame.</summary>
        public static void Watch() { var m = Match.Current; if (Fresh.Count > 0 && (m != _in && _in != null || m == null || m.Phase == MatchPhase.Ended)) Bank(); if (m != null && m != _in) Now.Clear(); _in = m; }
        static void Bank()
        {
            if (Fresh.Count == 0) return; var all = GameSettings.Data.gunHeadshots; foreach (var (id, n) in Fresh) { var g = all.Find(x => x.gun == id); if (g == null) all.Add(g = new GunCount { gun = id }); var was = g.count; g.count += n; if (Gear.Camos.Any(c => was < c.Headshots && g.count >= c.Headshots)) { g.news = true; Now.Add(id); } }
            Fresh.Clear(); GameSettings.Save();
        }
    }
}
