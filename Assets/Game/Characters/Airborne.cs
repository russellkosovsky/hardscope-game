using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A soldier off the ground. The clip of his run goes on, only as fast that the next foot of the stride comes down when he does; the leg he jumps from stays on the ground until it is straight, knees come up on the way,
    /// the legs reach for the ground before he is there, and hips, back and gun give way when he lands, by how fast he fell. Whoever moves him moves him as ever: when he will land follows from his speed and the ground below.
    /// Order in a frame: Step, Rate for the clock of the clip, then, with the pose written, Legs.
    /// </summary>
    public sealed class Airborne
    {
        const float Gravity = 21f, Soak = 0.085f;

        bool _lost, _up, _jumped, _pushes, _switched, _slid; float _time, _left, _floor, _speed, _turns, _bend, _since = 9f, _gather, _ease = 0.045f, _hold, _yaw, _bank; int _push; Vector3 _spot, _heel, _shownL, _shownR, _offL, _offR; Quaternion _turn; Spring3 _loose;

        /// <summary>He is in the air (climbing does not count).</summary>
        public bool Flies => _up;
        /// <summary>Metres the hips are lower than in the clip: he gathers himself, he takes the weight.</summary>
        public float Dip { get; private set; }
        /// <summary>Degrees the back leans forward, and to the side into a turn.</summary>
        public float Lean { get; private set; }
        public float Bank => _bank;
        /// <summary>The gun is not nailed to him: metres it is off its place (y up), degrees the muzzle is off (x down, y right).</summary>
        public Vector3 Gun => new(0f, _loose.Value.y, 0f);
        public Vector3 Muzzle => new(-_loose.Value.y * 70f, _loose.Value.x, 0f);

        public void Clear() { _up = _pushes = false; _since = 9f; _time = _left = _bend = _gather = _hold = _bank = Dip = Lean = 0f; _loose = default; _switched = _slid = false; _offL = _offR = Vector3.zero; }

        /// <summary>Every frame, before the clip is chosen. phase = the clock of the walk (left foot lands at 0, right foot at a half); climbs = somebody else has the body.</summary>
        public void Step(bool grounded, bool climbs, bool slides, Vector3 body, Vector3 v, float yaw, float phase, float dt)
        {
            if (dt <= 0f) return; var up = !grounded && !climbs; var flat = Mathf.Sqrt(v.x * v.x + v.z * v.z);
            if (up && !_up)
            {
                // Off: the foot nearer to the ground pushes, and the other one will be the first to land.
                _jumped = v.y > 3f; _time = 0f; _push = _shownL.y < _shownR.y ? 0 : 1; var next = Mathf.Repeat((_push == 0 ? 0.5f : 1f) - phase, 1f); _turns = next < 0.2f ? next + 0.5f : next > 0.85f ? next - 0.5f : next; _pushes = _jumped; _hold = 0f; _floor = body.y - v.y * dt; _gather = _jumped ? 0.09f : 0f; _ease = 0.045f; if (_jumped) _loose.Velocity.y += 0.55f;
            }
            else if (!up && _up && !climbs) { _bend = Mathf.Clamp(0.02f + 0.023f * _speed, 0.05f, 0.36f); _since = 0f; _loose.Velocity.y -= 0.17f * Mathf.Min(_speed, 12f); }
            // Up from a slide: the hips come up with the legs, not at once.
            if (_slid && !slides && !up) { _gather = 0.28f; _ease = 0.1f; } _slid = slides;
            if (up != _up) _switched = true; _up = up; if (up)
            {
                _time += dt; _speed = Mathf.Max(0f, -v.y); var under = body + new Vector3(v.x, 0f, v.z) * (_left * 0.8f); var high = Physics.Raycast(under + Vector3.up * 0.4f, Vector3.down, out var h, 14f, Layers.MoveMask, QueryTriggerInteraction.Ignore) ? Mathf.Max(0f, body.y - h.point.y) : 0.5f;
                _left = Mathf.Max(0f, (v.y + Mathf.Sqrt(Mathf.Max(0f, v.y * v.y + 2f * Gravity * high))) / Gravity); if (_left > 0.75f && _turns < 0.35f) _turns += 0.5f;
            }
            else { _left = 0f; _since += dt; }
            _gather = _gather < 0.001f ? 0f : _gather * Mathf.Pow(2f, -dt / _ease); var t = _since / Soak; Dip = _gather + _bend * t * Mathf.Exp(1f - t); _loose.Step(new Vector3(0f, up ? 0.02f : 0f, 0f), 2.6f, 0.45f, dt);
            Lean = Smooth.Damp(Lean, up ? Mathf.Clamp(v.y * 1.2f, -6f, 7f) + Mathf.Min(flat, 7f) * 0.6f : Dip * 75f, 0.05f, dt);
            var turned = Mathf.DeltaAngle(_yaw, yaw) / dt; _yaw = yaw; _bank = Smooth.Damp(_bank, up ? Mathf.Clamp(turned * 0.04f, -9f, 9f) : 0f, 0.08f, dt);
        }

        /// <summary>Turns of the clip per second in the air: so slow that the next foot is down when he is.</summary>
        public float Rate(float rate, float dt) { if (!_up) return rate; var r = _left > 0.02f ? Mathf.Min(_turns / _left, 2.4f) : rate; _turns = Mathf.Max(0f, _turns - r * dt); return r; }

        /// <summary>Nobody looks: where his feet were is forgotten.</summary>
        public void Unseen() => _lost = true;

        /// <summary>After the pose is written, on the ground too: a foot goes over from the one to the other without a jump. slow = 1 for one who jumps on the spot, whose clip does not walk.</summary>
        public void Legs(LegPose p, Vector3 body, float slow, float dt)
        {
            if (_up)
            {
                var facing = p.Facing; var size = p.Size; var share = _time / Mathf.Max(0.05f, _time + _left); var tuck = Mathf.SmoothStep(0f, 1f, (_time - 0.05f) / 0.18f) * Mathf.SmoothStep(0f, 1f, _left / 0.22f); if (!_jumped) tuck *= 0.6f;
                Leg(p, ref p.L, 0, facing, tuck, share, slow, size, dt); Leg(p, ref p.R, 1, facing, tuck, share, slow, size, dt);
            }
            if (_lost) { _lost = _switched = false; _offL = _offR = Vector3.zero; } Carry(p, ref p.L, body, ref _shownL, ref _offL, dt); Carry(p, ref p.R, body, ref _shownR, ref _offR, dt); _switched = false;
        }
        void Carry(LegPose p, ref LegPose.Leg l, Vector3 body, ref Vector3 shown, ref Vector3 off, float dt)
        {
            var now = l.Foot - body; if (_switched) off = Vector3.ClampMagnitude(shown - now, 0.5f); if (off != Vector3.zero)
            {
                off = off.sqrMagnitude < 1e-5f ? Vector3.zero : off * Mathf.Pow(2f, -dt / 0.03f); p.Reach(ref l, l.Foot + off, l.Knee + l.ThighTurn * new Vector3(0f, 0f, 0.6f), l.FootTurn); now += off;
            }
            shown = now;
        }

        void Leg(LegPose p, ref LegPose.Leg l, int n, Quaternion facing, float tuck, float share, float slow, float size, float dt)
        {
            var hip = l.Thigh; var ankle = l.Foot; var turn = l.FootTurn; var leg = l.Long; var ahead = facing * Vector3.forward;
            // On the spot: the legs trail while he rises, the knees come up, one higher than the other, and both feet feel for the ground.
            if (slow > 0f)
            {
                var side = facing * new Vector3((n == 0 ? -0.13f : 0.13f) * size, 0f, 0f); var lead = n == _push ? 0f : 1f; var bend = Mathf.Lerp(0.97f, Mathf.Lerp(0.84f, 0.72f, lead), tuck); var swing = Mathf.Lerp(-0.12f, Mathf.Lerp(-0.1f, 0.2f, lead), Mathf.SmoothStep(0f, 1f, share * 2f)) + Mathf.Lerp(0f, 0.08f - 0.16f * (1f - lead), Mathf.SmoothStep(0f, 1f, share * 2f - 1f));
                var at = hip + side * 0.35f + (ahead * swing + Vector3.down).normalized * (leg * bend); ankle = Vector3.Lerp(ankle, at, slow); turn = Quaternion.Slerp(turn, facing * Quaternion.Euler(Mathf.Lerp(38f, 8f, Mathf.SmoothStep(0f, 1f, share * 1.6f - 0.4f)), 0f, 0f), slow);
            }
            // At a run the stride goes on; no leg dangles straight, and the front knee comes up higher.
            if (slow < 1f)
            {
                var d = ankle - hip; var most = leg * Mathf.Lerp(1f, 0.86f, tuck); if (d.magnitude > most) d = d.normalized * most; var front = Mathf.Clamp01(Vector3.Dot(d, ahead) / (0.3f * size) + 0.3f); ankle = Vector3.Lerp(hip + d + Vector3.up * (tuck * Mathf.Lerp(0.05f, 0.13f, front) * size), ankle, slow);
            }
            // The leg he pushes off with: its foot stays on the ground until the leg is stretched, then it trails.
            if (n == _push && _jumped && _time < 0.3f)
            {
                if (_pushes)
                {
                    var toe = l.Toe; if (_hold <= 0f) { _hold = 1f; _spot = toe; _spot.y -= Mathf.Max(0f, toe.y - _floor - 0.01f); _heel = ankle - toe; _turn = turn; }
                    var roll = Quaternion.AngleAxis(Mathf.Min(_time / 0.07f, 1f) * 40f, facing * Vector3.right); var at = _spot + roll * _heel; if ((at - hip).magnitude > leg * 0.99f) { _pushes = false; _heel = hip - at; } else { ankle = at; turn = roll * _turn; }
                }
                if (!_pushes) { _hold = Mathf.Max(0f, _hold - dt / 0.16f); var k = Mathf.SmoothStep(0f, 1f, _hold); ankle = Vector3.Lerp(ankle, hip - _heel.normalized * (leg * 0.98f), k); turn = Quaternion.Slerp(turn, facing * Quaternion.Euler(58f, 0f, 0f), k); }
            }
            p.Reach(ref l, ankle, hip + FootPlacement.Knee(hip, ankle, facing, n == 0 ? -1f : 1f), turn);
        }
    }
}
