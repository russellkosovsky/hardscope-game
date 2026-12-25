using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    public enum Pace { Walk, Run, Sprint }

    /// <summary>
    /// Legs. The NavMeshAgent only finds paths and keeps the feet on walkable ground; speed, strafing, jumping, sliding and climbing are done here
    /// with the player's numbers, so a bot moves exactly as a person could.
    /// </summary>
    public class BotMotor
    {
        const float Run = 5.3f, Strafe = 4.9f, Back = 4.6f, Sprint = 7.4f, CrouchSpeed = 2.9f, ProneSpeed = 1.1f, Gravity = 21f, JumpSpeed = 6.64f, SlideStart = 10f, SlideEnd = 4.5f, SlideTime = 0.7f, Accel = 46f, AirAccel = 16f;
        const float StandEye = 1.62f, CrouchEye = 1.1f, ProneEye = 0.36f, SlideEye = 0.9f;

        readonly BotActor _b; readonly Transform _t; readonly NavMeshAgent _agent; readonly CapsuleCollider _capsule; readonly NavMeshPath _path = new(); readonly Vector3[] _corners = new Vector3[24]; int _cornerCount;
        Vector3 _vel, _steer, _slideDir, _goal; float _vy, _slideT, _slideReady, _jumpReady, _stopAt, _nextPath; bool _going;
        bool _onLink, _ownLink; float _idle; Vector3 _linkA, _linkB; float _linkT, _linkTime, _linkVy; bool _climb;
        Vector3 _anchor; float _wanting, _nudgeUntil, _lastStuck; Vector3 _nudge; int _stuckCount;

        public Stance WantStance; public Pace Pace = Pace.Run;
        public Stance Stance { get; private set; }
        public bool Grounded { get; private set; } = true;
        public bool Sliding { get; private set; }
        public bool Sprinting { get; private set; }
        public float LastSprint { get; private set; } = -9f;
        public float EyeHeight { get; private set; } = StandEye;
        public Vector3 Velocity => new(_vel.x, _onLink || !Grounded ? _vy : 0f, _vel.z);
        public bool Going => _going; public Vector3 Goal => _goal;
        public bool Climbing => _onLink && _climb;
        /// <summary>Metres left along the path.</summary>
        public float Remaining { get; private set; }
        /// <summary>The last destination could not be reached. Cleared by the next GoTo.</summary>
        public bool Failed { get; private set; }
        /// <summary>Trying to move but held by an edge or a body this frame.</summary>
        public bool Blocked { get; private set; }
        public int Unstuck { get; private set; }

        public BotMotor(BotActor b, NavMeshAgent agent, CapsuleCollider capsule)
        {
            _b = b; _t = b.transform; _agent = agent; _capsule = capsule;
            agent.updatePosition = agent.updateRotation = agent.updateUpAxis = agent.autoBraking = agent.autoTraverseOffMeshLink = false; agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance; agent.speed = agent.acceleration = 0f; agent.stoppingDistance = 0f;
        }

        public void Place(Vector3 p)
        {
            if (NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas)) p = hit.position;
            _agent.enabled = false; _t.position = p; _agent.enabled = true; _agent.Warp(p);
            _vel = _steer = Vector3.zero; _vy = 0; Grounded = true; Sliding = Sprinting = _going = _onLink = Failed = Blocked = false; Stance = WantStance = Stance.Stand; Pace = Pace.Run; EyeHeight = StandEye; _slideReady = _jumpReady = _nudgeUntil = 0; _anchor = p; _wanting = 0; _stuckCount = 0; Fit();
        }
        public void Release() { _agent.enabled = false; _going = _onLink = false; _vel = Vector3.zero; }

        // ---------------------------------------------------------------- orders
        /// <summary>Walk a path there. Safe to call every frame; it only looks for a new path when the destination moved or the old one is spent.</summary>
        public bool GoTo(Vector3 p, Pace pace, float stopAt = 0.5f)
        {
            Pace = pace; _stopAt = stopAt; var now = Time.time;
            if (_onLink || _going && (p - _goal).sqrMagnitude < 0.6f || now < _nextPath && (p - _goal).sqrMagnitude < 9f) return !Failed;
            _nextPath = now + Random.Range(0.35f, 0.5f); _goal = p; Failed = false;
            if (!NavMesh.SamplePosition(p, out var hit, 2.5f, NavMesh.AllAreas) || !NavMesh.CalculatePath(_t.position, hit.position, NavMesh.AllAreas, _path) || _path.status == NavMeshPathStatus.PathInvalid) { Failed = true; _going = false; return false; }
            _cornerCount = _path.GetCornersNonAlloc(_corners); Failed = _path.status == NavMeshPathStatus.PathPartial && Vector3.Distance(_corners[Mathf.Max(0, _cornerCount - 1)], hit.position) > 2f;
            if (Failed || !_agent.SetPath(_path)) { Failed = true; _going = false; return false; }
            _going = true; Measure(); return true;
        }
        /// <summary>Move this way this frame, ignoring the path (strafing, dodging, backing off).</summary>
        public void Steer(Vector3 worldDir) { worldDir.y = 0; _steer = worldDir; }
        public void Stop() { _going = false; }
        public bool Arrived => !_going && !Failed;

        public bool Jump()
        {
            if (!Grounded || _onLink || Time.time < _jumpReady || Stance == Stance.Prone || Physics.Raycast(_t.position + Vector3.up * 1.2f, Vector3.up, 1.9f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) return false;
            _vy = JumpSpeed; Grounded = false; EndSlide(); _jumpReady = Time.time + 0.75f; return true;
        }
        public bool Slide()
        {
            if (!Grounded || _onLink || Sliding || Time.time < _slideReady || _vel.sqrMagnitude < 36f) return false;
            Sliding = true; _slideT = 0; _slideDir = _vel.normalized; Services.Audio.PlayAt(Cues.Slide, _t.position, 0.7f, 1f, _t); return true;
        }
        void EndSlide() { if (!Sliding) return; Sliding = false; _slideReady = Time.time + 0.35f; }

        // ---------------------------------------------------------------- movement
        public void Step(float now, float dt)
        {
            if (dt <= 0) return;
            if (_onLink) { StepLink(now, dt); return; }
            if (_going && _agent.isOnOffMeshLink) { var d = _agent.currentOffMeshLinkData; BeginLink((d.startPos - _t.position).sqrMagnitude > (d.endPos - _t.position).sqrMagnitude ? d.startPos : d.endPos, false); StepLink(now, dt); return; }

            var pos = _t.position; var wish = Vector3.zero;
            if (_steer.sqrMagnitude > 0.01f) wish = Vector3.ClampMagnitude(_steer, 1f);
            else if (_going)
            {
                var to = _agent.steeringTarget - pos; to.y = 0; Measure();
                if (Remaining < _stopAt) { _going = false; _agent.ResetPath(); }
                else if (now < _nudgeUntil) wish = _nudge;
                else if (to.sqrMagnitude > 0.0025f) wish = to.normalized;
                else _agent.Move(to); // Onto the corner itself: the agent strikes it off only within a centimetre, and legs that stop just short of it wait there for good.
            }
            var steering = _steer.sqrMagnitude > 0.01f; _steer = Vector3.zero;
            // Now and then the agent stands on the start of a jump without noticing. Take it ourselves, or look for another way.
            _idle = _going && !steering && wish == Vector3.zero ? _idle + dt : 0f;
            if (_idle > 0.1f) { if (NextCorner(pos, out var jump)) { BeginLink(jump, true); StepLink(now, dt); return; } if (_idle > 0.6f) { _idle = 0; _going = false; _nextPath = 0; _agent.Warp(pos); } }

            var w = _b.Gun.Def; var scale = (w ? w.moveScale : 1f) * _b.MoveScale; var face = Quaternion.Euler(0, _b.Aim.Angles.x, 0) * Vector3.forward; var ahead = Vector3.Dot(wish.normalized, face);
            Sprinting = Grounded && !Sliding && !steering && _going && Pace == Pace.Sprint && ahead > 0.6f && WantStance == Stance.Stand && Stance == Stance.Stand && !_b.Gun.BlocksSprint;
            if (Sprinting) LastSprint = now;
            Stance = Sliding ? Stance.Crouch : WantStance;
            var top = Sprinting ? Sprint : Stance == Stance.Crouch ? CrouchSpeed : Stance == Stance.Prone ? ProneSpeed : ahead >= 0 ? Mathf.Lerp(Strafe, Run, ahead) : Mathf.Lerp(Strafe, Back, -ahead);
            if (Pace == Pace.Walk && !Sprinting) top *= 0.55f;
            top *= scale * Mathf.Lerp(1f, w ? w.adsMoveScale : 0.65f, _b.Gun.Ads);

            if (Sliding)
            {
                _slideT += dt / SlideTime; if (wish.sqrMagnitude > 0.1f) _slideDir = Vector3.RotateTowards(_slideDir, wish.normalized, 1.2f * dt, 0f);
                _vel = _slideDir * Mathf.Lerp(SlideStart, SlideEnd, _slideT); if (_slideT >= 1f) EndSlide();
            }
            else _vel = Vector3.MoveTowards(_vel, wish * top, (Grounded ? Accel : AirAccel) * dt);

            var push = Separation(pos); var step = (_vel + push) * dt; _agent.Move(step); var next = _agent.nextPosition;
            var moved = next - pos; moved.y = 0; var asked = step.magnitude; Blocked = asked > 0.004f && moved.magnitude < asked * 0.35f;
            if (asked > 0.001f && moved.magnitude < asked * 0.8f) _vel = Vector3.Lerp(_vel, moved / dt, 0.5f);
            Vertical(now, dt, ref next);
            _t.position = next; EyeHeight = Smooth.Damp(EyeHeight, Sliding ? SlideEye : Stance == Stance.Stand ? StandEye : Stance == Stance.Crouch ? CrouchEye : ProneEye, 0.05f, dt); Fit();
            WatchForSticking(now, dt, steering ? Vector3.zero : wish, next);
        }

        /// <summary>Comes to rest without doing anything else.</summary>
        public void Settle(float dt) { _vel = Vector3.MoveTowards(_vel, Vector3.zero, Accel * dt); Sprinting = Sliding = false; if (_onLink) return; var next = _t.position; Vertical(Time.time, dt, ref next); _t.position = next; }

        void Vertical(float now, float dt, ref Vector3 next)
        {
            var ground = next.y; if (Physics.Raycast(new Vector3(next.x, next.y + 0.9f, next.z), Vector3.down, out var h, 1.9f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) ground = h.point.y;
            if (Grounded) { next.y = Mathf.Abs(ground - _t.position.y) > 1.2f ? ground : Smooth.Damp(_t.position.y, ground, 0.025f, dt); return; }
            _vy -= Gravity * dt; next.y = _t.position.y + _vy * dt;
            if (_vy <= 0 && next.y <= ground) { next.y = ground; _vy = 0; Grounded = true; }
        }

        /// <summary>Shoulders: people do not walk through each other.</summary>
        Vector3 Separation(Vector3 pos)
        {
            var push = Vector3.zero; var all = Actor.All;
            for (var i = 0; i < all.Count; i++)
            {
                var a = all[i]; if (a == _b || !a.IsAlive) continue;
                var d = pos - a.transform.position; if (Mathf.Abs(d.y) > 1.5f) continue; d.y = 0; var m = d.sqrMagnitude; if (m > 0.81f) continue;
                var n = m > 0.0001f ? d / Mathf.Sqrt(m) : Quaternion.Euler(0, _b.Id * 77f, 0) * Vector3.forward;
                push += (n + Vector3.Cross(Vector3.up, n) * 0.35f) * ((0.9f - Mathf.Sqrt(m)) * 5f);
            }
            return Vector3.ClampMagnitude(push, 3f);
        }

        void Fit()
        {
            var h = Stance == Stance.Stand ? 1.8f : Stance == Stance.Crouch ? 1.25f : 0.7f; if (Mathf.Approximately(_capsule.height, h)) return;
            _capsule.height = h; _capsule.center = new Vector3(0, h / 2, 0);
        }

        // ---------------------------------------------------------------- jumps, drops and mantles
        void BeginLink(Vector3 to, bool own)
        {
            _onLink = true; _ownLink = own; _idle = 0; _linkA = _t.position; _linkB = to;
            EndSlide(); Sprinting = false; Stance = Stance.Stand; _linkT = 0; var rise = _linkB.y - _linkA.y; var flat = new Vector2(_linkB.x - _linkA.x, _linkB.z - _linkA.z).magnitude; _climb = rise > 0.6f;
            if (_climb) { _linkTime = 0.3f + 0.14f * rise; Services.Audio.PlayAt(Cues.Mantle, _linkA, 0.6f, 1f, _t); if (_b.Body) _b.Body.PlayClimb(_linkA, _linkB, _linkTime); GameEvents.RaiseAct(new ActEvent { Actor = _b, Act = BodyAct.Climb, Seconds = _linkTime, From = _linkA, To = _linkB }); }
            else
            {
                // A flat gap gets a real jump, a drop just a step off the edge; the arc is solved so it lands on the spot.
                _linkVy = rise < -0.6f && flat < 2.2f ? 1.5f : JumpSpeed; _linkTime = (_linkVy + Mathf.Sqrt(Mathf.Max(0.01f, _linkVy * _linkVy - 2f * Gravity * rise))) / Gravity;
                if (flat / _linkTime > 9.5f) { _linkTime = flat / 9.5f; _linkVy = (rise + 0.5f * Gravity * _linkTime * _linkTime) / _linkTime; }
            }
        }
        void StepLink(float now, float dt)
        {
            _linkT += dt / _linkTime; var k = Mathf.Clamp01(_linkT); var p = Vector3.Lerp(_linkA, _linkB, _climb ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.35f, 1f, k)) : k); var old = _t.position;
            if (_climb) p.y = Mathf.Lerp(_linkA.y, _linkB.y, Mathf.SmoothStep(0, 1, k / 0.7f)); else { var t = k * _linkTime; p.y = _linkA.y + _linkVy * t - 0.5f * Gravity * t * t; }
            var v = (p - old) / dt; _vel = new Vector3(v.x, 0, v.z); _vy = v.y; Grounded = false; Sprinting = false; _t.position = p; EyeHeight = Smooth.Damp(EyeHeight, _climb ? CrouchEye : StandEye, 0.06f, dt); _steer = Vector3.zero;
            if (_linkT < 1f) return;
            _t.position = _linkB; _onLink = false; Grounded = true; _vy = 0; _vel = Vector3.ClampMagnitude(_vel, Run); if (_ownLink) { _agent.Warp(_linkB); _going = false; _nextPath = 0; } else { if (_agent.isOnOffMeshLink) _agent.CompleteOffMeshLink(); _agent.nextPosition = _linkB; } _anchor = _linkB; _wanting = 0;
        }

        // ---------------------------------------------------------------- path helpers
        void Measure() { Remaining = _agent.hasPath && !float.IsInfinity(_agent.remainingDistance) ? _agent.remainingDistance : Vector3.Distance(_t.position, _goal); }

        /// <summary>A point this far along the path, for looking where one is going. Falls back to straight ahead.</summary>
        public Vector3 Ahead(float metres)
        {
            var from = _t.position; if (!_going || _cornerCount < 2) return from + Quaternion.Euler(0, _b.Aim.Angles.x, 0) * Vector3.forward * metres;
            var next = _agent.steeringTarget; var i = 1; var best = float.MaxValue;
            for (var k = 1; k < _cornerCount; k++) { var d = (_corners[k] - next).sqrMagnitude; if (d < best) { best = d; i = k; } }
            for (; i < _cornerCount; i++)
            {
                var seg = Vector3.Distance(from, _corners[i]); if (seg >= metres) return Vector3.Lerp(from, _corners[i], metres / seg);
                metres -= seg; from = _corners[i];
            }
            return from;
        }
        bool NextCorner(Vector3 pos, out Vector3 to)
        {
            to = default; for (var i = 0; i < _cornerCount - 1; i++) if ((_corners[i] - pos).sqrMagnitude < 0.25f && (_corners[i + 1] - pos).sqrMagnitude is > 0.5f and < 36f && NavMesh.Raycast(pos, _corners[i + 1], out _, NavMesh.AllAreas)) { to = _corners[i + 1]; return true; }
            return false;
        }
        /// <summary>Length of the path found by the last GoTo.</summary>
        public float PathLength() { var l = 0f; for (var i = 1; i < _cornerCount; i++) l += Vector3.Distance(_corners[i - 1], _corners[i]); return l; }

        /// <summary>
        /// On a path: first sidestep, then give the goal back to the brain, and as a last resort jump to a free spot close by, never across an edge or a wall. The footwork of a fight goes back and forth
        /// on the spot because it means to, and minds walls itself (Blocked): taken for sticking, it threw bots two metres aside in the middle of a duel, once out of the map.
        /// </summary>
        void WatchForSticking(float now, float dt, Vector3 wish, Vector3 pos)
        {
            if ((pos - _anchor).sqrMagnitude > 0.6f) { _anchor = pos; _wanting = 0; if (now - _lastStuck > 5f) _stuckCount = 0; return; }
            if (wish.sqrMagnitude < 0.2f || Stance == Stance.Prone) { _wanting = Mathf.Max(0, _wanting - dt); return; }
            _wanting += dt; if (_wanting < 0.9f) return;
            _wanting = 0; _lastStuck = now; _stuckCount++; Unstuck++; _nextPath = 0;
            var side = Vector3.Cross(Vector3.up, wish.normalized) * (Random.value < 0.5f ? 1 : -1); _nudge = (side - wish.normalized * 0.4f).normalized; _nudgeUntil = now + 0.4f;
            if (_stuckCount == 2) { Failed = true; _going = false; }
            else if (_stuckCount > 3 && NavMesh.SamplePosition(pos + _nudge * 2f, out var hit, 2f, NavMesh.AllAreas) && !NavMesh.Raycast(pos, hit.position, out _, NavMesh.AllAreas)) { _agent.Warp(hit.position); _t.position = hit.position; _going = false; _stuckCount = 0; }
        }
    }
}
