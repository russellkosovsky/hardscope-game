using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A person playing on the synthetic pad, with a person's limits: sees late, moves in bell-shaped strokes that miss by a share of their length plus a fixed clumsiness, corrects only what it
    /// has seen, presses with a shove. Used to measure and tune the aim in tests and in the real game; it goes through every layer a finger does.
    /// </summary>
    public sealed class Marksman
    {
        public readonly SyntheticHand Hand; readonly AimEngine _aim; readonly System.Random _r;
        /// <summary>Skill. Shares of the stroke length, and mm that are always there.</summary>
        public float Spread = 0.07f, Sideways = 0.035f, Clumsy = 0.22f, SeeDelay = 0.1f, React = 0.21f;
        /// <summary>Fires the moment the scope is accurate, on target or not (a true quickscope). Otherwise corrects until it looks right.</summary>
        public bool Snap = true;
        public bool UseAim = true;
        /// <summary>Only looks: never aims or fires, and Settled tells when it is on the target.</summary>
        public bool LookOnly; public bool Settled { get; private set; }
        /// <summary>Seconds from the second finger landing to the shot this player aims for.</summary>
        public float ShotAfterAim = 0.2f;
        /// <summary>How long the press lasts.</summary>
        public float Hold = 0.14f;
        /// <summary>For automatic guns: keeps correcting while the press lasts.</summary>
        public bool Track;
        /// <summary>How long a stroke takes, compared with quick, practised fingers.</summary>
        public float Tempo = 1f;

        readonly Vector2[] _seen = new Vector2[128]; readonly double[] _seenAt = new double[128]; int _n;
        double _start, _from, _to, _aimAt, _pressAt, _next; Vector2 _origin, _by; int _look = -1, _second = -1; bool _busy, _pressed, _done; public int Strokes { get; private set; }
        /// <summary>How the target crosses the view, degrees per second. The eye follows it and the finger keeps pace, a little wrong.</summary>
        public Vector2 Pace; Vector2 _pursuit; float _keepPace = 1f;
        public bool Fired => _pressed; public bool Idle => _done; public int Finger => _look;

        public Marksman(SyntheticHand hand, AimEngine aim, int seed) { Hand = hand; _aim = aim; _r = new System.Random(seed); Hand.Script = Stroke; }
        float Gauss() => (float)(Math.Sqrt(-2 * Math.Log(1 - _r.NextDouble())) * Math.Cos(2 * Math.PI * _r.NextDouble()));

        /// <summary>A new target has come up: finger on the pad, nothing seen yet.</summary>
        public void Begin(double now)
        {
            if (_look < 0 || !Hand.Down(_look)) _look = Hand.Land(new Vector2(Hand.SizeMm.x * 0.5f, Hand.SizeMm.y * 0.55f)); else if (Mathf.Abs(Hand.At(_look).x - Hand.SizeMm.x * 0.5f) > 25f) { Hand.Lift(_look); _look = Hand.Land(new Vector2(Hand.SizeMm.x * 0.5f, Hand.SizeMm.y * 0.55f)); }
            _start = now; _n = 0; _busy = _pressed = _done = Settled = false; Strokes = 0; _aimAt = _pressAt = double.MaxValue; _next = now + React + 0.025f * Gauss(); _second = -1; _pursuit = Vector2.zero; _keepPace = 1f + 0.12f * Gauss();
        }

        /// <summary>Call every game frame. offset: degrees from the crosshair to the target; size: how big it looks, half-width and half-height in degrees.</summary>
        public void Step(double now, Vector2 offset, Vector2 size, float zoom, float ads)
        {
            if (Strokes > 0 && !_done) { var v = new Vector2(Pace.x, Pace.y / _aim.K.Vertical) * (_keepPace * zoom); var mm = v.magnitude; for (var i = 0; i < 4; i++) mm = v.magnitude / _aim.Gain(mm); _pursuit = v.normalized * mm; } else _pursuit = Vector2.zero;
            _seen[_n & 127] = offset; _seenAt[_n & 127] = now; _n++; if (_done) return;
            if (_pressed) { if (now - _pressAt > Hold) { Hand.Release(); if (_second >= 0) Hand.Lift(_second); _done = true; return; } if (!Track) return; }
            if (now >= _aimAt && _second < 0) { _second = Hand.Land(Hand.At(_look) + new Vector2(21, 4)); _pressAt = now + ShotAfterAim - 0.05f + 0.02f * Gauss(); }
            var seen = Seen(now - SeeDelay); var on = Mathf.Abs(seen.x) < size.x * 0.8f && Mathf.Abs(seen.y) < size.y * 0.8f;
            Settled = on && !_busy; if (LookOnly && on && !_busy) return;
            if (!_pressed && now >= _pressAt && (Snap || on && !_busy && now > _next) || !_pressed && !UseAim && on && !_busy && now > _next) { if (_busy && Snap) _busy = false; Hand.Press(_look); _pressed = true; _pressAt = now; return; }
            if (_busy) { if (now < _to) return; _busy = false; _next = now + SeeDelay + 0.02; return; } // see where that landed before moving again
            if (on && Strokes == 0 && UseAim && !LookOnly && now >= _next && _aimAt > now + 9) _aimAt = now; // already looking at it
            if (now < _next || on) return;
            Plan(now, seen + (Strokes == 0 ? Pace * (SeeDelay + 0.1f) : Vector2.zero), zoom);
        }
        Vector2 Seen(double at) { for (var i = _n - 1; i >= Math.Max(0, _n - 127); i--) if (_seenAt[i & 127] <= at) return _seen[i & 127]; return _seen[Math.Max(0, _n - 127) & 127]; }

        void Plan(double now, Vector2 offset, float zoom)
        {
            // The player knows the feel of the pad: choose the stroke that should end on the target, then miss a little.
            var want = new Vector2(offset.x, offset.y / _aim.K.Vertical) * zoom; var dir = want.normalized; float lo = 0, hi = 90; for (var i = 0; i < 18; i++) { var mid = (lo + hi) / 2; if (Expect(mid) < want.magnitude) lo = mid; else hi = mid; }
            var a = (lo + hi) / 2; var side = new Vector2(-dir.y, dir.x); _by = dir * Mathf.Max(0, a * (1 + Spread * Gauss()) + Clumsy * Gauss()) + side * (a * Sideways * Gauss() + 0.6f * Clumsy * Gauss());
            _origin = Hand.At(_look); _from = now; _to = now + Seconds(a) * Tempo; _busy = true; Strokes++;
            if (Strokes == 1 && UseAim && !LookOnly) _aimAt = now + Seconds(a) * Tempo * (0.55 + 0.35 * _r.NextDouble());
        }
        static float Seconds(float mm) => 0.085f + 0.0032f * mm;
        float Expect(float mm) { var t = Seconds(mm) * Tempo; var sum = 0f; const int n = 12; for (var i = 0; i < n; i++) { var u = (i + 0.5f) / n; var v = mm / t * 30f * u * u * (1 - u) * (1 - u); sum += _aim.Gain(v) * v * t / n; } return sum; }
        void Stroke(double t)
        {
            if (_look < 0) return; _origin += _pursuit * (float)SyntheticHand.Interval; if (!_busy) { if (_pursuit != Vector2.zero) Hand.Move(_look, _pursuit * (float)SyntheticHand.Interval); return; } var u = Mathf.Clamp01((float)((t - _from) / (_to - _from))); Hand.Place(_look, _origin + _by * (u * u * u * (10 - 15 * u + 6 * u * u)));
        }
    }
}
