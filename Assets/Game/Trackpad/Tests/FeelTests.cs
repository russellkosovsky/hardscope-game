using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What the feel is worth in numbers: a clumsy human on the synthetic pad, with and without each aid. The bounds keep later tuning honest.</summary>
    public class FeelTests
    {
        public struct Score { public float Hit, Seconds, Overshoot, Miss; public override string ToString() => $"hit {Hit * 100:0}%  time {Seconds * 1000:0} ms  overshoot {Overshoot:0.0} deg  median miss {Miss:0.00} deg"; }

        /// <summary>Quickscope: a man at 15 to 60 m comes up 5 to 25 degrees away; flick, second finger, press; the shot goes when the scope is accurate (0.24 s sights, 5x).</summary>
        public static Score Quickscope(int level, bool steady, int rounds = 400, bool snap = true, System.Action<AimTuning> tune = null, float strafe = 0f)
        {
            var b = new Bench(7) { Fps = 120 }; b.Hand.Noise = 0.02f; b.Aim.SteadyPress = steady; b.Aim.Ads = 0; tune?.Invoke(b.Aim.K); var man = new Marksman(b.Hand, b.Aim, 11) { Snap = snap }; var help = new AimHelp(); var r = new System.Random(5); var s = new Score(); var misses = new System.Collections.Generic.List<float>(); var dt = 1f / b.Fps; var hits = 0;
            for (var i = 0; i < rounds; i++)
            {
                b.Run(0.35); var d = Mathf.Lerp(15, 60, (float)r.NextDouble()); var at = new Vector2(Mathf.Lerp(5, 25, (float)r.NextDouble()) * (r.Next(2) * 2 - 1), Mathf.Lerp(-3, 3, (float)r.NextDouble())); var size = new Vector2(0.24f, 0.42f) / d * Mathf.Rad2Deg; var walk = strafe * (r.Next(2) * 2 - 1) / d * Mathf.Rad2Deg;
                var view = Vector2.zero; float ads = 0, zoom = 1; var start = b.Now; var far = 0f; var buffer = -1f; man.Begin(b.Now); var fired = false;
                while (!fired && b.Now - start < 3)
                {
                    at.x += walk * dt; man.Pace = new Vector2(walk, 0); man.Step(b.Now, at - view, size, zoom, ads); b.Hand.Advance(dt); b.Aim.Ads = ads; b.Aim.Scoped = ads > 0.7f; b.Aim.Begin(b.Now); b.Reader.Read(b.Now, 0); var look = b.Aim.End(dt) / zoom;
                    if (level > 0) look = help.Work(new AimHelp.Target { Off = at - view, Radius = Mathf.Atan2(0.28f, d) * Mathf.Rad2Deg, Drift = new Vector2(walk, 0) }, look, zoom, b.Aim.MovingSpeed, b.Aim.NewestTouch - b.Aim.LastMoved < 0.3, b.Aim.AimHeld, ads, dt, level); else help.Work(default, Vector2.zero, 1, 0, false, b.Aim.AimHeld, 0, dt, 0);
                    view += look; far = Mathf.Max(far, (view.x - at.x) * Mathf.Sign(at.x)); ads = Mathf.MoveTowards(ads, b.Aim.AimHeld || buffer > 0 ? 1 : 0, dt / 0.24f); zoom = Mathf.Lerp(1f, 5f, Mathf.SmoothStep(0, 1, ads));
                    if (b.Aim.FirePressed) buffer = 0.12f; if (buffer > 0) { if (ads >= 0.8f) fired = true; buffer -= dt; }
                }
                var e = at - view; if (fired && Mathf.Abs(e.x) < size.x && Mathf.Abs(e.y) < size.y) hits++; misses.Add(e.magnitude); s.Seconds += (float)(b.Now - start) / rounds; s.Overshoot += Mathf.Max(0, far) / rounds; while (!man.Idle && b.Now - start < 4) { man.Step(b.Now, e, size, zoom, ads); b.Frame(); } b.Hand.Release();
            }
            misses.Sort(); s.Miss = misses[misses.Count / 2]; s.Hit = hits / (float)rounds; return s;
        }

        [Test, Explicit] public void Report()
        {
            foreach (var steady in new[] { true, false }) for (var level = 0; level < 3; level += 1) Say($"quickscope, assist {level}, steady press {(steady ? "on " : "off")}", Quickscope(level, steady));
            foreach (var steady in new[] { true, false }) Say($"corrects first, assist 0, steady press {(steady ? "on " : "off")}", Quickscope(0, steady, 400, false));
            for (var level = 1; level < 3; level++) Say($"corrects first, assist {level}", Quickscope(level, true, 400, false)); for (var level = 0; level < 3; level++) Say($"quickscope on a man strafing at 4 m/s, assist {level}", Quickscope(level, true, 400, true, null, 4f));
        }
        /// <summary>How far the shot leaves the point the finger was resting on, in hip degrees.</summary>
        static float Kick(bool steady, bool pointer) { var sum = 0f; for (var s = 1; s <= 40; s++) { var b = new Bench(s, h => h.HasMultitouch = !pointer); b.Aim.SteadyPress = steady; var f = b.Hand.Land(new Vector2(78, 55)); b.Run(0.2); b.Swipe(f, new Vector2(2, 0), 0.1); b.Run(0.2); b.View = Vector2.zero; b.Hand.Press(f); b.Run(0.12); sum += b.ViewAtShot.magnitude / 40; } return sum; }
        [Test, Explicit] public void Press() { foreach (var pointer in new[] { false, true }) TestContext.Out.WriteLine($"press shift at the shot, {(pointer ? "pointer events" : "touches")}: steady on {Kick(true, pointer):0.000} deg, off {Kick(false, pointer):0.000} deg"); foreach (var mm in new[] { 20, 30, 40, 50, 65 }) { var b = new Bench(); var f = b.Hand.Land(new Vector2(30, 55)); b.Run(0.1); b.View = Vector2.zero; b.Swipe(f, new Vector2(mm, 0), 0.12 + mm * 0.0018); b.Run(0.1); TestContext.Out.WriteLine($"swipe {mm} mm in {120 + mm * 1.8f:0} ms turns {b.View.x:0} deg"); } }
        [Test] public void StandardHelpMakesQuickscopesLandButNotByItself() { var none = Quickscope(0, true, 120); var full = Quickscope(2, true, 120); Assert.Greater(full.Hit, none.Hit + 0.25f); Assert.Less(full.Hit, 0.92f); }
        static void Say(string what, Score s) => TestContext.Out.WriteLine($"{what}: {s}");
        [Test, Explicit] public void Tune()
        {
            foreach (var fast in new[] { 350f, 480f, 620f }) foreach (var slow in new[] { 15f, 30f }) Say($"full speed at {fast}, slow below {slow}, no help", Quickscope(0, true, 200, true, k => { k.FastSpeed = fast; k.SlowSpeed = slow; }));
        }
    }
}
