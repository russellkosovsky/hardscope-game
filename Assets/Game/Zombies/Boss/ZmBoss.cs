using System;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace Hardscope
{
    /// <summary>
    /// A boss: walks, warns, strikes, changes at the marks of its health, waits while the hero is down, and never loses sight of them for good. What it can do is written in ZmButler, ZmGardener and ZmGeneral; ZmBosses calls it in and ticks it.
    /// A move is announced by Warn (its body, a sound), falls after the seconds given there (Falls), and is over a moment later. Moves for UndeadVisual.PlayAct: enter, reel, bow; butler: swipe, slam, throw, catch, bell; gardener: shears, roots, furrow; general: slash, lunge, brand, plant, slam, douse, burnout.
    /// </summary>
    public abstract class ZmBoss : Actor
    {
        public enum Mind { Entering, Fighting, Waiting, Changing, Leaving, Away, Dead }

        public UndeadKind Kind { get; private set; }
        public UndeadVisual Visual { get; private set; }
        public Mind State { get; private set; }
        /// <summary>1 until the first mark, then 2, then 3.</summary>
        public int Part { get; private set; } = 1;
        public event Action<ZmBoss> PartChanged;
        /// <summary>Once for every visit: it is dead, was taken away, or the night is over.</summary>
        public event Action<ZmBoss> Gone;
        public bool Slain { get; private set; }
        /// <summary>The first, second or third time he comes by himself: each time he knows one thing more.</summary>
        public int Visit { get; private set; } = 1;
        /// <summary>The floor where it fell.</summary>
        public Vector3 Fell { get; private set; }
        /// <summary>How much of what protects it is left; 0 = open.</summary>
        public abstract float Shield { get; }
        /// <summary>Shares of its health where it changes, from high to low.</summary>
        public abstract float[] Marks { get; }
        /// <summary>For tests: how often it had to come up elsewhere because there was no way, the longest time without a way, a blow or a step, blows that landed.</summary>
        public int Moved { get; private set; } public string WhyMoved { get; private set; } public float LongestIdle { get; private set; } public int BlowsLanded { get; private set; }
        /// <summary>The move it is in, 0 for none, and when that falls.</summary>
        public int Doing { get; private set; } public float FallsAt { get; private set; }

        protected ZombiesMode Mode; protected Actor Hero => Mode.Hero;
        protected NavMeshAgent Agent; protected float Speed = 2f, Turn = 160f, Stop = 2f; protected bool Fallen;
        /// <summary>Flat way to the hero, its length, and whether nothing solid is between.</summary>
        protected Vector3 To; protected float Far; protected bool Sees;
        CapsuleCollider _body; NavMeshPath _path; string _warnCue; float _warnAt, _swingAt = -1f, _swing = 0.7f, _overAt, _next, _until, _nextPath, _unreached, _lost, _flood, _over, _nextVoice, _idle, _pace, _shotTaken, _stride, _clearAt; int _shot, _paid; SurfaceType _skin = SurfaceType.Flesh; bool _gone, _due, _jogs, _lies, _owes; float _diedAt; static float _mercy; (float start, float rate) _bears; Vector3 _velocity, _was, _spot; Quaternion _spotTurn;

        public override bool IsUndead => true;
        public override Vector3 EyePosition => Visual.Head ? Visual.Head.position : transform.position + Vector3.up * 2.1f;
        public override Vector3 AimDirection => transform.forward;
        public override Vector3 Velocity => _velocity;
        public override Vector3 BodyCenter => transform.position + Vector3.up * 1.4f;
        public override SurfaceType Skin => _skin;
        /// <summary>Nothing hurts it now: it comes, it changes, it is not here.</summary>
        public bool Proof => State != Mind.Fighting && State != Mind.Waiting || _due;

        // ---- What each of them says about itself ----
        protected abstract string EnterCue { get; } protected abstract string PartCue { get; } protected abstract string DeathCue { get; } protected abstract string VoiceCue { get; } protected abstract string StepCue { get; }
        /// <summary>The effect it steps out of.</summary>
        protected abstract string ComesWith { get; }
        /// <summary>What the body plays when it comes and when it changes: until the moment that matters, and until it can walk again.</summary>
        protected abstract (float hit, float whole) Enters { get; } protected virtual (string act, float hit, float whole) Changes => ("reel", 0.4f, 3.2f);
        /// <summary>It stands ready again: guard up, nothing in hand but its own.</summary>
        protected abstract void Ready();
        /// <summary>Nothing under way and rested: begin a move with Warn, or leave it.</summary>
        protected abstract void Choose(float now);
        /// <summary>Every tick while a move is under way, before and after it falls.</summary>
        protected virtual void During(float dt, float now) { }
        /// <summary>The move falls.</summary>
        protected abstract void Falls(float now);
        /// <summary>Every tick, whatever it does.</summary>
        protected virtual void Always(float dt, float now) { }
        protected virtual void OnPart() { }
        protected virtual void OnGone() { }
        /// <summary>Does the boss's guard take this? Then say what it is made of; the damage is gone.</summary>
        protected virtual bool Guards(in DamageInfo d, float amount, ref SurfaceType skin) => false;
        protected virtual float Weakness(in DamageInfo d) => 1f;
        /// <summary>Can it do something to somebody it cannot walk to? Then it need not come up elsewhere so soon.</summary>
        protected abstract bool Answers { get; }
        /// <summary>Would somebody who stands here be hit by what is under way? For hands in tests.</summary>
        public virtual bool Threatens(Vector3 p) => false;

        // ---- Coming ----

        public void Setup(ZombiesMode mode, UndeadKind kind, UndeadVisual visual)
        {
            Mode = mode; Kind = kind; _bears = BossRules.Flood(kind); Visual = visual; Team = Team.Undead; DisplayName = "THE " + kind.ToString().ToUpperInvariant(); _path = new NavMeshPath(); foreach (var h in GetComponentsInChildren<Hitbox>(true)) h.Owner = this;
            _body = gameObject.AddComponent<CapsuleCollider>(); _body.height = 2.3f; _body.radius = 0.5f; _body.center = Vector3.up * 1.15f; var rb = gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            Agent = gameObject.AddComponent<NavMeshAgent>(); Agent.enabled = false; Agent.updateRotation = false; Agent.autoBraking = false; Agent.autoTraverseOffMeshLink = false; Agent.angularSpeed = 0f; Agent.stoppingDistance = 0f; Agent.acceleration = 14f; Agent.height = 2f; Agent.radius = 0.5f; Agent.avoidancePriority = 5; Agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
        }

        /// <summary>Enters here. health 0 = whole.</summary>
        public void Begin(Vector3 at, Quaternion facing, float full, float health, int visit)
        {
            if (_owes) Give(); _lies = false; _diedAt = 0f; Visit = Mathf.Max(1, visit); ResetHealth(full); if (health > 0f) Health = Mathf.Min(full, health); Invulnerable = false; Slain = _gone = _due = false; Part = 1; foreach (var m in Marks) if (Health <= m * MaxHealth + 0.5f) Part++;
            Visual.Revive(); Visual.Randomize(7); _mercy = 0f; _flood = _over = _unreached = _lost = _idle = _pace = LongestIdle = 0f; Doing = _shot = _paid = Moved = BlowsLanded = 0; _swingAt = -1f; _warnCue = null; _skin = SurfaceType.Flesh; _body.enabled = true;
            transform.SetPositionAndRotation(NavMesh.SamplePosition(at, out var h, 3f, NavMesh.AllAreas) ? h.position : at, Quaternion.Euler(0f, facing.eulerAngles.y, 0f)); _was = transform.position; Ready(); if (Part > 1) OnPart(); State = Mind.Entering; _until = Time.time + Enters.whole; if (!Visual.PlayAct("enter", Enters.hit)) Visual.PlayRise();
            Services.Vfx.Play(ComesWith, transform.position, transform.rotation); Services.Vfx.Shake(transform.position, 0.7f, 30f); Services.Audio.PlayAt(EnterCue, BodyCenter, 1f, 1f, transform);
        }

        void Stand()
        {
            State = Mind.Fighting; _next = Mathf.Max(_next, Time.time + 0.6f); if (!NavMesh.SamplePosition(transform.position, out var h, 3f, NavMesh.AllAreas)) return; transform.position = h.position; Agent.enabled = true; _nextPath = 0f;
        }

        // ---- Every tick ----

        public void Tick(float dt, float now)
        {
            var at = transform.position; _velocity = Agent.enabled ? Agent.velocity : Vector3.zero; To = Hero.transform.position - at; var up = To.y; To.y = 0f; Far = To.magnitude; Sees = Clear(1.6f, Hero.BodyCenter) || Clear(1.6f, Hero.EyePosition);
            _flood = Mathf.Max(0f, _flood - _bears.rate * dt); _over = Mathf.Max(0f, _over - _bears.rate * BossRules.Over * dt); if (_swingAt >= 0f && now >= _swingAt) { _swingAt = -1f; _swing = Mathf.Clamp(Visual.PlayAttack(), 0.2f, 0.9f); }
            if (_warnCue != null && now >= _warnAt) { Services.Audio.PlayAt(_warnCue, EyePosition, 1f, 1f, transform); _warnCue = null; }
            if (State != Mind.Dead) { Always(dt, now); if (State != Mind.Away) Visual.Watch(Hero.EyePosition); _stride += _velocity.magnitude * dt; if (_stride > 0.95f) { _stride = 0f; Services.Audio.PlayAt(StepCue, at); Services.Vfx.Shake(at, 0.1f, 10f); } }
            switch (State)
            {
                case Mind.Entering: Face(To, dt); Show(0f, dt); if (now >= _until) Stand(); break;
                case Mind.Changing: Halt(); Show(0f, dt); if (now >= _until) Stand(); break;
                case Mind.Waiting: Wait(dt, now); break;
                case Mind.Leaving: Show(0f, dt); if (now >= _until) { Visual.gameObject.SetActive(false); State = Mind.Away; _until = now + 0.9f; FindSpot(); Services.Vfx.Play(ComesWith, _spot, _spotTurn); Services.Audio.PlayAt(WhCues.BossAppear, _spot + Vector3.up); } break;
                case Mind.Away: if (now >= _until) Return(); break;
                case Mind.Dead: Ends(now - _diedAt); if (now >= _clearAt) gameObject.SetActive(false); break;
                case Mind.Fighting: Fight(dt, now, up); break;
            }
        }

        void Fight(float dt, float now, float up)
        {
            if (_due) { _due = false; Change(now); return; }
            if (!Mode.HeroUp) { Cancel(); State = Mind.Waiting; _until = now + 1.6f; Visual.PlayAct("bow", 0.6f); return; }
            if (Agent.enabled && Agent.isOnOffMeshLink) { Vanish(now, "a ledge"); return; }
            if (Doing != 0)
            {
                During(dt, now); if (Doing != 0 && !Fallen && now >= FallsAt) { Fallen = true; Falls(now); } if (now >= _overAt) { Doing = 0; _idle = 0f; } if (Agent.enabled) Show(_velocity.magnitude, dt); return;
            }
            if (now >= _next) { Choose(now); if (Doing != 0) { _idle = 0f; Halt(); return; } }
            Approach(dt, now, up); Lose(dt, now, up);
        }

        void Approach(float dt, float now, float up)
        {
            var near = Far < Stop + Mode.HeroPerch && Mathf.Abs(up) < 1.7f + Mode.HeroPerch && Sees; if (Agent.enabled) Agent.speed = near ? 0f : Speed; if (near) Halt(); if (now >= _nextPath && Agent.enabled) { _nextPath = now + (Far < 6f ? 0.15f : 0.4f); Agent.SetDestination(Ground()); }
            var v = _velocity; v.y = 0f; Face(near || Far < 7f && Sees || v.sqrMagnitude < 0.1f ? To : v, dt); Show(v.magnitude, dt);
        }

        /// <summary>The floor to go to. On something high the mode may still name one far away, where the hero last stood on the ground.</summary>
        Vector3 Ground() { var last = Mode.HeroGround; var at = Hero.transform.position; return (last - at).sqrMagnitude > 9f && NavMesh.SamplePosition(at, out var h, 4f, NavMesh.AllAreas) ? h.position : last; }

        /// <summary>No way to the hero, out of sight, or not a step further: then it comes up near them. A boss is never stuck and never shot from where it cannot answer.</summary>
        void Lose(float dt, float now, float up)
        {
            var moved = (transform.position - _was).sqrMagnitude > 0.5f; if (moved) _was = transform.position; var near = Far < Stop + 0.8f + Mode.HeroPerch && Sees; _idle = moved || near ? 0f : _idle + dt; LongestIdle = Mathf.Max(LongestIdle, _idle);
            var noWay = !Agent.enabled || !Agent.isOnNavMesh || !Agent.pathPending && Agent.pathStatus != NavMeshPathStatus.PathComplete || Mathf.Abs(up) > 1.7f + Mode.HeroPerch && Far < 2.5f || _idle > 1.5f; _unreached = noWay ? _unreached + dt : Mathf.Max(0f, _unreached - 2f * dt); _lost = Sees && Far < 26f ? 0f : _lost + dt;
            if (_unreached > (Answers && Sees ? 9f : 3.5f)) Vanish(now, _idle > 1.5f ? "not a step" : "no way"); else if (_lost > 6f) Vanish(now, "out of sight");
        }

        void Wait(float dt, float now)
        {
            if (_due) { _due = false; Change(now); return; }
            if (Mode.HeroUp && now >= _until) { State = Mind.Fighting; _next = now + 1.2f; _nextPath = 0f; return; }
            if (!Mode.HeroUp) _until = now + 1.6f; Face(To, dt); if (Far < 5.5f && Agent.enabled) { Halt(); Agent.Move(-To.normalized * (1.6f * dt)); Show(1.2f, dt); } else { Halt(); Show(0f, dt); }
        }

        void Change(float now)
        {
            Cancel(); Part++; State = Mind.Changing; _until = now + Changes.whole; _flood = 0f; Visual.PlayAct(Changes.act, Changes.hit); Services.Audio.PlayAt(PartCue, BodyCenter, 1f, 1f, transform); Services.Vfx.Shake(transform.position, 0.6f, 25f); OnPart(); PartChanged?.Invoke(this);
            // What stands around him is thrown back: room for everybody to breathe.
            foreach (var z in Mode.Undead.Alive) if ((z.transform.position - transform.position).sqrMagnitude < 36f) z.Stun(1.2f);
        }

        void Vanish(float now, string why) { Cancel(); Moved++; WhyMoved = why; State = Mind.Leaving; _until = now + 0.5f; Agent.enabled = false; _unreached = _lost = _idle = 0f; Services.Vfx.Play("boss/vanish", transform.position, transform.rotation); Services.Audio.PlayAt(WhCues.BossVanish, BodyCenter); }

        /// <summary>Floor that leads to the hero, 6 to 10 m away and where they look, so that nobody has it in the back.</summary>
        void FindSpot()
        {
            var hero = Ground(); var look = Hero.AimDirection; look.y = 0f; look = look.sqrMagnitude > 0.01f ? look.normalized : Vector3.forward; var best = float.MinValue; _spot = transform.position;
            for (var i = 0; i < 24; i++)
            {
                var way = Quaternion.AngleAxis(i * 30f, Vector3.up) * look; var far = i < 12 ? 8.5f : 6f; if (!NavMesh.SamplePosition(hero + way * far, out var h, 2f, NavMesh.AllAreas) || Mathf.Abs(h.position.y - hero.y) > 2.5f) continue;
                var d = Vector3.Distance(h.position, hero); if (d < 4.5f) continue; var leads = NavMesh.CalculatePath(h.position, hero, NavMesh.AllAreas, _path) && _path.status == NavMeshPathStatus.PathComplete;
                var score = (leads ? 100f : 0f) + (ZombieActor.Clear(h.position, 1.6f, Hero.BodyCenter) ? 40f : 0f) + Vector3.Dot(way, look) * 12f - Mathf.Abs(d - 8f); if (score > best) { best = score; _spot = h.position; }
            }
            var to = hero - _spot; to.y = 0f; _spotTurn = to.sqrMagnitude > 0.01f ? Quaternion.LookRotation(to) : transform.rotation;
        }
        void Return() { transform.SetPositionAndRotation(_spot, _spotTurn); _was = _spot; Visual.gameObject.SetActive(true); Visual.StopActions(); Ready(); _next = Time.time + 1.1f; Stand(); }

        // ---- Moves ----

        /// <summary>Begins a move: from now on it can be seen, after warn seconds it falls (its sound begins 0.7 s before), after seconds later it is over, and then he rests.</summary>
        protected void Warn(int move, string act, float warn, float after, float rest, string cue)
        {
            var now = Time.time; warn = Mathf.Max(BossRules.LeastWarning, warn); Doing = move; Fallen = false; FallsAt = now + warn; _overAt = FallsAt + after; _next = _overAt + rest; _swingAt = Visual.PlayAct(act, warn) ? -1f : FallsAt - _swing; _warnCue = cue; _warnAt = FallsAt - WhCues.BlowWarning;
        }
        /// <summary>For tests: he lets go and gives them so many seconds, as when somebody gets up again.</summary>
        public void Relent(float seconds) { if (State != Mind.Fighting) return; Cancel(); _next = Time.time + seconds; }
        protected void Longer(float until) { _overAt = Mathf.Max(_overAt, until); _next = Mathf.Max(_next, _overAt + 0.4f); }
        protected virtual void Cancel() { Doing = 0; _swingAt = -1f; _warnCue = null; Halt(); }
        /// <summary>Knocked out of whatever it was doing, for so long.</summary>
        protected void Reel(int move, string act, float seconds) { if (State != Mind.Fighting) return; Cancel(); Doing = move; Fallen = true; FallsAt = Time.time; _overAt = Time.time + seconds; _next = _overAt + 0.3f; Visual.PlayAct(act, 0.4f); }
        protected void Halt() { if (!Agent.enabled) return; Agent.speed = 0f; if (Agent.velocity.sqrMagnitude > 0.01f) Agent.velocity = Vector3.zero; }
        /// <summary>Carried by the move itself, but only where there is floor.</summary>
        protected void Glide(Vector3 step, float dt) { if (!Agent.enabled) return; Halt(); Agent.Move(step); if (dt > 0f) _velocity = step / dt; }
        protected void Face(Vector3 dir, float dt, float share = 1f) { dir.y = 0f; if (dir.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), Turn * share * dt); }
        protected bool Clear(float height, Vector3 to) => ZombieActor.Clear(transform.position, height, to);
        void Show(float speed, float dt) { _pace = Smooth.Damp(_pace, speed, 0.07f, dt); var walk = Visual.GaitSpeed(UndeadGait.Walk); _jogs = _pace > walk * (_jogs ? 1.3f : 1.45f); var g = _jogs ? UndeadGait.Jog : UndeadGait.Walk; Visual.SetGait(g, _pace / Mathf.Max(0.3f, Visual.GaitSpeed(g))); }

        /// <summary>Is this place in front of it, this near and this far off the middle?</summary>
        protected bool Covers(Vector3 p, float reach, float degrees)
        {
            var to = p - transform.position; var up = Mathf.Abs(to.y); to.y = 0f; var d = to.magnitude; return d < reach && up < 1.8f + Mode.HeroPerch && (d < 0.8f || Vector3.Dot(transform.forward, to) > Mathf.Cos(degrees * Mathf.Deg2Rad) * d);
        }
        protected bool Strike(float reach, float degrees, float amount, float force = 90f) => Covers(Hero.transform.position, reach + Mode.HeroPerch, degrees) && (Clear(1.2f, Hero.BodyCenter) || Clear(2f, Hero.BodyCenter)) && Hurt(amount, transform.position + Vector3.up, force);
        /// <summary>Gets some of it back, never more than he had at the last mark.</summary>
        protected void Mend(float share) { if (Proof || !IsAlive) return; var top = (Part > 1 ? Marks[Part - 2] : 1f) * MaxHealth; Health = Mathf.Min(top, Health + share * MaxHealth); }
        /// <summary>What it strikes with now, for the line that tells somebody what brought them down.</summary>
        protected abstract ZmHarm With { get; }
        /// <summary>The only way a boss hurts: never two blows at once, never somebody who is down. by: what has left its hand.</summary>
        public bool Hurt(float amount, Vector3 from, float force = 60f, DamageType type = DamageType.Melee, ZmHarm by = ZmHarm.None)
        {
            var now = Time.time; if (!Mode.HeroUp || now < _mercy || State is Mind.Dead or Mind.Changing) return false; if (amount > 20f) { _mercy = now + BossRules.Mercy; BlowsLanded++; } var dir = (Hero.BodyCenter - from).normalized;
            Mode.Harm(new DamageInfo { Amount = amount * BossRules.Force(Mode.Round), Type = type, Zone = HitZone.Chest, Point = Hero.BodyCenter - dir * 0.3f, Direction = dir, Normal = -dir, Attacker = this, Distance = Vector3.Distance(from, Hero.BodyCenter), Force = force }, by != ZmHarm.None ? by : With); return true;
        }

        // ---- Being hurt ----

        protected override float ModifyIncomingDamage(in DamageInfo d)
        {
            _skin = SurfaceType.Flesh; if (Proof || !Mode.Hero) { _skin = SurfaceType.Fabric; return 0f; }
            var byHero = d.Attacker && d.Attacker == Hero; var share = BossRules.Share(d, false); var a = share >= 0f ? share * MaxHealth : d.Amount * Mode.Against(d.Weapon);
            if (share < 0f && d.Type == DamageType.Melee && byHero) a = Mathf.Max(a, 150f); if (share < 0f && d.Type == DamageType.Bullet && d.Zone == HitZone.Head) a *= ZmRules.HeadMul;
            // With Deathblow every bullet is a good hit at least; what does more by itself is not made weaker by it.
            if (share < 0f && ((d.Flags & ShotFlags.Deathblow) != 0 || byHero && Mode.PowerUps.Deathblow)) a = Mathf.Max(a, BossRules.Share(d, true) * MaxHealth); if (Guards(d, a, ref _skin)) return 0f;
            if (share < 0f) a *= Weakness(d); var nuke = share > BossRules.MostAtOnce;
            if (!nuke)
            {
                var most = BossRules.MostAtOnce * MaxHealth; if (d.ShotId == 0) a = Mathf.Min(a, most); else { if (d.ShotId != _shot) { _shot = d.ShotId; _shotTaken = 0f; } a = Mathf.Min(a, most - _shotTaken); _shotTaken += a; }
                var part = a / MaxHealth; var free = Mathf.Clamp(_bears.start - _flood, 0f, part); var over = Mathf.Min((part - free) * BossRules.FloodRest, Mathf.Max(0f, 0.01f - _over)); _over += over; part = free + over; _flood = Mathf.Min(_bears.start, _flood + free); a = part * MaxHealth;
            }
            // It never falls past a mark: every part of the fight is fought.
            var marks = Marks; if (Part <= marks.Length) { var floor = marks[Part - 1] * MaxHealth; if (Health - a <= floor) { a = Mathf.Max(0.01f, Health - floor); _due = true; } }
            return a;
        }

        protected override void OnDamaged(in DamageInfo d, bool killed)
        {
            if (killed) return; var now = Time.time; Visual.PlayHit(d); if (d.Attacker && d.Attacker == Hero && (d.Flags & ShotFlags.Temper) == 0 && (d.ShotId == 0 || d.ShotId != _paid)) { _paid = d.ShotId; Mode.Earn(ZmRules.HitPoints, "Hit"); }
            if (now >= _nextVoice) { _nextVoice = now + Random.Range(2.5f, 5f); Services.Audio.PlayAt(VoiceCue, EyePosition, 0.9f, Random.Range(0.95f, 1.05f), transform); }
        }

        protected override void OnDeath(in KillInfo k)
        {
            Cancel(); Agent.enabled = false; _body.enabled = false; State = Mind.Dead; _diedAt = Time.time; _clearAt = _diedAt + 9f; _lies = false; Slain = true; Fell = NavMesh.SamplePosition(transform.position, out var h, 3f, NavMesh.AllAreas) ? h.position : transform.position; OnGone(); Visual.SetBurning(false); Visual.Die(k); Services.Audio.PlayAt(DeathCue, BodyCenter); Services.Vfx.Shake(Fell, 0.35f, 30f); Mode.Gloom.Sink(0f, Dark, 0.12f, 0.12f, 0.42f);
            foreach (var z in Mode.Undead.Alive) z.Stun(1.6f); if (Mode.Phase == MatchPhase.Playing) { Mode.Earn(BossRules.Points, "Boss"); _owes = true; } Say();
        }
        /// <summary>How far the light sinks when he is hit: once, and it is back before he lifts his head; seconds after the last hit until he lies at the latest, and until his gifts are there.</summary>
        const float Dark = 0.55f, Lies = 1.6f, Gives = 1.8f;
        /// <summary>He is dead, but he takes his time: down on his knees, a breath, and over (Collapse). The ground shakes when he strikes it, and only then lies there what he leaves, on both sides of him.</summary>
        void Ends(float t)
        {
            if (!_lies && (t > Lies || t > 0.9f && Visual.Head && Visual.Head.position.y < Fell.y + 0.8f)) { _lies = true; var at = Middle(out _); Services.Vfx.Play("boss/fall", at, transform.rotation); Services.Vfx.Shake(at, 0.9f, 35f); }
            if (_owes && t > Gives) Give();
        }
        /// <summary>The floor under the middle of the body, and the way it lies.</summary>
        Vector3 Middle(out Vector3 along) { along = Visual.Head ? Visual.Head.position - Fell : transform.forward; along.y = 0f; var at = Fell + along * 0.6f; if (along.sqrMagnitude < 0.25f) along = transform.forward; along.Normalize(); return at; }
        void Give()
        {
            _owes = false; if (Mode.Phase != MatchPhase.Playing) return; var at = Middle(out var along); var side = Vector3.Cross(Vector3.up, along) * 1.15f; Mode.PowerUps.Drop(ZmPowerUp.Resupply, at + side); Mode.PowerUps.Drop(Second(), at - side);
        }
        static ZmPowerUp Second() { var r = Random.value; return r < 0.4f ? ZmPowerUp.DoublePay : r < 0.75f ? ZmPowerUp.Deathblow : ZmPowerUp.Nuke; }

        /// <summary>Takes it out of the world without a death. Its health stays readable.</summary>
        public void Withdraw() { if (_gone || State == Mind.Dead) return; Services.Vfx.Play("boss/vanish", transform.position, transform.rotation); Services.Audio.PlayAt(WhCues.BossVanish, BodyCenter); Leave(); }
        internal void Leave() { if (!gameObject.activeSelf) return; Cancel(); Agent.enabled = false; _body.enabled = false; OnGone(); Visual.gameObject.SetActive(true); gameObject.SetActive(false); State = Mind.Away; Say(); }
        void Say() { if (_gone) return; _gone = true; var tell = Gone; Gone = null; PartChanged = null; tell?.Invoke(this); }
        void OnDestroy() => Say();
    }
}
