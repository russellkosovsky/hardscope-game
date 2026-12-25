using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace Hardscope
{
    /// <summary>
    /// ILink over one UDP socket, without threads. Call Poll at the start of a frame and Flush at its end, every frame.
    /// A packet: 'H', kind, the receiver's token (4 bytes; the receiver made it up, so nobody who did not take part in the handshake can know it), then for Data: time stamp, echo of the other side's stamp, which Sure pieces have arrived, the messages.
    /// Coming in: Ask (with the guest's token), Grant (with the host's), and only the first Data with the host's token makes a peer.
    /// </summary>
    public sealed class UdpLink : ILink
    {
        /// <summary>Where a host listens. Unassigned, and below the range macOS hands out by itself.</summary>
        public const int GamePort = 43870;
        internal const int MaxPacket = 1200;
        public const int LooseMax = 1150, SureMax = 65536 + 1024;
        const int Head = 14, Piece = 1100, Window = 512, WindowMask = Window - 1, PacketsPerFlush = 32, MaxWaiting = 20000, QuietMax = 32, SmallMax = 300;
        const double KeepAlive = 0.25, AskEvery = 0.2, Unasked = 0.035;
        const byte Magic = (byte)'H';
        enum Kind : byte { Ask = 0x11, Grant, Refuse, Data, Bye } // the first digit is the version of this layer
        const byte IsLoose = 1, IsSure = 2, First = 4, Last = 8;

        sealed class Part { public byte[] Data; public int Length, Tries; public ushort Seq; public bool First, Last; public double Due; }
        sealed class Peer
        {
            public int Id; public long Key; public byte[] To; public uint Mine, Theirs; public bool Open, Gone;
            public double Began, Heard, Sent, AskAt; public float Rtt = -1f, Swing;
            // the packet being filled
            public readonly byte[] Out = new byte[MaxPacket]; public int Length = Head, Packets; public bool OweAck, Quiet;
            // Sure, going out: sent and not yet confirmed [Base, Next), then what waits for room
            public readonly Part[] Flying = new Part[Window]; public ushort Base, Next; public readonly Queue<Part> Waiting = new();
            // Sure, coming in: Want is the next one, High is one past the furthest that has arrived
            public readonly Part[] Early = new Part[Window]; public ushort Want, High; public byte[] Whole; public int WholeLength = -1;
            public bool HasStamp; public ushort Stamp; public double StampAt;
        }
        struct Guest { public long Key; public byte[] To; public uint Mine, Theirs; public double Since; }
        sealed class Farewell { public long Key; public byte[] To, Packet; public uint Mine; public int Left; public double Next, Until; }

        readonly LinkWeather _weather; readonly Func<double> _clock;
        readonly List<Peer> _peers = new(); readonly Dictionary<int, Peer> _byId = new(); readonly Dictionary<long, Peer> _byKey = new();
        readonly List<Guest> _guests = new(); readonly List<Farewell> _farewells = new(); readonly Queue<(int, string)> _ended = new();
        readonly Stack<Part> _small = new(), _large = new();
        readonly byte[] _in = new byte[2048], _short = new byte[256];
        UdpWire _wire; int _lastId; double _polled, _flushed; bool _polling;

        public event Action<int> Up; public event Action<int, string> Down; public event Action<int, byte[], int, int> Got;
        public bool Listening { get; set; }
        public int Port => _wire?.Port ?? 0;
        /// <summary>Seconds without a sound after which a peer is lost. Raise it on both sides while maps load: a Mac that is loading does not answer.</summary>
        public float Patience { get; set; } = 5f;
        /// <summary>macOS will not let packets out: no network, or its question about the local network is still open or was answered with no.</summary>
        public bool NoWay => _wire != null && _wire.NoWay;

        public UdpLink() : this(LinkWeather.FromCommandLine()) { }
        /// <summary>clock: seconds that only go up; tests bring their own to run faster than time.</summary>
        public UdpLink(LinkWeather weather, Func<double> clock = null) { _weather = weather; _clock = clock ?? (() => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency); }

        public bool Open(int port, bool local)
        {
            Dispose();
            _wire = UdpWire.Open(local ? IPAddress.Loopback : IPAddress.Any, port, false, false);
            _polled = _flushed = _clock();
            return _wire != null;
        }

        public int Connect(IPEndPoint to)
        {
            if (_wire == null || to == null || to.AddressFamily != AddressFamily.InterNetwork) return 0;
            var a = UdpWire.Address(to.Address, to.Port); var now = _clock();
            if (_byKey.TryGetValue(UdpWire.Key(a), out var old)) { Forget(old, "left"); _ended.Enqueue((old.Id, "left")); }
            var p = Add(a, Token(), 0, now); Ask(p, now);
            return p.Id;
        }

        public void Send(int peer, byte[] data, int start, int length, Lane lane)
        {
            if (!_byId.TryGetValue(peer, out var p) || length <= 0) return;
            if (length > (lane == Lane.Loose ? LooseMax : SureMax)) throw new ArgumentException($"{length} bytes are too many for one {lane} message");
            if (lane == Lane.Loose)
            {
                if (!p.Open) return;
                if (p.Length + 3 + length > MaxPacket) Leave(p, _clock());
                var o = p.Out; var n = p.Length; o[n] = IsLoose; Put(o, n + 1, length); Buffer.BlockCopy(data, start, o, n + 3, length); p.Length = n + 3 + length;
                return;
            }
            if (p.Waiting.Count > MaxWaiting) { Forget(p, "lost"); _ended.Enqueue((p.Id, "lost")); return; }
            for (var at = 0; at < length; at += Piece)
            {
                var n = Math.Min(Piece, length - at); var s = Take(n); Buffer.BlockCopy(data, start + at, s.Data, 0, n);
                s.Length = n; s.First = at == 0; s.Last = at + n == length; s.Tries = 0; p.Waiting.Enqueue(s);
            }
        }

        public void Poll()
        {
            if (_wire == null || _polling) return;
            _polling = true;
            try
            {
                var now = _clock();
                // This Mac itself was busy: what the others sent meanwhile is only now being read.
                if (now - _polled > 0.5) foreach (var p in _peers) p.Heard = Math.Min(now, p.Heard + (now - _polled));
                _polled = now;
                _weather?.Pass(_wire, now);
                for (var i = 0; i < 8192 && _wire != null; i++) { var n = _wire.Receive(_in); if (n < 0) break; Read(n, now); }
                if (_wire != null) Tend(now);
                while (_ended.Count > 0) { var (id, why) = _ended.Dequeue(); Down?.Invoke(id, why); }
                if (_wire != null && now - _flushed > 0.1) Flush();
            }
            finally { _polling = false; }
        }

        public void Flush()
        {
            if (_wire == null) return;
            var now = _flushed = _clock();
            foreach (var p in _peers) if (p.Open) Flush(p, now);
            _weather?.Pass(_wire, now);
        }

        /// <summary>No Down follows for a peer you drop yourself.</summary>
        public void Drop(int peer, string why)
        {
            if (!_byId.TryGetValue(peer, out var p)) return;
            if (p.Open && _wire != null) Flush(p, _clock());
            Forget(p, why);
        }

        public float Rtt(int peer) => _byId.TryGetValue(peer, out var p) && p.Rtt > 0f ? p.Rtt : 0f;

        /// <summary>Says goodbye to everybody a few times at once, past any made-up weather, and closes the socket.</summary>
        public void Dispose()
        {
            if (_wire == null) return;
            while (_peers.Count > 0) Drop(_peers[^1].Id, "left");
            foreach (var f in _farewells) for (var i = 0; i < 4; i++) _wire.Send(f.Packet, f.Packet.Length, f.To);
            _farewells.Clear(); _guests.Clear(); _ended.Clear(); _wire.Dispose(); _wire = null;
        }

        // ---- coming and going

        Peer Add(byte[] to, uint mine, uint theirs, double now)
        {
            var p = new Peer { Id = ++_lastId, To = to, Key = UdpWire.Key(to), Mine = mine, Theirs = theirs, Began = now, Heard = now };
            _peers.Add(p); _byId[p.Id] = p; _byKey[p.Key] = p; return p;
        }

        /// <summary>Away with it here; if there is a reason to tell, the other side hears it until it falls silent.</summary>
        void Forget(Peer p, string tell)
        {
            if (p.Gone) return;
            p.Gone = true; _peers.Remove(p); _byId.Remove(p.Id); if (_byKey.TryGetValue(p.Key, out var q) && q == p) _byKey.Remove(p.Key);
            for (var i = 0; i < Window; i++) { Give(p.Flying[i]); Give(p.Early[i]); p.Flying[i] = p.Early[i] = null; }
            while (p.Waiting.Count > 0) Give(p.Waiting.Dequeue());
            if (tell == null || !p.Open || _wire == null) return;
            var text = Encoding.UTF8.GetBytes(tell); var n = Math.Min(200, text.Length); var now = _clock();
            var b = new byte[7 + n]; Top(b, Kind.Bye, p.Theirs); b[6] = (byte)n; Buffer.BlockCopy(text, 0, b, 7, n);
            var f = new Farewell { Key = p.Key, To = p.To, Packet = b, Mine = p.Mine, Left = 6, Next = now + 0.05, Until = now + 3 };
            _farewells.Add(f); Raw(b, b.Length, p.To, now); Raw(b, b.Length, p.To, now);
        }

        void Ask(Peer p, double now) { p.AskAt = now + AskEvery; Top(_short, Kind.Ask, p.Mine); Raw(_short, 6, p.To, now); }
        void Answer(Kind kind, uint theirs, uint mine, byte[] to, double now) { Top(_short, kind, theirs); PutInt(_short, 6, mine); Raw(_short, 10, to, now); }
        int GuestAt(long key) { for (var i = 0; i < _guests.Count; i++) if (_guests[i].Key == key) return i; return -1; }

        void Tend(double now)
        {
            for (var i = _peers.Count - 1; i >= 0; i--)
            {
                var p = _peers[i];
                if (!p.Open && now >= p.AskAt) { Ask(p, now); if (_wire.NoWay && now - p.Began < 30) p.Heard = now; } // while macOS asks its owner whether the game may use the network, wait
                if (now - p.Heard > Patience) { Forget(p, "lost"); _ended.Enqueue((p.Id, "lost")); }
            }
            for (var i = _guests.Count - 1; i >= 0; i--) if (now - _guests[i].Since > 5) _guests.RemoveAt(i);
            for (var i = _farewells.Count - 1; i >= 0; i--)
            {
                var f = _farewells[i];
                if (now > f.Until) _farewells.RemoveAt(i);
                else if (f.Left > 0 && now >= f.Next) { f.Left--; f.Next = now + 0.05; Raw(f.Packet, f.Packet.Length, f.To, now); }
            }
        }

        // ---- one packet has come in

        void Read(int n, double now)
        {
            if (n < 6 || _in[0] != Magic) return;
            var kind = (Kind)_in[1]; var token = GetInt(_in, 2); var key = UdpWire.Key(_wire.From); if (!_byKey.TryGetValue(key, out var p) && kind != Kind.Ask) p = Moved(token, key);
            switch (kind)
            {
                case Kind.Ask:
                    if (token == 0) return;
                    if (p != null && p.Open && p.Theirs == token) { Answer(Kind.Grant, token, p.Mine, p.To, now); return; }
                    var at = GuestAt(key);
                    if (!Listening) { if (at >= 0) _guests.RemoveAt(at); Answer(Kind.Refuse, token, 0, (byte[])_wire.From.Clone(), now); return; }
                    if (at < 0) { if (_guests.Count >= 64) _guests.RemoveAt(0); at = _guests.Count; _guests.Add(new Guest { Key = key, To = (byte[])_wire.From.Clone() }); }
                    var g = _guests[at]; if (g.Theirs != token) { g.Theirs = token; g.Mine = Token(); }
                    g.Since = now; _guests[at] = g; Answer(Kind.Grant, token, g.Mine, g.To, now);
                    return;
                case Kind.Grant:
                    if (p == null || p.Open || p.Mine != token || n < 10) return;
                    p.Theirs = GetInt(_in, 6); p.Open = true; p.Heard = now; Leave(p, now); Up?.Invoke(p.Id);
                    return;
                case Kind.Refuse:
                    if (p == null || p.Open || p.Mine != token) return;
                    Forget(p, null); Down?.Invoke(p.Id, "refused");
                    return;
                case Kind.Bye:
                    if (p == null || !p.Open || p.Mine != token || n < 7 || n < 7 + _in[6]) return;
                    var why = Encoding.UTF8.GetString(_in, 7, _in[6]); Forget(p, null); Down?.Invoke(p.Id, why);
                    return;
                case Kind.Data:
                    if (n < Head) return;
                    if (p != null && p.Open && p.Mine == token) { Data(p, n, now); return; }
                    var w = GuestAt(key);
                    if (w >= 0 && _guests[w].Mine == token)
                    {
                        var c = _guests[w]; _guests.RemoveAt(w);
                        if (p != null) { Forget(p, null); Down?.Invoke(p.Id, "left"); if (_wire == null) return; } // the same Mac again, from the start
                        p = Add(c.To, c.Mine, c.Theirs, now); p.Open = true; Up?.Invoke(p.Id);
                        if (!p.Gone && _wire != null) Data(p, n, now);
                        return;
                    }
                    foreach (var f in _farewells) if (f.Key == key && f.Mine == token && now >= f.Next) { f.Next = now + 0.05; Raw(f.Packet, f.Packet.Length, f.To, now); return; } // it has not heard yet that it is over
                    return;
            }
        }

        /// <summary>
        /// Somebody we know under another address: a Mac on Wi-Fi and cable answers from the one macOS likes best, not always from the one we asked, and in the middle of a match a cable is plugged in or a router gives out a new number.
        /// Our own random number in the packet says who it is, so from now on we talk to them there.
        /// </summary>
        Peer Moved(uint token, long key)
        {
            if (token == 0) return null;
            foreach (var p in _peers) if (p.Mine == token) { if (_byKey.TryGetValue(p.Key, out var q) && q == p) _byKey.Remove(p.Key); p.Key = key; p.To = (byte[])_wire.From.Clone(); _byKey[key] = p; return p; }
            return null;
        }

        void Data(Peer p, int n, double now)
        {
            var bits = _in[12]; var end = n - bits; if (end < Head) return;
            if (now - p.Heard > NetStats.Silent) { NetStats.Silences++; NetStats.Longest = Math.Max(NetStats.Longest, now - p.Heard); } p.Heard = now; p.HasStamp = true; p.Stamp = GetShort(_in, 6); p.StampAt = now;
            if ((_in[13] & 1) != 0) Time(p, (ushort)(Tick(now) - GetShort(_in, 8)));
            Confirmed(p, GetShort(_in, 10), end, bits);
            for (var at = Head; at + 3 <= end;)
            {
                var type = _in[at];
                if (type == IsLoose)
                {
                    int length = GetShort(_in, at + 1); at += 3; if (length == 0 || at + length > end) return;
                    Tell(p, _in, at, length); at += length;
                }
                else if ((type & ~(First | Last)) == IsSure && at + 5 <= end)
                {
                    var seq = GetShort(_in, at + 1); int length = GetShort(_in, at + 3); at += 5; if (length == 0 || length > Piece || at + length > end) return;
                    p.OweAck = true; Arrived(p, seq, (type & First) != 0, (type & Last) != 0, at, length); at += length;
                }
                else return;
                if (p.Gone || _wire == null) return;
            }
        }

        void Time(Peer p, ushort halves)
        {
            var s = halves > 60000 ? 0f : halves / 2000f; if (s > 10f) return;
            if (p.Rtt < 0f) { p.Rtt = s; p.Swing = s / 2f; return; }
            p.Swing += (Math.Abs(s - p.Rtt) - p.Swing) / 8f; p.Rtt += (s - p.Rtt) / 8f;
        }

        void Confirmed(Peer p, ushort want, int bitsAt, int bits)
        {
            if ((ushort)(want - p.Base) > (ushort)(p.Next - p.Base)) return; // older than what we know, or rubbish
            while (p.Base != want) { Landed(p, p.Base); p.Base++; }
            for (var i = 0; i < bits * 8; i++)
            {
                if ((_in[bitsAt + (i >> 3)] & 1 << (i & 7)) == 0) continue;
                var seq = (ushort)(want + 1 + i); if ((ushort)(seq - p.Base) < (ushort)(p.Next - p.Base)) Landed(p, seq);
            }
        }
        void Landed(Peer p, ushort seq) { ref var s = ref p.Flying[seq & WindowMask]; Give(s); s = null; }

        void Arrived(Peer p, ushort seq, bool first, bool last, int at, int length)
        {
            var ahead = (ushort)(seq - p.Want); if (ahead >= Window) return; // had it, or rubbish
            if (ahead > 0)
            {
                ref var place = ref p.Early[seq & WindowMask]; if (place != null) return;
                var s = place = Take(length); Buffer.BlockCopy(_in, at, s.Data, 0, length); s.Length = length; s.First = first; s.Last = last;
                if ((ushort)(p.High - p.Want) <= ahead) p.High = (ushort)(seq + 1);
                return;
            }
            Step(p); Next(p, first, last, _in, at, length);
            while (!p.Gone && _wire != null && p.Early[p.Want & WindowMask] is { } e)
            {
                p.Early[p.Want & WindowMask] = null; Step(p); Next(p, e.First, e.Last, e.Data, 0, e.Length); Give(e);
            }
        }
        static void Step(Peer p) { if (p.High == p.Want) p.High++; p.Want++; }

        void Next(Peer p, bool first, bool last, byte[] data, int at, int length)
        {
            if (first && last) { p.WholeLength = -1; Tell(p, data, at, length); return; }
            if (first) { p.Whole ??= new byte[SureMax]; p.WholeLength = 0; }
            if (p.WholeLength < 0 || p.WholeLength + length > SureMax) { p.WholeLength = -1; return; }
            Buffer.BlockCopy(data, at, p.Whole, p.WholeLength, length); p.WholeLength += length;
            if (last) { var n = p.WholeLength; p.WholeLength = -1; Tell(p, p.Whole, 0, n); }
        }

        /// <summary>A mistake in a handler must not stop the link.</summary>
        void Tell(Peer p, byte[] data, int at, int length) { try { Got?.Invoke(p.Id, data, at, length); } catch (Exception e) { UnityEngine.Debug.LogException(e); } }

        // ---- packets going out

        void Flush(Peer p, double now)
        {
            p.Packets = 0;
            var wait = p.Rtt < 0f ? 0.1 : Math.Max(0.03, 1.5 * p.Rtt + 2 * p.Swing);
            var flying = p.Waiting.Count; for (var seq = p.Base; seq != p.Next; seq++) if (p.Flying[seq & WindowMask] != null) flying++;
            p.Quiet = flying <= QuietMax;
            for (var seq = p.Base; seq != p.Next && p.Packets < PacketsPerFlush; seq++)
            {
                var s = p.Flying[seq & WindowMask]; if (s == null || now < s.Due) continue;
                Write(p, s, wait, now); NetStats.Repeated++;
            }
            while (p.Waiting.Count > 0 && (ushort)(p.Next - p.Base) < Window && p.Packets < PacketsPerFlush)
            {
                var s = p.Waiting.Dequeue(); s.Seq = p.Next; p.Flying[p.Next++ & WindowMask] = s; Write(p, s, wait, now);
            }
            if (p.Length > Head || p.OweAck || now - p.Sent >= KeepAlive) Leave(p, now);
        }

        void Write(Peer p, Part s, double wait, double now)
        {
            if (p.Length + 5 + s.Length + Bits(p) > MaxPacket) Leave(p, now);
            // One lost piece holds up all that follow. While there is little to send, a small piece goes out a second time unasked, and repeats do not slow down.
            s.Due = now + (p.Quiet && s.Length <= SmallMax ? s.Tries == 0 ? Math.Min(wait, Unasked) : wait : wait * Math.Min(4, 1 + 0.5 * s.Tries)); s.Tries++;
            var o = p.Out; var n = p.Length; o[n] = (byte)(IsSure | (s.First ? First : 0) | (s.Last ? Last : 0)); Put(o, n + 1, s.Seq); Put(o, n + 3, s.Length);
            Buffer.BlockCopy(s.Data, 0, o, n + 5, s.Length); p.Length = n + 5 + s.Length;
        }

        /// <summary>Bytes needed to say which pieces after the missing one are here.</summary>
        static int Bits(Peer p) { var n = (ushort)(p.High - p.Want); return n < 2 ? 0 : (n + 6) / 8; }

        /// <summary>Puts the top on the packet being filled, sends it and begins the next.</summary>
        void Leave(Peer p, double now)
        {
            var o = p.Out; var bits = Math.Min(Bits(p), MaxPacket - p.Length);
            Top(o, Kind.Data, p.Theirs); Put(o, 6, Tick(now)); Put(o, 8, p.HasStamp ? p.Stamp + (int)((now - p.StampAt) * 2000) : 0); Put(o, 10, p.Want); o[12] = (byte)bits; o[13] = (byte)(p.HasStamp ? 1 : 0);
            for (var i = 0; i < bits; i++)
            {
                var b = 0; for (var k = 0; k < 8; k++) { var ahead = 1 + i * 8 + k; if (ahead < Window && p.Early[p.Want + ahead & WindowMask] != null) b |= 1 << k; }
                o[p.Length + i] = (byte)b;
            }
            if (!Raw(o, p.Length + bits, p.To, now)) p.Packets = PacketsPerFlush; // macOS is full: enough for this frame, Sure comes again by itself
            p.Length = Head; p.Packets++; p.Sent = now; p.OweAck = false;
        }

        bool Raw(byte[] data, int length, byte[] to, double now)
        {
            if (_weather == null) return _wire.Send(data, length, to);
            _weather.Send(data, length, to, now); return true;
        }

        // ---- small things

        Part Take(int length) { var pool = length <= 128 ? _small : _large; return pool.Count > 0 ? pool.Pop() : new Part { Data = new byte[length <= 128 ? 128 : Piece] }; }
        void Give(Part s) { if (s != null) (s.Data.Length <= 128 ? _small : _large).Push(s); }
        static ushort Tick(double now) => (ushort)(long)(now * 2000); // half milliseconds
        static void Top(byte[] b, Kind kind, uint token) { b[0] = Magic; b[1] = (byte)kind; PutInt(b, 2, token); }
        static void Put(byte[] b, int at, int v) { b[at] = (byte)v; b[at + 1] = (byte)(v >> 8); }
        static void PutInt(byte[] b, int at, uint v) { for (var i = 0; i < 4; i++) b[at + i] = (byte)(v >> 8 * i); }
        static ushort GetShort(byte[] b, int at) => (ushort)(b[at] | b[at + 1] << 8);
        static uint GetInt(byte[] b, int at) => (uint)(b[at] | b[at + 1] << 8 | b[at + 2] << 16 | b[at + 3] << 24);
        static uint Token() { var b = new byte[4]; RandomNumberGenerator.Fill(b); var v = GetInt(b, 0); return v == 0 ? 1 : v; }
    }
}
