using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Sends where everybody is and shows where the others are: MyPose, World, Act, Holds. The host shows people a little late like everybody else, and passes on what it shows, stamped with the moment it showed it:
    /// so one moment on the clock means the same picture on every Mac, and WhereWas on the host answers for what a guest saw.
    /// </summary>
    public sealed class NetPoses : INetPart
    {
        public const double Every = 1.0 / 60.0; const int Few = 6; const float FarthestEye = 2.2f, Fastest = 60f, LongestAct = 20f; const int Seats = 16;
        /// <summary>What there is to remember about one actor.</summary>
        sealed class Look { public Actor Actor; public int Life = -1; public readonly PoseBuffer Way = new(); public readonly PoseTrail Trail = new(); public WeaponDef Told; }
        struct Coming { public ActEvent Act; public double At; public byte From; public int Life; }

        NetGame _g; readonly Look[] _looks = new Look[256]; readonly PoseClock[] _clocks = new PoseClock[Seats]; readonly List<Coming> _coming = new(8); readonly List<byte> _newcomers = new(4); double _offset, _next, _world; bool _set;

        // ---------------------------------------------------------------- for the other parts
        /// <summary>The clock at the start of this frame: what was moved in this frame is true at this moment.</summary>
        public double Now => Time.unscaledTimeAsDouble + _offset;
        /// <summary>The moment on the clock at which this Mac shows the others right now. A claim carries it. On the host: now.</summary>
        public double Seen => _g == null || _g.Host || _clocks[1] is not { Runs: true } c ? Now : c.Shown;
        /// <summary>Where this Mac had this actor's feet at that moment, for the last half second and longer. On the host this is what a guest saw whose claim carries the moment. False: not known.</summary>
        public bool WhereWas(Actor a, double clock, out Vector3 feet) => WhereWas(a, clock, out feet, out _);
        public bool WhereWas(Actor a, double clock, out Vector3 feet, out float eye) { feet = default; eye = 0f; return a && a.NetId is > 0 and < 256 && _looks[a.NetId] is { } l && l.Actor == a && l.Trail.At(clock, out feet, out eye); }
        /// <summary>Seconds behind the clock at which people of this seat are shown here (on a guest: everybody, seat 1).</summary>
        public float Delay(byte seat) => seat < Seats && _clocks[seat] is { } c ? c.Delay : 0f;

        // ---------------------------------------------------------------- the frame
        public void Begin(NetGame g)
        {
            _g = g; GameEvents.Acted += OnAct; var b = g.Bus; if (g.Host) b.On(NetMsg.MyPose, OnMyPose); else b.On(NetMsg.World, OnWorld); b.On(NetMsg.Act, OnActHeard); b.On(NetMsg.Holds, OnHolds); b.Arrived += OnArrived; Sync();
        }
        public void End()
        {
            GameEvents.Acted -= OnAct; var b = _g.Bus; for (var i = 0; i < _clocks.Length; i++) if (_clocks[i] is { Runs: true } c) Debug.Log($"[net] poses from {i}: shown {c.Delay * 1000:0} ms late at the end, {c.Latest * 1000:0} at most"); b.Arrived -= OnArrived; b.On(NetMsg.MyPose, null); b.On(NetMsg.World, null); b.On(NetMsg.Act, null); b.On(NetMsg.Holds, null); Array.Clear(_looks, 0, _looks.Length); _coming.Clear();
        }
        /// <summary>Frames are even, the moment within a frame at which somebody asks for the clock is not.</summary>
        void Sync() { var off = _g.Bus.Clock - Time.unscaledTimeAsDouble; if (!_set || Math.Abs(off - _offset) > 0.05) { _offset = off; _set = true; } else _offset += (off - _offset) * 0.05; }

        public void Tick(float dt)
        {
            Sync(); var now = Now; foreach (var c in _clocks) c?.Step(now, dt);
            var all = _g.List;
            for (var i = 0; i < all.Count; i++)
            {
                if (all[i] is not NetActor a || !a) continue; var l = Of(a); if (l.Life != a.Lives) { l.Life = a.Lives; l.Way.Begin(a.transform.position, now, !_g.Host); }
                if (a.IsAlive && ClockOf(a) is { Runs: true } c && l.Way.Show(c.Shown, dt, c.Rate, out var p)) a.Place(p);
            }
            for (var i = 0; i < _coming.Count; i++) { var e = _coming[i]; if (Due(e, now)) { _coming.RemoveAt(i--); Climb(e, now); } }
        }
        /// <summary>After everything has moved. NetGame's LateUpdate.</summary>
        public void Late()
        {
            var now = Now; var all = _g.List;
            for (var i = 0; i < all.Count; i++) { var a = all[i]; if (!a || !a.IsAlive || a is AirTarget) continue; var at = a.transform.position; Of(a).Trail.Add(now, at, a.EyePosition.y - at.y); }
            for (var i = 0; i < all.Count; i++) if (all[i] && _g.Mine(all[i]) && all[i] is not AirTarget) TellGun(all[i]);
            if (_newcomers.Count > 0) { foreach (var seat in _newcomers) for (var i = 0; i < all.Count; i++) if (all[i] && all[i].IsAlive && all[i].NetId != seat && all[i].CurrentWeapon) _g.Bus.SendTo(seat, Gun(all[i].NetId, all[i].CurrentWeapon), Lane.Sure); _newcomers.Clear(); }
            var every = Pace(_g.Bus); if (_next > now + 1) _next = now; /* the clock was set back: somebody's Mac has slept */ if (now < _next - every * 0.25) return; _next = Math.Max(_next + every, now - every); if (_g.Host) SendWorld(now); else SendMine(now);
        }
        /// <summary>Seconds between two poses: 60 a second among friends, 30 when more than six Macs share one Wi-Fi. There every packet goes through the air twice, and a small one takes nearly as long as a large one: twelve at 60 would fill half of it.</summary>
        public static double Pace(INetBus bus) => bus.People.Count > Few ? Every * 2 : Every;
        Look Of(Actor a) { ref var l = ref _looks[a.NetId & 255]; if (l == null || l.Actor != a) l = new Look { Actor = a }; return l; }
        PoseClock ClockOf(NetActor a) => _g.Host ? a.NetId < Seats ? _clocks[a.NetId] : null : _clocks[1];
        PoseClock ClockFor(byte seat) => _clocks[seat] ??= new PoseClock();

        // ---------------------------------------------------------------- poses
        public static NetActor.Pose Read(Actor a)
        {
            var at = a.transform.position; return new NetActor.Pose { At = at, Aim = a.AimDirection, Velocity = a.Velocity, Eye = a.EyePosition.y - at.y, Ads = a.Aimed, Up = a.GunUp, Stance = a.Stance, Grounded = a.IsGrounded, Sliding = a.IsSliding, Sprinting = a.IsSprinting };
        }
        /// <summary>20 bytes.</summary>
        public static void Write(NetWriter w, in NetActor.Pose p)
        {
            var yaw = Mathf.Repeat(Mathf.Atan2(p.Aim.x, p.Aim.z) * Mathf.Rad2Deg, 360f); var pitch = Mathf.Asin(Mathf.Clamp(p.Aim.y, -1f, 1f)) * Mathf.Rad2Deg;
            w.Place(p.At).UShort((int)(yaw / 360f * 65536f + 0.5f) & 0xffff).Range(pitch, -90f, 90f).Short(Cm(p.Velocity.x)).Short(Cm(p.Velocity.y)).Short(Cm(p.Velocity.z)).Unit(p.Eye / FarthestEye).Unit(p.Ads).Unit(p.Up)
                .Byte((int)p.Stance | (p.Grounded ? 4 : 0) | (p.Sliding ? 8 : 0) | (p.Sprinting ? 16 : 0));
        }
        static int Cm(float v) => Mathf.RoundToInt(Mathf.Clamp(v, -Fastest, Fastest) * 100f);
        public static bool Read(NetReader r, out NetActor.Pose p)
        {
            p = default; p.At = r.Place(); var yaw = r.UShort() / 65536f * 360f; var pitch = r.Range(-90f, 90f); p.Aim = PoseBuffer.Way(yaw, pitch);
            p.Velocity = Vector3.ClampMagnitude(new Vector3(r.Short(), r.Short(), r.Short()) * 0.01f, Fastest); p.Eye = Mathf.Max(0.2f, r.Unit() * FarthestEye); p.Ads = r.Unit(); p.Up = r.Unit(); var f = r.Byte(); p.Stance = (Stance)(f & 3); p.Grounded = (f & 4) != 0; p.Sliding = (f & 8) != 0; p.Sprinting = (f & 16) != 0;
            return !r.Bad && (f & 3) <= (int)Stance.Prone;
        }
        /// <summary>A stamp that can be true. Both sides read the same clock, so it is never far off.</summary>
        bool Fresh(double stamp, double now) => stamp > now - 5.0 && stamp < now + 1.0;

        void SendMine(double now) { var me = Local.Actor; if (!me || !me.IsAlive || me.NetId == 0) return; var w = _g.Bus.Begin(NetMsg.MyPose).Double(now); Write(w, Read(me)); _g.Bus.Send(w, Lane.Loose); }
        void OnMyPose(byte from, NetReader r)
        {
            if (from >= Seats || _g.Find(from) is not NetActor a) return; var stamp = r.Double(); var now = _g.Bus.Clock; if (!Read(r, out var p) || !Fresh(stamp, now)) return;
            ClockFor(from).Heard(stamp, now); Of(a).Way.Add(stamp, p);
        }

        void SendWorld(double now)
        {
            var all = _g.List; NetWriter w = null;
            for (var i = 0; i < all.Count; i++)
            {
                var a = all[i]; if (!a || !a.IsAlive || a is AirTarget || a.IsUndead || a.NetId is 0 or > 255) continue; w ??= _g.Bus.Begin(NetMsg.World).Double(now);
                w.Byte(a.NetId).Byte(Mathf.Clamp(Mathf.CeilToInt(a.Health / a.MaxHealth * 255f), 1, 255)).Byte(Mathf.Clamp(Mathf.RoundToInt(a.MaxHealth), 1, 255)); Write(w, Read(a)); if (w.Length > 1000) { _g.Bus.Send(w, Lane.Loose); w = null; }
            }
            if (w != null) _g.Bus.Send(w, Lane.Loose);
        }
        void OnWorld(byte from, NetReader r)
        {
            var stamp = r.Double(); var now = _g.Bus.Clock; if (r.Bad || from != 1 || !Fresh(stamp, now)) return; ClockFor(1).Heard(stamp, now); var news = stamp >= _world || stamp < _world - 2.0; if (news) _world = stamp;
            while (r.Left > 0)
            {
                var id = r.Byte(); var health = r.Byte() / 255f; float max = r.Byte(); if (!Read(r, out var p)) return; var a = _g.Find(id); if (!a) continue;
                if (news && health > 0f && max > 0f && !(_g.OwnLife && a.IsLocalPlayer)) a.MirrorHealth(health * max, max); if (a is NetActor) Of(a).Way.Add(stamp, p);
            }
        }

        // ---------------------------------------------------------------- what else a body does
        void OnAct(ActEvent e) { if (e.Actor && e.Actor.NetId is > 0 and < 256 && _g.Mine(e.Actor)) Tell(e, Now, 0); }
        void Tell(in ActEvent e, double at, byte except)
        {
            var w = _g.Bus.Begin(NetMsg.Act).Byte(e.Actor.NetId).Byte((int)e.Act).Double(at).Range(e.Seconds, 0f, LongestAct).Byte(e.At && e.At.NetId < 256 ? e.At.NetId : 0); if (e.Act == BodyAct.Climb) w.Place(e.From).Place(e.To); _g.Bus.Send(w, Lane.Sure, except);
        }
        void OnActHeard(byte from, NetReader r)
        {
            var id = r.Byte(); var act = r.Byte(); var at = r.Double(); var e = new ActEvent { Act = (BodyAct)act, Seconds = r.Range(0f, LongestAct), At = _g.Find(r.Byte()) }; if (act > (int)BodyAct.Climb) return; if (e.Act == BodyAct.Climb) { e.From = r.Place(); e.To = r.Place(); }
            if (r.Bad || _g.Host && id != from || _g.Find(id) is not NetActor a || e.Seconds <= 0f || _g.Bus.CatchingUp) return; e.Actor = a;
            // Arms move at once. A climb belongs to the way: it waits until the feet that are shown get there.
            if (e.Act == BodyAct.Climb) { if (_coming.Count < 32) _coming.Add(new Coming { Act = e, At = at, From = from, Life = a.Lives }); return; }
            a.Show(e); if (_g.Host) Tell(e, Now, from);
        }
        bool Due(in Coming e, double now) => !e.Act.Actor || ClockOf((NetActor)e.Act.Actor) is not { Runs: true } c || c.Shown >= e.At || !Fresh(e.At, now);
        void Climb(in Coming e, double now) { if (e.Act.Actor is not NetActor a || !a || !a.IsAlive || a.Lives != e.Life) return; a.Show(e.Act); if (_g.Host) Tell(e.Act, now, e.From); }

        void TellGun(Actor a)
        {
            var l = Of(a); if (!a.IsAlive) { l.Told = null; return; } var gun = a.CurrentWeapon; if (!gun || gun == l.Told) return; l.Told = gun; TellGun(a.NetId, gun, 0);
        }
        /// <summary>Somebody's map is in only now: what everybody holds. At the end of the frame, after NetMatch has told them who is where.</summary>
        void OnArrived(byte seat) { if (_g.Host && seat != _g.Bus.Me) _newcomers.Add(seat); }
        void TellGun(int id, WeaponDef gun, byte except) => _g.Bus.Send(Gun(id, gun), Lane.Sure, except);
        NetWriter Gun(int id, WeaponDef gun)
        {
            var p = gun.parts; return _g.Bus.Begin(NetMsg.Holds).Byte(id).Text(gun.id).Byte(Index(p?.sight)).Byte(Index(p?.muzzle)).Byte(Index(p?.magazine)).Byte(p == null || string.IsNullOrEmpty(p.camo) ? 0 : Array.FindIndex(Gear.Camos, c => c.Id == p.camo) + 1);
        }
        static int Index(string part) => string.IsNullOrEmpty(part) ? 0 : Array.FindIndex(Gear.Parts, x => x.Id == part) + 1;
        static string Part(int i) => i > 0 && i <= Gear.Parts.Length ? Gear.Parts[i - 1].Id : "";
        void OnHolds(byte from, NetReader r)
        {
            var id = r.Byte(); var name = r.Text(); int s = r.Byte(), m = r.Byte(), g = r.Byte(), c = r.Byte(); if (r.Bad || _g.Host && id != from || _g.Find(id) is not NetActor a) return;
            var gun = WeaponCatalog.Get(name); if (!gun) return; gun = Gear.Fit(gun, new GunSetup { sight = Part(s), muzzle = Part(m), magazine = Part(g), camo = c > 0 && c <= Gear.Camos.Length ? Gear.Camos[c - 1].Id : "" }); a.Hold(gun); if (_g.Host) TellGun(id, gun, from);
        }
    }
}
