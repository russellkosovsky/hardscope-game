using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The six tonics, who owns them and what they change.</summary>
    public sealed class ZmPerks
    {
        public const string Ironhide = "ironhide", Quickhands = "quickhands", HairTrigger = "hairtrigger", SecondWind = "secondwind", Fleetfoot = "fleetfoot", DeadEye = "deadeye";
        public const int SecondWindLimit = 3;

        public readonly struct Info
        {
            public readonly string Id, Name, Line; public readonly int Cost; public readonly Color Light;
            /// <summary>What is in the bottle: the colour of those in the machine, as it looks with light behind it.</summary>
            public readonly Color Tonic;
            public Info(string id, string name, string line, int cost, Color light, Color tonic) { Id = id; Name = name; Line = line; Cost = cost; Light = light; Tonic = tonic; }
        }
        public static readonly Info[] All =
        {
            new(Ironhide, "Ironhide", "Takes far more punishment", 2500, new Color(1f, 0.32f, 0.16f), new Color(0.93f, 0.13f, 0.1f)),
            new(Quickhands, "Quickhands", "Reloads twice as fast", 3000, new Color(0.45f, 1f, 0.5f), new Color(0.2f, 0.88f, 0.36f)),
            new(HairTrigger, "Hair Trigger", "Fires faster, hits twice as hard", 2000, new Color(1f, 0.62f, 0.18f), new Color(1f, 0.47f, 0.1f)),
            new(SecondWind, "Second Wind", "Gets you back on your feet", 500, new Color(0.4f, 0.75f, 1f), new Color(0.16f, 0.5f, 1f)),
            new(Fleetfoot, "Fleetfoot", "Runs faster", 2000, new Color(1f, 0.85f, 0.35f), new Color(1f, 0.76f, 0.12f)),
            new(DeadEye, "Dead Eye", "Aims faster and steadier, better headshots", 1500, new Color(0.85f, 0.8f, 0.7f), new Color(0.95f, 0.78f, 0.47f))
        };

        readonly ZombiesMode _mode; readonly ZmPerson _who; readonly List<string> _owned = new();
        public int SecondWindsSold { get; private set; }
        public int Count => _owned.Count;
        public ZmPerks(ZombiesMode mode, ZmPerson who) { _mode = mode; _who = who; }

        public static bool TryFind(string name, out Info info)
        {
            var key = Key(name); foreach (var p in All) if (p.Id == key) { info = p; return true; }
            info = default; return false;
        }
        static string Key(string s) { var b = new System.Text.StringBuilder(); foreach (var c in s ?? "") if (char.IsLetterOrDigit(c)) b.Append(char.ToLowerInvariant(c)); return b.ToString(); }

        public bool Has(string id) => _owned.Contains(id);

        public void Grant(in Info p)
        {
            if (Has(p.Id)) return;
            _owned.Add(p.Id); if (_who.Mine) HudState.Perks.Add(p.Id); if (p.Id == SecondWind) SecondWindsSold++; _mode.Wire?.Life(_who);
            Apply(); if (p.Id == Ironhide) { _who.Actor.MaxHealth = _mode.Numbers.ironhide; _who.Actor.Heal(_mode.Numbers.ironhide); }
            _who.Tell(p.Name.ToUpperInvariant(), p.Line, AnnounceKind.Good);
        }

        /// <summary>The reward of a secret: all six at once, and they stay until the morning. Only Second Wind is used up when it helps.</summary>
        public void GrantForTheNight() { Kept = true; foreach (var p in All) if (!Has(p.Id)) { _owned.Add(p.Id); if (_who.Mine) HudState.Perks.Add(p.Id); if (p.Id == Ironhide) { _who.Actor.MaxHealth = _mode.Numbers.ironhide; _who.Actor.Heal(_mode.Numbers.ironhide); } } Apply(); _who.Tell("ALL SIX TONICS", "For the rest of the night", AnnounceKind.Good); }
        public bool Kept { get; private set; }

        /// <summary>Back on one's feet: Second Wind is used up and so many of the others go with it, the newest first. Returns the line that says so.</summary>
        public string Wear(int takes)
        {
            var again = SecondWindsSold < SecondWindLimit ? ". Second Wind is for sale again" : ". That was the last Second Wind"; if (Kept) { LoseAll(); return "Second Wind is used up"; }
            _owned.Remove(SecondWind); if (_owned.Count <= takes) { LoseAll(); return "All tonics have worn off" + again; }
            var gone = ""; for (; takes > 0; takes--) { TryFind(_owned[^1], out var p); _owned.RemoveAt(_owned.Count - 1); gone += (gone == "" ? "" : ", ") + p.Name; }
            Show(); Apply(); _mode.Wire?.Life(_who); return (gone == "" ? "Second Wind is used up" : gone + (gone.Contains(',') ? " have" : " has") + " worn off") + again;
        }
        public void LoseAll() { if (Kept) _owned.Remove(SecondWind); else _owned.Clear(); Show(); Apply(); _mode.Wire?.Life(_who); }
        /// <summary>Guest: the host says what they have drunk.</summary>
        internal void Hear(List<string> owned, int sold)
        {
            SecondWindsSold = sold; var hide = !Has(Ironhide) && owned.Contains(Ironhide); _owned.Clear(); _owned.AddRange(owned); Show(); Apply(); if (hide && _who.Mine) { _who.Actor.MaxHealth = _mode.Numbers.ironhide; _who.Actor.Heal(_mode.Numbers.ironhide); }
        }
        void Show() { if (!_who.Mine) return; HudState.Perks.Clear(); HudState.Perks.AddRange(_owned); }
        /// <summary>In the order they were drunk, for the wire.</summary>
        public System.Collections.Generic.IReadOnlyList<string> Owned => _owned;

        /// <summary>Writes the player's modifiers from scratch: perks plus whatever power-up is running.</summary>
        public void Apply()
        {
            var m = _who.Player?.Modifiers; if (m == null) return;
            m.Clear(); m.Deathblow = _mode.PowerUps.Deathblow;
            if (Has(Quickhands)) m.Reload = 2f;
            if (Has(HairTrigger)) { m.FireRate = 1.33f; m.Damage = 2f; }
            if (Has(Fleetfoot)) { m.Move = 1.08f; m.Sprint = 1.15f; }
            if (Has(DeadEye)) { m.AdsSpeed = 1.5f; m.Sway = 0.25f; m.HeadshotDamage = 1.6f; }
            m.Move *= _who.Slow;
        }
    }
}
