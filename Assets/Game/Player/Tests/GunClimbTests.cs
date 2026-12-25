using System;
using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What a burst does to the view, with a mouse and with a finger that has to press while it aims.</summary>
    public class GunClimbTests
    {
        public sealed class Gun { public string Name; public float Interval, Recovery; public Vector2[] Pattern; public override string ToString() => Name; }
        static Vector2 V(float x, float y) => new(x, y);
        static readonly Gun Carbine = new() { Name = "carbine", Interval = 60f / 780f, Recovery = 15f, Pattern = new[] { V(0, .46f), V(.02f, .44f), V(-.04f, .42f), V(.08f, .40f), V(.15f, .36f), V(.19f, .32f), V(.14f, .29f), V(.04f, .28f), V(-.10f, .27f), V(-.19f, .26f), V(-.22f, .25f), V(-.13f, .25f), V(.03f, .25f), V(.16f, .25f), V(.15f, .25f), V(-.02f, .25f), V(-.16f, .25f) } };
        static readonly Gun Heavy = new() { Name = "KR-74", Interval = 60f / 640f, Recovery = 13f, Pattern = new[] { V(.05f, .72f), V(-.08f, .68f), V(-.18f, .63f), V(-.26f, .57f), V(-.22f, .52f), V(-.06f, .48f), V(.14f, .45f), V(.30f, .42f), V(.36f, .40f), V(.28f, .38f), V(.10f, .38f), V(-.14f, .38f), V(-.28f, .38f), V(-.26f, .38f), V(-.06f, .38f), V(.20f, .38f), V(.26f, .38f) } };
        static readonly Gun[] Guns = { Carbine, Heavy };

        /// <summary>The view, as the player module puts it together.</summary>
        sealed class Eye
        {
            readonly GunClimb _climb = new(); Vector2 _aim; readonly int _help; readonly Gun _gun; readonly float _dt; public Eye(Gun gun, int help, float fps) { _gun = gun; _help = help; _dt = 1f / fps; }
            public Vector2 View => _aim + _climb.Now; public float Aim => _aim.y; public readonly Vector2[] Shots = new Vector2[64]; public float Lowest = 99f;
            /// <summary>Fires so many rounds and waits until all is quiet. pull: degrees per second at this time, counted from the first round.</summary>
            public Eye Burst(int rounds, Func<float, Vector2> pull = null, float after = 1f)
            {
                var next = 0f; var n = 0; var end = rounds * _gun.Interval + after;
                for (var frame = 0; frame * _dt < end; frame++)
                {
                    var t = frame * _dt;                     if (pull != null) _aim += _climb.Pull(pull(t) * _dt); _climb.Tick(_dt); if (n >= rounds) { Lowest = Mathf.Min(Lowest, View.y); if (t < next - 1e-5f) continue; }
                    if (n < rounds && t >= next - 1e-5f)
                    {
                        Shots[n] = View; var kick = _gun.Pattern[n < _gun.Pattern.Length ? n : _gun.Pattern.Length - 4 + (n - _gun.Pattern.Length) % 4];
                        if (_help > 0) _aim.y += _climb.Kick(kick, _gun.Recovery, _gun.Interval, n, GunClimb.Levels[_help]); else _climb.Kick(kick, _gun.Recovery, _gun.Interval * 1.25f); n++; next += _gun.Interval;
                    }
                }
                return this;
            }
        }

        [Test] public void WithoutHelpItClimbsByTheWholePattern([ValueSource(nameof(Guns))] Gun g)
        {
            var e = new Eye(g, 0, 240).Burst(12); var sum = 0f; for (var i = 0; i < 11; i++) sum += g.Pattern[i].y; Assert.AreEqual(sum, e.Shots[11].y, 0.05f); Assert.AreEqual(0f, e.View.magnitude, 0.01f, "and comes back");
        }
        [Test] public void TheFirstThreeRoundsGoAlmostToOneSpot([ValueSource(nameof(Guns))] Gun g, [Values(1, 2)] int help) { var e = new Eye(g, help, 120).Burst(3); Assert.Less(e.Shots[1].magnitude, 0.25f); Assert.Less(e.Shots[2].magnitude, 0.55f); }
        [Test] public void AfterThatItFindsALevel([ValueSource(nameof(Guns))] Gun g, [Values(1, 2)] int help)
        {
            var e = new Eye(g, help, 120).Burst(30); var free = new Eye(g, 0, 120).Burst(30); TestContext.Out.WriteLine($"{g} {help}: {e.Shots[5].y:0.00} {e.Shots[10].y:0.00} {e.Shots[20].y:0.00} {e.Shots[29].y:0.00}, without {free.Shots[20].y:0.00}");
            Assert.Less(e.Shots[29].y - e.Shots[12].y, 0.35f, "goes on climbing"); Assert.Less(e.Shots[20].y, free.Shots[20].y * 0.45f); Assert.Greater(e.Shots[20].y, 0.5f, "nothing left to pull"); Assert.AreEqual(0f, e.View.magnitude, 0.01f, "comes back");
        }
        [Test] public void EachGunKeepsItsOwn([Values(1, 2)] int help) => Assert.Greater(new Eye(Heavy, help, 120).Burst(20).Shots[19].y, new Eye(Carbine, help, 120).Burst(20).Shots[19].y * 1.25f);
        [Test] public void MoreHelpClimbsLess([ValueSource(nameof(Guns))] Gun g) => Assert.Less(new Eye(g, 2, 120).Burst(20).Shots[19].y, new Eye(g, 1, 120).Burst(20).Shots[19].y * 0.8f);
        [Test] public void AnyPictureRateIsTheSame([ValueSource(nameof(Guns))] Gun g, [Values(30, 60, 240)] int fps) { var a = new Eye(g, 1, 120).Burst(20); var b = new Eye(g, 1, fps).Burst(20); foreach (var n in new[] { 3, 10, 19 }) Assert.AreEqual(a.Shots[n].y, b.Shots[n].y, 0.16f, $"round {n}"); }

        /// <summary>Down at a steady rate, too early, too late, too much, in strokes: when the gun is quiet the view stands no lower than the finger had brought it, and never sinks below where the burst began unless the finger went there.</summary>
        [Test] public void WhatTheFingerHasPulledStaysPulled([ValueSource(nameof(Guns))] Gun g, [Values(0, 1, 2)] int help, [Values(0f, 0.12f, 0.5f)] float from, [Values(0.4f, 1f, 2.5f, 5f)] float rate, [Values(0.15f, 0.6f, 9f)] float time)
        {
            var shooting = 16 * g.Interval; var e = new Eye(g, help, 120); e.Burst(16, t => t >= from && t < Mathf.Min(from + time, shooting) ? V(0f, -rate) : Vector2.zero); var pulled = rate * Mathf.Clamp(shooting - from, 0f, time);
            var level = new Eye(g, help, 120).Burst(16).Shots[15].y; if (help == 0) return;   // the mouse keeps its old way: pulled too early, it dips
            Assert.GreaterOrEqual(e.Lowest, Mathf.Min(0f, level - pulled) - 0.12f, "dips below"); Assert.LessOrEqual(e.View.y, Mathf.Max(0f, 0.02f), "stays up although nobody asked");
        }
        [Test] public void PullingPaysForAGoodPlayer([ValueSource(nameof(Guns))] Gun g) { var still = 0f; var pulled = 0f; var a = new Eye(g, 1, 120).Burst(20); var b = new Eye(g, 1, 120).Burst(20, t => t is > 0.1f and < 0.6f ? V(0f, -a.Shots[19].y / 0.5f) : Vector2.zero); for (var n = 8; n < 20; n++) { still += a.Shots[n].y / 12f; pulled += Mathf.Abs(b.Shots[n].y) / 12f; } Assert.Less(pulled, still * 0.3f); }

        /// <summary>He runs up a stair and the crosshair stays on him with the climb's help: when the shooting stops it must not drop below him.</summary>
        [Test] public void FollowingATargetUpKeepsTheClimb([ValueSource(nameof(Guns))] Gun g, [Values(1, 2)] int help) { var shooting = 14 * g.Interval; var e = new Eye(g, help, 120); e.Burst(14, t => t < shooting ? V(0f, 1.2f) : Vector2.zero, 0f); var there = e.Shots[13].y; e = new Eye(g, help, 120).Burst(14, t => t < shooting ? V(0f, 1.2f) : Vector2.zero); Assert.Greater(e.View.y, there - 0.25f); }
    }
}
