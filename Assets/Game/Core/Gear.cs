using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    public enum GearSlot { Sight, Muzzle, Magazine }

    /// <summary>One attachment: what it is called and what it does to a gun. Factors, 1 = no change. Every part gives something and costs something.</summary>
    public sealed class GearDef
    {
        public string Id, Name, Line; public GearSlot Slot;
        /// <summary>Time to raise the sights, reload time, walking speed, climb of the view per shot, spread from the hip, range before damage falls, rounds in the magazine, how far bots hear it.</summary>
        public float AdsTime = 1f, Reload = 1f, Move = 1f, Climb = 1f, Hip = 1f, Range = 1f, Rounds = 1f, Loudness = 1f;
        /// <summary>What the hand feels: strength of the kick, length of its ring.</summary>
        public float Kick = 1f, Tail = 1f;
        /// <summary>Magnification while aiming; 0 = the gun's own.</summary>
        public float Zoom;
        /// <summary>The quiet shot, and no dot on the other side's minimap.</summary>
        public bool Quiet;
        /// <summary>Beyond this distance no gun kills with its fewest hits any more: a rifle that kills with one needs two to the chest. 0 = the gun's own reach. The head keeps its bonus.</summary>
        public float Reach;
        /// <summary>The model, metres. Sights: height of the glass above the mount and its distance from the eye. Muzzles: how far the end is in front of the barrel. Empty children named "Sight" and "Muzzle" in the model win over these.</summary>
        public float Eye = 0.034f, Relief = 0.125f, Length;
        /// <summary>Which guns can carry it.</summary>
        public Func<WeaponDef, bool> Fits = _ => true;
        /// <summary>Model with its origin on the mount; may be missing while it is being made. Icon beside it: Gear/{id}_icon.</summary>
        public string Model => "Gear/" + Id;
    }

    /// <summary>A coat of paint for any gun. Pattern: Resources/Camos/{id}.</summary>
    public sealed class CamoDef { public string Id, Name, Line; /// <summary>Headshots with that gun until it can be worn. 0 = open from the start.</summary>
        public int Headshots; }

    /// <summary>What one gun of a class carries. Empty = nothing, the gun as it comes.</summary>
    [Serializable]
    public class GunSetup
    {
        public string sight = "", muzzle = "", magazine = "", camo = "";
        public string this[GearSlot s] { get => s switch { GearSlot.Sight => sight, GearSlot.Muzzle => muzzle, _ => magazine }; set { if (s == GearSlot.Sight) sight = value; else if (s == GearSlot.Muzzle) muzzle = value; else magazine = value; } }
        public bool Bare => string.IsNullOrEmpty(sight) && string.IsNullOrEmpty(muzzle) && string.IsNullOrEmpty(magazine);
    }

    /// <summary>
    /// Attachments and camos: the lists, and the one place where parts change a gun. Fit gives a copy of the gun's data with other numbers and the same id, so everything that reads a WeaponDef
    /// (player, bots, HUD, sound, trackpad) works without knowing about parts. Compare guns by id, not by reference. Nothing here is saved in assets: scenes and prefabs do not change.
    /// </summary>
    public static class Gear
    {
        static bool Railed(WeaponDef g) => g.weaponClass is WeaponClass.AssaultRifle or WeaponClass.Smg or WeaponClass.Lmg; static bool Barrelled(WeaponDef g) => Railed(g) || g.weaponClass is WeaponClass.Sniper || g.id == "p9"; static bool Fed(WeaponDef g) => !g.shellReload && (Railed(g) || g.weaponClass is WeaponClass.Sniper || g.id == "p9");
        static bool Bare(WeaponDef g) => Railed(g) && g.id is not ("carbine" or "smg9");   // these two come with a dot sight of their own
        /// <summary>Lines say what a part gives, in one row (36 characters); the class editor shows the numbers beside them. At most two changes a player can feel, one good and one bad. docs/GEAR.md has the table, GearTests the rules.</summary>
        public static readonly GearDef[] Parts =
        {
            new() { Id = "dot", Name = "Red dot", Line = "A clear view, both eyes open.", Slot = GearSlot.Sight, Zoom = 1.35f, AdsTime = 1.05f, Fits = Bare },
            new() { Id = "holo", Name = "Holographic", Line = "A wide window, a closer look.", Slot = GearSlot.Sight, Zoom = 1.6f, AdsTime = 1.1f, Eye = 0.036f, Fits = Railed },
            new() { Id = "3x", Name = "3x scope", Line = "Reaches across the yard.", Slot = GearSlot.Sight, Zoom = 3f, AdsTime = 1.25f, Relief = 0.11f, Fits = Railed },
            new() { Id = "suppressor", Name = "Suppressor", Line = "No dot on their minimap.", Slot = GearSlot.Muzzle, Quiet = true, Loudness = 0.35f, Range = 0.8f, Reach = 45f, Kick = 0.85f, Tail = 0.6f, Length = 0.17f, Fits = Barrelled },
            new() { Id = "brake", Name = "Muzzle brake", Line = "Keeps the muzzle down.", Slot = GearSlot.Muzzle, Climb = 0.75f, Hip = 1.25f, Loudness = 1.25f, Kick = 1.1f, Tail = 0.75f, Length = 0.055f, Fits = Barrelled },
            new() { Id = "extended", Name = "Extended mag", Line = "Half as many rounds again.", Slot = GearSlot.Magazine, Rounds = 1.5f, Reload = 1.2f, Fits = Fed },
        };
        public static readonly CamoDef[] Camos =
        {
            new() { Id = "woodland", Name = "Woodland" }, new() { Id = "desert", Name = "Desert" }, new() { Id = "urban", Name = "Urban" }, new() { Id = "tiger", Name = "Tiger" }, new() { Id = "winter", Name = "Winter" }, new() { Id = "digital", Name = "Digital" },
            new() { Id = "carbon", Name = "Carbon" }, new() { Id = "rust", Name = "Rust" }, new() { Id = "gold", Name = "Gold", Headshots = 50 },
        };

        public static GearDef Part(string id) => string.IsNullOrEmpty(id) ? null : Array.Find(Parts, p => p.Id == id);
        public static CamoDef Camo(string id) => string.IsNullOrEmpty(id) ? null : Array.Find(Camos, c => c.Id == id);
        public static IEnumerable<GearDef> For(WeaponDef gun, GearSlot slot) => Parts.Where(p => p.Slot == slot && gun && p.Fits(gun));

        static readonly Dictionary<(WeaponDef, string, string, string, string), WeaponDef> Made = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Made.Clear();

        /// <summary>The part in this slot, or null when there is none, its name is unknown or this gun does not take it (an old class, another gun).</summary>
        public static GearDef On(WeaponDef gun, GunSetup setup, GearSlot slot) => gun && setup != null && Part(setup[slot]) is { } p && p.Slot == slot && p.Fits(gun) ? p : null;

        /// <summary>The gun with these parts and this paint on. The gun itself when there is neither; the same copy for the same setup. Paint travels in parts.camo, so whoever hands on the WeaponDef hands on its look.</summary>
        public static WeaponDef Fit(WeaponDef gun, GunSetup setup)
        {
            if (!gun) return gun; if (gun.plain) gun = gun.plain; GearDef a = On(gun, setup, GearSlot.Sight), b = On(gun, setup, GearSlot.Muzzle), c = On(gun, setup, GearSlot.Magazine); var paint = Camo(setup?.camo)?.Id ?? ""; if (a == null && b == null && c == null && paint == "") return gun;
            var key = (gun, a?.Id ?? "", b?.Id ?? "", c?.Id ?? "", paint); if (Made.TryGetValue(key, out var d) && d) return d;
            d = UnityEngine.Object.Instantiate(gun); d.name = gun.name; d.hideFlags = HideFlags.DontSave; d.plain = gun; d.parts = new GunSetup { sight = key.Item2, muzzle = key.Item3, magazine = key.Item4, camo = paint };
            if (a != null) Put(d, a); if (b != null) Put(d, b); if (c != null) Put(d, c); return Made[key] = d;
        }

        static void Put(WeaponDef d, GearDef p)
        {
            d.adsInTime *= p.AdsTime; d.adsOutTime *= p.AdsTime; d.reloadTime *= p.Reload; d.reloadEmptyTime *= p.Reload; d.shellLoopTime *= p.Reload; d.moveScale *= p.Move; d.hipSpread *= p.Hip; d.hipSpreadMax *= p.Hip; d.loudness *= p.Loudness;
            for (var i = 0; i < d.recoilPattern.Length; i++) d.recoilPattern[i] *= p.Climb; d.recoilNoise *= p.Climb; d.gunKick *= Mathf.Lerp(1f, p.Climb, 0.5f);
            for (var i = 0; i < d.damageByRange.Length; i++) d.damageByRange[i].range *= p.Range; if (p.Reach > 0f) Shorten(d, p.Reach);
            if (p.Rounds != 1f) d.magSize = Mathf.Max(d.magSize + 1, Mathf.RoundToInt(d.magSize * p.Rounds)); if (p.Zoom > 0f) d.adsZoom = p.Zoom; d.hapticKick = Mathf.Clamp01(d.hapticKick * p.Kick); d.hapticTail *= p.Tail; d.quiet |= p.Quiet;
        }

        /// <summary>Keeps the damage just below what the gun's best number of hits asks for, from this distance on.</summary>
        static void Shorten(WeaponDef d, float reach)
        {
            var most = 100f / Mathf.Ceil(100f / d.DamageAt(0f) - 1e-4f) - 0.5f; var line = new List<DamagePoint>(); foreach (var p in d.damageByRange) if (p.range < reach) line.Add(p);
            line.Add(new DamagePoint(reach, d.DamageAt(reach))); line.Add(new DamagePoint(reach + 1f, Mathf.Min(most, d.DamageAt(reach + 1f)))); foreach (var p in d.damageByRange) if (p.range > reach + 1f) line.Add(new DamagePoint(p.range, Mathf.Min(most, p.damage))); d.damageByRange = line.ToArray();
        }
    }
}
