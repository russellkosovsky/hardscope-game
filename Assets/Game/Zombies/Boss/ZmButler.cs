using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// THE BUTLER fences. His silver tray takes what comes from the front, until enough lead has hit it: then it is knocked aside and he is open. He opens himself to strike, to ring for waiters, and longest of all when he throws the tray, until it is back in his hand.
    /// Below half he glides at you before he strikes, throws twice and rings more often.
    /// The second time he has two trays: the other one comes from behind his back, to where the first one made you go. From the third time on waiters bring him wine below half: each glass heals him, until they are shot.
    /// </summary>
    public class ZmButler : ZmBoss
    {
        const int Swipe = 1, Slam = 2, Throw = 3, Bell = 4, Knocked = 5; const float Glass = 0.04f, TrayBears = 0.065f, SlamReach = 3.6f; static readonly float[] Half = { 0.5f };
        struct Waiter { public ZombieActor Who; public GameObject Shine; } readonly Waiter[] _waiters = new Waiter[2]; ZmWaiters _staff;
        ZmTray _tray, _other; float _bears = 1f, _hitAt, _throwAt, _bellAt, _otherAt; bool _guard; int _again;

        public override float[] Marks => Half;
        public override float Shield => _guard && State is Mind.Fighting or Mind.Waiting or Mind.Entering ? Mathf.Max(0.02f, _bears) : 0f;
        /// <summary>The tray is up and before him.</summary>
        public bool Guarding => _guard;
        public ZmTray Tray => _tray; public ZmWaiters Staff => _staff;
        /// <summary>For tests: somebody on the way with wine, and glasses drunk.</summary>
        public ZombieActor Bearer { get { foreach (var w in _waiters) if (w.Who && w.Who.IsAlive) return w.Who; return null; } } public int Glasses { get; private set; }
        bool Flying => _tray && (_tray.Out || _other.Out || _otherAt > 0f);
        protected override string EnterCue => WhCues.ButlerComes; protected override string PartCue => WhCues.ButlerPart; protected override string DeathCue => WhCues.ButlerDeath; protected override string VoiceCue => WhCues.ButlerVoice; protected override string StepCue => WhCues.ButlerStep; protected override string ComesWith => "boss/soot";
        protected override (float, float) Enters => (2f, 2.9f); protected override bool Answers => true;
        bool Late => Part > 1; protected override ZmHarm With => Doing == Slam ? ZmHarm.Slam : ZmHarm.Hand;

        protected override void Ready()
        {
            if (_staff == null) { _staff = new ZmWaiters(Mode); _staff.Came += Came; } _staff.Clear(); if (!_tray) { _tray = ZmTray.Create(this, Visual.Part("tray"), Mode.WorldRoot); _other = ZmTray.Create(this, Visual.Part("tray"), Mode.WorldRoot, true); } _tray.Home(); _other.Rest(); _otherAt = 0f; Mode.Undead.LureStruck -= Served; Mode.Undead.LureStruck += Served; _bears = 1f; _again = 0; Speed = Late ? 3.2f : 2.4f; Turn = 150f; Stop = 2.1f; Guard(true); _throwAt = Time.time + 3f; _bellAt = Time.time + 9f;
        }
        void Guard(bool up) { if (_guard && !up) Services.Audio.PlayAt(WhCues.ButlerOpen, BodyCenter, 0.7f, 1f, transform); _guard = up; Visual.SetStance(up ? "guard" : "open"); _tray.Raise(up); }
        protected override void OnPart() { Speed = 3.2f; _bears = 1f; _bellAt = Time.time + 2.5f; }
        protected override void OnGone() { if (_tray) { if (Slain) _tray.LetFall(); _tray.Rest(); _other.Rest(); } _otherAt = 0f; if (Mode && Mode.Undead != null) { Mode.Undead.LureStruck -= Served; Mode.Undead.Unlure(transform); } _staff?.Clear(); for (var i = 0; i < _waiters.Length; i++) Dismiss(ref _waiters[i]); }
        protected override void Cancel() { base.Cancel(); _again = 0; _otherAt = 0f; if (_tray && !_tray.Out) Guard(true); }

        protected override void Always(float dt, float now)
        {
            _tray.Tick(dt, now); _other.Tick(dt, now); _staff.Tick(now); if (_otherAt > 0f && now >= _otherAt) { _otherAt = 0f; Services.Audio.PlayAt(WhCues.TrayThrow, BodyCenter, 1f, 1.12f); _other.Fly(Hero.transform.position + Vector3.up * 1.25f, 17f); }
            for (var i = 0; i < _waiters.Length; i++) if (_waiters[i].Who && (!_waiters[i].Who.IsAlive || _waiters[i].Who.Lure != transform)) Dismiss(ref _waiters[i]);
            if (_guard && now > _hitAt + 3f) _bears = Mathf.Min(1f, _bears + 0.12f * dt);
            if (Doing == 0 && !_guard && !Flying) { if (_bears <= 0f) _bears = 1f; Guard(true); }
        }

        protected override void Choose(float now)
        {
            if (Flying) return; var quick = Late ? 0.88f : 1f;
            if (now >= _bellAt && (Far > 3.5f || now > _bellAt + 5f)) { _bellAt = now + (Late ? 17f : 24f); Guard(false); Warn(Bell, "bell", 1.2f, 1.5f, 0.4f, null); _staff.Prepare(transform.position); }
            else if (Far is > 4f and < 17f && Sees && now >= _throwAt) { _again = Late ? 1 : 0; Hurl(quick); }
            else if (Mathf.Abs(Hero.transform.position.y - transform.position.y) < 1.8f + Mode.HeroPerch && Sees && Far < 2.9f + Mode.HeroPerch) { if (Late && Random.value < 0.4f) Warn(Slam, "slam", 1f, 1.1f, 0.9f, WhCues.ButlerWarn); else Warn(Swipe, "swipe", 0.8f * quick, 0.95f, Late ? 0.6f : 0.85f, WhCues.ButlerWarn); }
            else if (Late && Sees && Far is > 2.9f and < 6f) Warn(Swipe, "swipe", 0.95f, 0.95f, 0.8f, WhCues.ButlerWarn);
        }
        void Hurl(float quick) { _throwAt = Time.time + (Late ? 6.5f : 7.5f); Guard(false); _tray.Glint(); Warn(Throw, "throw", 0.9f * quick, 0.9f, 0.9f, WhCues.ButlerWarn); }

        protected override void During(float dt, float now)
        {
            var left = FallsAt - now; if (Doing == Knocked) return;
            if (!Fallen) { if (left > 0.3f) Face(To, dt, 1.3f); if (Doing is Swipe or Slam && left < 0.35f && _guard) Guard(false); }
            // Glides in while the arm goes back, and stands still for the last third of a second: whoever sees him come has time to step aside.
            if (Doing == Swipe && !Fallen && Late && left > 0.3f && Far > 2.1f) Glide(To.normalized * (Mathf.Min(5.5f, (Far - 1.9f) / Mathf.Max(0.1f, left - 0.3f)) * dt), dt);
            if (Doing == Throw && Fallen && Flying) Longer(now + 0.45f);
        }

        protected override void Falls(float now)
        {
            switch (Doing)
            {
                case Swipe: Services.Audio.PlayAt(WhCues.ButlerBlow, BodyCenter); Strike(2.95f, 62f, BossRules.Blow); break;
                case Slam: Services.Audio.PlayAt(WhCues.ButlerSlam, transform.position); Services.Vfx.Play("boss/slam", transform.position + transform.forward * 1.1f, transform.rotation); Services.Vfx.Shake(transform.position, 0.9f, 16f); Strike(SlamReach, 180f, BossRules.Blow); break;
                case Bell: Services.Audio.PlayAt(WhCues.ButlerBell, EyePosition, 1f, 1f, transform); Services.Vfx.Play("boss/bell", EyePosition + transform.forward * 0.5f, transform.rotation); Visual.Flare(1.2f); if (Visit > 2 && Late) Wine(now); else _staff.Ring(transform.position, Late ? 3 : 2, false, now); break;
                case Throw: Services.Audio.PlayAt(WhCues.TrayThrow, BodyCenter); _tray.Fly(Hero.transform.position + Vector3.up * 1.25f, Late ? 17f : 15f); if (Visit > 1) _otherAt = now + 0.45f; break;
            }
        }

        /// <summary>The tray is back in his hand.</summary>
        internal void Caught() { if (Flying) return; Services.Audio.PlayAt(WhCues.TrayCatch, BodyCenter); if (State != Mind.Fighting) { Guard(true); return; } if (_again > 0 && Doing == Throw && Sees && Mode.HeroUp) { _again--; Hurl(0.88f); } else Visual.PlayAct("catch", 0.3f); }

        // ---- Wine ----

        /// <summary>One waiter for each empty place, with a glass that glows red: he goes to the Butler, not to you.</summary>
        void Wine(float now) { var n = 0; foreach (var w in _waiters) if (!w.Who) n++; if (n > 0) _staff.Ring(transform.position, n, true, now); }
        void Came(ZombieActor z, bool wine)
        {
            if (!wine) return; for (var i = 0; i < _waiters.Length; i++) { if (_waiters[i].Who) continue; z.Lure = transform; _waiters[i] = new Waiter { Who = z, Shine = Services.Vfx.Play("boss/wine", z.EyePosition, Quaternion.identity, z.transform) }; return; }
        }
        void Served(ZombieActor z, Transform lure) { if (lure != transform || State != Mind.Fighting) return; Glasses++; Mend(Glass); Services.Vfx.Play("boss/drinks", BodyCenter, Quaternion.identity, transform); Services.Audio.PlayAt("wh/butler_drinks", EyePosition, 1f, 1f, transform); }
        static void Dismiss(ref Waiter w) { if (w.Shine) { w.Shine.transform.SetParent(null); w.Shine.SetActive(false); } w = default; }

        /// <summary>From the front the tray stands before him, from head to knee. Blasts and lightning go round it.</summary>
        protected override bool Guards(in DamageInfo d, float amount, ref SurfaceType skin)
        {
            if (!_guard || d.Type is DamageType.Explosion or DamageType.Electric || (d.Flags & ShotFlags.Ash) != 0) return false; var from = -d.Direction; from.y = 0f; if (Vector3.Dot(from.normalized, transform.forward) < 0.34f) return false;
            skin = SurfaceType.Metal; _bears -= Mathf.Min(amount / (MaxHealth * TrayBears), 0.34f); var now = Time.time; if (now > _hitAt + 0.07f) { Services.Audio.PlayAt(WhCues.TrayBlock, d.Point); Services.Vfx.Play("boss/tray_hit", d.Point, Quaternion.LookRotation(d.Normal == Vector3.zero ? transform.forward : d.Normal)); _tray.Rattle(); } _hitAt = now;
            if (_bears <= 0f && State == Mind.Fighting) { Reel(Knocked, "reel", 3.6f); Guard(false); _tray.Knocked(); Services.Audio.PlayAt(WhCues.TrayKnocked, d.Point); }
            return true;
        }

        public override bool Threatens(Vector3 p) => _tray && (_tray.Threatens(p) || _other.Threatens(p)) || !Fallen && Doing switch { Swipe => Covers(p, 3.4f, 70f), Slam => Covers(p, SlamReach + 0.4f, 180f), Throw => FallsAt - Time.time < 0.5f && Covers(p, 20f, 9f), _ => false };
    }
}
