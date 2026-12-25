using System;

namespace Hardscope
{
    /// <summary>
    /// How far the host's clock is ahead of ours. Of many questions and answers the quickest are right: what made the others slow (Wi-Fi, a long frame) sat on one side only.
    /// The clock of a Mac stands still while it sleeps. Then every answer contradicts what we knew, and we begin again.
    /// </summary>
    public sealed class NetClock
    {
        const int Kept = 128; const double TooOld = 40, Slew = 0.02, Leap = 0.5;
        readonly double[] _trip = new double[Kept], _ahead = new double[Kept], _when = new double[Kept]; int _n, _next, _odd; double _shown, _last; bool _set;
        public bool Known => _n > 0;
        /// <summary>Seconds there and back of the quickest answer we still know.</summary>
        public double Best { get; private set; }
        /// <summary>Seconds the host's clock is ahead of ours, as well as we know.</summary>
        public double Target { get; private set; }

        /// <summary>asked, back: our clock; heard, answered: the host's.</summary>
        public void Add(double asked, double heard, double answered, double back)
        {
            var trip = back - asked - (answered - heard); if (trip < 0 || trip > 5 || answered < heard) return; var ahead = (heard - asked + answered - back) / 2;
            // The truth is never further from an answer than half its trip. Two clocks part by less than a hundredth of a second in the time we remember.
            if (_n == 0 || Math.Abs(ahead - Target) <= (trip + Best) / 2 + 0.02) _odd = 0; else if (++_odd >= 3) { _n = _next = 0; _odd = 0; }
            _trip[_next] = trip; _ahead[_next] = ahead; _when[_next] = back; _next = (_next + 1) % Kept; _n = Math.Min(_n + 1, Kept);
            Best = double.MaxValue; for (var i = 0; i < _n; i++) if (back - _when[i] < TooOld) Best = Math.Min(Best, _trip[i]);
            double sum = 0; var count = 0; for (var i = 0; i < _n; i++) if (back - _when[i] < TooOld && _trip[i] <= Best + 0.001) { sum += _ahead[i]; count++; }
            Target = sum / count;
        }
        /// <summary>Once a frame. steady: a match runs, so the clock is only bent a little (2 %) and never goes back, unless it is wrong by more than half a second: then a Mac has slept, and what everybody sees is wrong until it is right.</summary>
        public double Read(double ours, bool steady)
        {
            if (!Known) return _last = Math.Max(_last, ours);
            var gone = _set ? Math.Max(0, ours - _since) : 0; _since = ours; var off = Target - _shown;
            var leap = Math.Abs(off) > Leap; if (!_set || !steady || leap) _shown = Target; else _shown += Math.Clamp(off, -Slew * gone, Slew * gone);
            var value = ours + _shown; if (_set && steady && !leap && value < _last) value = _last; _set = true; return _last = value;
        }
        double _since;
        public void Forget() { _n = _next = _odd = 0; _set = false; _shown = _last = Target = Best = 0; }
    }
}
