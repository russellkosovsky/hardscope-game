using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What the second forging puts into a gun.</summary>
    public enum Temper { None, Fire, Lightning, Frost, Burst }

    /// <summary>
    /// A gun that has been in the Forge twice: a copy of its data with the same id, twice the damage of the first forging, another name and an effect. Like Gear.Fit: whoever reads a WeaponDef needs to know nothing of it, and guns are compared by id.
    /// Its look: the finish of the first forging, pale instead of dark, and what glows in the etching has the colour of the effect. Made while the game runs, no assets.
    /// </summary>
    public static class Tempering
    {
        public const float Damage = 2f;
        /// <summary>What the ARC-9's arc still has after each jump. A Zombies map may say less (ZmShop.arcHands) and gives it back when it is left.</summary>
        public const float ArcKeeps = 0.93f; public static float ArcHands = ArcKeeps;
        /// <summary>Colour of the glow in the steel (light, may be over 1), of the steel, and of flash and tracer.</summary>
        public readonly struct Look { public readonly Color Ember, Steel, Flash; public Look(Color ember, Color steel, Color flash) { Ember = ember; Steel = steel; Flash = flash; } }
        static readonly Look[] Looks =
        {
            default,
            new(new Color(9f, 1.5f, 0.12f), new Color(0.62f, 0.36f, 0.20f), new Color(1.25f, 0.55f, 0.25f)),
            new(new Color(1.2f, 3.6f, 11f), new Color(0.42f, 0.52f, 0.72f), new Color(0.55f, 0.85f, 1.5f)),
            new(new Color(2.6f, 6.5f, 7f), new Color(0.86f, 0.98f, 1.05f), new Color(0.75f, 1.15f, 1.2f)),
            new(new Color(6.5f, 0.35f, 8.5f), new Color(0.50f, 0.30f, 0.58f), new Color(1.25f, 0.5f, 1.45f)),
        };
        public static Look Of(Temper t) => Looks[(int)t];
        static readonly Dictionary<string, string> Names = new()
        {
            ["p9"] = "Plan Z", ["r357"] = "Twelve Feet Under", ["sawnoff"] = "No Further Questions", ["smg45"] = "Ninety Dead", ["smg9"] = "Cloud Nine and a Half", ["spx"] = "Deep Cleaning", ["carbine"] = "Carbon Footprint", ["ak"] = "Gremlin Overtime",
            ["lmg"] = "Suspenders Optional", ["warden"] = "Life Without Parole", ["longbow"] = "Agincourt II", ["reaper"] = "Pension Cancelled", ["gl6"] = "Baker's Dozen", ["inferno"] = "Well Done", ["arc"] = "Watt Remains",
        };
        /// <summary>One line for the moment it comes out of the fire.</summary>
        public static string Line(Temper t) => t switch { Temper.Fire => "Fire: they burn, and pass it on", Temper.Lightning => "Lightning: it jumps to the next, and stops them", Temper.Frost => "Frost: they slow down, and shatter", Temper.Burst => "Burst: who falls takes others along", _ => "" };
        public static string Name(WeaponDef gun) => Names.TryGetValue(gun.id, out var n) ? n : gun.displayName + " II";

        static readonly Dictionary<(WeaponDef, Temper), WeaponDef> Made = new(); static readonly Dictionary<(Material, Temper), Material> Coats = new(); static readonly Dictionary<Material, Material> Under = new();
        static readonly int Ember = Shader.PropertyToID("_EmissionColor"), Steel = Shader.PropertyToID("_BaseColor");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Made.Clear(); Coats.Clear(); Under.Clear(); }

        /// <summary>The gun with this effect in it. Any gun of the kind will do, also one that has another effect.</summary>
        public static WeaponDef Forge(WeaponDef gun, Temper t)
        {
            if (!gun || t == Temper.None) return gun; if (gun.temper != Temper.None) gun = gun.before; if (Made.TryGetValue((gun, t), out var d) && d) return d;
            d = Object.Instantiate(gun); d.name = gun.name; d.hideFlags = HideFlags.DontSave; d.plain = gun.plain ? gun.plain : gun; d.parts = gun.parts; d.quiet = gun.quiet; d.before = gun; d.temper = t; d.forgeDamageMul *= Damage; d.forgeName = Name(gun); return Made[(gun, t)] = d;
        }

        /// <summary>Dyes the Forge's finish on this model. After SetUpgraded; GunPaint.Apply does it.</summary>
        public static void Paint(GameObject root, Temper t)
        {
            if (!root || t == Temper.None) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterials; var any = false; for (var i = 0; i < m.Length; i++) if (m[i] && m[i].shader.name == "Hardscope/WeaponForge") { m[i] = Coat(m[i], t); any = true; }
                if (any) r.sharedMaterials = m;
            }
        }
        static Material Coat(Material m, Temper t)
        {
            if (Under.TryGetValue(m, out var first) && first) m = first; if (Coats.TryGetValue((m, t), out var c) && c) return c;
            c = new Material(m) { name = m.name + "_" + t, enableInstancing = true }; var look = Looks[(int)t]; c.SetColor(Ember, look.Ember); c.SetColor(Steel, look.Steel); Under[c] = m; return Coats[(m, t)] = c;
        }
    }
}
