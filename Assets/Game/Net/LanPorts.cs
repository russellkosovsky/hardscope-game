using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

[assembly: InternalsVisibleTo("Hardscope.Net.Tests")]

namespace Hardscope
{
    /// <summary>The networks this Mac is on, IPv4 only: Wi-Fi, Ethernet, Thunderbolt. No loopback, no VPN, and 169.254 (two Macs on a cable, no router) only when there is nothing else.</summary>
    static class LanPorts
    {
        public struct Port { public string Name; public IPAddress Address, Broadcast; }
        const int IsUp = 1, CanBroadcast = 2, IsLoopback = 8, IsPointToPoint = 0x10, IsRunning = 0x40;
        [DllImport("libc")] static extern int getifaddrs(out IntPtr first);
        [DllImport("libc")] static extern void freeifaddrs(IntPtr first);

        public static List<Port> All()
        {
            var all = new List<Port>(); var bare = new List<Port>(); if (getifaddrs(out var first) != 0) return all;
            // struct ifaddrs on 64 bit: next, name, flags (4 bytes and 4 empty), address, netmask, broadcast
            for (var i = first; i != IntPtr.Zero; i = Marshal.ReadIntPtr(i))
            {
                var flags = Marshal.ReadInt32(i, 16); var a = V4(Marshal.ReadIntPtr(i, 24)); var b = V4(Marshal.ReadIntPtr(i, 40));
                if (a == null || b == null || (flags & (IsUp | CanBroadcast | IsRunning)) != (IsUp | CanBroadcast | IsRunning) || (flags & (IsLoopback | IsPointToPoint)) != 0) continue;
                var n = a.GetAddressBytes(); if (n[0] == 0) continue;
                (n[0] == 169 && n[1] == 254 ? bare : all).Add(new Port { Name = Marshal.PtrToStringAnsi(Marshal.ReadIntPtr(i, 8)) ?? "", Address = a, Broadcast = b });
            }
            freeifaddrs(first); return all.Count > 0 ? all : bare;
        }
        static IPAddress V4(IntPtr p)
        {
            if (p == IntPtr.Zero || Marshal.ReadByte(p, 1) != 2) return null;
            var b = new byte[4]; Marshal.Copy(p + 4, b, 0, 4); return new IPAddress(b);
        }

        /// <summary>The address by which this Mac goes out into the world, or null. Asks macOS for the way only; nothing is sent (192.0.2.1 belongs to nobody).</summary>
        public static IPAddress WayOut()
        {
            try { using var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp); s.Connect(new IPEndPoint(IPAddress.Parse("192.0.2.1"), 9)); return ((IPEndPoint)s.LocalEndPoint).Address; }
            catch (SocketException) { return null; }
        }

        /// <summary>For the log: which networks there are and where the way out goes, without an address.</summary>
        public static string Say() { var all = All(); var way = WayOut(); return $"networks: {(all.Count == 0 ? "none" : string.Join(" ", all.ConvertAll(p => p.Name)))}, the way out: {(way == null ? "none" : all.Find(p => p.Address.Equals(way)).Name ?? "a VPN")}"; }

        /// <summary>The one to show to a person: the port with the way out; when that is a VPN, the first real one (en0 before en1, bridges of virtual machines last).</summary>
        public static IPAddress Best(List<Port> all, IPAddress wayOut)
        {
            IPAddress best = null; var rank = int.MaxValue;
            foreach (var p in all)
            {
                var r = p.Address.Equals(wayOut) ? 0 : p.Name.StartsWith("en", StringComparison.Ordinal) && int.TryParse(p.Name.Substring(2), out var n) ? 1 + n : 1000;
                if (r < rank) { rank = r; best = p.Address; }
            }
            return best;
        }
    }
}
