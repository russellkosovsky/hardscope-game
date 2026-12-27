using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;

namespace Hardscope
{
    /// <summary>
    /// The people who play together: finding and joining a game, the lobby, one clock, launching a match on every Mac, and leaving. The menus see it as IOnline, the match as INetBus.
    /// Knows nothing of Unity's scenes or of time: NetDriver tells it both, and the tests run several of these side by side in one process.
    /// </summary>
    public sealed class NetSession : IOnline, INetBus
    {
        public const int UsualPort = UdpLink.GamePort, Room = 12; const int Magic = 0x31475348, Tries = 10, MostWaiting = 4 << 20;
        /// <summary>Seconds: no answer to a join; no answer from a game that we do hear, so that there is time over there to press Allow when macOS asks whether the game may accept connections; a Mac that is this late does not hold up the others; a game nobody calls out any more.</summary>
        public const double Unanswered = 5, Knocking = 25, TooLate = 60, Stale = 4;
        enum No : byte { Version = 1, Full, NightFull }

        // ---------------------------------------------------------------- what the world gives us
        readonly Func<ILink> _makeLink; readonly Func<IBeacon> _makeBeacon; readonly Func<double> _now; readonly string _version; readonly int _shape;
        /// <summary>Everything stays on 127.0.0.1.</summary>
        public bool Local;
        /// <summary>Not 0: host on this port or not at all.</summary>
        public int Port;
        /// <summary>macOS turns our packets away: its question about the local network is open, or was answered with no.</summary>
        public Func<ILink, bool> NoWay = _ => false; public Func<IBeacon, bool> Mute = _ => false;
        /// <summary>For tests: a guest whose map is still not in.</summary>
        public Func<bool> Slow = () => false;
        /// <summary>This Mac's address, to read out to somebody; "" without a network.</summary>
        public Func<string> Where = LanBeacon.MyAddress;
        /// <summary>Loads the map of this match; goes back to the menu scene.</summary>
        public Action<MatchConfig> Enter = _ => { }; public Action ToMenu = () => { };
        /// <summary>True: we are with others now (or alone, waiting for them). False: it is over, put everything back.</summary>
        public Action<bool> Live = _ => { };
        public Func<string, bool> KnowsMap = _ => true; public Func<string> SavedName = () => ""; public Action<string> SaveName = _ => { };
        public Action<string> Log = _ => { }; public Action<Exception> Failed = _ => { };

        /// <param name="version">As people read it. Only the same version can play together.</param>
        /// <param name="shape">A number that changes when the messages change.</param>
        public NetSession(Func<ILink> link, Func<IBeacon> beacon, Func<double> now, string version, int shape) { _makeLink = link; _makeBeacon = beacon; _now = now; _version = version; _shape = shape; }
        public static int Shape()
        {
            var h = 2166136261u; foreach (NetMsg m in Enum.GetValues(typeof(NetMsg))) foreach (var c in m + "=" + (int)m + ";") h = (h ^ c) * 16777619u; return (int)h;
        }

        /// <summary>Somebody at the other end. On a guest there is one: the host.</summary>
        sealed class Peer { public int Link; public LobbySeat Seat; public double Since, DropAt = double.MaxValue; public byte Begun; public bool Asked; public double AskedAt, HeardAt; }

        // ---------------------------------------------------------------- IOnline
        public OnlineState State { get; private set; } public NetRole Role { get; private set; } public string Address { get; private set; } = ""; public string Trouble { get; private set; } = ""; public event Action Changed;
        readonly List<LobbySeat> _seats = new(), _people = new(); readonly List<FoundGame> _games = new(); /// <summary>For each of the games: when it was heard, and when under the address that stands in the list.</summary>
        readonly List<(ulong id, double at, double there)> _heard = new();
        public IReadOnlyList<LobbySeat> Seats => _seats; public IReadOnlyList<LobbySeat> People => _people; public IReadOnlyList<FoundGame> Games => _games;
        LobbySeat _me; LobbySeat IOnline.Me => _me; public byte Me => _me?.Id ?? 0; public LobbySeat MySeat => _me;
        MatchConfig _config = Checked(new MatchConfig()); public MatchConfig Config => _config;
        string _name; string Name => NetNames.Clean(_name ?? SavedName());

        ILink _link; IBeacon _beacon; readonly Dictionary<int, Peer> _peers = new(); Peer _host; readonly NetWriter _w = new(), _own = new(); readonly NetReader _r = new(); readonly NetClock _clock = new();
        double _frame, _deadline, _joinedAt, _nextPing, _nextLobby, _nextWhere, _calmUntil, _launchedAt, _startAt = -1; bool _polling, _searching, _changed, _tell; string _wanted = ""; ulong _id; byte _round;
        readonly List<(ILink link, List<int> peers)> _closing = new(); readonly List<IBeacon> _quiet = new();

        void Say() { if (_polling) _changed = true; else Changed?.Invoke(); }

        public void Search(bool on)
        {
            if (on == _searching || on && State != OnlineState.Off) return; if (on) Trouble = "";
            _searching = on; if (on) { if (Hear()) State = OnlineState.Searching; else { _searching = false; Trouble = "This Mac cannot look for games right now. You can still type the address of the other Mac."; } }
            else { Hush(); if (State == OnlineState.Searching) State = OnlineState.Off; }
            Say();
        }
        bool Hear()
        {
            _games.Clear(); _heard.Clear(); if (_beacon == null) { _beacon = _makeBeacon(); _beacon.Heard += OnCard; } if (_beacon.Listen(true)) return true; Hush(); return false;
        }
        void Hush() { _games.Clear(); _heard.Clear(); if (_beacon == null) return; _beacon.Heard -= OnCard; if (_polling) _quiet.Add(_beacon); else _beacon.Dispose(); _beacon = null; }

        public bool Host(MatchConfig config)
        {
            Close(null, true); Trouble = ""; _searching = false; Hush(); var link = _makeLink(); var first = Port != 0 ? Port : UsualPort; var open = false; for (var i = 0; i < (Port != 0 ? 1 : Tries) && !open; i++) open = link.Open(first + (i == 0 ? 0 : i + 1), Local); // the one in between is the beacon's
            if (!open) { link.Dispose(); Trouble = "The game could not be opened. Is this Mac on a network?"; State = OnlineState.Off; Say(); return false; }
            Take(link); link.Listening = true; Role = NetRole.Host; State = OnlineState.Lobby; _config = Checked(config, _config.scene); _id = (ulong)Guid.NewGuid().GetHashCode() << 32 | (uint)Guid.NewGuid().GetHashCode(); _round = 0;
            _me = new LobbySeat { Id = 1, Name = Name, Team = _config.playerTeam == Team.Bravo ? Team.Bravo : Team.Alpha, Host = true, Me = true }; _seats.Add(_me); Address = MyPlace();
            _beacon = _makeBeacon(); CallOut(); Live(true); Say(); return true;
        }

        /// <summary>Where a host is to be found. Asked again while the lobby waits: Wi-Fi may be switched on only now, or a cable plugged in.</summary>
        string MyPlace() { _nextWhere = _now() + 3; var ip = Local ? "127.0.0.1" : Where(); return ip == "" || _link.Port == UsualPort ? ip : ip + ":" + _link.Port; }

        public void Join(string address)
        {
            Close(null, true); Trouble = ""; _wanted = (address ?? "").Trim();
            if (!NetPlaces.Read(_wanted, UsualPort, out var to)) { Fail(_wanted == "" ? "Type the address of the other Mac. It looks like 192.168.1.20." : $"\"{NetNames.Clean(_wanted)}\" is not an address. It looks like 192.168.1.20."); return; }
            var link = _makeLink(); if (!link.Open(0, Local)) { link.Dispose(); Fail("This Mac has no network right now."); return; }
            Take(link); link.Listening = false; State = OnlineState.Connecting; _joinedAt = _now(); _deadline = _joinedAt + (Heard(to) ? Knocking : Unanswered); _host = new Peer { Link = link.Connect(to) }; _peers[_host.Link] = _host; link.Flush(); Say();
        }
        /// <summary>Does this game call out to us, so that it is open and the network lets something through?</summary>
        bool Heard(IPEndPoint at) { if (at != null) foreach (var g in _games) if (NetPlaces.Read(g.Address, UsualPort, out var there) && there.Equals(at)) return true; return false; }
        /// <summary>A join that never began. Whoever was searching goes on searching.</summary>
        void Fail(string why) { Trouble = why; State = _searching ? OnlineState.Searching : OnlineState.Off; Say(); }

        public void Leave() { if (_link == null) { if (_searching) Search(false); return; } Close("", false); }

        public void SetConfig(MatchConfig config) { if (Role != NetRole.Host || config == null) return; _config = Checked(config, _config.scene); CallOut(); Tell(); Say(); }

        public void SetName(string name)
        {
            _name = NetNames.Clean(name); SaveName(string.IsNullOrWhiteSpace(name) || _name == NetNames.Nobody ? "" : _name); if (_me == null) return;
            if (Role == NetRole.Host) { _me.Name = NetNames.Unique(_name, Others(_me)); foreach (var p in _people) if (p.Id == 1) p.Name = _me.Name; CallOut(); Tell(); Say(); }
            else ToHost(Own(NetMsg.Rename).Text(_name));
        }
        /// <summary>For this run only: a name from the command line.</summary>
        public void CallMe(string name) => _name = NetNames.Clean(name);

        public void SetTeam(byte seat, Team team)
        {
            if (team is not (Team.Alpha or Team.Bravo)) return; if (Role == NetRole.Guest) { if (seat == Me) ToHost(Own(NetMsg.ChangeTeam).Byte((int)team)); return; }
            var s = Seat(_seats, seat); if (s == null || s.Team == team || Plays(s)) return; s.Team = team; Tell(); Say();
        }

        public void Launch()
        {
            if (Role != NetRole.Host || _seats.Count > Most) return; ClearMatch(); _round = (byte)(_round % 250 + 1); _launchedAt = _now(); _calmUntil = _launchedAt + 20; State = OnlineState.Loading; Trouble = ""; foreach (var s in _seats) { s.Loaded = s.Waiting = false; _people.Add(Copy(s)); }
            foreach (var p in _peers.Values) p.Begun = 0; SendLobby(); var w = Own(NetMsg.Launch).Byte(_round); Write(w, _config); foreach (var p in _peers.Values) if (p.Seat != null) _link.Send(p.Link, w.Buffer, 0, w.Length, Lane.Sure);
            _link.Flush(); _startAt = _launchedAt + 0.5; _playing = Checked(_config); CallOut(); Log($"launch {_round}: {_playing.mode} on {_playing.scene}, {_people.Count} people"); Say();
        }
        MatchConfig _playing;

        public void ToLobby()
        {
            if (Role != NetRole.Host) return; var was = _people.Count > 0; ClearMatch(); State = OnlineState.Lobby; _calmUntil = _now() + 20; foreach (var s in _seats) s.Loaded = s.Waiting = false;
            var w = Own(NetMsg.ToLobby); foreach (var p in _peers.Values) if (p.Seat != null) _link.Send(p.Link, w.Buffer, 0, w.Length, Lane.Sure); SendLobby(); _link.Flush(); CallOut(); if (was) ToMenu(); Say();
        }

        // ---------------------------------------------------------------- opening and closing
        void Take(ILink link) { if (!Local) Log(LanPorts.Say()); _link = link; _clock.Forget(); _frame = _now(); link.Patience = 5; link.Up += OnUp; link.Down += OnDown; link.Got += OnGot; }

        /// <summary>why: a sentence for Trouble; "" when it was our own wish; null when something new begins right away. The link itself is put away after Poll, never from inside its own events.</summary>
        void Close(string why, bool quiet)
        {
            if (_link == null) return; var inMatch = Mine; var had = Role != NetRole.Solo; var link = _link; _link = null; link.Up -= OnUp; link.Down -= OnDown; link.Got -= OnGot; _closing.Add((link, _peers.Keys.ToList())); if (!_polling) PutAway();
            if (Trouble == Knock) Trouble = ""; _peers.Clear(); _host = null; ClearMatch(); _seats.Clear(); _me = null; Role = NetRole.Solo; Address = ""; if (had) Hush(); if (had) _searching = false; State = _searching ? OnlineState.Searching : OnlineState.Off;
            if (!string.IsNullOrEmpty(why)) { Trouble = why; Log(had ? "closed: " + why : "not let in"); } if (had) Live(false); if (inMatch && why != null) ToMenu(); if (!quiet) Say();
        }
        void PutAway()
        {
            foreach (var (link, peers) in _closing) try { foreach (var p in peers) link.Drop(p, "left"); link.Flush(); link.Dispose(); } catch (Exception e) { Failed(e); } _closing.Clear();
            foreach (var b in _quiet) b.Dispose(); _quiet.Clear();
        }
        /// <summary>This Mac is in the match that runs, not only in the lobby.</summary>
        bool Mine => _me != null && Seat(_people, _me.Id) != null;
        bool Plays(LobbySeat s) => Seat(_people, s.Id) != null;
        static LobbySeat Seat(List<LobbySeat> l, byte id) { foreach (var s in l) if (s.Id == id) return s; return null; }
        static LobbySeat Copy(LobbySeat s) => new() { Id = s.Id, Name = s.Name, Team = s.Team, Host = s.Host, Me = s.Me };
        IEnumerable<string> Others(LobbySeat me) => _seats.Where(s => s != me).Select(s => s.Name);

        /// <summary>The usual play of these games on these maps, whatever somebody sent or saved.</summary>
        public static MatchConfig Checked(MatchConfig c, string scene = null) => new()
        {
            mode = Night(c.scene) ? GameMode.Zombies : c.mode is GameMode.TeamDeathmatch or GameMode.FreeForAll or GameMode.SnipersOnly ? c.mode : GameMode.TeamDeathmatch, scene = string.IsNullOrEmpty(c.scene) ? scene ?? "MP_Drydock" : c.scene, friendlyBots = Math.Clamp(c.friendlyBots, 0, Room), enemyBots = Math.Clamp(c.enemyBots, 0, Room),
            difficulty = c.difficulty is >= BotDifficulty.Recruit and <= BotDifficulty.Veteran ? c.difficulty : BotDifficulty.Regular, scoreLimit = Math.Clamp(c.scoreLimit, 0, 1000), timeLimit = float.IsNaN(c.timeLimit) ? 600 : Math.Clamp(c.timeLimit, 0, 3600), playerTeam = c.playerTeam == Team.Bravo ? Team.Bravo : Team.Alpha, seed = c.seed
        };
        /// <summary>A map of the undead: only Zombies is played there, and Zombies only there.</summary>
        static bool Night(string scene) => scene != null && scene.StartsWith("ZM_", StringComparison.Ordinal);
        /// <summary>How many people what is chosen now has room for.</summary>
        int Most => Night(_config.scene) ? Online.NightPeople : Room;
        static void Write(NetWriter w, MatchConfig c) => w.Byte((int)c.mode).Text(c.scene).Byte(c.friendlyBots).Byte(c.enemyBots).Byte((int)c.difficulty).UShort(c.scoreLimit).Float(c.timeLimit);
        /// <summary>Null when it is not whole, or for a map this Mac does not have.</summary>
        MatchConfig ReadConfig(NetReader r)
        {
            var c = new MatchConfig { mode = (GameMode)r.Byte(), scene = r.Text(), friendlyBots = r.Byte(), enemyBots = r.Byte(), difficulty = (BotDifficulty)r.Byte(), scoreLimit = r.UShort(), timeLimit = r.Float() }; return r.Bad || !KnowsMap(c.scene) ? null : Checked(c);
        }

        // ---------------------------------------------------------------- once a frame
        public void Poll()
        {
            _frame = _now(); if (_clock.Known) _clockNow = _clock.Read(_frame, _people.Count > 0); if (_link == null && _beacon == null) return; _polling = true;
            try
            {
                Catch(); if (_link != null) { _link.Patience = State == OnlineState.Lobby ? 12 : State == OnlineState.Connecting || !Impatient ? 30 : 8; _link.Poll(); }
                _beacon?.Poll(); if (_beacon != null) Listen(); if (_link != null) { if (Role == NetRole.Host) HostTick(); else GuestTick(); } Forget();
            }
            catch (Exception e) { Failed(e); }
            finally { _polling = false; PutAway(); }
            if (_changed) { _changed = false; Changed?.Invoke(); }
        }
        /// <summary>Everybody has to be awake now: silence means somebody is gone.</summary>
        bool Impatient { get { if (State == OnlineState.Loading || _frame < _calmUntil) return false; foreach (var p in _people) if (!p.Loaded) return false; return true; } }

        /// <summary>After everything else of the frame: questions about the time go out with the packets, stamped at the last moment.</summary>
        public void Flush()
        {
            if (_link == null) return; var t = _now();
            if (Role == NetRole.Host) { foreach (var p in _peers.Values) if (p.Asked) { p.Asked = false; var w = Own(NetMsg.Pong).Double(p.AskedAt).Double(p.HeardAt).Double(t); _link.Send(p.Link, w.Buffer, 0, w.Length, Lane.Loose); } }
            else if (Role == NetRole.Guest && t >= _nextPing) { _pings++; _nextPing = t + (_pings < 20 ? 0.05 : 0.2); var w = Own(NetMsg.Ping).Double(t); _link.Send(_host.Link, w.Buffer, 0, w.Length, Lane.Loose); }
            _link.Flush();
        }
        int _pings;

        void HostTick()
        {
            foreach (var p in _peers.Values) if (_frame >= p.DropAt || p.Seat == null && p.DropAt == double.MaxValue && _frame - p.Since > Unanswered) { _gone.Add(p.Link); }
            foreach (var g in _gone) { _link.Drop(g, "refused"); _peers.Remove(g); } _gone.Clear();
            if (_startAt >= 0 && (_frame >= _startAt || _peers.Values.All(p => p.Seat == null || p.Begun == _round))) { _startAt = -1; Go(_playing); }
            if (_people.Count > 0) { if (_mapIn && !_me.Loaded && Standing) { Here(_me); _tell = true; } if (!Ready && _me.Loaded && (_people.All(p => p.Loaded) || _frame - _launchedAt > TooLate)) { Ready = true; Count(); State = OnlineState.Playing; _tell = true; Log($"ready: {_people.Count(p => p.Loaded)} of {_people.Count} maps in after {_frame - _launchedAt:0.0} s"); Say(); } }
            foreach (var p in _peers.Values) if (p.Seat != null) p.Seat.Ping = (int)Math.Round(Math.Clamp(_link.Rtt(p.Link), 0f, 9.999f) * 1000);
            if (State == OnlineState.Lobby && _frame >= _nextWhere && MyPlace() is var at && at != Address) { Address = at; Say(); }
            if (_tell || _frame >= _nextLobby && _peers.Count > 0) { if (!_tell) Say(); SendLobby(); }
        }
        readonly List<int> _gone = new();

        void GuestTick()
        {
            if (Role == NetRole.Solo)
            {
                if (_frame > _deadline && (!NoWay(_link) || _frame > _joinedAt + 30)) Close(Silence(_link), false); else if (Trouble == "" && _frame > _joinedAt + 4 && !NoWay(_link)) { Trouble = Knock; Say(); } return;
            }
            if (_startAt >= 0) { _startAt = -1; Go(_playing); return; }
            if (_people.Count > 0 && _mapIn && !_reported && Standing && !Slow()) { _reported = true; ToHost(Own(NetMsg.Loaded).Byte(_round).Byte(1)); Here(_me); Say(); }
            var state = !Mine ? OnlineState.Lobby : Ready && _me.Loaded ? OnlineState.Playing : OnlineState.Loading; if (State != state) { State = state; Say(); }
        }
        const string Shut = "This Mac has no network, or macOS keeps the game off it. Allow HARDSCOPE in System Settings, Privacy & Security, Local Network.";
        /// <summary>We hear the game, but it does not answer: nearly always the firewall over there, whose question waits for somebody to press Allow.</summary>
        const string Knock = "That Mac does not answer yet. Perhaps macOS asks, there or here, about incoming connections: choose Allow.";
        const string Barred = "That Mac is there, but it lets nobody in. Over there: System Settings, Network, Firewall, Options: allow HARDSCOPE.";
        /// <summary>Nobody can see our game, or we see nobody's: said after three seconds, because macOS asks its question at the first packet, and taken back when it works.</summary>
        void Listen()
        {
            if (!Mute(_beacon)) { _muteSince = -1; if (Trouble == Shut) { Trouble = ""; Say(); } return; } if (_muteSince < 0) _muteSince = _frame;
            if (_frame - _muteSince > 3 && Trouble == "") { Trouble = Shut; Say(); }
        }
        double _muteSince = -1;
        string Silence(ILink link) => NoWay(link) ? Shut : NetPlaces.Read(_wanted, UsualPort, out var to) && Heard(to) ? Barred : $"No answer from {_wanted}. Is the game open there, are both Macs on the same Wi-Fi, and may HARDSCOPE accept incoming connections there?";
        void Go(MatchConfig c) { var mine = Checked(c); mine.playerTeam = Seat(_people, Me)?.Team ?? _me.Team; Enter(mine); }

        // ---------------------------------------------------------------- the map and who is in it
        public bool Ready { get; private set; } public event Action<byte> Arrived, Gone; bool _mapIn, _reported; double _mapAt;
        /// <summary>The driver: this scene is in now, and whatever wakes up with it has woken up.</summary>
        public void MapIn(string scene) { if (_people.Count > 0 && _startAt < 0 && scene == _playing?.scene) { _mapIn = true; _mapAt = _now(); } }
        /// <summary>The match listens. A map without a match (tests) counts after a second.</summary>
        bool Standing => _open || _frame - _mapAt > 1;
        void Here(LobbySeat s)
        {
            var p = Seat(_people, s.Id); if (p == null || p.Loaded) return; s.Loaded = p.Loaded = true; _calmUntil = Math.Max(_calmUntil, _frame + 10); Raise(Arrived, s.Id);
        }
        void Raise(Action<byte> what, byte seat) { if (what == null) return; foreach (Action<byte> one in what.GetInvocationList()) try { one(seat); } catch (Exception e) { Failed(e); } }
        void Away(byte id) { var p = Seat(_people, id); if (p == null) return; _people.Remove(p); _usedUp |= 1 << id; Raise(Gone, id); }
        double _countedAt; (long bytesIn, long bytesOut, int again) _counted;
        void Count() { _countedAt = _now(); _counted = (NetStats.BytesIn, NetStats.BytesOut, NetStats.Repeated); NetStats.Silences = 0; NetStats.Longest = 0; }
        /// <summary>One line in the log for each match: how the network was. It goes into the test report, and nobody can look at the Macs of an evening afterwards.</summary>
        void Tally()
        {
            var s = _now() - _countedAt; if (!Ready || s < 5) return; Log(FormattableString.Invariant($"match {_round} is over here after {s:0} s, {(Role == NetRole.Host ? "host" : "guest")}, {_people.Count} people at the end: {(NetStats.BytesIn - _counted.bytesIn) / 1024.0 / s:0.0} KB/s in, {(NetStats.BytesOut - _counted.bytesOut) / 1024.0 / s:0.0} out, {NetStats.Repeated - _counted.again} pieces sent again, {NetStats.Silences} silences over {NetStats.Silent} s, the longest {NetStats.Longest:0.0} s, ping {string.Join(" ", _seats.Where(p => !p.Host).Select(p => p.Ping))} ms"));
        }
        void ClearMatch() { Tally(); _people.Clear(); Ready = _mapIn = _reported = _open = _registered = false; _startAt = -1; _waiting.Clear(); _waitingBytes = 0; _usedUp = 0; if (_me != null) _me.Loaded = false; }

        // ---------------------------------------------------------------- INetBus
        /// <summary>The host's time in this frame. Goes on when nobody else is there any more.</summary>
        public double Clock => _clock.Known ? _clockNow : _frame; double _clockNow;
        readonly NetHandler[] _on = new NetHandler[256]; bool _registered, _open;
        public bool CatchingUp { get; private set; }
        readonly List<(byte from, byte[] data)> _waiting = new(); int _waitingBytes;

        public void On(NetMsg kind, NetHandler handler) { _on[(byte)kind] = handler; if (handler != null && MapComing) _registered = true; }
        /// <summary>From the launch until the new match is here the old one still runs behind the loading card: nobody wants to hear from it.</summary>
        bool CanSend => _link != null && _people.Count > 0 && (_registered || _mapIn);
        /// <summary>Between the launch and the end of the match: what registers now belongs to the new one (the old match only takes its handlers away).</summary>
        bool MapComing => _people.Count > 0 && _startAt < 0;
        public NetWriter Begin(NetMsg kind) => _w.Clear().Byte((int)kind);
        public void Send(NetWriter w, Lane lane, byte except = 0)
        {
            if (!CanSend) return;
            if (Role == NetRole.Host) { foreach (var p in _peers.Values) if (p.Seat != null && p.Seat.Loaded && p.Seat.Id != except) _link.Send(p.Link, w.Buffer, 0, w.Length, lane); }
            else if (lane == Lane.Sure || _people[0].Loaded) _link.Send(_host.Link, w.Buffer, 0, w.Length, lane);
        }
        public void SendTo(byte seat, NetWriter w, Lane lane) { if (Role != NetRole.Host || !CanSend) return; foreach (var p in _peers.Values) if (p.Seat != null && p.Seat.Id == seat && p.Seat.Loaded) { _link.Send(p.Link, w.Buffer, 0, w.Length, lane); return; } }

        /// <summary>A message of the match. Until the match on this Mac listens it waits, in order; a pose is not worth keeping.</summary>
        void Match(byte from, byte[] data, int start, int length)
        {
            if (_people.Count == 0) return; if (_open) { Hand(from, data, start, length); return; }
            if ((NetMsg)data[start] is NetMsg.MyPose or NetMsg.World or NetMsg.GunshipPose or NetMsg.UndeadPoses) return; if (_waitingBytes + length > MostWaiting) { Log("too much is waiting for the map, a message was dropped"); return; }
            var copy = new byte[length]; Buffer.BlockCopy(data, start, copy, 0, length); _waiting.Add((from, copy)); _waitingBytes += length;
        }
        void Hand(byte from, byte[] data, int start, int length)
        {
            var h = _on[data[start]]; if (h == null) return; try { h(from, _r.Set(data, start + 1, length - 1)); } catch (Exception e) { Failed(e); }
        }
        /// <summary>The first Poll after the match has registered its handlers: what has waited goes first.</summary>
        void Catch()
        {
            if (_open || !_registered || !_mapIn) return; _open = true; CatchingUp = true; var all = _waiting.ToArray(); _waiting.Clear(); _waitingBytes = 0; var round = _round;
            foreach (var (from, data) in all) { if (round != _round || !_open) break; if (Seat(_people, from) != null) Hand(from, data, 0, data.Length); } CatchingUp = false;
        }

        // ---------------------------------------------------------------- the wire
        NetWriter Own(NetMsg kind) => _own.Clear().Byte((int)kind);
        void ToHost(NetWriter w) { if (_link != null && _host != null) _link.Send(_host.Link, w.Buffer, 0, w.Length, Lane.Sure); }
        void Tell() => _tell = true;

        void OnUp(int link)
        {
            if (_host != null) { if (link == _host.Link) ToHost(Own(NetMsg.Hello).Int(Magic).Int(_shape).Text(_version).Text(Name)); return; }
            _peers[link] = new Peer { Link = link, Since = _frame };
        }
        void OnDown(int link, string why)
        {
            if (!_peers.TryGetValue(link, out var p)) return; _peers.Remove(link);
            if (p == _host)
            {
                if (Role == NetRole.Solo) Close(why == "lost" || string.IsNullOrEmpty(why) ? Silence(_link) : "The other Mac did not let us in.", false);
                else Close(why == "lost" ? "The connection to the host was lost." : "The host has closed the game.", false); return;
            }
            if (p.Seat == null) return; Log($"seat {p.Seat.Id} has gone: {(why == "lost" ? "lost" : "left")}"); _seats.Remove(p.Seat); Away(p.Seat.Id); CallOut(); Tell(); Say();
        }
        void OnGot(int link, byte[] data, int start, int length)
        {
            if (length < 1 || !_peers.TryGetValue(link, out var p)) return; var kind = (NetMsg)data[start];
            if (p == _host) { if (data[start] >= 32) { if (Role == NetRole.Guest) Match(1, data, start, length); } else FromHost(kind, _r.Set(data, start + 1, length - 1)); return; }
            if (p.Seat == null) { if (kind == NetMsg.Hello && p.DropAt == double.MaxValue) Greet(p, _r.Set(data, start + 1, length - 1)); return; }
            if (data[start] >= 32) { if (p.Begun == _round && _people.Count > 0) Match(p.Seat.Id, data, start, length); return; } // of the match before: too late
            FromGuest(p, kind, _r.Set(data, start + 1, length - 1));
        }

        /// <summary>Numbers of people who were in this match and have left: their soldier may still be known by it.</summary>
        int _usedUp;
        void Greet(Peer p, NetReader r)
        {
            if (r.Int() != Magic) { p.DropAt = _frame; return; } var shape = r.Int(); var version = r.Text(); var name = r.Text(); if (r.Bad && (version == "" || version == _version)) { p.DropAt = _frame; return; }
            if (version != _version || shape != _shape) { Refuse(p, No.Version); return; } if (_seats.Count >= Most) { Refuse(p, Most < Room ? No.NightFull : No.Full); return; }
            byte id = 0; for (byte i = 2; i <= Room && id == 0; i++) if ((_usedUp >> i & 1) == 0 && Seat(_seats, i) == null) id = i; for (byte i = 2; i <= Room && id == 0; i++) if (Seat(_seats, i) == null) id = i; /* people come and go all evening: better a used number than a door that is shut with room inside */ if (id == 0) { Refuse(p, No.Full); return; }
            var alpha = _seats.Count(s => s.Team == Team.Alpha); var running = _people.Count > 0; var seat = p.Seat = new LobbySeat { Id = id, Name = NetNames.Unique(NetNames.Clean(name), Others(null)), Team = alpha * 2 > _seats.Count ? Team.Bravo : Team.Alpha, Waiting = running }; p.Begun = 0;
            _seats.Add(seat); _seats.Sort((a, b) => a.Id - b.Id); var w = Own(NetMsg.Welcome).Byte(id); _link.Send(p.Link, w.Buffer, 0, w.Length, Lane.Sure); Log($"seat {id} is taken{(running ? ", waiting for the next match" : "")}"); CallOut(); SendLobby(); Say();
        }
        void Refuse(Peer p, No why) { p.DropAt = _frame + 1; var w = Own(NetMsg.Refused).Byte((int)why).Text(_version); _link.Send(p.Link, w.Buffer, 0, w.Length, Lane.Sure); }

        void FromGuest(Peer p, NetMsg kind, NetReader r)
        {
            var s = p.Seat;
            switch (kind)
            {
                case NetMsg.Ping: { var t = r.Double(); if (r.Bad) return; p.Asked = true; p.AskedAt = t; p.HeardAt = _now(); break; }
                case NetMsg.Rename: { var n = r.Text(); if (r.Bad) return; s.Name = NetNames.Unique(NetNames.Clean(n), Others(s)); Tell(); Say(); break; }
                case NetMsg.ChangeTeam: { var t = (Team)r.Byte(); if (!r.Bad) SetTeam(s.Id, t); break; }
                case NetMsg.Loaded: { var round = r.Byte(); var stage = r.Byte(); if (r.Bad || round != _round || _people.Count == 0) return; p.Begun = round; if (stage == 1) { Here(s); Tell(); Say(); } break; }
            }
        }

        void SendLobby()
        {
            _tell = false; _nextLobby = _frame + 1.5; if (_link == null) return; var w = Own(NetMsg.Lobby).Byte(_round).Byte((_people.Count > 0 ? 1 : 0) | (Ready ? 2 : 0)); Write(w, _config); w.Byte(_seats.Count);
            foreach (var s in _seats) w.Byte(s.Id).Byte((s.Loaded ? 1 : 0) | (s.Waiting ? 2 : 0) | (Plays(s) ? 4 : 0)).Byte((int)s.Team).UShort(s.Ping).Text(s.Name);
            foreach (var p in _peers.Values) if (p.Seat != null) _link.Send(p.Link, w.Buffer, 0, w.Length, Lane.Sure);
        }

        void FromHost(NetMsg kind, NetReader r)
        {
            switch (kind)
            {
                case NetMsg.Welcome when Role == NetRole.Solo:
                {
                    var id = r.Byte(); if (r.Bad || id < 2 || id > Room) return; Role = NetRole.Guest; State = OnlineState.Lobby; Trouble = ""; _searching = false; Hush(); _pings = 0; _nextPing = 0; _round = 0; _me = new LobbySeat { Id = id, Name = Name, Me = true }; _seats.Add(_me); Address = Local ? "127.0.0.1" : Where(); Live(true); Say(); break;
                }
                case NetMsg.Refused when Role == NetRole.Solo:
                {
                    var why = (No)r.Byte(); var theirs = Plain(r.Text()); Close(why == No.Version ? $"The other Mac has version {theirs} of the game and this one has {_version}. Both need the same." : why is No.Full or No.NightFull ? $"This game is full: {(why == No.Full ? Room : Online.NightPeople)} people are in it." : "The other Mac did not let us in.", false); break;
                }
                case NetMsg.Pong: { var asked = r.Double(); var heard = r.Double(); var answered = r.Double(); if (!r.Bad) _clock.Add(asked, heard, answered, _now()); break; }
                case NetMsg.Lobby when Role == NetRole.Guest: ReadLobby(r); break;
                case NetMsg.Launch when Role == NetRole.Guest:
                {
                    var round = r.Byte(); var c = ReadConfig(r); if (c == null) { Close("The host has started a map that this Mac does not have.", false); return; }
                    ClearMatch(); _round = round; _playing = _config = c; Trouble = ""; foreach (var s in _seats) { s.Loaded = s.Waiting = false; _people.Add(Copy(s)); }
                    _launchedAt = _frame; _calmUntil = _frame + 20; _startAt = 0; State = OnlineState.Loading; ToHost(Own(NetMsg.Loaded).Byte(round).Byte(0)); Log($"launch {round}: {c.mode} on {c.scene}, {_people.Count} people"); Say(); break;
                }
                case NetMsg.ToLobby when Role == NetRole.Guest:
                {
                    var was = Mine; ClearMatch(); State = OnlineState.Lobby; _calmUntil = _frame + 20; Trouble = ""; foreach (var s in _seats) s.Loaded = s.Waiting = false; if (was) ToMenu(); Say(); break;
                }
            }
        }
        /// <summary>A version from another Mac, for a label.</summary>
        static string Plain(string s) { var t = new string(s.Where(c => c is >= ' ' and < '\x7f' and not ('<' or '>' or '\\')).Take(40).ToArray()); return t == "" ? "unknown" : t; }

        const string InTheNext = "A match is running. You are in the next one.";
        void ReadLobby(NetReader r)
        {
            var round = r.Byte(); var flags = r.Byte(); var c = ReadConfig(r); int n = r.Byte(); if (r.Bad || c == null || n < 1 || n > Room) return; var now = new List<(byte id, byte flags, Team team, int ping, string name)>();
            for (var i = 0; i < n; i++) { var s = (r.Byte(), r.Byte(), (Team)r.Byte(), (int)r.UShort(), NetNames.Clean(r.Text())); if (r.Bad || s.Item1 is < 1 or > Room || s.Item3 is not (Team.Alpha or Team.Bravo)) return; now.Add(s); }
            if (now.All(s => s.id != Me)) return; _config = c; _seats.RemoveAll(s => now.All(x => x.id != s.Id)); var running = (flags & 1) != 0; var arrived = new List<LobbySeat>();
            foreach (var x in now)
            {
                var s = Seat(_seats, x.id); if (s == null) _seats.Add(s = new LobbySeat { Id = x.id, Host = x.id == 1 }); s.Name = x.name; s.Team = x.team; s.Ping = x.ping; s.Waiting = (x.flags & 2) != 0;
                if (s == _me) continue; var loaded = (x.flags & 1) != 0; if (loaded && _people.Count > 0 && round == _round) arrived.Add(s); else if (!loaded || _people.Count == 0) s.Loaded = loaded;
            }
            _seats.Sort((a, b) => a.Id - b.Id); foreach (var s in arrived) Here(s);
            if (_people.Count > 0 && round == _round && running) { var ready = (flags & 2) != 0; if (ready && !Ready) Count(); Ready = ready; for (var i = _people.Count - 1; i >= 0 && i < _people.Count; i--) if (now.All(x => x.id != _people[i].Id || (x.flags & 4) == 0)) Away(_people[i].Id); }
            if (running && _me.Waiting) Trouble = InTheNext; else if (Trouble == InTheNext) Trouble = ""; Say();
        }

        // ---------------------------------------------------------------- calling out, and hearing others
        void CallOut()
        {
            if (Role != NetRole.Host || _beacon == null) return; var w = Own(NetMsg.Hello).Int(Magic).Long((long)_id).Int(_shape).Text(_version).UShort(_link.Port).Text(_me.Name).Text(_config.scene).Byte((int)_config.mode).Byte(_seats.Count).Byte(Most).Bool(_people.Count > 0);
            var card = new byte[w.Length]; Array.Copy(w.Buffer, card, card.Length); _beacon.Announce(card);
        }
        readonly NetReader _card = new();
        void OnCard(IPAddress from, byte[] card)
        {
            if (!_searching || card == null) return; var r = _card.Set(card, 0, card.Length); if (r.Byte() != (byte)NetMsg.Hello || r.Int() != Magic) return; var id = (ulong)r.Long(); var shape = r.Int(); var version = r.Text(); int port = r.UShort(); var g = new FoundGame { Name = NetNames.Clean(r.Text()), Scene = r.Text(), Mode = (GameMode)r.Byte(), People = r.Byte(), Room = r.Byte(), Running = r.Bool() };
            if (r.Bad || port == 0) return; g.SameVersion = version == _version && shape == _shape; g.Version = Plain(version); g.Address = port == UsualPort ? from.ToString() : from + ":" + port; if (g.Mode > GameMode.Zombies) g.Mode = GameMode.TeamDeathmatch; if (!KnowsMap(g.Scene)) g.Scene = "";
            // One game, though a Mac on Wi-Fi and cable is heard under two addresses. It keeps the first one as long as that one is heard.
            var i = _heard.FindIndex(x => x.id == id); if (i < 0) { if (_games.Count >= 50) return; _games.Add(g); _heard.Add((id, _frame, _frame)); Say(); return; }
            var o = _games[i]; var there = _heard[i].there; if (g.Address == o.Address || _frame - there > Stale) there = _frame; else g.Address = o.Address; _heard[i] = (id, _frame, there); if (o.Address == g.Address && o.Name == g.Name && o.Scene == g.Scene && o.Mode == g.Mode && o.People == g.People && o.Running == g.Running && o.Version == g.Version) return; _games[i] = g; Say();
        }
        void Forget() { for (var i = _games.Count - 1; i >= 0; i--) if (_frame - _heard[i].at > Stale) { _games.RemoveAt(i); _heard.RemoveAt(i); Say(); } }
    }
}
