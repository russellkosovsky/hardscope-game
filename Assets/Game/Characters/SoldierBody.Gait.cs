using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// How a soldier gets about. Rings of eight directions for walking, running and sneaking, and the sprint, all on one clock: in every loop the left foot stands in the middle of its step at the same moment, so any two can be mixed.
    /// How fast the clock turns follows from the length of the strides on screen; between the speeds the loops were made for, the man takes shorter and slower steps, both.
    /// </summary>
    public partial class SoldierBody
    {
        /// <summary>One moving loop: metres a stride (x right, y ahead) and the share of it each foot stands.</summary>
        struct Loop { public Vector2 Way; public float Down; }
        /// <summary>Turning of the shoulders against the hips over a stride, degrees: pitch (twice a stride), yaw, roll.</summary>
        static readonly Vector3 WalkSway = new(0.8f, 2.4f, 1.6f), RunSway = new(1.8f, 5.5f, 3f), SprintSway = new(1.6f, 10f, 3.6f);

        readonly FootHold _stand = new(); readonly LegPose _pose = new(); Loop[] _loops; int[] _moves; float _reach = 1f, _down = 0.5f, _still = 1f, _runWeight; bool _stepping, _rested, _ready; Vector3 _give, _giveSpeed;

        void Gaits()
        {
            var e = clips.entries; _loops = new Loop[e.Length]; _moves = new int[27]; for (var i = 0; i < 8; i++) { _moves[i] = _run[i]; _moves[8 + i] = _walk[i]; _moves[16 + i] = _crouch[i]; } _moves[24] = _sprintN; _moves[25] = _sprintNE; _moves[26] = _sprintNW;
            foreach (var i in _moves) _loops[i] = new Loop { Way = e[i].velocity * e[i].clip.length, Down = e[i].hit > 0f ? e[i].hit : 0.3f };
        }

        void Locomotion(float dt)
        {
            var body = transform.eulerAngles.y; var flat = new Vector3(_velocity.x, 0, _velocity.z); var before = _smoothVelocity;
            _smoothVelocity = Smooth.Damp(_smoothVelocity, flat, 0.045f, dt); var speed = _smoothVelocity.magnitude; var moving = speed > 0.25f;
            // Standing still, the feet stay planted while the upper body follows the aim; past 55 degrees they step round.
            var off = Mathf.DeltaAngle(body, _hipYaw);
            if (_climb.Busy) _hipYaw = body + Mathf.LerpAngle(off, Mathf.DeltaAngle(body, _climb.Face.eulerAngles.y), 1f - Mathf.Pow(2f, -dt / 0.03f));
            else if (moving || !_grounded || _sliding || _stance == Stance.Prone) _hipYaw = body + Smooth.Damp(off, 0f, 0.05f, dt);
            else { if (Mathf.Abs(off) > 55f) _stepUntil = Time.time + 0.34f; if (Time.time < _stepUntil) _hipYaw = body + Smooth.Damp(off, 0f, 0.07f, dt); else _hipYaw = body + Mathf.Clamp(off, -80f, 80f); }
            rig.Root.rotation = Quaternion.Euler(0, _hipYaw, 0);

            _fly.Step(_grounded, _climb.Busy, _sliding, transform.position, _velocity, body, Clock, dt);
            _aimWeight = Smooth.Damp(_aimWeight, _sprinting && !_sliding ? 0f : _aimWant, 0.045f, dt); _sprintWeight = Smooth.Damp(_sprintWeight, _sprinting && _grounded && !_sliding ? 1f : 0f, 0.05f, dt); _slideWeight = Smooth.Damp(_slideWeight, _sliding ? 1f : 0f, 0.04f, dt); _proneWeight = Smooth.Damp(_proneWeight, _stance == Stance.Prone && !_sliding ? 1f : 0f, 0.09f, dt);

            _player.ClearWeights(); var rate = 1.6f; var half = 0.05f; var local = Quaternion.Euler(0, -_hipYaw, 0) * _smoothVelocity; var natural = 0f; _stepping = false;
            if (_sliding) { _player.Add(_slide, 1f); half = 0.035f; }
            else if (!_grounded && (speed < 1f || !_fly.Flies)) { _player.Add(_air, 1f); half = 0.06f; }
            else if (_stance == Stance.Prone)
            {
                var c = Mathf.Clamp01(speed / 0.8f); _player.Add(_proneIdle, 1f - c); _player.Add(_proneCrawl, c); var e = clips.entries[_proneCrawl]; rate = Mathf.Clamp(speed / e.Speed, 0.5f, 2f) / e.clip.length * (local.z < -0.2f ? -1f : 1f); half = 0.09f;
            }
            else
            {
                _stepping = Time.time < _stepUntil && !moving; if (_stepping) { local = new Vector3(0, 0, 0.9f); speed = 0.9f; }
                if (!moving) _rested |= _still > 0.95f; else if (_rested) { _rested = false; SetOff(local); }
                var angle = Mathf.Repeat(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, 360f) / 45f; var a = (int)angle % 8; var b = (a + 1) % 8; var t = Mathf.SmoothStep(0, 1, angle - Mathf.Floor(angle));
                if (_stance == Stance.Crouch) { natural = RingSpeed(_crouch, a, b, t); var w = Ring(_crouch, a, b, t, speed, natural, 1f); _player.Add(_crouchIdle, 1f - w); half = 0.07f; }
                else if (_sprinting && local.z > 0.5f * speed && speed > 3f)
                {
                    var side = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg / 45f, -1f, 1f); var s = Mathf.Abs(side); _player.Add(_sprintN, 1f - s); _player.Add(side > 0 ? _sprintNE : _sprintNW, s); natural = clips.entries[_sprintN].Speed;
                }
                else
                {
                    var ws = RingSpeed(_walk, a, b, t); var rs = RingSpeed(_run, a, b, t); var k = Mathf.Clamp01((speed - ws) / (rs - ws)); natural = Mathf.Clamp(speed, ws, rs);
                    var w = Ring(_walk, a, b, t, _stepping ? ws * 0.2f : speed, ws, 1f - k); Ring(_run, a, b, t, speed, rs, k); _player.Add(_idle, Mathf.Max(0f, 1f - k - w));
                }
            }
            _player.Blend(_posed ? half : 0f, dt); if (natural > 0f) rate = Pace(speed, natural, dt); else { _still = _reach = 1f; }
            _rate = _fly.Flies ? _fly.Rate(rate, dt) : _grounded && !_sliding && _stance != Stance.Prone ? _feet.Pace(rate, speed) : rate; _phase = Mathf.Repeat(_phase + _rate * dt, 1f); _idlePhase = Mathf.Repeat(_idlePhase + dt / 4f, 1f); _player.Show(_phase, _idlePhase, dt); Footsteps(speed); Give(before, dt); _ready = true;
        }

        /// <summary>Strides a second. Half of a change of speed goes into the length of the steps, half into their number.</summary>
        float Pace(float speed, float natural, float dt)
        {
            var way = Vector2.zero; var down = 0f; var sum = 0f; var run = 0f; foreach (var i in _moves) { var w = _player.Share(i); if (w <= 0f) continue; way += _loops[i].Way * w; down += _loops[i].Down * w; sum += w; if (_loops[i].Down < 0.36f) run += w; }
            _still = 1f - sum; if (sum < 0.01f) return 1.2f; _down = down / sum; _runWeight = run; _reach = Smooth.Damp(_reach, _stance == Stance.Crouch ? Mathf.Clamp(Mathf.Sqrt(speed / natural) * Sneak, 0.6f, Sneak) : Mathf.Clamp(Mathf.Sqrt(speed / natural), 0.5f, 1.12f), 0.03f, dt); return Mathf.Clamp(speed / Mathf.Max(0.3f, way.magnitude / sum * _reach * rig.Root.localScale.x), 0.6f, 2.5f);
        }

        /// <summary>Sneaking takes longer steps than its loops have, fewer of them, and the feet stay lower.</summary>
        const float Sneak = 1.22f;

        /// <summary>The stride seen from the feet: the left one lands at 0, the right one at a half, whatever the gait.</summary>
        float Clock => Mathf.Repeat(_phase - FootHold.Mid + _down * 0.5f, 1f);

        /// <summary>From standing he goes off with the foot that is behind; the one in front carries.</summary>
        void SetOff(Vector3 way) { var d = _pose.L.Foot - _pose.R.Foot; _phase = Vector3.Dot(d, rig.Root.rotation * way) >= 0f ? FootHold.Mid - 0.05f : FootHold.Mid + 0.45f; }

        float RingSpeed(int[] ring, int a, int b, float t) => Mathf.Lerp(clips.entries[ring[a]].Speed, clips.entries[ring[b]].Speed, t);
        /// <summary>Adds one ring of eight directions; below a third of its speed part of him stands. Returns the weight used.</summary>
        float Ring(int[] ring, int a, int b, float t, float speed, float natural, float weight) { var w = weight * Mathf.Clamp01(speed / (natural * 0.35f)); _player.Add(ring[a], w * (1f - t)); _player.Add(ring[b], w * t); return w; }

        void Footsteps(float speed)
        {
            var step = Clock < 0.5f ? 0f : 1f; if (step == _lastStep) return; _lastStep = step;
            if (!_grounded || _sliding || speed < 1f || _stance == Stance.Prone) return;
            var foot = rig[step == 0f ? Bone.L_Foot : Bone.R_Foot].position; var s = Physics.Raycast(foot + Vector3.up * 0.4f, Vector3.down, out var h, 1f, Layers.MoveMask, QueryTriggerInteraction.Ignore) ? Surface.Of(h.collider) : SurfaceType.Concrete;
            Services.Audio.PlayFootstep(s, foot, _stance == Stance.Crouch ? 0.25f : _sprinting ? 1f : 0.65f, false);
        }

        /// <summary>Weight: the trunk leans into a start and back against a stop, and swings out. Degrees, x forward, z to the right.</summary>
        void Give(Vector3 before, float dt)
        {
            if (dt <= 0f) return; var push = Quaternion.Inverse(transform.rotation) * (_smoothVelocity - before); _giveSpeed += new Vector3(push.x, 0f, push.z) * 32f; const float w = 11f; var h = Mathf.Min(dt, 0.05f);
            _giveSpeed += (-w * w * _give - 2f * 0.62f * w * _giveSpeed) * h; _give += _giveSpeed * h; _give = Vector3.ClampMagnitude(_give, 14f);
        }

        /// <summary>What walking does to the shoulders, on top of where they are held.</summary>
        Quaternion Sway()
        {
            var moving = 1f - _still; if (moving < 0.01f) return Quaternion.identity; var s = Vector3.Lerp(Vector3.Lerp(WalkSway, RunSway, _runWeight), SprintSway, _sprintWeight) * (moving * _reach * Mathf.Lerp(1f, 0.55f, _aimWeight)); var p = (_phase - FootHold.Mid) * Mathf.PI * 2f;
            return Quaternion.Euler(s.x * Mathf.Cos(2f * p + 0.9f), s.y * Mathf.Cos(p - 1.9f), s.z * Mathf.Cos(p + 0.25f));
        }

        /// <summary>Everything that has to do with the legs, once a frame, on numbers alone. seen: how near he looks to the player.</summary>
        void Feet(Vector3 push, Quaternion tilt, bool tilted, Vector3 at, float seen, float dt)
        {
            _pose.Read(rig); Legs(push, tilt, tilted, seen < Seen.Close, dt); if (_blow.Busy) { _pose.Write(); Lunge(); _pose.Read(rig); }
            _feet.Apply(_pose, seen, at.y, _grounded && !_sliding && _proneWeight < 0.1f && !(_blow.Busy && _blow.Gap > 0.2f), Clock, _rate, dt); if (!_climb.Busy) _fly.Legs(_pose, at, 1f - Mathf.Clamp01((_smoothVelocity.magnitude - 1f) / 2f), dt); _pose.Write();
        }

        /// <summary>Legs, once a frame: steps as long as the speed asks for, standing feet held, and the hips moved by whatever pushes them (a landing, a hit, a throw) while the feet stay. A foot that is in the air goes along.</summary>
        void Legs(Vector3 by, Quaternion tilt, bool tilted, bool close, float dt)
        {
            if (!close && !tilted && by.sqrMagnitude < 1e-6f) { _stand.Reset(); return; } var p = _pose; var size = p.Size; var walks = 1f - _still; var lp = p.L.Foot + by * Lifted(p.L); var rp = p.R.Foot + by * Lifted(p.R);
            if (walks > 0.01f && Mathf.Abs(_reach - 1f) > 0.01f)
            {
                var way = _smoothVelocity.sqrMagnitude > 0.01f ? _smoothVelocity.normalized : p.Facing * Vector3.forward; var root = p.Root; var k = (_reach - 1f) * walks; lp += way * (Vector3.Dot(lp - root, way) * k); rp += way * (Vector3.Dot(rp - root, way) * k); if (_stance == Stance.Crouch) { var flat = 0.3f * walks; lp.y -= Mathf.Max(0f, lp.y - root.y - 0.12f * size) * flat; rp.y -= Mathf.Max(0f, rp.y - root.y - 0.12f * size) * flat; } by.y -= Mathf.Min(0f, k) * 0.05f * size;
            }
            _stand.Apply(p, _phase, _down, _still, _ready && _grounded && !_sliding && !_stepping && !_climb.Busy && _proneWeight < 0.1f ? 1f : 0f, dt, by, ref lp, ref rp);
            if (!tilted && by.sqrMagnitude < 1e-6f && (lp - p.L.Foot).sqrMagnitude < 9e-6f && (rp - p.R.Foot).sqrMagnitude < 9e-6f) return;
            var lt = p.L.FootTurn; var rt = p.R.FootTurn; p.Move(by); if (tilted) p.Turn(tilt); p.Reach(ref p.L, lp, p.L.Knee + p.L.ThighTurn * Vector3.forward, lt); p.Reach(ref p.R, rp, p.R.Knee + p.R.ThighTurn * Vector3.forward, rt);
        }
        /// <summary>1 for a foot that is well off the ground.</summary>
        float Lifted(in LegPose.Leg l) => Mathf.Clamp01(((l.Foot.y - _pose.Root.y) / _pose.Size - 0.18f) / 0.25f);
    }
}
