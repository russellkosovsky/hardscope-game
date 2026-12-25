using System;

namespace Hardscope
{
    /// <summary>
    /// Which moment of the other Mac's time is shown now: a little in the past, so that the next pose is nearly always here already. How little, it learns from how unevenly the poses arrive.
    /// One for each Mac that sends poses. Time only ever goes forward, a tenth faster or slower while the delay changes. A clock that is wrong by a constant amount does not matter.
    /// </summary>
    public sealed class PoseClock
    {
        public const float Least = 0.035f, Most = 0.15f; const int N = 240; const float Snap = 0.25f, Slew = 0.1f;
        readonly float[] _late = new float[N], _sorted = new float[N]; int _n, _at, _odd; double _newest = double.MinValue, _look; float _gap = 1f / 60f, _base; bool _runs;

        /// <summary>The moment that is shown.</summary>
        public double Shown { get; private set; }
        /// <summary>Seconds behind the newest a perfect network would have brought.</summary>
        public float Delay { get; private set; } = 0.05f; /// <summary>The largest it has been.</summary>
        public float Latest { get; private set; }
        /// <summary>How fast shown time runs: 1 as a rule.</summary>
        public float Rate { get; private set; } = 1f;
        public bool Runs => _runs;

        public void Clear() { _n = _at = _odd = 0; _newest = double.MinValue; _look = 0; _gap = 1f / 60f; _runs = false; Delay = 0.05f; Rate = 1f; }

        /// <summary>Something that was true at `stamp` has arrived at `now`.</summary>
        public void Heard(double stamp, double now)
        {
            if (stamp == _newest) return; var late = (float)(now - stamp);
            // Quite another lag than before, several times in a row: a clock was set, or the network is another one.
            if (_n > 0 && Math.Abs(late - _base) > Snap) { if (++_odd < 4) return; _n = _at = 0; } _odd = 0;
            if (stamp > _newest) { if (_newest > double.MinValue) _gap += (Math.Clamp((float)(stamp - _newest), 0.004f, 0.1f) - _gap) * 0.05f; _newest = stamp; }
            _late[_at] = late; _at = (_at + 1) % N; if (_n < N) _n++; if (_n == 1 || late < _base) _base = late; if (_n < 30 || now >= _look || now < _look - 1) { _look = now + 0.2; Measure(); }
        }
        void Measure()
        {
            Array.Copy(_late, _sorted, _n); Array.Sort(_sorted, 0, _n); _base = _sorted[0]; var high = _sorted[(int)((_n - 1) * 0.97f)];
            Delay = Math.Clamp(high - _base + 1.5f * _gap + 0.004f, Least, Most); Latest = Math.Max(Latest, Delay);
        }

        /// <summary>Once a frame.</summary>
        public void Step(double now, float dt)
        {
            if (_n == 0) return; var want = now - _base - Delay; if (!_runs) { _runs = true; Shown = want; Rate = 1f; return; }
            var off = want - (Shown + dt); if (Math.Abs(off) > Snap) { Shown = want; Rate = 1f; return; }
            Rate = 1f + Math.Clamp((float)off * 2f, -Slew, Slew); Shown += dt * Rate;
        }
    }
}
