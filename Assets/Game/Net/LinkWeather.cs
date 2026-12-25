using System;
using System.Collections.Generic;
using System.Globalization;

namespace Hardscope
{
    /// <summary>
    /// Made-up bad Wi-Fi for tests: holds back, loses, doubles and swaps what this Mac sends. -hsNetLag: milliseconds added there and back when both sides have it (each delays what it sends by half);
    /// -hsNetJitter: up to so many milliseconds more for each packet, one way; -hsNetLoss: percent lost, each way. None of them: no weather.
    /// </summary>
    public sealed class LinkWeather
    {
        public float LagMs, JitterMs, LossPercent, DoublePercent, SwapPercent;
        readonly Random _dice;
        sealed class Held { public byte[] Data = new byte[UdpLink.MaxPacket], To; public int Length; public double Due; }
        readonly List<Held> _held = new(); readonly Stack<Held> _spare = new();
        public LinkWeather(int seed = 1) => _dice = new Random(seed);

        public static LinkWeather FromCommandLine()
        {
            float lag = Arg("-hsNetLag"), jitter = Arg("-hsNetJitter"), loss = Arg("-hsNetLoss");
            if (lag <= 0f && jitter <= 0f && loss <= 0f) return null;
            return new LinkWeather(Environment.TickCount) { LagMs = lag, JitterMs = jitter, LossPercent = loss };
        }
        static float Arg(string key)
        {
            var a = Environment.GetCommandLineArgs(); var i = Array.IndexOf(a, key);
            return i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0f;
        }

        bool Luck(float percent) => percent > 0f && _dice.NextDouble() * 100 < percent;
        internal void Send(byte[] data, int length, byte[] to, double now)
        {
            if (Luck(LossPercent)) return;
            for (var copies = Luck(DoublePercent) ? 2 : 1; copies > 0; copies--)
            {
                var h = _spare.Count > 0 ? _spare.Pop() : new Held();
                Buffer.BlockCopy(data, 0, h.Data, 0, length); h.Length = length; h.To = to;
                h.Due = now + (LagMs * 0.5 + JitterMs * _dice.NextDouble() + (Luck(SwapPercent) ? 5 + 30 * _dice.NextDouble() : 0)) / 1000;
                var at = _held.Count; while (at > 0 && _held[at - 1].Due > h.Due) at--;
                _held.Insert(at, h);
            }
        }
        /// <summary>Sends what has waited long enough.</summary>
        internal void Pass(UdpWire wire, double now)
        {
            var n = 0; while (n < _held.Count && _held[n].Due <= now) { var h = _held[n++]; wire.Send(h.Data, h.Length, h.To); _spare.Push(h); }
            if (n > 0) _held.RemoveRange(0, n);
        }
    }
}
