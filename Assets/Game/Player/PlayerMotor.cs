using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What the motor needs each frame. Presses are latched inside, so none is lost between steps.</summary>
    public struct MoveInput
    {
        /// <summary>x right, y forward, length up to 1.</summary>
        public Vector2 Move;
        public float Yaw;
        public bool JumpDown, JumpHeld, CrouchDown, CrouchHeld, ProneDown, SprintDown, SprintHeld;
        public bool ToggleCrouch, AutoSprint;
        /// <summary>The weapon vetoes sprinting: aiming, firing, reloading.</summary>
        public bool NoSprint;
        public bool Downed;
        /// <summary>Multipliers, 1 = normal: weapon and perks, sprint perk, aiming.</summary>
        public float Speed, SprintSpeed, Aim;
    }

    /// <summary>
    /// The player's body: a capsule swept through the world once per rendered frame, never in FixedUpdate.
    /// On the ground the capsule floats a step height above the floor while a sphere probe holds its height, so kerbs, stairs and rubble
    /// pass underneath and never catch it. In the air the whole capsule collides. Long frames are cut into equal short steps and the
    /// jump and slide are integrated in closed form, so 30 and 240 fps take the same path.
    /// </summary>
    public sealed class PlayerMotor
    {
        const float Skin = 0.012f, LongestStep = 1f / 120f;
        const QueryTriggerInteraction NoTriggers = QueryTriggerInteraction.Ignore;
        static readonly Collider[] Touching = new Collider[16];

        enum Floor { None, Blocked, Walkable }
        struct Ledge { public Vector3 End; public float Height, Edge; public bool Over; }

        public readonly MovementTuning T;
        readonly CapsuleCollider _body; readonly Actor _self; readonly float _minUp;
        readonly Vector3[] _planes = new Vector3[8]; int _planeCount;

        public Vector3 Position, Velocity;
        public Stance Stance { get; private set; }
        public bool Grounded { get; private set; } = true;
        public bool Sprinting { get; private set; }
        public bool TacSprinting { get; private set; }
        public bool Sliding { get; private set; }
        public bool Vaulting { get; private set; }
        public bool Mantling => _mantleTime > 0f;
        /// <summary>0-1 through the current mantle.</summary>
        public float MantleT => _mantleU;
        public float MantleHeight => _ledge.Height;
        /// <summary>Of the current mantle: where the feet left, where they will stand, seconds from one to the other.</summary>
        public Vector3 MantleFrom => _mantleFrom; public Vector3 MantleEnd => _ledge.End; public float MantleSeconds => _mantleTime;
        public float TacLeft { get; private set; } = 1f;
        public Vector3 GroundNormal { get; private set; } = Vector3.up;
        public Collider Ground { get; private set; }
        public float AirTime => Grounded ? 0f : _air;
        public float SlideT => Sliding ? Mathf.Clamp01(_slideT / T.slideTime) : 0f;
        /// <summary>Footfalls so far. The fraction is how far into the current stride the body is.</summary>
        public float Strides;
        /// <summary>Height the eye still has to make up after stepping over something. The camera eases it to zero.</summary>
        public float StepDebt;

        public float Height => T.Height(Stance, Sliding);
        public float Eye => T.Eye(Stance, Sliding);
        public float Speed => Curve.Flat(Velocity).magnitude;
        float Radius => Stance == Stance.Prone && !Sliding ? 0.22f : T.radius;
        float Clearance => Mathf.Min(T.stepHeight, Height - 2f * Radius - 0.01f);

        public event Action Jumped, SlideStarted, SlideEnded;
        /// <summary>Impact speed, metres fallen.</summary>
        public event Action<float, float> Landed;
        /// <summary>Ledge height, and whether it is a vault at speed.</summary>
        public event Action<float, bool> Mantled;

        float _jumpBuffer, _air, _peak, _floorY, _sinceSlide = 99f, _sinceSprint = 99f, _sinceSprintPress = 99f, _speedScale = 1f;
        bool _jumping, _wantTac, _standWhenFree, _slideQueued;
        float _slideT, _slideFrom, _slideExtra, _slideKeep; Vector3 _slideDir;
        Ledge _ledge; float _mantleTime, _mantleU, _mantleExit; Vector3 _mantleFrom;
        float _lungeLeft, _lungeExit; Vector3 _lunge;

        public PlayerMotor(MovementTuning tuning, CapsuleCollider body, Actor self = null)
        {
            T = tuning; _body = body; _self = self; _minUp = Mathf.Cos(tuning.maxSlope * Mathf.Deg2Rad); Shape();
        }

        public void Teleport(Vector3 position)
        {
            Position = position; Velocity = Vector3.zero; Sliding = Sprinting = TacSprinting = Vaulting = false; _mantleTime = 0f; _lungeLeft = 0f; _standWhenFree = _slideQueued = _wantTac = _jumping = false;
            Stance = Stance.Stand; TacLeft = 1f; _sinceSlide = 99f; _jumpBuffer = 0f; StepDebt = 0f; _air = 0f; _peak = _floorY = position.y; Shape();
            Grounded = Probe(Clearance, 0.3f, out var y, out var n, out var c) == Floor.Walkable;
            if (Grounded) { Position.y = _peak = _floorY = y; GroundNormal = n; Ground = c; }
        }

        /// <summary>Throws the body at something for a moment: the melee lunge.</summary>
        public void Lunge(Vector3 velocity, float seconds, float after = 99f)
        {
            if (Mantling) return;
            _lungeExit = Mathf.Min(after, Mathf.Clamp(Speed, T.run, T.slideJumpCap)); _lunge = Curve.Flat(velocity); _lungeLeft = seconds; if (Sliding) EndSlide(true);
        }

        /// <summary>The lunge drives the body while it lasts and leaves only the speed that was there before it.</summary>
        Vector3 LungeStep(float h) { _lungeLeft -= h; return _lungeLeft > 1e-5f ? _lunge : Vector3.ClampMagnitude(_lunge, _lungeExit); }

        /// <summary>Back on the feet, at once or as soon as there is headroom.</summary>
        public void StandUp() { if (Stance != Stance.Stand && !Sliding && !Mantling) Rise(Stance.Stand); }

        public void Tick(in MoveInput i, float dt)
        {
            if (dt <= 0f) return;
            _speedScale = i.Speed; _sinceSprintPress += dt;
            if (i.JumpDown) _jumpBuffer = T.jumpBuffer;
            Presses(i);
            var n = Mathf.Max(1, Mathf.CeilToInt(dt / LongestStep - 0.01f)); var h = dt / n;
            for (var k = 0; k < n; k++) Step(i, h);
        }

        void Presses(in MoveInput i)
        {
            if (i.Downed) { if (Sliding) EndSlide(false); _slideQueued = false; if (Stance != Stance.Prone) SetStance(Stance.Prone); return; }
            if (i.SprintDown)
            {
                // With auto-sprint on the key has nothing else to do, so one press is enough for a tactical sprint.
                if ((_sinceSprintPress < T.doubleTap || i.AutoSprint) && TacLeft > 0.2f) _wantTac = true;
                _sinceSprintPress = 0f;
                if (Stance != Stance.Stand && !Sliding && i.Move.y > 0.3f) Rise(Stance.Stand);
            }
            if (i.CrouchDown)
            {
                _standWhenFree = false;
                if (Mantling) EndMantle(false);
                else if (Sliding) EndSlide(true);
                else if (!Grounded && Stance == Stance.Stand && Speed > T.run) _slideQueued = true;
                else if (CanSlide(i)) StartSlide();
                else if (Stance == Stance.Stand) SetStance(Stance.Crouch);
                else Rise(Stance == Stance.Prone ? Stance.Crouch : Stance.Stand);
            }
            else if (!i.CrouchHeld)
            {
                if (!i.ToggleCrouch && Stance == Stance.Crouch && !Sliding) Rise(Stance.Stand);
                if (!i.ToggleCrouch) _slideQueued = false;
            }
            if (i.ProneDown && !Mantling) { if (Sliding) EndSlide(false); if (Stance == Stance.Prone) Rise(Stance.Stand); else SetStance(Stance.Prone); }
        }

        bool CanSlide(in MoveInput i) => Grounded && Stance == Stance.Stand && i.Move.y > 0.1f && (Sprinting || _sinceSprint < 0.12f || Speed > T.run * 1.15f);

        void SetStance(Stance s) { Stance = s; _standWhenFree = false; Shape(); }

        /// <summary>Gets up if there is headroom, otherwise as soon as there is.</summary>
        void Rise(Stance to)
        {
            if (Fits(Position, T.Height(to, false))) SetStance(to);
            else { if (Stance == Stance.Prone && to == Stance.Stand && Fits(Position, T.crouchHeight)) SetStance(Stance.Crouch); _standWhenFree = to == Stance.Stand; }
        }

        void Shape()
        {
            if (!_body) return;
            var c = Clearance; _body.radius = Radius; _body.height = Height - c; _body.center = new Vector3(0f, (Height + c) * 0.5f, 0f);
        }

        void Step(in MoveInput i, float h)
        {
            if (!Sliding) _sinceSlide += h;
            if (Mantling) { MantleStep(i, h); return; }
            if (!Grounded) _air += h;
            if (_standWhenFree && Fits(Position, T.standHeight)) SetStance(Stance.Stand);
            Sprint(i, h);
            if (_jumpBuffer > 0f) { TryJump(i); _jumpBuffer -= h; }
            else if (!Grounded && i.JumpHeld && !i.Downed && _air > 0.1f && i.Move.y > 0.3f && FindLedge(Wish(i, out _), 0.3f + Speed * 0.03f, out var ledge)) StartMantle(ledge);
            if (Mantling) return;
            if (Grounded) GroundStep(i, h); else AirStep(i, h);
            PushFromActors(h);
        }

        // ---------------------------------------------------------------- speed

        static Vector3 Wish(in MoveInput i, out float amount)
        {
            amount = Mathf.Min(1f, i.Move.magnitude); if (amount < 0.01f) { amount = 0f; return Vector3.zero; }
            return Quaternion.Euler(0f, i.Yaw, 0f) * new Vector3(i.Move.x, 0f, i.Move.y).normalized;
        }

        float TopSpeed(in MoveInput i)
        {
            if (i.Downed) return T.downed;
            if (Stance == Stance.Prone) return T.prone;
            if (Stance == Stance.Crouch) return T.crouch * i.Speed * Mathf.Sqrt(i.Aim);
            if (Sprinting) return (TacSprinting ? T.tacSprint : T.sprint) * i.Speed * i.SprintSpeed;
            var m = i.Move.normalized; var x = m.x / T.strafe; var y = m.y / (m.y >= 0f ? T.run : T.backpedal); var len = Mathf.Sqrt(x * x + y * y);
            return len < 1e-4f ? 0f : i.Speed * i.Aim / len;
        }

        void Sprint(in MoveInput i, float h)
        {
            var ahead = i.Move.y > 0.3f && i.Move.y > Mathf.Abs(i.Move.x) * 0.55f;
            var want = (i.SprintHeld || i.AutoSprint) && ahead && !i.NoSprint && !i.Downed && !Sliding && Stance == Stance.Stand;
            Sprinting = want && (Grounded || Sprinting || _sinceSprint < 0.5f);
            if (Sprinting) _sinceSprint = 0f; else { _sinceSprint += h; if (_sinceSprint > 0.25f) _wantTac = false; }
            TacSprinting = Sprinting && _wantTac && TacLeft > 0f;
            TacLeft = Mathf.Clamp01(TacLeft + (TacSprinting ? -h / T.tacTime : h / T.tacRecharge));
            if (TacLeft <= 0f) _wantTac = false;
        }

        Vector3 GroundVelocity(Vector3 v, in MoveInput i, float h)
        {
            if (_lungeLeft > 0f) return LungeStep(h);
            var wish = Wish(i, out var amount); var top = TopSpeed(i) * amount; var speed = v.magnitude; float rate;
            if (amount <= 0f) rate = Mathf.Max(speed, T.run) / T.stopTime;
            else
            {
                var along = speed > 0.1f ? Vector3.Dot(v / speed, wish) : 1f;
                // Up to four times as eager against the current direction, so a full reversal takes little longer than a start.
                rate = Mathf.Max(top, 1f) / T.accelTime * (2.5f - 1.5f * along);
                if (speed > top + 0.05f && along > 0.5f) rate = Mathf.Lerp(rate, T.overspeedDecel, (along - 0.5f) * 2f);
            }
            return Vector3.MoveTowards(v, wish * top, rate * h);
        }

        /// <summary>Strong steering that turns speed instead of adding it.</summary>
        Vector3 AirVelocity(Vector3 v, in MoveInput i, float h)
        {
            if (_lungeLeft > 0f) return LungeStep(h);
            var wish = Wish(i, out var amount); if (amount <= 0f) return v;
            var limit = Mathf.Max(v.magnitude, TopSpeed(i) * amount);
            return Vector3.ClampMagnitude(v + wish * (T.airAccel * amount * h), limit);
        }

        // ---------------------------------------------------------------- slide

        void StartSlide()
        {
            var speed = Speed; if (speed < 0.5f) return;
            _slideDir = Curve.Flat(Velocity) / speed; _slideT = 0f; _slideExtra = 0f; _slideKeep = 1f;
            var full = T.slideSpeed * _speedScale;
            _slideFrom = _sinceSlide >= T.slideCooldown ? Mathf.Max(full, speed) : Mathf.Clamp(speed, T.slideEndSpeed, full);
            Sliding = true; Sprinting = TacSprinting = _wantTac = _slideQueued = false; Stance = Stance.Crouch; Shape(); SlideStarted?.Invoke();
        }

        void EndSlide(bool stand)
        {
            if (!Sliding) return;
            Sliding = false; _sinceSlide = 0f; Shape(); if (stand) Rise(Stance.Stand); SlideEnded?.Invoke();
        }

        float SlideSpeed(float t) => Mathf.Lerp(_slideFrom, Mathf.Min(T.slideEndSpeed, _slideFrom), Mathf.Pow(Mathf.Clamp01(t / T.slideTime), T.slideEase));
        float SlideDistance(float t)
        {
            var u = Mathf.Clamp01(t / T.slideTime);
            return _slideFrom * u * T.slideTime - (_slideFrom - Mathf.Min(T.slideEndSpeed, _slideFrom)) * T.slideTime * Mathf.Pow(u, T.slideEase + 1f) / (T.slideEase + 1f);
        }

        Vector3 SlideDelta(in MoveInput i, float h)
        {
            var wish = Wish(i, out var amount);
            if (amount > 0f && Vector3.Dot(wish, _slideDir) > -0.3f) _slideDir = Vector3.RotateTowards(_slideDir, wish, T.slideSteer * Mathf.Deg2Rad * amount * h, 0f);
            // Downhill slides run faster and longer, uphill ones die early. Zero on the flat.
            var down = GroundNormal.x * _slideDir.x + GroundNormal.z * _slideDir.z; var clock = Mathf.Clamp(1f - down * 2.5f, 0.35f, 1.6f);
            _slideExtra = Mathf.Clamp(_slideExtra + down * T.gravity * 0.5f * h, -4f, 4f);
            var t = Mathf.Min(_slideT + h * clock, T.slideTime); var d = (SlideDistance(t) - SlideDistance(_slideT)) / clock + _slideExtra * h; _slideT = t;
            Velocity = _slideDir * ((SlideSpeed(t) + _slideExtra) * _slideKeep);
            return _slideDir * (d * _slideKeep);
        }

        // ---------------------------------------------------------------- ground and air

        void GroundStep(in MoveInput i, float h)
        {
            Vector3 delta;
            if (Sliding) delta = SlideDelta(i, h);
            else { var v = Curve.Flat(Velocity); var next = GroundVelocity(v, i, h); Velocity = next; delta = (v + next) * (0.5f * h); }
            var safe = Position; Unstick();
            var start = Position; var wanted = Velocity;
            Slide(delta, Clearance, false);
            var floor = Probe(Clearance, T.stepHeight, out var y, out var normal, out var collider);
            if (floor == Floor.Blocked)
            {
                // The foot of a slope too steep to climb, or a kerb just too high: go again with the whole capsule so it counts as a wall.
                Position = start; Velocity = wanted; Slide(delta, 0.06f, false);
                floor = Probe(Clearance, T.stepHeight, out y, out normal, out collider);
                if (floor == Floor.Blocked && !Under(0.1f, out y, out normal, out collider)) { Position = safe; Velocity = Vector3.zero; return; }
            }
            var moved = Position - start; moved.y = 0f;
            if (floor == Floor.None && !Under(0.1f, out y, out normal, out collider))
            {
                // Off an edge, carrying the climb of the ramp that led here.
                var n = GroundNormal; Velocity.y = Mathf.Clamp(-(n.x * Velocity.x + n.z * Velocity.z) / n.y, -5f, 3.5f);
                Grounded = false; _air = 0f; _jumping = false; _peak = Position.y; if (Sliding) EndSlide(!i.CrouchHeld); return;
            }
            var slope = -(GroundNormal.x * moved.x + GroundNormal.z * moved.z) / GroundNormal.y; var step = y - start.y - slope;
            if (Mathf.Abs(step) > 0.003f) StepDebt = Mathf.Clamp(StepDebt - step, -0.6f, 0.6f);
            Position.y = _floorY = _peak = y; GroundNormal = normal; Ground = collider;
            if (Sliding)
            {
                var kept = wanted.sqrMagnitude > 0.01f ? Speed / wanted.magnitude : 1f;
                if (kept < 0.995f && Speed > 0.1f) { _slideKeep *= kept; _slideDir = Curve.Flat(Velocity).normalized; }
                if (_slideT >= T.slideTime || Speed < 2.5f) EndSlide(!i.CrouchHeld);
            }
            else Strides += moved.magnitude / StrideLength(Speed);
        }

        /// <summary>Metres per footfall. Longer strides at speed, so the cadence stays human.</summary>
        public static float StrideLength(float speed) => 0.75f + 0.19f * speed;

        void AirStep(in MoveInput i, float h)
        {
            var v = Curve.Flat(Velocity); var next = AirVelocity(v, i, h); var vy = Velocity.y;
            var delta = (v + next) * (0.5f * h) + Vector3.up * (vy * h - 0.5f * T.gravity * h * h);
            Velocity = next + Vector3.up * Mathf.Max(vy - T.gravity * h, -50f);
            Unstick();
            // Sweeps ignore what they start inside, so feet pressed into the floor by something above must come out first.
            if (Under(0f, out var y, out var normal, out var floor) && y > Position.y + 0.001f) { if (Velocity.y <= 0f) { Land(y, normal, floor); return; } Position.y = y; }
            Slide(delta, 0f, true); _peak = Mathf.Max(_peak, Position.y);
        }

        void TryJump(in MoveInput i)
        {
            if (i.Downed) { _jumpBuffer = 0f; return; }
            if (Stance == Stance.Prone) { _jumpBuffer = 0f; Rise(Stance.Stand); return; }
            if (i.Move.y > 0.3f && FindLedge(Wish(i, out _), Grounded ? 0.45f + Speed * 0.13f : 0.35f, out var ledge)) { _jumpBuffer = 0f; StartMantle(ledge); return; }
            if (!Grounded && (_jumping || _air > T.coyote)) return;
            if (Stance != Stance.Stand && !Fits(Position, T.standHeight)) return;
            var flat = Curve.Flat(Velocity);
            if (Sliding) { flat = Vector3.ClampMagnitude(flat, T.slideJumpCap); EndSlide(false); }
            SetStance(Stance.Stand); _jumpBuffer = 0f; _slideQueued = false; _jumping = true; Grounded = false; _air = 0f; _peak = Position.y;
            Velocity = flat + Vector3.up * T.JumpVelocity; Jumped?.Invoke();
        }

        void Land(float y, Vector3 normal, Collider floor)
        {
            var impact = -Velocity.y; Velocity.y = 0f; Position.y = y; var drop = _peak - y;
            Grounded = true; _jumping = false; GroundNormal = normal; Ground = floor; _floorY = _peak = y;
            Landed?.Invoke(impact, drop);
            if (_slideQueued && Stance == Stance.Stand && Speed > T.run * 0.9f) StartSlide();
            _slideQueued = false;
        }

        // ---------------------------------------------------------------- collision

        /// <summary>Moves by delta and slides along whatever is in the way, taking the blocked part out of Velocity.</summary>
        void Slide(Vector3 delta, float bottom, bool air)
        {
            _planeCount = 0;
            for (var n = 0; n < 6; n++)
            {
                var distance = delta.magnitude; if (distance < 1e-6f) return;
                var dir = delta / distance;
                if (!Sweep(bottom, Height, Radius, dir, distance + Skin, out var hit)) { Position += delta; return; }
                var travel = Mathf.Clamp(hit.distance - Skin / Mathf.Max(0.1f, -Vector3.Dot(dir, hit.normal)), 0f, distance);
                Position += dir * travel; delta -= dir * travel;
                var normal = hit.normal;
                if (air)
                {
                    if (Velocity.y <= 0f && normal.y > 0.05f && (Probe(Clearance, 0.06f, out var y, out var floorNormal, out var floor) == Floor.Walkable || Under(0.06f, out y, out floorNormal, out floor)))
                    {
                        Land(y, floorNormal, floor); delta.y = 0f; air = false; bottom = Clearance; continue;
                    }
                    if (Velocity.y < 2.5f && normal.y > -0.1f && StepUpInAir(Curve.Flat(dir))) return;
                }
                else if (bottom > 0.1f || !Walkable(hit, out _))
                {
                    normal.y = 0f; if (normal.sqrMagnitude < 1e-4f) { Velocity = Vector3.zero; return; }
                    normal.Normalize();
                }
                if (_planeCount < _planes.Length) _planes[_planeCount++] = normal;
                delta = Clip(delta); Velocity = Clip(Velocity);
            }
        }

        /// <summary>Removes the part of v that runs into the planes met so far; two planes leave the crease between them.</summary>
        Vector3 Clip(Vector3 v)
        {
            for (var a = 0; a < _planeCount; a++)
            {
                var into = Vector3.Dot(v, _planes[a]); if (into >= 0f) continue;
                var along = v - _planes[a] * into;
                for (var b = 0; b < _planeCount; b++)
                {
                    if (b == a || Vector3.Dot(along, _planes[b]) >= -1e-5f) continue;
                    var crease = Vector3.Cross(_planes[a], _planes[b]).normalized; along = crease * Vector3.Dot(v, crease);
                    for (var c = 0; c < _planeCount; c++) if (c != a && c != b && Vector3.Dot(along, _planes[c]) < -1e-5f) return Vector3.zero;
                    break;
                }
                return along;
            }
            return v;
        }

        /// <summary>At the top of a jump, feet just short of a ledge still make it onto it.</summary>
        bool StepUpInAir(Vector3 dir)
        {
            if (dir.sqrMagnitude < 1e-6f) return false;
            var from = Position; Position += dir.normalized * 0.12f;
            if (Probe(T.airStep, 0f, out var y, out var normal, out var floor) == Floor.Walkable && y > from.y && Fits(new Vector3(Position.x, y, Position.z), Height))
            {
                StepDebt = Mathf.Clamp(StepDebt - (y - from.y), -0.6f, 0.6f); Land(y, normal, floor); return true;
            }
            Position = from; return false;
        }

        bool Sweep(float bottom, float height, float radius, Vector3 dir, float distance, out RaycastHit hit)
        {
            var low = bottom + radius; var a = Position; a.y += low; var b = Position; b.y += Mathf.Max(low + 0.01f, height - radius);
            return Physics.CapsuleCast(a, b, radius, dir, out hit, distance, Layers.MoveMask, NoTriggers);
        }

        Floor Probe(float up, float down, out float y, out Vector3 normal, out Collider floor)
        {
            var r = Radius - 0.02f; var from = Position; from.y += up + r; y = Position.y; normal = Vector3.up; floor = null;
            if (!Physics.SphereCast(from, r, Vector3.down, out var hit, up + down, Layers.MoveMask, NoTriggers)) return Floor.None;
            y = from.y - hit.distance - r; floor = hit.collider;
            if (!Walkable(hit, out normal)) return y > Position.y + 0.01f ? Floor.Blocked : Floor.None;
            return hit.point.y - Position.y > T.stepHeight + 0.02f ? Floor.Blocked : Floor.Walkable;
        }

        /// <summary>The floor straight under the middle of the body: the answer when something beside the feet hides it from the wide probe.</summary>
        bool Under(float down, out float y, out Vector3 normal, out Collider floor)
        {
            y = Position.y; normal = Vector3.up; floor = null; var up = Clearance;
            if (!Physics.Raycast(Position + Vector3.up * up, Vector3.down, out var hit, up + down, Layers.MoveMask, NoTriggers) || hit.normal.y < _minUp) return false;
            y = hit.point.y; normal = hit.normal; floor = hit.collider; return true;
        }

        /// <summary>A round body on a sharp edge reports a slanted normal; look at the top face behind the edge instead.</summary>
        bool Walkable(in RaycastHit hit, out Vector3 normal)
        {
            normal = hit.normal; if (normal.y >= _minUp) return true;
            var side = Curve.Flat(normal); if (side.sqrMagnitude < 1e-6f) return false;
            if (!Physics.Raycast(hit.point - side.normalized * 0.02f + Vector3.up * 0.05f, Vector3.down, out var top, 0.1f, Layers.MoveMask, NoTriggers) || top.normal.y < _minUp) return false;
            normal = top.normal; return true;
        }

        bool Fits(Vector3 feet, float height)
        {
            var r = T.radius - 0.03f; var low = Mathf.Min(T.stepHeight, height * 0.4f) + r; var a = feet; a.y += low; var b = feet; b.y += Mathf.Max(low + 0.01f, height - r);
            return !Physics.CheckCapsule(a, b, r, Layers.MoveMask, NoTriggers);
        }

        /// <summary>Pushes the body out of anything it overlaps: after standing up beside a wall, or when a door moves into it.</summary>
        void Unstick()
        {
            if (!_body) return;
            for (var pass = 0; pass < 3; pass++)
            {
                var low = Clearance + Radius; var a = Position; a.y += low; var b = Position; b.y += Mathf.Max(low + 0.01f, Height - Radius); var moved = false;
                var n = Physics.OverlapCapsuleNonAlloc(a, b, Radius, Touching, Layers.MoveMask, NoTriggers);
                for (var k = 0; k < n; k++)
                {
                    var t = Touching[k].transform;
                    if (!Physics.ComputePenetration(_body, Position, Quaternion.identity, Touching[k], t.position, t.rotation, out var dir, out var depth)) continue;
                    var push = dir * (depth + 0.002f);
                    // Never down through the floor: something leaning over the body may only squeeze it sideways.
                    if (push.y < 0f && Physics.Raycast(Position + Vector3.up * 0.3f, Vector3.down, out var floor, 0.3f - push.y, Layers.MoveMask, NoTriggers)) push.y = Mathf.Max(push.y, Mathf.Min(0f, 0.3f - floor.distance));
                    Position += push; var into = Vector3.Dot(Velocity, dir); if (into < 0f) Velocity -= dir * into; moved = true;
                }
                if (!moved) return;
            }
        }

        /// <summary>Other fighters are soft: you cannot walk through an enemy, but one that walks into you moves you aside instead of trapping you.</summary>
        void PushFromActors(float h)
        {
            foreach (var a in Actor.All)
            {
                if (a == _self || !a.IsAlive || a.Bodiless) continue;
                var d = Position - a.transform.position; if (Mathf.Abs(d.y) > 1.6f) continue;
                d.y = 0f; var min = T.radius + 0.3f; var sq = d.sqrMagnitude; if (sq >= min * min || sq < 1e-6f) continue;
                var dist = Mathf.Sqrt(sq); var n = d / dist; var enemy = !_self || _self.IsHostileTo(a);
                var into = Vector3.Dot(Velocity, n); if (enemy && into < 0f) Velocity -= n * into;
                var keep = Velocity; Slide(n * Mathf.Min(min - dist, (enemy ? 4f : 1.5f) * h), Grounded ? Clearance : 0f, false); Velocity = keep;
            }
        }

        // ---------------------------------------------------------------- mantle and vault

        bool FindLedge(Vector3 dir, float reach, out Ledge ledge)
        {
            ledge = default; if (dir.sqrMagnitude < 0.5f) return false;
            // Something solid ahead, between knee and brow.
            const float r = 0.2f; var a = Position; a.y += T.stepHeight + r + 0.02f; var b = Position; b.y += T.mantleMax - r;
            if (!Physics.CapsuleCast(a, b, r, dir, out var wall, reach + T.radius - r, Layers.MoveMask, NoTriggers) || wall.collider.gameObject.layer == Layers.PlayerClip) return false;
            var into = -Curve.Flat(wall.normal).normalized; if (Vector3.Dot(into, dir) < 0.55f) return false;
            // Its top: drop a small sphere just behind the face.
            var edge = new Vector3(wall.point.x, Position.y, wall.point.z); var from = edge + into * 0.06f + Vector3.up * (T.mantleMax + 0.3f);
            if (!Physics.SphereCast(from, 0.08f, Vector3.down, out var top, T.mantleMax + 0.3f - T.stepHeight, Layers.MoveMask, NoTriggers) || top.collider.gameObject.layer == Layers.PlayerClip) return false;
            var h = top.point.y - Position.y;
            // Measured from the floor the jump began on, so a wall over mantleMax stays a wall however you jump at it.
            if (top.normal.y < 0.7f || h < (Grounded ? T.mantleMin : 0.2f) || h > T.mantleMax || top.point.y - _floorY > T.mantleMax + 0.02f) return false;
            var gap = wall.distance + r - T.radius; if (h > T.vaultMax && gap > 0.6f) return false;
            // Thin enough to hop over, or a surface to stand on?
            ledge.Height = h; ledge.Edge = Mathf.Max(0f, gap);
            for (var d = 0.25f; d < 1.3f && !ledge.Over; d += 0.15f)
                if (!Physics.Raycast(edge + into * d + Vector3.up * (h + 0.25f), Vector3.down, 0.6f, Layers.MoveMask, NoTriggers))
                {
                    ledge.Over = true; ledge.End = edge + into * (d + T.radius + 0.05f); ledge.End.y = top.point.y + 0.02f;
                }
            if (!ledge.Over) { ledge.End = edge + into * (T.radius + 0.08f); ledge.End.y = top.point.y; }
            var onTop = edge + into * 0.12f; onTop.y = top.point.y + 0.02f;
            if (!Fits(ledge.End, T.crouchHeight) || ledge.Over && !Fits(onTop, T.slideHeight)) return false;
            // Room to rise on this side.
            if (Sweep(Clearance, T.crouchHeight, T.radius - 0.05f, Vector3.up, h, out _)) return false;
            // And nothing thin between here and there. The sphere above does not see cloth or glass it starts in, and behind that may be a box without a door (the lorry on Outpost).
            const float thin = 0.12f; var low = Position; low.y = top.point.y + 0.05f + thin; var high = low; high.y = top.point.y + T.slideHeight - thin; var way = Curve.Flat(ledge.End - Position);
            return !Physics.CapsuleCast(low, high, thin, way.normalized, out _, way.magnitude, Layers.MoveMask, NoTriggers);
        }

        void StartMantle(in Ledge ledge)
        {
            if (Sliding) EndSlide(false);
            _ledge = ledge; _mantleFrom = Position; _mantleU = 0f; Vaulting = ledge.Height <= T.vaultMax;
            var speed = Speed; var distance = Curve.Flat(ledge.End - Position).magnitude;
            _mantleTime = Vaulting ? Mathf.Clamp(distance / Mathf.Max(speed, T.run * 0.8f), 0.24f, T.mantleFast + 0.07f) : Mathf.Lerp(T.mantleFast, T.mantleSlow, Mathf.InverseLerp(0.9f, T.mantleMax, ledge.Height));
            _mantleExit = Vaulting ? Mathf.Clamp(speed, T.run * 0.8f, T.tacSprint) : T.run * 0.75f;
            Grounded = false; _jumping = false; _slideQueued = false; _air = 0f; Mantled?.Invoke(ledge.Height, Vaulting);
        }

        void MantleStep(in MoveInput i, float h)
        {
            if (i.Move.y < -0.3f && _mantleU < 0.4f) { EndMantle(false); return; }
            var from = Position; _mantleU = Mathf.Min(1f, _mantleU + h / _mantleTime); var total = Curve.Flat(_ledge.End - _mantleFrom).magnitude;
            float rise, across;
            if (Vaulting) { rise = Mathf.Clamp(_ledge.Edge / Mathf.Max(0.1f, total) + 0.12f, 0.35f, 0.65f); across = _mantleU; }
            else { rise = 0.7f; across = Curve.InOut((_mantleU - 0.3f) / 0.7f); }
            var p = Vector3.Lerp(_mantleFrom, _ledge.End, across); p.y = Mathf.Lerp(_mantleFrom.y, _ledge.End.y, Curve.OutQuad(_mantleU / rise));
            Position = p; Velocity = (p - from) / h;
            if (_mantleU >= 1f) EndMantle(true);
        }

        void EndMantle(bool done)
        {
            _mantleTime = 0f; Vaulting = false; _peak = Position.y;
            if (!done) { Velocity = Vector3.zero; return; }
            if (!Fits(Position, Height)) SetStance(Stance.Crouch);
            Velocity = Curve.Flat(_ledge.End - _mantleFrom).normalized * _mantleExit; Strides = Mathf.Floor(Strides) + 1f;
            if (Probe(Clearance, 0.1f, out var y, out var normal, out var floor) != Floor.Walkable) return;
            Position.y = _floorY = _peak = y; Grounded = true; GroundNormal = normal; Ground = floor;
        }
    }
}
