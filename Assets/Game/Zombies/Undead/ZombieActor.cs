using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>One of the undead: gets in, hunts, hits, falls apart. The body is an UndeadVisual child, this is the will behind it. Ticked by UndeadDirector.</summary>
    public partial class ZombieActor : Actor
    {
        public enum Mind { Rising, ToWindow, AtWindow, Climbing, Hunting, Dropping, Attacking, Stunned, Dead, Falling, Swelling, Wailing }

        public UndeadKind Kind { get; private set; }
        public UndeadVisual Visual { get; private set; }
        public Mind State { get; private set; }
        public UndeadGait Gait { get; private set; }
        public bool Crawling { get; private set; }
        public ZmBarrier Window { get; private set; }
        /// <summary>Seconds without getting anywhere while trying to.</summary>
        public float StuckFor { get; private set; }
        /// <summary>Burnt by the Nuke: there is no corpse.</summary>
        public bool Ashes { get; private set; }
        /// <summary>Time.time when this life began: the same body comes again and again.</summary>
        public float BornAt { get; private set; }
        /// <summary>When the corpse may be reused.</summary>
        public float ClearAt;
        /// <summary>Past the windows and in the same space as the player, so what it drops can be reached.</summary>
        public bool Inside { get; private set; }

        ZmPlank _board; float _boardAt, _boardOff; ZombiesMode _mode; UndeadDirector _director; NavMeshAgent _agent; CapsuleCollider _body; NavMeshPath _path; readonly Vector3[] _corners = new Vector3[24]; int _corner, _cornerCount;
        float _speed, _natural, _shownPace, _turn, _pitch, _fan, _cutOff, _startReach, _hitReach, _stop, _damage, _plate;
        float _until, _hitAt, _plankAt, _nextPath, _nextAttack, _nextVoice, _nextFlinch, _nextStagger, _seenAt, _nextLook, _anchorAt, _squeezeUntil, _burnUntil, _nextBurnPay, _steadyAt, _groundY, _armHurt, _legHurt;
        Vector3 _anchor, _velocity, _from, _to, _slide; float _fallStart, _climbStart, _climbTime; int _lastShot, _frame; bool _struck, _burning;

        public override bool IsUndead => true;
        public override Vector3 EyePosition => Visual.Head ? Visual.Head.position : transform.position + Vector3.up * 1.6f;
        public override Vector3 AimDirection => transform.forward;
        public override Vector3 Velocity => _velocity;
        public override Vector3 BodyCenter => transform.position + Vector3.up * (Crawling ? 0.3f : Kind == UndeadKind.Hound ? 0.5f + _height : Kind == UndeadKind.Brute ? 1.4f : 1.05f);
        public override Stance Stance => Crawling ? Stance.Prone : Stance.Stand;

        public void Setup(ZombiesMode mode, UndeadDirector director, UndeadKind kind, UndeadVisual visual)
        {
            _mode = mode; _director = director; Kind = kind; Visual = visual; Team = Team.Undead; DisplayName = kind.ToString(); _path = new NavMeshPath();
            foreach (var h in GetComponentsInChildren<Hitbox>(true)) h.Owner = this;
            _body = gameObject.AddComponent<CapsuleCollider>(); var rb = gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            _agent = gameObject.AddComponent<NavMeshAgent>(); _agent.enabled = false; _agent.updateRotation = false; _agent.autoBraking = false; _agent.autoRepath = false; _agent.autoTraverseOffMeshLink = false; _agent.angularSpeed = 0; _agent.stoppingDistance = 0;
            (_startReach, _hitReach, _stop, _turn, _damage) = kind switch
            {
                UndeadKind.Hound => (0f, 0f, 0.85f, 520f, mode.Numbers.houndBite),        // it leaps, see ZombieActor.Hound.cs
                UndeadKind.Brute => (2.5f, 3.2f, 1.45f, 170f, ZmRules.BruteDamage),
                UndeadKind.Detail => (1.7f, 2.05f, 1.05f, 200f, ZmRules.DetailDamage),
                UndeadKind.Wailer => (1.3f, 1.65f, 0.9f, 300f, ZmRules.WailerDamage),
                _ => (1.3f, 1.65f, 0.9f, 300f, ZmRules.WalkerDamage)
            };
        }

        /// <summary>Enters the world at a spawn point, whole again and with a new face.</summary>
        public void Begin(ZmSpawnPoint p, float health, UndeadGait gait, int seed)
        {
            // Whoever has died goes back to the pool without Leave: nothing of the last life may come along.
            Lure = null; Extra = false; ResetHealth(health); Invulnerable = Ashes = false; Visual.Revive(); Visual.Randomize(seed, _mode.Numbers.Clothes(p.Zone)); Inside = false; Crawling = false; _burning = false; Visual.SetBurning(false);
            _pitch = Random.Range(0.86f, 1.14f); _fan = Random.Range(-75f, 75f); _cutOff = Random.value < 0.35f ? Random.Range(0.5f, 1f) : 0f; _plate = Kind == UndeadKind.Brute ? health * 0.22f : 0f;
            _nextAttack = _nextFlinch = _nextStagger = _nextBurnPay = _hitAt = _plankAt = _armHurt = _legHurt = _shownPace = _steadyAt = 0f; _lastShot = 0; _velocity = Vector3.zero; _frame = seed; _chilledUntil = 0f; _frosted = false;
            var now = BornAt = Time.time; _nextVoice = now + Random.Range(0.5f, 4f); _seenAt = now; _squeezeUntil = 0; StuckFor = 0;
            Fit(Kind == UndeadKind.Hound ? 0.95f : Kind == UndeadKind.Brute ? 2.3f : Kind == UndeadKind.Detail ? 1.95f : 1.75f, Kind == UndeadKind.Brute ? 0.5f : Kind == UndeadKind.Hound ? 0.4f : Kind is UndeadKind.Detail or UndeadKind.Burster ? 0.34f : 0.27f); _body.enabled = true; SetGait(gait); BeginSpecial(health, gait, now);
            if (p.Window)
            {
                Window = p.Window; Place(Window.TakeSpawn(), Window.transform.forward); Window.Join(this); State = Mind.ToWindow; FindWay(Window.Approach);
            }
            else if (p.Only != 0) { p.ReadyAt = now + 2f; Place(p.At.position, p.At.forward); StartHunting(); }
            else
            {
                var strike = Kind == UndeadKind.Hound; p.ReadyAt = now + (strike ? 1.2f : 3f); var toHero = _mode.Hero.transform.position - p.At.position; toHero.y = 0;
                Place(p.At.position, toHero.sqrMagnitude > 0.1f ? toHero.normalized : p.At.forward); State = Mind.Rising;
                if (strike) { _until = now + 0.45f; Services.Vfx.Play("zm/hound_spawn", p.At.position, Quaternion.identity); GameEvents.RaiseMoment(WorldMoment.HoundStrike, p.At.position); Services.Audio.PlayAt(Cues.ZmArc, p.At.position, 1f, 0.7f); Services.Audio.PlayAt(Cues.ZmHound, p.At.position, 1f, _pitch); }
                else
                {
                    if (p.Breach) { Visual.Through = p.Breach.Through; if (Kind != UndeadKind.Brute || p.Breach.Through != SurfaceType.Dirt) p.Breach.Open(); } _until = now + Visual.PlayRise() - (Kind is UndeadKind.Brute ? 0f : 0.35f); p.ReadyAt = _until + 1f; Place(p.At.position * 2f - Visual.Hole, transform.forward);      // the Brute bursts out of the yard as he always did
                    if (Kind == UndeadKind.Brute) { Services.Vfx.Play("zm/rise", p.At.position, Quaternion.identity, null, 1.8f); Services.Audio.PlayAt(Cues.ZmBruteRoar, BodyCenter, 1f, _pitch, transform); Services.Vfx.Shake(transform.position, 0.6f, 25f); }
                }
            }
        }

        public bool OnFoot => _agent.enabled && State != Mind.Dropping;
        public float Girth => _body.radius;
        public void Nudge(Vector3 by) => _agent.Move(by);

        /// <summary>Out of the world without dying. A fire that is still burning must not kill it in the pool: it would come back twice.</summary>
        public void Leave() { Invulnerable = true; LetGoOfWindow(); StopAgent(); _body.enabled = false; Lure = null; Extra = false; Quiet(); }

        /// <summary>For tests: forget the way in and hunt from here.</summary>
        public void HuntFrom(Vector3 p) { Leave(); Invulnerable = false; _body.enabled = true; Visual.StopActions(); Place(p, transform.forward); StartHunting(); }

        void Place(Vector3 p, Vector3 forward) { transform.SetPositionAndRotation(p, Quaternion.LookRotation(forward)); Lift(0f); _groundY = p.y; _anchor = p; _anchorAt = Time.time; }
        void Fit(float height, float radius) { _body.height = height; _body.radius = radius; _body.center = new Vector3(0, height / 2f, 0); _agent.height = height; _agent.radius = radius + 0.05f; }

        void SetGait(UndeadGait g)
        {
            Gait = g; _natural = Mathf.Max(0.2f, Visual.GaitSpeed(g)); var want = Wanted(g);
            _speed = Mathf.Clamp(want * Random.Range(0.92f, 1.08f), _natural * 0.75f, _natural * 1.35f); Visual.SetGait(g, 0f); _shownPace = 0f;
        }

        /// <summary>The feet follow the ground speed the zombie really has.</summary>
        void Show(float metresPerSecond, float dt)
        {
            var pace = Smooth.Damp(_shownPace, metresPerSecond / _natural, 0.06f, dt); if (Mathf.Abs(pace - _shownPace) < 0.004f && pace > 0.01f) return;
            _shownPace = pace; var v = pace * _natural; Visual.SetGait(_steadyAt > 0f && (Gait is UndeadGait.Jog or UndeadGait.Sprint) ? v < 2f ? UndeadGait.Walk : v < 3.8f ? UndeadGait.Jog : Gait : Gait, pace);
        }

        public void Tick(float dt, float now)
        {
            _frame++;
            switch (State)
            {
                case Mind.Rising: Show(0, dt); if (now >= _until) { StartHunting(); Stumble(now); } break;
                case Mind.ToWindow: WalkToWindow(dt); break;
                case Mind.AtWindow: WorkTheWindow(dt, now); break;
                case Mind.Climbing: Climb(now); break;
                case Mind.Hunting: Hunt(dt, now); break;
                case Mind.Dropping: Drop(dt, now); break;
                case Mind.Attacking: if (Kind == UndeadKind.Hound) Leap(dt, now); else Attack(dt, now); break;
                case Mind.Falling: Slide(dt, now); break;
                case Mind.Swelling: Swell(dt, now); break;
                case Mind.Wailing: Wail(dt, now); break;
                case Mind.Stunned: _agent.speed = 0; Show(0, dt); if (now >= _until) State = Window ? Mind.ToWindow : Mind.Hunting; break;
            }
            if (_height > 0f && State != Mind.Attacking) Sink(dt);
            if (_burning && now > _burnUntil) { _burning = false; Visual.SetBurning(false); }
            if (_frosted && !Chilled) { _frosted = false; Visual.SetFrost(false); }
            if (State == Mind.Dead) return; TickSpecial(now); Speak(now);
        }

        // ---- Getting in ----

        void FindWay(Vector3 goal)
        {
            _corner = 1; _cornerCount = NavMesh.CalculatePath(transform.position, goal, NavMesh.AllAreas, _path) && _path.status == NavMeshPathStatus.PathComplete ? _path.GetCornersNonAlloc(_corners) : 0;
        }

        /// <summary>Outside the walls there may be no NavMesh, so this walks by hand: along a path if there was one, then straight to its place in the queue.</summary>
        void WalkToWindow(float dt)
        {
            var place = Window.PlaceOf(this); var goal = _corner < _cornerCount - 1 ? _corners[_corner] : place; var at = transform.position; var to = goal - at; to.y = 0; var d = to.magnitude;
            if (_corner < _cornerCount - 1 && d < 0.4f) { _corner++; return; }
            if (goal == place && d < 0.05f)
            {
                Show(0, dt); Face(Window.transform.forward, dt); if (Window.IsFront(this)) State = Mind.AtWindow; StuckFor = 0; return;
            }
            var step = Mathf.Min(d, _speed * (Chilled ? ZmTempers.ChillPace : 1f) * dt); at += to / Mathf.Max(d, 1e-4f) * step;
            if ((_frame & 3) == 0 && Physics.Raycast(at + Vector3.up * 1.1f, Vector3.down, out var h, 3f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) _groundY = h.point.y;
            at.y = Mathf.MoveTowards(at.y, _groundY, dt * 4f); transform.position = at; _velocity = to.normalized * _speed; Show(step / Mathf.Max(dt, 1e-4f), dt); Face(d < 0.4f && goal == place ? Window.transform.forward : to, dt);
        }

        void WorkTheWindow(float dt, float now)
        {
            Face(Window.transform.forward, dt); Show(0, dt); _velocity = Vector3.zero;
            if (!Window.IsFront(this)) { State = Mind.ToWindow; return; }
            if (now < _until)
            {
                if (_board) Pull(now); if (_plankAt > 0 && now >= _plankAt) { _plankAt = 0; Window.Tear(this); }
                if (_hitAt > 0 && now >= _hitAt) { _hitAt = 0; if (Window.InReach(_mode.Hero) && _director.TakeStrike(now)) Strike(_mode.Hero); }
                return;
            }
            if (now >= _nextAttack && Window.PlanksLeft < ZmRules.Planks && _mode.HeroUp && Window.InReach(_mode.Hero))
            {
                _nextAttack = now + Random.Range(1.6f, 2.6f); _hitAt = now + Visual.PlayAttack(); _until = _hitAt + 0.4f; Say(Cues.ZmAttack, now, 1f);
            }
            else if (Window.PlanksLeft > 0)
            {
                // One board, one pair of hands: whoever finds none left waits for his turn.
                PutDown(); if (!Crawling && !(_board = Window.Claim(this))) { _until = now + 0.25f; return; }
                var t = Mathf.Max(0.5f, Visual.PlayTearBoard()); _boardAt = now; _boardOff = t * 0.62f; _plankAt = now + _boardOff; _until = now + t;
            }
            else if (Window.TakeTurn(now))
            {
                _climbStart = now; PutDown(); _climbTime = Mathf.Max(0.6f, Visual.PlayClimb(Window.SillFor(this), Window.transform.forward, Window.Thick, transform.position.y, Window.FloorInside)); _from = transform.position; _to = Window.Landing(this); State = Mind.Climbing;
            }
        }

        /// <summary>His hands on the board, for this frame.</summary>
        void Pull(float now) { if (_board.By != this) { _board = null; return; } var t = now - _boardAt; var w = _board.Work(t, _boardOff, Window.Along(this), transform.position.y + 1.4f - Window.SillY, out var left, out var right, out var fingers, out var back); Visual.Hold(left, right, fingers, back, w); if (t > _boardOff + 0.27f) PutDown(); }
        void PutDown() { if (_board && _board.By == this) { if (_board.Nailed) _board.LetGo(); else _board.Drop(); } _board = null; }

        /// <summary>The clip lifts the body over a sill 0.92 m up by itself. The root only crosses the wall and makes up for a higher or lower sill.</summary>
        void Climb(float now)
        {
            var t = Mathf.Clamp01((now - _climbStart) / _climbTime); var across = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.16f, 0.82f, t)); var p = Vector3.Lerp(_from, _to, across);
            var over = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.1f, 0.34f, t)) * (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.56f, 0.76f, t))); p.y += Mathf.Clamp(Window.SillY - _from.y - 0.92f, -0.3f, 1.2f) * over; transform.position = p; Face(Window.transform.forward, Time.deltaTime);
            if (t >= 1f && now >= _until) { LetGoOfWindow(); StartHunting(); }
        }

        void LetGoOfWindow() { PutDown(); if (Window) Window.Leave(this); Window = null; }

        // ---- Hunting ----

        void StartHunting()
        {
            State = Mind.Hunting; Inside = true; var at = transform.position; _anchor = at; _anchorAt = _seenAt = Time.time; _nextPath = 0;
            if (NavMesh.SamplePosition(at, out var hit, 2.5f, NavMesh.AllAreas)) transform.position = hit.position; else { _director.Requeue(this); return; }
            _agent.speed = _speed; _agent.acceleration = Kind == UndeadKind.Brute ? 9f : 22f; _agent.avoidancePriority = Random.Range(20, 80); _agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance; _agent.enabled = true;
            if (!_agent.isOnNavMesh) _director.Requeue(this);
        }

        /// <summary>Straight from the ground nobody runs: a few unsteady steps first, faster and faster, and the gait follows the speed he really has.</summary>
        void Stumble(float now) { if (Kind is UndeadKind.Brute or UndeadKind.Hound || Crawling || !_agent.enabled) return; _steadyAt = now + 1.4f; _agent.acceleration = _speed / 0.95f; _agent.velocity = transform.forward * Mathf.Min(0.8f, _speed); }

        void StopAgent() { if (_agent.enabled) _agent.enabled = false; _velocity = Vector3.zero; }

        void Hunt(float dt, float now)
        {
            if (Kind == UndeadKind.Hound && Prowl(dt, now)) return;
            if (_steadyAt > 0f && now >= _steadyAt) { _steadyAt = 0f; _agent.acceleration = 22f; }
            var hero = _mode.Hero; var at = transform.position; _velocity = _agent.velocity; var pace = _velocity.magnitude; Show(pace, dt);
            if (_agent.isOnOffMeshLink) { StartDrop(now); return; }
            if (!_mode.HeroUp) { Drift(dt, now); return; }
            var to = hero.transform.position - at; var dy = Mathf.Abs(to.y); to.y = 0; var d = to.magnitude; var perch = _mode.HeroPerch;
            var lured = Lure && (d > LureKeep || dy > 2f); if (lured) { to = Lure.position - at; dy = Mathf.Abs(to.y); to.y = 0; d = to.magnitude; perch = 0.25f; }
            if (Kind == UndeadKind.Burster && !lured && d < ZmRules.SwellFrom + perch && dy < 1.7f + perch && CanTouch(hero)) { StartSwelling(now); return; }
            if (Kind == UndeadKind.Wailer && !lured && KeepAway(hero, to, d, dt, now)) return;
            if (d < _startReach + perch && dy < 1.7f + perch && now >= _nextAttack && Vector3.Dot(transform.forward, to) > 0.35f * d && (lured || CanTouch(hero))) { _atLure = lured ? Lure : null; StartAttack(now); return; }
            if (now >= _nextPath && _director.TakePath())
            {
                _agent.SetDestination(lured ? Lure.position : ChaseGoal(hero, to, d)); _nextPath = now + (d < 6f ? 0.14f : d < 15f ? 0.35f : 0.8f) * Random.Range(0.85f, 1.25f);
            }
            // Right below somebody upstairs is not beside them: whoever stopped there never came.
            if (dy > 1.7f + perch) d += dy; Pace(d, _speed); Face(d < 2.5f || pace < 0.25f ? to : _velocity, dt); WatchForJams(now, d, at);
        }

        /// <summary>A NavMesh link is a ledge to jump from: run off it and fall, instead of gliding down a straight line.</summary>
        void StartDrop(float now)
        {
            _from = transform.position; _to = _agent.currentOffMeshLinkData.endPos; var flat = _to - _from; var fall = Mathf.Max(0f, -flat.y); flat.y = 0;
            _climbStart = now; _climbTime = Mathf.Max(0.2f, flat.magnitude / Mathf.Max(2.2f, _speed), Mathf.Sqrt(2f * fall / 14f) / 0.7f); State = Mind.Dropping;
        }
        void Drop(float dt, float now)
        {
            var t = Mathf.Clamp01((now - _climbStart) / _climbTime); var p = Vector3.Lerp(_from, _to, t); var fall = Mathf.InverseLerp(0.3f, 1f, t); if (_to.y < _from.y) p.y = Mathf.Lerp(_from.y, _to.y, fall * fall);
            transform.position = p; Face(_to - _from, dt); Show(_speed * 0.6f, dt); if (t < 1f) return;
            _agent.CompleteOffMeshLink(); if (_from.y - _to.y > 1.5f) Services.Audio.PlayAt(Kind == UndeadKind.Brute ? Cues.ZmBruteStep : Cues.Land, p, 0.8f, _pitch);
            State = Mind.Hunting; _nextPath = 0; _anchor = p; _anchorAt = now;
        }

        /// <summary>Some cut the player off, the rest fan out, so a horde arrives as a front and not as a queue.</summary>
        Vector3 ChaseGoal(Actor hero, Vector3 to, float d)
        {
            var ground = _mode.HeroGround; if (d < 2.2f) return ground;
            var lead = hero.Velocity * (_cutOff * Mathf.Min(d / _speed, 1.5f)); lead.y = 0; var goal = ground + lead - Quaternion.AngleAxis(_fan, Vector3.up) * to * Mathf.Min(0.3f, 2.4f / d);
            return NavMesh.Raycast(ground, goal, out var hit, NavMesh.AllAreas) ? hit.position : goal;
        }

        /// <summary>Nobody to eat: shuffle about near the last known place.</summary>
        void Drift(float dt, float now)
        {
            StuckFor = 0; _anchorAt = now; _seenAt = now; _agent.speed = Mathf.Min(_speed, 1.5f);
            if (_velocity.sqrMagnitude > 0.05f) Face(_velocity, dt);
            if (now < _nextPath || !_director.TakePath()) return;
            _nextPath = now + Random.Range(1.5f, 3.5f); var away = transform.position - _mode.HeroGround; away.y = 0;
            var goal = _mode.HeroGround + Quaternion.AngleAxis(Random.Range(-60f, 60f), Vector3.up) * away.normalized * Random.Range(5f, 9f); if (NavMesh.SamplePosition(goal, out var hit, 3f, NavMesh.AllAreas)) _agent.SetDestination(hit.position);
        }

        void WatchForJams(float now, float d, Vector3 at)
        {
            // Waiting behind the front row is not being stuck.
            if (d < 2.6f + _mode.HeroPerch + 0.13f * _director.Alive.Count || (at - _anchor).sqrMagnitude > 0.7f) { _anchor = at; _anchorAt = now; StuckFor = 0; } else StuckFor = now - _anchorAt;
            if (_squeezeUntil > 0 && now > _squeezeUntil) { _squeezeUntil = 0; _agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance; _agent.radius = _body.radius + 0.05f; }
            // Jammed in a doorway: stop being polite for a moment and push through.
            if (StuckFor > 0.9f && _squeezeUntil <= 0) { _squeezeUntil = now + 1.6f; _agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance; _agent.radius = 0.12f; _nextPath = 0; }
            var untouched = now - LastDamageTime > 3f; if (StuckFor > 6f && untouched) { _director.Requeue(this); return; }
            if (now < _nextLook) return;
            _nextLook = now + 1f; var view = Local.View;
            if (d < 22f || view && d < 50f && Vector3.Dot(view.transform.forward, (at - view.transform.position).normalized) > 0.6f && !Physics.Linecast(view.transform.position, EyePosition, Layers.SightMask, QueryTriggerInteraction.Ignore)) _seenAt = now;
            // The Brute walks 74 m to the far corner upstairs: taken back after 25 s it would be sent from the same place for ever.
            else if (now - _seenAt > (Kind == UndeadKind.Brute ? 75f : Special ? 45f : 25f) && untouched) _director.Requeue(this);
        }

        /// <summary>Full speed until arm's length, then stop dead: a fast body must not slide into the player or its neighbours.</summary>
        void Pace(float d, float speed)
        {
            if (d >= _stop) { _agent.speed = Chilled ? speed * ZmTempers.ChillPace : speed; return; }
            _agent.speed = 0f; if (_agent.velocity.sqrMagnitude > 0.01f) _agent.velocity = Vector3.zero;
        }

        void Face(Vector3 dir, float dt)
        {
            dir.y = 0; if (dir.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), _turn * dt);
        }

        // ---- Hurting ----

        /// <summary>Nothing solid between them. Someone up on the furniture is reached over its edge.</summary>
        bool CanTouch(Actor hero) => Clear(transform.position, Crawling ? 0.5f : 1.1f, hero.BodyCenter) || _mode.HeroPerch > 0.2f && Clear(transform.position, 2f, hero.BodyCenter);
        public static bool Clear(Vector3 at, float height, Vector3 chest) => !Physics.Linecast(at + Vector3.up * height, chest, Layers.SightMask, QueryTriggerInteraction.Ignore);

        void StartAttack(float now)
        {
            State = Mind.Attacking; _struck = false; _hitAt = now + Mathf.Max(Visual.PlayAttack(), Kind == UndeadKind.Detail ? ZmRules.DetailWarn : 0f); _until = _hitAt + (Kind == UndeadKind.Brute ? 0.9f : 0.45f); Say(Kind == UndeadKind.Brute ? Cues.ZmBruteRoar : Kind == UndeadKind.Hound ? Cues.ZmHound : Cues.ZmAttack, now, 1f);
        }

        void Attack(float dt, float now)
        {
            var hero = _mode.Hero; var to = (_atLure ? _atLure.position : hero.transform.position) - transform.position; var dy = Mathf.Abs(to.y); to.y = 0; var d = to.magnitude; _velocity = _agent.velocity; Show(_velocity.magnitude, dt);
            // Keeps stepping in while winding up, so backing off in a straight line is not a free dodge; sidestepping is.
            var set = _struck || Kind == UndeadKind.Detail && now > _hitAt - ZmRules.DetailSet; Pace(set ? 0f : d, _speed * 0.7f); if (!set) { _agent.SetDestination(_atLure ? _atLure.position : _mode.HeroGround); Face(to, dt * 0.6f); }
            if (!_struck && now >= _hitAt)
            {
                _struck = true;
                if (Kind == UndeadKind.Brute) { Services.Vfx.Shake(transform.position, 0.9f, 14f); Services.Audio.PlayAt(Cues.ZmBruteStep, transform.position, 1f, 0.8f); Services.Vfx.Dust(SurfaceType.Concrete, transform.position + transform.forward * 1.3f, Vector3.up, 3f); }
                if (_atLure) _director.LureStruck?.Invoke(this, _atLure);
                else if (_mode.HeroUp && d < _hitReach + _mode.HeroPerch && dy < 1.7f + _mode.HeroPerch && Vector3.Dot(transform.forward, to) > (Kind == UndeadKind.Detail ? 0.75f : 0.45f) * d && CanTouch(hero) && _director.TakeStrike(now)) Strike(hero);
            }
            if (now < _until) return;
            _nextAttack = now + Random.Range(0.1f, 0.45f); _nextPath = 0; State = Mind.Hunting;
        }

        void Strike(Actor hero)
        {
            var dir = (hero.BodyCenter - transform.position - Vector3.up).normalized;
            hero.ApplyDamage(new DamageInfo { Amount = (Crawling ? _damage * 0.7f : _damage) * _mode.Numbers.Hurt(_mode.Round), Type = DamageType.Melee, Zone = HitZone.Chest, Point = hero.BodyCenter - dir * 0.3f, Direction = dir, Normal = -dir, Attacker = this, Distance = Vector3.Distance(transform.position, hero.transform.position), Force = 60f });
        }

        // ---- Being hurt ----

        protected override float ModifyIncomingDamage(in DamageInfo d)
        {
            var byHero = d.Attacker && d.Attacker == _mode.Hero; var a = d.Amount;
            if ((d.Flags & ShotFlags.Deathblow) != 0 || byHero && _mode.PowerUps.Deathblow) return Kind == UndeadKind.Brute ? MaxHealth * 0.2f : MaxHealth * 4f;
            if (d.Weapon) a *= _mode.Against(d.Weapon);
            if (d.Type == DamageType.Melee && byHero) a = Mathf.Max(a, 150f);
            if (d.Zone == HitZone.Head && d.Type == DamageType.Bullet)
            {
                if (_plate <= 0f) a *= ZmRules.HeadMul;
                else { _plate -= a; a *= 0.45f; if (_plate <= 0f) { Visual.Dismember(HitZone.Head, d); Services.Audio.PlayAt(Cues.ZmBruteRoar, EyePosition, 1f, 1.15f, transform); _nextStagger = 0; Stagger(1.1f, d); } }
            }
            return Kind == UndeadKind.Detail ? Vest(d, a) : a;
        }

        protected override void OnDamaged(in DamageInfo d, bool killed)
        {
            var now = Time.time;
            if (d.Type == DamageType.Fire && !(killed && (d.Flags & ShotFlags.Ash) != 0)) { _burnUntil = now + 2.5f; if (!_burning) { _burning = true; Visual.SetBurning(true); } }
            if (_breathes) { if (killed) Clean = true; else Choke(d); } if (killed) return;
            if (d.Type == DamageType.Gas) { if (now >= _nextFlinch) { _nextFlinch = now + 0.8f; Visual.PlayHit(d); } return; }
            if (d.Attacker && d.Attacker == _mode.Hero && (d.Flags & ShotFlags.Temper) == 0 && (d.ShotId == 0 || d.ShotId != _lastShot) && (d.Type != DamageType.Fire || now >= _nextBurnPay)) { _lastShot = d.ShotId; _nextBurnPay = now + 0.6f; _mode.Earn(ZmRules.HitPoints, "Hit"); }
            var share = d.Amount / MaxHealth;
            if (Kind == UndeadKind.Walker)
            {
                if (d.Zone == HitZone.Arm) { _armHurt += share; if (_armHurt > 0.3f && Visual.Dismember(HitZone.Arm, d)) _armHurt = 0; }
                else if (d.Zone == HitZone.Leg || d.Type == DamageType.Explosion && share > 0.3f) { _legHurt += share; if (_legHurt > 0.36f && Visual.Dismember(HitZone.Leg, d)) { _legHurt = 0; if (Visual.LegsGone) Crawl(); } }
            }
            if (share > (Kind == UndeadKind.Brute ? 0.14f : 0.3f) || d.Type == DamageType.Melee || d.Type == DamageType.Explosion || d.Type == DamageType.Electric) Stagger(d.Type == DamageType.Bullet ? 0.45f : 0.85f, d);
            else if (now >= _nextFlinch) { _nextFlinch = now + 0.12f; Visual.PlayHit(d); }
            if (_director.TakeVoice(now, 0.2f)) Services.Audio.PlayAt(Kind == UndeadKind.Hound ? Cues.ZmHound : Cues.ZmPain, EyePosition, 0.8f, _pitch, transform);
        }

        void Stagger(float seconds, in DamageInfo d)
        {
            var now = Time.time; Visual.PlayHit(d); if (now < _nextStagger || State is Mind.Climbing or Mind.Dropping or Mind.Rising or Mind.Falling or Mind.Dead) return;
            _nextStagger = now + seconds + (Kind == UndeadKind.Brute ? 3f : 0.9f); _until = now + seconds; _plankAt = _hitAt = 0; _breathes = false; PutDown(); State = Mind.Stunned;
        }

        float _chilledUntil; bool _frosted;
        /// <summary>Slow with cold (ZmTempers): walks, does not run. His blows are as quick as ever.</summary>
        public bool Chilled => Time.time < _chilledUntil;
        public void Chill(float seconds) { if (!IsAlive) return; _chilledUntil = Time.time + seconds; if (!_frosted) { _frosted = true; Visual.SetFrost(true); } }

        /// <summary>Knocks this one back on its heels, whatever it was doing.</summary>
        public void Stun(float seconds) { _nextStagger = 0; Stagger(seconds, new DamageInfo { Type = DamageType.Electric, Zone = HitZone.Chest, Point = BodyCenter, Direction = -transform.forward, Normal = transform.forward }); }

        /// <summary>A leg is gone: down it goes, out of whatever it was doing, and crawls from then on. Out of the ground and over a sill it still pulls itself.</summary>
        void Crawl()
        {
            if (Crawling) return; Crawling = true; Fit(0.6f, 0.27f); SetGait(UndeadGait.Crawl); var now = Time.time; _until = now + Visual.PlayFall(); _hitAt = _plankAt = 0f; PutDown(); if (State is Mind.Rising or Mind.Climbing or Mind.Dropping) return;
            _slide = _agent.enabled ? Vector3.ProjectOnPlane(_velocity, Vector3.up) * 0.8f : Vector3.zero; _fallStart = now; State = Mind.Falling;
        }

        /// <summary>What it had of speed carries it on while it falls and slides, the floor brakes it.</summary>
        void Slide(float dt, float now)
        {
            if (now >= _until) { State = Window ? Mind.ToWindow : Mind.Hunting; _nextPath = 0f; _anchor = transform.position; _anchorAt = now; return; }
            if (!_agent.enabled) { _velocity = Vector3.zero; return; }
            var u = Mathf.InverseLerp(_fallStart, _until, now); _velocity = _slide * (1f - u * u); var to = _mode.Hero.transform.position - transform.position; to.y = 0f; if (to.magnitude < _stop + 0.25f && Vector3.Dot(to, _slide) > 0f) _velocity = _slide = Vector3.zero;
            _agent.speed = 0f; _agent.velocity = Vector3.zero; _agent.Move(_velocity * dt);
        }

        protected override void OnDeath(in KillInfo k)
        {
            Quiet(); LetGoOfWindow(); StopAgent(); _body.enabled = false; State = Mind.Dead; StuckFor = 0; var d = k.Final; Ashes = (d.Flags & ShotFlags.Ash) != 0; ClearAt = Time.time + (Ashes ? 4.5f : 8f); var at = EyePosition; var fall = k; Clean |= Kind == UndeadKind.Detail && d.Zone == HitZone.Head && d.Type == DamageType.Bullet;
            if (Kind == UndeadKind.Burster && !Ashes) { Visual.Act(UndeadAct.Burst, 0f); _mode.Gas.Release(transform.position, d.Attacker && d.Attacker == _mode.Hero ? d.Attacker : null); }
            else if (Kind is not (UndeadKind.Brute or UndeadKind.Hound))
            {
                if (Near(d) > 0.3f) { Shred(d); if (d.Zone != HitZone.Head) fall.Final.Zone = HitZone.Chest; }      // the whole load, not the one pellet that happened to kill
                if (d.Zone == HitZone.Head && d.Type == DamageType.Bullet) Visual.Dismember(HitZone.Head, d);
                else if (d.Type == DamageType.Explosion) { Visual.Dismember(Random.value < 0.6f ? HitZone.Leg : HitZone.Arm, d); if (Random.value < 0.35f) Visual.Dismember(HitZone.Head, d); }
                else if (d.Zone is HitZone.Arm or HitZone.Leg && d.Amount > MaxHealth * 0.5f) Visual.Dismember(d.Zone, d);
            }
            Visual.Die(fall); Services.Audio.PlayAt(Kind == UndeadKind.Brute ? Cues.ZmBruteRoar : Kind == UndeadKind.Hound ? Cues.ZmHound : Cues.ZmDeath, at, 1f, Kind is UndeadKind.Walker or UndeadKind.Wailer ? _pitch : _pitch * 0.75f);
            _director.OnDeath(this); _mode.OnUndeadKilled(this, k);
        }

        /// <summary>1: a shotgun a few steps away. 0: anything else.</summary>
        static float Near(in DamageInfo d) => d.Type == DamageType.Bullet && d.Weapon && d.Weapon.weaponClass == WeaponClass.Shotgun ? 1f - Mathf.InverseLerp(4f, 8f, d.Distance) : 0f;

        /// <summary>A whole load at arm's length: every pellet goes through and takes cloth and flesh with it onto whatever is behind him, now and then an arm or the head.</summary>
        void Shred(in DamageInfo d)
        {
            var box = d.Collider ? d.Collider.transform : Visual.Head; var side = Vector3.Cross(Vector3.up, d.Direction).normalized; var chest = BodyCenter + Vector3.up * 0.15f;
            for (var i = 0; i < 4; i++) { var x = (i - 1.5f) * 0.08f; var y = Random.Range(-0.16f, 0.18f); Services.Vfx.Blood(chest + side * x + Vector3.up * y - d.Direction * 0.12f, -d.Direction, (d.Direction + side * (x * 1.1f) + Vector3.up * (y * 0.7f)).normalized, HitZone.Chest, true, box); }
            Services.Vfx.Dust(SurfaceType.Fabric, chest - d.Direction * 0.15f, -d.Direction, 1.6f); Services.Vfx.Dust(SurfaceType.Fabric, chest + d.Direction * 0.2f, d.Direction, 2f);
            if (d.Zone == HitZone.Head) return; var luck = Random.value; if (luck < 0.14f) Visual.Dismember(HitZone.Head, d); else if (luck < 0.46f) Visual.Dismember(HitZone.Arm, d);
        }

        // ---- Being heard ----

        void Say(string cue, float now, float volume) { if (_director.TakeVoice(now, 0.12f)) Services.Audio.PlayAt(cue, EyePosition, volume, _pitch, Visual.Head); _nextVoice = now + Random.Range(2f, 4f); }

        void Speak(float now)
        {
            if (SpeakSpecial(now) || now < _nextVoice) return;
            var fast = Gait is UndeadGait.Jog or UndeadGait.Sprint; _nextVoice = now + (fast ? Random.Range(2.2f, 5f) : Random.Range(3.5f, 9f)) / _director.Loud;
            if (!Local.View || (Local.View.transform.position - transform.position).sqrMagnitude > 900f || !_director.TakeVoice(now, 0.4f)) return;
            Services.Audio.PlayAt(Kind == UndeadKind.Hound ? Cues.ZmHound : Kind == UndeadKind.Brute ? Cues.ZmBruteRoar : fast && State == Mind.Hunting ? Cues.ZmChase : Cues.ZmIdle, EyePosition, Random.Range(0.7f, 1f), _pitch, Visual.Head);
        }
    }
}
