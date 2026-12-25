using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using NUnit.Framework;

namespace Hardscope
{
    /// <summary>Links on 127.0.0.1 that run on a clock of their own: a minute of bad Wi-Fi takes a second.</summary>
    public class UdpLinkTests
    {
        sealed class Side : IDisposable
        {
            public readonly UdpLink Link; public readonly List<int> Ups = new(); public readonly List<(int id, string why)> Downs = new(); public Action<int, byte[], int, int> On;
            public Side(Func<double> clock, LinkWeather w = null, int port = 0)
            {
                Link = new UdpLink(w, clock); Assert.IsTrue(Link.Open(port, true)); Link.Up += Ups.Add; Link.Down += (i, why) => Downs.Add((i, why)); Link.Got += (i, b, s, n) => On?.Invoke(i, b, s, n);
            }
            public IPEndPoint At => new(IPAddress.Loopback, Link.Port);
            public void Dispose() => Link.Dispose();
        }
        double _now; readonly List<Side> _sides = new();
        Side New(LinkWeather w = null, bool listening = false) { var s = new Side(() => _now, w); s.Link.Listening = listening; _sides.Add(s); return s; }
        static LinkWeather Bad(int seed) => new(seed) { LagMs = 100, JitterMs = 30, LossPercent = 20, DoublePercent = 10, SwapPercent = 10 };
        [SetUp] public void Begin() { _now = 1000; _sides.Clear(); _wait = 200; _missing = NetStats.PacketsOut - NetStats.PacketsIn; }
        [TearDown] public void End() { foreach (var s in _sides) s.Dispose(); }
        int _missing, _wait;
        /// <summary>One frame of 1/60 s. macOS needs a few real microseconds to carry a packet over 127.0.0.1: poll until everything sent has come in. On a busy Mac that can take long, and a clock that runs ahead of the packets looks like silence: so up to 200 ms, but only 3 where a test sends to somebody who does not read.</summary>
        void Frame(Action play = null)
        {
            _now += 1 / 60.0; var t = Stopwatch.StartNew();
            do foreach (var s in _sides) s.Link.Poll(); while (NetStats.PacketsOut - NetStats.PacketsIn > _missing && t.ElapsedMilliseconds < _wait);
            _missing = NetStats.PacketsOut - NetStats.PacketsIn; play?.Invoke(); foreach (var s in _sides) s.Link.Flush();
        }
        bool Until(Func<bool> done, double seconds, Action play = null) { for (var end = _now + seconds; _now < end;) { if (done()) return true; Frame(play); } return done(); }
        (int guest, int host) Join(Side guest, Side host) { var n = host.Ups.Count; var id = guest.Link.Connect(host.At); Assert.IsTrue(Until(() => host.Ups.Count > n && guest.Ups.Contains(id), 5), $"never came up: guest {string.Join(',', guest.Ups)} down {string.Join(',', guest.Downs)}, host {string.Join(',', host.Ups)} down {string.Join(',', host.Downs)}, packets {NetStats.PacketsOut} out {NetStats.PacketsIn} in"); return (id, host.Ups[n]); }

        [Test] public void TwoSidesMeetTalkAndPart()
        {
            Side host = New(null, true), guest = New(); var (g, h) = Join(guest, host);
            string heard = null, answer = null; host.On = (i, b, s, n) => { heard = Encoding.UTF8.GetString(b, s, n); host.Link.Send(i, b, s, n, Lane.Loose); }; guest.On = (i, b, s, n) => answer = Encoding.UTF8.GetString(b, s, n);
            var hello = Encoding.UTF8.GetBytes("hello"); guest.Link.Send(g, hello, 0, hello.Length, Lane.Sure);
            Assert.IsTrue(Until(() => answer == "hello", 1)); Assert.AreEqual("hello", heard);
            host.Link.Drop(h, "the host has closed the game"); Assert.IsTrue(Until(() => guest.Downs.Count > 0, 1)); Assert.AreEqual((g, "the host has closed the game"), guest.Downs[0]);
        }

        [Test] public void TenThousandSureMessagesArriveOnceAndInOrderInBadWeather()
        {
            Side host = New(Bad(1), true), guest = New(Bad(2)); var (g, h) = Join(guest, host);
            int sentUp = 0, sentDown = 0, gotUp = 0, gotDown = 0; var b = new byte[40]; string wrong = null;
            host.On = (_, d, s, n) => { if (n != 4 + gotUp % 37 || BitConverter.ToInt32(d, s) != gotUp) wrong ??= $"up {gotUp}"; gotUp++; };
            guest.On = (_, d, s, n) => { if (n != 4 + gotDown % 37 || BitConverter.ToInt32(d, s) != gotDown) wrong ??= $"down {gotDown}"; gotDown++; };
            void Send(Side from, int to, ref int i) { for (var k = 0; k < 5 && i < 10000; k++, i++) { BitConverter.TryWriteBytes(b, i); from.Link.Send(to, b, 0, 4 + i % 37, Lane.Sure); } }
            var t = _now; Assert.IsTrue(Until(() => gotUp >= 10000 && gotDown >= 10000, 120, () => { Send(guest, g, ref sentUp); Send(host, h, ref sentDown); }), $"{gotUp} and {gotDown} after 120 s");
            for (var i = 0; i < 120; i++) Frame();
            Assert.IsNull(wrong); Assert.AreEqual(10000, gotUp); Assert.AreEqual(10000, gotDown); Assert.IsEmpty(host.Downs); Assert.IsEmpty(guest.Downs);
            TestContext.WriteLine($"10000 each way in {_now - t:0.0} s, rtt {host.Link.Rtt(h) * 1000:0} ms");
        }

        [Test] public void AFewSureMessagesAreNotHeldUpLongByALoss()
        {
            LinkWeather W(int seed) => new(seed) { LagMs = 120, JitterMs = 20, LossPercent = 5 }; Side host = New(W(11), true), guest = New(W(12)); var (_, h) = Join(guest, host);
            var late = new List<double>(); var b = new byte[60]; int n = 0, frame = 0; guest.On = (_, d, s, len) => { if (len == 60) late.Add(_now - BitConverter.ToDouble(d, s)); };
            void Play() { host.Link.Send(h, new byte[300], 0, 300, Lane.Loose); if (frame++ % 4 == 0 && n < 3000) { n++; BitConverter.TryWriteBytes(b, _now); host.Link.Send(h, b, 0, 60, Lane.Sure); } }
            var again = NetStats.Repeated; Assert.IsTrue(Until(() => late.Count == 3000, 220, Play)); late.Sort(); again = NetStats.Repeated - again;
            TestContext.WriteLine($"Sure at 120 ms, 5 % loss: median {late[1500] * 1000:0} ms, 99 % {late[2970] * 1000:0} ms, worst {late[^1] * 1000:0} ms, {again / 3000f:0.00} repeats each");
            Assert.Less(late[2970], 0.3);
        }

        [Test] public void NumbersWrapAroundWithoutATrace()
        {
            var w = new LinkWeather(3) { LagMs = 10, JitterMs = 5, LossPercent = 2, DoublePercent = 2 }; Side host = New(null, true), guest = New(w); var (g, _) = Join(guest, host);
            int sent = 0, got = 0; string wrong = null; var b = new byte[4]; host.On = (_, d, s, n) => { if (BitConverter.ToInt32(d, s) != got) wrong ??= $"{got}"; got++; };
            Assert.IsTrue(Until(() => got >= 150000, 120, () => { for (var k = 0; k < 60 && sent < 150000; k++) { BitConverter.TryWriteBytes(b, sent++); guest.Link.Send(g, b, 0, 4, Lane.Sure); } })); Assert.IsNull(wrong);
        }

        [Test] public void LargeMessagesComeWholeInBadWeather()
        {
            Side host = New(Bad(5), true), guest = New(Bad(6)); var (g, _) = Join(guest, host); var dice = new Random(4); var sent = new List<byte[]>(); var got = new List<byte[]>();
            host.On = (_, d, s, n) => got.Add(d.AsSpan(s, n).ToArray());
            foreach (var n in new[] { 1, 1100, 1101, 32768, 5, 20000, UdpLink.SureMax, 128, 129 }) { var b = new byte[n]; dice.NextBytes(b); sent.Add(b); guest.Link.Send(g, b, 0, n, Lane.Sure); }
            var t = _now; Assert.IsTrue(Until(() => got.Count == sent.Count, 30)); for (var i = 0; i < sent.Count; i++) CollectionAssert.AreEqual(sent[i], got[i]);
            TestContext.WriteLine($"{sent.ConvertAll(x => x.Length / 1024).Sum()} KB in {_now - t:0.0} s of bad weather");
            Assert.Throws<ArgumentException>(() => guest.Link.Send(g, new byte[2000], 0, 2000, Lane.Loose)); Assert.Throws<ArgumentException>(() => guest.Link.Send(g, new byte[70000], 0, 70000, Lane.Sure));
        }

        [Test] public void ElevenGuestsAtSixtyPosesASecond()
        {
            var host = New(null, true); var guests = new List<(Side side, int id)>(); for (var i = 0; i < 11; i++) { var s = New(); guests.Add((s, Join(s, host).guest)); }
            Assert.AreEqual(11, new HashSet<int>(host.Ups).Count); int up = 0, down = 0; host.On = (_, _, _, _) => up++; foreach (var (s, _) in guests) s.On = (_, _, _, _) => down++;
            byte[] pose = new byte[1 + 8 + 24], world = new byte[1 + 8 + 12 * 26]; // the size of MyPose, and of World with 12 soldiers
            void Play() { foreach (var (s, id) in guests) s.Link.Send(id, pose, 0, pose.Length, Lane.Loose); foreach (var h in host.Ups) host.Link.Send(h, world, 0, world.Length, Lane.Loose); }
            for (var i = 0; i < 120; i++) Frame(Play);
            long bytes = NetStats.BytesOut; int packets = NetStats.PacketsOut, u = up, d = down; GC.Collect(); var trash = GC.GetAllocatedBytesForCurrentThread(); var t = Stopwatch.StartNew();
            for (var i = 0; i < 600; i++) Frame(Play);
            t.Stop(); trash = GC.GetAllocatedBytesForCurrentThread() - trash; packets = NetStats.PacketsOut - packets; bytes = NetStats.BytesOut - bytes;
            Assert.AreEqual(6600, up - u, 30); Assert.AreEqual(6600, down - d, 30); Assert.Less(packets, 13500, "everything of one frame shares a packet");
            Assert.Less(bytes / 10f, 330000f); Assert.Less(trash / (double)packets, 24, "bytes of garbage for each packet"); // the Stopwatch of each Frame is this test's own
            TestContext.WriteLine($"host and 11 guests together {bytes / 10f / 1024f:0} KB a second (with 28 bytes of IP and UDP each: {(bytes + 28f * packets) / 10f * 8f / 1e6f:0.00} Mbit/s), {packets / 600f:0.0} packets a frame, {t.Elapsed.TotalMilliseconds / 600:0.00} ms a frame for all 12, {trash / (double)packets:0.0} bytes of garbage a packet");
        }

        [Test] public void WhoFallsSilentIsLostAfterFiveSeconds()
        {
            Side host = New(null, true), guest = New(), other = New(); var (_, h) = Join(guest, host); var (_, o) = Join(other, host);
            _sides.Remove(guest); _wait = 3; var t = _now; Assert.IsTrue(Until(() => host.Downs.Count > 0, 10)); Assert.AreEqual((h, "lost"), host.Downs[0]); Assert.AreEqual(5, _now - t, 0.4);
            _sides.Add(guest); _wait = 200; Assert.IsTrue(Until(() => guest.Downs.Count > 0, 1), "it hears that it is over when it comes back"); Assert.AreEqual("lost", guest.Downs[0].why);
            for (var i = 0; i < 60; i++) Frame(); Assert.AreEqual(1, host.Downs.Count, "the other one is still there"); Assert.AreEqual(0, other.Downs.Count);
        }

        [Test] public void LoadingAMapForTwentySecondsIsNoLossWithPatience()
        {
            Side host = New(null, true), guest = New(); var (g, h) = Join(guest, host); host.Link.Patience = guest.Link.Patience = 30; var got = 0; guest.On = (_, _, _, _) => got++; var b = new byte[300];
            _sides.Remove(guest); _wait = 3; for (var i = 0; i < 1200; i++) Frame(() => host.Link.Send(h, b, 0, b.Length, Lane.Sure));
            _sides.Add(guest); _wait = 200; Assert.IsTrue(Until(() => got == 1200, 10), $"{got}"); Assert.IsEmpty(host.Downs); Assert.IsEmpty(guest.Downs);
            // The other way round: this Mac stood still, everybody else went on. It must not take its own pause for their silence.
            host.Link.Patience = guest.Link.Patience = 5; Frame(); _now += 20; Frame(); for (var i = 0; i < 60; i++) Frame(); Assert.IsEmpty(guest.Downs); Assert.IsEmpty(host.Downs);
        }

        [Test] public void TheReasonArrivesInBadWeatherAndWhenTheGameEndsAtOnce()
        {
            for (var i = 0; i < 20; i++)
            {
                _wait = 200; Side host = New(Bad(100 + i), true), guest = New(Bad(200 + i)); var (g, h) = Join(guest, host); host.Link.Drop(h, "full");
                var t = _now; Assert.IsTrue(Until(() => guest.Downs.Count > 0, 4)); Assert.AreEqual("full", guest.Downs[0].why); Assert.IsEmpty(host.Downs, "no Down for what you drop yourself"); Assert.Less(_now - t, 2);
                Side second = New(null); var (_, h2) = Join(second, host); _sides.Remove(second); second.Dispose(); _wait = 20; Assert.IsTrue(Until(() => host.Downs.Count > 0, 1)); Assert.AreEqual((h2, "left"), host.Downs[0]);
                foreach (var s in _sides) s.Dispose(); _sides.Clear();
            }
        }

        [Test] public void ClosedDoorsNoAnswerAndPortsInUse()
        {
            Side host = New(), guest = New(); var a = guest.Link.Connect(host.At); Assert.IsTrue(Until(() => guest.Downs.Count > 0, 2)); Assert.AreEqual((a, "refused"), guest.Downs[0]);
            using (var second = new UdpLink(null)) Assert.IsFalse(second.Open(host.Link.Port, true));
            int port; using (var gone = new UdpLink(null)) { gone.Open(0, true); port = gone.Port; }
            _wait = 3; var b = guest.Link.Connect(new IPEndPoint(IPAddress.Loopback, port)); var t = _now; Assert.IsTrue(Until(() => guest.Downs.Count > 1, 10)); Assert.AreEqual((b, "lost"), guest.Downs[1]); Assert.AreEqual(5, _now - t, 0.4);
            _wait = 200; host.Link.Listening = true; Join(guest, host); Assert.AreEqual(0, guest.Link.Connect(new IPEndPoint(IPAddress.IPv6Loopback, port)));
        }

        /// <summary>A Mac on Wi-Fi and cable is asked at one address and answers from the other. Later the other Mac gets a new address in the middle of the talk. Both go on as if nothing had happened.</summary>
        [Test] public void AMacWithTwoAddresses()
        {
            Side host = New(null, true), guest = New(); var doors = new Socket[4]; for (var i = 0; i < 4; i++) { doors[i] = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp); doors[i].Bind(new IPEndPoint(IPAddress.Loopback, 0)); }
            try
            {
                Socket asked = doors[0], answers = doors[1], way = doors[2]; var b = new byte[2048]; var heard = 0; var answered = 0; host.On = (i, d, s, n) => { heard++; host.Link.Send(i, d, s, n, Lane.Sure); }; guest.On = (_, _, _, _) => answered++;
                void Pass() { for (var i = 0; i < 4; i++) while (doors[i].Available > 0) { var n = doors[i].Receive(b); if (i < 2) way.SendTo(b, n, SocketFlags.None, host.At); else answers.SendTo(b, n, SocketFlags.None, guest.At); } }
                // As Frame, but the doors carry the packets on while it waits for macOS.
                bool Until(Func<bool> done, double seconds) { for (var end = _now + seconds; _now < end && !done(); _now += 1 / 60.0) { var t = Stopwatch.StartNew(); do { Pass(); guest.Link.Poll(); host.Link.Poll(); } while (NetStats.PacketsOut - NetStats.PacketsIn > _missing && t.ElapsedMilliseconds < 200); guest.Link.Flush(); host.Link.Flush(); } return done(); }
                var g = guest.Link.Connect((IPEndPoint)asked.LocalEndPoint); Assert.IsTrue(Until(() => host.Ups.Count > 0 && guest.Ups.Count > 0, 5), "answered from another address than the one that was asked"); void Say() { guest.Link.Send(g, b, 0, 9, Lane.Sure); }
                Say(); Assert.IsTrue(Until(() => answered == 1, 2)); way = doors[3]; Say(); Assert.IsTrue(Until(() => answered == 2, 2), "a new address in the middle"); Until(() => false, 8); Say(); Assert.IsTrue(Until(() => answered == 3, 2)); Assert.AreEqual((3, 1, 0, 0), (heard, host.Ups.Count, host.Downs.Count, guest.Downs.Count));
            }
            finally { foreach (var d in doors) d.Dispose(); }
        }

        [Test] public void TheSameMacComesBackAsSomebodyNew()
        {
            Side host = New(null, true), guest = New(); var (g, h) = Join(guest, host); var (g2, h2) = Join(guest, host); Assert.AreNotEqual(g, g2); Assert.AreNotEqual(h, h2);
            Assert.AreEqual(1, host.Downs.Count); Assert.AreEqual("left", host.Downs[0].why); var got = 0; host.On = (i, _, _, _) => { Assert.AreEqual(h2, i); got++; };
            guest.Link.Send(g, new byte[4], 0, 4, Lane.Sure); guest.Link.Send(g2, new byte[4], 0, 4, Lane.Sure); Assert.IsTrue(Until(() => got > 0, 1)); Assert.AreEqual(1, got);
        }

        [Test] public void RubbishAtThePortIsIgnored()
        {
            Side host = New(null, true), guest = New(); var (g, _) = Join(guest, host); int sent = 0, got = 0; string wrong = null; host.On = (_, d, s, n) => { if (n != 4 || BitConverter.ToInt32(d, s) != got) wrong ??= $"{got}"; got++; };
            using var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp); s.Bind(new IPEndPoint(IPAddress.Loopback, 0)); var dice = new Random(8); var b = new byte[4];
            for (var i = 0; i < 20000; i++)
            {
                var junk = new byte[dice.Next(0, 1500)]; dice.NextBytes(junk); if (junk.Length > 13 && i % 4 > 0) { junk[0] = (byte)'H'; junk[1] = (byte)(0x11 + i % 5); junk[12] = 0; }
                s.SendTo(junk, host.At); if (i % 20 == 0) Frame(() => { BitConverter.TryWriteBytes(b, sent++); guest.Link.Send(g, b, 0, 4, Lane.Sure); });
            }
            Assert.IsTrue(Until(() => got == sent, 3)); Assert.IsNull(wrong); Assert.AreEqual(1, host.Ups.Count); Assert.IsEmpty(host.Downs);
        }

        [Test] public void DamagedPacketsOfAFriendDoNotThrow()
        {
            // Somebody who knows the token and sends nonsense: a mistake of ours, or a broken Mac.
            Side host = New(null, true); using var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { ReceiveTimeout = 500 }; s.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            var answer = new byte[1500]; s.SendTo(new byte[] { (byte)'H', 0x11, 1, 2, 3, 4 }, host.At); var end = Stopwatch.StartNew(); while (s.Available == 0 && end.ElapsedMilliseconds < 1000) Frame(); Assert.AreEqual(10, s.Receive(answer));
            var dice = new Random(12);
            for (var i = 0; i < 20000; i++)
            {
                var junk = new byte[dice.Next(14, 1200)]; if (i % 2 == 0) dice.NextBytes(junk); else for (var k = 14; k < junk.Length; k++) junk[k] = (byte)dice.Next(0, 16);
                junk[0] = (byte)'H'; junk[1] = 0x14; Array.Copy(answer, 6, junk, 2, 4); if (i % 3 > 0) junk[12] = (byte)dice.Next(0, 3); s.SendTo(junk, host.At); if (i % 10 == 0) Frame();
            }
            Assert.AreEqual(1, host.Ups.Count); Assert.IsEmpty(host.Downs); var guest = New(); Join(guest, host);
        }
    }
}
