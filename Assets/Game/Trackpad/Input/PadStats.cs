using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What the hand did during one match, boiled down to one line of numbers for trackpad.log. Stays on this Mac; no positions, no times of day beyond the log's own stamp.</summary>
    public sealed class PadStats
    {
        /// <summary>A distribution in fixed memory: 96 logarithmic bins, about 7 % wide, from 0.02 up.</summary>
        public sealed class Spread
        {
            readonly int[] _bins = new int[96 * 2]; public int Count { get; private set; }
            public void Add(float v) { if (!(v >= 0)) return; _bins[v < 0.02f ? 0 : Mathf.Clamp(1 + (int)(Mathf.Log(v / 0.02f) * 14.5f), 1, _bins.Length - 1)]++; Count++; }
            public float At(float share) { if (Count == 0) return 0; var left = Mathf.CeilToInt(Count * share); for (var i = 0; i < _bins.Length; i++) if ((left -= _bins[i]) <= 0) return i == 0 ? 0 : 0.02f * Mathf.Exp((i - 0.5f) / 14.5f); return 0; }
            public void Clear() { Array.Clear(_bins, 0, _bins.Length); Count = 0; }
        }
        public readonly Spread FingerSpeed = new(), TurnSpeed = new(), SightsToShot = new(), PressMove = new(), PressSlip = new(), Rest = new(), Peak = new(), RiseToBreak = new(), BreakToClick = new(), ClickForce = new(), DeepForce = new(), CalmForce = new(), CalmStep = new(), ShakenForce = new(), ShakenStep = new(), Age = new(), LeftAt = new(), LeftShare = new(), FlickAt = new();
        public int Swipes, SightsUp, SightsBrief, Presses, SystemOnly; public float Seconds, Glide, Coast, Silent;
        double _raisedAt = -1; bool _swiping; int _nearAtStart, _rescuedAtStart, _silentAtStart, _haltedAtStart; float _pressMove; double _pressUntil = -1;

        public void Clear(AimEngine a) { Clear(a.Trigger); _haltedAtStart = a.Halted; }
        void Clear(ForceTrigger trigger) { foreach (var s in new[] { FingerSpeed, TurnSpeed, SightsToShot, PressMove, PressSlip, Rest, Peak, RiseToBreak, BreakToClick, ClickForce, DeepForce, CalmForce, CalmStep, ShakenForce, ShakenStep, Age, LeftAt, LeftShare, FlickAt }) s.Clear(); Swipes = SightsUp = SightsBrief = Presses = SystemOnly = 0; Seconds = Glide = Coast = 0; _raisedAt = -1; _swiping = false; _pressUntil = -1; _nearAtStart = trigger.NearMisses; _rescuedAtStart = trigger.Rescued; _silentAtStart = trigger.RescuedSilently; Silent = 0; }

        /// <summary>Once per frame of play. turned: degrees the view really moved because of the pad.</summary>
        public void Frame(AimEngine a, Vector2 turned, double now, float dt, float touchAge = 0)
        {
            if (dt <= 0) return; if (a.Touched && touchAge < 0.1f) Age.Add(touchAge * 1000); Seconds += dt; if (a.Trigger.Silenced) Silent += dt; if (a.GlideRate > 0) Glide += dt; if (a.CoastRate != 0) Coast += dt;
            if (a.FingerSpeed > 5) { FingerSpeed.Add(a.FingerSpeed); TurnSpeed.Add(turned.magnitude / dt); }
            if (a.FingerSpeed > 150) { if (!_swiping) { _swiping = true; Swipes++; } } else if (a.FingerSpeed < 60) _swiping = false;
            if (a.AimHeld && _raisedAt < 0) { _raisedAt = now; SightsUp++; } else if (!a.AimHeld && _raisedAt >= 0) { if (now - _raisedAt < 0.15) SightsBrief++; _raisedAt = -1; }
            if (_pressUntil > 0) { _pressMove += turned.magnitude; if (now > _pressUntil) { PressMove.Add(_pressMove); PressSlip.Add(a.Slip); _pressUntil = -1; } }
            if (a.FirePressed) { Presses++; if (a.FingerSpeed < a.K.TrackSpeed) { _pressUntil = now + 0.06; _pressMove = turned.magnitude; } if (_raisedAt >= 0) SightsToShot.Add((float)(now - _raisedAt)); }
        }
        public void OnPress(ForceTrigger.Press p) { if (p.Peak <= 0) { SystemOnly++; return; } Rest.Add(p.Rest); Peak.Add(p.Peak); RiseToBreak.Add((float)(p.Broke - p.Rise) * 1000); if (p.Click > 0) BreakToClick.Add(Mathf.Max(0, (float)(p.Click - p.Broke) * 1000)); }
        public void OnJitter(bool shaking, float force, float step) { (shaking ? ShakenForce : CalmForce).Add(force); (shaking ? ShakenStep : CalmStep).Add(step); }
        /// <summary>A finger left the pad while it moved: how fast, how much of its top speed was left, and did it turn the player round.</summary>
        public void OnLeft(float speed, float share, bool thrown) { LeftAt.Add(speed); LeftShare.Add(share); if (thrown) FlickAt.Add(speed); }
        public void OnSystemClick(int stage, float over) => (stage == 1 ? ClickForce : DeepForce).Add(over);

        /// <summary>Null when there was too little to say.</summary>
        public string Line(AimEngine a, SettingsData s)
        {
            if (Seconds < 15 || FingerSpeed.Count < 60) return null; var t = a.Trigger; var b = new StringBuilder("match "); var c = CultureInfo.InvariantCulture; string N(float v) => v.ToString(v < 10 ? "0.##" : "0", c); string Three(Spread d) => $"{N(d.At(0.5f))}/{N(d.At(0.9f))}/{N(d.At(0.99f))}";
            b.Append($"{Seconds:0} s | scheme {a.Scheme}, speed {N(s.trackpadSpeed)}, precision {N(s.trackpadPrecision)}, help {s.trackpadAssist} | finger mm/s 50/90/99% {Three(FingerSpeed)} | turn deg/s {Three(TurnSpeed)} | touch age when used ms {Three(Age)} | swipes/min {N(Swipes * 60 / Seconds)} | glide {Glide / Seconds * 100:0.0}% coast {Coast / Seconds * 100:0.0}% | left the pad moving {LeftAt.Count}, mm/s {Three(LeftAt)}, share of top speed {Three(LeftShare)} | flicks {(a.Coast ? new[] { "easy", "normal", "hard" }[Mathf.Clamp(a.Flick, 0, 2)] : "off")} {FlickAt.Count}, mm/s {Three(FlickAt)}, stopped at once {a.Halted - _haltedAtStart}");
            b.Append($" | sights up {SightsUp}, under 0.15 s {SightsBrief}, to shot s {N(SightsToShot.At(0.25f))}/{N(SightsToShot.At(0.5f))}/{N(SightsToShot.At(0.75f))} | presses {Presses}, steady {(a.SteadyPress ? "on" : "off")}, view moved deg {N(PressMove.At(0.5f))}/{N(PressMove.At(0.9f))}, finger slipped mm {N(PressSlip.At(0.5f))}/{N(PressSlip.At(0.9f))}");
            b.Append(t.Healthy ? $" | force: firmness {t.Firmness}, fires at {N(t.FirePoint)}, lets go at {N(t.FireRelease)}, rest {N(Rest.At(0.1f))}/{N(Rest.At(0.5f))}/{N(Rest.At(0.9f))}, peak {N(Peak.At(0.1f))}/{N(Peak.At(0.5f))}/{N(Peak.At(0.9f))}, rise to shot ms {N(RiseToBreak.At(0.5f))}/{N(RiseToBreak.At(0.9f))}, system click later by ms {N(BreakToClick.At(0.5f))} ({BreakToClick.Count} of {Peak.Count} presses), system click at force {N(ClickForce.At(0.1f))}/{N(ClickForce.At(0.5f))}/{N(ClickForce.At(0.9f))}, deep click at {N(DeepForce.At(0.5f))} ({DeepForce.Count}), almost {t.NearMisses - _nearAtStart}, by system only {SystemOnly}, rescued by the system click {t.Rescued - _rescuedAtStart} (silenced {t.RescuedSilently - _silentAtStart}), click silenced {Silent / Seconds * 100:0}%, gun triggers {(s.trackpadWeaponTriggers ? "on" : "off")}" : " | force not usable: system clicks");
            if (CalmForce.Count > 50) b.Append($" | resting finger, jump per touch 50/90/99%: calm force {Three(CalmForce)} mm {Three(CalmStep)}, motor running force {Three(ShakenForce)} mm {Three(ShakenStep)} ({ShakenForce.Count} of {ShakenForce.Count + CalmForce.Count} touches)");
            return b.ToString();
        }
    }
}
