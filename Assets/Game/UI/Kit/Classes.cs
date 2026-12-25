using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardscope
{
    /// <summary>The player's classes in one list, so that a number means the same class everywhere: first the five default ones, which can be changed and put back, then up to five custom ones with names of their own.</summary>
    public static class Classes
    {
        public const int Defaults = 5, Most = 10, PerkSlots = 3, LongestName = 14;
        public static readonly (string id, string name, string help)[] Perks =
        {
            ("swift", "Swift", "Move and sprint faster"), ("sleight", "Sleight", "Reload in half the time"), ("steady", "Steady", "Raise the sights faster, sway less"),
            ("padded", "Padded", "Take less damage from explosives"), ("ghost", "Ghost", "Stay off enemy Recon"), ("scavenger", "Scavenger", "Pick up ammo from the fallen")
        };
        static Loadout Make(string name, string p, string s, LethalType l, TacticalType t, params string[] perks) => new() { name = name, primary = p, secondary = s, lethal = l, tactical = t, perks = new List<string>(perks) };
        /// <summary>As a new player gets it: from the house settings if they bring classes, else one of these.</summary>
        static Loadout Default(int i)
        {
            var house = GameSettings.Fresh().classes; if (i < house.Count) return house[i];
            return i switch
            {
                0 => Make("Quickscope", "longbow", "p9", LethalType.Sticky, TacticalType.Flash, "steady", "sleight", "swift"),
                1 => Make("Assault", "carbine", "p9", LethalType.Frag, TacticalType.Flash, "swift", "sleight", "scavenger"),
                2 => Make("Rusher", "smg9", "sawnoff", LethalType.Sticky, TacticalType.Flash, "swift", "sleight", "ghost"),
                3 => Make("Breacher", "spx", "r357", LethalType.Frag, TacticalType.Smoke, "swift", "padded", "ghost"),
                _ => Make("Overwatch", "lmg", "r357", LethalType.Frag, TacticalType.Smoke, "steady", "padded", "scavenger")
            };
        }
        public static List<Loadout> All { get { var c = GameSettings.Data.classes; while (c.Count < Defaults) c.Add(Default(c.Count)); return c; } }
        public static int Count => All.Count;
        public static bool IsCustom(int i) => i >= Defaults;
        public static Loadout Get(int i) => All[i];
        /// <summary>The number of the class in use.</summary>
        public static int Chosen => Mathf.Clamp(GameSettings.Data.selectedClass, 0, Count - 1);
        public static Loadout Current => All[Chosen];
        public static void Select(int i) { GameSettings.Data.selectedClass = i; Keep(); }
        static void Keep() { GameSettings.Save(); Publish(); }

        /// <summary>A default class that is not as it came any more.</summary>
        public static bool Changed(int i) => !IsCustom(i) && JsonUtility.ToJson(Get(i)) != JsonUtility.ToJson(Default(i));
        public static void Reset(int i) { All[i] = Default(i); Keep(); }
        /// <summary>A copy of the class in use, to change as one likes. It is in use at once. False when there are five already.</summary>
        public static bool Add()
        {
            if (Count >= Most) return false; var c = Current.Clone(); var n = 1; while (All.Exists(x => x.name == "Custom " + n)) n++;
            c.name = "Custom " + n; All.Add(c); Select(Count - 1); return true;
        }
        public static void Rename(int i, string name) { name = name.Trim(); if (IsCustom(i) && name.Length > 0) Get(i).name = name; Keep(); }
        /// <summary>Takes a custom class away. The one after it, or before it, is in use then.</summary>
        public static void Remove(int i) { if (!IsCustom(i)) return; All.RemoveAt(i); Select(i < Count ? i : IsCustom(i - 1) ? i - 1 : 0); }

        /// <summary>The key of a class: 1 to 9, and 0 for the tenth.</summary>
        public static int Number(int i) => (i + 1) % 10;
        /// <summary>The class whose number was pressed in this frame, or -1.</summary>
        public static int Pressed(Keyboard k) { if (k != null) for (var i = 0; i < Count; i++) if (k[i == 9 ? Key.Digit0 : Key.Digit1 + i].wasPressedThisFrame) return i; return -1; }
        /// <summary>Keeps GameSession.Loadout on the class in use.</summary>
        public static void Publish() => GameSession.Loadout = Current.Clone();
        /// <summary>Whether the running mode lets the player bring a class.</summary>
        public static bool Allowed => Match.Current == null || Match.Current.Mode is not (GameMode.GunGame or GameMode.Zombies);
    }
}
