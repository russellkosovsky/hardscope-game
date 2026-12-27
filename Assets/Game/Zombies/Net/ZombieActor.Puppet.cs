using UnityEngine;

namespace Hardscope
{
    /// <summary>On a guest: the body of one of the undead that thinks on the host's Mac. NetZombies puts it where it is and tells it what to show. It decides one thing: whether its blow reaches the player of this Mac.</summary>
    public partial class ZombieActor
    {
        /// <summary>Only the body; the will is on another Mac.</summary>
        public bool Puppet { get; private set; }
        /// <summary>What it looks like comes from this number.</summary>
        public int Seed { get; private set; }
        /// <summary>Host: which of the ways in it took.</summary>
        internal byte WayIn;
        /// <summary>Metres a second, as the feet show it.</summary>
        internal float ShownSpeed => _shownPace * _natural;
        internal int PuppetFlags => (int)Gait | (Crawling ? 8 : 0) | (_burning ? 16 : 0) | (_frosted ? 32 : 0) | (Inside ? 64 : 0);
        NetZombies Net => _mode.Wire as NetZombies;
        Actor _meant; bool _fallen; float _fallenAt; int _feltShot; float _feltAt;

        /// <summary>A piece comes off, here and with the friends. False: it was gone already.</summary>
        bool Off(HitZone zone, in DamageInfo d) { if (!Visual.Dismember(zone, d)) return false; _mode.Wire?.Lost(this, zone, d); return true; }

        internal void BeginPuppet(ZmSpawnPoint p, float health, float left, UndeadGait gait, int seed, Vector3 at, float yaw, bool fresh)
        {
            Lure = null; Extra = false; Prey = _mode.Me; ResetHealth(health); Invulnerable = Ashes = false; Visual.Revive(); Visual.Randomize(Seed = seed, _mode.Numbers.Clothes(p?.Zone ?? "")); Inside = Crawling = _burning = _frosted = false; Visual.SetBurning(false);
            Puppet = true; _fallen = false; _pitch = Random.Range(0.86f, 1.14f); _plate = Kind == UndeadKind.Brute ? 1f : 0f; _nextFlinch = _hitAt = _shownPace = _steadyAt = _chilledUntil = 0f; _meant = null; _velocity = Vector3.zero; _frame = seed; StuckFor = 0f; var now = BornAt = Time.time; _nextVoice = now + Random.Range(0.5f, 4f); _agent.enabled = false;
            Fit(Kind == UndeadKind.Hound ? 0.95f : Kind == UndeadKind.Brute ? 2.3f : Kind == UndeadKind.Detail ? 1.95f : 1.75f, Kind == UndeadKind.Brute ? 0.5f : Kind == UndeadKind.Hound ? 0.4f : Kind is UndeadKind.Detail or UndeadKind.Burster ? 0.34f : 0.27f); _body.enabled = true; SetGait(gait); Place(at, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward);
            State = Mind.Hunting; if (left < health) MirrorHealth(left, health); Window = p?.Window; if (!fresh || p == null || p.Window || p.Only != 0) return;
            if (Kind == UndeadKind.Hound) { Services.Vfx.Play("zm/hound_spawn", at, Quaternion.identity); GameEvents.RaiseMoment(WorldMoment.HoundStrike, at); Services.Audio.PlayAt(Cues.ZmArc, at, 1f, 0.7f); Services.Audio.PlayAt(Cues.ZmHound, at, 1f, _pitch); return; }
            if (p.Breach) { Visual.Through = p.Breach.Through; if (Kind != UndeadKind.Brute || p.Breach.Through != SurfaceType.Dirt) p.Breach.Open(); } State = Mind.Rising; _until = now + Visual.PlayRise() - 0.35f;
            if (Kind == UndeadKind.Brute) { Services.Vfx.Play("zm/rise", p.At.position, Quaternion.identity, null, 1.8f); Services.Audio.PlayAt(Cues.ZmBruteRoar, BodyCenter, 1f, _pitch, transform); }
        }

        /// <summary>Here it is in this frame.</summary>
        internal void PuppetAt(in NetActor.Pose p, int flags, float dt, float now)
        {
            // It fell because this player's shot must have killed it. The host says so within a moment; if not, it was wrong, and it stands again.
            if (_fallen) { if (now - _fallenAt < 1f) return; _fallen = false; Visual.Revive(); _body.enabled = true; State = Mind.Hunting; Net?.Rose(); }
            transform.SetPositionAndRotation(p.At, Quaternion.LookRotation(p.Aim)); _velocity = p.Velocity; Inside = (flags & 64) != 0; if (Inside) Window = null; var gait = (UndeadGait)Mathf.Min(flags & 7, (int)UndeadGait.Crawl);
            if ((flags & 8) != 0 && !Crawling) { Crawling = true; Fit(0.6f, 0.27f); SetGait(UndeadGait.Crawl); Visual.PlayFall(); _hitAt = 0f; } else if (gait != Gait && !Crawling) SetGait(gait);
            if ((flags & 16) != 0 != _burning) Visual.SetBurning(_burning = !_burning); if ((flags & 32) != 0 != _frosted) Visual.SetFrost(_frosted = !_frosted);
            Show(new Vector2(p.Velocity.x, p.Velocity.z).magnitude, dt); if (State is Mind.Rising or Mind.Attacking && now >= _until) State = Mind.Hunting; if (_hitAt > 0f && now >= _hitAt) { _hitAt = 0f; Judge(now); } if (!Special) Speak(now);
        }

        internal void PuppetDoes(ZmDeed deed, ZmPerson at, float now)
        {
            if (_fallen) return;
            switch (deed)
            {
                case ZmDeed.Swing: State = Mind.Attacking; Prey = at ?? _mode.Me; _hitAt = now + Mathf.Max(Visual.PlayAttack(), Kind == UndeadKind.Detail ? ZmRules.DetailWarn : 0f); _until = _hitAt + 0.45f; _meant = at?.Actor; Say(Kind == UndeadKind.Brute ? Cues.ZmBruteRoar : Kind == UndeadKind.Hound ? Cues.ZmHound : Cues.ZmAttack, now, 1f); break;
                case ZmDeed.Tear: Visual.PlayTearBoard(); break;
                case ZmDeed.Climb: if (Window) Visual.PlayClimb(Window.SillFor(this), Window.transform.forward, Window.Thick, transform.position.y, Window.FloorInside); else Visual.PlayClimb(); break;
                case ZmDeed.Swell: case ZmDeed.BreatheIn: case ZmDeed.Scream: case ZmDeed.Choke: Visual.Act(deed switch { ZmDeed.Swell => UndeadAct.Swell, ZmDeed.BreatheIn => UndeadAct.BreatheIn, ZmDeed.Scream => UndeadAct.Scream, _ => UndeadAct.Choke }, 1f); break;
                case ZmDeed.Stagger: _hitAt = 0f; State = Mind.Hunting; break;
            }
        }
        internal void PuppetLoses(HitZone zone, Vector3 way) => Visual.Dismember(zone, new DamageInfo { Type = DamageType.Bullet, Zone = zone, Point = BodyCenter, Direction = way, Normal = -way, Force = 60f });

        /// <summary>Metres from where it stands on this Mac to this person, less what its arms reach. Below 0: within reach.</summary>
        internal float OverReach(Actor hero) { var to = hero.transform.position - transform.position; to.y = 0f; return to.magnitude - (Kind == UndeadKind.Hound ? Bite + Jaws : _hitReach) - _mode.HeroPerch; }
        /// <summary>The hand comes down: the same question as in Attack and at the window, but asked where its victim plays.</summary>
        void Judge(float now)
        {
            var hero = _mode.Hero; if (!_meant || _meant != hero || Kind == UndeadKind.Hound) return; var to = hero.transform.position - transform.position; var dy = Mathf.Abs(to.y); to.y = 0f; var d = to.magnitude; var perch = _mode.HeroPerch; var over = OverReach(hero);
            var lands = _mode.HeroUp && (Window ? Window.InReach(hero) : over < 0f && dy < 1.7f + perch && Vector3.Dot(transform.forward, to) > (Kind == UndeadKind.Detail ? 0.75f : 0.45f) * d && CanTouch(hero)) && _director.TakeStrike(now); Net?.Judged(lands, over); if (lands) Strike(_mode.Me);
            if (Kind == UndeadKind.Brute) { Services.Vfx.Shake(transform.position, 0.9f, 14f); Services.Audio.PlayAt(Cues.ZmBruteStep, transform.position, 1f, 0.8f); }
        }
        /// <summary>A hound had this player in its jaws on the host's Mac. It counts unless here it was plainly somewhere else.</summary>
        internal void PuppetBites(Actor hero, float now) { var over = OverReach(hero); var lands = _mode.HeroUp && over < 0.5f && CanTouch(hero); Net?.Judged(lands, over); if (lands) Strike(_mode.Me); }

        public override float Foresee(in DamageInfo d)
        {
            var a = d.Amount; if (!Puppet || Kind == UndeadKind.Detail) return Puppet ? 0f : a; if (d.Weapon) a *= _mode.Against(d.Weapon, _mode.Me); if (d.Type == DamageType.Melee) a = Mathf.Max(a, 150f); return d.Zone == HitZone.Head && d.Type == DamageType.Bullet ? a * (_plate > 0f ? 0.45f : ZmRules.HeadMul) : a;
        }
        void PuppetHurt(in DamageInfo d, bool killed)
        {
            if (_fallen) return;
            var now = Time.time; if (!_fallen && d.Attacker && d.Attacker.IsLocalPlayer && d.ShotId != 0 && d.ShotId != _feltShot) { _feltShot = d.ShotId; _feltAt = now; }
            if (killed && Visual && d.Attacker && d.Attacker.IsLocalPlayer && d.Type is DamageType.Bullet or DamageType.Melee && Kind != UndeadKind.Burster) { _fallen = true; _fallenAt = now; _hitAt = 0f; Net?.Foreseen(); Fall(new KillInfo { Victim = this, Killer = d.Attacker, Final = d, Time = now }); return; }
            if (now >= _nextFlinch) { _nextFlinch = now + 0.12f; Visual.PlayHit(d); } if (_director.TakeVoice(now, 0.2f)) Services.Audio.PlayAt(Kind == UndeadKind.Hound ? Cues.ZmHound : Cues.ZmPain, EyePosition, 0.8f, _pitch, transform);
        }
        void PuppetDied(in KillInfo k)
        {
            var d = k.Final; _hitAt = 0f; Window = null; Ashes = (d.Flags & ShotFlags.Ash) != 0; ClearAt = Time.time + (Ashes ? 4.5f : 8f); if (!_fallen && d.Attacker && d.Attacker.IsLocalPlayer && d.ShotId != 0 && d.ShotId == _feltShot) Net?.Fell(Time.time - _feltAt);
            if (!_fallen) Fall(k); _fallen = false; _director.OnDeath(this);
        }
        /// <summary>What is seen and heard of a death.</summary>
        void Fall(in KillInfo k)
        {
            Quiet(); _body.enabled = false; State = Mind.Dead; var d = k.Final; if (Kind is not (UndeadKind.Brute or UndeadKind.Hound) && d.Zone == HitZone.Head && d.Type == DamageType.Bullet) Visual.Dismember(HitZone.Head, d);
            var fall = k; if (Kind == UndeadKind.Burster && !Ashes) Visual.Act(UndeadAct.Burst, 0f); else if (Kind is not (UndeadKind.Brute or UndeadKind.Hound) && Near(d) > 0.3f) { Shred(d); if (d.Zone != HitZone.Head) fall.Final.Zone = HitZone.Chest; }
            Visual.Die(fall); Services.Audio.PlayAt(Kind == UndeadKind.Brute ? Cues.ZmBruteRoar : Kind == UndeadKind.Hound ? Cues.ZmHound : Cues.ZmDeath, EyePosition, 1f, Kind is UndeadKind.Walker or UndeadKind.Wailer ? _pitch : _pitch * 0.75f);
        }
    }
}
