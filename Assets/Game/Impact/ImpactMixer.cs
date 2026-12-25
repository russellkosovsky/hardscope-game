using System;
using UnityEngine;
using T = Hardscope.ImpactTuning;

namespace Hardscope
{
    /// <summary>
    /// Between what happens and what is felt. Holds things until they are due, plays the important ones first, keeps the total within a budget,
    /// and leaves room around the player's own shots. Allocates nothing after it is made.
    /// </summary>
    public sealed class ImpactMixer
    {
        readonly Felt[] _wait = new Felt[64]; readonly float[] _due = new float[64]; int _n;
        float _tank = T.Tank, _last, _handUntil = -9f, _heavyUntil = -9f, _faintAt = -9f, _worldAt = -9f;
        public float Left => _tank;
        public int Waiting => _n;
        /// <summary>For tests and logs: when, what was asked, and the share of it that was played (0 = dropped).</summary>
        public Action<float, Felt, float> Trace;

        public static float Cost(in Felt f) => f.Strength * f.Strength * T.Length(f.Kind) + f.Shake * f.Shake * f.Seconds * T.ShakeShare;

        public void Add(Felt f, float now, float delay = 0f)
        {
            f.Strength = Mathf.Clamp01(f.Strength); f.Shake = Mathf.Clamp01(f.Shake); if (f.Strength < T.Threshold && f.Shake < T.Threshold) return; f.At = now + delay; var i = _n;
            if (_n < _wait.Length) _n++;
            else { i = 0; for (var k = 1; k < _n; k++) if (_wait[k].Rank < _wait[i].Rank) i = k; if (_wait[i].Rank >= f.Rank) { Trace?.Invoke(now, f, 0f); return; } Trace?.Invoke(now, _wait[i], 0f); }
            _wait[i] = f; _due[i] = f.At;
        }

        /// <summary>The player fired. The engine plays the shot itself; this only makes room for it.</summary>
        public void OwnShot(float kick, float now)
        {
            _handUntil = Mathf.Max(_handUntil, now + T.HandQuiet + T.HandKick * kick);
            var floor = T.Reserve(FeltRank.Blast); if (_tank > floor) _tank = Mathf.Max(floor, _tank - T.HandCost * kick * kick);
        }

        /// <summary>Forgets what is waiting, except what is always played.</summary>
        public void Clear() { for (var i = _n - 1; i >= 0; i--) if (!_wait[i].Always) Remove(i); }
        void Remove(int i) { _n--; _wait[i] = _wait[_n]; _due[i] = _due[_n]; }

        /// <summary>Plays what is due. open = the player is alive and looking through their own eyes.</summary>
        public void Tick(float now, bool open)
        {
            _tank = Mathf.Min(T.Tank, _tank + Mathf.Max(0f, now - _last) * T.Refill); _last = now; if (!open) Clear();
            while (true)
            {
                var best = -1; for (var i = 0; i < _n; i++) if (_wait[i].At <= now && (best < 0 || _wait[i].Rank > _wait[best].Rank)) best = i;
                if (best < 0) return;
                var f = _wait[best]; var share = Share(f, now, now - _due[best]); if (share < 0f) { _wait[best].At = now + 0.02f; continue; }
                Remove(best); if (share > 0f) Send(f, share, now); Trace?.Invoke(now, f, share);
            }
        }

        /// <summary>How much of it may be played: 0 none, below 0 not yet.</summary>
        float Share(in Felt f, float now, float waited)
        {
            var hand = now < _handUntil; var heavy = now < _heavyUntil; var want = 1f;
            switch (f.Rank)
            {
                case FeltRank.Faint: if (hand || heavy || now - _faintAt < T.FaintGap) return 0f; break;
                case FeltRank.World: if (heavy || now - _worldAt < T.WorldGap) return 0f; if (hand) want = T.WorldUnderFire; break;
                case FeltRank.Reward: if ((hand || heavy) && waited < T.LongestWait) return -1f; break;
            }
            if (f.Rank == FeltRank.Vital) return 1f; var free = _tank - T.Reserve(f.Rank); var cost = Cost(f) * want * want; if (cost <= free) return want;
            var share = free > 0f ? Mathf.Sqrt(free / cost) : 0f; return share >= T.LeastShare ? want * share : f.Rank >= FeltRank.Hurt ? T.LeastShare : 0f;
        }

        void Send(in Felt f, float share, float now)
        {
            _tank = Mathf.Max(0f, _tank - Cost(f) * share * share); if (f.Rank == FeltRank.Faint) _faintAt = now; if (f.Rank == FeltRank.World) _worldAt = now; if (f.Rank >= FeltRank.Blast) _heavyUntil = now + T.HeavyQuiet;
            if (f.Strength >= T.Threshold) Haptics.Play(f.Kind, f.Strength * share); if (f.Shake >= T.Threshold) Haptics.Shake(f.Lane, f.Shake * share, f.Seconds);
        }
    }
}
