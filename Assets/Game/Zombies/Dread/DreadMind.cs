using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>How the night feels to the player, and when the house may do something small. Pure numbers, so that it can be tested. Tension rises at once and sinks slowly; frights belong into the quiet after it.</summary>
    public sealed class DreadMind
    {
        /// <summary>Below this it is quiet, and it must have been so long before anything happens.</summary>
        public const float QuietBelow = 0.28f, QuietFor = 2.5f;
        /// <summary>Seconds between two frights: early in the night, late in it. Times 0.75 to 1.35. Rare is what makes them work.</summary>
        public const float Early = 92f, Late = 66f, Least = 60f, FirstAfter = 22f;

        /// <summary>0 = nothing about, 1 = in the thick of it.</summary>
        public float Tension { get; private set; }
        public float QuietSince { get; private set; }
        public float Next { get; private set; }
        /// <summary>The kind and the place that came last, never again at once.</summary>
        public string LastKind { get; private set; } = ""; public int LastPlace { get; private set; }
        readonly Dictionary<string, int> _times = new();
        public int Times(string kind) => _times.TryGetValue(kind, out var n) ? n : 0;

        public DreadMind(float now) { QuietSince = now; Next = DueSince = now + FirstAfter; }

        /// <summary>dead: how many are near, those close by counting more. hurt: 0 whole, 1 dying. shot: he has fired just now.</summary>
        public void Feel(float dt, float now, float dead, float hurt, bool shot)
        {
            var want = Mathf.Clamp01(Mathf.Max(dead * 0.4f, hurt * 1.1f, shot ? 0.5f : 0f)); Tension = Smooth.Damp(Tension, want, want > Tension ? 0.15f : 2.2f, dt); if (Tension > QuietBelow) QuietSince = now;
        }
        public bool Quiet(float now) => Tension <= QuietBelow && now - QuietSince >= QuietFor;
        public bool Due(float now) => now >= Next && Quiet(now);
        /// <summary>When the pause after the last one was over.</summary>
        public float DueSince { get; private set; }

        /// <summary>One of those that are possible now, the ones seen least first; -1 = none. random: 0 to 1.</summary>
        public int Pick(IReadOnlyList<string> kinds, IReadOnlyList<float> weights, IReadOnlyList<int> places, float random)
        {
            var sum = 0f; for (var i = 0; i < kinds.Count; i++) sum += Weight(i); if (sum <= 0f) return -1; random *= sum; var last = -1;
            for (var i = 0; i < kinds.Count; i++) { var w = Weight(i); if (w <= 0f) continue; last = i; random -= w; if (random <= 0f) break; } return last;
            float Weight(int i) => kinds[i] == LastKind || places[i] != 0 && places[i] == LastPlace ? 0f : weights[i] / ((1 + Times(kinds[i])) * (1 + Times(kinds[i])));
        }
        public void Done(string kind, int place, float now, int round, float random)
        {
            LastKind = kind; LastPlace = place; _times[kind] = Times(kind) + 1; Next = now + Mathf.Max(Least, Mathf.Lerp(Early, Late, round / 20f) * Mathf.Lerp(0.75f, 1.35f, random)); DueSince = Next;
        }
        /// <summary>Nothing was possible: ask again soon.</summary>
        public void Later(float now) => Next = now + 1.5f;
    }
}
