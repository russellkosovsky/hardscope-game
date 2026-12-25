using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Feet on stairs, kerbs and slopes. On level ground the clip walks and nothing is done. When a foot leaves the ground it is known where it will land; if that is a step, a kerb or steep, the foot is taken out of the clip:
    /// it stays where it stands, flies on from where it is and as fast as it goes, no higher over the edges than it must (Fly), and comes down on one tread, clear of the riser, so many treads beyond the other foot. When the body is there it lands,
    /// and Pace makes the clock of the clip (left foot lands at 0, right foot at a half) go along with that. The hips are held on the true line of the stairs: the body itself follows the ground a little late, at a run 15 cm below it going up and above it going down.
    /// Looks at the ground when a foot leaves it, half way and before it lands; a foot on its way to a step every third picture. Nothing for bodies the player does not see (Seen).
    /// </summary>
    public sealed class FootPlacement
    {
        const float Straight = 0.98f; LegPose _own; bool _unseen = true;

        struct Foot
        {
            /// <summary>The sole under the ball of the foot, in the world: as shown, where it left the ground, where it stands or will stand, and how fast it moves.</summary>
            public Vector3 At, From, To, Vel;
            /// <summary>The foot as shown; which way it points on the ground, level.</summary>
            public Quaternion Turn, Face;
            /// <summary>Way: 0 on leaving the ground to 1 on landing, Rest: seconds until then. Own: 1 when it is placed here, 0 when the clip has it. Arch: how high a foot of the clip is lifted over a kerb. Off: a foot that goes back to the clip is still so far from it. Late: metres by which its leg is too short. Start: what the clock said when it left. Pace: metres per second the clip's foot moves over the ground. Near: it saw the stairs late and takes the tread it is coming down on.</summary>
            public float Way, Rest, Own, Arch, Late, Clock, Start, Pitch, Pace; public bool Swings, Taken, Near; public int Looks;
            /// <summary>Where the clip puts it down, seen from the body; the ground the clip's foot walks on, and before the last step; the foothold of the other foot that this step goes out from. Shift: how far beside the clip's place it has to stand because of an edge. Home: where the clip had it, seen from the body, when it was last put down by one who stands.</summary>
            public Vector3 Lead, Normal, Base, Seen, Shift, OldShift, Home, Off; public float Level, OldLevel; public Tread On, BaseOn;
        }
        Foot _left, _right; float _weight, _hips, _lift, _grade, _steep, _stride = 1f, _flat = 1f, _lean, _sway, _speed, _tempo, _dt = 0.016f; int _treads; Vector3 _v, _last, _way; Quaternion _facing; bool _fresh = true, _far; int _frame;

        /// <summary>Degrees the back leans into the climb.</summary>
        public float Lean => _lean * _weight;
        public void Reset() { _weight = _hips = _lift = _grade = _steep = _lean = _sway = _tempo = 0f; _treads = 0; _fresh = _unseen = true; }
        /// <summary>Nobody looks: his feet are the clip's, and start afresh when somebody does.</summary>
        public void Unseen() { if (!_unseen) Reset(); }

        /// <summary>Turns of the clip per second. With a foot on its way to a step they are such that the clip lands with it.</summary>
        public float Pace(float rate, float speed) { _flat = speed / (2f * Mathf.Max(rate, 0.1f)); return _tempo <= 0f || speed < 0.4f ? rate : Mathf.Lerp(rate, _tempo, _weight); }

        /// <summary>For a body whose legs nobody else moves.</summary>
        public void Apply(BodyRig rig, float ground, bool want, float phase, float rate, float dt) 
        {
            var seen = Seen.From(rig.Root.position); if (seen >= Seen.Far) { Unseen(); return; } _own ??= new LegPose(); _own.Read(rig); Apply(_own, seen, ground, want, phase, rate, dt); _own.Write();
        }

        /// <summary>Call after the animated pose is written. ground = height the body stands on; phase and rate = the clock of the walk and its turns per second.</summary>
        public void Apply(LegPose pose, float seen, float ground, bool want, float phase, float rate, float dt)
        {
            var body = pose.Root; body.y = ground; _weight = _unseen ? want ? 1f : 0f : Mathf.MoveTowards(_weight, want ? 1f : 0f, dt * 6f); if (_weight <= 0f) { Reset(); _unseen = false; return; } _unseen = false; _far = seen > Seen.Close; if (dt <= 0f) return; if (Time.frameCount > _frame + 1) _fresh = true; _frame = Time.frameCount;      // nobody looked at him for a while
            var v = _fresh ? Vector3.zero : (body - _last) / dt; v.y = 0f; if (v.sqrMagnitude > 225f || !_fresh && Mathf.Abs(body.y - _last.y) > 1.5f) { _fresh = true; v = Vector3.zero; }
            _dt = dt; _last = body; _v = _fresh ? v : Smooth.Damp(_v, v, 0.03f, dt); _speed = _v.magnitude; _facing = pose.Facing; _way = _speed > 0.3f ? _v / _speed : _facing * Vector3.forward;

            var size = pose.Size; var left = new Shown(pose.L); var right = new Shown(pose.R);
            Step(ref _left, _right, body, left, phase, rate, -1f, size, dt); Step(ref _right, _left, body, right, Mathf.Repeat(phase + 0.5f, 1f), rate, 1f, size, dt); _fresh = false;
            Tempo(); Posture(dt); Pose(pose, left, right, body, size, dt);
        }

        /// <summary>A foot as the clip has it: ankle, sole under the ball, and the way from the one to the other.</summary>
        readonly struct Shown
        {
            public readonly Vector3 Ankle, Ball, Reach; public readonly Quaternion Turn;
            public Shown(in LegPose.Leg l) { Ankle = l.Foot; Turn = l.FootTurn; Reach = l.Reach; Ball = l.Ball; }
        }

        // ------------------------------------------------------------ one foot, one picture
        void Step(ref Foot f, in Foot other, Vector3 body, in Shown clip, float clock, float rate, float side, float size, float dt)
        {
            var facing = _facing; var moving = _speed > 0.3f;
            if (_fresh)
            {
                f = new Foot { Lead = new Vector3(side * 0.11f, 0f, 0.3f) * size, Clock = clock, Face = facing, Turn = clip.Turn, At = clip.Ball, Seen = clip.Ball, OldLevel = body.y }; Stand(ref f, clip.Ball, body, facing, size); f.Home = clip.Ball - body;
                if (Uneven(f, body.y)) { f.Taken = true; f.Own = 1f; f.At = f.From = f.To; f.Turn = facing; } else f.To = f.From = clip.Ball; f.Level = f.To.y; return;
            }
            if (clock < f.Clock - 0.5f && moving) f.Lead = Quaternion.Inverse(facing) * new Vector3(clip.Ball.x - body.x, 0f, clip.Ball.z - body.z); f.Clock = clock;
            var moved = clip.Ball - f.Seen; moved.y = 0f; f.Seen = clip.Ball; f.Pace = moved.magnitude / dt;

            if (!f.Swings)
            {
                // It stands. It leaves when the clip lifts it, or, placed here, when the body has gone past it or the leg cannot follow any longer.
                bool off; if (!f.Taken) off = moving && clock is > 0.08f and < 0.9f && (clip.Ball.y - body.y > 0.03f * size || f.Pace > 0.25f + 0.6f * _speed); else if (moving) off = f.Late > 0.02f || Ahead(body, f.To) > Behind * size && (!other.Swings || _speed > 2.4f); else { var d = clip.Ball - body - f.Home; d.y = 0f; off = !other.Swings && (f.Home == Vector3.zero || d.sqrMagnitude > 0.02f * size * size); }
                if (!off) { if (!f.Taken) f.To = new Vector3(clip.Ball.x + f.Shift.x, f.Level, clip.Ball.z + f.Shift.z); return; }
                f.Swings = true; f.Near = false; f.Way = f.Late = 0f; f.Looks = 0; f.Start = clock; f.From = f.At; f.Vel = Vector3.zero; f.OldLevel = f.Level; f.OldShift = f.Shift; f.Arch = 0f; f.Rest = Mathf.Max(0.1f, (1f - clock) / Mathf.Max(rate, 0.1f)); f.Base = other.To; f.BaseOn = other.Taken ? other.On : default;
            }
            else
            {
                // It comes down when the body is there (or the clip's clock says so), but never faster than a leg can, and soon when he has stopped.
                f.Rest = !moving ? Mathf.Min(f.Rest - dt, 0.3f * (1f - f.Way)) : f.Taken && !f.Near ? (Ahead(f.To, body) - Mathf.Lerp(Mathf.Max(f.Lead.z, 0.25f), Front * size, _steep * 3f)) / _speed : clock < f.Start - 0.02f ? 0f : (1f - clock) / Mathf.Max(rate, 0.1f);
                f.Rest = Mathf.Max(f.Rest, f.Taken ? Mathf.Max(0.12f * (1f - f.Way), (f.To - f.At).magnitude / 16f) : 0.12f * (1f - f.Way)); f.Way = f.Way > 0.995f ? 1f : Mathf.Min(1f, f.Way + (1f - f.Way) * dt / Mathf.Max(f.Rest, dt));
            }

            // Where will it stand? Asked again on the way, because nobody runs quite straight.
            // A foot of the clip looks when it leaves, half way and before it lands; one on its way to a step more often.
            var stops = !moving && f.Home == Vector3.zero; if (stops) f.Way = Mathf.Min(f.Way, 0.4f); var look = stops ? 0 : f.Taken ? f.Looks++ % 3 : f.Looks == 0 || f.Looks == 1 && f.Way > 0.4f || f.Looks == 2 && f.Way > 0.7f && !_far ? 0 * f.Looks++ : 9; if (look < 3 && f.Way < (f.Taken ? 0.75f : 0.9f))
            {
                if (look == 0)
                {
                    if (!other.Swings || other.Rest < f.Rest) { f.Base = other.To; f.BaseOn = other.Taken ? other.On : default; } f.Shift = Vector3.zero;
                    if (moving) Land(ref f, body, facing, side, size); else { Stand(ref f, clip.Ball, body, facing, size); f.Home = clip.Ball - body; } if (moving) f.Home = Vector3.zero; f.Level = f.To.y;
                    // Stairs and steep ground are walked here. A kerb is still a stride of the clip, only that it comes down higher.
                    var steps = f.On.Found || Steep(f) || Mathf.Abs(f.To.y - f.Base.y) > 0.3f || f.Taken && f.Looks > 1; if (steps && !f.Taken) { f.Taken = true; f.Arch = 0f; } else if (!steps && f.Looks == 1 && f.Taken && Mathf.Abs(f.From.y - f.To.y) <= 0.045f) { f.Taken = false; f.Off = f.At - clip.Ball - Vector3.up * (f.Level - body.y); }
                    if (f.Taken) f.Own = 1f;
                }
                if ((look == 1 || !f.Taken) && !f.On.Found && f.Normal.y > 0.97f && Mathf.Abs(f.Level - f.From.y) > 0.045f) Edges(ref f, facing, size);
                // Over the brow of a hill the straight way goes through it.
                else if (look == 2 && f.Taken && !f.On.Found && f.Way < 0.5f) { var half = (f.From + f.To) * 0.5f; if (Down(half, body.y, out var brow)) f.Arch = Mathf.Clamp(brow.point.y - half.y + 0.07f * size, f.Arch, 0.4f * size); }
                if (!f.Taken && look != 2) f.Arch = Mathf.Max(f.Arch, Mathf.Abs(f.Level - f.OldLevel) > 0.045f ? 0.05f * size : 0f);
            }
            if (f.Way >= 1f) { f.Swings = false; f.Own = f.Taken ? 1f : 0f; f.OldLevel = f.Level; f.OldShift = f.Shift; f.Face = facing; }
        }

        /// <summary>How far a is in front of b on his way.</summary>
        float Ahead(Vector3 a, Vector3 b) => (a.x - b.x) * _way.x + (a.z - b.z) * _way.z;
        /// <summary>Going up the feet come down well in front of the hips and leave the ground soon after the body has passed over them; going down it is the other way round.</summary>
        float Front => _grade >= 0f ? 0.2f + 0.1f * _stride : 0.06f + 0.07f * _stride;
        float Behind => _grade >= 0f ? 0.13f : 0.24f;
        /// <summary>Steep the way he goes. Along a slope the clip's own steps are right, only higher and lower.</summary>
        bool Steep(in Foot f) => f.Normal.y < 0.9f || Mathf.Abs(f.Normal.x * _way.x + f.Normal.z * _way.z) > 0.26f * f.Normal.y;
        static bool Uneven(in Foot f, float level) => f.On.Found || Mathf.Abs(f.To.y - level) > 0.045f || f.Normal.y < 0.966f;

        // ------------------------------------------------------------ the ground
        static bool Down(Vector3 p, float from, out RaycastHit h) => Physics.Raycast(new Vector3(p.x, from + 1.15f, p.z), Vector3.down, out h, 2.4f, Layers.SightMask, QueryTriggerInteraction.Ignore) && h.normal.y > 0.6f;

        /// <summary>The next foothold of one who walks: where the clip would put it; on a flight and uphill one step beyond the other foot.</summary>
        void Land(ref Foot f, Vector3 body, Quaternion facing, float side, float size)
        {
            var line = body + facing * new Vector3(side * 0.095f * size, 0f, 0f); var to = facing * Vector3.forward; f.On = default; f.Normal = Vector3.up; var goes = Straightness(f.BaseOn); var more = f.BaseOn.Found && (goes > 0f ? f.BaseOn.Index < f.BaseOn.Last : f.BaseOn.Index >= 0); if (more && !f.BaseOn.Felt) { Climb(ref f, f.BaseOn, line, to, size); return; }
            var p = (_steep > 0f || more || f.BaseOn.Found) && !f.Near && (f.Taken || f.Way < 0.35f) ? line + _way * (Ahead(f.Base, line) + Mathf.Lerp(_flat, _stride, _steep * 3f)) : body + _v * f.Rest + facing * f.Lead; f.To = new Vector3(p.x, f.Base.y, p.z); var far = Ahead(p, body); if (!Down(far > 1.25f ? p - _way * (far - 1.25f) : p, body.y, out var h)) return;
            if (Treads.At(h, p, out var t)) { if (f.Near || f.Way > 0.35f && !f.Taken) { f.Near = true; Place(ref f, p, t, to, size); return; } Climb(ref f, t.Along(-Ahead(p, f.Base) * Straightness(t)), line, to, size); return; }
            f.To.y = h.point.y - ((p.x - h.point.x) * h.normal.x + (p.z - h.point.z) * h.normal.z) / h.normal.y; f.Normal = h.normal;
            // Off the last step on to the floor: its edge is still in the way.
            if (f.BaseOn.Found && !f.BaseOn.Felt && Mathf.Abs(f.From.y - f.To.y) > 0.045f) { t = f.BaseOn.Along(Ahead(p, f.Base) * goes); if (Mathf.Abs(t.Y - f.To.y) < 0.03f) { f.On = t; return; } }
            if (far > 1.25f || h.normal.y < 0.97f || !f.Taken && f.Looks < 2) return;
            // The toes would be in a step: up on it.
            var toes = p + to * (0.1f * size); if (Down(toes, body.y, out var g) && g.normal.y > 0.97f && g.point.y > h.point.y + 0.045f && !Treads.At(g, toes, out _)) { f.To = new Vector3(toes.x, g.point.y, toes.z); f.Shift = toes - p; }
        }

        /// <summary>So many treads from the one under the other foot, never more than a leg can reach. The first step from the floor is a smaller one.</summary>
        void Climb(ref Foot f, Tread from, Vector3 line, Vector3 to, float size)
        {
            var straight = Straightness(from); if (Mathf.Abs(straight) < 0.35f) { var p = line + _way * (Ahead(f.Base, line) + _flat); Place(ref f, p, from.Along(Vector3.Dot(p - f.Base, from.Up)), to, size); return; }
            Stride(from); var up = straight > 0f ? 1 : -1; var floor = up > 0 ? from.Index < 0 : from.Index >= from.Last; var step = floor ? 0.8f * _stride : _stride; var on = from; on.Index = from.Index + up * _treads;
            if (floor) { var near = from.Along(step * straight).Index; var most = from.Index + up * Mathf.Max(1, _treads - 1); on.Index = up > 0 ? Mathf.Min(near, most) : Mathf.Max(near, most); } on.Index = Mathf.Clamp(on.Index, -1, from.Last);
            var edge = (on.Index - from.Index) * from.Depth - from.Into; on.Into = Spot(on, step * straight - edge, to, size); var rise = edge + on.Into; on.Y = from.Y + (on.Index - from.Index) * from.Rise; on.Ramp = from.Ramp + rise / from.Depth * from.Per; f.To = line + _way * (Ahead(f.Base, line) + rise / straight); f.To.y = on.Y; f.On = on;
        }
        /// <summary>As many treads at once as keep the legs from whirring.</summary>
        void Stride(in Tread t)
        {
            var one = t.Depth / Mathf.Max(0.35f, Mathf.Abs(Straightness(t))); var fast = Mathf.Lerp(3.4f, 5.4f, (_speed - 1f) / 4f); var many = _speed / one;
            if (_treads == 0 || many / _treads > fast * 1.1f || many / _treads < fast * 0.6f) _treads = Mathf.Clamp(Mathf.CeilToInt(many / fast), 1, Mathf.Max(1, Mathf.FloorToInt(1.0f / t.Rise))); _stride = _treads * one;
        }
        float Straightness(in Tread t) => _way.x * t.Up.x + _way.z * t.Up.z;

        /// <summary>A step that is what it looks like: its own edge, and the riser of the next one, felt with two level rays.</summary>
        void Edges(ref Foot f, Quaternion facing, float size)
        {
            const float far = 0.45f; var climbs = f.To.y > f.From.y; var up = climbs ? _way : -_way; var into = far; var next = 0f; var p = f.To;
            if (Physics.Raycast(new Vector3(p.x, p.y - 0.03f, p.z) - up * far, up, out var h, far, Layers.SightMask, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.normal.y) < 0.3f) { var n = new Vector3(-h.normal.x, 0f, -h.normal.z).normalized; into = (far - h.distance) * Vector3.Dot(up, n); up = n; }
            if (Physics.Raycast(new Vector3(p.x, p.y + 0.07f, p.z), up, out h, far, Layers.SightMask, QueryTriggerInteraction.Ignore)) next = h.distance;
            if (into >= far && next <= 0f) return; var depth = next > 0f ? into + next : 9f; var rise = Mathf.Abs(f.To.y - f.From.y); var many = next > 0f && into < far ? Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(Vector3.Dot(f.To - f.From, up)) / depth)) : 1;
            var t = new Tread { Up = up, Y = p.y, Rise = rise / many, Depth = depth, Into = into, Index = many > 1 ? 50 : 0, Last = many > 1 ? 100 : climbs ? 0 : 1, Ramp = p.y, Felt = true }; if (many > 1) Stride(t); Place(ref f, p, t, facing * Vector3.forward, size); if (many < 2) { f.Shift += f.To - p; f.Shift.y = 0f; f.Level = f.To.y; if (!f.Taken) f.On = default; }
        }

        /// <summary>The foothold of one who stands: under him, on stairs with the feet closer together.</summary>
        void Stand(ref Foot f, Vector3 p, Vector3 body, Quaternion facing, float size)
        {
            f.On = default; f.Normal = Vector3.up; f.To = new Vector3(p.x, body.y, p.z); if (!Down(p, body.y, out var h)) return;
            if (Treads.At(h, p, out var t)) { var in_ = -0.6f * Vector3.Dot(p - body, t.Up); Place(ref f, p + t.Up * in_, t.Along(in_), facing * Vector3.forward, size); return; } f.To.y = h.point.y; f.Normal = h.normal;
        }

        /// <summary>Moves p to where a foot stands well on the nearest tread.</summary>
        static void Place(ref Foot f, Vector3 p, Tread t, Vector3 to, float size)
        {
            Room(t, to, size, out var low, out var high); if (t.Index < t.Last && t.Into > high && t.Into - high > t.Depth + low - t.Into) { t.Index++; t.Into -= t.Depth; t.Y += t.Rise; } else if (t.Index >= 0 && t.Into < low && low - t.Into > t.Into + t.Depth - high) { t.Index--; t.Into += t.Depth; t.Y -= t.Rise; }
            var into = Spot(t, t.Into, to, size); f.To = p + t.Up * (into - t.Into); f.To.y = t.Y; t.Into = into; f.On = t; f.Normal = Vector3.up;
        }
        /// <summary>The ball of the foot stands behind the edge, toes or heel clear of the next riser; on the floor before a flight and behind it there is room.</summary>
        static float Spot(in Tread t, float into, Vector3 to, float size)
        {
            Room(t, to, size, out var low, out var high); var best = Mathf.Lerp(low, high, to.x * t.Up.x + to.z * t.Up.z > 0f ? 0.7f : 0.4f); return t.Index < 0 ? Mathf.Min(into, high) : t.Index >= t.Last ? Mathf.Max(into, low) : Mathf.Clamp(Mathf.Lerp(into, best, 0.6f), low, high);
        }
        static void Room(in Tread t, Vector3 to, float size, out float low, out float high)
        {
            var along = to.x * t.Up.x + to.z * t.Up.z; low = (along < -0.5f ? 0.03f : 0.045f) * size; high = Mathf.Max(low, t.Depth - Mathf.Max(0.085f * along, -0.19f * along) * size - 0.012f);
        }

        // ------------------------------------------------------------ the way of a foot through the air
        /// <summary>
        /// One picture on the way to the foothold, from where the foot is and as fast as it goes, so nothing ever jumps, whatever the next look says. Over the ground it follows the smoothest curve that is there in time;
        /// its height is that of a string pulled tight over the edges in between: no higher than it must, and so the knee stays down.
        /// </summary>
        void Fly(ref Foot f, float ground, float size, float dt)
        {
            var left = Mathf.Max(f.Rest, dt); var land = _way * (0.3f * _speed); if (left <= dt * 1.01f) { f.Vel = (f.To - f.At) / dt; f.At = f.To; return; }
            var gone = f.To - f.At; var up = -9f; var steps = f.On.Found; var free = (f.To.y < f.From.y - 0.05f ? 0.2f : 0.06f) * size; const int n = 8;
            for (var i = 1; i <= n; i++)
            {
                var u = (float)i / n; var t = u * left; var w = Mathf.Lerp(f.Way, 1f, u); float high; if (i == n) high = f.To.y; else
                {
                    var p = f.At + Along(gone, f.Vel, land, left, u); var a = Heel(w) * Mathf.Deg2Rad; var c = Mathf.Cos(a) * size; var d = Mathf.Sin(a) * size; var to = f.Face * Vector3.forward;
                    if (steps) high = 0.02f + free * w * (1f - w) + Mathf.Max(Floor(f, p + to * (0.085f * c)) + Mathf.Max(0f, 0.085f * d), Mathf.Max(Floor(f, p), Floor(f, p - to * (0.17f * c)) - 0.17f * d)); else high = Mathf.Lerp(f.From.y, f.To.y, w) + Mathf.Max(0.08f * size, f.Arch) * Bump(w);
                }
                up = Mathf.Max(up, (high - f.At.y) / Mathf.Max(t - 0.012f, dt));
            }
            var k = dt / left; var step = Along(gone, f.Vel, land, left, k); var vy = Smooth.Damp(f.Vel.y, up, 0.011f, dt); var v = Speed(gone, f.Vel, land, left, k); f.At += new Vector3(step.x, vy * dt, step.z); f.Vel = new Vector3(v.x, vy, v.z);
        }
        /// <summary>The smoothest curve over way in time t that starts with speed a and ends with speed b: how far along it is at the share u, and how fast.</summary>
        static Vector3 Along(Vector3 way, Vector3 a, Vector3 b, float t, float u) { var q = u * u; var c = q * u; return way * (3f * q - 2f * c) + a * (t * (c - 2f * q + u)) + b * (t * (c - q)); }
        static Vector3 Speed(Vector3 way, Vector3 a, Vector3 b, float t, float u) { var q = u * u; return way * (6f * (u - q) / t) + a * (3f * q - 4f * u + 1f) + b * (3f * q - 2f * u); }
        /// <summary>Height of the steps under a point.</summary>
        static float Floor(in Foot f, Vector3 q) => f.On.Floor(q - f.To);
        /// <summary>Up at once, then level, down more gently.</summary>
        static float Bump(float s) { var x = Mathf.Clamp01(4f * s * (1f - s)); return s < 0.5f ? 1f - Mathf.Pow(1f - x, 2.2f) : Mathf.Pow(x, 0.8f); }
        /// <summary>Degrees the heel is above the toes: up behind when it leaves, toes up over the edges, down flat; going down it lands on the ball.</summary>
        float Heel(float s) => _grade >= -0.1f ? s < 0.2f ? 52f : Mathf.Lerp(52f, -10f, Mathf.SmoothStep(0f, 1f, (s - 0.2f) / 0.45f)) + 13f * Mathf.SmoothStep(0f, 1f, (s - 0.75f) / 0.25f) : Mathf.Lerp(45f, 20f, Mathf.SmoothStep(0f, 1f, (s - 0.15f) / 0.5f));

        // ------------------------------------------------------------ the body
        /// <summary>The foot that lands next sets the clock.</summary>
        void Tempo()
        {
            _tempo = 0f; var l = _left.Swings && _left.Taken && !_left.Near; var r = _right.Swings && _right.Taken && !_right.Near; if (_speed < 0.3f || _steep <= 0f && !l && !r) return; var own = _speed / (2f * Mathf.Lerp(_flat, _stride, _steep * 3f));
            _tempo = Mathf.Clamp(l && (!r || _left.Rest < _right.Rest) ? Turns(_left) : r ? Turns(_right) : own, own * 0.6f, own * 1.7f); static float Turns(in Foot f) => (1f - f.Clock) / Mathf.Max(0.01f, f.Rest);
        }

        /// <summary>How steep it goes between the two footholds, and what that does to the back.</summary>
        void Posture(float dt)
        {
            var along = Ahead(_right.To, _left.To); var g = Mathf.Abs(along) > 0.15f && _speed > 0.3f ? Mathf.Clamp((_right.To.y - _left.To.y) / along, -1f, 1f) : 0f;
            _grade = Smooth.Damp(_grade, g, 0.05f, dt); _steep = Mathf.Clamp01((Mathf.Abs(_grade) - 0.1f) / 0.25f); var flight = _left.On.Found && _left.Taken || _right.On.Found && _right.Taken; if (!flight) { _treads = 0; if (_steep > 0f) _stride = _flat * (1f - 0.8f * Mathf.Min(Mathf.Abs(_grade), 0.6f)); }
            _lean = Smooth.Damp(_lean, _grade > 0f ? Mathf.Min(_grade, 0.8f) * (9f + 1.2f * _speed) : Mathf.Max(_grade, -0.8f) * 5f, 0.09f, dt);
        }

        /// <summary>Height of the line through the steps at p, level before the first and behind the last.</summary>
        static float Ramp(in Foot f, Vector3 p) { var t = f.On; var floor = t.Y - (t.Index + 1) * t.Rise; return Mathf.Clamp(t.Ramp + ((p.x - f.To.x) * t.Up.x + (p.z - f.To.z) * t.Up.z) / t.Depth * t.Per, floor, floor + (t.Last + 1) * t.Rise); }
        /// <summary>How far the line of the stairs is above the body: whoever moves him follows the ground a little late, up he hangs below it and down above it. Nothing for a foot that is not on a flight.</summary>
        bool Line(in Foot f, Vector3 body, out float high)
        {
            high = 0f; if (!f.Taken || !f.On.Found || f.On.Felt) return false; high = Ramp(f, body) - body.y; return true;
        }

        void Pose(LegPose p, in Shown left, in Shown right, Vector3 body, float size, float dt)
        {
            var on = Line(_left, body, out var ll); var line = ll; if (Line(_right, body, out ll)) { line = on ? (line + ll) * 0.5f : ll; on = true; } _lift = Smooth.Damp(_lift, on ? Mathf.Clamp(line, -0.22f, 0.22f) : 0f, 0.04f, dt); line = _lift; var own = Mathf.Max(_left.Own, _right.Own);
            if (own <= 0f && Mathf.Abs(_left.Level - body.y) + Mathf.Abs(_right.Level - body.y) + Mathf.Abs(_hips) + Mathf.Abs(_lift) < 0.004f && _left.Normal.y + _right.Normal.y > 1.9996f) { Keep(ref _left, left); Keep(ref _right, right); return; }
            Aim(ref _left, left, body, size, dt, out var la, out var lt); Aim(ref _right, right, body, size, dt, out var ra, out var rt);

            Sway(p, size, dt); var want = line + Mathf.Min(0f, Mathf.Min(Landing(p.L, _left, body, size), Landing(p.R, _right, body, size)));
            var most = Mathf.Min(Spare(p, p.L, ref _left, left, want, ref la, ref lt), Spare(p, p.R, ref _right, right, want, ref ra, ref rt)); _hips = Mathf.Min(Smooth.Damp(_hips, Mathf.Min(want, most), 0.045f, dt), most + 0.015f); p.Move(Vector3.up * (_hips * _weight));
            Follow(p.L, _left, ref la); Follow(p.R, _right, ref ra);
            Set(p, ref p.L, ref _left, left, la, lt, -1f); Set(p, ref p.R, ref _right, right, ra, rt, 1f);
        }
        /// <summary>The hips lean into the climb; the side whose leg comes up goes along with it, and the weight goes over the other foot.</summary>
        void Sway(LegPose p, float size, float dt)
        {
            var side = (_right.Swings && _right.Taken ? Bump(_right.Way) : 0f) - (_left.Swings && _left.Taken ? Bump(_left.Way) : 0f); _sway = Smooth.Damp(_sway, side * _steep, 0.04f, dt); var k = _sway * _weight;
            p.Move(_facing * new Vector3(-0.022f * k * size, 0f, 0f)); p.Turn(Quaternion.AngleAxis(_lean * 0.6f * _weight, Vector3.Cross(Vector3.up, _way)) * (_facing * Quaternion.Euler(0f, -5f * k, 4f * k) * Quaternion.Inverse(_facing)));
        }
        void Keep(ref Foot f, in Shown clip) { f.Vel = (clip.Ball - f.At) / _dt; f.At = clip.Ball; f.Turn = clip.Turn; }

        /// <summary>Where the ankle goes in this picture and how the foot is turned.</summary>
        void Aim(ref Foot f, in Shown clip, Vector3 body, float size, float dt, out Vector3 ankle, out Quaternion turn)
        {
            // As in the clip, on its own ground.
            var level = f.Level; var shift = f.Shift; if (f.Swings) { level = Mathf.Lerp(f.OldLevel, f.Level, Mathf.SmoothStep(0f, 1f, f.Level > f.OldLevel ? f.Way * 1.4f : f.Way * 1.4f - 0.4f)) + (f.Taken ? 0f : f.Arch * Bump(f.Way)); shift = Vector3.Lerp(f.OldShift, f.Shift, Mathf.SmoothStep(0f, 1f, f.Way)); } var planted = Mathf.Clamp01(1.6f - (clip.Ankle.y - body.y) / (0.16f * size)); ankle = clip.Ankle + shift + Vector3.up * (level - body.y); turn = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, f.Normal), planted) * clip.Turn; if (f.Own <= 0f) return;
            // On its way back into the clip.
            if (f.Swings && !f.Taken) { var k = 1f - Mathf.SmoothStep(0f, 1f, f.Way); f.Own = Mathf.Max(k, 0.001f); var sole = ankle + turn * clip.Reach + f.Off * k; turn = Quaternion.Slerp(turn, f.Turn, k * 0.9f); ankle = sole - turn * clip.Reach; return; }
            // Or placed.
            Vector3 ball; Quaternion q; if (f.Swings) { Fly(ref f, body.y, size, dt); ball = f.At; f.Pitch = Heel(f.Way); q = Quaternion.Slerp(f.Face, _facing, f.Way) * Quaternion.Euler(f.Pitch, 0f, 0f); }
            else
            {
                ball = f.To; var t = (Ahead(body, f.To) + Front * size) / ((Front + Behind) * size); var heel = _speed < 0.3f ? 0f : (_grade > -0.1f ? 0f : 20f * Mathf.Clamp01(1f - t / 0.3f)) + 45f * Mathf.SmoothStep(0f, 1f, (t - 0.55f) / 0.45f); f.Pitch = Smooth.Damp(f.Pitch, heel, 0.015f, dt); q = Quaternion.FromToRotation(Vector3.up, f.Normal) * f.Face * Quaternion.Euler(f.Pitch, 0f, 0f);
            }
            turn = Smooth.Damp(f.Turn, q, 0.016f, dt); ankle = ball - turn * clip.Reach;
        }

        /// <summary>How much higher than in the clip the hips may be with this foot still reaching its place. A foot at the end of its time gives by lifting the heel.</summary>
        float Spare(LegPose p, in LegPose.Leg l, ref Foot f, in Shown clip, float want, ref Vector3 ankle, ref Quaternion turn)
        {
            f.Late = 0f; if (f.Own > 0f ? f.Swings && f.Way < 0.6f : f.Swings || f.Level >= p.Root.y - 0.002f) return 9f;
            var a = l.Thigh; var leg = l.Long * Straight; var up = Up(ankle); if (f.Own <= 0f) return up; if (f.Swings) return 9f;
            for (var i = 0; i < 6 && up < want && f.Pitch < (_speed < 0.3f ? 6f : 58f); i++) { f.Pitch += 7f; turn = Quaternion.FromToRotation(Vector3.up, f.Normal) * f.Face * Quaternion.Euler(f.Pitch, 0f, 0f); ankle = f.To - turn * clip.Reach; up = Up(ankle); }
            f.Late = want - up; return up;
            float Up(Vector3 e) { var x = e.x - a.x; var z = e.z - a.z; return e.y + Mathf.Sqrt(Mathf.Max(0f, leg * leg - x * x - z * z)) - a.y; }
        }

        /// <summary>The same for a foot on its way, worked out for the moment it lands: the hips go there in good time and evenly, not when it is too late.</summary>
        float Landing(in LegPose.Leg l, in Foot f, Vector3 body, float size)
        {
            if (!f.Taken || !f.On.Found || _speed < 0.3f) return 9f; var ahead = Front * size; var turn = _facing * Quaternion.Euler(_grade < -0.1f ? 20f : 0f, 0f, 0f); var ankle = turn * -l.Reach;
            var y = (f.On.Felt ? _grade * ahead : f.To.y - Ramp(f, f.To - _way * ahead)) + ankle.y; var flat = ankle + _way * ahead - new Vector3(l.Thigh.x - body.x, 0f, l.Thigh.z - body.z); var leg = l.Long * 0.97f; return y + Mathf.Sqrt(Mathf.Max(0f, leg * leg - flat.x * flat.x - flat.z * flat.z)) - (l.Thigh.y - body.y);
        }

        /// <summary>A foot that has left the ground is pulled after the hip before its leg is straight.</summary>
        static void Follow(in LegPose.Leg l, in Foot f, ref Vector3 ankle)
        {
            if (!f.Swings || f.Own <= 0f) return; var a = l.Thigh; var most = l.Long * Mathf.Lerp(Straight, 0.95f, Mathf.Min(f.Way * 8f, (1f - f.Way) * 6f)); var d = ankle - a; if (d.sqrMagnitude > most * most) ankle = a + d.normalized * most;
        }

        /// <summary>Where a knee points: forward and a little outward, over the line from hip to foot and never across it.</summary>
        public static Vector3 Knee(Vector3 hip, Vector3 ankle, Quaternion facing, float side)
        {
            var u = (ankle - hip).normalized; var right = facing * Vector3.right; var p = facing * new Vector3(0f, 0.15f, 1f); var x = Vector3.Dot(u, right); return p + right * (x * Vector3.Dot(p, u) / Mathf.Max(0.2f, 1f - x * x) + 0.07f * side);
        }

        void Set(LegPose p, ref LegPose.Leg l, ref Foot f, in Shown clip, Vector3 ankle, Quaternion turn, float side)
        {
            if (_weight < 1f) { ankle = Vector3.Lerp(clip.Ankle, ankle, _weight); turn = Quaternion.Slerp(clip.Turn, turn, _weight); }
            var pole = Vector3.Lerp(l.Knee + l.ThighTurn * new Vector3(0f, 0f, 0.6f), l.Thigh + Knee(l.Thigh, ankle, _facing, side), f.Own); p.Reach(ref l, ankle, pole, turn); f.Turn = turn; var at = ankle + turn * clip.Reach; if (f.Own < 1f || !f.Swings) f.Vel = (at - f.At) / _dt; f.At = at;
            if (f.Own > 0f) { var flat = f.Swings ? 1f - Mathf.Clamp01(f.Way * 5f) : 1f; p.Curl(ref l, Quaternion.Slerp(l.ToeTurn, Quaternion.Slerp(turn, f.Face, flat * Mathf.Clamp01(f.Pitch / 10f)), f.Own * _weight)); }
        }
    }
}
