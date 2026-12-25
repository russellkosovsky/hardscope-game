using UnityEngine;

namespace Hardscope
{
    /// <summary>One contact's life: its filtered motion and what kind of contact it is.</summary>
    public sealed class Finger
    {
        public int Id; public bool Live, Seen, Thumb, Palm;
        public double Born; public int Age;
        public Vector2 BornPos, Raw, Velocity, Delta;
        public float Speed, Travel, Size, SizePeak, Major, Minor, Pressure, LastPressure;
        /// <summary>Force: usual weight of this finger, how far above it now, and how fast that changes (per second). Kept by ForceTrigger.</summary>
        public float Rest, Over, ForceRate, ForceTrend;
        /// <summary>Touch frames in a row with more, or less, force than the one before.</summary>
        public int Rising, Falling;
        /// <summary>Raw movement since the last touch frame, mm.</summary>
        public Vector2 Moved; public float Step;
        /// <summary>Fastest recent run toward the right and left edges.</summary>
        public float OutRight, OutLeft;
        /// <summary>Top speed of the last moments: a finger is already slowing when it leaves the pad.</summary>
        public float RecentSpeed;
        public bool GlideArmed, GlideSpent; public float Deepest, EntrySpeed; public double ZoneSince;
        public bool LandedBesideFinger, SuspectRegrip, Shrinking;
        Vector2 _smooth, _anchor, _lastStep;

        /// <summary>A finger that may look and aim, not a thumb or a palm.</summary>
        public bool Looks => Live && !Thumb && !Palm;

        public void Land(in Contact c, double t)
        {
            Id = c.Id; Live = Seen = true; Thumb = Palm = GlideArmed = GlideSpent = LandedBesideFinger = SuspectRegrip = Shrinking = false; Born = t; Age = 0;
            BornPos = Raw = _smooth = _anchor = c.Pos; Velocity = Delta = Moved = _lastStep = Vector2.zero;
            Speed = RecentSpeed = Travel = OutRight = OutLeft = Deepest = EntrySpeed = 0; Size = SizePeak = c.Size; Major = c.Major; Minor = c.Minor; Pressure = LastPressure = Rest = c.Pressure; Over = ForceRate = ForceTrend = 0; Rising = Falling = 0;
        }

        public void Track(in Contact c, float dt, AimTuning k, bool trustLanding, bool shaking = false)
        {
            Seen = true; Age++;
            var step = c.Pos - Raw; Raw = c.Pos; Moved = step; Step = step.magnitude;
            Velocity = Vector2.Lerp(Velocity, step / dt, Alpha(k.SpeedCutoff, dt)); Speed = Velocity.magnitude; RecentSpeed = Mathf.Max(RecentSpeed * Mathf.Exp(-dt / 0.06f), Speed);
            var fade = Mathf.Exp(-dt / 0.15f); OutRight = Mathf.Max(OutRight * fade, Velocity.x); OutLeft = Mathf.Max(OutLeft * fade, -Velocity.x);
            Shrinking = c.Size > 0 && c.Size < SizePeak * k.LiftShrink && c.Size < Size * 0.97f; Size = c.Size; SizePeak = Mathf.Max(SizePeak * Mathf.Exp(-dt / 0.2f), c.Size); Major = c.Major; Minor = c.Minor;
            LastPressure = Pressure; Pressure = c.Pressure;

            // A landing finger rolls onto the pad and a lifting one peels off: neither is aiming, unless it is plainly on its way somewhere.
            var fast = step.magnitude / dt; var straight = Vector2.Dot(step, _lastStep) > 0.6f * step.magnitude * _lastStep.magnitude;
            var settling = trustLanding && Age <= k.LandingFrames && !(fast > k.LandingFast && straight && Age > 1); _lastStep = step;
            if (settling || Shrinking && fast < k.LiftFast) { _smooth = _anchor = c.Pos; Delta = Vector2.zero; return; }

            _smooth = Vector2.Lerp(_smooth, c.Pos, Alpha(k.MinCutoff + k.CutoffPerSpeed * Speed, dt));
            var pull = _smooth - _anchor; var len = pull.magnitude; var play = shaking && Speed < k.ShakeSpeed ? k.ShakePlay : k.Stiction; Delta = len > play ? pull * (1f - play / len) : Vector2.zero; _anchor += Delta; Travel += Delta.magnitude;
        }
        static float Alpha(float hz, float dt) { var r = 2f * Mathf.PI * hz * dt; return r / (r + 1f); }
    }
}
