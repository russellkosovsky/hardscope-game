using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The undead between the Macs of friends. The host thinks for all of them and says who has come, where they are (30 times a second, 11 bytes each) and what they do; a guest has only their bodies (ZombieActor.Puppet).
    /// Hits, health and deaths go the way of every other actor (NetCombat): what a guest sees and hits is claimed. A blow is judged by the Mac of whoever it is meant for, by what is seen there.
    /// </summary>
    public sealed partial class NetZombies : INetPart, IZmWire
    {
        /// <summary>On the wire beside the deeds: a limb is off, and gone without dying.</summary>
        const byte Limb = 100, Vanished = 101;
        const ushort First = 64, Last = 199; const double Every = 1.0 / 30.0; const byte NoWay = 255; const float Fastest = 12f;
        sealed class Known { public ZombieActor Z; public readonly PoseBuffer Way = new(); public int Flags; }
        struct Coming { public ZombieActor Z; public ushort Id; public ZmDeed Deed; public byte Seat; public double At; }

        /// <summary>For the tests. Over: metres the undead stood past its reach on the picture of its victim (below 0: within it) when its own Mac judged the blow, and when the host's word that it had landed arrived.</summary>
        public sealed class Tally { public int Foreseen, Rose, Blows, Landed, HostLanded, Born, Poses; public long Bytes; /// <summary>Milliseconds spent in here.</summary>
            public double Work; public readonly List<float> Over = new(), HostOver = new(), Fall = new(); }
        public readonly Tally Count = new();

        readonly ZombiesMode _mode; NetGame _g; INetBus _bus; readonly PoseClock _clock = new(); readonly Known[] _known = new Known[256]; readonly List<Coming> _coming = new(16); ushort _next = First; double _send, _newest, _told; float _health = -1f;
        /// <summary>Stays as it was when the connection is lost: the bodies of a guest never begin to think.</summary>
        public bool Host { get; private set; }
        internal ZmPerson PersonOf(Actor a) => _mode.Of(a);
        public float Delay => _clock.Delay;

        NetZombies(ZombiesMode mode) => _mode = mode;
        /// <summary>This night is one with friends: from now on every one of them stands in it.</summary>
        public static NetZombies Join(ZombiesMode mode) { var n = new NetZombies(mode); mode.Wire = n; NetGame.Night(mode.gameObject, n); return n; }

        public void Begin(NetGame g)
        {
            _g = g; _bus = g.Bus; Host = g.Host; var hero = _mode.Hero; hero.Team = Team.Alpha; g.Add(hero, _bus.Me); g.Moved += Moved; _bus.Gone += Left;
            foreach (var s in _bus.People) if (s.Id != _bus.Me)
            {
                var a = NetActor.Create(s.Name, Team.Alpha, true, s.Id, _mode.transform); g.Add(a, s.Id); var (at, yaw) = _mode.PlaceOf(s.Id); a.Spawn(at, yaw, new Loadout { name = "Zombies", primary = "p9", secondary = "p9" }, 0f); _mode.Join(a, g.Host ? new FarHands(this, a) : null);
            }
            BeginHouse(); if (g.Host) { _bus.On(NetMsg.MyHealth, OnHealth); _bus.Arrived += Greet; return; }
            g.UndeadSeen = () => _clock.Runs ? _clock.Shown : g.Poses.Seen; _bus.On(NetMsg.UndeadPoses, OnPoses); _bus.On(NetMsg.UndeadBorn, OnBorn); _bus.On(NetMsg.UndeadDoes, OnDoes); _bus.On(NetMsg.UndeadStruck, OnStruck);
        }
        public void End() { if (_g == null) return; _g.Moved -= Moved; _bus.Gone -= Left; _bus.Arrived -= Greet; for (var k = NetMsg.UndeadPoses; k <= NetMsg.Hands; k++) _bus.On(k, null); _g = null; }
        void Left(byte seat) { if (_g.Find(seat) is not NetActor a) return; _mode.Part(_mode.Of(a)); a.Despawn(); _g.Remove(seat); UnityEngine.Object.Destroy(a.gameObject); }

        readonly System.Diagnostics.Stopwatch _watch = new();
        public void Tick(float dt) { _watch.Restart(); Step(dt); Count.Work += _watch.Elapsed.TotalMilliseconds; }
        void Step(float dt)
        {
            if (Host) return;
            var now = _g.Poses.Now; _clock.Step(now, dt); var time = Time.time;
            for (var i = 0; i < _coming.Count; i++) { var c = _coming[i]; if (_clock.Runs && _clock.Shown < c.At && c.At < now + 1) continue; _coming.RemoveAt(i--); if (c.Z && c.Z.NetId == c.Id && c.Z.IsAlive) c.Z.PuppetDoes(c.Deed, _mode.Of(_g.Find(c.Seat)), time); }
            var all = _mode.Undead.Alive; for (var i = all.Count - 1; i >= 0; i--) { var z = all[i]; if (_known[z.NetId & 255] is { } k && k.Z == z) if (_clock.Runs && k.Way.Show(_clock.Shown, dt, _clock.Rate, out var p)) z.PuppetAt(p, k.Flags, dt, time); }
            TellKit(false); var me = _mode.Hero; if (me && me.IsAlive && (Mathf.Abs(me.Health - _health) > 0.5f || now > _told + 1)) { _health = me.Health; _told = now; _bus.Send(_bus.Begin(NetMsg.MyHealth).Float(me.Health).Float(me.MaxHealth), Lane.Sure); }
        }

        // ---------------------------------------------------------------- host: what is told
        /// <summary>A new life has begun: it gets a number nobody alive has.</summary>
        public void Born(ZombieActor z, ZmSpawnPoint p)
        {
            if (!Host) return;
            if (z.NetId != 0 && _g.Find(z.NetId) == z) _g.Remove(z.NetId); while (_g.Find(_next) is { IsAlive: true } o && o != z) Step(); z.WayIn = (byte)(p != null && _mode.NumberOf(p) is >= 0 and < NoWay and var i ? i : NoWay);
            _g.Add(z, _next); Step(); Count.Born++; _bus.Send(Birth(z, true), Lane.Sure);
        }
        void Step() => _next = _next >= Last ? First : (ushort)(_next + 1);
        NetWriter Birth(ZombieActor z, bool fresh) => _bus.Begin(NetMsg.UndeadBorn).Byte(z.NetId).Byte((int)z.Kind).Int(z.Seed).Byte((int)z.Gait).Byte(z.WayIn).Bool(fresh).Float(z.MaxHealth).Float(z.Health).Place(z.transform.position).UShort(Turn(z));
        static int Turn(ZombieActor z) => (int)(Mathf.Repeat(z.transform.eulerAngles.y, 360f) / 360f * 65536f) & 0xffff;
        /// <summary>Somebody's map is in only now.</summary>
        void Greet(byte seat) { if (seat == _bus.Me) return; GreetHouse(seat); foreach (var z in _mode.Undead.Alive) _bus.SendTo(seat, Birth(z, false), Lane.Sure); }
        public void Did(ZombieActor z, ZmDeed what, ZmPerson at = null) { if (Host) Does(z, (byte)what, at?.Id ?? 0); }
        void Does(ZombieActor z, byte what, int seat) => _bus.Send(_bus.Begin(NetMsg.UndeadDoes).Byte(z.NetId).Byte(what).Byte(seat).Double(_g.Poses.Now), Lane.Sure);
        /// <summary>A piece has come off. In the seat's place stands which.</summary>
        public void Lost(ZombieActor z, HitZone zone, in DamageInfo by) { if (Host) _bus.Send(_bus.Begin(NetMsg.UndeadDoes).Byte(z.NetId).Byte(Limb).Byte((int)zone).Direction(by.Direction), Lane.Sure); }
        public void Gone(ZombieActor z) { if (!Host || z.NetId == 0) return; Does(z, Vanished, 0); _g.Remove(z.NetId); z.NetId = 0; }
        /// <summary>By all the host knows the blow has reached somebody on another Mac. That Mac has judged it already, but for those that leap: they are judged there now.</summary>
        public void Strikes(ZombieActor z, ZmPerson who, in DamageInfo blow) { if (!Host) return; Count.HostLanded++; _bus.SendTo((byte)who.Id, _bus.Begin(NetMsg.UndeadStruck).Byte(z.NetId).Bool(z.Kind == UndeadKind.Hound), Lane.Sure); }

        /// <summary>The end of the frame: everybody has moved.</summary>
        void Moved() { _watch.Restart(); Tell(); Count.Work += _watch.Elapsed.TotalMilliseconds; }
        void Tell()
        {
            if (!Host) return; var now = _g.Poses.Now; if (_send > now + 1) _send = now; if (now < _send - Every * 0.25) return; _send = Math.Max(_send + Every, now - Every); NetWriter w = null; var all = _mode.Undead.Alive;
            for (var i = 0; i < all.Count; i++)
            {
                var z = all[i]; if (z.NetId == 0 || !z.IsAlive) continue; w ??= _bus.Begin(NetMsg.UndeadPoses).Double(now);
                w.Byte(z.NetId).Place(z.transform.position).Byte(Turn(z) >> 8).Unit(z.ShownSpeed / Fastest).Byte(z.PuppetFlags).Byte(Mathf.Clamp(Mathf.CeilToInt(z.Health / z.MaxHealth * 255f), 1, 255)); if (w.Length > 1000) { Off(w); w = null; }
            }
            if (w != null) Off(w);
        }
        void Off(NetWriter w) { Count.Poses++; Count.Bytes += w.Length; _bus.Send(w, Lane.Loose); }
        void OnHealth(byte from, NetReader r) { var left = r.Float(); var max = r.Float(); if (!r.Bad && max > 0f && left > 0f && _g.Find(from) is NetActor a) a.MirrorHealth(Mathf.Min(left, max), max); }

        // ---------------------------------------------------------------- guest: what is heard
        void OnBorn(byte from, NetReader r)
        {
            var id = r.Byte(); var kind = r.Byte(); var seed = r.Int(); var gait = r.Byte(); var way = r.Byte(); var fresh = r.Bool(); var max = r.Float(); var left = r.Float(); var at = r.Place(); var yaw = r.UShort() / 65536f * 360f;
            if (r.Bad || id is < (byte)First or > (byte)Last || kind > (int)UndeadKind.Wailer || gait > (int)UndeadGait.Crawl || max <= 0f || left <= 0f) return;
            if (_g.Find(id) is ZombieActor { IsAlive: true } old) _mode.Undead.PuppetGone(old); var z = _mode.Undead.Puppet((UndeadKind)kind); if (z.NetId != 0 && _g.Find(z.NetId) == z) _g.Remove(z.NetId); _g.Add(z, id); Count.Born++;
            z.BeginPuppet(_mode.WayIn(way), max, left, (UndeadGait)gait, seed, at, yaw, fresh); var k = _known[id] = new Known { Z = z, Flags = gait }; k.Way.Begin(at, _g.Poses.Now, true);
        }
        void OnPoses(byte from, NetReader r)
        {
            var stamp = r.Double(); var now = _bus.Clock; if (r.Bad || stamp < now - 5 || stamp > now + 1) return; _clock.Heard(stamp, now); Count.Poses++; Count.Bytes += r.Left + 9; var news = stamp >= _newest || stamp < _newest - 2; if (news) _newest = stamp;
            while (r.Left > 0)
            {
                var id = r.Byte(); var at = r.Place(); var yaw = r.Byte() / 256f * 360f; var speed = r.Unit() * Fastest; int flags = r.Byte(); var health = r.Byte() / 255f; if (r.Bad) return; if (_known[id] is not { } k || !k.Z || k.Z.NetId != id) continue;
                var aim = PoseBuffer.Way(yaw, 0f); k.Way.Add(stamp, new NetActor.Pose { At = at, Aim = aim, Velocity = aim * speed, Grounded = true }); if (news) { k.Flags = flags; k.Z.MirrorHealth(health * k.Z.MaxHealth, k.Z.MaxHealth); }
            }
        }
        void OnDoes(byte from, NetReader r)
        {
            var id = r.Byte(); var what = r.Byte(); var seat = r.Byte(); if (_g.Find(id) is not ZombieActor z || !z.Puppet) return;
            if (what == Limb) { var way = r.Direction(); if (!r.Bad && seat <= (int)HitZone.Leg && !_bus.CatchingUp) z.PuppetLoses((HitZone)seat, way); return; }
            var at = r.Double(); if (r.Bad) return; if (what == Vanished) { _g.Remove(id); _mode.Undead.PuppetGone(z); z.NetId = 0; return; }
            var deed = (ZmDeed)what; if (deed > ZmDeed.Flare) return; if (deed == ZmDeed.Stagger) z.PuppetDoes(deed, null, Time.time); else if (!_bus.CatchingUp && _coming.Count < 200) _coming.Add(new Coming { Z = z, Id = id, Deed = deed, Seat = seat, At = at });
        }
        void OnStruck(byte from, NetReader r) { var id = r.Byte(); var leapt = r.Bool(); if (r.Bad || _g.Find(id) is not ZombieActor { IsAlive: true } z) return; Count.HostLanded++; Count.HostOver.Add(z.OverReach(_mode.Hero)); if (leapt) z.PuppetBites(_mode.Hero, Time.time); }
        /// <summary>This Mac has judged a blow at its own player.</summary>
        internal void Judged(bool landed, float over) { Count.Blows++; if (!landed) return; Count.Landed++; Count.Over.Add(over); }
        internal void Foreseen() => Count.Foreseen++; internal void Rose() => Count.Rose++;
        /// <summary>Seconds from this player's hit until the body fell.</summary>
        internal void Fell(float after) => Count.Fall.Add(after);
    }
}
