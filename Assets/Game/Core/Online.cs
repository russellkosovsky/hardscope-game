using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Solo: nobody else (bots do not count). Host: this Mac runs the match and decides. Guest: this Mac plays in somebody else's match.</summary>
    public enum NetRole { Solo, Host, Guest }
    public enum OnlineState { Off, Searching, Connecting, Lobby, Loading, Playing }

    /// <summary>A person in the lobby or the match. Ids are 1 to 12, the host is always 1; the soldier of seat n has Actor.NetId n.</summary>
    [Serializable] public sealed class LobbySeat { public byte Id; public string Name = ""; public Team Team = Team.Alpha; public bool Host, Me, Loaded; /// <summary>Milliseconds there and back, as the host measures it.</summary>
        public int Ping; /// <summary>Came in while a match was running: in for the next one.</summary>
        public bool Waiting; }

    /// <summary>A game somebody on this network has opened.</summary>
    [Serializable] public sealed class FoundGame { public string Name, Address, Scene, Version; public GameMode Mode; public int People, Room; public bool Running, SameVersion; }

    /// <summary>Playing with other people on the same network. Nothing opens a socket before Search, Host or Join is called. Implemented by the Net module.</summary>
    public interface IOnline
    {
        OnlineState State { get; }
        NetRole Role { get; }
        IReadOnlyList<LobbySeat> Seats { get; }
        IReadOnlyList<FoundGame> Games { get; }
        LobbySeat Me { get; }
        /// <summary>What will be, or is being, played. Only the host may change it (SetConfig). enemyBots and friendlyBots are how many soldiers a side has INCLUDING people: bots fill what people leave empty.</summary>
        MatchConfig Config { get; }
        /// <summary>This Mac's own address, for somebody who does not see the game in the list.</summary>
        string Address { get; }
        /// <summary>One plain sentence when something went wrong (host gone, other version, full, no answer), else empty. Stays until the next Search, Host or Join.</summary>
        string Trouble { get; }
        /// <summary>Anything above has changed. Raised on the main thread.</summary>
        event Action Changed;

        void Search(bool on);
        bool Host(MatchConfig config);
        void Join(string address);
        void Leave();
        void SetConfig(MatchConfig config);
        void SetName(string name);
        /// <summary>Everybody may move themselves, the host anybody.</summary>
        void SetTeam(byte seat, Team team);
        /// <summary>Host: loads the map on every Mac. Also "play again" and "next map".</summary>
        void Launch();
        /// <summary>Host: everybody back to the lobby.</summary>
        void ToLobby();
    }

    public static class Online
    {
        public static IOnline Current;
        public static NetRole Role => Current?.Role ?? NetRole.Solo;
        /// <summary>Other people are in it: the clock never stops, not for a menu either.</summary>
        public static bool Active => Role != NetRole.Solo;
        /// <summary>The way into Zombies with friends. Open since 26 December 2026; -hsNoNights shuts it for one run.</summary>
        public static bool Nights = !Array.Exists(Environment.GetCommandLineArgs(), a => a == "-hsNoNights");
        /// <summary>So many people at most play Zombies together.</summary>
        public const int NightPeople = 4;
        public static bool Host => Role == NetRole.Host;
        public static bool Guest => Role == NetRole.Guest;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Current = null;
    }

    /// <summary>Asked before damage is done to an actor. Null when nobody else is playing.</summary>
    public interface IDamageGate
    {
        /// <summary>True: this Mac decides, go on. False: nothing happens here (the gate has passed it on to the host, or it is only the echo of what happens elsewhere).</summary>
        bool Decides(Actor victim, in DamageInfo info);
    }

    /// <summary>What a body does besides walking, aiming and firing; the other Macs show it.</summary>
    public enum BodyAct { Reload, Melee, Throw, Climb }
    /// <summary>Seconds: how long it takes. At: whom the knife is meant for (or null). From, To: only for Climb, where the feet leave and where they will stand.</summary>
    public struct ActEvent { public Actor Actor; public BodyAct Act; public float Seconds; public Actor At; public Vector3 From, To; }
}
