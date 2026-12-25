using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A pretend network: friends who host, join, load slowly and leave, without a socket. Enough to drive every page of playing together.</summary>
    public class FakeOnline : IOnline
    {
        public OnlineState State { get; set; } = OnlineState.Off; public NetRole Role { get; set; } = NetRole.Solo; public readonly List<LobbySeat> People = new(); public readonly List<FoundGame> Found = new(); public IReadOnlyList<LobbySeat> Seats => People; public IReadOnlyList<FoundGame> Games => Found; public LobbySeat Me => People.Find(s => s.Me); public MatchConfig Config { get; set; } = new(); public string Address { get; set; } = "192.168.1.23"; public string Trouble { get; set; } = ""; public event Action Changed;
        public string Said = "", Tried = ""; /// <summary>How often each thing was asked for.</summary>
        public int Searches, Launches, Lobbies, Leaves; public bool Searching;
        /// <summary>What a Join leads to: "" = the lobby at once, null = nobody answers yet, else this trouble.</summary>
        public string Answer = "";
        public void Tell() => Changed?.Invoke();
        /// <summary>Is anybody still listening? A page that has closed must not be.</summary>
        public int Listeners => Changed?.GetInvocationList().Length ?? 0;

        public void Search(bool on) { Searching = on; if (on) { Searches++; Trouble = ""; } if (Role == NetRole.Solo) State = on ? OnlineState.Searching : OnlineState.Off; Tell(); }
        public bool Host(MatchConfig c) { Trouble = ""; Role = NetRole.Host; State = OnlineState.Lobby; Config = c; People.Clear(); People.Add(new LobbySeat { Id = 1, Name = Said, Host = true, Me = true }); Tell(); return true; }
        public void Join(string address) { Tried = address; Trouble = ""; State = OnlineState.Connecting; Tell(); if (Answer == null) return; if (Answer.Length > 0) { Trouble = Answer; State = OnlineState.Off; Tell(); return; } Enter(); }
        /// <summary>In somebody else's lobby.</summary>
        public void Enter() { Role = NetRole.Guest; State = OnlineState.Lobby; People.Clear(); People.Add(new LobbySeat { Id = 1, Name = "Kestrel", Host = true }); People.Add(new LobbySeat { Id = 2, Name = Said, Me = true, Team = Team.Bravo, Ping = 7 }); Tell(); }
        public void Leave() { Leaves++; Gone(""); }
        /// <summary>The game is over for this Mac.</summary>
        public void Gone(string why) { Role = NetRole.Solo; State = OnlineState.Off; People.Clear(); Trouble = why; Tell(); }
        public void SetConfig(MatchConfig c) { Config = c; Tell(); } public void SetName(string n) { Said = n; if (Me is { } me) me.Name = n; Tell(); }
        public void SetTeam(byte seat, Team t) { if (People.Find(s => s.Id == seat) is { } s) s.Team = t; Tell(); }
        public void Launch() { Launches++; State = OnlineState.Loading; foreach (var s in People) s.Loaded = s.Me; Tell(); if (Loads) GameSession.Start(Config); }
        /// <summary>Launch really loads the map. Off for pages over a pretend match.</summary>
        public bool Loads = true;
        public void ToLobby() { Lobbies++; State = OnlineState.Lobby; Tell(); if (Loads) GameSession.ToMenu(); }

        public LobbySeat Add(string name, Team team, int ping, bool loaded = false) { byte id = 1; while (People.Any(s => s.Id == id)) id++; var s = new LobbySeat { Id = id, Name = name, Team = team, Ping = ping, Loaded = loaded }; People.Add(s); Tell(); return s; }
        public void Fill(int n) { var names = new[] { "Anna", "Ben", "Long Name Here", "Dace", "WWWWWWWWWWWWWW", "Emil", "Fritz", "Greta", "Hugo", "Ida", "Jonas" }; for (var i = 0; i < n && People.Count < Together.Room; i++) Add(names[i], i % 2 == 0 ? Team.Bravo : Team.Alpha, 4 + i * 9 % 40); }
        public void Offer() { Found.Clear(); Found.Add(new FoundGame { Name = "Kestrel", Address = "192.168.1.40:27015", Scene = "MP_Outpost", Mode = GameMode.TeamDeathmatch, People = 3, Room = 12, SameVersion = true, Version = Application.version }); Found.Add(new FoundGame { Name = "Anna", Address = "192.168.1.41:27015", Scene = "MP_Drydock", Mode = GameMode.SnipersOnly, People = 5, Room = 12, Running = true, SameVersion = true, Version = Application.version }); Found.Add(new FoundGame { Name = "Ben", Address = "192.168.1.42:27015", Scene = "MP_Highline", Mode = GameMode.FreeForAll, People = 2, Room = 12, Version = "0.1.460" }); Found.Add(new FoundGame { Name = "Greta", Address = "192.168.1.43:27015", Scene = "MP_Highline", Mode = GameMode.TeamDeathmatch, People = 12, Room = 12, SameVersion = true, Version = Application.version }); Tell(); }
    }
}
