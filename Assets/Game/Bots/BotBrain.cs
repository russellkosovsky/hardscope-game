using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    public enum Goal { Patrol, Investigate, Chase, Flank, Hold, Perch, Objective, Retreat, Evade, Fight }

    /// <summary>
    /// What a bot is up to. A few times a second it weighs its options against what it believes (never against the truth) and its temperament;
    /// every frame it moves, looks and pulls the trigger to match.
    /// </summary>
    public class BotBrain
    {
        readonly BotActor _b;
        BotMotor Legs => _b.Motor; BotGun Gun => _b.Gun; BotAim Hands => _b.Aim; BotSenses Eyes => _b.Senses; BotSkill Skill => _b.Skill; BotPersona Self => _b.Persona; static BotWorld World => BotWorld.Instance;

        public Goal Goal { get; private set; }
        public Vector3 Destination { get; private set; }
        /// <summary>How far the body should raise the gun when not aiming down the sights.</summary>
        public float WeaponUp { get; private set; }
        float _think, _since, _until, _stay, _restless, _grenadeAt; Spot _spot; Contact _foe; bool _brave, _arrived; IObjective _objective;
        /// <summary>In a fight: both feet on one spot rather than taking a step.</summary>
        public bool Planted => _dance == Vector3.zero;
        /// <summary>A sniper at the place it chose to shoot from.</summary>
        public bool OnPerch => _perch != null && Gun.Def && Gun.Def.IsSniper && (_b.transform.position - _perch.Position).sqrMagnitude < 1f;
        // legs in a fight
        Vector3 _dance, _foot; float _danceUntil, _lowUntil, _footAt; Stance _low; int _side = 1;
        // trigger
        int _burst; float _burstAt, _scopeAt, _patienceAt; bool _quick, _aimHead;
        // sniping
        Spot _perch; float _perchUntil, _nextView; Vector3 _view;
        // eyes when nothing is happening
        Vector3 _look; float _glance, _glanceUntil, _nextGlance, _sweep; object _lookKey;
        readonly Vector3[] _visited = new Vector3[4]; int _visitedHead;

        public BotBrain(BotActor b) => _b = b;

        public void Reset()
        {
            Leave(); _perch = null; Goal = Goal.Patrol; _since = Time.time; _until = 0; _think = Time.time + Random.Range(0f, 0.2f); _grenadeAt = Time.time + Random.Range(3f, Skill.grenadeEvery); _restless = 0; _foe = null; _danceUntil = _lowUntil = _burstAt = _scopeAt = 0; _burst = 0; _arrived = false; _objective = null;
            _sweep = Random.value * 10f; _nextGlance = Time.time + 1f; WeaponUp = 0.4f; Destination = _b.transform.position; _lookKey = null; _look = _b.EyePosition + _b.transform.forward * 8f;
        }

        public void Tick(float now, float dt)
        {
            if (now >= _think) { _think = now + Random.Range(0.16f, 0.26f); Think(now); }
            _want = _look; _hz = 1.5f; _damp = 0.85f; _rate = 260f; _wander = 0.35f; Legs.WantStance = now < _lowUntil ? _low : Stance.Stand; Gun.WantAds = false; WeaponUp = 0.45f;
            var f = Eyes.Focus;
            switch (Goal)
            {
                case Goal.Fight when f != null: Fight(f, now); break;
                case Goal.Retreat: Retreat(f, now); break;
                case Goal.Evade: Evade(f, now); break;
                case Goal.Hold: case Goal.Perch: Hold(f, now); break;
                case Goal.Objective: PlayObjective(f, now); break;
                case Goal.Chase: case Goal.Investigate: case Goal.Flank: Hunt(f, now); break;
                default: Travel(f, now, Pace.Sprint); break;
            }
            Hands.Step(BotAim.ToAngles(_want - _b.EyePosition), _hz, _damp, _rate, _wander, Gun.Def ? Gun.Def.recoilRecovery : 14f, dt);
        }
        Vector3 _want; float _hz, _damp, _rate, _wander;

        /// <summary>Hit: the aim jumps, and a person changes what their feet are doing.</summary>
        public void OnHurt(in DamageInfo info)
        {
            var jolt = Mathf.Clamp(info.Amount / 45f, 0.2f, 1.2f) * Mathf.Lerp(1.3f, 0.6f, Skill.recoilControl); Hands.Flinch(new Vector2(Random.Range(-1f, 1f), Random.Range(0.2f, 1f)) * jolt * 3.5f);
            if (_b.Frozen) return; _danceUntil = 0f; _think = Mathf.Min(_think, Time.time + Skill.reaction * 0.4f); if (Legs.Sprinting && Random.value < Skill.slide) Legs.Slide(); else if (Random.value < Skill.jumpShot * 0.6f) Legs.Jump();
        }

        // ================================================================ deciding
        void Think(float now)
        {
            var f = Eyes.Focus; ManageWeapon(f, now);
            if (Grenade(now, out var bang)) { if (Goal != Goal.Evade) Begin(Goal.Evade, now); Destination = AwayFrom(bang, 8f); _until = now + 1.1f; return; }
            if (Goal == Goal.Evade && now < _until) return;

            var fighting = f != null && now >= f.AwareAt && (f.Visible || now - f.LastSeen < 0.7f);
            if (fighting)
            {
                if (_foe != f) { _foe = f; NewFight(f, now); }
                var hurt = f.Actor is not AirTarget && _b.Health < _b.MaxHealth * 0.45f && now - _b.LastDamageTime < 2.5f || Gun.Mag == 0 && Gun.Reloading;
                if (Goal == Goal.Retreat) { if (now < _until && (hurt || _b.Health < 70f)) return; }
                else if (hurt && !_brave && FindCover(f, 11f, out var safe)) { Begin(Goal.Retreat, now); Destination = safe; _until = now + 5f; return; }
                if (Goal != Goal.Fight) Begin(Goal.Fight, now);
                return;
            }
            if (Goal == Goal.Retreat && now < _until && (_b.Health < 85f || Gun.Reloading)) return;
            if (_foe != null && !_foe.Known(now, Skill.memory)) _foe = null;
            if (f != null && f.Actor is AirTarget) f = null;
            Consider(f, now);
            TryGrenade(f, now);
        }

        void Consider(Contact f, float now)
        {
            var best = Goal.Patrol; var top = 0.32f + 0.15f * Self.Push + Noise(); var busy = _until > now && !_done;
            void Weigh(Goal g, float s) { if (s <= 0) return; s += Noise(); if (g == Goal && !_done) s += busy ? 0.3f : 0.1f; if (s > top) { top = s; best = g; } }
            if (Goal == Goal.Patrol && !_done) top += 0.1f;
            if (f != null)
            {
                var fresh = 1f - (now - f.LastInfo) / Skill.memory; var d = Vector3.Distance(_b.transform.position, f.Position); var near = Mathf.InverseLerp(55f, 15f, d); var sniper = Gun.Def && Gun.Def.IsSniper ? 0.25f : 1f;
                if (f.Blur < 1.6f) Weigh(Goal.Chase, (0.35f + 0.65f * Self.Push) * fresh * Mathf.Lerp(0.5f, 1f, near) * sniper);
                Weigh(Goal.Investigate, (0.3f + 0.45f * Self.Push) * fresh * Mathf.Lerp(0.45f, 1f, near) * sniper); if (d is > 12f and < 50f) Weigh(Goal.Flank, 0.95f * Self.Flank * fresh);
                if (d < 40f && now > _restless) Weigh(Goal.Hold, (0.25f + 0.6f * Self.Patience) * fresh * (sniper < 1f ? 0.5f : 1f));
            }
            if (Match.Current is { Objectives: { Count: > 0 } }) Weigh(Goal.Objective, 0.35f + 0.5f * Self.Objective + (Helping() ? 0.3f : 0f));
            if (now > _restless) { if (Gun.Def && Gun.Def.IsSniper && World.Overlooks.Count > 0) Weigh(Goal.Perch, 0.85f); else if (World.Covers.Count > 0) Weigh(Goal.Hold, 0.15f + 0.4f * Self.Patience); }
            if (best != Goal || _done) Begin(best, now);
        }
        static float Noise() => Random.Range(-0.06f, 0.06f);
        bool _done;

        void Leave() { if (_spot != null && _spot.User == _b) { _spot.User = null; _spot.UsedAt = Time.time; } _spot = null; }
        void Begin(Goal g, float now)
        {
            var was = Goal; Goal = g; _since = now; _until = 0; _done = _arrived = false; if (g is not (Goal.Fight or Goal.Retreat)) Leave();
            var f = Eyes.Focus; if (f != null && f.Actor is AirTarget && g != Goal.Fight) f = null;
            switch (g)
            {
                case Goal.Patrol: Destination = PickPatrol(now); break;
                case Goal.Investigate: Destination = f.Position; _until = now + 9f; break;
                case Goal.Chase: Destination = Ground(f.Position + f.Heading * 0.9f, f.Position); _until = now + 7f; break;
                case Goal.Flank: if (!PickFlank(f, out var side)) { Goal = Goal.Investigate; side = f.Position; } Destination = side; _until = now + 12f; break;
                case Goal.Hold: _spot = PickSpot(World.Covers, f, 26f); if (_spot == null) { _restless = now + 6f; Begin(Goal.Patrol, now); return; } Claim(now, 4f, 12f); break;
                case Goal.Perch:
                    // Back to the same place after a shot or two; a sniper who moves after every fight spends the match walking.
                    if (_perch != null && now < _perchUntil && _perch.FreeFor(_b) && _b.Health > 50f && (_b.transform.position - _perch.Position).sqrMagnitude < 100f) { _spot = _perch; _spot.User = _b; Destination = _spot.Position; _stay = Mathf.Max(4f, _perchUntil - now); _until = _perchUntil; break; }
                    _spot = PickSpot(World.Overlooks, f, 80f); if (_spot == null) { _restless = now + 6f; Begin(Goal.Patrol, now); return; } Claim(now, 14f, 32f); _perch = _spot; _perchUntil = _until + 14f; break;
                case Goal.Objective: _objective = PickObjective(); if (_objective == null) { Begin(Goal.Patrol, now); return; } var r = Random.insideUnitCircle * 2.2f; Destination = Ground(_objective.Position + new Vector3(r.x, 0, r.y), _objective.Position); _until = now + 8f; break;
                case Goal.Fight: if (was != Goal.Retreat) { _danceUntil = 0; } break;
            }
        }
        /// <summary>Reserves the spot and decides how long to stay once there. Until then the bot is on its way and not easily talked out of it.</summary>
        void Claim(float now, float min, float max) { _spot.User = _b; Destination = _spot.Position; _stay = Mathf.Lerp(min, max, Self.Patience * Random.Range(0.6f, 1.2f)); _until = now + _stay + Vector3.Distance(_b.transform.position, Destination) / 3f; }

        void NewFight(Contact f, float now)
        {
            _brave = Random.value < 0.2f + 0.55f * Self.Push; _aimHead = Random.value < Skill.headshots; _quick = Random.value < Skill.quickscope; _burst = 0; _burstAt = 0; _scopeAt = now; _patienceAt = now + Random.Range(1f, 1.8f); _danceUntil = 0;
            var d = Vector3.Distance(_b.transform.position, f.Position); if (Legs.Sprinting && d < 20f && Random.value < Skill.slide) Legs.Slide();
        }

        // ================================================================ fighting
        void Fight(Contact f, float now)
        {
            var d = Gun.Def; var aware = f.Aware(now); var to = f.Position - _b.transform.position; var height = to.y; to.y = 0; var dist = to.magnitude;
            AimAt(f, now, dist); WeaponUp = 1f;
            if (!d || d.weaponClass == WeaponClass.Melee) { Legs.GoTo(f.Position, Pace.Sprint, 0.6f); if (dist < 2.3f && aware) Gun.Melee(now); return; }
            if (d.IsSniper)
            {
                // An enemy seen on the last steps to the perch is shot at from the perch, not from the open floor beside it.
                var settled = dist > 16f && _perch != null && (_b.transform.position - _perch.Position).sqrMagnitude < 9f && _perch.FreeFor(_b);
                if (!settled || OnPerch || Goal != Goal.Fight || !Legs.GoTo(_perch.Position, Pace.Run, 0.45f)) Dance(f, to, dist, now, settled ? 0.12f : Gun.Ads > 0.3f ? 0.35f : 1f);
                if (f.Actor.IsPerson) Warn(f, now, dist); Snipe(f, dist, aware, now); return;
            }
            Gun.WantAds = dist > (d.weaponClass switch { WeaponClass.Shotgun => 9f, WeaponClass.Smg => 5.5f, WeaponClass.Pistol => 6f, _ => 7f }); Dance(f, to, dist, now, 1f);
            if (dist < 1.9f && Mathf.Abs(height) < 1.2f && aware && Gun.Mag * d.DamageAt(0) < f.Actor.Health) Gun.Melee(now);
            // Fingers do not stop the instant a target slips behind a corner, but nobody who steps back out is hit before the bot has seen them again.
            if (aware || now - f.LastSeen < 0.15f + 0.3f * Skill.aggression && now >= f.AwareAt && !BotSenses.Clear(_b.EyePosition, f.Actor.BodyCenter) && !BotSenses.Clear(_b.EyePosition, f.Actor.EyePosition)) Shoot(f, d, dist, now);
        }

        void AimAt(Contact f, float now, float dist)
        {
            Key(f); var then = now - Skill.latency; Vector3 feet, v; float eye;
            if (f.Visible || now - f.LastSeen < 0.25f) { f.Track.At(then, out feet, out eye); v = f.Track.Velocity(then); feet += v * Skill.latency; }
            else { feet = f.Position + Vector3.ClampMagnitude(f.Heading, 5f) * 0.12f; eye = 1.62f; v = Vector3.zero; }
            var head = f.Head && (!f.Chest || _aimHead && (dist < 25f || v.sqrMagnitude < 2f)); _want = feet + Vector3.up * (head ? eye + 0.03f : f.Chest || !f.Visible ? eye * 0.78f : eye * 0.45f);

            var line = (_want - _b.EyePosition).normalized; var across = Vector3.ProjectOnPlane(v - Legs.Velocity * 0.4f, line).magnitude / Mathf.Max(3f, dist) * Mathf.Rad2Deg; var own = Legs.Velocity.magnitude;
            var err = (Skill.aimError + Skill.trackingError * across) * (1f + 0.05f * own) * (Legs.Grounded ? 1f : 1.5f) * (Legs.Stance == Stance.Stand ? 1f : 0.85f) * (1f + 0.7f * Eyes.Stress) * Mathf.Lerp(1.6f, 1f, (now - f.AwareAt) / 0.7f) * BotAim.Sight(Gun.Def, Gun.Ads, dist);
            _hz = Skill.aimFrequency; _damp = Skill.aimDamping; _rate = Skill.maxTurnRate; _wander = err;
        }

        /// <summary>Somebody the bot has only just seen is standing in the line of fire. A person would not have reacted to them yet, so neither does the gun.</summary>
        bool Surprised(float now)
        {
            foreach (var c in Eyes.Contacts) if (c.Visible && now - c.VisibleSince < Skill.firstDamage && c.Actor && Vector3.Angle(Hands.Direction, c.Actor.BodyCenter - _b.EyePosition) < 2f + Gun.SpreadDegrees + 40f / Mathf.Max(1f, Vector3.Distance(_b.transform.position, c.Actor.transform.position))) return true;
            return false;
        }

        void Shoot(Contact f, WeaponDef d, float dist, float now)
        {
            if (now - f.VisibleSince < Skill.firstDamage || Gun.WantAds && Gun.Ads < d.accurateAt || !Gun.CanFire(now) || Surprised(now)) return;
            if (_burst <= 0)
            {
                if (now < _burstAt) return;
                _burst = Random.Range(d.botBurst.x, d.botBurst.y + 1); if (dist < 9f) _burst *= 2; else if (dist > d.botRange.y) _burst = Mathf.Max(1, _burst / 2);
            }
            if (Hands.Offset > Mathf.Atan(0.4f / Mathf.Max(1f, dist)) * Mathf.Rad2Deg + 0.4f) return;
            Gun.Fire(now); if (--_burst <= 0) _burstAt = now + (dist < 8f ? 0.05f : Random.Range(Skill.burstPause.x, Skill.burstPause.y) * Mathf.Lerp(0.7f, 1.5f, dist / 50f));
        }
        void Snipe(Contact f, float dist, bool aware, float now)
        {
            var d = Gun.Def; var off = BotAim.Delta(Hands.Angles, BotAim.ToAngles(_want - _b.EyePosition)); var body = Mathf.Atan(0.24f / Mathf.Max(1f, dist)) * Mathf.Rad2Deg;
            var ready = now >= _burstAt && Gun.Mag > 0 && !Gun.Reloading;
            // Quickscopers drag the gun onto the target first and only then raise the scope; patient ones stay in it.
            Gun.WantAds = aware && (ready || !_quick) && (Gun.Ads > 0.05f || now >= _scopeAt && off.magnitude < 9f + body);
            if (!aware || !Gun.CanFire(now) || now < _burstAt || now - f.VisibleSince < Skill.firstDamage || Surprised(now)) return;
            if (_beside && f.Actor.IsPerson) { if (Gun.Ads >= d.accurateAt && Past(f, dist)) { Gun.Fire(now); f.Missed = now; After(now); } return; }
            if (dist < 4.5f && Gun.Ads < 0.2f && Skill.quickscope > 0.5f && Hands.Offset < 3f) { Gun.Fire(now); After(now); return; } // no time to scope
            if (Gun.Ads < d.accurateAt) return;
            var slack = now > _patienceAt ? 2.4f : Mathf.Lerp(1.7f, 1.05f, Skill.quickscope);
            if (Mathf.Abs(off.x) > body * slack || Mathf.Abs(off.y) > body * slack * 2.2f) return;
            Gun.Fire(now); After(now);
        }
        /// <summary>
        /// Nobody at the keyboard is shot by a sniper out of nowhere. Until they could see the glint of the scope for a moment, or have had a bullet go past, the bot aims beside them: near enough to see the tracer and hear the crack.
        /// </summary>
        void Warn(Contact f, float now, float dist)
        {
            var to = _b.EyePosition - f.Actor.EyePosition; if (f.Visible && (dist < 15f || ScopeGlint.At(_b, f.Actor.EyePosition) > 0.5f) && Vector3.Angle(f.Actor.AimDirection, to) < 40f) f.GlintSeen += Time.deltaTime; else if (now - f.LastSeen > 6f) f.GlintSeen = 0f;
            _beside = f.GlintSeen < Mathf.Lerp(0.75f, 0.3f, Skill.quickscope) && now - f.Missed > 8f && dist > 5f; if (_beside) _want += Vector3.Cross(Vector3.up, -to).normalized * (_side * 0.85f);
        }
        bool _beside;
        /// <summary>Would the bullet pass clear of the body, but close?</summary>
        bool Past(Contact f, float dist) { var a = Mathf.Abs(BotAim.Delta(BotAim.ToAngles(Hands.Direction), BotAim.ToAngles(f.Actor.BodyCenter - _b.EyePosition)).x) * Mathf.Deg2Rad * dist; return a is > 0.5f and < 1.8f; }
        void After(float now) { _burstAt = now + Mathf.Max(Gun.Def.rechamberTime, Gun.Def.ShotInterval) * 0.92f + Random.Range(Skill.sniperPause.x, Skill.sniperPause.y); _scopeAt = _burstAt; _patienceAt = _burstAt + Random.Range(0.9f, 1.6f); _danceUntil = 0; _quick = Random.value < Skill.quickscope; }

        /// <summary>Footwork: side to side at odd intervals, closing or backing off to suit the weapon, now and then a jump, a crouch or a drop.</summary>
        void Dance(Contact f, Vector3 to, float dist, float now, float amount)
        {
            // The dice below do not know how long it has been standing here. In the open one or two bursts from the same spot are enough, then it has to take a step; behind cover there is no hurry.
            var me = _b.transform.position; if ((me - _foot).sqrMagnitude > 0.4f) { _foot = me; _footAt = now; }
            var rooted = amount > 0.2f && now - _footAt > Rooted; if (rooted && !BotSenses.Clear(f.Actor.EyePosition, _b.BodyCenter)) { rooted = false; _footAt = now - Rooted * 0.6f; } if (rooted) _lowUntil = 0f;
            if (Legs.Blocked || (rooted ? _dance == Vector3.zero : now >= _danceUntil))
            {
                var range = Gun.Def.botRange; var close = dist > range.y ? 0.9f : dist < range.x ? -0.75f : (Self.Push - 0.5f) * 0.7f; if (!f.Visible) close = Mathf.Max(close, 0.6f * Self.Push);
                var fwd = to.normalized; if (!rooted && Random.value < 0.68f) _side = -_side; var still = !rooted && Random.value > Skill.strafe && Eyes.Stress < 0.3f;
                _dance = !still ? Way(fwd, close) : Mathf.Abs(close) > 0.3f && Room(fwd * Mathf.Sign(close)) >= Stride ? fwd * Mathf.Sign(close) : Vector3.zero;
                _danceUntil = now + (rooted ? 0.6f : Random.Range(Skill.strafeTime.x, Skill.strafeTime.y) * Mathf.Lerp(0.8f, 1.4f, dist / 45f));
                if (!rooted && f.Aware(now) && now > _lowUntil + 1.2f && Legs.Grounded)
                {
                    var r = Random.value;
                    if (dist is > 4f and < 26f && r < Skill.jumpShot * 0.45f) Legs.Jump();
                    else if (dist is > 5f and < 22f && r < (Skill.jumpShot + Skill.dropShot) * 0.45f) { _low = Stance.Prone; _lowUntil = now + Random.Range(0.8f, 1.6f); }
                    else if (dist > 16f && _dance == Vector3.zero) { _low = Stance.Crouch; _lowUntil = now + Random.Range(0.6f, 1.4f); }
                }
            }
            Legs.Pace = Pace.Run; Legs.Steer(_dance * Mathf.Max(amount * Skill.strafeSpeed, rooted ? 0.8f : 0f)); // with a heavy gun at the eye half speed is a crawl
        }
        const float Rooted = 1.2f, Stride = 1.3f;
        static readonly Vector2[] Steps = { new(1, 1), new(-1, 1), new(1, 0), new(-1, 0), new(0, 1), new(1, -1), new(-1, -1), new(0, -1) };
        /// <summary>The way to step: to one side or the other, leaning toward or away from the enemy as asked. Where both are walled off any other way that is open, and in a niche the one with the most room.</summary>
        Vector3 Way(Vector3 fwd, float close)
        {
            var right = Vector3.Cross(Vector3.up, fwd) * _side; var best = Vector3.zero; var most = 0.4f;
            for (var i = -2; i < Steps.Length; i++)
            {
                var way = (i < 0 ? right * (i == -2 ? 1 : -1) + fwd * close : right * Steps[i].x + fwd * (Steps[i].y * (close < 0f ? -1f : 1f))).normalized;
                var room = Room(way); if (room > most) { most = room; best = way; } if (room >= Stride) break;
            }
            if (Vector3.Dot(best, right) < 0f) _side = -_side; return best;
        }
        /// <summary>Metres of walkable floor that way, a stride at most.</summary>
        float Room(Vector3 way) => NavMesh.Raycast(_b.transform.position, _b.transform.position + way * Stride, out var h, NavMesh.AllAreas) ? h.distance : Stride;

        // ================================================================ getting out of trouble
        void Retreat(Contact f, float now)
        {
            var there = !Legs.GoTo(Destination, Pace.Sprint, 0.5f) || Legs.Arrived;
            if (f != null && f.Visible && f.Aware(now))
            {
                // Shoot while backing off if it is only a few steps; otherwise turn and run.
                if (there || Legs.Remaining < 4.5f) { Fight(f, now); if (!there) { Legs.Steer(Vector3.zero); Legs.GoTo(Destination, Pace.Run); } if (there && now - _since > 0.6f) { _brave = true; _until = 0; } return; }
            }
            if (!there) { LookAhead(now, 5f); return; }
            Legs.WantStance = Stance.Crouch; if (Gun.MagFraction < 0.75f) Gun.Reload();
            Watch(f != null ? f.Position : Destination + _b.transform.forward * 5f, 1f); WeaponUp = 0.8f;
        }
        void Evade(Contact f, float now) { Legs.GoTo(Destination, Pace.Sprint, 0.4f); if (f != null && f.Aware(now) && !Legs.Sprinting) { Fight(f, now); Legs.Steer(Vector3.zero); } else LookAhead(now, 4f); if (now - _since < 0.15f && Random.value < Skill.slide) Legs.Slide(); }

        /// <summary>An armed grenade is lying or landing close by, and this bot noticed.</summary>
        bool Grenade(float now, out Vector3 at)
        {
            at = default; var live = Throwables.Live; if (live.Count == 0 || now - _threw < 1.2f) return false;
            for (var i = 0; i < live.Count; i++)
            {
                if (!live[i]) continue; var p = live[i].position; if ((p - _b.transform.position).sqrMagnitude > 42f || !BotSenses.Clear(_b.EyePosition, p + Vector3.up * 0.2f)) continue;
                at = p; return Random.value < 0.25f + Skill.aggression * 0.7f;
            }
            return false;
        }
        float _threw = -9f;
        /// <summary>Straight away from there if there is room, else ever more to the side; out of a corner the longest way there is.</summary>
        Vector3 AwayFrom(Vector3 p, float metres)
        {
            var me = _b.transform.position; var d = me - p; d.y = 0; d = d.sqrMagnitude < 0.1f ? -_b.transform.forward : d.normalized; var best = me; var most = 0f;
            for (var a = 0; a < 9 && most < metres * 0.6f; a++) { var way = Quaternion.Euler(0, (a + 1) / 2 * (a % 2 == 0 ? 40 : -40), 0) * d; var free = NavMesh.Raycast(me, me + way * metres, out var h, NavMesh.AllAreas) ? Mathf.Min(h.distance, metres) : metres; if (free > most) { most = free; best = me + way * free; } }
            return best;
        }

        /// <summary>The nearest place the enemy cannot see, from marked cover and a ring of probes.</summary>
        bool FindCover(Contact f, float reach, out Vector3 spot)
        {
            var me = _b.transform.position; var threat = f.Position + Vector3.up * 1.6f; var best = float.MaxValue; spot = me;
            foreach (var c in World.Covers) { var d = Vector3.Distance(me, c.Position); if (d < reach && d < best && c.FreeFor(_b) && !BotSenses.Clear(threat, c.Position + Vector3.up)) { best = d; spot = c.Position; } }
            for (var r = 0; r < 3; r++)
                for (var k = 0; k < 9; k++)
                {
                    var dir = Quaternion.Euler(0, k * 40 + r * 13, 0) * Vector3.forward; var p = me + dir * (2.5f + r * 3f); if (NavMesh.Raycast(me, p, out var h, NavMesh.AllAreas)) { if (h.distance < 1.2f) continue; p = h.position; }
                    var d = Vector3.Distance(me, p) + Mathf.Max(0f, Vector3.Dot(dir, (f.Position - me).normalized)) * 5f; if (d < best && !BotSenses.Clear(threat, p + Vector3.up)) { best = d; spot = p; }
                }
            return best < reach + 3f;
        }

        // ================================================================ hunting, holding, objectives
        void Travel(Contact f, float now, Pace pace)
        {
            if (!Legs.GoTo(Destination, pace, 1.2f) && Legs.Failed) { _done = true; _restless = Mathf.Max(_restless, now + 3f); }
            else if (Legs.Arrived && !_arrived) { _arrived = true; _visited[_visitedHead = (_visitedHead + 1) % 4] = Destination; _done = true; }
            LookAhead(now, 7f);
        }
        void Hunt(Contact f, float now)
        {
            if (f == null) { _done = true; Travel(null, now, Pace.Run); return; }
            if (Goal != Goal.Flank && (f.Position - Destination).sqrMagnitude > 9f) Destination = Ground(f.Position + f.Heading * 0.6f, f.Position);
            var d = Vector3.Distance(_b.transform.position, f.Position); var close = d < 13f; var careful = Self.Patience > 0.5f || _b.Health < 60f;
            if (!Legs.GoTo(Destination, close && careful ? Pace.Walk : close ? Pace.Run : Pace.Sprint, 1f)) { _done = true; f.LastInfo -= 2f; }
            if (Legs.Arrived) { if (Goal == Goal.Flank) _done = true; else if (!_arrived) { _arrived = true; _until = now + Random.Range(0.6f, 1.6f); } else if (now > _until) { _done = true; f.LastInfo = -99f; } }
            if (Legs.Sprinting || Goal == Goal.Flank && !close) { LookAhead(now, 6f); return; }
            // Weapon up, eyes on the place the enemy should appear.
            if (_arrived) LookAround(now); else { Watch(BotSenses.Clear(_b.EyePosition, f.Position + Vector3.up * 1.4f) || d < 5f ? Legs.Ahead(6f) : Blend(f.Position, Legs.Ahead(5f), d), 1f); }
            WeaponUp = 1f; Gun.WantAds = careful && close && !_arrived;
        }
        static Vector3 Blend(Vector3 enemy, Vector3 path, float d) => Vector3.Lerp(path, enemy, Mathf.InverseLerp(14f, 5f, d) * 0.6f + 0.2f);

        void Hold(Contact f, float now)
        {
            if (!Legs.GoTo(Destination, Pace.Sprint, 0.45f)) { _done = true; _restless = now + 6f; return; }
            if (!Legs.Arrived) { LookAhead(now, 6f); return; }
            if (!_arrived) { _arrived = true; _until = now + _stay; _low = BotSenses.Clear(Destination + Vector3.up * 1.05f, Destination + Vector3.up * 1.05f + _spot.Forward * 5f) && Random.value < 0.6f ? Stance.Crouch : Stance.Stand; }
            Legs.WantStance = _low; var far = Goal == Goal.Perch;
            if (f != null && now - f.LastInfo < 4f) Watch(f.Position, 1f);
            else if (far && _spot.Views.Count > 0) { Key(_spot); if (now > _nextView) { _nextView = now + Random.Range(1f, 2.2f); _view = PickView(); } _want = _view; _hz = 1.6f; }
            else { Key(_spot); _want = _b.EyePosition + Quaternion.Euler(0, Mathf.Sin(now * 0.55f + _sweep) * (far ? 14f : 26f), 0) * _spot.Forward * 20f; _hz = 1f; }
            WeaponUp = 1f; Gun.WantAds = far ? Mathf.PerlinNoise(now * 0.12f, _sweep) > 0.42f : Mathf.PerlinNoise(now * 0.15f, _sweep) > 0.6f; if (now > _until) { _done = true; _restless = now + (far ? 1f : Mathf.Lerp(14f, 4f, Self.Patience)); } // snipers go from perch to perch
        }

        /// <summary>From a perch, look at the places where people walk, first where the enemy should be.</summary>
        Vector3 PickView()
        {
            var best = _spot.Position + _spot.Forward * 20f; var top = float.MinValue; var known = World.Front(_b.Team, out var front) || World.LastFight(out front);
            foreach (var v in _spot.Views) { var s = Random.Range(0f, 0.7f) + (known ? 1f - Vector3.Distance(v, front) / 30f : 0f) + 0.3f * Mathf.Min(1f, World.HeatAt(v, 9f)); if (s > top) { top = s; best = v; } }
            return best + Vector3.up * 1.3f;
        }

        void PlayObjective(Contact f, float now)
        {
            var mine = _objective.Owner == _b.Team && _objective.Capturing == Team.None; var ok = Legs.GoTo(Destination, Pace.Sprint, 0.8f); if (!ok) { _done = true; return; }
            if (!Legs.Arrived) { LookAhead(now, 7f); if (mine && now - _since > 3f) _done = true; return; }
            LookAround(now); WeaponUp = 0.9f; Legs.WantStance = Self.Patience > 0.35f ? Stance.Crouch : Stance.Stand;
            if (mine) { if (!_arrived) { _arrived = true; _until = now + Random.Range(1f, 5f) * Self.Patience; } if (now > _until) _done = true; } else _until = now + 1f;
        }
        /// <summary>A friend is taking a flag close by and could use a second or third pair of boots.</summary>
        bool Helping() { var list = Match.Current.Objectives; for (var i = 0; i < list.Count; i++) { var o = list[i]; if (o.Owner != _b.Team && o.Capturing == _b.Team && (o.Position - _b.transform.position).sqrMagnitude < 900f && World.FriendsAt(_b, o.Position, 5f) < 3) return true; } return false; }
        IObjective PickObjective()
        {
            var list = Match.Current?.Objectives; if (list == null) return null; IObjective best = null; var top = float.MinValue; var me = _b.transform.position;
            for (var i = 0; i < list.Count; i++)
            {
                var o = list[i]; var s = -Vector3.Distance(me, o.Position) / 45f + Random.Range(0f, 0.35f); var pals = World.FriendsAt(_b, o.Position, 5f);
                // People live about four seconds on an enemy's flag; alone it takes six to turn one, three together need three: go with friends. A flag of our own needs no crowd.
                if (o.Owner != _b.Team) s += 0.9f + 0.25f * Mathf.Min(pals, 2) - 0.4f * Mathf.Max(0, pals - 2); else s += (o.Capturing != Team.None ? 1.1f : Self.Patience < 0.6f ? -0.7f : 0f) - 0.4f * pals;
                if (s > top) { top = s; best = o; }
            }
            return best;
        }

        // ================================================================ places
        /// <summary>Somewhere worth being: toward the enemy for the eager, where the noise is, not where a friend is already going, not where it has just been.</summary>
        Vector3 PickPatrol(float now)
        {
            var me = _b.transform.position; var best = me; var top = float.MinValue; var hot = World.LastFight(out var fight); var known = World.Front(_b.Team, out var front);
            foreach (var l in World.Lanes)
            {
                var d = Vector3.Distance(me, l.Position); if (d < 7f) continue; var s = Random.Range(0f, 0.8f) - Mathf.Abs(d - 24f) / 40f - World.FriendsAt(_b, l.Position, 6f) * 0.35f;
                if (known) s += (1f - Vector3.Distance(l.Position, front) / 60f) * (0.3f + 0.9f * Self.Push); if (hot) s += (1f - Vector3.Distance(l.Position, fight) / 50f) * 0.5f * Self.Push;
                foreach (var v in _visited) if ((v - l.Position).sqrMagnitude < 9f) s -= 0.9f;
                if (s > top) { top = s; best = l.Position; }
            }
            var j = Random.insideUnitCircle * 1.5f; return Ground(best + new Vector3(j.x, 0, j.y), best);
        }
        bool PickFlank(Contact f, out Vector3 side)
        {
            var me = _b.transform.position; var line = f.Position - me; line.y = 0; var across = Vector3.Cross(Vector3.up, line.normalized); side = default; var top = float.MinValue;
            foreach (var l in World.Lanes)
            {
                var o = l.Position - f.Position; o.y = 0; var d = o.magnitude; if (d is < 6f or > 24f) continue; var lateral = Mathf.Abs(Vector3.Dot(o.normalized, across)); if (Vector3.Dot(l.Position - me, line.normalized) < 2f) continue;
                var s = lateral + Random.Range(0f, 0.4f) - (l.Position - me).magnitude / 70f + (BotSenses.Clear(f.Position + Vector3.up * 1.6f, l.Position + Vector3.up) ? -0.3f : 0.2f); if (s > top) { top = s; side = l.Position; }
            }
            return top > 0.35f;
        }
        Spot PickSpot(System.Collections.Generic.List<Spot> list, Contact f, float reach)
        {
            Spot best = null; var top = float.MinValue; var me = _b.transform.position; var known = World.Front(_b.Team, out var front); if (f != null) { front = f.Position; known = true; }
            foreach (var s in list)
            {
                var d = Vector3.Distance(me, s.Position); if (d > reach || !s.FreeFor(_b)) continue; var v = Random.Range(0f, 0.5f) - d / (list == World.Overlooks ? 34f : 50f) - World.HeatAt(s.Position, 6f) * 0.5f - World.FriendsAt(_b, s.Position, 4.5f) * 0.9f - (Time.time - s.UsedAt < 15f ? 0.6f : 0f);
                if (known) { var to = front - s.Position; to.y = 0; v += Vector3.Dot(to.normalized, s.Forward) * 0.8f; if (to.magnitude < 8f) v -= 0.6f; }
                if (s.Views.Count > 0) { var n = 0; foreach (var o in s.Views) if (!known || (o - front).sqrMagnitude < 700f) n++; v += Mathf.Min(1f, n / 5f) * 0.9f; }
                if (v > top) { top = v; best = s; }
            }
            return best;
        }
        static Vector3 Ground(Vector3 p, Vector3 fallback) => NavMesh.SamplePosition(p, out var h, 2f, NavMesh.AllAreas) ? h.position : fallback;

        // ================================================================ kit
        void ManageWeapon(Contact f, float now)
        {
            var d = Gun.Def; if (!d) return; var aware = f != null && f.Aware(now); var dist = f != null ? Vector3.Distance(_b.transform.position, f.Position) : 99f; var quiet = !aware && (f == null || now - f.LastSeen > Mathf.Lerp(2.2f, 1f, Self.Push));
            if (Gun.Reloading) { if (aware && Gun.ReloadLeft > 0.5f) { if (Gun.Mag > d.magSize / 5) Gun.CancelReload(); else if (dist < 20f && Gun.Slots == 2) Gun.Swap(1 - Gun.Current); } return; }
            if (Gun.Mag == 0) { if (aware && dist < 20f && Gun.Slots == 2 && Gun.Current == 0) Gun.Swap(1); else Gun.Reload(); return; }
            if (Gun.Current == 1 && quiet) { Gun.Swap(0); return; }
            if (d.IsSniper && Gun.Current == 0 && aware && dist < 7f && Skill.quickscope < Random.value && Gun.Slots == 2 && !Gun.Other.IsSniper) { Gun.Swap(1); return; }
            if (quiet && Gun.MagFraction < 0.5f) Gun.Reload();
        }

        void TryGrenade(Contact f, float now)
        {
            if (now < _grenadeAt || f == null || f.Visible || f.Blur > 3f) return; var age = now - f.LastInfo; var d = Vector3.Distance(_b.transform.position, f.Position); if (age is < 0.5f or > 4f || d is < 9f or > 30f) return;
            var lethal = Gun.CanThrow(true) && (Random.value < 0.75f || !Gun.CanThrow(false)); if (!lethal && !Gun.CanThrow(false)) return; var high = !BotSenses.Clear(_b.EyePosition, f.Position + Vector3.up * 1.5f);
            if (Gun.Throw(lethal, f.Position + Vector3.up * 0.1f, high)) { _threw = now; _grenadeAt = now + Skill.grenadeEvery * Random.Range(0.7f, 1.3f); } else _grenadeAt = now + 1.5f;
        }

        // ================================================================ eyes
        void Key(object k) { if (_lookKey == k) return; _lookKey = k; Hands.NewTarget(); }
        void LookAhead(float now, float metres)
        {
            Key(Legs); var p = Legs.Ahead(metres) + Vector3.up * 1.45f; WeaponUp = 0.35f;
            if (Legs.Sprinting) { _hz = 1.8f; _rate = 320f; _want = Legs.Ahead(3.5f) + Vector3.up * 1.4f; Far(); return; }
            if (now > _nextGlance) { _glance = Random.Range(25f, 60f) * (Random.value < 0.5f ? -1 : 1); _glanceUntil = now + Random.Range(0.35f, 0.8f); _nextGlance = _glanceUntil + Random.Range(0.8f, 3f); }
            var dir = p - _b.EyePosition; if (now < _glanceUntil) dir = Quaternion.Euler(0, _glance, 0) * dir; _want = _b.EyePosition + dir; Far();
        }
        /// <summary>Keeps a look target from ending up under the bot's own nose.</summary>
        void Far() { var d = _want - _b.EyePosition; d.y = Mathf.Clamp(d.y, -1.5f, 2.5f); if (new Vector2(d.x, d.z).sqrMagnitude < 1f) d = _b.transform.forward * 4f; _want = _b.EyePosition + d; }
        void LookAround(float now) { Key(this); if (now > _nextGlance) { _glance = Random.Range(-140f, 140f); _nextGlance = now + Random.Range(0.6f, 1.6f); _look = _b.EyePosition + Quaternion.Euler(0, _glance, 0) * _b.transform.forward * 8f; } _want = _look; _hz = 1.4f; Far(); }
        void Watch(Vector3 feet, float quickness) { Key(Eyes); _want = feet + Vector3.up * 1.4f; _hz = Mathf.Min(Skill.aimFrequency, 2.6f) * quickness; _damp = 0.8f; _rate = Skill.maxTurnRate * 0.7f; _wander = 0.5f; Far(); }

        public override string ToString() => $"{_b.DisplayName} {Self.Style} {Goal} hp {_b.Health:0} {(Gun.Def ? Gun.Def.id : "-")} {Gun.Mag} foe {(Eyes.Focus != null && Eyes.Focus.Actor ? Eyes.Focus.Actor.DisplayName : "-")} at {_b.transform.position} to {Destination}";
    }
}
