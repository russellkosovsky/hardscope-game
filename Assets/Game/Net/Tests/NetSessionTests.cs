using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using NUnit.Framework;

namespace Hardscope
{
    /// <summary>Several sessions in one process, joined by a link in memory: lobby, launch, clock, leaving.</summary>
    public class NetSessionTests
    {
        /// <summary>A network without a socket. A message takes Lag there and as long back.</summary>
        sealed class Air
        {
            public double Now, Lag = 0.004; public readonly List<MemoryLink> Links = new(); public readonly List<MemoryBeacon> Beacons = new(); public readonly HashSet<int> Taken = new(); int _port = 50000;
            public int Free() => ++_port;
        }
        sealed class MemoryLink : ILink
        {
            readonly Air _air; readonly List<(double at, Action what)> _in = new(); readonly Dictionary<int, (MemoryLink link, int id)> _to = new(); readonly HashSet<int> _up = new(); int _next; public bool Dead;
            public MemoryLink(Air air) => _air = air;
            public int Port { get; private set; } public bool Listening { get; set; } public float Patience { get; set; }
            public event Action<int> Up; public event Action<int, string> Down; public event Action<int, byte[], int, int> Got;
            public bool Open(int port, bool local) { Assert.IsTrue(local, "a test must stay on this Mac"); if (port == 0) port = _air.Free(); if (_air.Taken.Contains(port) || _air.Links.Any(l => l.Port == port)) return false; Port = port; _air.Links.Add(this); return true; }
            void Later(Action what) => _in.Add((_air.Now + _air.Lag, what)); /// <summary>A firewall: calls out, but hears nobody.</summary>
            public bool Barred; readonly List<(int port, int me)> _asking = new();
            public int Connect(IPEndPoint to) { var me = ++_next; if (!Ask(to.Port, me)) _asking.Add((to.Port, me)); return me; }
            bool Ask(int port, int me)
            {
                var there = _air.Links.FirstOrDefault(l => l.Port == port && l.Listening && !l.Barred); if (there == null) return false; var id = ++there._next;
                there.Later(() => { there._to[id] = (this, me); there._up.Add(id); Later(() => { _to[me] = (there, id); _up.Add(me); Up?.Invoke(me); }); there.Up?.Invoke(id); }); return true;
            }
            public void Send(int peer, byte[] data, int start, int length, Lane lane) { if (!_to.TryGetValue(peer, out var t)) return; if (lane == Lane.Loose) Assert.LessOrEqual(length, 1150); var copy = data.Skip(start).Take(length).ToArray(); t.link.Later(() => { if (t.link._up.Contains(t.id)) t.link.Got?.Invoke(t.id, copy, 0, copy.Length); }); }
            public void Poll() { Assert.IsFalse(Dead, "polled after Dispose"); _asking.RemoveAll(a => Ask(a.port, a.me)); while (_in.Count > 0 && _in[0].at <= _air.Now) { var x = _in[0]; _in.RemoveAt(0); x.what(); } }
            public void Flush() { }
            public void Drop(int peer, string why) { _up.Remove(peer); if (_to.Remove(peer, out var t)) t.link.Later(() => t.link.Lose(t.id, why)); }
            public void Lose(int id, string why) { if (_up.Remove(id)) { _to.Remove(id); Down?.Invoke(id, why); } }
            public void LoseAll() { foreach (var id in _up.ToArray()) Lose(id, "lost"); }
            public float Rtt(int peer) => (float)_air.Lag * 2; public void Dispose() { Dead = true; _air.Links.Remove(this); }
        }
        sealed class MemoryBeacon : IBeacon
        {
            readonly Air _air; public byte[] Card; bool _on; double _next; public MemoryBeacon(Air a) { _air = a; a.Beacons.Add(this); }
            public void Announce(byte[] card) => Card = card; public bool Listen(bool on) { _on = on; return true; } public event Action<IPAddress, byte[]> Heard; public bool CableOnly;
            public void Poll() { if (!_on || _air.Now < _next) return; _next = _air.Now + 1; foreach (var b in _air.Beacons.ToArray()) if (b != this && b.Card != null) { if (!b.CableOnly) Heard?.Invoke(IPAddress.Loopback, b.Card); Heard?.Invoke(IPAddress.Parse("10.0.0.9"), b.Card); } }
            public void Dispose() => _air.Beacons.Remove(this);
        }
        /// <summary>One Mac: its session, its own clock, and what happened to it.</summary>
        sealed class Mac
        {
            public NetSession S; public MemoryLink Link; public MatchConfig In; public int Entered, Menus, Changes; public bool Alive; public string Saved = ""; public readonly List<Exception> Errors = new(); public readonly List<string> Heard = new(); public bool Asleep; public IOnline O => S;
            /// <summary>What the match of this Mac does when the map comes in.</summary>
            public Action OnMap; public void Map(bool listens = true) { if (listens) OnMap?.Invoke(); S.MapIn(In.scene); }
        }
        Air _air; readonly List<Mac> _macs = new();
        [SetUp] public void SetUp() { _air = new Air(); _macs.Clear(); }
        [TearDown] public void TearDown() { foreach (var m in _macs) { m.S.Search(false); m.S.Leave(); CollectionAssert.IsEmpty(m.Errors); } Assert.AreEqual(0, _air.Links.Count, "every link is put away"); Assert.AreEqual(0, _air.Beacons.Count, "every beacon is put away"); }

        Mac New(string name = "", string version = "0.1 (abc)", double ahead = 0, int shape = 1)
        {
            var m = new Mac { Saved = name }; m.S = new NetSession(() => m.Link = new MemoryLink(_air), () => new MemoryBeacon(_air), () => _air.Now + ahead, version, shape) { Local = true, KnowsMap = s => s.StartsWith("MP_"), Enter = c => { m.In = c; m.Entered++; }, ToMenu = () => m.Menus++, Live = on => m.Alive = on, SavedName = () => m.Saved, SaveName = n => m.Saved = n, Failed = e => m.Errors.Add(e) };
            m.O.Changed += () => m.Changes++; m.OnMap = () => { m.S.On(NetMsg.Claim, (from, r) => m.Heard.Add($"{from}:{r.Int()}{(m.S.CatchingUp ? "*" : "")}")); m.S.On(NetMsg.MyPose, (from, r) => m.Heard.Add("pose")); }; _macs.Add(m); return m;
        }
        void Run(double seconds, double step = 0.01) { for (var end = _air.Now + seconds; _air.Now < end;) { _air.Now += step; foreach (var m in _macs) if (!m.Asleep) { m.S.Poll(); m.S.Flush(); } } }
        static void Claim(Mac m, int n, Lane lane = Lane.Sure) => m.S.Send(m.S.Begin(NetMsg.Claim).Int(n), lane);
        Mac[] Lobby(int people) { var all = new Mac[people]; all[0] = New("Host"); Assert.IsTrue(all[0].S.Host(new MatchConfig { scene = "MP_Outpost", friendlyBots = 6, enemyBots = 6 })); for (var i = 1; i < people; i++) { all[i] = New("Guest"); all[i].S.Join("127.0.0.1"); Run(0.1); } Run(0.1); return all; }
        Mac[] Playing(int people) { var all = Lobby(people); all[0].S.Launch(); Run(0.1); foreach (var m in all) m.Map(); Run(0.1); foreach (var m in all) Assert.AreEqual(OnlineState.Playing, m.S.State); return all; }
        static string Table(Mac m) => string.Join(" ", m.S.Seats.Select(s => $"{s.Id}{s.Name}/{s.Team}"));

        [Test] public void NothingIsOpenBeforeSomebodyAsks() { var m = New(); Run(0.1); Assert.AreEqual((OnlineState.Off, NetRole.Solo, 0, 0, false), (m.S.State, m.S.Role, _air.Links.Count, _air.Beacons.Count, m.Alive)); Assert.IsNull(m.O.Me); m.S.Send(m.S.Begin(NetMsg.Claim), Lane.Sure); m.S.Leave(); }

        [Test] public void EverybodySeesTheSameLobby()
        {
            var all = Lobby(4); foreach (var m in all) { Assert.AreEqual(Table(all[0]), Table(m)); Assert.AreEqual(OnlineState.Lobby, m.S.State); Assert.AreEqual("MP_Outpost", m.S.Config.scene); Assert.IsTrue(m.Alive); Assert.IsTrue(m.S.Seats[0].Host); }
            Assert.AreEqual("1Host/Alpha 2Guest/Bravo 3Guest 2/Alpha 4Guest 3/Bravo", Table(all[0])); CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, all.Select(m => (int)m.S.Me)); foreach (var m in all) Assert.AreEqual(1, m.S.Seats.Count(s => s.Me));
        }
        [Test] public void AGameIsFoundAndForgotten()
        {
            var g = New(); g.S.Search(true); Assert.AreEqual(OnlineState.Searching, g.S.State); Run(0.1); Assert.AreEqual(0, g.S.Games.Count); var h = New("Anna"); h.S.Host(new MatchConfig { mode = GameMode.SnipersOnly, scene = "MP_Highline" }); Run(1.2); var f = g.S.Games.Single();
            Assert.AreEqual(("Anna", "127.0.0.1", "MP_Highline", GameMode.SnipersOnly, 1, false, true), (f.Name, f.Address, f.Scene, f.Mode, f.People, f.Running, f.SameVersion)); h.S.Leave(); Run(5.5); Assert.AreEqual(0, g.S.Games.Count); g.S.Search(false); Assert.AreEqual(OnlineState.Off, g.S.State);
        }
        [Test] public void FoundJoinedAndTheSearchIsOver() { var h = New(); h.S.Host(new MatchConfig()); var g = New(); g.S.Search(true); Run(0.1); g.S.Join(g.S.Games[0].Address); Assert.AreEqual(OnlineState.Connecting, g.S.State); Run(0.1); Assert.AreEqual((OnlineState.Lobby, 0), (g.S.State, g.S.Games.Count)); Assert.AreEqual(1, _air.Beacons.Count); }
        [Test] public void ATakenPortIsNoTrouble() { _air.Taken.Add(NetSession.UsualPort); var h = New(); Assert.IsTrue(h.S.Host(new MatchConfig())); Assert.AreEqual("127.0.0.1:" + (NetSession.UsualPort + 2), h.S.Address); var g = New(); g.S.Join(h.S.Address); Run(0.1); Assert.AreEqual(2, h.S.Seats.Count); }
        [Test] public void NoPortAtAll() { for (var i = 0; i < 12; i++) _air.Taken.Add(NetSession.UsualPort + i); var h = New(); Assert.IsFalse(h.S.Host(new MatchConfig())); Assert.AreEqual((OnlineState.Off, NetRole.Solo, false), (h.S.State, h.S.Role, h.Alive)); Assert.IsNotEmpty(h.S.Trouble); }

        [Test] public void AnotherVersionIsRefusedByName()
        {
            var h = New(version: "0.2 (new)"); h.S.Host(new MatchConfig()); var g = New(version: "0.1 (old)"); g.S.Join("127.0.0.1"); Run(0.1); StringAssert.Contains("0.2 (new)", g.S.Trouble); StringAssert.Contains("0.1 (old)", g.S.Trouble); Assert.AreEqual((OnlineState.Off, NetRole.Solo, false), (g.S.State, g.S.Role, g.Alive)); Run(2); Assert.AreEqual(1, h.S.Seats.Count);
            var other = New(version: "0.2 (new)", shape: 2); other.S.Join("127.0.0.1"); Run(0.1); Assert.IsNotEmpty(other.S.Trouble); g.S.Search(true); Assert.AreEqual("", g.S.Trouble); Run(1); Assert.IsFalse(g.S.Games.Single().SameVersion);
        }
        [Test] public void TwelveAreEnough() { var all = Lobby(12); Assert.AreEqual((6, 6), (all[0].S.Seats.Count(s => s.Team == Team.Alpha), all[0].S.Seats.Count(s => s.Team == Team.Bravo))); var late = New(); late.S.Join("127.0.0.1"); Run(0.1); StringAssert.Contains("full", late.S.Trouble); all[5].S.Leave(); Run(0.1); late.S.Join("127.0.0.1"); Run(0.1); Assert.AreEqual(6, late.S.Me); }
        [Test] public void FourAreEnoughForZombies()
        {
            var h = New("Host"); h.S.KnowsMap = _ => true; h.S.Host(new MatchConfig { scene = "ZM_Blackridge" }); Assert.AreEqual(GameMode.Zombies, h.S.Config.mode); var found = New(); found.S.KnowsMap = _ => true; found.S.Search(true); Run(1); Assert.AreEqual((4, GameMode.Zombies), (found.S.Games.Single().Room, found.S.Games.Single().Mode));
            Mac Friend() { var g = New(); g.S.KnowsMap = _ => true; g.S.Join("127.0.0.1"); Run(0.1); return g; } var all = new[] { Friend(), Friend(), Friend() }; Assert.AreEqual(4, h.S.Seats.Count); var late = Friend(); StringAssert.Contains("full: 4 people", late.S.Trouble);
            h.S.SetConfig(new MatchConfig { scene = "MP_Outpost" }); Run(0.1); late.S.Join("127.0.0.1"); Run(0.1); Assert.AreEqual(5, h.S.Seats.Count); h.S.SetConfig(new MatchConfig { scene = "ZM_Blackridge" }); h.S.Launch(); Run(0.1); Assert.AreEqual(OnlineState.Lobby, h.S.State, "five do not begin"); all[0].S.Leave(); Run(0.1); h.S.Launch(); Run(0.1); Assert.AreEqual((OnlineState.Loading, GameMode.Zombies), (h.S.State, late.In.mode));
        }
        [Test] public void NobodyAnswers() { var g = New(); g.S.Join("127.0.0.1"); Run(4.8); Assert.AreEqual(OnlineState.Connecting, g.S.State); Run(0.5); Assert.AreEqual(OnlineState.Off, g.S.State); StringAssert.Contains("127.0.0.1", g.S.Trouble); g.S.Leave(); g.S.Search(false); Assert.IsNotEmpty(g.S.Trouble, "it stays until something new begins"); }
        [Test] public void MacOsIsStillAsking() { var g = New(); g.S.NoWay = _ => true; g.S.Join("127.0.0.1"); Run(20, 0.1); Assert.AreEqual(OnlineState.Connecting, g.S.State); Run(12, 0.1); StringAssert.Contains("System Settings", g.S.Trouble); }
        [Test] public void TheFirewallOverThereAsks()
        {
            var h = New("Anna"); h.S.Host(new MatchConfig()); h.Link.Barred = true; var g = New(); g.S.Search(true); Run(1.2); g.S.Join(g.S.Games[0].Address); Run(3); Assert.AreEqual("", g.S.Trouble); Run(9); Assert.AreEqual(OnlineState.Connecting, g.S.State, "a game that calls out gets time to press Allow"); StringAssert.Contains("choose Allow", g.S.Trouble);
            h.Link.Barred = false; Run(0.2); Assert.AreEqual((OnlineState.Lobby, ""), (g.S.State, g.S.Trouble)); g.S.Leave(); Run(0.1); h.Link.Barred = true; g.S.Search(true); Run(1.2); g.S.Join(g.S.Games[0].Address); Run(26); Assert.AreEqual(OnlineState.Searching, g.S.State); StringAssert.Contains("Firewall", g.S.Trouble);
            g.S.Join(g.S.Games[0].Address); Run(6); g.S.Leave(); Assert.AreEqual("", g.S.Trouble, "given up: no word about it");
        }
        [Test] public void TheHostsAddressFollowsItsNetwork()
        {
            var h = New(); var at = ""; h.S.Where = () => at; h.S.Host(new MatchConfig()); h.S.Local = false; var n = h.Changes; Run(3.5); Assert.AreEqual("", h.S.Address); at = "192.168.1.20"; Run(3.5); Assert.AreEqual("192.168.1.20", h.S.Address); at = "10.0.0.7"; Run(3.5); Assert.AreEqual("10.0.0.7", h.S.Address); Assert.Greater(h.Changes, n); h.S.Local = true;
        }
        [Test] public void AGameThatMovesToTheCable()
        {
            var h = New("Anna"); h.S.Host(new MatchConfig()); var g = New(); g.S.Search(true); Run(6); Assert.AreEqual("127.0.0.1", g.S.Games.Single().Address); _air.Beacons.Single(b => b.Card != null).CableOnly = true; Run(3); Assert.AreEqual("127.0.0.1", g.S.Games.Single().Address); Run(3); Assert.AreEqual("10.0.0.9", g.S.Games.Single().Address, "nothing is heard any more from where it was");
        }
        /// <summary>The Wi-Fi is gone for ten seconds: all seven guests are out at once and come back while the match still runs.</summary>
        [Test] public void EverybodyFallsOutAndComesBack()
        {
            var all = Playing(8); for (var i = 1; i < 8; i++) { all[i].S.Leave(); Run(0.05); all[i].S.Join("127.0.0.1"); Run(0.1); Assert.AreEqual(OnlineState.Lobby, all[i].S.State, $"guest {i}: {all[i].S.Trouble}"); Assert.IsTrue(all[i].O.Me.Waiting); }
            Assert.AreEqual((8, 1), (all[0].S.Seats.Count, all[0].S.People.Count)); Assert.AreEqual(8, all[0].S.Seats.Select(s => s.Id).Distinct().Count()); foreach (var m in all) Assert.AreEqual(Table(all[0]), Table(m));
            all[0].S.Launch(); Run(0.1); foreach (var m in all) { Assert.AreEqual(8, m.S.People.Count); m.Map(); } Run(0.1); foreach (var m in all) Assert.AreEqual(OnlineState.Playing, m.S.State);
        }
        [Test] public void NobodySeesOurGame() { var h = New(); var shut = true; h.S.Mute = _ => shut; h.S.Host(new MatchConfig()); Run(2); Assert.AreEqual("", h.S.Trouble); Run(2); StringAssert.Contains("System Settings", h.S.Trouble); Assert.AreEqual(OnlineState.Lobby, h.S.State); shut = false; Run(0.1); Assert.AreEqual("", h.S.Trouble); }
        [TestCase("")] [TestCase("anna")] [TestCase("192.168.1")] [TestCase("192.168.1.256")] [TestCase("192.168.1.2:0")] [TestCase("192.168.1.2:99999")] [TestCase("::1")] [TestCase("0.0.0.0")] public void NoAddress(string typed) { var g = New(); g.S.Join(typed); Assert.AreEqual(OnlineState.Off, g.S.State); StringAssert.Contains("192.168.1.20", g.S.Trouble); }
        [Test] public void AddressesAsPeopleTypeThem() { Assert.IsTrue(NetPlaces.Read(" 192.168.1.20 ", 7, out var a)); Assert.AreEqual("192.168.1.20:7", a.ToString()); Assert.IsTrue(NetPlaces.Read("10.0.0.3:80", 7, out a)); Assert.AreEqual("10.0.0.3:80", a.ToString()); }

        [Test] public void NamesAndTeamsReachEverybody()
        {
            var all = Lobby(3); all[1].S.SetName("  <b>An\tna</b>\n "); Run(0.1); Assert.AreEqual("An na", all[2].S.Seats[1].Name); Assert.AreEqual("An na", all[1].Saved); all[2].S.SetName("an NA"); Run(0.1); Assert.AreEqual("an NA 2", all[0].S.Seats[2].Name); all[1].S.SetTeam(2, Team.Alpha); all[1].S.SetTeam(3, Team.Bravo); Run(0.1);
            Assert.AreEqual((Team.Alpha, Team.Alpha), (all[2].S.Seats[1].Team, all[2].S.Seats[2].Team), "a guest moves only itself"); all[0].S.SetTeam(3, Team.Bravo); all[0].S.SetTeam(2, Team.Undead); Run(0.1); Assert.AreEqual((Team.Alpha, Team.Bravo), (all[1].S.Seats[1].Team, all[1].S.Seats[2].Team));
        }
        [Test] public void OnlyTheHostChangesTheMatch() { var all = Lobby(2); all[1].S.SetConfig(new MatchConfig { scene = "MP_Drydock" }); all[1].S.Launch(); all[1].S.ToLobby(); Run(0.1); Assert.AreEqual("MP_Outpost", all[0].S.Config.scene); Assert.AreEqual(0, all[0].Entered); all[0].S.SetConfig(new MatchConfig { scene = "MP_Drydock", mode = GameMode.Zombies, timeLimit = float.NaN, enemyBots = 900 }); Run(0.1); var c = all[1].S.Config; Assert.AreEqual(("MP_Drydock", GameMode.TeamDeathmatch, 600f, 12), (c.scene, c.mode, c.timeLimit, c.enemyBots)); }

        [Test] public void AMatchBeginsWhenEverybodyIsThere()
        {
            var all = Lobby(3); var arrived = new List<string>(); foreach (var m in all) { var k = m; m.S.Arrived += id => arrived.Add(k.S.Me + ":" + id); } all[0].S.Launch(); Assert.AreEqual(OnlineState.Loading, all[0].S.State); Run(0.1);
            foreach (var m in all) { Assert.AreEqual((1, "MP_Outpost", OnlineState.Loading, 3), (m.Entered, m.In.scene, m.S.State, m.S.People.Count)); Assert.AreEqual(m.O.Me.Team, m.In.playerTeam); }
            all[1].Map(); Run(0.1); all[0].Map(); Run(0.1); Assert.IsFalse(all[0].S.Ready); Assert.IsTrue(all[0].S.Seats[1].Loaded); Assert.IsFalse(all[0].S.Seats[2].Loaded); all[2].Map(); Run(0.1); foreach (var m in all) { Assert.IsTrue(m.S.Ready); Assert.AreEqual(OnlineState.Playing, m.S.State); Assert.IsTrue(m.S.Seats.All(s => s.Loaded)); }
            Assert.AreEqual("1:1 1:2 1:3 2:1 2:2 2:3 3:1 3:2 3:3", string.Join(" ", arrived.OrderBy(x => x, StringComparer.Ordinal)), "once each, on every Mac");
        }
        [Test] public void ASlowMacHoldsNobodyUpForLong() { var all = Lobby(3); all[0].S.Launch(); Run(0.1); all[0].Map(); all[1].Map(); Run(59, 0.1); Assert.IsFalse(all[0].S.Ready); Run(1.5, 0.1); Assert.AreEqual((OnlineState.Playing, OnlineState.Playing, OnlineState.Loading), (all[0].S.State, all[1].S.State, all[2].S.State)); all[2].Map(); Run(0.1); Assert.AreEqual(OnlineState.Playing, all[2].S.State); Assert.IsTrue(all[0].S.Seats[2].Loaded); }

        [Test] public void WhatComesTooEarlyWaitsInOrder()
        {
            var all = Lobby(2); all[0].S.Launch(); Run(0.1); all[1].Map(); Run(0.05); Claim(all[1], 1); Claim(all[1], 2); all[1].S.Send(all[1].S.Begin(NetMsg.MyPose), Lane.Loose); Run(0.1); CollectionAssert.IsEmpty(all[0].Heard); Claim(all[1], 3); Run(0.1);
            all[0].Map(); Run(0.1); Claim(all[1], 4); Run(0.1); Assert.AreEqual("2:1* 2:2* 2:3* 2:4", string.Join(" ", all[0].Heard));
        }
        [Test] public void NothingOfTheOldMatchReachesTheNewOne()
        {
            var all = Playing(2); Claim(all[1], 1); Run(0.1); Claim(all[1], 2); all[0].S.Launch(); Claim(all[0], 9); Run(0.05); Claim(all[1], 3); Claim(all[0], 9); Run(0.1); all[0].Map(); Run(0.1); Claim(all[0], 8); all[1].Map(); Run(0.1); Claim(all[1], 4); Claim(all[0], 5); Run(0.1);
            Assert.AreEqual("2:1 2:4", string.Join(" ", all[0].Heard)); Assert.AreEqual("1:5", string.Join(" ", all[1].Heard), "a guest hears nothing before its map is in"); Assert.AreEqual((2, 2), (all[0].Entered, all[1].Entered)); Assert.AreEqual((0, 0), (all[0].Menus, all[1].Menus)); Assert.AreEqual(2, all[1].S.Me);
        }
        [Test] public void NextMapThenBackToTheLobby() { var all = Playing(3); all[0].S.SetConfig(new MatchConfig { scene = "MP_Highline" }); all[0].S.Launch(); Run(0.1); foreach (var m in all) { Assert.AreEqual("MP_Highline", m.In.scene); m.Map(); } Run(0.1); all[0].S.ToLobby(); Run(0.1); foreach (var m in all) { Assert.AreEqual((OnlineState.Lobby, 1, 3, 0, false), (m.S.State, m.Menus, m.S.Seats.Count, m.S.People.Count, m.S.Ready)); Assert.IsFalse(m.S.Seats.Any(s => s.Loaded)); } }

        [Test] public void WhoComesDuringAMatchWaits()
        {
            var all = Playing(2); var late = New("Late"); late.S.Join("127.0.0.1"); Run(0.1); Assert.AreEqual((OnlineState.Lobby, 0, 0), (late.S.State, late.Entered, late.S.People.Count)); Assert.IsTrue(late.O.Me.Waiting); StringAssert.Contains("next", late.S.Trouble); Claim(all[0], 7); Run(0.1); CollectionAssert.IsEmpty(late.Heard); Assert.AreEqual(2, all[0].S.People.Count); Assert.AreEqual(OnlineState.Playing, all[1].S.State);
            all[0].S.Launch(); Run(0.1); Assert.AreEqual((1, 3, "", false), (late.Entered, late.S.People.Count, late.S.Trouble, late.O.Me.Waiting));
        }
        [Test] public void ANumberIsNotUsedTwiceInAMatch() { var all = Playing(3); var gone = new List<byte>(); foreach (var m in all) m.S.Gone += gone.Add; all[1].S.Leave(); Assert.AreEqual((1, false, "", OnlineState.Off), (all[1].Menus, all[1].Alive, all[1].S.Trouble, all[1].S.State)); Run(0.1); CollectionAssert.AreEqual(new byte[] { 2, 2 }, gone); Assert.AreEqual((2, 2), (all[2].S.Seats.Count, all[2].S.People.Count)); all[1].S.Join("127.0.0.1"); Run(0.1); Assert.AreEqual(4, all[1].S.Me); }
        [Test] public void AGuestThatVanishes() { var all = Playing(3); all[1].Asleep = true; all[0].Link.Lose(1, "lost"); Run(0.1); Assert.AreEqual(2, all[2].S.People.Count); Assert.AreEqual(OnlineState.Playing, all[2].S.State); all[1].Asleep = false; all[1].Link.LoseAll(); Run(0.1); StringAssert.Contains("lost", all[1].S.Trouble); Assert.AreEqual(1, all[1].Menus); }
        [Test] public void AVanishedMacHoldsNobodyUp() { var all = Lobby(3); all[0].S.Launch(); Run(0.1); all[0].Map(); all[1].Map(); Run(0.1); all[2].S.Leave(); Run(0.1); Assert.IsTrue(all[0].S.Ready); }
        [Test] public void TheHostLeaves() { var all = Playing(3); all[0].S.Leave(); Assert.AreEqual((1, false, ""), (all[0].Menus, all[0].Alive, all[0].S.Trouble)); Run(0.1); foreach (var m in all.Skip(1)) { Assert.AreEqual((OnlineState.Off, NetRole.Solo, 0, 1, false), (m.S.State, m.S.Role, m.S.Seats.Count, m.Menus, m.Alive)); StringAssert.Contains("host", m.S.Trouble); } }
        [Test] public void LeavingFromInsideAHandler() { var all = Playing(2); all[1].S.On(NetMsg.Claim, (f, r) => all[1].S.Leave()); Claim(all[0], 1); Claim(all[0], 2); Run(0.1); Assert.AreEqual(OnlineState.Off, all[1].S.State); Assert.AreEqual(1, all[0].S.Seats.Count); }
        [Test] public void PatienceWhileMapsLoad() { var all = Lobby(2); Assert.AreEqual(12, all[0].Link.Patience); all[0].S.Launch(); Run(0.1); Assert.AreEqual((30f, 30f), (all[0].Link.Patience, all[1].Link.Patience)); foreach (var m in all) m.Map(); Run(25, 0.1); Assert.AreEqual((8f, 8f), (all[0].Link.Patience, all[1].Link.Patience)); }

        [TestCase(1000, 0.004, 0.007)] [TestCase(-300, 0.03, 0.016)] public void OneClock(double ahead, double lag, double frame)
        {
            _air.Lag = lag; var h = New(ahead: ahead); h.S.Host(new MatchConfig()); var g = New(); g.S.Join("127.0.0.1"); Run(3, frame); Assert.AreEqual(h.S.Clock, g.S.Clock, 0.008); h.S.Launch(); Run(0.3, frame); var last = g.S.Clock; for (var i = 0; i < 500; i++) { Run(0.01, frame); Assert.GreaterOrEqual(g.S.Clock, last); last = g.S.Clock; } Assert.AreEqual(h.S.Clock, g.S.Clock, 0.008); h.S.Leave(); Run(0.1); last = g.S.Clock; Run(1); Assert.Greater(g.S.Clock, last, "it goes on");
        }
        /// <summary>The clock of a Mac stands still while it sleeps. ahead: seconds that the host's clock has gained on ours (we slept), or lost (the host did).</summary>
        [TestCase(6)] [TestCase(-6)] [TestCase(0.3)] public void AMacHasSlept(double ahead)
        {
            var c = new NetClock(); var t = 100.0; var off = 50.0; var way = 0.002; var rnd = new Random(3); void Run(double seconds) { for (var end = t + seconds; t < end; t += 0.2) { double there = way + rnd.NextDouble() * 0.01, back = way + rnd.NextDouble() * 0.01; c.Add(t, t + there + off, t + there + off + 0.008, t + there + 0.008 + back); c.Read(t + 0.1, true); } }
            Run(60); Assert.AreEqual(off, c.Target, 0.006); off += ahead; way = 0.004; /* the network is still a little slow, so no answer is the best of all */ Run(2); Assert.AreEqual(off, c.Target, 0.012, "known within two seconds"); Run(Math.Abs(ahead) > 0.5 ? 0.2 : 20); Assert.AreEqual(t + 0.1 + off, c.Read(t + 0.1, true), 0.02, "and shown");
        }
        /// <summary>Twenty minutes with two clocks of which one runs 100 millionths fast, over bad Wi-Fi.</summary>
        [Test] public void ClocksThatRunApart()
        {
            var c = new NetClock(); var rnd = new Random(4); var worst = 0.0; for (var t = 0.0; t < 1200; t += 0.2) { var off = 7 + t * 1e-4; double there = 0.002 + Math.Pow(rnd.NextDouble(), 6) * 0.2, back = 0.002 + Math.Pow(rnd.NextDouble(), 6) * 0.2; c.Add(t, t + there + off, t + there + off + 0.004, t + there + back + 0.004); if (t > 5) worst = Math.Max(worst, Math.Abs(c.Read(t, true) - t - off)); } Assert.Less(worst, 0.012);
        }
        [Test] public void TheClockIsBentNotTurnedBack() { var c = new NetClock(); c.Add(0, 10, 10, 0.01); Assert.AreEqual(9.995, c.Target, 1e-9); c.Read(1, false); for (var i = 0; i < 128; i++) c.Add(50, 59.8, 59.8, 50.002); var last = c.Read(50, true); for (var t = 50.01; t < 80; t += 0.01) { var v = c.Read(t, true); Assert.GreaterOrEqual(v, last); Assert.LessOrEqual(v - last, 0.0103); last = v; } Assert.AreEqual(80 + 9.799, c.Read(80, true), 1e-3); }
        [Test] public void RubbishIsDropped()
        {
            var all = Playing(2); var rnd = new Random(5); for (var i = 0; i < 4000; i++) { var b = new byte[rnd.Next(1, 60)]; rnd.NextBytes(b); if (i % 2 == 0) b[0] = (byte)rnd.Next(1, 13); if (b[0] is (byte)NetMsg.Launch or (byte)NetMsg.ToLobby or (byte)NetMsg.Refused) continue; all[0].Link.Send(1, b, 0, b.Length, Lane.Sure); all[1].Link.Send(1, b, 0, b.Length, Lane.Sure); }
            all[0].Link.Send(1, Array.Empty<byte>(), 0, 0, Lane.Sure); Run(1); Assert.AreEqual((OnlineState.Playing, 2), (all[0].S.State, all[1].S.Seats.Count)); Assert.AreEqual("MP_Outpost", all[1].S.Config.scene);
        }

        [TestCase(null, "Player")] [TestCase("  ", "Player")] [TestCase("<color=red>Bob</color>", "Bob")] [TestCase("a<b", "ab")] [TestCase("x\u202Ey\0z", "xyz")] [TestCase("0123456789abcdefgh", "0123456789abcdef")] [TestCase("Jos\u00e9 \U0001F600", "Jos\u00e9 \U0001F600")] [TestCase("0123456789abcde\U0001F600", "0123456789abcde")] [TestCase("\\n", "n")] public void CleanNames(string raw, string want) { Assert.AreEqual(want, NetNames.Clean(raw)); Assert.AreEqual(want, NetNames.Clean(want)); }
        [Test] public void HalfALetter() => Assert.AreEqual("ab", NetNames.Clean("a" + (char)0xD800 + "b"));
        [Test] public void EveryNameOnce() { Assert.AreEqual("Player 3", NetNames.Unique("Player", new[] { "player", "Player 2" })); Assert.AreEqual("0123456789abcd 2", NetNames.Unique("0123456789abcdef", new[] { "0123456789abcdef" })); }
    }
}
