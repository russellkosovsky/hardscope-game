using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Shots, hits, health and deaths between the Macs: Shot, Claim, Hurt, Died. Is the damage gate.
    /// Guest: what its own player hits is shown at once (marker, blood, sound) and claimed from the host; every other damage there is only an echo. Host: decides for itself and the bots, checks claims, and tells everybody.
    /// On the wire the order is always shot, hit, death: the echo of a bullet must find its victim still standing.
    /// </summary>
    public sealed class NetCombat : INetPart, IDamageGate
    {
        /// <summary>For the tests. Word: seconds from a guest's hit until the host's answer; the hit marker itself does not wait for it.</summary>
        public sealed class Tally { public int Claims, Shown, Unanswered, WrongKill, Protected, Shots, Words; public readonly int[] By = new int[10]; public int Refused => Claims - By[0] - By[1]; public float WordSum, WordWorst; }
        public readonly Tally Count = new();

        enum Told { Claim, Hurt, HurtToDeath, Died }
        struct Waits { public Told Kind; public Actor Victim; public DamageInfo Info; public float Left; public KillInfo Death; }
        struct Shown { public int Shot; public Actor Victim; public float Amount, At; public bool Kill; }
        NetGame _g; INetBus _bus; readonly List<Waits> _after = new(); readonly List<Shown> _shown = new(); readonly Vector3[] _ways = new Vector3[32], _got = new Vector3[32]; int _pellets, _tracer, _logged; Shot _shot; bool _open, _applying, _host; float _fell = -9f, _lost = -9f;
        readonly Dictionary<ushort, double> _died = new(); readonly Dictionary<byte, ShotPace> _pace = new();

        public void Begin(NetGame g)
        {
            _g = g; _bus = g.Bus; _host = g.Host; Actor.Gate = this; Ballistics.Traced = Traced; GameEvents.ShotFired += Fired; _bus.On(NetMsg.Shot, OnShot);
            if (g.Host) { GameEvents.ActorDamaged += Damaged; GameEvents.ActorKilled += Killed; _bus.On(NetMsg.Claim, OnClaim); } else { _bus.On(NetMsg.Hurt, OnHurt); _bus.On(NetMsg.Died, OnDied); }
        }
        public void End()
        {
            if (_g == null) return; if (Actor.Gate == this) Actor.Gate = null; Ballistics.Traced = null; GameEvents.ShotFired -= Fired; GameEvents.ActorDamaged -= Damaged; GameEvents.ActorKilled -= Killed;
            _bus.On(NetMsg.Shot, null); _bus.On(NetMsg.Claim, null); _bus.On(NetMsg.Hurt, null); _bus.On(NetMsg.Died, null); Debug.Log((Application.isBatchMode ? "[HS] fight " : "[net] fight ") + Report()); _after.Clear(); _shown.Clear(); _g = null;
        }
        public string Report() => _host
            ? $"host: {Count.Claims} claims, {Count.By[0]} good ({Count.Protected} on somebody protected), {Count.By[1]} late, {Count.Refused} refused (sender {Count.By[2]}, dead {Count.By[3]}, victim {Count.By[4]}, friend {Count.By[5]}, weapon {Count.By[6]}, amount {Count.By[7]}, place {Count.By[8]}, rate {Count.By[9]}), {Count.Shots} shots told"
            : $"guest: {Count.Claims} claims, {Count.Shown} shown at once, {Count.Unanswered} never confirmed, {Count.WrongKill} kill markers taken back, word of the host after {(Count.Words > 0 ? Count.WordSum / Count.Words * 1000f : 0f):0} ms (worst {Count.WordWorst * 1000f:0}), {Count.Shots} shots told";
        public void Tick(float dt)
        {
            if (_open) Close(_shot.Direction);   // something fired without saying so
            for (var i = _shown.Count - 1; i >= 0; i--) if (Time.unscaledTime - _shown[i].At > 2f) { Count.Unanswered++; _shown.RemoveAt(i); }
        }

        // ---------------------------------------------------------------- who decides
        public bool Decides(Actor victim, in DamageInfo info)
        {
            if (_g == null) return true; if (Streaks.Owns(info.Weapon)) return _g.Host;
            if (_g.Host) return !(_g.OwnLife && victim is NetActor) && (_applying || info.Attacker is not NetActor);   // what a guest's bullet, knife or grenade does comes as a claim
            if (_g.OwnLife && victim.IsLocalPlayer) return true;   // my own life
            var own = info.Attacker && info.Attacker.IsLocalPlayer;
            if (own || victim.IsLocalPlayer && !info.Attacker && info.Type is DamageType.Fall or DamageType.World) Claim(victim, info); return false;
        }

        // ---------------------------------------------------------------- shots
        void Traced(Shot s)
        {
            if (!_g.Mine(s.Shooter) || Streaks.Owns(s.Weapon)) return; if (_open && (s.ShotId != _shot.ShotId || s.Shooter != _shot.Shooter)) Close(_shot.Direction);
            if (!_open) { _open = true; _pellets = 0; _shot = s; } if (_pellets < _ways.Length) _ways[_pellets++] = s.Direction;
        }
        void Fired(ShotEvent e)
        {
            if (!_g.Mine(e.Shooter) || Streaks.Owns(e.Weapon)) return; if (_open && _shot.Shooter != e.Shooter) Close(_shot.Direction);
            if (!_open) { _open = true; _pellets = 0; _shot = new Shot { Shooter = e.Shooter, Weapon = e.Weapon, Origin = e.Origin, Flags = e.Flags }; } Close(e.Direction);
        }
        /// <summary>All pellets are out: first the shot, then what it did.</summary>
        void Close(Vector3 aim)
        {
            _open = false; if (_shot.Shooter && _shot.Shooter.NetId != 0) { Count.Shots++; WriteShot(_shot.Shooter.NetId, NetGuns.Number(_shot.Weapon), (int)(_shot.Flags & ~ShotFlags.FirstPerson), _shot.Origin, aim, _ways, _pellets, 0); }
            _shot = default; foreach (var w in _after) { if (w.Kind == Told.Claim) SendClaim(w.Victim, w.Info); else if (w.Kind == Told.Died) SendDied(w.Death); else SendHurt(w.Victim, w.Info, w.Left, w.Kind == Told.HurtToDeath); } _after.Clear();
        }
        /// <summary>18 bytes, and 6 for every pellet but the first.</summary>
        void WriteShot(ushort who, byte gun, int flags, Vector3 eye, Vector3 aim, Vector3[] ways, int n, byte except)
        {
            var w = _bus.Begin(NetMsg.Shot).UShort(who).Byte(gun).UShort(flags).Place(eye).Byte(n); if (n == 0) w.Direction(aim); else for (var i = 0; i < n; i++) w.Direction(ways[i]); _bus.Send(w, Lane.Sure, except);
        }
        void OnShot(byte from, NetReader r)
        {
            var who = r.UShort(); var gun = r.Byte(); var flags = r.UShort(); var eye = r.Place(); int n = r.Byte(); if (n > _got.Length) return; for (var i = 0; i < Mathf.Max(1, n); i++) _got[i] = r.Direction(); if (r.Bad || _g.Host && who != from) return;
            if (_g.Host) WriteShot(who, gun, flags, eye, _got[0], _got, n, from); var a = _g.Find(who); var w = NetGuns.Find(gun, a); if (!a || !w || _bus.CatchingUp || _g.Mine(a)) return;
            var body = a as NetActor; var muzzle = body && body.Body ? body.Body.Muzzle : null; var at = muzzle ? muzzle.position : eye; var id = Ballistics.NextShotId(); var f = (ShotFlags)flags & ~ShotFlags.FirstPerson;
            for (var i = 0; i < n; i++) Ballistics.Fire(new Shot { Shooter = a, Weapon = w, Origin = eye, Direction = _got[i], VisualOrigin = at, Flags = f, DamageMul = 1f, ShotId = id, ShowTracer = w.IsSniper || n > 1 && i % 3 == 0 || n == 1 && _tracer++ % 3 == 0, Echo = true });
            if (body) body.ShowShot(w); GameEvents.RaiseShot(new ShotEvent { Shooter = a, Weapon = w, Origin = eye, Direction = _got[0], Flags = f });
        }

        // ---------------------------------------------------------------- guest: my hit
        void Claim(Actor victim, in DamageInfo info)
        {
            if (victim.NetId == 0 || !victim.IsAlive) return; var now = Time.unscaledTime;
            if (!info.Attacker) { var fall = info.Type == DamageType.Fall; if (now - (fall ? _fell : _lost) < 0.4f) return; if (fall) _fell = now; else _lost = now; }   // below the map: once is enough
            Count.Claims++; if (_open) _after.Add(new Waits { Kind = Told.Claim, Victim = victim, Info = info }); else SendClaim(victim, info); if (victim.IsLocalPlayer || victim.Invulnerable) return;
            // Shown now, not when the host has answered. A kill only when it is one by everything this Mac knows, and never by a blast: the victim may wear padding.
            var hurt = 0f; foreach (var s in _shown) if (s.Victim == victim) { if (s.Kill) return; hurt += s.Amount; }
            var left = victim.Health - hurt; var most = Mathf.Min(victim.MaxHealth, victim.Health + 6f) - hurt;   // it may have healed so much since the host last said how it is
            var kill = victim.Foresee(info) >= most && info.Type is DamageType.Bullet or DamageType.Melee; var seen = info; seen.Amount = Mathf.Min(info.Amount, Mathf.Max(1f, left)); _shown.Add(new Shown { Shot = info.ShotId, Victim = victim, Amount = seen.Amount, At = now, Kill = kill }); Count.Shown++; victim.FeelDamage(seen, kill);
        }
        void SendClaim(Actor victim, in DamageInfo info) { if (!victim) return; var w = _bus.Begin(NetMsg.Claim); NetHit.Of(victim, info).Write(w); _bus.Send(w.Double(_g.Seen(victim)), Lane.Sure); }

        // ---------------------------------------------------------------- host: somebody claims
        void OnClaim(byte from, NetReader r)
        {
            if (!NetHit.Read(r, out var h)) return; var moment = r.Double(); if (r.Bad) return; Count.Claims++; var sender = _g.Find(from); var victim = _g.Find(h.Victim); var v = Judge(from, sender, victim, h, moment); Count.By[(int)v]++;
            if (v != Verdict.Good) { if (v != Verdict.Late && Application.isBatchMode && _logged++ < 60) Debug.Log($"[HS] claim refused, {v}: seat {from} on {h.Victim}, {h.Type} {h.Zone} {h.Amount:0} at {h.Distance:0} m, gun {h.Weapon}, {(_bus.Clock - moment) * 1000:0} ms old{(victim ? $", {Vector3.Distance(victim.transform.position, h.Point):0.0} m from where it is now" : "")}"); return; }
            if (victim.Invulnerable) { Count.Protected++; return; } var info = h.Info(h.Attacker == 0 ? null : sender, victim); _applying = true; try { victim.ApplyDamage(info); } finally { _applying = false; }
        }
        Verdict Judge(byte from, Actor sender, Actor victim, in NetHit h, double moment)
        {
            if (sender is not NetActor || h.Attacker != 0 && h.Attacker != from) return Verdict.Sender; if (!victim) return Verdict.Victim; var now = _bus.Clock; var self = victim == sender; var world = h.Type is DamageType.Fall or DamageType.World;
            if (h.Attacker == 0 && !(self && world)) return Verdict.Sender; if (!victim.IsAlive) return Verdict.Late;
            if (!sender.IsAlive && (!_died.TryGetValue(from, out var died) || System.Math.Min(moment, now) - died > (h.Type == DamageType.Explosion ? ClaimCheck.LastGrenade : ClaimCheck.LastShot))) return Verdict.Dead;
            if (h.Attacker == 0) return Verdict.Good; if (!self && !sender.IsHostileTo(victim)) return Verdict.Friend; var w = NetGuns.Find(h.Weapon, sender); if (!w || Streaks.Owns(w) || world) return Verdict.Weapon;
            if (self) return Verdict.Good; var (harder, faster) = _g.Strength?.Invoke(sender, w) ?? (1f, 1f); if (h.Amount > ClaimCheck.Most(w, h.Type, h.Zone, h.Distance) * harder) return Verdict.Amount;
            // A gunship comes from further away than a place on the wire can say (64 m), and is too large to be anywhere else. For everybody else:
            // where the victim was in the moment the shooter saw, and a little before and after: clocks and curves are never quite the same.
            var wide = h.Type == DamageType.Bullet ? 0f : 0.8f; var speed = victim.Velocity.magnitude; var there = victim is AirTarget; if (victim.IsUndead) wide += 0.35f; moment = System.Math.Clamp(moment, now - 1.0, now);
            for (var k = 0; k < 3 && !there; k++) { var known = _g.Poses.WhereWas(victim, moment + (k == 0 ? 0 : k == 1 ? -0.08 : 0.08), out var feet); there = ClaimCheck.On(h.Point, known ? feet : victim.transform.position, speed, known ? wide : wide + 2.5f); } if (!there) return Verdict.Place;
            if (!_pace.TryGetValue(from, out var pace)) _pace[from] = pace = new ShotPace(); return pace.Allow(h.Weapon, h.Shot, ClaimCheck.Pace(w, h.Type) / faster, ClaimCheck.Hits(w, h.Type), now) ? Verdict.Good : Verdict.Rate;
        }

        // ---------------------------------------------------------------- host: this is what happened
        void Damaged(DamageEvent e)
        {
            if (!e.Victim || e.Victim.NetId == 0) return; if (_open) _after.Add(new Waits { Kind = e.Killed ? Told.HurtToDeath : Told.Hurt, Victim = e.Victim, Info = e.Info, Left = e.Victim.Health }); else SendHurt(e.Victim, e.Info, e.Victim.Health, e.Killed); if (e.Info.Attacker is NetActor) Stabbed(e.Info);
        }
        void Killed(KillInfo k) { if (!k.Victim || k.Victim.NetId == 0) return; _died[k.Victim.NetId] = _bus.Clock; if (_open) _after.Add(new Waits { Kind = Told.Died, Victim = k.Victim, Death = k }); else SendDied(k); }
        void SendHurt(Actor victim, in DamageInfo info, float left, bool killed) { if (!victim) return; var w = _bus.Begin(NetMsg.Hurt); NetHit.Of(victim, info).Write(w); _bus.Send(w.Float(left).Bool(killed), Lane.Sure); }
        void SendDied(in KillInfo k) { if (!k.Victim) return; var h = NetHit.Of(k.Victim, k.Final); h.Attacker = k.Killer ? k.Killer.NetId : (ushort)0; var w = _bus.Begin(NetMsg.Died); h.Write(w); _bus.Send(w.UShort(k.Assister ? k.Assister.NetId : 0), Lane.Sure); }

        // ---------------------------------------------------------------- guest: the host's word
        void OnHurt(byte from, NetReader r)
        {
            if (!NetHit.Read(r, out var h)) return; var left = r.Float(); var killed = r.Bool(); if (r.Bad) return; var v = _g.Find(h.Victim); if (!v || !v.IsAlive) return; var by = _g.Find(h.Attacker); var info = h.Info(by, v);
            var seen = false; var kill = false; if (by && by.IsLocalPlayer) for (var i = 0; i < _shown.Count; i++) if (_shown[i].Shot == h.Shot && _shown[i].Victim == v) { var s = _shown[i]; _shown.RemoveAt(i); seen = true; kill = s.Kill; var t = Time.unscaledTime - s.At; Count.Words++; Count.WordSum += t; Count.WordWorst = Mathf.Max(Count.WordWorst, t); break; }
            if (kill && !killed) Count.WrongKill++; if (_bus.CatchingUp) { if (!killed) v.MirrorHealth(left, v.MaxHealth); return; }
            if (!seen || killed && !kill) { v.MirrorHealth(left + h.Amount, v.MaxHealth); v.MirrorDamage(info, killed); } if (!killed) v.MirrorHealth(left, v.MaxHealth); if (!by || !by.IsLocalPlayer) Stabbed(info);
        }
        void OnDied(byte from, NetReader r)
        {
            if (!NetHit.Read(r, out var h)) return; var helper = r.UShort(); if (r.Bad) return; var v = _g.Find(h.Victim); if (!v) return; for (var i = _shown.Count - 1; i >= 0; i--) if (_shown[i].Victim == v) _shown.RemoveAt(i);
            var by = _g.Find(h.Attacker); v.MirrorDeath(new KillInfo { Victim = v, Killer = by, Assister = _g.Find(helper), Final = h.Info(by, v), Time = Time.time });
        }
        /// <summary>A knife somebody else holds: on the Mac that holds it the arm does this by itself.</summary>
        static void Stabbed(in DamageInfo i) { if (i.Type != DamageType.Melee) return; Services.Audio.PlayAt(Cues.MeleeHit, i.Point); Services.Vfx.Stab(i.Point, -i.Direction); }
    }
}
