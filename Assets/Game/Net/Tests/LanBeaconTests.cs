using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using NUnit.Framework;

namespace Hardscope
{
    /// <summary>On 127.0.0.1 only. Test games of other people on this Mac use the same row of ports, so each test looks for its own card.</summary>
    public class LanBeaconTests
    {
        double _now; readonly List<LanBeacon> _all = new();
        LanBeacon New() { var b = new LanBeacon(true, () => _now); _all.Add(b); return b; }
        [SetUp] public void Begin() { _now = 1000; _all.Clear(); }
        [TearDown] public void End() { foreach (var b in _all) b.Dispose(); }
        void Run(double seconds) { for (var end = _now + seconds; _now < end; _now += 0.05) { foreach (var b in _all) b.Poll(); Thread.Sleep(1); } }

        /// <summary>On a busy Mac macOS may need longer to carry a packet than the made-up clock thinks.</summary>
        bool Soon(Func<bool> ok) { for (var i = 0; i < 3000 && !ok(); i++) { foreach (var b in _all) b.Poll(); Thread.Sleep(1); } return ok(); }

        [Test] public void EverybodyWhoListensHearsEveryGame()
        {
            byte[] one = Guid.NewGuid().ToByteArray(), two = Guid.NewGuid().ToByteArray();
            LanBeacon hostOne = New(), hostTwo = New(), a = New(), b = New(); var heard = new Dictionary<(LanBeacon, Guid), int>();
            foreach (var l in new[] { a, b }) l.Heard += (from, card) => { Assert.AreEqual(IPAddress.Loopback, from); if (card.Length == 16) { var k = (l, new Guid(card)); heard[k] = heard.TryGetValue(k, out var n) ? n + 1 : 1; } };
            hostOne.Announce(one); hostTwo.Announce(two); Assert.IsTrue(a.Listen(true)); Assert.IsTrue(b.Listen(true)); Run(3);
            foreach (var l in new[] { a, b }) foreach (var c in new[] { one, two }) Assert.That(heard.TryGetValue((l, new Guid(c)), out var n) ? n : 0, Is.InRange(3, 6));
            hostOne.Announce(null); Run(0.2); heard.Clear(); Run(2);
            Assert.IsFalse(heard.ContainsKey((a, new Guid(one)))); Assert.IsTrue(heard.ContainsKey((a, new Guid(two))));
        }

        /// <summary>A new Mac: the first question goes out while macOS itself asks whether the game may use the local network, and is thrown away. Allow is pressed four seconds later.</summary>
        [Test] public void PressingAllowIsNoticed()
        {
            var card = Guid.NewGuid().ToByteArray(); var guest = New(); var heard = 0; guest.Heard += (_, c) => { if (c.Length == 16 && new Guid(c) == new Guid(card)) heard++; }; var open = _now + 4; UdpWire.Shut = () => _now < open;
            try { Assert.IsTrue(guest.Listen(true)); Run(3.5); Assert.IsTrue(guest.NoWay, "macOS still asks"); Run(3); Assert.IsFalse(guest.NoWay, "allowed, and nobody has a game open yet"); New().Announce(card); Run(0.5); Assert.IsTrue(Soon(() => heard > 0)); } finally { UdpWire.Shut = null; }
        }
        /// <summary>Wi-Fi drops broadcasts, some routers all of them: whoever looks asks again, and is answered straight.</summary>
        [Test] public void ALostQuestionIsAskedAgain()
        {
            var asked = 0; using var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false }; var row = 43880; for (; row < 43912; row++) try { s.Bind(new IPEndPoint(IPAddress.Loopback, row)); break; } catch (SocketException) { }
            var guest = New(); guest.Listen(true); var b = new byte[2048]; for (var i = 0; i < 10; i++) { Run(1); while (s.Available > 0) { var n = s.Receive(b); if (n >= 11 && b[0] == 'H' && b[4] == 1) asked++; } } Assert.GreaterOrEqual(asked, 4);
        }

        [Test] public void WhoAsksIsAnsweredAtOnce()
        {
            var card = Guid.NewGuid().ToByteArray(); var host = New(); host.Announce(card); Run(0.5);
            var guest = New(); var heard = false; guest.Heard += (_, c) => heard |= c.Length == 16 && new Guid(c) == new Guid(card);
            guest.Listen(true); Run(0.3); Assert.IsTrue(Soon(() => heard));
        }

        /// <summary>The beacon's port is one and the same for every copy of the game on a Mac, the game's own port is not.</summary>
        [Test] public void SeveralCopiesHaveTheSameBeaconPort()
        {
            using var one = UdpWire.Open(IPAddress.Loopback, 0, true, true); Assert.IsNotNull(one); using var two = UdpWire.Open(IPAddress.Loopback, one.Port, true, true); Assert.IsNotNull(two); Assert.AreEqual(one.Port, two.Port);
            using var mine = UdpWire.Open(IPAddress.Loopback, 0, false, false); Assert.IsNull(UdpWire.Open(IPAddress.Loopback, mine.Port, false, false));
        }

        [Test] public void RubbishAndLargeCardsDoNoHarm()
        {
            var guest = New(); guest.Listen(true); guest.Heard += (_, c) => Assert.LessOrEqual(c.Length, LanBeacon.CardMax);
            using var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp); var dice = new Random(5);
            for (var i = 0; i < 500; i++)
            {
                var b = new byte[dice.Next(0, 1400)]; dice.NextBytes(b); if (b.Length > 5 && i % 2 == 0) { b[0] = (byte)'H'; b[1] = (byte)'S'; b[2] = (byte)'B'; b[3] = (byte)'1'; b[4] = (byte)(i % 4); }
                s.SendTo(b, new IPEndPoint(IPAddress.Loopback, 43880 + i % 8)); if (i % 50 == 0) Run(0.05);
            }
            Run(0.2); Assert.Throws<ArgumentException>(() => guest.Announce(new byte[LanBeacon.CardMax + 1]));
        }

        [Test] public void TheAddressToReadOutIsARealNetworkNotAVpn()
        {
            LanPorts.Port P(string name, string ip) => new() { Name = name, Address = IPAddress.Parse(ip), Broadcast = IPAddress.Broadcast };
            var all = new List<LanPorts.Port> { P("bridge100", "192.168.64.1"), P("en7", "10.0.0.7"), P("en0", "192.168.1.20") };
            Assert.AreEqual("10.0.0.7", LanPorts.Best(all, IPAddress.Parse("10.0.0.7")).ToString());
            Assert.AreEqual("192.168.1.20", LanPorts.Best(all, IPAddress.Parse("172.16.0.2")).ToString(), "the way out is a VPN");
            Assert.AreEqual("192.168.1.20", LanPorts.Best(all, null).ToString()); Assert.IsNull(LanPorts.Best(new(), null));
            foreach (var p in LanPorts.All()) { Assert.IsFalse(IPAddress.IsLoopback(p.Address)); Assert.AreEqual(4, p.Broadcast.GetAddressBytes().Length); }
            var mine = LanBeacon.MyAddress(); Assert.IsTrue(mine == "" || IPAddress.TryParse(mine, out _)); var said = LanPorts.Say(); TestContext.WriteLine(said); if (mine != "") StringAssert.DoesNotContain(mine, said);
        }
    }
}
