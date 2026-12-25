using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using T = Hardscope.ImpactTuning;

namespace Hardscope
{
    public class ImpactMixerTests
    {
        sealed class Hand : IHaptics
        {
            public readonly List<(float at, HapticKind kind, float strength)> Moments = new(); public readonly List<(float at, RumbleLane lane, float strength, float seconds)> Shakes = new(); public float Now;
            public bool Available => true; public float SincePulse => 9f; public void StopAll() { } public void Hold(RumbleLane lane, float level) => Assert.Fail("the impact module never holds a steady buzz");
            public void Play(HapticKind kind, float strength, WeaponDef gun) => Moments.Add((Now, kind, strength)); public void Shake(RumbleLane lane, float strength, float seconds) => Shakes.Add((Now, lane, strength, seconds));
        }
        sealed class Pad : ITrackpad
        {
            public bool Available => true; public bool Active => true; public TrackpadScheme Scheme => TrackpadScheme.TwoFinger; public Vector2 ConsumeLook(in LookContext c) => Vector2.zero;
            public bool AimHeld => false; public bool FireHeld => false; public bool FirePressed => false; public bool ZoomToggled => false; public void Haptic(HapticKind kind) { }
        }

        Hand _hand; ImpactMixer _mix; float _now; IHaptics _oldHand; ITrackpad _oldPad;
        [SetUp] public void Up() { _oldHand = Haptics.Current; _oldPad = Trackpad.Current; Haptics.Current = _hand = new Hand(); Trackpad.Current = new Pad(); _mix = new ImpactMixer(); _now = 100f; Step(0f); }
        [TearDown] public void Down() { Haptics.Current = _oldHand; Trackpad.Current = _oldPad; }
        void Step(float dt, bool open = true) { _now += dt; _hand.Now = _now; _mix.Tick(_now, open); }
        void Run(float seconds, bool open = true) { for (var t = 0f; t < seconds; t += 1f / 120f) Step(1f / 120f, open); }
        static Felt F(FeltRank rank, HapticKind kind = HapticKind.Tick, float strength = 0.5f, float shake = 0f, float seconds = 0f, bool always = false) => new() { Why = "test", Rank = rank, Kind = kind, Strength = strength, Lane = RumbleLane.World, Shake = shake, Seconds = seconds, Always = always };

        [Test] public void AHitIsFeltInTheSameTick() { _mix.Add(F(FeltRank.Hurt, HapticKind.Hurt), _now); Step(0f); Assert.AreEqual(1, _hand.Moments.Count); Assert.AreEqual(0.5f, _hand.Moments[0].strength, 1e-4f); }

        [Test] public void SomethingDelayedIsHeldUntilItIsDue()
        {
            _mix.Add(F(FeltRank.Blast, HapticKind.Explosion), _now, 0.3f); var from = _now; Run(0.29f); Assert.IsEmpty(_hand.Moments); Run(0.05f); Assert.AreEqual(0.3f, _hand.Moments[0].at - from, 0.012f);
        }

        [Test] public void EveryHitIsFeltEvenWhenTheBudgetIsGone()
        {
            for (var i = 0; i < 40; i++) { _mix.Add(F(FeltRank.Hurt, HapticKind.HurtHeavy, 1f, 1f, 0.5f), _now); Step(0.05f); }
            Assert.AreEqual(40, _hand.Moments.Count); foreach (var m in _hand.Moments) Assert.GreaterOrEqual(m.strength, T.LeastShare - 1e-4f); Assert.Less(_hand.Moments[39].strength, 1f);
        }

        [Test] public void VitalThingsAlwaysPlayInFull()
        {
            for (var i = 0; i < 10; i++) { _mix.Add(F(FeltRank.Blast, HapticKind.Explosion, 1f, 1f, 1f), _now); Step(0.05f); } _hand.Moments.Clear(); _hand.Shakes.Clear();
            _mix.Add(F(FeltRank.Vital, HapticKind.Explosion, 1f, 1f, 2.2f), _now); Step(0f); Assert.AreEqual(1f, _hand.Moments[0].strength); Assert.AreEqual(1f, _hand.Shakes[0].strength); Assert.AreEqual(0f, _mix.Left, 1e-4f, "but it uses up the budget");
        }

        [Test] public void TheLeastImportantGoesFirst()
        {
            var played = new Dictionary<FeltRank, int>(); _mix.Trace = (_, f, share) => { played.TryGetValue(f.Rank, out var n); if (share > 0f) played[f.Rank] = n + 1; };
            for (var i = 0; i < 30; i++) { foreach (var r in new[] { FeltRank.Faint, FeltRank.World, FeltRank.Blast }) { _mix.Add(F(r, HapticKind.Explosion, 0.7f, 0.5f, 0.5f), _now); Run(0.15f); } }
            played.TryGetValue(FeltRank.Faint, out var faint); played.TryGetValue(FeltRank.World, out var world); Assert.Greater(played[FeltRank.Blast], world); Assert.GreaterOrEqual(world, faint);
        }

        [Test] public void SpendingStaysWithinTheBudget()
        {
            var spent = 0f; _mix.Trace = (_, f, share) => spent += ImpactMixer.Cost(f) * share * share; const float seconds = 20f;
            for (var t = 0f; t < seconds; t += 0.05f) { _mix.Add(F(FeltRank.Blast, HapticKind.Explosion, 1f, 1f, 0.8f), _now); _mix.Add(F(FeltRank.World, HapticKind.Land, 0.6f, 0.6f, 0.3f), _now); _mix.Add(F(FeltRank.Faint, HapticKind.Tick, 0.3f), _now); Step(0.05f); }
            Assert.LessOrEqual(spent, T.Tank + T.Refill * (seconds + 0.1f)); Assert.Greater(spent, T.Refill * seconds * 0.5f);
        }

        [Test] public void OwnFireKeepsItsRoom()
        {
            // 780 rounds a minute, with bullets whipping past, the ground shaking and a medal on the way.
            var interval = 60f / 780f; var next = 0f; _mix.Add(F(FeltRank.Reward, HapticKind.Medal), _now); var from = _now;
            for (var t = 0f; t < 1f; t += 1f / 120f) { if (t >= next) { next += interval; _mix.OwnShot(0.5f, _now); } _mix.Add(F(FeltRank.Faint), _now); _mix.Add(F(FeltRank.World, HapticKind.Land, 0.6f), _now); Step(1f / 120f); }
            Assert.IsFalse(_hand.Moments.Exists(m => m.kind == HapticKind.Tick), "faint things are dropped"); foreach (var m in _hand.Moments) if (m.kind == HapticKind.Land) Assert.LessOrEqual(m.strength, 0.6f * T.WorldUnderFire + 1e-4f);
            var medal = _hand.Moments.Find(m => m.kind == HapticKind.Medal); Assert.AreEqual(T.LongestWait, medal.at - from, 0.05f, "a medal waits, but not for ever");
        }

        [Test] public void NothingWhileDeadExceptWhatAlwaysPlays()
        {
            _mix.Add(F(FeltRank.Blast, HapticKind.Explosion), _now, 0.2f); _mix.Add(F(FeltRank.Vital, HapticKind.Death, 1f, always: true), _now); Run(1f, false); Assert.AreEqual(1, _hand.Moments.Count); Assert.AreEqual(HapticKind.Death, _hand.Moments[0].kind);
            Run(1f); Assert.AreEqual(1, _hand.Moments.Count, "and what was waiting does not come back");
        }

        [Test] public void AFullQueueKeepsTheImportant()
        {
            for (var i = 0; i < 64; i++) _mix.Add(F(FeltRank.Faint), _now, 1f); _mix.Add(F(FeltRank.Hurt, HapticKind.Hurt), _now, 1f); _mix.Add(F(FeltRank.Faint), _now, 1f); Assert.AreEqual(64, _mix.Waiting); Run(1.1f); Assert.AreEqual(1, _hand.Moments.FindAll(m => m.kind == HapticKind.Hurt).Count);
        }

        [Test] public void BlastsFadeWithDistanceAndGrowWithSize()
        {
            var last = 2f; for (var d = 0f; d <= 40f; d += 2f) { var s = ImpactDirector.BlastAt(d, 7f); Assert.LessOrEqual(s, last); last = s; } Assert.AreEqual(1f, ImpactDirector.BlastAt(0f, 7f), 1e-4f); Assert.AreEqual(0f, ImpactDirector.BlastAt(36f, 7f), 1e-4f);
            Assert.Greater(ImpactDirector.BlastAt(20f, 9f), ImpactDirector.BlastAt(20f, 7f));
        }

        [Test] public void ShellsOfAStrikeAreFeltOneByOne()
        {
            // Seven on the player's head, as far apart as a mortar strike drops them: 0.35 to 0.7 s.
            var since = 99f; foreach (var gap in new[] { 0.5f, 0.35f, 0.7f, 0.4f, 0.35f, 0.6f, 0.35f }) { _mix.Add(F(FeltRank.Blast, HapticKind.Explosion, 0.8f, 0.6f, ImpactDirector.BlastShake(0.8f, since)), _now); Step(0f); Run(gap); since = gap; }
            Assert.AreEqual(7, _hand.Shakes.Count, "none is lost"); for (var i = 1; i < 6; i++) Assert.Less(_hand.Shakes[i].at + _hand.Shakes[i].seconds, _hand.Shakes[i + 1].at, $"shell {i + 1} is over before the next one lands");
            Assert.Greater(ImpactDirector.BlastShake(0.8f, 99f), 0.6f, "one on its own rings on");
        }

        [Test] public void MakesNoGarbage()
        {
            _hand.Moments.Capacity = _hand.Shakes.Capacity = 4096; void Busy() { for (var i = 0; i < 200; i++) { _mix.OwnShot(0.5f, _now); _mix.Add(F(FeltRank.Hurt, HapticKind.Hurt, 0.5f, 0.3f, 0.2f), _now); _mix.Add(F(FeltRank.World, HapticKind.Land, 0.4f, 0.4f, 0.2f), _now, 0.05f); _mix.Add(F(FeltRank.Faint), _now); Step(1f / 120f); } }
            Busy(); Assert.That(() => Busy(), Is.Not.AllocatingGCMemory());
        }

        [Test] public void EveryMomentOfTheWorldHasAFeel() { foreach (WorldMoment m in System.Enum.GetValues(typeof(WorldMoment))) if (m != WorldMoment.TrapEnd) { var (f, _) = T.Of(m); Assert.IsNotNull(f.Why, m.ToString()); Assert.Greater(f.Strength, 0f); } }
    }
}
