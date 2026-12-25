using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Turns fingers on a pad into look, aim and fire. Pure logic: no engine objects, no clock of its own, no allocation.
    /// Each game frame: Begin, then Press and Feed for whatever arrived, then End for the degrees to turn (at hip zoom; the service divides by magnification).
    /// </summary>
    public sealed class AimEngine
    {
        public readonly AimTuning K = new(); public readonly ForceTrigger Trigger = new();
        /// <summary>The pad measures force (Force Touch).</summary>
        public bool ForcePad = true;
        /// <summary>Was our own motor moving the pad at this time (or a moment before)? Null = it never does.</summary>
        public Func<double, bool> Shaking;
        /// <summary>For the log: while a finger rests and no press begins or ends, how much force and position jump from one touch frame to the next, with our motor running (true) or not.</summary>
        public event Action<bool, float, float> Jitter;
        /// <summary>For the log: the last finger left while it moved and nobody aimed. Its sideways speed in mm/s, that as a share of its top speed, and whether it turned the player round.</summary>
        public event Action<float, float, bool> Left;
        /// <summary>Coasts that a new touch stopped within a fifth of a second: probably nobody wanted them.</summary>
        public int Halted { get; private set; }
        // Settings
        public TrackpadScheme Scheme; public float Speed = 1f, Precision = 1f; public bool EdgeGlide = true, Coast = true, SteadyPress = true, TapToFire;
        /// <summary>How hard a swipe has to be thrown to turn the player round: 0 Easy, 1 Normal, 2 Hard.</summary>
        public int Flick = 1;
        /// <summary>False on the pointer backend: no true positions, so no edges, thumbs, landing rules or prediction.</summary>
        public bool HasPositions = true; public float Width = 156f, Height = 96f;
        // What the game is doing
        public bool Scoped; public float Ads;
        // Results
        public bool AimHeld { get; private set; }
        public bool FireHeld { get; private set; }
        public bool FirePressed { get; private set; }
        public bool ZoomToggled { get; private set; }
        public int Stage { get; private set; }
        /// <summary>Degrees per second, signed for the coast.</summary>
        public float GlideRate { get; private set; }
        public float CoastRate { get; private set; }
        public float FingerSpeed { get; private set; }
        /// <summary>When the look finger last moved on purpose.</summary>
        public double LastMoved { get; private set; } = -9;
        public double NewestTouch { get; private set; } = -9;
        /// <summary>Finger speed, but 0 for a finger that only trembles.</summary>
        public float MovingSpeed => NewestTouch - LastMoved < 0.06 ? FingerSpeed : 0f;
        /// <summary>A press is being steadied right now.</summary>
        public bool Steadying => _now < _freezeUntil;
        /// <summary>What the last press would have done to the aim, in mm, had it not been steadied.</summary>
        public float Slip => _slip.magnitude;
        public readonly Finger[] Fingers = new Finger[TouchFrame.Max + 2];

        struct Step { public double T; public Vector2 Mm, Raw, Deg, Sum; }
        readonly Step[] _path = new Step[32]; int _steps;
        double _now, _lastFeed = -9; Vector2 _sum, _emitted;
        double _freezeUntil = -9, _lastFire = -9, _graceUntil = -9, _lastToggle = -9, _pulseUntil = -9, _roseAt = -9, _stageAt = -9; Vector2 _slip;
        bool _toggled, _pressIsToggle, _pinched; float _pinchBase, _magnified; Vector2 _coast; double _coastStart; float _coastTime;
        int _glideSide; Finger _leader;

        public AimEngine() { for (var i = 0; i < Fingers.Length; i++) Fingers[i] = new Finger(); Trigger.Watch(Fingers); }

        /// <summary>Forget everything: focus lost, menu opened, device changed.</summary>
        public void Reset()
        {
            Trigger.Reset(_now); foreach (var f in Fingers) f.Live = false;
            AimHeld = FireHeld = FirePressed = ZoomToggled = _toggled = _pressIsToggle = _pinched = false; Stage = 0; GlideRate = CoastRate = FingerSpeed = _pinchBase = _magnified = 0; _coast = _slip = Vector2.zero; _emitted = _sum; _steps = 0; _glideSide = 0; _leader = null;
            _freezeUntil = _graceUntil = _pulseUntil = -9;
        }

        public int LookFingers { get { var n = 0; foreach (var f in Fingers) if (f.Looks) n++; return n; } }
        public bool Touched { get { foreach (var f in Fingers) if (f.Live) return true; return false; } }

        public void Begin(double now) { _now = now; FirePressed = ZoomToggled = false; }

        // ---------------------------------------------------------------- press
        /// <summary>The system's own click changed: 0 released, 1 clicked, 2 deep click. Only a hint while our own trigger can read force. secondary: it was called a right click (two fingers).</summary>
        public void SystemStage(int stage, double t, bool secondary = false)
        {
            var count = Trigger.System(stage, t, Fingers); if (Trigger.Healthy && !count) return;
            Trigger.Force(Trigger.Healthy ? 1 : stage, t); Press(Trigger.Healthy ? 1 : stage, t, secondary);
        }
        /// <summary>Our trigger moved: 0 released, 1 pressed, 2 (Squeeze) pressed through.</summary>
        void Press(int stage, double t, bool secondary = false)
        {
            var before = Stage; if (stage == before) return; Stage = stage;
            if (before == 0) _pressIsToggle = Scheme == TrackpadScheme.Toggle && (secondary || LookFingers >= 2);
            Steady(t);
            if (_pressIsToggle) { if (before == 0) Toggle(t); if (stage == 0) _pressIsToggle = false; return; }
            var need = Scheme == TrackpadScheme.Squeeze ? 2 : 1;
            if (stage >= need && before < need) Fire(t); else if (stage < need) FireHeld = false;
        }
        void Fire(double t) { FirePressed = FireHeld = true; _lastFire = t; _coast = Vector2.zero; }
        /// <summary>A light tap: fires if the player chose that. With several fingers it is the Toggle scheme's switch.</summary>
        public void Tap(double t, bool secondary = false)
        {
            if (Stage > 0) return;
            if (secondary) { if (Scheme == TrackpadScheme.Toggle) Toggle(t); return; }
            if (TapToFire) { Fire(t); _pulseUntil = t + 0.05; }
        }
        void Toggle(double t) { if (t - _lastToggle < 0.15) return; _lastToggle = t; _toggled = !_toggled; }
        /// <summary>Drops a toggled aim: death, respawn.</summary>
        public void CancelToggle() => _toggled = false;

        /// <summary>A click or its release: undo the small shove it gave the finger and hold still for a moment. A finger that was travelling is left alone.</summary>
        void Steady(double t)
        {
            if (!SteadyPress) return;
            if (t >= _freezeUntil)
            {
                if (SpeedBetween(t - 0.13, t - K.PressBefore) > K.TrackSpeed) return;
                Vector2 mm = default, deg = default; for (var i = 1; i <= Math.Min(_steps, _path.Length); i++) { ref var s = ref Back(i); if (s.T < t - K.PressBefore) break; mm += s.Mm; deg += s.Deg; }
                if (mm.magnitude > K.PressSlip) return;
                _slip = mm; Shift(-deg);
            }
            _freezeUntil = Math.Max(_freezeUntil, t + K.PressAfter);
        }
        ref Step Back(int i) => ref _path[(_steps - i) & 31];
        void Shift(Vector2 deg) { _sum += deg; for (var i = 0; i < _path.Length; i++) _path[i].Sum += deg; }
        /// <summary>Net finger speed over a stretch of the recent past, mm/s.</summary>
        float SpeedBetween(double from, double to)
        {
            Vector2 mm = default; for (var i = 1; i <= Math.Min(_steps, _path.Length); i++) { ref var s = ref Back(i); if (s.T < from) break; if (s.T <= to) mm += s.Mm; }
            return mm.magnitude / (float)(to - from);
        }

        // ---------------------------------------------------------------- touches
        /// <summary>One moment on the pad. t is on the same clock as Begin.</summary>
        public void Feed(in TouchFrame frame, double t)
        {
            var gap = t - _lastFeed; var dt = gap is > 0.0005 and < 0.05 ? (float)gap : 0.008f; _lastFeed = t;
            foreach (var f in Fingers) f.Seen = false; var shaking = Shaking != null && Shaking(t);
            for (var i = 0; i < frame.Count; i++)
            {
                var c = frame[i]; if (c.State == Contact.Lifting) continue;
                var f = Find(c.Id);
                if (f != null) f.Track(c, dt, K, HasPositions, shaking); else if ((f = Free()) != null) { f.Land(c, t); if (_coast != Vector2.zero && t - _coastStart < 0.2) Halted++; _coast = Vector2.zero; }
            }
            foreach (var f in Fingers) if (f.Live && !f.Seen) Lift(f, t);
            Sort(t); Trigger.Squeeze = Scheme == TrackpadScheme.Squeeze; var stage = Trigger.Step(Fingers, HasPositions && ForcePad, t, dt, shaking);

            var mm = Motion(); FingerSpeed = _leader?.Speed ?? 0f;
            if (mm != Vector2.zero && (FingerSpeed > 25f || SpeedBetween(t - 0.1, t) > 4f)) LastMoved = t; // net movement: sensor noise goes nowhere
            if (stage != Stage) _stageAt = t; if (Jitter != null && _leader is { Age: > 12 } l && l.Speed < 12f && t - _stageAt > 0.2 && !Trigger.Rising) Jitter(shaking, Mathf.Abs(l.Pressure - l.LastPressure), l.Step);
            StartOfPress(t);
            var deg = mm * Gain(FingerSpeed); deg.y *= K.Vertical;
            if (t < _freezeUntil) { _slip += mm; if (_slip.magnitude > K.PressSlip) _freezeUntil = t; else mm = deg = Vector2.zero; }
            _sum += deg; _path[_steps & 31] = new Step { T = t, Mm = mm, Raw = _leader?.Moved ?? Vector2.zero, Deg = deg, Sum = _sum }; _steps++; NewestTouch = t;
            if (Trigger.Healthy) Press(stage, t); Glide(t, dt); Aim(t); if (HasPositions) Pinch(dt);
        }
        Finger Find(int id) { foreach (var f in Fingers) if (f.Live && f.Id == id) return f; return null; }
        Finger Free() { foreach (var f in Fingers) if (!f.Live) return f; return null; }

        /// <summary>Degrees per millimetre at this finger speed. Small pads get a little more so one swipe is still half a turn.</summary>
        public float Gain(float speed)
        {
            var u = Mathf.Clamp01(Mathf.Log(Mathf.Max(speed, 0.1f) / K.SlowSpeed) / Mathf.Log(K.FastSpeed / K.SlowSpeed)); u = u * u * (3f - 2f * u);
            return Mathf.Lerp(K.SlowGain * Mathf.Pow(2f, 1f - Precision), K.FastGain * Mathf.Clamp(Mathf.Sqrt(156f / Width), 1f, 1.25f), u) * Speed;
        }

        void Sort(double t)
        {
            var alone = 0; var highest = -1f; foreach (var f in Fingers) if (f.Live) { alone++; if (!f.Palm) highest = Mathf.Max(highest, f.Raw.y); }
            Finger other = null; Finger fresh = null; var landed = 0; var zone = Height * K.ThumbZone;
            foreach (var f in Fingers)
            {
                if (!f.Live) continue;
                if (!HasPositions) f.Thumb = f.Palm = false;
                else
                {
                    var still = f.Travel < 8f;
                    f.Palm = f.Palm ? f.Major > K.PalmRelease || f.Size > K.PalmSize : f.Major > (still ? K.PalmMajor : K.PalmMajorMoving) || still && (f.Size > K.PalmSize || f.Major > K.PalmLong && f.Minor > 0 && f.Major / f.Minor > K.PalmRatio);
                    if (f.Travel >= K.PromoteTravel && (alone == 1 || !f.Thumb)) f.Thumb = false;
                    else
                    {
                        var lowPair = alone > 1 && highest < zone + 13f && f.Raw.y > highest - 10f; // both fingers play low on the pad
                        var resting = f.Age > 60 && alone > 1 && (f.Major > 11f || f.Raw.y < 30f && f.Raw.y < highest - 12f);
                        f.Thumb = f.BornPos.y < zone && !lowPair || f.Raw.y < highest - K.ThumbBelow || resting;
                    }
                }
                if (!f.Looks) continue;
                if (f.Age == 0) { fresh = f; landed++; } else other = f;
            }
            if (landed > 1) { foreach (var f in Fingers) if (f.Looks && f.Age == 0) f.LandedBesideFinger = true; return; }
            if (fresh == null || other == null) return;
            fresh.LandedBesideFinger = true;
            // Re-gripping: the old finger is on its way off (racing away from where the new one lands, or already peeling off) and only overlaps by accident.
            var away = other.Speed > K.RegripSpeed && Vector2.Dot(fresh.Raw - other.Raw, other.Velocity / Mathf.Max(1f, other.Speed)) < -K.RegripBehind;
            fresh.SuspectRegrip = HasPositions && (away || other.Shrinking || other.Size > 0 && other.Size < other.SizePeak * 0.6f);
        }

        /// <summary>Look motion this step: the finger that moves leads, so a resting finger neither adds nor averages. Opposite motion is a pinch and cancels.</summary>
        Vector2 Motion()
        {
            Finger a = null, b = null;
            foreach (var f in Fingers) { if (!f.Looks) continue; if (a == null || f.Delta.sqrMagnitude > a.Delta.sqrMagnitude) { b = a; a = f; } else if (b == null || f.Delta.sqrMagnitude > b.Delta.sqrMagnitude) b = f; }
            if (a == null) { _leader = null; return Vector2.zero; }
            if (_leader is not { Looks: true } || a.Delta != Vector2.zero) _leader = a;
            return b != null && Vector2.Dot(a.Delta, b.Delta) < 0f ? (a.Delta + b.Delta) * 0.5f : a.Delta;
        }

        /// <summary>Force climbs for some 50 ms before a press counts: hold still from its first rise, so nothing leaks at all.</summary>
        void StartOfPress(double t)
        {
            if (!SteadyPress || !Trigger.Healthy || !Trigger.Rising || Trigger.RiseAt == _roseAt) return;
            _roseAt = Trigger.RiseAt; if (Stage > 0 || t < _freezeUntil || SpeedBetween(t - 0.1, t - 0.02) > K.TrackSpeed) return; _freezeUntil = t + K.PressWait; _slip = Vector2.zero;
        }

        void Lift(Finger f, double t)
        {
            var looked = f.Looks; f.Live = false; if (!looked) return;
            var life = t - f.Born; var tap = life < K.TapTime && f.Travel < K.TapTravel && Stage == 0; var left = LookFingers;
            if (tap && f.LandedBesideFinger) Tap(t, true); else if (tap && HasPositions && left == 0) Tap(t);
            if (AimHeld && f.RecentSpeed > K.RegripSpeed * 1.5f && t - _lastFire > 0.6) _graceUntil = t + K.AimGrace;
            if (_leader == f) _leader = null;
            if (left > 0) return;
            var gliding = GlideRate > 0f; GlideRate = 0; _glideSide = 0;
            if (!Coast || !HasPositions || gliding || AimHeld || Ads > 0.2f || FireHeld || life < 0.04) return;
            var (mm, top) = Throw(t); var speed = Mathf.Abs(mm.x); if (speed < 20f) return; var from = K.FlickFrom[Mathf.Clamp(Flick, 0, 2)]; var share = mm.magnitude / Mathf.Max(top, 1f);
            var thrown = speed >= from && share >= K.FlickKeeps && speed >= Mathf.Abs(mm.y) * K.FlickLevel; Left?.Invoke(speed, share, thrown); if (!thrown) return;
            var v = Turn(t); _coast = new Vector2(Mathf.Clamp(v.x, -K.CoastMax, K.CoastMax), v.y * K.CoastPitch); _coastTime = K.CoastTime * Mathf.Lerp(K.FlickLeast, 1f, Mathf.InverseLerp(from, from * K.FlickFull, speed)); _coastStart = t;
        }
        /// <summary>How the finger left the pad: its velocity in mm/s just before now, without the last sample or two, which the lift smears, and its top speed over the last moments. In raw millimetres, not degrees: a throw is the same movement whatever the view speed is set to.</summary>
        (Vector2 mm, float top) Throw(double t)
        {
            if (_steps < 6 || t - Back(1).T > 0.03) return default; Vector2 mm = default; var top = 0f;
            for (var i = 2; i + 3 <= Math.Min(_steps, _path.Length); i++)
            {
                var span = Back(i).T - Back(i + 3).T; if (t - Back(i).T > 0.2 || span is < 0.001 or > 0.06) break;
                var v = (Back(i).Raw + Back(i + 1).Raw + Back(i + 2).Raw) / (float)span; if (i <= 3 && v.sqrMagnitude > mm.sqrMagnitude) mm = v; top = Mathf.Max(top, v.magnitude);
            }
            return (mm, top);
        }
        /// <summary>Degrees per second just before now, leaving out the last sample, which the lift smears.</summary>
        Vector2 Turn(double t)
        {
            if (_steps < 5 || t - Back(1).T > 0.03) return Vector2.zero;
            var a = Back(5); var b = Back(2); return b.T - a.T is > 0.001 and < 0.06 ? (b.Sum - a.Sum) / (float)(b.T - a.T) : Vector2.zero;
        }

        void Aim(double t)
        {
            var want = false;
            switch (Scheme)
            {
                case TrackpadScheme.TwoFinger:
                    var n = 0; var wait = false; Finger old = null; foreach (var f in Fingers) if (f.Looks) { n++; if (!f.SuspectRegrip) old = f; }
                    if (n >= 2 && !AimHeld) foreach (var f in Fingers) if (f.Looks && f.SuspectRegrip) { if (t - f.Born > K.RegripOverlap || old is { Shrinking: false, Speed: < 40f }) f.SuspectRegrip = false; else wait = true; }
                    want = n >= 2 && !wait || AimHeld && t < _graceUntil; break;
                case TrackpadScheme.Squeeze: want = Stage >= 1; break;
                case TrackpadScheme.Toggle: want = _toggled; break;
            }
            AimHeld = want; if (want) _coast = Vector2.zero;
        }

        void Pinch(float dt)
        {
            Finger a = null, b = null; foreach (var f in Fingers) if (f.Looks && f.Age > 2) { if (a == null) a = f; else b ??= f; }
            if (b == null) { _pinched = false; _pinchBase = 0f; return; }
            var d = Vector2.Distance(a.Raw, b.Raw); if (_pinchBase <= 0f) _pinchBase = d;
            if (Scoped && !_pinched && Mathf.Abs(d - _pinchBase) > K.PinchTravel) { _pinched = true; ZoomToggled = true; }
            _pinchBase = Mathf.Lerp(_pinchBase, d, dt / 0.8f);
        }
        /// <summary>The system's own pinch gesture, for the pointer backend.</summary>
        public void Magnify(float amount, bool ended)
        {
            _magnified += amount; if (Scoped && !_pinched && Mathf.Abs(_magnified) > 0.2f) { _pinched = true; ZoomToggled = true; }
            if (ended) { _magnified = 0; _pinched = false; }
        }

        void Glide(double t, float dt)
        {
            var f = _leader; var side = 0; var gap = 99f;
            if (EdgeGlide && HasPositions && f != null) { if (f.Raw.x < K.EdgeZone) { side = -1; gap = f.Raw.x; } else if (f.Raw.x > Width - K.EdgeZone) { side = 1; gap = Width - f.Raw.x; } }
            if (side == 0) { if (f != null) { f.GlideArmed = f.GlideSpent = false; f.Deepest = 0; } GlideRate = 0; _glideSide = 0; return; }
            var depth = K.EdgeZone - gap;
            if (!f.GlideArmed)
            {
                var cameFromInside = f.BornPos.x > K.EdgeZone && f.BornPos.x < Width - K.EdgeZone || (f.Raw.x - f.BornPos.x) * side > 3f; if (!cameFromInside) return;
                f.GlideArmed = true; f.ZoneSince = t; f.Deepest = depth; f.EntrySpeed = 0;
            }
            f.EntrySpeed = Mathf.Max(f.EntrySpeed, side > 0 ? f.OutRight : f.OutLeft);
            if (depth > f.Deepest) { f.Deepest = depth; f.GlideSpent = false; }
            // Coming back is the way to stop; pushing out again starts it again.
            if (f.Deepest - depth > K.GlideBack || f.Velocity.x * side < -25f) { f.GlideSpent = true; f.Deepest = Mathf.Min(f.Deepest, depth + K.GlideBack * 0.5f); }
            var d01 = Mathf.Clamp01(depth / (K.EdgeZone - K.EdgeDeep)); var aiming = AimHeld || Ads > 0.3f;
            var on = !f.GlideSpent && (f.EntrySpeed > K.GlideEntrySpeed || t - f.ZoneSince > K.GlideDwell && d01 > 0.35f) && !(aiming && d01 < 0.35f);
            if (!on) { GlideRate = 0; _glideSide = 0; return; }
            var rate = Mathf.Lerp(K.GlideMin, K.GlideMax, 0.45f * d01 + 0.55f * Mathf.Clamp01((f.EntrySpeed - 40f) / 360f)) * Speed * (aiming ? K.GlideAds : 1f);
            _glideSide = side; GlideRate = Mathf.Lerp(GlideRate, rate, 1f - Mathf.Exp(-dt / 0.05f));
        }

        // ---------------------------------------------------------------- output
        /// <summary>Degrees to turn this frame at hip zoom: x right, y up.</summary>
        public Vector2 End(float dt)
        {
            Aim(_now); if (_pulseUntil > 0 && _now > _pulseUntil && Stage == 0 && !FirePressed) { FireHeld = false; _pulseUntil = -9; }
            var at = Read(); var look = at - _emitted; _emitted = at;
            if (_glideSide != 0 && GlideRate > 0f)
            {
                var own = dt > 0 ? look.x * _glideSide / dt : 0f; look.x += _glideSide * Mathf.Max(0f, GlideRate - Mathf.Max(0f, own)) * dt; // the swipe hands over to the glide without a bump
                LastMoved = _now;
            }
            CoastRate = 0;
            if (_coast != Vector2.zero)
            {
                var u1 = Mathf.Clamp01((float)(_now - _coastStart) / _coastTime); var u0 = Mathf.Clamp01((float)(_now - dt - _coastStart) / _coastTime);
                look += _coast * (_coastTime * (Mathf.Pow(1f - u0, 3f) - Mathf.Pow(1f - u1, 3f)) / 3f); CoastRate = _coast.x * (1f - u1) * (1f - u1); if (u1 >= 1f) _coast = Vector2.zero;
            }
            return look;
        }

        /// <summary>The look path at this instant.</summary>
        Vector2 Read()
        {
            if (!HasPositions || _steps < 2 || _now < _freezeUntil) return _sum;
            var at = _now - K.ReadBehind; ref var a = ref Back(2); ref var b = ref Back(1); var span = b.T - a.T;
            if (span is < 0.001 or > 0.03) return b.Sum;
            Vector2 p;
            if (at <= b.T) p = Vector2.LerpUnclamped(a.Sum, b.Sum, Mathf.Clamp01((float)((at - a.T) / span)));
            else if (_leader == null || FingerSpeed < 20f || at - b.T > 0.02) return b.Sum;
            else p = b.Sum + (b.Sum - a.Sum) * (float)(Math.Min(at - b.T, K.MaxPredict) / span);
            // Never step back while the finger goes forward: wait for the path to catch up with what was already shown.
            var go = b.Sum - a.Sum; var move = p - _emitted;
            if (move.x * go.x < 0f && Mathf.Abs(move.x) < Mathf.Abs(go.x)) p.x = _emitted.x; if (move.y * go.y < 0f && Mathf.Abs(move.y) < Mathf.Abs(go.y)) p.y = _emitted.y;
            return p;
        }
        /// <summary>Drops look that nobody asked for (no ConsumeLook this frame).</summary>
        public void Discard() => _emitted = _sum;

        bool _two; Vector2 _pace, _swing; double _swingStart;
        /// <summary>Degrees two fingers turn a thing in a menu: filter and curve of the look, without edge glide and flick, and a swing in the measure of the speed at which they left.</summary>
        public Vector2 Turn(float dt, out bool down)
        {
            var at = Read(); var by = (at - _emitted) * K.TurnShare; _emitted = at; down = LookFingers == 2; if (!down && !_two) by = Vector2.zero;
            if (down) { _swing = Vector2.zero; _pace = Vector2.Lerp(_pace, by / Mathf.Max(dt, 0.001f), 1f - Mathf.Exp(-dt / 0.03f)); } else if (_two) { _swing = Vector2.ClampMagnitude(new Vector2(_pace.x, _pace.y * K.CoastPitch), K.SwingMax); _swingStart = _now; _pace = Vector2.zero; }
            _two = down; if (_swing == Vector2.zero) return by; float U(double t) => 1f - Mathf.Clamp01((float)(t - _swingStart) / K.SwingTime); float u0 = U(_now - dt), u1 = U(_now);
            by += _swing * (K.SwingTime * (u0 * u0 * u0 - u1 * u1 * u1) / 3f); if (u1 <= 0f) _swing = Vector2.zero; return by;
        }
    }
}
