using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// What is known of one actor's way, and a smooth picture of it: between two poses it interpolates, past the last one it coasts for a tenth of a second and stops. Poses may come late, twice or never.
    /// When a late pose proves the picture wrong it slides over instead of jumping.
    /// </summary>
    public sealed class PoseBuffer
    {
        /// <summary>Further than this between two poses is a new place, not a way.</summary>
        public const float Jump = 3f; public const float Coast = 0.1f; const float Longest = 0.5f, Settle = 0.055f; const int N = 64, Patience = 60;
        struct Moment { public double Time; public NetActor.Pose P; public float Yaw, Pitch; }
        readonly Moment[] _m = new Moment[N]; int _first, _n; bool _gated; Vector3 _gate; int _refused;
        bool _has; double _shownAt; Vector3 _shown, _off; float _yaw, _pitch, _offYaw, _offPitch;

        public int Count => _n;
        public double Newest => _n > 0 ? M(_n - 1).Time : double.MinValue;
        ref Moment M(int i) => ref _m[(_first + i) & (N - 1)];

        public void Clear() { _n = 0; _gated = _has = false; _refused = 0; }

        /// <summary>
        /// A new life, here. Poses of the old one, arrived or still on their way, are not part of it; those of the new one may have overtaken the news.
        /// now: on the clock of the stamps. fromHost: the poses come from who decides about life and death, who says nothing of the dead. So whatever runs without a gap until now is the new life, however far he has got.
        /// Otherwise they come from somebody who may not know yet that he has died: then only what is near this place counts, for a second.
        /// </summary>
        public void Begin(Vector3 at, double now, bool fromHost)
        {
            var keep = 0;
            if (fromHost) { if (_n > 0 && Newest > now - 0.4) { keep = 1; while (keep < _n && M(_n - keep).Time - M(_n - 1 - keep).Time < Longest && (M(_n - keep).P.At - M(_n - 1 - keep).P.At).sqrMagnitude < Jump * Jump) keep++; } }
            else while (keep < _n && M(_n - 1 - keep).Time >= now - 0.6 && (M(_n - 1 - keep).P.At - at).sqrMagnitude < Jump * Jump) keep++;
            _first = (_first + _n - keep) & (N - 1); _n = keep; _gated = keep == 0 && !fromHost; _gate = at; _refused = 0; _has = false;
        }

        public bool Add(double time, in NetActor.Pose p)
        {
            if (_gated) { if ((p.At - _gate).sqrMagnitude > Jump * Jump && ++_refused < Patience) return false; _gated = false; }
            if (_n > 0 && time < Newest - 2.0) _n = 0; // their clock was set back
            var i = _n; while (i > 0 && M(i - 1).Time > time) i--;
            if (i > 0 && time - M(i - 1).Time < 1e-5 || i == 0 && _n == N) return false;
            if (_n == N) { _first = (_first + 1) & (N - 1); _n--; i--; }
            _n++; for (var k = _n - 1; k > i; k--) M(k) = M(k - 1);
            var a = p.Aim; M(i) = new Moment { Time = time, P = p, Yaw = Mathf.Atan2(a.x, a.z) * Mathf.Rad2Deg, Pitch = Mathf.Asin(Mathf.Clamp(a.y, -1f, 1f)) * Mathf.Rad2Deg }; return true;
        }

        /// <summary>Where the poses known now put it at that moment. False: nothing is known.</summary>
        bool At(double t, out Moment o)
        {
            o = default; if (_n == 0) return false; var i = _n - 1; while (i >= 0 && M(i).Time > t) i--;
            if (i < 0) { o = M(0); o.P.Velocity = Vector3.zero; return true; }
            ref var a = ref M(i); if (i == _n - 1) { o = On(a, t); return true; }
            ref var b = ref M(i + 1); var gap = b.Time - a.Time; if (gap > Longest || (b.P.At - a.P.At).sqrMagnitude > Jump * Jump) { o = On(a, t); return true; }
            var k = (float)((t - a.Time) / gap); o = k < 0.5f ? a : b; o.P.At = Vector3.Lerp(a.P.At, b.P.At, k); o.P.Velocity = Vector3.Lerp(a.P.Velocity, b.P.Velocity, k); o.P.Eye = Mathf.Lerp(a.P.Eye, b.P.Eye, k); o.P.Ads = Mathf.Lerp(a.P.Ads, b.P.Ads, k); o.P.Up = Mathf.Lerp(a.P.Up, b.P.Up, k);
            o.Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, k); o.Pitch = Mathf.Lerp(a.Pitch, b.Pitch, k); return true;
        }
        /// <summary>Past the last pose: goes on, slower and slower, and stands after a tenth of a second.</summary>
        static Moment On(in Moment a, double t)
        {
            var o = a; var e = Mathf.Min((float)(t - a.Time), Coast); o.P.At += a.P.Velocity * (e * (1f - e / (2f * Coast))); o.P.Velocity = a.P.Velocity * (1f - e / Coast); return o;
        }

        /// <summary>Yaw to the right, pitch up, degrees.</summary>
        public static Vector3 Way(float yaw, float pitch) { yaw *= Mathf.Deg2Rad; pitch *= Mathf.Deg2Rad; var c = Mathf.Cos(pitch); return new Vector3(Mathf.Sin(yaw) * c, Mathf.Sin(pitch), Mathf.Cos(yaw) * c); }

        /// <summary>The picture for this frame: the actor at moment t, dt seconds of ours after the last. rate: how fast shown time runs.</summary>
        public bool Show(double t, float dt, float rate, out NetActor.Pose p)
        {
            if (!At(t, out var m)) { p = default; return false; }
            var v = m.P.Velocity * rate;
            if (_has && dt > 0f && At(_shownAt, out var then))
            {
                // What was shown a frame ago, against what is known of that moment now.
                var off = _shown - then.P.At; var yaw = Mathf.DeltaAngle(then.Yaw, _yaw); var pitch = _pitch - then.Pitch; if (off.sqrMagnitude > Jump * Jump) { off = Vector3.zero; yaw = pitch = 0f; }
                var left = Mathf.Exp(-dt / Settle); _off = off.sqrMagnitude < 1e-8f ? Vector3.zero : off * left; _offYaw = yaw * left; _offPitch = pitch * left; var slide = (_off - off) / dt; if (m.P.Grounded) slide.y = 0f; v += slide;
            }
            else { _off = Vector3.zero; _offYaw = _offPitch = 0f; }
            _has = true; _shownAt = t; _shown = m.P.At + _off; _yaw = m.Yaw + _offYaw; _pitch = m.Pitch + _offPitch;
            p = m.P; p.At = _shown; p.Velocity = v; p.Aim = Way(_yaw, _pitch); return true;
        }
    }

    /// <summary>Where one actor was shown on this Mac during the last half second.</summary>
    public sealed class PoseTrail
    {
        const int N = 128; const double Step = 1.0 / 200.0;
        readonly double[] _t = new double[N]; readonly Vector3[] _feet = new Vector3[N]; readonly float[] _eye = new float[N]; int _head = -1, _n;
        public void Add(double t, Vector3 feet, float eye) { if (_n > 0 && t < _t[_head]) _n = 0; if (_n > 0 && t - _t[_head] < Step) return; _head = (_head + 1) % N; _t[_head] = t; _feet[_head] = feet; _eye[_head] = eye; if (_n < N) _n++; }
        /// <summary>False when nothing is known within a tenth of a second of that moment.</summary>
        public bool At(double t, out Vector3 feet, out float eye)
        {
            feet = default; eye = 0f; if (_n == 0) return false; var newer = _head; if (t >= _t[_head]) { feet = _feet[_head]; eye = _eye[_head]; return t - _t[_head] < 0.1; }
            for (var i = 1; i < _n; i++)
            {
                var k = (_head - i + N) % N; if (_t[k] > t) { newer = k; continue; }
                var gap = _t[newer] - _t[k]; var s = (float)((t - _t[k]) / gap); if (gap > 0.2 || (_feet[k] - _feet[newer]).sqrMagnitude > PoseBuffer.Jump * PoseBuffer.Jump) { if (gap > 0.2 && t - _t[k] > 0.1 && _t[newer] - t > 0.1) return false; s = s < 0.5f ? 0f : 1f; }
                feet = Vector3.Lerp(_feet[k], _feet[newer], s); eye = Mathf.Lerp(_eye[k], _eye[newer], s); return true;
            }
            feet = _feet[newer]; eye = _eye[newer]; return _t[newer] - t < 0.1;
        }
    }
}
