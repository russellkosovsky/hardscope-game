using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// How a hound moves over the ground, made from the order of its paws: walk, trot, and the rotary gallop of a dog at full speed. One hind paw after the other, a moment in the air stretched out; the front paws the other way round, a moment in the air gathered under a bent back; about three times a second.
    /// (Times on the ground after Walter and Carrier 2007, dogs at 9.2 m/s: 71 to 75 ms a paw, 0.32 s a stride.)
    /// A paw that stands stays at its place in the world whatever the body does, and one that swings knows where it will land. So speed, curves, slopes and steps need no films of their own, only other footholds.
    /// Lengths are those of the body's own joints (its root scales them), seen from its root, except where it says world. Angles are degrees, nose down +.
    /// </summary>
    public sealed class HoundGait
    {
        // The hound's bones, in the order of its BodyAsset (Tools/characters/hound_rig.py).
        const int Hips = 0, Spine = 1, Spine1 = 2, Spine2 = 3, Neck = 4, Neck1 = 5, Neck2 = 6, Head = 7, Jaw = 8, Ears = 9, Fore = 11, Hind = 21, Tail = 29, Bones = 33;
        static readonly int[] Parent = { -1, 0, 1, 2, 3, 4, 5, 6, 7, 7, 7, 3, 11, 12, 13, 14, 3, 16, 17, 18, 19, 0, 21, 22, 23, 0, 25, 26, 27, 0, 29, 30, 31 };

        /// <summary>One gait. Lands: when in the stride each paw comes down (left fore, right fore, left hind, right hind; the left one leads). Rest: heights of hips and shoulders, and how far they go up and down in a stride. Middle: where the paws stand under it at half time, fore and hind; Wide: from the middle line.</summary>
        sealed class Kind { public float[] Lands; public float Hip, Shoulder, HipRock, ShoulderRock, Bounce, Bend, MiddleFore, MiddleHind, WideFore, WideHind, LiftFore, LiftHind, HeadUp, HeadOut, HeadDown, TailUp; }
        static readonly Kind Walk = new() { Lands = new[] { 0.25f, -0.25f, 0f, 0.5f }, Hip = 0.512f, Shoulder = 0.532f, Bounce = 0.005f, Bend = 0.04f, MiddleFore = 0.275f, MiddleHind = -0.27f, WideFore = 0.085f, WideHind = 0.08f, LiftFore = 0.06f, LiftHind = 0.045f, HeadUp = 0.65f, HeadOut = 0.51f, HeadDown = 6f, TailUp = -44f };
        static readonly Kind Trot = new() { Lands = new[] { 0.56f, 0.06f, 0.05f, 0.55f }, Hip = 0.503f, Shoulder = 0.522f, Bounce = 0.011f, Bend = 0.08f, MiddleFore = 0.28f, MiddleHind = -0.25f, WideFore = 0.07f, WideHind = 0.07f, LiftFore = 0.085f, LiftHind = 0.065f, HeadUp = 0.63f, HeadOut = 0.53f, HeadDown = 5f, TailUp = -30f };
        static readonly Kind Gallop = new() { Lands = new[] { 0.64f, 0.485f, 0f, 0.125f }, Hip = 0.478f, Shoulder = 0.498f, HipRock = 0.026f, ShoulderRock = 0.024f, Bounce = 0.004f, Bend = 1f, MiddleFore = 0.285f, MiddleHind = -0.215f, WideFore = 0.045f, WideHind = 0.072f, LiftFore = 0.19f, LiftHind = 0.16f, HeadUp = 0.575f, HeadOut = 0.555f, HeadDown = 3f, TailUp = -14f };

        // Lean of the bone above the paw (its lower end back +) and heel of the paw off the ground, while it stands (5 keys) and swings (9 keys): fore and hind, galloping and trotting.
        static readonly float[] HandStand = { -26, -34, -28, 2, 44 }, HandSwing = { 44, 90, 114, 106, 74, 32, -8, -28, -26 }, PawStand = { 0, 0, 0, 8, 48 }, PawSwing = { 48, 102, 130, 120, 86, 36, 0, -14, 0 };
        static readonly float[] HandStandT = { -16, -24, -18, 0, 28 }, HandSwingT = { 28, 62, 78, 66, 36, 6, -12, -18, -16 }, PawStandT = { 0, 0, 0, 4, 30 }, PawSwingT = { 30, 72, 92, 78, 44, 10, -8, -8, 0 };
        static readonly float[] FootStand = { -34, -31, -16, 12, 46 }, FootSwing = { 46, 70, 84, 72, 40, 4, -22, -36, -34 }, ToeStand = { 0, 0, 0, 10, 50 }, ToeSwing = { 50, 92, 108, 94, 56, 20, -6, -12, 0 };
        static readonly float[] FootStandT = { -22, -17, -6, 8, 28 }, FootSwingT = { 28, 46, 52, 38, 14, -6, -18, -24, -22 }, ToeStandT = { 0, 0, 0, 5, 30 }, ToeSwingT = { 30, 50, 54, 38, 16, 0, -8, -8, 0 };

        struct Leg
        {
            /// <summary>0 when it lands, 1 when it lands again. Since: what it said when the paw left the ground.</summary>
            public float Clock, Since;
            /// <summary>Under the paw, in the world: as shown, where it left, where it will land. Nudge: from there to the middle of a step.</summary>
            public Vector3 At, From, To, Nudge, Normal;
            /// <summary>Which way it points in the world, and its two angles; what they were when it left.</summary>
            public float Yaw, FromYaw, Lean, Heel, FromLean, FromHeel;
            public bool Swings, Late;
        }
        readonly Leg[] _legs = new Leg[4]; readonly Vector3[] _joint; readonly Quaternion[] _clip = new Quaternion[Bones], _turn = new Quaternion[Bones], _back = new Quaternion[Bones]; readonly Vector3[] _home = new Vector3[4], _thigh = new Vector3[4]; readonly float[] _long = new float[Bones];
        float _phase, _rate, _down, _reach, _gallop, _walk, _move, _moved, _yaw, _turning, _push, _slopeFore, _slopeHind, _lead = 1f, _led = 1f, _shove, _hurry = 1f, _hurryUntil, _ledSince, _time; Vector3 _v, _a, _last; bool _fresh = true, _moving; Spring3 _tail, _curve;

        /// <summary>A paw came down: which (left fore, right fore, left hind, right hind), where, and how hard (0..1).</summary>
        public System.Action<int, Vector3, float> Struck;
        /// <summary>Where in the stride it is: 0 is the landing of the first hind paw.</summary>
        public float Phase => _phase;
        /// <summary>0 it trots or stands, 1 it gallops.</summary>
        public float Galloping => _gallop * _move;

        public HoundGait(BodyAsset body)
        {
            _joint = body.joints; for (var i = 1; i < Bones; i++) { var c = Child(i); var d = c < 0 ? Vector3.forward : _joint[c] - _joint[i]; _long[i] = d.magnitude; _back[i] = Quaternion.Inverse(Quaternion.LookRotation(d, Vector3.right)); }
        }
        /// <summary>The next bone of a chain. The upper neck is one piece from Neck1 to the head.</summary>
        static int Child(int i) => i switch { Neck => Neck1, Neck1 => Head, _ => i is >= Fore and < Tail && (i < Hind ? (i - Fore) % 5 < 4 : (i - Hind) % 4 < 3) ? i + 1 : -1 };

        /// <summary>It leaps in so many seconds: the stride quickens or waits a little, so that the hind legs push off just then.</summary>
        public void Leaps(float seconds)
        {
            if (_fresh || !_moving || _gallop < 0.5f) return; var own = _rate / _hurry * seconds; var need = Mathf.Repeat(0.33f - _phase, 1f); if (own - need > 0.5f) need += 1f; _hurry = Mathf.Clamp(need / Mathf.Max(own, 0.01f), 0.65f, 1.6f); _hurryUntil = _time + seconds;
        }

        /// <summary>Forgets where the paws were: after a leap, or when nobody saw it for a while.</summary>
        public void Forget() => _fresh = true;

        // ------------------------------------------------------------ the clock
        /// <summary>Call when the animator has written the pose of one who stands. weight: how much of the body is this gait's; the rest stays as it is.</summary>
        public void Apply(BodyRig rig, float weight, float dt)
        {
            var root = rig.Root; var at = root.position; var yaw = root.eulerAngles.y; var size = root.lossyScale.x; Read(rig); if (weight <= 0f) { _fresh = true; return; }
            if (_fresh || (at - _last).sqrMagnitude > 1f) { if (dt > 0f && !_fresh) _v = Vector3.zero; Begin(at, yaw, size, _phase); }
            if (dt > 0f)
            {
                var raw = (at - _last) / dt; raw.y = 0f; var v = Smooth.Damp(_v, raw, 0.02f, dt); _a = Smooth.Damp(_a, Vector3.ClampMagnitude((v - _v) / dt, 26f), 0.03f, dt); _v = v; _turning = Smooth.Damp(_turning, Mathf.Clamp(Mathf.DeltaAngle(_yaw, yaw) / dt, -400f, 400f), 0.05f, dt); _time += dt; if (_time > _hurryUntil) _hurry = 1f;
                Tempo(dt, size); Curve(dt); Lead(dt); if (--_felt < 0) { _felt = 2; Feel(at); } for (var i = 0; i < 4; i++) Step(ref _legs[i], i, at, yaw, size, dt); Slopes(at, yaw, size, dt);
            }
            _last = at; _yaw = yaw; Pose(rig, at, yaw, size, weight, dt);
        }
        /// <summary>A picture of it at this speed and point of the stride, for editors and tests.</summary>
        public void Show(BodyRig rig, float speed, float phase)
        {
            var root = rig.Root; Read(rig); _v = root.forward * speed; _a = Vector3.zero; _turning = 0f; _moving = speed > 0.2f; _move = _moved = _moving ? 1f : 0f; _gallop = Galloped(speed); _walk = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.3f, 2.2f, speed)); Begin(root.position, root.eulerAngles.y, root.lossyScale.x, phase); _yaw = root.eulerAngles.y; _last = root.position; Pose(rig, _last, _yaw, root.lossyScale.x, 1f, 0f);
        }

        static float Galloped(float speed) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.4f, 6.2f, speed));
        /// <summary>Which gait, how many strides a second, how long a paw stands.</summary>
        void Tempo(float dt, float size)
        {
            var speed = _v.magnitude; _push = speed > 0.1f ? Vector3.Dot(_a, _v) / speed : 0f; var was = _moving; _moving = speed > (_moving ? 0.2f : 0.35f);
            _gallop = Smooth.Damp(_gallop, Galloped(speed + Mathf.Max(0f, _push) * 0.2f), 0.06f, dt); _walk = Smooth.Damp(_walk, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.3f, 2.2f, speed)), 0.06f, dt); _moved = Mathf.MoveTowards(_moved, _moving ? 1f : 0f, dt / 0.24f); _move = Mathf.SmoothStep(0f, 1f, _moved); Measure(speed, size);
            if (_moving && !was) Start(); else _phase = Mathf.Repeat(_phase + _rate * dt, 1f);
        }
        void Measure(float speed, float size)
        {
            var big = size / 1.28f; float Mix(float walk, float trot, float gallop) => Mathf.Lerp(Mathf.Lerp(trot, walk, _walk), gallop, _gallop);
            _rate = _hurry * Mix(0.75f + 0.5f * speed, 1.35f + 0.28f * speed, Mathf.Clamp(1.95f + 0.132f * speed, 2.2f, 3.3f)); _reach = big * Mix(0.24f + 0.26f * speed, 0.34f + 0.06f * speed, Mathf.Min(0.30f + 0.041f * speed, 0.72f)); _down = Mathf.Clamp(_reach * _rate / Mathf.Max(speed, 0.1f), 0.2f, 0.68f);
        }
        /// <summary>Out of a stand: to gallop off, both hind legs push while the front paws leave the ground; to trot off, one diagonal pair steps first.</summary>
        void Start()
        {
            if (_push > 9f) _gallop = 1f; _phase = _gallop > 0.5f ? 0.16f : 0.15f;
            for (var i = 0; i < 4; i++) { ref var l = ref _legs[i]; var c = Mathf.Repeat(_phase - Lands(i), 1f); if (l.Swings) { var k = Mathf.Min(0.95f, Mathf.InverseLerp(l.Since, 1f, l.Clock)); l.Since = (c - k) / (1f - k); } l.Clock = c; }
        }
        /// <summary>In a curve the front paw on the inside comes down last, as with every dog. At a trot that is the same picture half a stride later.</summary>
        void Lead(float dt)
        {
            _led = Smooth.Damp(_led, _lead, 0.07f, dt);             var want = _turning > 30f ? -1f : _turning < -30f ? 1f : _lead; if (want == _lead || _time - _ledSince < 0.5f) return; if (_gallop is > 0.2f and < 0.8f) return;
            _lead = want; _ledSince = _time; if (_gallop <= 0.2f) { _phase = Mathf.Repeat(_phase + 0.5f, 1f); _led = -_led; }
        }
        float Lands(int leg) { if (_lead < 0f) leg ^= 1; return Mathf.Lerp(Mathf.Lerp(Trot.Lands[leg], Walk.Lands[leg], _walk), Gallop.Lands[leg], _gallop); }
        float Mix(System.Func<Kind, float> f) => Mathf.Lerp(Mathf.Lerp(f(Trot), f(Walk), _walk), f(Gallop), _gallop);

        // ------------------------------------------------------------ the paws
        const float Pad = 0.047f, HindPad = 0.058f, Tip = 0.09f, HindTip = 0.085f;
        static float Side(int leg) => (leg & 1) == 0 ? -1f : 1f;
        static Vector3 Level(float yaw, float x, float z) { var a = yaw * Mathf.Deg2Rad; var s = Mathf.Sin(a); var c = Mathf.Cos(a); return new Vector3(x * c + z * s, 0f, z * c - x * s); }

        /// <summary>Where a paw should come down, seen from the body at that moment: well ahead, so that the body passes over it. Pushing off they stand further back, braking further ahead, in a curve further out.</summary>
        Vector3 Hold(int i, float yaw, float size)
        {
            var fore = i < 2; if (!_moving) return Level(yaw, _home[i].x * size, _home[i].z * size);
            var wide = Side(i) * (fore ? Mix(k => k.WideFore) : Mix(k => k.WideHind)); var ahead = (fore ? Mix(k => k.MiddleFore) : Mix(k => k.MiddleHind)) * size + _reach * 0.5f - Mathf.Clamp(_push / 22f, -1f, 1f) * 0.09f; return Level(yaw, wide * size + Tilt * -0.006f, ahead);
        }
        /// <summary>Degrees it leans into the curve, right +.</summary>
        float Tilt => _curve.Value.x;
        void Curve(float dt) { var g = _turning * Mathf.Deg2Rad * _v.magnitude / 9.81f; _shove = Smooth.Damp(_shove, Mathf.Clamp(_push / 22f, -1f, 1f), 0.06f, dt); _curve.Step(new Vector3(26f * g / (1f + Mathf.Abs(g)), Mathf.Clamp(_turning * 0.055f, -13f, 13f), 0f) * _move, 2.6f, 0.9f, dt); }

        void Step(ref Leg l, int i, Vector3 at, float yaw, float size, float dt)
        {
            var rate = _rate;
            if (_moving) { var off = Mathf.Repeat(_phase - Lands(i) - l.Clock + 0.5f, 1f) - 0.5f; rate *= 1f + Mathf.Clamp(off * 5f, -0.45f, 0.6f); }
            else rate = l.Swings ? Mathf.Max(3.2f, (1f - l.Clock) / 0.16f) : 0f;
            l.Clock += rate * dt; var hold = Hold(i, yaw, size);
            if (!l.Swings)
            {
                if (l.Clock >= 1f) l.Clock -= 1f; if (!_moving) { var d = l.At - at - hold; d.y = 0f; if (d.sqrMagnitude < 0.011f && !l.Late || Others(i)) return; l.Clock = 0.3f; } else if ((l.Clock < _down || l.Clock > 0.8f) && !l.Late) return;
                l.Swings = true; l.Late = false; l.Since = l.Clock; l.From = l.To = l.At; l.Nudge = Vector3.zero; l.FromYaw = l.Yaw; l.FromLean = l.Lean; l.FromHeel = l.Heel;
            }
            var left = (1f - l.Clock) / Mathf.Max(rate, 0.1f); var turn = Mathf.Clamp(_turning * left, -60f, 60f); var way = Quaternion.AngleAxis(turn * 0.5f, Vector3.up) * _v * left + Vector3.ClampMagnitude(_a * (0.5f * left * left), 0.25f); if (!_moving) way = Vector3.zero;
            var to = at + way + Quaternion.AngleAxis(turn, Vector3.up) * hold; Ground(ref l, to, Road(to - at), yaw + turn, i < 2 ? Tip * size : HindTip * size, left > 0f ? Mathf.Min(1f, 2f * dt / left) : 1f); l.Yaw = Mathf.LerpAngle(l.FromYaw, yaw + turn, Mathf.InverseLerp(l.Since, 1f, l.Clock));
            var k = Mathf.InverseLerp(l.Since, 1f, l.Clock); l.At = Vector3.Lerp(l.From, l.To, k * k * (3f - 2f * k)); if (l.Clock < 1f) return;
            l.Clock -= 1f; l.Swings = false; l.At = l.To; Struck?.Invoke(i, l.At, Mathf.Clamp01(_v.magnitude / 8f) * Mathf.Lerp(0.4f, 1f, _gallop));
        }
        bool Others(int i) { for (var k = 0; k < 4; k++) if (k != i && _legs[k].Swings) return true; return false; }
        const float Mile = 0.7f; readonly float[] _road = new float[5]; Vector3 _way; int _felt;
        /// <summary>Feels the ground on the way it runs, piece by piece, in every third picture: a flight of steps is known before the first paw is on it, and a table beside the way is no hill.</summary>
        void Feel(Vector3 at)
        {
            _way = _v.sqrMagnitude > 0.1f ? _v.normalized : Vector3.zero; _road[0] = at.y;
            for (var i = 1; i < _road.Length; i++) { var p = at + _way * (Mile * i); _road[i] = _way != Vector3.zero && Physics.Raycast(new Vector3(p.x, _road[i - 1] + 0.62f, p.z), Vector3.down, out var h, 1.35f, Layers.SightMask, QueryTriggerInteraction.Ignore) && h.normal.y > 0.6f ? h.point.y : _road[i - 1]; }
        }
        float Road(Vector3 off) { var d = Mathf.Clamp(Vector3.Dot(off, _way) / Mile, 0f, _road.Length - 1.001f); var i = (int)d; return Mathf.Lerp(_road[i], _road[i + 1], d - i); }

        /// <summary>The place on the ground under a foothold, on a step clear of its edge and of the next riser. Closes in on it, so that a step that comes into sight late is no jump.</summary>
        void Ground(ref Leg l, Vector3 to, float level, float yaw, float tip, float share)
        {
            var nudge = Vector3.zero; var y = level; l.Normal = Vector3.up; var p = to + l.Nudge;
            if (Physics.Raycast(new Vector3(p.x, level + 0.4f, p.z), Vector3.down, out var h, 1.1f, Layers.SightMask, QueryTriggerInteraction.Ignore) && h.normal.y > 0.6f)
            {
                if (Treads.At(h, to, out var t))
                {
                    var along = Mathf.Sin(yaw * Mathf.Deg2Rad) * t.Up.x + Mathf.Cos(yaw * Mathf.Deg2Rad) * t.Up.z; var low = t.Index < 0 ? -9f : 0.03f + Mathf.Max(0f, -along) * tip * 0.8f; var high = t.Index >= t.Last ? 9f : t.Depth - 0.03f - Mathf.Max(0f, along) * tip; nudge = t.Up * (Mathf.Clamp(t.Into, low, Mathf.Max(low, high)) - t.Into); y = t.Y;
                }
                else { y = h.point.y; if (h.normal.y < 0.995f) l.Normal = h.normal; }
            }
            l.Nudge = Vector3.Lerp(l.Nudge, nudge, share); l.To = new Vector3(to.x + l.Nudge.x, Mathf.Lerp(l.To.y, y, share), to.z + l.Nudge.z);
        }
        /// <summary>How high the ground is under shoulders and hips, against its root. On a flight that is the ramp, not the steps: a back does not rattle.</summary>
        void Slopes(Vector3 at, float yaw, float size, float dt)
        {
            float Look(float z, float was) { var p = at + Level(yaw, 0f, z * size); return Physics.Raycast(p + Vector3.up * 0.7f, Vector3.down, out var h, 1.6f, Layers.SightMask, QueryTriggerInteraction.Ignore) && h.normal.y > 0.6f && Mathf.Abs(h.point.y - at.y) < 0.55f ? h.point.y - at.y : was; }
            _slopeFore = Smooth.Damp(_slopeFore, Look(0.3f, _slopeFore), 0.04f, dt); _slopeHind = Smooth.Damp(_slopeHind, Look(-0.25f, _slopeHind), 0.04f, dt);
        }

        /// <summary>Puts every paw where this point of the stride has it, as if it had always run like this.</summary>
        void Begin(Vector3 at, float yaw, float size, float phase)
        {
            _fresh = false; _felt = 0; _phase = phase; for (var i = 0; i < _road.Length; i++) _road[i] = at.y; _slopeFore = _slopeHind = 0f; var speed = _v.magnitude; Measure(speed, size); _tail = _curve = default; _shove = 0f; _led = _lead; _yaw = yaw; _last = at;
            for (var i = 0; i < 4; i++)
            {
                ref var l = ref _legs[i]; l = default; l.Yaw = l.FromYaw = yaw; l.Normal = Vector3.up; var hold = Hold(i, yaw, size); if (!_moving) { l.At = l.To = l.From = at + hold; Ground(ref l, l.To, at.y, yaw, Tip * size, 1f); l.At = l.To; continue; }
                l.Clock = Mathf.Repeat(phase - Lands(i), 1f); l.Swings = l.Clock >= _down; l.Since = _down; var way = _v / _rate; l.At = at + hold - way * l.Clock; if (!l.Swings) { Ground(ref l, l.At, at.y, yaw, Tip * size, 1f); l.At = l.To; continue; }
                l.From = at + hold - way * l.Clock; l.To = at + hold + way * (1f - l.Clock); l.FromLean = Key(i < 2 ? HandSwing : FootSwing, i < 2 ? HandSwingT : FootSwingT, 0f); l.FromHeel = Key(i < 2 ? PawSwing : ToeSwing, i < 2 ? PawSwingT : ToeSwingT, 0f); var k = Mathf.InverseLerp(l.Since, 1f, l.Clock); l.At = Vector3.Lerp(l.From, l.To, k * k * (3f - 2f * k));
            }
        }

        /// <summary>A smooth line through evenly spaced keys, galloping mixed with trotting.</summary>
        float Key(float[] gallop, float[] trot, float u) => Mathf.Lerp(Line(trot, u), Line(gallop, u), _gallop);
        static float Line(float[] k, float u)
        {
            var n = k.Length - 1; u = Mathf.Clamp01(u) * n; var i = Mathf.Min((int)u, n - 1); u -= i; var a = k[Mathf.Max(0, i - 1)]; var b = k[i]; var c = k[i + 1]; var d = k[Mathf.Min(n, i + 2)]; var s = (c - a) * 0.5f; var e = (d - b) * 0.5f; return ((2f * b - 2f * c + s + e) * u + (3f * c - 3f * b - 2f * s - e)) * u * u + s * u + b;
        }

        // ------------------------------------------------------------ the body
        void Read(BodyRig rig)
        {
            for (var i = 0; i < Bones; i++) { var r = rig.bones[i].localRotation; _clip[i] = i == 0 ? r : _clip[Parent[i]] * r; }
            for (var i = 0; i < 4; i++) { var b = First(i); var p = i < 2 ? At(rig, Spine2, b) : At(rig, Hips, b); var n = i < 2 ? 4 : 3; for (var k = 0; k < n; k++) p += _clip[b + k] * (_joint[b + k + 1] - _joint[b + k]); p.y -= i < 2 ? Pad : HindPad; _home[i] = p; }
        }
        static int First(int leg) => leg < 2 ? Fore + leg * 5 : Hind + (leg - 2) * 4;
        /// <summary>Where the clip has a bone that hangs on the trunk.</summary>
        Vector3 At(BodyRig rig, int trunk, int bone) { var p = rig.bones[0].localPosition; for (var i = 1; i <= trunk; i++) p += _clip[i - 1] * (_joint[i] - _joint[i - 1]); return p + _clip[trunk] * (_joint[bone] - _joint[trunk]); }
        static Quaternion Pitch(float a) => Quaternion.AngleAxis(a, Vector3.right);
        static float Wave(float phase) => Mathf.Cos(2f * Mathf.PI * phase);

        void Pose(BodyRig rig, Vector3 at, float yaw, float size, float weight, float dt)
        {
            var g = _gallop; var p = _phase; var push = _shove * _move; var brake = Mathf.Max(0f, -push); var start = Mathf.Max(0f, push); var fore = _slopeFore / size; var hind = _slopeHind / size; var tilt = Tilt; var bow = _curve.Value.y;

            // The back: hips and shoulders rock against each other, up when their own legs swing; the back is bent most when the hind paws reach forward and stretched when the front paws do.
            var bounce = Mix(k => k.Bounce) * Wave(2f * (p - Mathf.Lerp(0.485f, 0.425f, g))); var hipY = Mix(k => k.Hip) + Mix(k => k.HipRock) * Wave(p - 0.68f) + bounce + hind - 0.035f * brake - 0.03f * start; var topY = Mix(k => k.Shoulder) + Mix(k => k.ShoulderRock) * Wave(p - 0.17f) + bounce + fore + 0.012f * start;
            var bend = Mix(k => k.Bend); var low = bend * Wave(p - 0.95f) + 0.45f * brake - 0.35f * start; var up = bend * Wave(p - 0.99f) + 0.3f * brake; var p0 = -4f - 20f * low; var p1 = -2f - 11f * low; var p2 = 1f + 6f * up; var p3 = 3f + 10f * up;
            var arm = _joint[Fore] - _joint[Spine2]; arm.x = 0f; var span = Pitch(p0) * _joint_(Hips, Spine) + Pitch(p1) * _joint_(Spine, Spine1) + Pitch(p2) * _joint_(Spine1, Spine2) + Pitch(p3) * arm; var length = Mathf.Sqrt(span.y * span.y + span.z * span.z); var b = (Mathf.Acos(Mathf.Clamp((topY - hipY) / length, -0.95f, 0.95f)) - Mathf.Atan2(span.z, span.y)) * Mathf.Rad2Deg;
            var chestZ = length * Mathf.Sin((b * Mathf.Deg2Rad) + Mathf.Atan2(span.z, span.y)); var hips = new Vector3(tilt * 0.0045f, hipY, 0.017f - chestZ * 0.5f); var swing = Mathf.Sin(2f * Mathf.PI * (p - 0.05f)) * _led; var sway = Mathf.Lerp(4f, 3f, g) * swing;
            Quaternion Trunk(float pitch, float turn, float roll) => Quaternion.AngleAxis(turn, Vector3.up) * Quaternion.AngleAxis(-tilt - roll, Vector3.forward) * Pitch(b + pitch);
            _turn[Hips] = Trunk(p0, -bow - sway, sway * 0.8f); _turn[Spine] = Trunk(p1, -bow * 0.4f - sway * 0.5f, sway * 0.4f); _turn[Spine1] = Trunk(p2, bow * 0.3f, 0f); _turn[Spine2] = Trunk(p3, bow + sway * 0.5f, -sway * 0.5f);
            // One who stands has the back of the clip, on a slope with it.
            var slope = Pitch(-Mathf.Atan2(fore - hind, 0.55f) * Mathf.Rad2Deg); hips = Vector3.Lerp(rig.bones[0].localPosition + Vector3.up * hind, hips, _move); for (var i = Hips; i <= Spine2; i++) _turn[i] = Quaternion.Slerp(slope * _clip[i], _turn[i], _move);
            var chest = hips; for (var i = Spine; i <= Spine2; i++) chest += _turn[i - 1] * (_joint[i] - _joint[i - 1]); var blade = topY - fore - Mix(k => k.Shoulder);

            // Neck and head: the head keeps its height and looks ahead while the body works under it.
            var neck = chest + _turn[Spine2] * (_joint[Neck] - _joint[Spine2]); var head = new Vector3(hips.x * 1.6f + bow * 0.004f, Mix(k => k.HeadUp) + 0.2f * blade + fore + (fore - hind) * 0.4f + 0.05f * brake - 0.03f * start, Mix(k => k.HeadOut) - 0.02f * brake + 0.015f * start); var gaze = Quaternion.AngleAxis(bow * 1.3f, Vector3.up) * Quaternion.AngleAxis(-tilt * 0.35f, Vector3.forward);
            Limb(Neck, Neck1, neck, head, gaze * Vector3.right, 1f); _turn[Neck2] = _turn[Neck1]; _turn[Head] = gaze * Pitch(Mix(k => k.HeadDown) + 1.5f * Wave(p - 0.3f) * g - (fore - hind) * 20f); _turn[Jaw] = _turn[Head] * Pitch(Mathf.Lerp(8f, 15f, g) + 5f * Wave(p - 0.1f));
            var flap = Quaternion.Slerp(Quaternion.identity, Pitch(-34f + 7f * Wave(2f * (p - 0.2f))), g); _turn[Ears] = _turn[Head] * flap; _turn[Ears + 1] = _turn[Head] * flap;

            // The tail trails behind the hips, each part a little later than the one before, and swings out in curves.
            if (dt > 0f) _tail.Step(new Vector3(0f, -bow * 1.6f, 0f), 2.4f, 0.3f, dt); var tail = Mix(k => k.TailUp); for (var i = 0; i < 4; i++) { var lift = tail + i * 5f * g - Mathf.Atan2(_joint_(Tail + Mathf.Min(i, 2), Tail + Mathf.Min(i, 2) + 1).y, -_joint_(Tail + Mathf.Min(i, 2), Tail + Mathf.Min(i, 2) + 1).z) * Mathf.Rad2Deg - (i == 3 ? 30f : 0f); _turn[Tail + i] = Quaternion.AngleAxis(-bow * 0.6f + _tail.Value.y * (0.5f + 0.5f * i) + sway * (0.6f + 0.5f * i), Vector3.up) * Pitch(lift - (13f + 3f * i) * bend * Wave(p - 0.95f - 0.09f * (i + 1)) + 14f * brake); }
            for (var i = Neck; i < Fore; i++) _turn[i] = Quaternion.Slerp(slope * _clip[i], _turn[i], _move); for (var i = Tail; i < Bones; i++) _turn[i] = Quaternion.Slerp(slope * _clip[i], _turn[i], _move);

            var turned = Quaternion.Inverse(Quaternion.Euler(0f, yaw, 0f)); for (var i = 0; i < 4; i++) Reach(ref _legs[i], i, i < 2 ? chest : hips, at, yaw, turned, size, b + p3);
            var bones = rig.bones; var mine = Mathf.Clamp01(weight); bones[0].localPosition = Vector3.Lerp(bones[0].localPosition, hips, mine);
            for (var i = 0; i < Bones; i++) { var r = i == 0 ? _turn[0] : Quaternion.Inverse(_turn[Parent[i]]) * _turn[i]; bones[i].localRotation = mine >= 1f ? r : Quaternion.Slerp(bones[i].localRotation, r, mine); }
        }
        Vector3 _joint_(int from, int to) => _joint[to] - _joint[from];

        /// <summary>Bends a leg to its paw. While it stands the toes stay where they are and the heel rolls off over them; if the leg is too short for that, it is time to let go.</summary>
        void Reach(ref Leg l, int i, Vector3 trunk, Vector3 at, float yaw, Quaternion turned, float size, float chest)
        {
            var fore = i < 2; var b = First(i); var foot = fore ? b + 3 : b + 2; var pad = fore ? Pad : HindPad; var tip = fore ? Tip : HindTip; var k = l.Swings ? Mathf.InverseLerp(l.Since, 1f, l.Clock) : Mathf.Clamp01(l.Clock / Mathf.Max(_down, 0.01f));
            if (l.Swings) { var was = 1f - Mathf.SmoothStep(0f, 1f, k / 0.3f); var a = fore ? HandSwing : FootSwing; var at_ = fore ? HandSwingT : FootSwingT; var c = fore ? PawSwing : ToeSwing; var ct = fore ? PawSwingT : ToeSwingT; l.Lean = Key(a, at_, k) + (l.FromLean - Key(a, at_, 0f)) * was; l.Heel = Key(c, ct, k) + (l.FromHeel - Key(c, ct, 0f)) * was; }
            else { l.Lean = fore ? Key(HandStand, HandStandT, k) : Key(FootStand, FootStandT, k); l.Heel = fore ? Key(PawStand, PawStandT, k) : Key(ToeStand, ToeStandT, k); }
            var heel = l.Heel * _move; var level = turned * (l.At - at) / size; var way = Quaternion.AngleAxis(Mathf.DeltaAngle(yaw, l.Yaw), Vector3.up); if (l.Normal.y < 0.995f) way = Quaternion.FromToRotation(Vector3.up, turned * l.Normal) * way;
            var roll = new Vector3(0f, 0f, tip) + Pitch(heel) * new Vector3(0f, pad, -tip); if (l.Swings) { var a = heel * Mathf.Deg2Rad; roll = new Vector3(0f, pad * Mathf.Cos(a) + Mathf.Max(0f, tip * Mathf.Sin(a)), roll.z * (1f - Mathf.SmoothStep(0f, 1f, k / 0.4f))); } var paw = level + way * roll;
            if (l.Swings) { var lift = _moving || _move > 0.5f ? fore ? Mix(x => x.LiftFore) : Mix(x => x.LiftHind) : 0.05f; paw.y += lift * Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.88f))); }
            // The bone above the paw leans with the stride: what its own joint in the clip does belongs to one who stands.
            var own = _joint_(foot, foot + 1); var bare = Mathf.Atan2(-own.z, -own.y) * Mathf.Rad2Deg; var ahead = 0f; Vector3 top;
            if (fore)
            {
                top = trunk + _turn[Spine2] * _joint_(Spine2, b); ahead = Mathf.Atan2(paw.z - top.z, top.y - paw.y) * Mathf.Rad2Deg; var slide = Mathf.Clamp(-0.6f * ahead + 0.35f * chest, -34f, 30f); var held = Quaternion.AngleAxis(-Tilt, Vector3.forward) * Pitch(slide); _turn[b] = Quaternion.Slerp(_clip[b], held, _move); top += _turn[b] * _joint_(b, b + 1); b++;
            }
            else { top = trunk + _turn[Hips] * _joint_(Hips, b); ahead = Mathf.Atan2(paw.z - top.z, top.y - paw.y) * Mathf.Rad2Deg; }
            var lean = l.Lean; var most = (_long[b] + _long[b + 1]) * 0.997f; var over = 0f;
            for (var n = 0; n < 3; n++)
            {
                _turn[foot] = Quaternion.Slerp(_clip[foot], way * Pitch(lean - bare), _move); var c = paw - _turn[foot] * own; over = (c - top).magnitude - most; if (over <= 0f || n == 2) { Limb(b, b + 1, top, c, Quaternion.AngleAxis(-Tilt * 0.5f, Vector3.forward) * Vector3.right, fore ? -1f : 1f); break; }
                lean += Mathf.Clamp(over / own.magnitude * Mathf.Rad2Deg * 1.3f, 0f, 22f) * (ahead < 0f ? 1f : -1f);
            }
            _turn[foot + 1] = Quaternion.Slerp(_clip[foot + 1], way * Pitch(heel), _move); if (!l.Swings && over > 0.012f) l.Late = true;
        }

        /// <summary>Two bones from a to c, bent forward (+1) or back (-1) in the plane that has side for its axis.</summary>
        void Limb(int upper, int lower, Vector3 a, Vector3 c, Vector3 side, float bend)
        {
            var l1 = _long[upper]; var l2 = _long[lower]; var line = c - a; var d = line.magnitude; var way = d > 1e-4f ? line / d : Vector3.down; d = Mathf.Clamp(d, Mathf.Abs(l1 - l2) + 0.004f, (l1 + l2) * 0.997f); var n = (side - way * Vector3.Dot(side, way)).normalized;
            var x = (l1 * l1 + d * d - l2 * l2) / (2f * d); var y = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x)); var knee = way * x + Vector3.Cross(way, n) * (bend * y); _turn[upper] = Quaternion.LookRotation(knee, n) * _back[upper]; _turn[lower] = Quaternion.LookRotation(way * d - knee, n) * _back[lower];
        }
    }
}
