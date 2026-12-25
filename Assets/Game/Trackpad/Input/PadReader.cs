using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Feeds the engine from whichever source works. Merges touches and events in time order, tells real presses from taps, notices a mouse,
    /// and moves on to the next backend when the current one goes blind.
    /// </summary>
    public sealed class PadReader
    {
        readonly ITouchSource _src; readonly AimEngine _aim; readonly TouchFrame[] _frames = new TouchFrame[256], _spare = new TouchFrame[256]; readonly PadEvent[] _events = new PadEvent[1024];
        public TouchBackend Backend { get; private set; }
        /// <summary>The last thing touched was the pad, not a mouse.</summary>
        public bool PadInUse { get; private set; } = true;
        /// <summary>The system's own click stage.</summary>
        public int Stage { get; private set; }
        /// <summary>Seconds between the newest touch reaching us and being used; touch frames per second.</summary>
        public float TouchAge { get; private set; }
        public float TouchRate { get; private set; }
        public int LongestAgeMs => Mathf.RoundToInt(_ageMax * 1000);
        public Action<string> Log = _ => { };

        const double SilentFor = 0.35;
        double _lastFinger = -9, _blindSince = -9, _lastBlind = -9, _lastMouse = -9, _downAt = -9, _lastRate, _lastPointer = -9, _nsAt = -9; int _blind, _mouse, _rate, _downButton = -1; float _ageMax;
        bool _forceSeen, _forceMissing, _waitRelease, _focused = true, _fingersSeen;
        bool _syncing; double _offset, _lastArrived;
        // Pointer backend: an imagined hand that moves the way the events say
        Vector2 _hand; int _handFingers, _handId = 1; double _handMoved;
        float _mmPerCount = 0.093f, _mmPerPoint = 0.07f, _mmPerScroll = 0.107f; // as learned from real use on a 16-inch MacBook Pro
        // While real touches work, learn what one pointer count and one scroll point are worth on this Mac.
        float _learnMm, _learnCounts, _learnPoints, _learnScrollMm, _learnScroll; Vector2 _learnFrom; int _learnId;

        public PadReader(ITouchSource source, AimEngine aim)
        {
            _src = source; _aim = aim; aim.ForcePad = source.Force; Use(source.Has(TouchBackend.Multitouch) ? TouchBackend.Multitouch : source.Has(TouchBackend.NsTouch) ? TouchBackend.NsTouch : TouchBackend.Pointer);
        }

        public void SetScale(float mmPerCount, float mmPerPoint, float mmPerScroll) { if (mmPerCount > 0) _mmPerCount = mmPerCount; if (mmPerPoint > 0) _mmPerPoint = mmPerPoint; if (mmPerScroll > 0) _mmPerScroll = mmPerScroll; }
        /// <summary>True once enough has been compared to trust the result.</summary>
        public bool Learned(out Vector3 scale) { scale = new Vector3(_learnCounts > 0 ? _learnMm / _learnCounts : 0, _learnPoints > 0 ? _learnMm / _learnPoints : 0, _learnScroll > 0 ? _learnScrollMm / _learnScroll : 0); return _learnMm > 1500f; }

        void Use(TouchBackend b) { Backend = b; _aim.Reset(); _aim.HasPositions = b != TouchBackend.Pointer; _blind = 0; _handFingers = 0; Stage = 0; _syncing = false; }

        /// <summary>After a menu or a pause: nothing carries over, and a press in progress has to end before the next one counts.</summary>
        public void Restart() { _aim.Reset(); _waitRelease = Stage > 0 || _downButton >= 0; _handFingers = 0; }

        /// <summary>pointer: 0 automatic, 1 always the pad, 2 always the mouse.</summary>
        public void Read(double now, int pointer)
        {
            var frames = Backend == TouchBackend.Pointer ? 0 : _src.Frames(Backend, _frames); var events = _src.Events(_events);
            if (Backend != TouchBackend.Multitouch && _src.Has(TouchBackend.Multitouch)) Recover(TouchBackend.Multitouch, now);
            if (Backend == TouchBackend.Pointer && _src.Has(TouchBackend.NsTouch)) Recover(TouchBackend.NsTouch, now); else if (Backend == TouchBackend.Multitouch && _src.Frames(TouchBackend.NsTouch, _spare) > 0) _nsAt = now; // the second source is alive: NoFinger goes to it
            var focused = _src.Focused; if (!focused) { if (_focused) { _aim.Reset(); Stage = 0; _downButton = -1; _handFingers = 0; } _focused = false; return; }
            _focused = true;

            int f = 0, e = 0;
            while (f < frames || e < events)
            {
                var ft = f < frames ? Host(ref _frames[f]) : double.MaxValue;
                if (e < events && _events[e].Time <= ft) OnEvent(_events[e++], now); else OnFrame(ref _frames[f++], ft);
            }
            if (now - _lastRate > 0.5) { TouchRate = _rate / (float)(now - _lastRate); _rate = 0; _lastRate = now; _ageMax *= 0.7f; }
            if (_aim.NewestTouch > 0 && _aim.Touched) { TouchAge = (float)Math.Max(0, now - _lastArrived); if (TouchAge < 0.1f) _ageMax = Mathf.Max(_ageMax, TouchAge); }

            if (_downButton >= 0 && Stage == 0 && now - _downAt > 0.25 && !_forceSeen && !_forceMissing) { _forceMissing = true; Log("clicks arrive without force: trusting the button from now on"); SetStage(1, now); }
            if (Stage > 0 && Backend == TouchBackend.Multitouch && _fingersSeen && now - _lastFinger > 0.08) { SetStage(0, now); _downButton = -1; } // drag lock keeps the system's button down after the finger has gone; NSTouch is silent while a finger lies still, so there it says nothing
            if (Backend == TouchBackend.Pointer && _handFingers > 0 && now - _handMoved > 0.25 && _handFingers == 1) Hand(0, Vector2.zero, now);
            if (pointer == 1) PadInUse = true; else if (pointer == 2) PadInUse = false;
        }

        // ---------------------------------------------------------------- touches
        /// <summary>The sensor keeps its own time, about 1.6 % slow and with jumps after a rest. The quickest arrivals tell the offset.</summary>
        double Host(ref TouchFrame f)
        {
            if (f.Arrived - _lastArrived > 0.1 || !_syncing) { _offset = f.Arrived - f.Time; _syncing = true; }
            else if (f.Arrived != _lastArrived) _offset = Math.Min(f.Arrived - f.Time, _offset + 0.03 * (f.Arrived - _lastArrived));
            _lastArrived = f.Arrived; return f.Time + _offset;
        }

        void OnFrame(ref TouchFrame f, double t)
        {
            _rate++; if (f.Count > 0) { _lastFinger = f.Arrived; if (!_fingersSeen) { _fingersSeen = true; Log($"first touch read by {Backend}"); } _blind = 0; }
            _aim.Feed(f, t);
            if (f.Count == 0) return;
            if (!PadInUse) foreach (var x in _aim.Fingers) if (x.Looks && x.Travel > 1.5f) { SwitchTo(true); break; }
            // One finger, moving: compare with what the pointer does.
            if (f.Count == 1) { var c = f[0]; if (c.Id == _learnId) { var d = (c.Pos - _learnFrom).magnitude; if (d < 8f) _learnMm += d; } _learnId = c.Id; _learnFrom = c.Pos; }
            else if (f.Count == 2) { var c = f[0]; if (c.Id == -_learnId) { var d = (c.Pos - _learnFrom).magnitude; if (d < 8f) _learnScrollMm += d; } _learnId = -c.Id; _learnFrom = c.Pos; }
        }

        /// <summary>A better backend that comes to life takes over again.</summary>
        void Recover(TouchBackend better, double now)
        {
            var n = _src.Frames(better, _spare); if (!_src.Focused) return;
            for (var i = n - 1; i >= 0; i--) if (_spare[i].Count > 0) { Log($"{better} reads fingers again: switching from {Backend}"); Use(better); _lastFinger = now; return; }
        }

        /// <summary>The system reports movement on the pad while we see no finger: either it is a mouse, or our source has gone blind.</summary>
        void NoFinger(in PadEvent e, double now)
        {
            if (Backend == TouchBackend.Pointer || now - _lastFinger < 0.15) return;
            var fromPad = e.Is(PadEvent.TouchDevice) || !_src.MouseAttached; // a Magic Mouse scrolls with phases too
            if (!fromPad || !_src.Present) { Mouse(now); return; }
            if (now - _lastBlind > 0.5) { _blind = 0; _blindSince = now; } _lastBlind = now;
            if (++_blind < 6 || now - _blindSince < SilentFor) return;
            var next = Backend == TouchBackend.Multitouch && _src.Has(TouchBackend.NsTouch) && now - _nsAt < SilentFor ? TouchBackend.NsTouch : TouchBackend.Pointer;
            Log($"{Backend} shows no fingers while the pointer moves: switching to {next}"); Use(next);
        }
        void Mouse(double now) { if (now - _lastMouse > 0.4) _mouse = 0; _lastMouse = now; if (++_mouse >= 2) SwitchTo(false); }
        /// <summary>A gamepad is in use. A finger that moved within the last second has the say, so a controller lying on the desk cannot take the pad away from a hand.</summary>
        public void StandDown(double now) { if (now - _aim.LastMoved > 1) SwitchTo(false); }
        void SwitchTo(bool pad) { if (PadInUse == pad) return; PadInUse = pad; if (!pad) { _aim.Reset(); Stage = 0; } Log(pad ? "using the trackpad" : "using a mouse or gamepad"); }

        // ---------------------------------------------------------------- events
        void OnEvent(in PadEvent e, double now)
        {
            var touch = Backend != TouchBackend.Pointer;
            switch (e.Type)
            {
                case PadEventType.Pointer:
                    _lastPointer = e.Time;
                    if (touch) { NoFinger(e, now); if (_learnId > 0 && e.Is(PadEvent.HasRaw)) _learnCounts += e.Raw.magnitude; if (_learnId > 0) _learnPoints += e.Delta.magnitude; return; }
                    if (!e.Is(PadEvent.TouchDevice) && _src.MouseAttached) { Mouse(now); return; }
                    SwitchTo(true); Hand(1, e.Is(PadEvent.HasRaw) ? e.Raw * _mmPerCount : e.Delta * _mmPerPoint, e.Time); return;
                case PadEventType.Scroll:
                    if (e.Momentum != 0) return; // the page would still be rolling; our hand is not
                    if (e.Phase == 0) { if (!e.Is(PadEvent.Precise)) Mouse(now); return; } // a wheel
                    var mm = e.Delta; if (e.Is(PadEvent.Inverted)) mm.y = -mm.y; else mm.x = -mm.x;
                    if (touch) { if (e.Phase == PadEvent.Changed) NoFinger(e, now); if (_learnId < 0) _learnScroll += mm.magnitude; return; }
                    if (_src.MouseAttached && now - _lastMouse < 1) { Mouse(now); return; }
                    SwitchTo(true); Hand((e.Phase & (PadEvent.Ended | PadEvent.Cancelled)) != 0 ? 0 : 2, mm * _mmPerScroll, e.Time); return;
                case PadEventType.Magnify: if (!touch) _aim.Magnify(e.Magnification, (e.Phase & (PadEvent.Ended | PadEvent.Cancelled)) != 0); return;
                case PadEventType.Pressure:
                    if (e.Stage > 0 && !_forceSeen) { _forceSeen = true; Log("force events arrive"); }
                    SetStage(e.Stage, e.Time); if (e.Stage > 0) SwitchTo(true); return;
                case PadEventType.Down: OnDown(e, now); return;
                case PadEventType.Up: if (Stage > 0) SetStage(0, e.Time); _downButton = -1; _waitRelease = false; return;
            }
        }

        /// <summary>Tap-to-click sends the same button events as a real press. A real press has force behind it, or on a hinged pad a finger still down.</summary>
        void OnDown(in PadEvent e, double now)
        {
            var touch = Backend != TouchBackend.Pointer; _downAt = e.Time;
            if (_src.MouseAttached && !e.Is(PadEvent.TouchDevice) && (touch ? !_aim.Touched && now - _lastFinger > 0.3 : now - _lastPointer > 0.3)) { Mouse(now); return; }
            if (!PadInUse) return;
            _downButton = e.Button; var secondary = e.Button == 1;
            if (Stage > 0) return;
            var trustButton = !_src.Force || _forceMissing;
            if (touch)
            {
                var settled = false; foreach (var f in _aim.Fingers) settled |= f.Live && e.Time - f.Born > 0.1;
                if (trustButton && settled) SetStage(1, e.Time, secondary);
            }
            else if (trustButton) SetStage(1, e.Time, secondary);
            else _aim.Tap(e.Time, secondary); // force follows at once if it was a real press
        }

        void SetStage(int stage, double t, bool secondary = false)
        {
            if (stage == 0) _waitRelease = false; if (stage == Stage) return;
            Stage = stage; if (!_waitRelease) _aim.SystemStage(stage, t, secondary || _downButton == 1);
        }

        // ---------------------------------------------------------------- the imagined hand
        void Hand(int fingers, Vector2 mm, double t)
        {
            if (fingers != _handFingers && (_handFingers == 0 || fingers == 1)) { _hand = new Vector2(78, 48); _handId += 2; }
            _handFingers = fingers; _handMoved = t; _hand += mm; var f = new TouchFrame { Time = t, Arrived = t, Backend = (int)TouchBackend.Pointer };
            for (var i = 0; i < fingers; i++) f.Add(new Contact { Id = _handId + i, State = Contact.Touching, Pos = _hand + new Vector2(22 * i, 0) });
            _lastArrived = t; _rate++; _aim.Feed(f, t);
        }
    }
}
