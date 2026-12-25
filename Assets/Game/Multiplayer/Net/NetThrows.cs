using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Grenades and launcher rounds on every Mac: Thrown, Stuck, WentOff. All fly by the same formula from the same start; the Mac that threw says where they stick and when and where they go off, the others wait for that word.
    /// Whom the blast hurts is a matter of NetCombat: the thrower's Mac claims it, for bots the host decides. Flash and smoke work on every screen by themselves.
    /// </summary>
    public sealed class NetThrows : INetPart, IThrowLink
    {
        NetGame _g; INetBus _bus; int _last;
        /// <summary>For the tests: throws of others shown here, and how many had gone off before their word came.</summary>
        public int Seen, Missed;
        public void Begin(NetGame g) { _g = g; _bus = g.Bus; Throwables.Link = this; _bus.On(NetMsg.Thrown, OnThrown); _bus.On(NetMsg.Stuck, OnStuck); _bus.On(NetMsg.WentOff, OnWentOff); }
        public void Tick(float dt) { }
        public void End() { if (_g == null) return; if (Throwables.Link == this) Throwables.Link = null; _bus.On(NetMsg.Thrown, null); _bus.On(NetMsg.Stuck, null); _bus.On(NetMsg.WentOff, null); _g = null; }

        // ---- thrown here
        public int Left(in ThrowEvent t) { if (!_g.Mine(t.By) || t.By.NetId == 0) return 0; var n = _bus.Me << 24 | ++_last & 0xffffff; Send(t, n, _bus.Clock, 0); return n; }
        void Send(in ThrowEvent t, int n, double at, byte except) => _bus.Send(_bus.Begin(NetMsg.Thrown).Int(n).UShort(t.By ? t.By.NetId : 0).Byte((int)t.Kind).Byte(NetGuns.Number(t.Weapon)).Vector(t.From).Vector(t.Velocity).Float(t.Fuse).UShort((int)(t.Flags & ~ShotFlags.FirstPerson)).Double(at), Lane.Sure, except);
        /// <summary>On a body the place travels as seen from that body: it stands elsewhere on every Mac.</summary>
        public void Stuck(int n, Collider to, Vector3 at)
        {
            if (n == 0) return; var a = to && to.TryGetComponent<Hitbox>(out var box) ? box.Owner : null; if (a && a.NetId == 0) a = null; SendStuck(n, a ? a.NetId : (ushort)0, a ? Quaternion.Inverse(Turn(a)) * (at - a.transform.position) : at, 0);
        }
        void SendStuck(int n, ushort who, Vector3 at, byte except) => _bus.Send(_bus.Begin(NetMsg.Stuck).Int(n).UShort(who).Vector(at), Lane.Sure, except);
        public void WentOff(int n, Vector3 at) { if (n != 0) SendOff(n, at, 0); }
        void SendOff(int n, Vector3 at, byte except) => _bus.Send(_bus.Begin(NetMsg.WentOff).Int(n).Vector(at), Lane.Sure, except);
        static Quaternion Turn(Actor a) { var d = a.AimDirection; d.y = 0f; return d.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(d) : Quaternion.identity; }

        // ---- thrown elsewhere
        /// <summary>The first byte of a number is the seat of the Mac that threw.</summary>
        bool Theirs(byte from, int n) => !_g.Host || n >> 24 == from;
        /// <summary>Exact places here: a grenade may fall off the tower, further than a Place on the wire can say.</summary>
        static bool Far(Vector3 at) => at.sqrMagnitude > 1e6f;
        void OnThrown(byte from, NetReader r)
        {
            var n = r.Int(); var who = r.UShort(); var kind = r.Byte(); var gun = r.Byte(); var t = new ThrowEvent { Number = n, Kind = (ThrowKind)kind, From = r.Vector(), Velocity = r.Vector(), Fuse = r.Float(), Flags = (ShotFlags)r.UShort(), DamageMul = 1f }; var at = r.Double();
            if (r.Bad || kind > (int)ThrowKind.Round || t.Velocity.sqrMagnitude > 250000f || t.From.sqrMagnitude > 1e6f || t.Fuse < 0f || t.Fuse > 20f || !Theirs(from, n) || _g.Host && who != from) return; t.By = _g.Find(who); t.Weapon = NetGuns.Find(gun, t.By);
            if (_g.Host) Send(t, n, at, from); if (_bus.CatchingUp || !t.By || Throwables.Current == null) return; Seen++; Throwables.Current.Show(t, Mathf.Clamp((float)(_bus.Clock - at), 0f, 0.4f));
        }
        void OnStuck(byte from, NetReader r)
        {
            var n = r.Int(); var who = r.UShort(); var at = r.Vector(); if (r.Bad || Far(at) || !Theirs(from, n)) return; if (_g.Host) SendStuck(n, who, at, from); if (Throwables.Current == null) return; var a = _g.Find(who);
            if (a) at = a.transform.position + Turn(a) * at; else if (who != 0) return; var box = a ? NetHit.Struck(a, at) : null; Throwables.Current.Stick(n, box ? box.transform : null, at);
        }
        void OnWentOff(byte from, NetReader r)
        {
            var n = r.Int(); var at = r.Vector(); if (r.Bad || Far(at) || !Theirs(from, n)) return; if (_g.Host) SendOff(n, at, from); if (!_bus.CatchingUp && Throwables.Current != null && !Throwables.Current.GoOff(n, at)) Missed++;
        }
    }
}
