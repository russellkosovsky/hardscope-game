using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Writes down what the hand would have felt.</summary>
    public class HapticTape : IHaptics
    {
        public readonly List<(float at, HapticKind kind, float strength, WeaponDef gun)> Played = new(); public readonly Dictionary<RumbleLane, List<(float at, float level)>> Held = new(); public int Shakes;
        /// <summary>Optional: the engine everything is passed on to, so that the run still writes its haptics.csv.</summary>
        public IHaptics Inner;
        public bool Available => true;
        public bool Shaking(double hostTime) => Inner != null && Inner.Shaking(hostTime);
        public float SincePulse => Played.Count == 0 ? 99f : Time.time - Played[^1].at;
        public void Play(HapticKind kind, float strength, WeaponDef gun) { Played.Add((Time.time, kind, strength, gun)); Inner?.Play(kind, strength, gun); }
        public void Shake(RumbleLane lane, float strength, float seconds) { Shakes++; Inner?.Shake(lane, strength, seconds); }
        public void Hold(RumbleLane lane, float level) { if (!Held.TryGetValue(lane, out var l)) Held[lane] = l = new(); l.Add((Time.time, level)); Inner?.Hold(lane, level); }
        public void StopAll() => Inner?.StopAll();
        public void Clear() { Played.Clear(); Held.Clear(); Shakes = 0; }
        public int Count(HapticKind k) => Played.Count(p => p.kind == k);
        public override string ToString() => string.Join(" ", Played.GroupBy(p => p.kind).Select(g => $"{g.Key} x{g.Count()} ({g.Min(p => p.strength):0.00}-{g.Max(p => p.strength):0.00})")) + (Held.Count > 0 ? "  held " + string.Join(" ", Held.Select(h => $"{h.Key} {h.Value.Count} frames, {h.Value[0].level:0.00} to {h.Value[^1].level:0.00}")) : "") + (Shakes > 0 ? $"  shakes {Shakes}" : "");
    }
}
