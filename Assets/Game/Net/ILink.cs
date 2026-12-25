using System;
using System.Net;

namespace Hardscope
{
    /// <summary>Data between two Macs over one UDP socket: peers that come and go, a Loose and a Sure lane. Knows nothing about seats or matches. Everything happens inside Poll, on the thread that calls it.</summary>
    public interface ILink : IDisposable
    {
        /// <summary>False when the port is taken or there is no network. 0 = any free port (guests). local: listen on 127.0.0.1 only (tests; macOS then asks the owner nothing).</summary>
        bool Open(int port, bool local);
        int Port { get; }
        /// <summary>Begins to connect; Up or Down follows. The number stands for this peer until Down.</summary>
        int Connect(IPEndPoint to);
        /// <summary>Up to 32 KB on Sure (cut up and put together again), up to 1,150 bytes on Loose. Many small ones in one frame share a packet, which leaves with Flush.</summary>
        void Send(int peer, byte[] data, int start, int length, Lane lane);
        void Poll();
        void Flush();
        /// <summary>Tells the other side why, then forgets the peer.</summary>
        void Drop(int peer, string why);
        /// <summary>Seconds there and back, smoothed.</summary>
        float Rtt(int peer);
        /// <summary>Host: may somebody new come in at all?</summary>
        bool Listening { get; set; }
        /// <summary>Seconds without a word until a peer is lost, 5 at first. More while maps load, when a Mac may stand still for a while.</summary>
        float Patience { get; set; }
        event Action<int> Up;
        /// <summary>A plain word why: "left", "lost" (nothing heard for 5 s), "refused", or what the other side gave as its reason.</summary>
        event Action<int, string> Down;
        event Action<int, byte[], int, int> Got;
    }

    /// <summary>Calls out an open game on the local network and hears others. A plain UDP broadcast, no names of people or Macs in it but the one the host typed.</summary>
    public interface IBeacon : IDisposable
    {
        /// <summary>Call out this once a second until null is given.</summary>
        void Announce(byte[] card);
        /// <summary>Listen, and ask right away so that nobody waits a second.</summary>
        bool Listen(bool on);
        void Poll();
        /// <summary>Address of the sender and its card.</summary>
        event Action<IPAddress, byte[]> Heard;
    }
}
