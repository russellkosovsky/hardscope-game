using UnityEngine;

namespace Hardscope
{
    /// <summary>What goes over the wire, counted by the link for the tests: plain sums since the start of the game, headers and repeats included.</summary>
    public static class NetStats
    {
        public static long BytesIn, BytesOut; public static int PacketsIn, PacketsOut, Repeated;
        /// <summary>How often nothing at all came from somebody for more than Silent seconds (as a rule something comes four times a second at least), and how long at most.</summary>
        public static int Silences; public static double Longest; public const double Silent = 0.6;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { BytesIn = BytesOut = 0; PacketsIn = PacketsOut = Repeated = Silences = 0; Longest = 0; }
    }
}
