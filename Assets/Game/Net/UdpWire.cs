using System;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace Hardscope
{
    /// <summary>One UDP socket that never waits, never throws while it runs and never allocates: Mono's own SendTo and ReceiveFrom make garbage for every packet and throw for every hiccup, so those two calls go straight to macOS.</summary>
    sealed class UdpWire : IDisposable
    {
        const int DontWait = 0x80, Again = 35, Interrupted = 4, NoBuffers = 55;
        [DllImport("libc", EntryPoint = "sendto", SetLastError = true)] static extern IntPtr SendTo(int s, byte[] data, IntPtr length, int flags, byte[] to, int toLength);
        [DllImport("libc", EntryPoint = "recvfrom", SetLastError = true)] static extern IntPtr ReceiveFrom(int s, byte[] data, IntPtr length, int flags, byte[] from, ref int fromLength);
        [DllImport("libc", EntryPoint = "setsockopt")] static extern int SetOption(int s, int level, int name, ref int value, int length);

        Socket _s; int _fd;
        /// <summary>Who sent what Receive has just returned, as macOS writes it (16 bytes). Overwritten by the next one.</summary>
        public readonly byte[] From = new byte[16];
        public int Port { get; private set; }
        /// <summary>The last packet was turned away by macOS because there is no way to that address: no network, or the owner has not yet allowed the game to use the local network.</summary>
        public bool NoWay { get; private set; }

        /// <summary>Null when the port is taken or there is no network. shared: several copies of the game on one Mac may have the same port, and all of them hear a broadcast.</summary>
        public static UdpWire Open(IPAddress on, int port, bool shared, bool broadcast)
        {
            Socket s = null;
            try
            {
                s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false };
                if (shared) { var yes = 1; SetOption((int)s.Handle, 0xffff, 0x0004, ref yes, 4); SetOption((int)s.Handle, 0xffff, 0x0200, ref yes, 4); } // SO_REUSEADDR, SO_REUSEPORT
                if (broadcast) s.EnableBroadcast = true;
                for (var size = 4 << 20; size >= 256 << 10; size /= 2) try { s.ReceiveBufferSize = size; break; } catch (SocketException) { }
                for (var size = 1 << 20; size >= 128 << 10; size /= 2) try { s.SendBufferSize = size; break; } catch (SocketException) { }
                try { s.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.TypeOfService, 0xB8); } catch (SocketException) { } // Wi-Fi sends these ahead of downloads
                s.Bind(new IPEndPoint(on, port));
                return new UdpWire { _s = s, _fd = (int)s.Handle, Port = ((IPEndPoint)s.LocalEndPoint).Port };
            }
            catch (Exception e) when (e is SocketException || e is ObjectDisposedException) { s?.Dispose(); return null; }
        }

        /// <summary>For tests: true as long as macOS shall seem to turn every packet away, as it does while its question about the local network is open.</summary>
        internal static Func<bool> Shut;

        /// <summary>False when macOS has no room for it just now.</summary>
        public bool Send(byte[] data, int length, byte[] to)
        {
            if (Shut != null && Shut()) { NoWay = true; return true; }
            for (var i = 0; _s != null && i < 3; i++)
            {
                if ((long)SendTo(_fd, data, (IntPtr)length, DontWait, to, 16) >= 0) { NoWay = false; NetStats.PacketsOut++; NetStats.BytesOut += length; return true; }
                var e = Marshal.GetLastWin32Error();
                if (e == Interrupted) continue;
                if (e == Again || e == NoBuffers) return false;
                NoWay = e is 1 or 13 or 49 or 50 or 51 or 64 or 65; // not allowed, no such address here, network down, no route
                return true; // gone, like any other lost packet
            }
            return false;
        }

        /// <summary>Length of the next packet, or -1 when there is none.</summary>
        public int Receive(byte[] into)
        {
            for (var i = 0; _s != null && i < 32; i++)
            {
                var n = 16; var got = (int)ReceiveFrom(_fd, into, (IntPtr)into.Length, DontWait, From, ref n);
                if (got >= 0) { NetStats.PacketsIn++; NetStats.BytesIn += got; return got; }
                if (Marshal.GetLastWin32Error() == Again) return -1; // anything else is news about an earlier packet (refused, unreachable) and gone once read
            }
            return -1;
        }

        public void Dispose() { var s = _s; _s = null; try { s?.Dispose(); } catch (SocketException) { } }

        // struct sockaddr_in of macOS: length, family, port (big end first), address, 8 zeros
        public static byte[] Address(IPAddress ip, int port) { var a = ip.GetAddressBytes(); return new byte[] { 16, 2, (byte)(port >> 8), (byte)port, a[0], a[1], a[2], a[3], 0, 0, 0, 0, 0, 0, 0, 0 }; }
        public static long Key(byte[] a) => (long)a[2] << 40 | (long)a[3] << 32 | (long)a[4] << 24 | (long)a[5] << 16 | (long)a[6] << 8 | a[7];
        public static IPAddress Ip(byte[] a) => new(new[] { a[4], a[5], a[6], a[7] });
    }
}
