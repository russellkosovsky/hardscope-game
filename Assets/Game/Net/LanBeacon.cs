using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;

namespace Hardscope
{
    /// <summary>
    /// IBeacon by UDP broadcast on one fixed port, sent into every network this Mac is on. Nothing is open while it neither calls nor listens.
    /// local (tests): only 127.0.0.1, where there is no broadcast: every copy takes the next free one of a row of ports, and callers send to the whole row.
    /// A packet: "HSB1", 1 = who is there / 2 = a card, the caller's random number (4 bytes), a running number (2), the card.
    /// </summary>
    public sealed class LanBeacon : IBeacon
    {
        public const int Port = 43871, CardMax = 1000;
        const int LocalPort = 43880, LocalPorts = 32, Head = 11;
        const double Every = 1, Soonest = 0.2, LookAgain = 5, AskAgain = 2;

        readonly bool _local; readonly Func<double> _clock; readonly uint _me; readonly byte[] _out = new byte[Head + CardMax], _in = new byte[2048];
        readonly List<byte[]> _to = new(); readonly Dictionary<long, ushort> _last = new();
        UdpWire _wire; byte[] _card; bool _listen, _noWay; ushort _number; double _called = double.MinValue, _next, _ask, _looked, _retry;

        public event Action<IPAddress, byte[]> Heard;
        /// <summary>macOS will not let packets out into any network: there is none, or its question about the local network is still open or was answered with no.</summary>
        public bool NoWay => _wire != null && _noWay;

        public LanBeacon(bool local = false, Func<double> clock = null)
        {
            _local = local; _clock = clock ?? (() => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency);
            var b = Guid.NewGuid().ToByteArray(); _me = BitConverter.ToUInt32(b, 0);
        }

        /// <summary>This Mac's address to read out to somebody, or "" without a network.</summary>
        public static string MyAddress() => LanPorts.Best(LanPorts.All(), LanPorts.WayOut())?.ToString() ?? "";

        public void Announce(byte[] card)
        {
            if (card != null && card.Length > CardMax) throw new ArgumentException($"a card of {card.Length} bytes is too large");
            _card = card; if (card == null) { Rest(); return; }
            if (Ready()) _next = Math.Max(_clock(), _called + Soonest);
        }

        public bool Listen(bool on)
        {
            _listen = on; if (!on) { Rest(); return true; }
            if (!Ready()) return false;
            _last.Clear(); Ask(); return true;
        }

        public void Poll()
        {
            if (_card == null && !_listen || _wire == null && _clock() < _retry || !Ready()) return;
            for (var i = 0; i < 256 && _wire != null; i++) { var n = _wire.Receive(_in); if (n < 0) break; Read(n); }
            if (_wire == null) return;
            var now = _clock(); if (_card != null && now >= _next) { _called = now; _next = now + Every; Call(2, _card); }
            if (_listen && now >= _ask) Ask();
        }
        /// <summary>Again and again as long as somebody looks: macOS turns the first packets away while its own question is on the screen (and only the next one tells us that it was answered with yes), and Wi-Fi loses broadcasts.</summary>
        void Ask() { _ask = _clock() + AskAgain; Call(1, null); }

        void Read(int n)
        {
            if (n < Head || _in[0] != 'H' || _in[1] != 'S' || _in[2] != 'B' || _in[3] != '1') return;
            var who = BitConverter.ToUInt32(_in, 5); if (who == _me) return;
            if (_in[4] == 1)
            {
                if (_card == null) return;
                // Some routers do not pass on broadcasts between two Macs on Wi-Fi: answer the one who asks directly as well.
                var now = _clock(); if (now >= _called + Soonest) { Fill(2, _card); _wire.Send(_out, Head + _card.Length, (byte[])_wire.From.Clone()); }
                _next = Math.Min(_next, Math.Max(now, _called + Soonest));
            }
            else if (_in[4] == 2 && _listen && n - Head <= CardMax)
            {
                // The same card comes in once for each way it was sent.
                var from = UdpWire.Ip(_wire.From); var key = (long)who << 32 ^ from.GetHashCode(); var number = BitConverter.ToUInt16(_in, 9);
                if (_last.TryGetValue(key, out var had) && had == number) return;
                if (_last.Count > 256) _last.Clear();
                _last[key] = number;
                var card = new byte[n - Head]; Buffer.BlockCopy(_in, Head, card, 0, card.Length); Heard?.Invoke(from, card);
            }
        }

        void Fill(byte kind, byte[] card)
        {
            _out[0] = (byte)'H'; _out[1] = (byte)'S'; _out[2] = (byte)'B'; _out[3] = (byte)'1'; _out[4] = kind; BitConverter.TryWriteBytes(_out.AsSpan(5), _me); BitConverter.TryWriteBytes(_out.AsSpan(9), ++_number);
            if (card != null) Buffer.BlockCopy(card, 0, _out, Head, card.Length);
        }
        void Call(byte kind, byte[] card)
        {
            var now = _clock(); if (_to.Count == 0 || now - _looked > LookAgain) { _looked = now; Look(); }
            // The first way is the general one, which a VPN may swallow without a word: it only counts when there is no other. One network that takes nothing (a virtual machine's) is no trouble while another does.
            Fill(kind, card); var ways = 0; for (var i = 0; i < _to.Count; i++) { var gone = _wire.Send(_out, Head + (card?.Length ?? 0), _to[i]) && !_wire.NoWay; if (gone && (i > 0 || _to.Count == 1)) ways++; } _noWay = ways == 0;
        }

        /// <summary>Where to send: networks come and go while the game runs.</summary>
        void Look()
        {
            _to.Clear();
            if (_local) { for (var i = 0; i < LocalPorts; i++) _to.Add(UdpWire.Address(IPAddress.Loopback, LocalPort + i)); return; }
            _to.Add(UdpWire.Address(IPAddress.Broadcast, Port));
            foreach (var p in LanPorts.All()) _to.Add(UdpWire.Address(p.Broadcast, Port));
        }

        bool Ready()
        {
            if (_wire != null) return true;
            if (!_local) _wire = UdpWire.Open(IPAddress.Any, Port, true, true);
            else for (var i = 0; i < LocalPorts && _wire == null; i++) _wire = UdpWire.Open(IPAddress.Loopback, LocalPort + i, false, false);
            _to.Clear(); _retry = _clock() + 2; return _wire != null;
        }
        void Rest() { if (_card != null || _listen) return; _wire?.Dispose(); _wire = null; }
        public void Dispose() { _card = null; _listen = false; Rest(); }
    }
}
