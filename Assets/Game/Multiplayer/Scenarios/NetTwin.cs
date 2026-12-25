using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A bot of a real match and, a step beside it, its twin: a NetActor that knows it only through a made-up bad network. Measures how far the twin is from where the bot was at the moment it shows, its largest step
    /// between two frames, how far head and hand are off, and how much its feet slide; and takes pictures of the two. -hsNetLag, -hsNetJitter (milliseconds), -hsNetLoss (percent), -hsNetJam 200 (a hole of so many milliseconds every five seconds), -hsNetForce 1 (climbs and stabs by turns, for the pictures).
    /// </summary>
    public class NetTwin : BotsTdm
    {
        struct Parcel { public double Due, Stamp; public int What; public byte[] Data; public int Length; public ActEvent Act; public WeaponDef Gun; }
        struct Was { public double T; public Vector3 At, Head, Hand; public bool Alive; }
        static float Num(string key, float fallback) => float.Parse(ScenarioRunner.Arg(key, fallback.ToString(System.Globalization.CultureInfo.InvariantCulture)), System.Globalization.CultureInfo.InvariantCulture);
        public override MatchConfig Config { get { var c = base.Config; c.scene = ScenarioRunner.Arg("-hsMap", "MP_Drydock"); c.seed = 5; c.scoreLimit = 500; return c; } }

        BotActor _bot; NetActor _twin; readonly PoseClock _clock = new(); readonly PoseBuffer _way = new(); readonly List<Parcel> _air = new(); readonly NetWriter _w = new(); readonly NetReader _r = new(); readonly System.Random _dice = new(11);
        double _now, _next, _lastSure; float _lag, _jitter, _loss, _jam; WeaponDef _told; static readonly Vector3 Beside = new(1.3f, 0f, 0f);

        public override IEnumerator Run(ScenarioRunner t)
        {
            _lag = Num("-hsNetLag", 6) / 2000f; _jitter = Num("-hsNetJitter", 15) / 1000f; _loss = Num("-hsNetLoss", 2) / 100f; _jam = Num("-hsNetJam", 0) / 1000f;
            yield return t.Until(() => Match.Current is { Phase: MatchPhase.Playing }, 60, "match is running"); if (BotWorld.Instance.Bots.Count == 0) yield break;
            foreach (var b in BotWorld.Instance.Bots) if (b.IsAlive && (!_bot || b.Loadout.primary is "carbine" or "ak")) _bot = b;
            var bots = BotWorld.Instance.Bots; var pick = (int)Num("-hsNetBot", -1); if (pick >= 0) { yield return t.Until(() => bots[pick % bots.Count].IsAlive, 10, "the bot is there"); _bot = bots[pick % bots.Count]; }
            _twin = NetActor.Create("Twin", _bot.Team, false, _bot.Persona.Skin, null); Actor.All.Remove(_twin); var cam = new GameObject("TwinCamera").AddComponent<Camera>(); cam.fieldOfView = 38f; cam.enabled = false; cam.nearClipPlane = 0.05f;
            _force = Num("-hsNetForce", 0) > 0; GameEvents.Acted += OnAct; GameEvents.ShotFired += OnShot; var past = new List<Was>(); var alive = false; var lives = 0; var end = Time.time + t.Seconds; var pictures = 0; var nextPicture = 0f; string want = null; var at = 0f; var shown = false; Was old = default;
            float sum = 0, worst = 0, head = 0, headWorst = 0, hand = 0, step = 0, own = 0, turn = 0, slide = 0, ownSlide = 0, delay = 0; int n = 0, steps = 0; var acts = new int[4]; _acts = acts; Vector3 twinWas = default, botWas = default, aimWas = default; var bodies = new Feet[2];
            while (Time.time < end)
            {
                yield return new WaitForEndOfFrameOrNext(); var dt = Time.deltaTime; if (dt <= 0f) continue; _now += dt;
                // The bot's Mac: after everything has moved.
                if (_bot.IsAlive != alive) { alive = _bot.IsAlive; if (alive) { lives++; _told = null; Send(new Parcel { What = 2, Gun = null }); } else Send(new Parcel { What = 3 }); }
                if (alive)
                {
                    if (_bot.CurrentWeapon != _told) { _told = _bot.CurrentWeapon; Send(new Parcel { What = 4, Gun = _told }); }
                    if (_now >= _next - 0.004) { _next = Math.Max(_next + NetPoses.Every, _now - NetPoses.Every); if (_dice.NextDouble() >= _loss) { var p = NetPoses.Read(_bot); p.At += Beside; NetPoses.Write(_w.Clear(), p); var d = new byte[_w.Length]; Array.Copy(_w.Buffer, d, d.Length); Send(new Parcel { What = 0, Data = d, Length = d.Length }, true); } }
                }
                past.Add(new Was { T = _now, At = _bot.transform.position, Head = _bot.Body ? _bot.Body.Head.position : default, Hand = _bot.Body && _bot.Body.Muzzle ? _bot.Body.Muzzle.position : default, Alive = alive }); if (past.Count > 240) past.RemoveAt(0);

                // What the twin looked like in the frame that has just been drawn, against the bot at that moment.
                if (shown && _twin.IsAlive && Find(past, _seen, out old))
                {
                    var off = (_twin.transform.position - Beside - old.At).magnitude; sum += off; worst = Mathf.Max(worst, off); n++; var h = (_twin.Body.Head.position - Beside - old.Head).magnitude; head += h; headWorst = Mathf.Max(headWorst, h); if (_twin.Body.Muzzle) hand += (_twin.Body.Muzzle.position - Beside - old.Hand).magnitude; delay += (float)(_now - _seen);
                    if (_was) { step = Mathf.Max(step, (_twin.transform.position - twinWas).magnitude); turn = Mathf.Max(turn, Vector3.Angle(aimWas, _twin.AimDirection)); if (alive && (_bot.transform.position - botWas).magnitude < 2f) own = Mathf.Max(own, (_bot.transform.position - botWas).magnitude); steps++; }
                    if (alive && _bot.Body) { bodies[0] ??= new Feet(); bodies[1] ??= new Feet(); ownSlide += bodies[0].Slide(_bot, dt); slide += bodies[1].Slide(_twin, dt); }
                    twinWas = _twin.transform.position; botWas = _bot.transform.position; aimWas = _twin.AimDirection; _was = true;
                }
                else _was = false;

                // Pictures at moments worth a look.
                if (_event is "climb" or "melee") { want = null; nextPicture = 0f; } if (want == null && pictures < 12 && Time.time > nextPicture && alive && _twin.IsAlive) { want = _event ?? (_bot.IsSliding ? "slide" : !_bot.IsGrounded ? "air" : _bot.IsSprinting ? "sprint" : _bot.Stance == Stance.Crouch ? "crouch" : _bot.Velocity.sqrMagnitude > 16f ? "run" : null); at = Time.time + (_event != null ? _eventIn : 0.02f); _event = null; }
                if (want != null && Time.time >= at) { if (alive && _twin.IsAlive && View(cam)) { t.Shot($"{pictures++:00}_{want}", cam, 1100, 800); nextPicture = Time.time + 2.5f; } want = null; }

                if (_force) Force();
                // The other Mac: what has come in, then the frame.
                for (var i = 0; i < _air.Count; i++) if (_air[i].Due <= _now) { var p = _air[i]; _air.RemoveAt(i--); Got(p); }
                for (var i = 0; i < _climbs.Count; i++) if (_clock.Shown >= _climbs[i].Stamp) { _twin.Show(_climbs[i].Act); _climbs.RemoveAt(i--); }
                _clock.Step(_now + dt, dt); shown = _twin.IsAlive && _clock.Runs && _way.Show(_clock.Shown, dt, _clock.Rate, out _pose); if (shown) { _twin.Place(_pose); _seen = _clock.Shown; }
            }
            GameEvents.Acted -= OnAct; GameEvents.ShotFired -= OnShot; n = Mathf.Max(1, n);
            t.Log($"TWIN lag {_lag * 2000:0} jitter {_jitter * 1000:0} loss {_loss * 100:0.0} jam {_jam * 1000:0}: {n} frames, {lives} lives, acts R{acts[0]} M{acts[1]} T{acts[2]} C{acts[3]}, shots {_shots}; delay {_clock.Delay * 1000:0} ms, shown {delay / n * 1000:0} ms late");
            t.Log($"TWIN place mean {sum / n * 100:0.00} cm, worst {worst * 100:0.0} cm; head mean {head / n * 100:0.0} cm, worst {headWorst * 100:0} cm; muzzle mean {hand / n * 100:0.0} cm; largest step {step * 100:0.0} cm (the bot's own {own * 100:0.0}); largest turn {turn:0} degrees a frame; feet slide {slide / n * 100:0.0} cm/s (the bot's own {ownSlide / n * 100:0.0})");
            foreach (var (k, c) in _tally) t.Log($"TWIN bot {k.Item1}: {k.Item2} {c}");
            t.Expect(n > 600, "the twin was seen long enough"); t.Expect(sum / n < 0.02f, "mean error under 2 cm"); if (_jam <= 0f) { t.Expect(worst < 0.5f, "worst error under half a metre"); t.Expect(step < own * 1.6f + 0.03f, "no larger steps than the bot takes itself"); } t.Expect(_clock.Delay <= PoseClock.Most, "delay within bounds"); t.Expect(slide < ownSlide * 1.35f + n * 0.02f, "feet slide no more than the bot's own");
        }
        /// <summary>Behind LateUpdate would be right; a coroutine runs after Update and before LateUpdate, for both bodies alike. One frame then lies between the pose of the roots and that of the bones, on both sides.</summary>
        sealed class WaitForEndOfFrameOrNext : CustomYieldInstruction { bool _once; public override bool keepWaiting { get { if (_once) return false; _once = true; return true; } } }
        /// <summary>Who climbs and stabs in this match, to choose with -hsNetBot.</summary>
        readonly Dictionary<(int, BodyAct), int> _tally = new(); bool _was; double _seen; NetActor.Pose _pose; int _shots; int[] _acts; string _event; float _eventIn; readonly List<Parcel> _climbs = new();

        bool _force; float _forceAt; int _forced; bool _placed; NavLinks.Link _ledge;
        /// <summary>Puts him in front of a ledge and makes him go up, then has him stab.</summary>
        void Force()
        {
            if (!_bot.IsAlive || Time.time < _forceAt) return; _bot.Invulnerable = true;
            if (_forced % 3 == 2) { _bot.Gun.Melee(Time.time); _forced++; _forceAt = Time.time + 3f; return; }
            if (!_placed)
            {
                var fit = NavLinks.All.FindAll(l => l.To.y - l.From.y > 0.8f && Mathf.Abs(l.To.x - l.From.x) < 0.35f * Mathf.Abs(l.To.z - l.From.z)); if (fit.Count == 0) { _forced = 2; return; } _ledge = fit[_forced * 5 % fit.Count]; _bot.Motor.Place(_ledge.From); _bot.Aim.Reset(_ledge.To.z > _ledge.From.z ? 0f : 180f); _placed = true; _forceAt = Time.time + 0.25f; return;
            }
            typeof(BotMotor).GetMethod("BeginLink", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(_bot.Motor, new object[] { _ledge.To, true }); _placed = false; _forced++; _forceAt = Time.time + 3f;
        }

        static bool Find(List<Was> l, double t, out Was o) { o = default; for (var i = l.Count - 1; i > 0; i--) if (l[i - 1].T <= t && l[i].T >= t) { var a = l[i - 1]; var b = l[i]; if (!a.Alive || !b.Alive || (a.At - b.At).sqrMagnitude > 9f) return false; var k = (float)((t - a.T) / (b.T - a.T)); o = new Was { At = Vector3.Lerp(a.At, b.At, k), Head = Vector3.Lerp(a.Head, b.Head, k), Hand = Vector3.Lerp(a.Hand, b.Hand, k), Alive = true }; return true; } return false; }

        /// <summary>The slower of the two feet, while he runs on the ground: a planted foot stands still.</summary>
        sealed class Feet
        {
            Transform _l, _r; SoldierVisual _of; Vector3 _a, _b;
            public float Slide(Actor a, float dt)
            {
                var body = a.GetComponentInChildren<SoldierVisual>(); if (!body) return 0f; var fresh = body != _of; if (fresh) { _of = body; foreach (var x in body.GetComponentsInChildren<Transform>()) { if (x.name.EndsWith("LeftFoot") || x.name.EndsWith("L_Foot") || x.name.EndsWith("foot_l")) _l = x; if (x.name.EndsWith("RightFoot") || x.name.EndsWith("R_Foot") || x.name.EndsWith("foot_r")) _r = x; } }
                if (!_l || !_r) return 0f; var l = _l.position - _a; var r = _r.position - _b; _a = _l.position; _b = _r.position; if (fresh || !a.IsGrounded || a.IsSliding || a.Velocity.sqrMagnitude < 4f) return 0f; l.y = r.y = 0f; var m = Mathf.Min(l.magnitude, r.magnitude) / dt; return m > 20f ? 0f : m;
            }
        }

        bool View(Camera cam)
        {
            var mid = (_bot.transform.position + _twin.transform.position) / 2f + Vector3.up * 1f;
            foreach (var way in new[] { new Vector3(0, 0.25f, 1), new Vector3(0, 0.25f, -1), new Vector3(0, 0.8f, 1), new Vector3(0, 0.8f, -1) }) { var d = way.normalized; if (Physics.SphereCast(mid, 0.3f, d, out _, 4.6f, Layers.SightMask, QueryTriggerInteraction.Ignore)) continue; cam.transform.position = mid + d * 4.4f; cam.transform.LookAt(mid); return true; }
            return false;
        }

        void Send(Parcel p, bool loose = false)
        {
            p.Stamp = _now; p.Due = _now + _lag + _jitter * _dice.NextDouble(); if (_jam > 0f && _now % 5.0 > 5.0 - _jam) p.Due = Math.Max(p.Due, Math.Ceiling(_now / 5.0) * 5.0 + 0.002); if (!loose) { if (_dice.NextDouble() < _loss) p.Due += 0.03; p.Due = _lastSure = Math.Max(p.Due, _lastSure); } _air.Add(p); if (loose && _dice.NextDouble() < 0.02) { p.Due += 0.01; _air.Add(p); }
        }
        void OnAct(ActEvent e) { if (e.Act is BodyAct.Climb or BodyAct.Melee) { var k = (BotWorld.Instance.Bots.IndexOf(e.Actor as BotActor), e.Act); _tally.TryGetValue(k, out var c); _tally[k] = c + 1; } if (e.Actor != _bot) return; _acts[(int)e.Act]++; if (e.Act == BodyAct.Climb) { e.From += Beside; e.To += Beside; } Send(new Parcel { What = 1, Act = e }); _event = e.Act.ToString().ToLowerInvariant(); _eventIn = e.Act switch { BodyAct.Reload => 0.7f, BodyAct.Climb => 0.25f, BodyAct.Throw => 0.45f, _ => 0.22f }; }
        void OnShot(ShotEvent e) { if (e.Shooter != _bot) return; _shots++; Send(new Parcel { What = 5, Gun = e.Weapon }); if (_event == null) { _event = "fire"; _eventIn = 0.08f; } }
        void Got(in Parcel p)
        {
            switch (p.What)
            {
                case 0: if (NetPoses.Read(_r.Set(p.Data, 0, p.Length), out var pose)) { _clock.Heard(p.Stamp, _now); _way.Add(p.Stamp, pose); } break;
                case 1: if (p.Act.Act == BodyAct.Climb) _climbs.Add(p); else _twin.Show(p.Act); break;
                case 2: _twin.Spawn(_bot.transform.position + Beside, _bot.transform.eulerAngles.y, _bot.Loadout, 0f); _way.Begin(_twin.transform.position, _now, true); break;
                case 3: _twin.Despawn(); _climbs.Clear(); break;
                case 4: if (_twin.IsAlive) _twin.Hold(p.Gun); break;
                case 5: if (_twin.IsAlive) _twin.ShowShot(p.Gun); break;
            }
        }
    }
}
