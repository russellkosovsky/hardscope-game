using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>from: the seat it came from (a guest only ever hears from the host, seat 1). The reader is only good until the handler returns.</summary>
    public delegate void NetHandler(byte from, NetReader r);

    /// <summary>
    /// How the parts of a match talk to the other Macs. The middle of the star is the host: guests send to the host only, and the host passes on what the others need to know.
    /// Handlers run on the main thread, before every other Update. Null when nobody else is playing.
    /// </summary>
    public interface INetBus
    {
        NetRole Role { get; }
        /// <summary>This Mac's seat; the host is 1.</summary>
        byte Me { get; }
        /// <summary>Seconds on the host's clock, the same on every Mac within a few milliseconds. Does not stop or slow down with Time.timeScale.</summary>
        double Clock { get; }
        /// <summary>One handler for each kind of message; a second one replaces the first, null takes it away.</summary>
        void On(NetMsg kind, NetHandler handler);
        /// <summary>An empty message of this kind. There is one writer: fill it and send it before you begin the next.</summary>
        NetWriter Begin(NetMsg kind);
        /// <summary>Host: to all guests, but not to `except`. Guest: to the host.</summary>
        void Send(NetWriter w, Lane lane, byte except = 0);
        /// <summary>Host only: to one guest.</summary>
        void SendTo(byte seat, NetWriter w, Lane lane);

        /// <summary>The people of this match with number, name and team as they were at the launch, the host included. Whoever leaves is taken out. Empty when there is no match.</summary>
        IReadOnlyList<LobbySeat> People { get; }
        /// <summary>Everybody has the map in, or is more than a minute late: the match may begin.</summary>
        bool Ready { get; }
        /// <summary>This person's map is in and their match listens (on every Mac, also for its own seat). Somebody late comes after Ready.</summary>
        event Action<byte> Arrived;
        /// <summary>This person of the match has gone, by wish or not. On every Mac; not raised when the host goes, because then the match is over.</summary>
        event Action<byte> Gone;
        /// <summary>True in a handler whose message had to wait until this Mac had its map in. Count it, but do not make noise and sparks for it.</summary>
        bool CatchingUp { get; }
    }

    public static class NetBus
    {
        public static INetBus Current;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Current = null;
    }
}
