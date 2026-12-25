using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A foot that carries the body stays where it touched the ground, whatever the loops above it do: blend, speed up, turn, stop. What the pose would let it slip is taken back frame by frame and given up while the foot swings.
    /// Standing still, a foot that is too far from its place takes one small step there.
    /// </summary>
    public sealed class FootHold
    {
        /// <summary>The middle of the left foot's stand in every moving loop; the right foot's comes half a stride later.</summary>
        public const float Mid = 0.15f;
        const float Far = 0.34f, Astray = 0.075f, HeelBack = 0.055f, Clear = 0.028f;
        struct Foot { public Vector3 Off, Heel, Ball, From; public float Step, Free; public bool Let; }
        Foot _l, _r; bool _fresh = true; Vector3 _root;

        public void Reset() { _fresh = true; _l = _r = default; }
        /// <summary>How far the feet are from where the pose has them, metres.</summary>
        public float Strain => Mathf.Sqrt(Mathf.Max(_l.Off.sqrMagnitude, _r.Off.sqrMagnitude));

        /// <summary>left, right: where the pose puts the ankles; comes back as where they belong. by: how far the hips are moved besides. down: share of the stride a foot stands; still: 1 = the pose is that of a man who stands; grip: 0 = leave the feet alone.</summary>
        public void Apply(LegPose pose, float phase, float down, float still, float grip, float dt, Vector3 by, ref Vector3 left, ref Vector3 right)
        {
            var root = pose.Root; var size = pose.Size; if (_fresh || grip <= 0f || (root - _root).sqrMagnitude > 1f) { _l = _r = default; Sole(pose.L, left, size, out _l.Heel, out _l.Ball); Sole(pose.R, right, size, out _r.Heel, out _r.Ball); _fresh = grip <= 0f; _root = root; return; }
            _root = root; var most = Far * size;
            Follow(ref _l, pose.L, left, Carries(phase - Mid, down, still), size, most, by, dt); Follow(ref _r, pose.R, right, Carries(phase - Mid - 0.5f, down, still), size, most, by, dt);
            if (still > 0.98f && _l.Step <= 0f && _r.Step <= 0f) { ref var f = ref _l; if (_r.Off.sqrMagnitude > _l.Off.sqrMagnitude) f = ref _r; if (f.Off.sqrMagnitude > Astray * Astray) { f.Step = 0.0001f; f.From = f.Off; } }
            left += Out(ref _l, still, dt) * grip + Up(_l, root.y, size); right += Out(ref _r, still, dt) * grip + Up(_r, root.y, size);
        }

        /// <summary>1 while the foot carries, 0 while it swings.</summary>
        static float Carries(float u, float down, float still) { u = Mathf.Abs(Mathf.Repeat(u + 0.5f, 1f) - 0.5f); return Mathf.Max(Mathf.SmoothStep(0, 1, (down * 0.5f - u) / 0.05f + 0.6f), Mathf.InverseLerp(0.8f, 1f, still)); }

        static void Sole(in LegPose.Leg l, Vector3 at, float size, out Vector3 heel, out Vector3 ball)
        {
            heel = at + l.FootTurn * new Vector3(0f, -l.Is.High, -HeelBack * size); ball = at + l.FootTurn * (l.Is.Toe + l.Curl * new Vector3(0f, -l.Is.ToeHigh, 0f));
        }

        /// <summary>The lowest point of the sole must not move over the ground. Once the leg is straight he has to let go.</summary>
        static void Follow(ref Foot f, in LegPose.Leg l, Vector3 at, float carries, float size, float most, Vector3 by, float dt)
        {
            Sole(l, at, size, out var heel, out var ball); if (carries <= 0f || f.Off.sqrMagnitude < 0.0009f) f.Let = false; else if ((at + f.Off - l.Thigh - by).sqrMagnitude > l.Long * l.Long * 0.955f) f.Let = true; if (f.Let) carries = 0f; f.Free = f.Step > 0f ? 0f : 1f - carries; if (f.Step > 0f) carries = 0f; var onHeel = Mathf.Clamp01(0.5f + (ball.y - heel.y) / 0.012f); var slip = Vector3.Lerp(ball - f.Ball, heel - f.Heel, onHeel); slip.y = 0f; f.Heel = heel; f.Ball = ball;
            f.Off -= slip * carries; if (f.Step <= 0f) f.Off *= Mathf.Pow(2f, -dt * (1f - carries) / 0.035f); f.Off = Vector3.ClampMagnitude(f.Off, most);
        }

        /// <summary>No sole goes through the floor (bodies differ a little in feet and shins), and a foot on its way clears it, also where two loops are mixed.</summary>
        static Vector3 Up(in Foot f, float floor, float size) => new(0f, Mathf.Clamp(floor + f.Free * Clear * size - Mathf.Min(f.Heel.y, f.Ball.y), 0f, 0.08f), 0f);

        static Vector3 Out(ref Foot f, float still, float dt)
        {
            if (f.Step <= 0f) return f.Off; f.Step += dt / (0.2f + f.From.magnitude * 0.3f); if (f.Step >= 1f || still < 0.5f) { f.Step = 0f; if (still >= 0.5f) f.Off = Vector3.zero; return f.Off; }
            f.Off = f.From * (1f - Mathf.SmoothStep(0, 1, f.Step)); return f.Off + Vector3.up * (Mathf.Sin(f.Step * Mathf.PI) * (0.025f + f.From.magnitude * 0.16f));
        }
    }
}
