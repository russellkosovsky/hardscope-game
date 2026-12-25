using System;
using System.Collections.Generic;

namespace Hardscope
{
    public enum BotStyle { Rusher, Anchor, Sniper, Objective, Flanker }

    /// <summary>Who a bot is, whatever its skill: temperament from 0 to 1, a call sign and a body.</summary>
    public class BotPersona
    {
        public string Name; public BotStyle Style; public int Skin;
        /// <summary>Goes looking for the fight; holds a spot; goes round the side; plays the objective.</summary>
        public float Push, Patience, Flank, Objective;

        public static BotPersona Make(string name, BotStyle s, int skin)
        {
            float J() => UnityEngine.Random.Range(-0.12f, 0.12f);
            var (push, patience, flank, objective) = s switch { BotStyle.Rusher => (0.9f, 0.1f, 0.35f, 0.4f), BotStyle.Anchor => (0.35f, 0.75f, 0.15f, 0.55f), BotStyle.Sniper => (0.3f, 0.85f, 0.3f, 0.2f), BotStyle.Flanker => (0.6f, 0.25f, 0.9f, 0.35f), _ => (0.55f, 0.4f, 0.3f, 0.95f) };
            return new BotPersona { Name = name, Style = s, Skin = skin, Push = push + J(), Patience = patience + J(), Flank = flank + J(), Objective = objective + J() };
        }

        static readonly string[] Names =
        {
            "Dustline", "KiloWatt", "Halfmast", "Oxide", "Mudskipper", "NorthPaw", "Static", "Latchkey", "Tinfoil", "Bogey Nine", "Sable", "Ratchet", "Cold Brew", "Ferrous", "Gravel", "Switchback", "Moth", "Paper Tiger", "Undertow", "Hex Bolt",
            "Lowlight", "Marlin", "Second Lunch", "Ember", "Quarry", "Tango Delta", "Bricklayer", "Windage", "Cobalt", "Dogleg", "Kestrel", "Offset", "Sidewinder", "Tremor", "Rust Bucket", "Bandsaw", "Nightshift", "Overcast", "Pocket Sand", "Juniper",
            "Flatline", "Sixpence", "Bad Signal", "Hollowpoint", "Mako", "Driftwood", "Torque", "Grey Area", "Lodestar", "Three Cents", "Zero Nine", "Mil Dot", "Shoelace", "Basalt", "Vesper", "Longshore", "Crowbar", "Wet Match", "Spindrift", "Deadbolt"
        };
        /// <summary>A shuffled hand of call signs, no repeats.</summary>
        public static List<string> Roster(int count)
        {
            var l = new List<string>(Names); for (var i = l.Count - 1; i > 0; i--) { var j = UnityEngine.Random.Range(0, i + 1); (l[i], l[j]) = (l[j], l[i]); }
            while (l.Count < count) l.Add("Reserve " + l.Count); l.RemoveRange(count, l.Count - count); return l;
        }
    }
}
