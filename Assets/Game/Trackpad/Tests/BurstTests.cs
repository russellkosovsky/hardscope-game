using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Bursts at a man who stands still, without a game: the duels' hands (measured on the owner) on the synthetic pad, through the aim engine, the aim help and the climb of the gun. A stand-in for a mouse player fires the same bursts.
    /// The same thing in the real game: scenario RecoilRange.
    /// </summary>
    public class BurstTests
    {
        public sealed class Gun { public string Name; public float Rpm, Recovery, Ads, Zoom; public float[] Damage; public Vector2 Noise; public Vector2[] Pattern; public float Interval => 60f / Rpm; public override string ToString() => Name; public float At(float d) { for (var i = 2; i < Damage.Length; i += 2) if (d <= Damage[i]) return Mathf.Lerp(Damage[i - 1], Damage[i + 1], Mathf.InverseLerp(Damage[i - 2], Damage[i], d)); return Damage[^1]; } }
        static Vector2 V(float x, float y) => new(x, y);
        // The numbers of WeaponTuning. Pattern and pace are what counts here; if they are tuned there, these may stay as they are.
        public static readonly Gun[] Guns =
        {
            new() { Name = "carbine", Rpm = 780, Recovery = 15, Ads = 0.21f, Zoom = 1.35f, Damage = new[] { 0, 28, 32, 28, 50, 22, 80, 19f }, Noise = V(.07f, .05f), Pattern = new[] { V(0, .46f), V(.02f, .44f), V(-.04f, .42f), V(.08f, .40f), V(.15f, .36f), V(.19f, .32f), V(.14f, .29f), V(.04f, .28f), V(-.10f, .27f), V(-.19f, .26f), V(-.22f, .25f), V(-.13f, .25f), V(.03f, .25f), V(.16f, .25f), V(.15f, .25f), V(-.02f, .25f), V(-.16f, .25f) } },
            new() { Name = "KR-74", Rpm = 640, Recovery = 13, Ads = 0.25f, Zoom = 1.25f, Damage = new[] { 0, 32, 55, 32, 75, 25, 110, 22f }, Noise = V(.1f, .07f), Pattern = new[] { V(.05f, .72f), V(-.08f, .68f), V(-.18f, .63f), V(-.26f, .57f), V(-.22f, .52f), V(-.06f, .48f), V(.14f, .45f), V(.30f, .42f), V(.36f, .40f), V(.28f, .38f), V(.10f, .38f), V(-.14f, .38f), V(-.28f, .38f), V(-.26f, .38f), V(-.06f, .38f), V(.20f, .38f), V(.26f, .38f) } },
            new() { Name = "SMG-45", Rpm = 720, Recovery = 16, Ads = 0.18f, Zoom = 1.2f, Damage = new[] { 0, 30, 12, 30, 24, 21, 45, 17f }, Noise = V(.08f, .05f), Pattern = new[] { V(0, .42f), V(-.05f, .40f), V(-.10f, .38f), V(-.08f, .35f), V(.04f, .32f), V(.14f, .30f), V(.18f, .29f), V(.10f, .28f), V(-.04f, .28f), V(-.15f, .28f), V(-.12f, .28f), V(.06f, .28f), V(.14f, .28f) } },
            new() { Name = "MX-9", Rpm = 950, Recovery = 17, Ads = 0.17f, Zoom = 1.25f, Damage = new[] { 0, 26, 10, 26, 18, 20.5f, 32, 15f }, Noise = V(.09f, .05f), Pattern = new[] { V(.02f, .34f), V(.07f, .32f), V(.11f, .30f), V(.13f, .27f), V(.10f, .25f), V(.03f, .24f), V(-.07f, .23f), V(-.15f, .22f), V(-.18f, .22f), V(-.13f, .22f), V(-.02f, .22f), V(.10f, .22f), V(.17f, .22f), V(.12f, .22f), V(-.04f, .22f), V(-.15f, .22f) } },
            new() { Name = "HMG-60", Rpm = 600, Recovery = 10, Ads = 0.37f, Zoom = 1.3f, Damage = new[] { 0, 34, 60, 34, 90, 27f }, Noise = V(.12f, .08f), Pattern = new[] { V(.05f, .68f), V(.10f, .56f), V(.14f, .46f), V(.10f, .38f), V(0, .32f), V(-.12f, .28f), V(-.20f, .26f), V(-.22f, .25f), V(-.14f, .24f), V(0, .24f), V(.15f, .24f), V(.23f, .24f), V(.20f, .24f), V(.08f, .24f), V(-.08f, .24f), V(-.20f, .24f), V(-.20f, .24f) } },
        };
        public sealed class Who { public string Name; public float React, See, Spread, Sideways, Clumsy, Tempo, Quick, Look, LookSpread, Learned; public bool Mouse; }
        /// <summary>The first two are the duels' "average" and "expert". The mouse players are a guess: as late to see, a finer hand, and they pull down steadily by the share of the climb they have learned.</summary>
        public static readonly Who Average = new() { Name = "average", React = 0.32f, See = 0.12f, Spread = 0.1f, Sideways = 0.05f, Clumsy = 0.32f, Tempo = 1.1f, Quick = 0.3f, Look = 2.3f, LookSpread = 0.85f },
            Good = new() { Name = "good", React = 0.24f, See = 0.1f, Spread = 0.07f, Sideways = 0.035f, Clumsy = 0.22f, Tempo = 0.9f, Quick = 0.35f, Look = 1f, LookSpread = 0.67f },
            Mouse = new() { Name = "mouse", React = 0.32f, See = 0.11f, Spread = 0.055f, Clumsy = 0.1f, Learned = 0.5f, Mouse = true }, GoodMouse = new() { Name = "good mouse", React = 0.24f, See = 0.11f, Spread = 0.035f, Clumsy = 0.06f, Learned = 0.75f, Mouse = true };

        public sealed class Score
        {
            public readonly int[] Hits = new int[3], Shots = new int[3]; public readonly List<float> High = new(), Kill = new(), Pull = new(); public int Bursts, First;
            public float Share => Hits.Sum() / (float)Mathf.Max(1, Shots.Sum()); string Part(int k) => $"{100f * Hits[k] / Mathf.Max(1, Shots[k]):0}"; static float Mid(List<float> l, float at = 0.5f) { if (l.Count == 0) return 0; l.Sort(); return l[Mathf.Min(l.Count - 1, (int)(l.Count * at))]; }
            public float PullMm => Mid(Pull); public float KillTime => Mid(Kill); public float Killed => First / (float)Mathf.Max(1, Bursts);
            public override string ToString() => $"{100 * Share,3:0} % hit (rounds 1-3 {Part(0)}, 4-8 {Part(1)}, 9- {Part(2)}), {High.Average():+0.00;-0.00} deg high, first round to kill {Mid(Kill):0.00} s, {100 * Killed:0} % of first bursts kill, finger pulls {Mid(Pull):0.0} / {Mid(Pull, 0.9f):0.0} mm";
        }

        /// <summary>One man at this distance, over and over: turn to him, sights up, bursts of 0.8 s until the magazine is nearly empty.</summary>
        public static Score Fire(Gun gun, Who who, float far, int help, int rounds = 60, int mag = 22, float fps = 60f, int seed = 5)
        {
            var b = new Bench(seed) { Fps = fps }; b.Hand.Noise = 0.02f; b.Aim.Ads = 0; var man = new Marksman(b.Hand, b.Aim, seed * 7 + 1); var r = new System.Random(seed); var s = new Score(); var dt = 1f / fps; var size = new Vector2(0.24f, 0.4f) / far * Mathf.Rad2Deg; var look0 = Mathf.Atan(0.35f / far) * Mathf.Rad2Deg;
            float Gauss() => (float)(Math.Sqrt(-2 * Math.Log(1 - r.NextDouble())) * Math.Cos(2 * Math.PI * r.NextDouble())); float Range(float a, float c) => Mathf.Lerp(a, c, (float)r.NextDouble());
            for (var i = 0; i < rounds; i++)
            {
                b.Run(0.4); var climb = new GunClimb(); var assist = new AimHelp(); var aim = Vector2.zero; var at = new Vector2(Range(5, 22) * (r.Next(2) * 2 - 1), -look0); float ads = 0, zoom = 1, t = 0, next = 0, last = -9, first = -1, dealt = 0, pull = 0; int fired = 0, n = 0; var kill = -1f; var held = false; var from = Vector2.zero; var finger = -1; var hand = who.Mouse ? new MouseHand(who, r, gun) : null; var busy = false; var since = 0f;
                while (fired < mag && t < 14f)
                {
                    t += dt; var view = aim + climb.Now; var off = at - view; Vector2 look; bool fire, raise;
                    if (hand != null) { look = hand.Step(t, dt, off, size, ads); fire = hand.Fire; raise = hand.Aim; }
                    else
                    {
                        if (!busy && t > since) { man.React = who.React; man.SeeDelay = who.See; man.Spread = who.Spread; man.Sideways = who.Sideways; man.Clumsy = who.Clumsy; man.Tempo = who.Tempo; man.Hold = 0.8f; man.Track = true; man.Snap = r.NextDouble() < who.Quick; man.ShotAfterAim = man.Snap ? Range(0.26f, 0.36f) : who.Look * Mathf.Exp(who.LookSpread * Gauss()); man.Begin(b.Now); busy = true; }
                        if (busy) { man.Step(b.Now, off, size, zoom, ads); if (man.Idle) { busy = false; since = t + 0.08f; } }
                        b.Hand.Advance(dt); b.Aim.Ads = ads; b.Aim.Begin(b.Now); b.Reader.Read(b.Now, 0); look = b.Aim.End(dt) / zoom; look = assist.Work(new AimHelp.Target { Off = off, Radius = Mathf.Atan2(0.28f, far) * Mathf.Rad2Deg }, look, zoom, b.Aim.MovingSpeed, b.Aim.NewestTouch - b.Aim.LastMoved < 0.3, b.Aim.AimHeld, ads, dt, 2, FreePull ? climb.Left : Vector2.zero);
                        fire = b.Aim.FireHeld; raise = b.Aim.AimHeld; if (man.Finger >= 0 && b.Hand.Down(man.Finger)) { var now = b.Hand.At(man.Finger); if (fire && held && finger == man.Finger) pull += Mathf.Max(0, from.y - now.y); from = now; finger = man.Finger; } if (held && !fire) { s.Pull.Add(pull); pull = 0; } held = fire;
                    }
                    aim += climb.Pull(look); climb.Tick(dt); ads = Mathf.MoveTowards(ads, raise ? 1 : 0, dt / (raise ? gun.Ads : 0.17f)); zoom = Mathf.Lerp(1f, gun.Zoom, Mathf.SmoothStep(0, 1, ads)); if (!fire || t < next) continue;
                    if (t - last > Mathf.Max(0.22f, gun.Interval * 1.6f)) n = 0; if (first < 0) first = t; next = Mathf.Max(next, t - dt) + gun.Interval; last = t; fired++;
                    var d = at - aim - climb.Now; var x = d.x * Mathf.Deg2Rad * far; var y = 1.65f - 0.35f - d.y * Mathf.Deg2Rad * far; var hit = Mathf.Abs(x) < (y < 0.9f ? 0.2f : 0.24f) && y is > 0f and < 1.54f || new Vector2(x, y - 1.68f).magnitude < 0.14f; var part = n < 3 ? 0 : n < 8 ? 1 : 2; s.Shots[part]++; s.High.Add(-d.y);
                    if (hit) { s.Hits[part]++; dealt += gun.At(far) * (y > 1.54f ? 1.4f : 1f); if (dealt >= 100f && kill < 0) { kill = t - first; s.Kill.Add(kill); if (kill < 0.85f) s.First++; } }
                    var kick = gun.Pattern[n < gun.Pattern.Length ? n : gun.Pattern.Length - 4 + (n - gun.Pattern.Length) % 4] + new Vector2(Range(-1, 1) * gun.Noise.x, Range(-1, 1) * gun.Noise.y); kick *= Mathf.Lerp(0.8f, 1f, ads);
                    if (help > 0 && hand == null) aim.y += climb.Kick(kick, gun.Recovery, gun.Interval, n, GunClimb.Levels[help]); else climb.Kick(kick, gun.Recovery, gun.Interval * 1.25f); n++;
                }
                s.Bursts++; b.Hand.LiftAll();
            }
            return s;
        }

        sealed class MouseHand
        {
            readonly Who _w; readonly System.Random _r; readonly float _down; readonly Queue<(float at, Vector2 off)> _path = new(); Vector2 _seen = new(99, 99), _by, _done; float _from, _to, _next, _pressed = -1; bool _busy; public bool Aim, Fire;
            public MouseHand(Who w, System.Random r, Gun g) { _w = w; _r = r; _next = w.React; _down = w.Learned * g.Pattern.Take(10).Sum(p => p.y) / (10 * g.Interval); }
            float Gauss() => (float)(Math.Sqrt(-2 * Math.Log(1 - _r.NextDouble())) * Math.Cos(2 * Math.PI * _r.NextDouble()));
            public Vector2 Step(float now, float dt, Vector2 off, Vector2 size, float ads)
            {
                _path.Enqueue((now, off)); while (_path.Count > 1 && _path.Peek().at <= now - _w.See) _seen = _path.Dequeue().off; var on = Mathf.Abs(_seen.x) < size.x * 0.8f && Mathf.Abs(_seen.y) < size.y * 0.8f; var move = Vector2.zero;
                if (_busy) { var u = Mathf.Clamp01((now - _from) / (_to - _from)); var s = _by * (u * u * u * (10 - 15 * u + 6 * u * u)); move += s - _done; _done = s; if (u >= 1f) { _busy = false; _next = now + _w.See + 0.02f; } }
                else if (now >= _next && !on) { _by = _seen * (1f + _w.Spread * Gauss()) + new Vector2(-_seen.y, _seen.x) * (0.5f * _w.Spread * Gauss()) + new Vector2(Gauss(), Gauss()) * _w.Clumsy; _done = Vector2.zero; _from = now; _to = now + 0.09f + 0.03f * Mathf.Sqrt(_seen.magnitude); _busy = Aim = true; }
                if (Aim && !Fire && _pressed < 0 && !_busy && now >= _next && on && ads >= 0.8f) { Fire = true; _pressed = now; }
                if (Fire) { move.y -= _down * dt; if (now > _pressed + 0.8f) { Fire = Aim = false; _next = now + _w.React; } } else if (_pressed >= 0 && now >= _next) { _pressed = -1; Aim = true; }
                return move;
            }
        }

        /// <summary>The aim help lets the finger pull against the climb unslowed. Off: as it was before.</summary>
        public static bool FreePull = true; static readonly float[] Far = { 10f, 20f, 35f };
        [Test] public void WithHelpAFingerHitsAboutAsMuchAsAMouse([ValueSource(nameof(Guns))] Gun g)
        {
            var off = Fire(g, Average, 20f, 0, 40); var on = Fire(g, Average, 20f, 1, 40); var mouse = Fire(g, Mouse, 20f, 0, 40); TestContext.Out.WriteLine($"{g} at 20 m: finger {off.Share:P0}, with help {on.Share:P0}, mouse {mouse.Share:P0}");
            Assert.Greater(on.Share, off.Share + 0.1f); Assert.AreEqual(mouse.Share, on.Share, 0.25f); Assert.LessOrEqual(on.PullMm, off.PullMm * 0.8f, "millimetres a pressed finger has to pull");
        }
        [Test] public void AGoodHandStillHitsMore([ValueSource(nameof(Guns))] Gun g) => Assert.Greater(Fire(g, Good, 35f, 1, 60).Share, Fire(g, Average, 35f, 1, 60).Share + 0.03f);

        /// <summary>Share of hits at 10, 20 and 35 m for every gun, hand and strength. Help 0 is the game as it was before there was any.</summary>
        [Test, Explicit] public void Report()
        {
            foreach (var g in Guns) foreach (var who in new[] { Average, Good, Mouse, GoodMouse }) foreach (var help in who.Mouse ? new[] { 0 } : new[] { 0, 1, 2 }) TestContext.Out.WriteLine($"{g} {who.Name,-10} help {help}: {string.Join("   ", Far.Select(d => { FreePull = help > 0; var s = Fire(g, who, d, help, 80); FreePull = true; return $"{100 * s.Share,3:0} % hit, 9th on {100f * s.Hits[2] / Mathf.Max(1, s.Shots[2]),3:0} %, 1st burst kills {100 * s.Killed,3:0} %, pull {s.PullMm:0.0} mm"; }))}");
        }
    }
}
