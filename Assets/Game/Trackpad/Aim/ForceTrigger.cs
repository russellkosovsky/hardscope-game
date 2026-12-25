using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Our own trigger, read from raw contact force. Each finger is measured against its own resting force, so a heavy hand or a parked thumb is silence, not a press.
    /// It breaks at a press point and lets go at a lower release point; a quick partial lift also lets go, so rapid fire needs no full release. A fast stab is recognised on its way up.
    ///
    /// The unit is whatever the pad reports (grams, very likely). It does not have to be known: every time the system's own click goes off we note the force above rest, and the
    /// firmness presets are shares of that. If force is missing or makes no sense the system's click stages take over.
    /// </summary>
    public sealed class ForceTrigger
    {
        public static readonly float[] Shares = { 0.30f, 0.45f, 0.65f, 1.0f };
        /// <summary>How far our own motor may throw the force reading. An estimate until measured under a real finger.</summary>
        public const float ShakeForce = 15f;
        /// <summary>How far a hand leans in and out while it swipes, and the rise (force a second, over some 50 ms) that only a press has: leaning stays below 50, a slow press begins at 100. The calibration measures the leaning, so its own points need no margin.</summary>
        public const float Leaning = 30f, Pressing = 90f;
        public const float ReleaseShare = 0.55f, LeastPoint = 14f, DefaultClick = 75f, DefaultRest = 32f;

        // ---- settings
        public bool Squeeze; public int Firmness = 2, AimFirmness = 1;
        /// <summary>Custom points, force above rest. Used when Firmness is 4 and they are above 0.</summary>
        public float CustomFire, CustomRelease, CustomAim, CustomAimRelease;
        /// <summary>Force above rest at which this pad clicks by itself; learned.</summary>
        public float ClickForce = DefaultClick;
        /// <summary>What a finger that just lies there usually weighs; learned.</summary>
        public float UsualRest = DefaultRest;

        // ---- the gun in hand
        /// <summary>How hard this gun's trigger is, and how far it must be let out again (share of the press point; 0 = the usual). 1 and 0 when guns have no trigger of their own.</summary>
        public float GunWeight = 1f, GunReset;
        /// <summary>The lightest of the five presses in the calibration: no gun may ask for more than this hand gives. 0 = never calibrated.</summary>
        public float HandGives;
        float _weight = 1f, _reset = ReleaseShare, _heldFire, _heldRelease, _heldAim, _heldAimRelease, _heldWeight = 1f, _heldReset = ReleaseShare;

        // ---- points in use
        bool Custom => Firmness >= 4 && CustomFire > 0;
        /// <summary>The player's own point, before any gun.</summary>
        public float BasePoint => Custom ? CustomFire : Point(Firmness);
        public float FirePoint => Stage > 0 ? _heldFire : GunFire;
        public float FireRelease => Stage > 0 ? _heldRelease : GunRelease;
        public float AimPoint => Stage > 0 ? _heldAim : GunAim;
        public float AimRelease => Stage > 0 ? _heldAimRelease : GunAimRelease;

        // ---- what the gun in hand asks for, press or no press
        float GunFire => Mathf.Clamp(BasePoint * _weight, Custom ? LeastPoint : Floor, Mathf.Max(BasePoint, HandGives > 0 ? HandGives * 0.9f : ClickForce * 1.25f));
        /// <summary>In Squeeze it sits halfway back to the aim point, so easing off stops the fire and keeps the sights up.</summary>
        float GunRelease { get { var fire = GunFire; var own = Custom ? CustomRelease / CustomFire : ReleaseShare; var r = Mathf.Max(4f, fire * Mathf.Clamp(own * _reset / ReleaseShare, 0.3f, 0.85f)); return Squeeze ? Mathf.Max(r, (GunAim + fire) * 0.5f) : r; } }
        /// <summary>Always well below the fire point, however light the gun.</summary>
        float GunAim => Mathf.Min(AimFirmness >= 4 && CustomAim > 0 ? CustomAim : Point(AimFirmness), GunFire * 0.6f);
        float GunAimRelease => GunAim * (AimFirmness >= 4 && CustomAim > 0 ? Mathf.Clamp(CustomAimRelease / CustomAim, 0.3f, 0.85f) : ReleaseShare);
        /// <summary>A heavy finger wavers more, so its smallest press is bigger.</summary>
        float Floor => Mathf.Max(LeastPoint, _restNow * 0.33f); float _restNow = DefaultRest;
        float Point(int firmness) => Mathf.Max(Floor, ClickForce * Shares[Mathf.Clamp(firmness, 0, 3)]);

        // ---- results
        /// <summary>0 nothing, 1 pressed (Squeeze: aiming), 2 Squeeze: firing.</summary>
        public int Stage { get; private set; }
        /// <summary>Force can be used. Otherwise the system's click decides.</summary>
        public bool Healthy { get; private set; }
        /// <summary>Force above rest of the finger that presses hardest.</summary>
        public float Over { get; private set; }
        /// <summary>When the current rise in force began; the steady press starts here.</summary>
        public double RiseAt { get; private set; } = -9;
        public bool Rising { get; private set; }
        public int NearMisses { get; private set; }
        /// <summary>Presses that only the system's click brought in while force looked fine; and how many of those came while the click was silenced.</summary>
        public int Rescued { get; private set; }
        public int RescuedSilently { get; private set; }
        /// <summary>The Mac's click is off: its force cannot teach us anything now.</summary>
        public bool Silenced;
        public int Learned { get; private set; }

        /// <summary>One finished press, for the log and the calibration.</summary>
        public struct Press { public float Rest, Peak; public double Rise, Broke, Click, Ended; }
        public Press Last; public event Action<Press> Finished;
        /// <summary>Force above rest at the system click whenever one is seen, and which stage.</summary>
        public event Action<int, float> SystemClicked;

        Finger _by; double _clickAt = -9, _brokeAt = -9; float _peak, _trough; int _nonsense, _system; float _mute; bool _shaking, _mustEase; bool _eased, _seen, _episode, _spent, _armed = true; float _episodePeak, _held; double _resetAt;

        /// <summary>Forget the hand. A press that is still down has to let go before the next one counts.</summary>
        public void Reset(double t) { if (Stage > 0 || Over > FireRelease || _system > 0) { _armed = false; _held = 0; _resetAt = t; } Stage = 0; Over = 0; Rising = false; _by = null; _system = 0; _eased = _episode = false; _peak = 0; }

        /// <summary>Looks at every contact. Call after the fingers have been sorted into fingers, thumbs and palms.</summary>
        public int Step(Finger[] fingers, bool canMeasure, double t, float dt, bool shaking = false)
        {
            var before = _weight; _weight = Mathf.MoveTowards(_weight, GunWeight, dt * 4f); _reset = GunReset > 0 ? GunReset : ReleaseShare; _shaking = shaking;
            Finger top = null; var force = 0f; var touched = false;
            foreach (var f in fingers)
            {
                if (!f.Live) continue; touched = true; force = Mathf.Max(force, f.Pressure); Weigh(f, dt); if (f.Palm) continue; if (top == null || f.Over > top.Over) top = f;
            }
            if (force > 1f) { _seen = true; _mute = 0; } else if (touched) _mute += dt; Healthy = canMeasure && _seen && _nonsense < 3 && _mute < 0.6f; // a sensor that reads nothing under a finger is no sensor
            if (!Healthy) { Over = 0; Rising = false; return Stage; }
            if (_by != null && Stage > 0) { if (!_by.Live) { End(t); Over = top?.Over ?? 0; return Stage; } if (top != null && top != _by && top.Over >= FirePoint && _by.Over < FireRelease) _by = top; top = _by; } // the finger that pressed keeps the trigger
            if (top == null) { Over = 0; Rising = false; _armed = true; Close(t); return Stage; }
            if (!_armed) { _held = Mathf.Max(_held, top.Pressure); if (top.Pressure < _held * 0.72f && top.Over < FireRelease) _armed = true; else if (t - _resetAt > 0.5 && _system == 0 && Mathf.Abs(top.ForceRate) < 70f) { _armed = true; top.Rest = top.Pressure; top.Over = 0; } else { Over = top.Over; return Stage; } }
            if (Stage == 0) _restNow = Mathf.Lerp(_restNow, top.Rest, dt * 5f); Over = top.Over; var rate = top.ForceRate; var low = Squeeze ? AimPoint : FirePoint;

            var rising = rate > 200f && top.Over > Mathf.Max(5f, low * 0.18f); if (rising && !Rising && Stage == 0) RiseAt = t; if (Stage == 0) Rising = rising || Rising && top.Over > low * 0.3f && t - RiseAt < 0.35; else Rising = false;
            if (top.Over < low * 0.3f) _spent = false;
            if (Stage == 0 && !_spent) { if (top.Over > low * 0.55f) { _episode = true; _episodePeak = Mathf.Max(_episodePeak, top.Over); } else if (_episode && top.Over < low * 0.3f) Close(t); }

            if (Stage > 0 && !_shaking && _weight == GunWeight && (_weight != _heldWeight || _reset != _heldReset)) HandOver(top.Over);
            var want = Stage; var firm = 1f + 0.2f * Mathf.InverseLerp(120f, 500f, top.Speed); // a fast swipe leans on the pad a little
            if (Squeeze) { if (Stage < 2 && Reaches(top, FirePoint)) want = 2; else if (Stage == 2 && Leaves(top, FireRelease)) want = top.Over < AimRelease ? 0 : 1; else if (Stage == 0 && Reaches(top, AimPoint * firm)) want = 1; else if (Stage == 1 && Leaves(top, AimRelease)) want = 0; }
            else if (Stage == 0)
            {
                // A lighter gun moves the point down onto a finger that already leans on the pad: that finger has to ease off first.
                if (_weight < before && top.Over >= FirePoint && rate < 200f) _mustEase = true; else if (top.Over < FireRelease) _mustEase = false;
                // After a quick half lift the trigger is still warm: pressing back down fires again without returning to rest.
                if (_eased) { _trough = Mathf.Min(_trough, top.Over); if (top.Over < FireRelease * 0.6f) _eased = false; }
                if (_mustEase) { } else if (Reaches(top, FirePoint * firm) && !_eased || _eased && top.Over > _trough + FirePoint * 0.35f && rate > 0) want = 1;
            }
            else
            {
                if (!_shaking) _peak = Mathf.Max(_peak, Mathf.Min(top.Over, top.LastPressure - top.Rest)); var half = top.Over < _peak * Mathf.Min(0.85f, _heldReset + 0.13f) - (_shaking ? ShakeForce : 0f) && rate < -400f && top.Falling >= 2 && top.Over < _peak - LeastPoint; // a short trigger lets go sooner here too
                if (Leaves(top, FireRelease)) want = 0; else if (half) { want = 0; _eased = true; _trough = top.Over; }
            }
            if (Squeeze) _peak = Mathf.Max(_peak, top.Over);
            if (want == Stage) return Stage;
            if (want > Stage && Stage == 0) { Hold(); _by = top; _peak = top.Over; _brokeAt = t; _episode = false; _episodePeak = 0; Last = new Press { Rest = top.Rest, Rise = RiseAt > t - 0.6 ? RiseAt : t, Broke = t }; if (!Squeeze) _eased = false; }
            if (want == 0) End(t); else Stage = want;
            return Stage;
        }
        /// <summary>At the point, or certain to be there by the next touch frame. Where the point is light, weight that only creeps up may be a hand leaning in: it has to go further.</summary>
        bool Reaches(Finger f, float point) => f.Over >= (f.ForceTrend > Pressing || Custom ? point : Mathf.Max(point, Mathf.Min(point * 2f, Leaning))) && (!_shaking || f.Rising >= 2) || !_shaking && f.Over >= point * 0.5f && f.ForceRate > 700f && f.Rising >= 1 && f.Over + f.ForceRate * 0.009f >= point;
        /// <summary>Below the point and meant: while our own motor shakes the pad one low sample is not enough. Letting go always gives two.</summary>
        bool Leaves(Finger f, float point) => f.Over < point && (!_shaking || f.Falling >= 2 || f.Over < point * 0.4f);
        /// <summary>A press keeps the points it began with: changing guns under a held finger neither fires nor drops it.</summary>
        void Hold() => (_heldFire, _heldRelease, _heldAim, _heldAimRelease, _heldWeight, _heldReset) = (GunFire, GunRelease, GunAim, GunAimRelease, _weight, _reset);
        /// <summary>Another gun came up during the press: its points take over as soon as the finger cannot notice. While firing that is when it presses hard enough for the new gun too.
        /// While aiming, a higher press point and a lower release point can come at once; a lower press point waits until the finger is clear of it, a higher release point until the finger would raise the sights with this gun as well.</summary>
        void HandOver(float over)
        {
            if (Stage > (Squeeze ? 1 : 0)) { if (over < GunFire) return; Hold(); Last.Peak = Mathf.Max(Last.Peak, _peak); _peak = over; return; }
            var fire = GunFire >= _heldFire || over < GunRelease; if (fire) (_heldFire, _heldRelease) = (GunFire, GunRelease);
            var aim = GunAimRelease <= _heldAimRelease || over >= GunAim; if (aim) (_heldAim, _heldAimRelease) = (GunAim, GunAimRelease);
            if (fire && aim) (_heldWeight, _heldReset) = (_weight, _reset);
        }
        void End(double t) { if (Stage == 0) return; Stage = 0; _spent = true; Last.Peak = Mathf.Max(Last.Peak, _peak); Last.Ended = t; Last.Click = _clickAt >= Last.Rise ? _clickAt : 0; _peak = 0; _by = null; Finished?.Invoke(Last); }
        void Close(double t) { if (_episode && _episodePeak > 0) NearMisses++; _episode = false; _episodePeak = 0; _eased = false; }

        /// <summary>Keeps a finger's resting force. It settles in the first moments of contact, follows slow drift and a hand that leans in, sinks quickly when the finger lightens, and stands still during a press.</summary>
        void Weigh(Finger f, float dt)
        {
            var rate = (f.Pressure - f.LastPressure) / dt; f.Rising = f.Pressure > f.LastPressure + 0.5f ? f.Rising + 1 : 0; f.Falling = f.Pressure < f.LastPressure - 0.5f ? f.Falling + 1 : 0; f.ForceRate = Mathf.Lerp(f.ForceRate, rate, 0.55f); f.ForceTrend = Mathf.Lerp(f.ForceTrend, rate, 0.15f); f.Over = f.Pressure - f.Rest; var pressing = f == _by && Stage > 0; var point = Squeeze ? AimPoint : FirePoint;
            if (f.Age <= 10 && !pressing) f.Rest = f.Pressure > UsualRest + Mathf.Max(point * 1.6f, 85f) ? Mathf.Min(f.Rest, UsualRest * 1.3f) : f.Pressure; // still landing: whatever it weighs is its rest, unless it lands stabbing
            else if (f.Pressure < f.Rest) { if (!_shaking) f.Rest = Mathf.Lerp(f.Rest, f.Pressure, 1f - Mathf.Exp(-dt / 0.03f)); }
            else if (!pressing && !_shaking && Mathf.Abs(f.ForceRate) < 70f) { f.Rest = Mathf.Lerp(f.Rest, f.Pressure, 1f - Mathf.Exp(-dt / (f.Over < point * 0.5f ? 0.35f : 0.8f))); if (f.Age > 30 && f.Looks && f.Over < point * 0.3f) UsualRest = Mathf.Lerp(UsualRest, f.Rest, dt / 12f); }
            f.Over = Mathf.Max(0f, f.Pressure - f.Rest);
        }

        /// <summary>The system's own click stage changed. Teaches us this pad's scale, and takes over when force cannot be trusted. Returns true when a press must be counted because of it.</summary>
        public bool System(int stage, double t, Finger[] fingers)
        {
            var before = _system; _system = stage; if (stage <= before || stage == 0) return false;
            _clickAt = t; var over = 0f; foreach (var f in fingers) if (f.Live && !f.Palm) over = Mathf.Max(over, f.Over); SystemClicked?.Invoke(stage, over);
            if (stage > 1 || !_seen) return !Healthy;
            if (over < 6f) { _nonsense++; Healthy &= _nonsense < 3; return !Healthy; }
            _nonsense = 0; if (!Silenced) { ClickForce = Mathf.Clamp(Learned == 0 ? over : Mathf.Lerp(ClickForce, over, 0.15f), 50f, 400f); Learned++; }
            if (!Healthy) return true; if (Squeeze || Stage > 0 || _eased || t - _brokeAt < 0.25 || FirePoint > over * 1.02f) return false;
            Rescued++; if (Silenced) RescuedSilently++; return true; // it clicked, we should have, and did not: count it
        }
        /// <summary>Stage by decree: the fallback, or a press we missed.</summary>
        public void Force(int stage, double t) { if (stage > 0 && Stage == 0) { Hold(); _brokeAt = t; Last = new Press { Rise = t, Broke = t }; foreach (var f in _all) if (f.Live && !f.Palm && (_by == null || !_by.Live || f.Over > _by.Over)) _by = f; _peak = _by?.Over ?? 0; } if (stage == 0) End(t); else Stage = stage; }
        Finger[] _all = Array.Empty<Finger>(); public void Watch(Finger[] fingers) => _all = fingers;
    }
}
