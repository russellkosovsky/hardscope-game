namespace Hardscope
{
    /// <summary>Every number behind the feel. Lengths in mm on the pad, speeds in mm/s, angles in degrees at hip zoom, times in seconds.</summary>
    public sealed class AimTuning
    {
        // Curve: degrees per millimetre against finger speed
        public float SlowGain = 1.1f, FastGain = 4.5f, SlowSpeed = 15f, FastSpeed = 500f, Vertical = 0.7f;
        // One-Euro filter: cutoff in Hz at rest, Hz added per mm/s, and how quickly speed itself is judged
        public float MinCutoff = 5f, CutoffPerSpeed = 0.55f, SpeedCutoff = 14f;
        /// <summary>Play in the filtered position that hides sensor noise when the finger rests.</summary>
        public float Stiction = 0.03f;
        /// <summary>The same while our own motor shakes the pad, for a finger slower than ShakeSpeed. Estimates until measured under a real finger.</summary>
        public float ShakePlay = 0.15f, ShakeSpeed = 40f;
        /// <summary>Touches arrive every 8 ms, pictures do not. The path is read this far behind the clock (half an interval) and continued by at most MaxPredict, so a steady swipe turns at a steady rate.</summary>
        public float ReadBehind = 0.004f, MaxPredict = 0.009f;

        // Landing and lifting
        public int LandingFrames = 3; public float LandingFast = 90f;
        public float LiftShrink = 0.72f, LiftFast = 150f;

        // Telling fingers from thumbs and palms
        public float ThumbZone = 0.2f;              // share of the pad's height
        public float ThumbBelow = 32f;              // this far under the other finger is a thumb
        public float PromoteTravel = 3f;            // a lone low contact that moves this far is a finger after all
        public float PalmMajor = 15f, PalmMajorMoving = 20f, PalmRelease = 11f, PalmLong = 12.5f, PalmRatio = 1.6f, PalmSize = 2.4f;

        // Second finger
        public float RegripBehind = 30f, RegripSpeed = 60f, RegripOverlap = 0.1f;
        public float AimGrace = 0.16f;              // aim survives this long when a finger lifts mid-swipe to grip again
        public float PinchTravel = 12f, TapTime = 0.25f, TapTravel = 3f;

        // Edge glide, degrees per second
        public float EdgeZone = 7f, EdgeDeep = 2f, GlideMin = 90f, GlideMax = 260f, GlideAds = 0.5f, GlideEntrySpeed = 50f, GlideDwell = 0.25f, GlideBack = 1.5f;
        // Flick to turn round: a thrown swipe keeps turning after the finger has left. It takes a finger that leaves the pad sideways at this speed (Easy, Normal, Hard; the owner's usual swipe is
        // 36 mm/s, one in ten is faster than 107, one in a hundred than 229) and is not braking: still at this share of its top speed. FlickFull times that speed gives the whole coast, the least one FlickLeast of it.
        public float[] FlickFrom = { 110f, 180f, 260f }; public float FlickKeeps = 0.6f, FlickFull = 1.5f, FlickLeast = 0.4f, FlickLevel = 1.5f;
        public float CoastMax = 900f, CoastTime = 0.35f, CoastPitch = 0.3f;
        /// <summary>A thing turned with two fingers in a menu: this share of the look, then it swings out this long, from no more than this many degrees per second. 40 mm at any usual pace are about half a turn.</summary>
        public float TurnShare = 0.8f, SwingTime = 0.5f, SwingMax = 340f;

        // Steady press
        public float PressSlip = 1.2f;              // motion a press may cause without meaning it
        public float TrackSpeed = 30f;              // faster than this before the press is tracking, and is left alone
        public float PressBefore = 0.06f, PressAfter = 0.06f, PressWait = 0.12f;
    }
}
