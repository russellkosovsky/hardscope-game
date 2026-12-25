using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A scripted hand on an imaginary pad: about 123 touch frames a second with sensor noise, contacts that smear while landing and lifting, presses that shove the finger,
    /// thumbs and palms, plus the pointer, scroll and click events macOS would send for the same movements. Drives tests, the practice bot and scenarios.
    /// Its shape and timing follow statistics taken from a real MacBook Pro pad (hs_test --listen).
    /// </summary>
    public sealed class SyntheticHand : ITouchSource
    {
        public const double Interval = 0.00813;
        sealed class Tip { public int Id, Age, Lift; public Vector2 At, Was, Going, Smear, Shove; public bool Lifting; public float Major, Minor, Size, Rest; }
        readonly List<Tip> _tips = new(); readonly Queue<TouchFrame> _frames = new(); readonly Queue<PadEvent> _events = new(); readonly List<PadEvent> _later = new(); readonly System.Random _r; double _now, _sensor; int _nextId = 1;
        double _pressAt = -1, _releaseAt = -1; int _stage; Tip _presser; Vector2 _joltDir, _lastMean; float _jolt; int _lastCount;

        /// <summary>Millimetres. The real pad is nearer 0.01; tests use the harsher figure.</summary>
        public float Noise = 0.05f; public float LandSmear = 0.8f, LiftSmear = 0.9f, JoltMin = 0.5f, JoltMax = 1f;
        /// <summary>Seconds a press takes to reach its full force, and the travel time of a frame to the game.</summary>
        public float PressTime = 0.07f, Transport = 0.003f;
        /// <summary>Force: what a resting finger weighs, what a press adds, the total at which the system clicks, sensor noise, and slow drift over time (added to every finger).</summary>
        public float RestForce = 34f, PressForce = 120f, ClickAt = 108f, ForceNoise = 1f; public Func<double, float> ForceDrift;
        /// <summary>The game's own motor: when it runs, force and position jump about by this much in every frame.</summary>
        public Func<double, bool> Motor; public float MotorForce = 15f, MotorShift = 0.15f;
        /// <summary>Which backends exist, and whether touches arrive at all: switch Alive off to make the pad go blind mid-run.</summary>
        public bool HasMultitouch = true, HasNsTouch, Alive = true;
        /// <summary>Only the first source is blind, as after a sleep; the second one still sees the fingers.</summary>
        public bool FirstBlind;
        /// <summary>The system turns light taps into clicks.</summary>
        public bool TapToClick = true;
        /// <summary>Called for every sensor frame with its time, to move the fingers.</summary>
        public Action<double> Script;

        public SyntheticHand(int seed = 1) => _r = new System.Random(seed);
        public double Now => _now;
        public bool Present { get; set; } = true;
        public bool Force { get; set; } = true;
        public bool Focused { get; set; } = true;
        public bool MouseAttached { get; set; }
        public bool Blocking { get; private set; }
        public Vector2 SizeMm { get; set; } = new(156, 96);
        public bool Has(TouchBackend b) => b switch { TouchBackend.Multitouch => HasMultitouch, TouchBackend.NsTouch => HasNsTouch, _ => true };
        public void SetDeepClick(bool on) { }
        public void BlockGestures(bool on) => Blocking = on;

        public int Frames(TouchBackend b, TouchFrame[] into) { if (b != (HasMultitouch && !FirstBlind ? TouchBackend.Multitouch : TouchBackend.NsTouch) || !Has(b)) return 0; var n = 0; while (n < into.Length && _frames.Count > 0 && _frames.Peek().Arrived <= _now) into[n++] = _frames.Dequeue(); return n; }
        public int Events(PadEvent[] into) { var n = 0; while (n < into.Length && _events.Count > 0 && _events.Peek().Time <= _now) into[n++] = _events.Dequeue(); return n; }

        // ---------------------------------------------------------------- the hand
        public int Land(Vector2 at) => Add(at, 7.8f, 7.1f, 0.5f);
        public int LandThumb(Vector2 at) => Add(at, 12f, 8.5f, 0.9f);
        public int LandPalm(Vector2 at) => Add(at, 21f, 14f, 2.8f);
        int Add(Vector2 at, float major, float minor, float size) { var a = (float)_r.NextDouble() * Mathf.PI * 2; _tips.Add(new Tip { Id = _nextId, At = at, Major = major, Minor = minor, Size = size, Rest = RestForce * (0.85f + 0.3f * (float)_r.NextDouble()), Smear = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * LandSmear }); return _nextId++; }
        Tip Get(int id) => _tips.Find(t => t.Id == id);
        public bool Down(int id) => Get(id) is { Lifting: false };
        public Vector2 At(int id) => Get(id)?.At ?? Vector2.zero;
        public void Move(int id, Vector2 by) { if (Get(id) is { } t) t.At = Inside(t.At + by); }
        public void Place(int id, Vector2 at) { if (Get(id) is { } t) t.At = Inside(at); }
        Vector2 Inside(Vector2 p) => new(Mathf.Clamp(p.x, 2f, SizeMm.x - 2f), Mathf.Clamp(p.y, 2f, SizeMm.y - 2f)); // a fingertip's centre never reaches the rim
        public void Lift(int id)
        {
            if (Get(id) is not { Lifting: false } t) return; t.Lifting = true; if (_presser == t && _stage > 0) Release();
            if (!TapToClick || t.Age >= 22 || _stage > 0 || _pressAt >= 0) return; var button = Count > 0 ? 1 : 0;
            _later.Add(new PadEvent { Time = _now + 0.03, Type = PadEventType.Down, Button = button, Flags = PadEvent.TouchDevice }); _later.Add(new PadEvent { Time = _now + 0.05, Type = PadEventType.Up, Button = button, Flags = PadEvent.TouchDevice });
        }
        public void LiftAll() { foreach (var t in _tips.ToArray()) Lift(t.Id); }
        /// <summary>Fingers on the pad, not counting those on their way up.</summary>
        public int Count { get { var n = 0; foreach (var t in _tips) if (!t.Lifting) n++; return n; } }

        /// <summary>Begins to press; the finger is shoved on the way. force: added to its resting weight; 0 = the usual PressForce. It holds until Release.</summary>
        public void Press(int id, float force = 0) { _presser = Get(id); if (_presser == null) return; _pressAt = _now; _full = force > 0 ? force : PressForce; _from = _added; _releaseAt = -1; var a = (float)_r.NextDouble() * Mathf.PI * 2; _joltDir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); _jolt = Mathf.Lerp(JoltMin, JoltMax, (float)_r.NextDouble()); }
        /// <summary>Eases the press down to what is left (0 = lets go).</summary>
        public void Release(float left = 0, float seconds = 0.05f) { if (_presser == null) return; _releaseAt = _now; _pressAt = -1; _from = _added; _left = left; _releaseTime = seconds; }
        float _full, _from, _left, _added, _releaseTime = 0.05f;
        public bool Pressed => _stage > 0;
        /// <summary>A real mouse on the desk.</summary>
        public void MouseMove(Vector2 points) => _events.Enqueue(new PadEvent { Time = _now, Type = PadEventType.Pointer, Delta = points });
        /// <summary>A Magic Mouse scrolls with phases, just like two fingers on a pad.</summary>
        public void MouseScroll(Vector2 points) => _events.Enqueue(new PadEvent { Time = _now, Type = PadEventType.Scroll, Phase = PadEvent.Changed, Delta = points, Flags = PadEvent.Precise });
        public void MouseClick(bool down, int button = 0) => _events.Enqueue(new PadEvent { Time = _now, Type = down ? PadEventType.Down : PadEventType.Up, Button = button });

        float Gauss() => (float)(Math.Sqrt(-2 * Math.Log(1 - _r.NextDouble())) * Math.Cos(2 * Math.PI * _r.NextDouble()));

        /// <summary>Lets time pass and produces everything the pad would have sent.</summary>
        public void Advance(double dt)
        {
            var end = _now + dt;
            while (_sensor + Interval <= end) { _sensor += Interval; _now = _sensor; Script?.Invoke(_sensor); Sense(); }
            _now = end;
        }

        void Sense()
        {
            for (var i = 0; i < _later.Count; i++) if (_later[i].Time <= _now) { _events.Enqueue(_later[i]); _later.RemoveAt(i--); }
            var force = Work(); var motor = Motor != null && Motor(_now); var drift = (ForceDrift?.Invoke(_now) ?? 0f) + (motor ? MotorForce * (float)(_r.NextDouble() * 2 - 1) : 0f); var f = new TouchFrame { Time = _now * 0.984 - 78165, Arrived = _now + Transport + _r.NextDouble() * 0.0015, Backend = 1 }; var mean = Vector2.zero; var n = 0;
            for (var i = 0; i < _tips.Count; i++)
            {
                var t = _tips[i]; if (t.Lifting && ++t.Lift > 4) { _tips.RemoveAt(i--); continue; }
                if (t.Lifting) t.At = Inside(t.At + t.Going); else { t.Going = t.Age > 0 ? t.At - t.Was : Vector2.zero; t.Was = t.At; } // a finger that leaves in full motion goes on moving while it peels off
                var grow = Mathf.Clamp01((t.Age + 1) / 4f); var smear = t.Smear * (1f - grow); var state = t.Lift == 4 ? Contact.Lifting : t.Age == 0 ? Contact.Landing : Contact.Touching;
                if (t.Lifting) { grow = t.Lift switch { 1 => 0.7f, 2 => 0.42f, _ => 0.2f }; smear = new Vector2(0.25f, -1f) * (LiftSmear * t.Lift / 3f); }
                var p = t.At + smear + t.Shove + new Vector2(Gauss(), Gauss()) * Noise; if (motor) p += new Vector2((float)_r.NextDouble() * 2 - 1, (float)_r.NextDouble() * 2 - 1) * MotorShift; p = new Vector2(Mathf.Round(p.x * 100) / 100, Mathf.Round(p.y * 100) / 100); var hard = t == _presser ? force : 0f; var shape = Mathf.Lerp(0.8f, 1f, grow);
                f.Add(new Contact { Id = t.Id, State = state, Pos = p, Size = t.Size * grow * (1 + hard * 0.003f), Major = t.Major * shape + hard * 0.02f, Minor = t.Minor * shape + hard * 0.015f, Pressure = Force ? Mathf.Max(1f, Mathf.Round(t.Rest * grow + hard + drift + Gauss() * ForceNoise)) : 0f }); t.Age++;
                if (state != Contact.Lifting) { mean += t.At + t.Shove; n++; }
            }
            if (Alive && _frames.Count < 256 && (HasMultitouch || HasNsTouch) && (f.Count > 0 || _lastCount > 0)) _frames.Enqueue(f);
            Tell(n > 0 ? mean / n : _lastMean, n);
        }

        /// <summary>Moves the press along: force climbs, the finger is shoved, the system clicks when the total passes its own point. Returns the added force.</summary>
        float Work()
        {
            if (_presser == null) return _added = 0f;
            if (_pressAt >= 0) { var u = (float)((_now - _pressAt) / PressTime); _added = Mathf.Lerp(_from, _full, Mathf.SmoothStep(0, 1, u)); _presser.Shove = _joltDir * (_jolt * Mathf.SmoothStep(0, 1, u)); }
            else { var v = (float)((_now - _releaseAt) / _releaseTime); _added = Mathf.Lerp(_from, _left, Mathf.Clamp01(v)); if (_left <= 0) { _presser.Shove = _joltDir * (_jolt * (1f - 0.7f * Mathf.SmoothStep(0, 1, v))); } }
            var total = _presser.Rest + _added; var stage = total >= ClickAt || _stage > 0 && total > ClickAt * 0.72f ? 1 : 0;
            if (stage != _stage)
            {
                _stage = stage; if (stage > 0) _events.Enqueue(new PadEvent { Time = _now, Type = PadEventType.Down, Button = Count > 1 ? 1 : 0, Flags = PadEvent.TouchDevice });
                if (Force) _events.Enqueue(new PadEvent { Time = _now, Type = PadEventType.Pressure, Stage = stage, Pressure = stage * 0.3f }); if (stage == 0) _events.Enqueue(new PadEvent { Time = _now, Type = PadEventType.Up, Flags = PadEvent.TouchDevice });
            }
            if (_releaseAt >= 0 && _left <= 0 && _added <= 0) { _presser.At += _presser.Shove; _presser.Shove = Vector2.zero; _presser = null; _releaseAt = -1; }
            return _added;
        }

        /// <summary>What the system tells applications about the same fingers.</summary>
        void Tell(Vector2 mean, int n)
        {
            var moved = mean - _lastMean;
            if (n == 2 && _lastCount != 2) Scroll(PadEvent.MayBegin, Vector2.zero); else if (n != 2 && _lastCount == 2) Scroll(PadEvent.Ended, Vector2.zero);
            if (n == _lastCount && moved.magnitude > 0.02f) { if (n == 1) _events.Enqueue(new PadEvent { Time = _now, Type = PadEventType.Pointer, Delta = moved / 0.07f, Raw = moved / 0.093f, Flags = PadEvent.TouchDevice | PadEvent.HasRaw }); else if (n == 2) Scroll(PadEvent.Changed, moved); }
            _lastMean = mean; _lastCount = n;
        }
        /// <summary>Natural scrolling off: the content runs against the fingers.</summary>
        void Scroll(int phase, Vector2 mm) => _events.Enqueue(new PadEvent { Time = _now, Type = PadEventType.Scroll, Phase = phase, Delta = new Vector2(-mm.x, mm.y) / 0.107f, Flags = PadEvent.Precise });
    }
}
