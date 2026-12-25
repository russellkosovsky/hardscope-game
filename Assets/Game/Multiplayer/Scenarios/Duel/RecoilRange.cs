using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// What a burst does to the aim, in two parts (-hsPart free,hands), with the trackpad's recoil help off, normal and strong (-hsHelp 0,1,2; off is also what a mouse gets). "free": the gun is held and nobody pulls. Where does the next round go, what comes back by itself, and how far does the sight jump about before the eye?
    /// "hands": the duel's hands on the real trackpad code, and a stand-in for a mouse player, fire bursts at a man who stands still at 10, 20 and 35 m.
    /// </summary>
    public class RecoilRange : Scenario
    {
        public override string Scene => "Dev_Range";
        static readonly Vector3 Stand = new(0, 0, -4); static WaitForSeconds W(float s) => new(s); static string Arg(string key, string or) => ScenarioRunner.Arg(key, or);
        ScenarioRunner _t; PlayerActor _p; ScriptedInput _h; public string Parts = Arg("-hsPart", "free,hands"), Helps = Arg("-hsHelp", "0,1");

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; var data = GameSettings.Data; data.trackpadScheme = TrackpadScheme.TwoFinger; data.trackpadAssist = 2; data.autoSprint = false; GameSettings.Save(); UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            _p = ScriptedInput.Enter(out _h, Stand, 0); var parts = Parts; var guns = Arg("-hsGuns", "carbine,ak,smg45,smg9,lmg").Split(',');
            var helps = Helps.Split(',').Select(int.Parse).ToArray(); var was = data.trackpadRecoil;
            foreach (var help in helps)
            {
                data.trackpadRecoil = help; if (parts.Contains("free")) foreach (var g in guns) yield return Free(g, help);
                if (parts.Contains("hands")) foreach (var g in guns) foreach (var who in Arg("-hsHands", "average,expert,mouse,good mouse").Split(',')) if (help == helps[0] || !who.Contains("mouse")) foreach (var d in new[] { 10f, 20f, 35f }) yield return Hands(g, who, d, help);
            }
            data.trackpadRecoil = was;
        }

        static Vector2 Angles(Vector3 v) => new(Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, Mathf.Asin(Mathf.Clamp(v.normalized.y, -1f, 1f)) * Mathf.Rad2Deg);
        static float At(List<float> l, float share) { if (l.Count == 0) return 0; l.Sort(); return l[Mathf.Min(l.Count - 1, (int)(l.Count * share))]; }
        IEnumerator Take(string gun) { _h.Rest(); _p.Spawn(Stand, 0, new Loadout { primary = gun, secondary = "p9" }); ScriptedInput.Blind(_p); yield return W(_p.CurrentWeapon.drawTime + 0.3f); }

        // ------------------------------------------------------------ nobody pulls
        const int Runs = 8, Rounds = 21; const float Circle = 0.25f, Bead = 0.12f;   // half a head at 25 m; the red dot itself
        IEnumerator Free(string gun, int help)
        {
            _h.Touch = help > 0;             var at = new Vector2[Rounds]; var side = new float[Rounds]; var wide = 0f; List<float> bead = new(), house = new(), size = new(), back = new(), left = new(); int inside = 0, onDot = 0, frames = 0;
            for (var run = 0; run < Runs; run++)
            {
                yield return Take(gun); Random.InitState(100 + run); _h.Ads = true; yield return W(_p.CurrentWeapon.adsInTime + 0.5f);
                var from = Angles(_p.View.Forward); var (rest, front, near) = Sight(); var n = 0; void OnShot(ShotEvent e) { if (n >= Rounds) return; var o = Angles(_p.View.Forward) - from; at[n] += o / Runs; side[n] += Mathf.Abs(o.x) / Runs; wide = Mathf.Max(wide, Mathf.Abs(o.x)); n++; }
                GameEvents.ShotFired += OnShot; _h.Fire = true;
                while (n < Rounds) { yield return null; if (n == 0) continue; var (s, f, z) = Sight(); frames++; if (f.magnitude < Circle) inside++; if (f.magnitude < Bead) onDot++; bead.Add(f.magnitude); house.Add((s - rest).magnitude); size.Add(near / z - 1f); }
                _h.Fire = false; GameEvents.ShotFired -= OnShot; var stop = Time.time; var last = stop; while (Time.time < stop + 1.5f) { yield return null; if ((Angles(_p.View.Forward) - from).magnitude > 0.1f) last = Time.time; } back.Add(last - stop); left.Add((Angles(_p.View.Forward) - from).y);
            }
            _h.Touch = false; _t.Log($"FREE {gun}, help {help}: climb after 1/2/3 rounds {at[1].y:0.00} / {at[2].y:0.00} / {at[3].y:0.00}, after 5/10/20 {at[5].y:0.00} / {at[10].y:0.00} / {at[20].y:0.00} deg, to the side {side[5]:0.00} / {side[10]:0.00} / {side[20]:0.00} (at most {wide:0.00}); back within 0.1 deg {At(back, 0.5f):0.00} s after the last round, {At(left, 0.5f):0.00} deg stay");
            _t.Log($"  sight: beads off the point of aim by {At(bead, 0.5f):0.00} / {At(bead, 0.9f):0.00} / {At(bead, 1f):0.00} deg (half, nine tenths, most), inside {Bead} deg in {onDot / (float)frames:P0} and {Circle} deg in {inside / (float)frames:P0} of {frames} pictures; housing jumps {At(house, 0.5f):0.00} / {At(house, 0.9f):0.00} / {At(house, 1f):0.00} deg, comes nearer by {At(size, 0.5f):P0} / {At(size, 0.9f):P0}");
        }
        /// <summary>As the eye sees it, in degrees of the world behind it, from the middle of the view, where the rounds go: the rear sight or glass, and the front end of the sight line half a metre ahead. Then how far the sight is from the eye.</summary>
        (Vector2 rear, Vector2 front, float away) Sight()
        {
            var cam = _p.View.Gun; var s = _p.GunView.Rig.sight; var k = Mathf.Tan(_p.View.World.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Vector2 On(Vector3 p) { var l = cam.transform.InverseTransformPoint(p); return new Vector2(l.x, l.y) * (k / l.z * Mathf.Rad2Deg); }
            return (On(s.position), On(s.position + s.forward * 0.5f), cam.transform.InverseTransformPoint(s.position).z);
        }

        // ------------------------------------------------------------ somebody does
        const int Trials = 14, Mag = 22;
        DuelHand _pad;
        IEnumerator Hands(string gun, string who, float far, int help)
        {
            var mouse = who.Contains("mouse"); var foe = Dummy.Place(Stand + Vector3.forward * far, 1e6f); var def = WeaponCatalog.Get(gun); Random.InitState(7);
            if (!_pad) { var d = HandDriver.Attach(5); d.enabled = false; _pad = d.gameObject.AddComponent<DuelHand>(); _pad.Hand = d.Hand; Haptics.Current = new HapticTape(); }
            var hits = new int[3]; var shots = new int[3]; var high = new List<float>(); var kill = new List<float>(); var hit = false; var dealt = 0f; var burst = 0; float last = -9f, first = -1f, dead = -1f; int fired = 0, killed = 0; var pulls = new List<float>(); var pull = 0f; var held = false; var at = Vector2.zero;
            void OnHit(DamageEvent e) { if (e.Victim != foe) return; hit = true; dealt += e.Info.Amount; if (dead < 0f && dealt >= 100f) dead = Time.time; }
            void OnShot(ShotEvent e)
            {
                if (e.Shooter != _p) return; if (Time.time - last > 0.2f) burst = 0; last = Time.time; if (first < 0f) first = Time.time; var k = burst < 3 ? 0 : burst < 8 ? 1 : 2; shots[k]++; if (hit) hits[k]++; hit = false; burst++; fired++;
                high.Add(Angles(e.Direction).y - Angles(foe.EyePosition + Vector3.down * 0.35f - e.Origin).y);
            }
            GameEvents.ActorDamaged += OnHit; GameEvents.ShotFired += OnShot;
            for (var n = 0; n < Trials; n++)
            {
                _h.Rest(); _pad.Rest(); var yaw = Random.Range(5f, 22f) * (n % 2 == 0 ? 1 : -1); _p.Spawn(Stand, yaw, new Loadout { primary = gun, secondary = "p9" }); ScriptedInput.Blind(_p); _p.Source = mouse ? _h : Controls.Current; yield return W(def.drawTime + 0.4f);
                fired = 0; dealt = 0f; first = dead = -1f; hit = false; var start = Time.time;
                if (mouse) { var m = new MouseHand(who == "mouse" ? 0.32f : 0.24f, who == "mouse" ? 0.055f : 0.035f, who == "mouse" ? 0.1f : 0.06f, who == "mouse" ? 0.5f : 0.75f, _p, foe, def); _p.Source = m; } else _pad.Fight(System.Array.Find(Person.All, y => y.Name == who), new Marksman(_pad.Hand, TrackpadService.Instance.Aim, 5000 + n * 7), foe, def);
                while (fired < Mag && Time.time < start + 14f)
                {
                    yield return null; if (mouse || _pad.Man.Finger < 0) continue; var now = _pad.Hand.At(_pad.Man.Finger); var press = TrackpadService.Instance.Aim.FireHeld;
                    if (press && held) pull += Mathf.Max(0f, at.y - now.y); else if (held) { pulls.Add(pull); pull = 0f; } held = press; at = now;
                }
                if (dead >= 0f) { kill.Add(dead - first); if (dead - first < 0.85f) killed++; }
            }
            GameEvents.ActorDamaged -= OnHit; GameEvents.ShotFired -= OnShot; _pad.Rest(); _p.Source = _h; _h.Rest(); Object.Destroy(foe.gameObject); yield return null;
            string Share(int k) => shots[k] == 0 ? "-" : $"{hits[k] / (float)shots[k]:P0}"; _t.Log($"HANDS {gun}, {who}, {far:0} m, help {help}: {hits.Sum() / (float)Mathf.Max(1, shots.Sum()):P0} of {shots.Sum()} rounds hit (rounds 1-3 {Share(0)}, 4-8 {Share(1)}, from the 9th {Share(2)}); rounds go {At(high, 0.5f):+0.00;-0.00} deg high (one in ten above {At(high, 0.9f):+0.00;-0.00}, one in ten below {At(high, 0.1f):+0.00;-0.00}); first round to kill {At(kill, 0.5f):0.00} s, {killed} of {Trials} in the first burst{(pulls.Count > 0 ? $"; the pressed finger pulls {At(pulls, 0.5f):0.0} mm a burst, one in ten {At(pulls, 0.9f):0.0}" : "")}");
        }

        /// <summary>
        /// A stand-in for somebody with a mouse, not measured on anybody: he sees as late as the duel's hands and moves in the same bell-shaped strokes, but misses by less, and because another finger presses the button he can pull down steadily while he fires,
        /// by the share of the gun's climb he has learned.
        /// </summary>
        sealed class MouseHand : ICommandSource
        {
            readonly float _react, _spread, _clumsy, _learned; readonly PlayerActor _p; readonly Actor _foe; readonly WeaponDef _gun; readonly Queue<(float at, Vector2 off)> _path = new(); const float See = 0.11f, Hold = 0.8f;
            Vector2 _seen, _by, _done; float _from, _to, _next, _pressed = -1f; bool _busy, _aim, _fire;
            public MouseHand(float react, float spread, float clumsy, float learned, PlayerActor p, Actor foe, WeaponDef gun) { _react = react; _spread = spread; _clumsy = clumsy; _learned = learned; _p = p; _foe = foe; _gun = gun; _next = Time.time + react; }
            static float Gauss() => Mathf.Sqrt(-2f * Mathf.Log(Mathf.Max(1e-6f, Random.value))) * Mathf.Cos(Random.value * Mathf.PI * 2f);
            public void Read(ref PlayerCommand c, float dt)
            {
                var now = Time.time; var to = _foe.EyePosition + Vector3.down * 0.35f; _path.Enqueue((now, HandDriver.Offset(to))); while (_path.Count > 1 && _path.Peek().at <= now - See) _seen = _path.Dequeue().off;
                var size = new Vector2(0.24f, 0.4f) / Vector3.Distance(to, _p.EyePosition) * Mathf.Rad2Deg; var on = Mathf.Abs(_seen.x) < size.x * 0.8f && Mathf.Abs(_seen.y) < size.y * 0.8f; var move = Vector2.zero;
                if (_busy) { var u = Mathf.Clamp01((now - _from) / (_to - _from)); var s = _by * (u * u * u * (10 - 15 * u + 6 * u * u)); move += s - _done; _done = s; if (u >= 1f) { _busy = false; _next = now + See + 0.02f; } }
                else if (now >= _next && !on) { var a = _seen.magnitude; _by = _seen * (1f + _spread * Gauss()) + new Vector2(-_seen.y, _seen.x) * (0.5f * _spread * Gauss()) + new Vector2(Gauss(), Gauss()) * _clumsy; _done = Vector2.zero; _from = now; _to = now + 0.09f + 0.03f * Mathf.Sqrt(a); _busy = _aim = true; }
                if (_aim && !_fire && _pressed < 0f && !_busy && now >= _next && on && _p.Weapons.Ads >= _gun.accurateAt) { _fire = true; _pressed = now; }
                if (_fire) { move.y -= _learned * GunMath.Climb(_gun, 10) / (10f * _gun.ShotInterval) * dt; if (now > _pressed + Hold) { _fire = _aim = false; _next = now + _react; } } else if (_pressed >= 0f && now >= _next) { _pressed = -1f; _aim = true; }
                c.Move = Vector2.zero; c.Look = move * (_p.View.Zoom / Mathf.Lerp(1f, GameSettings.Data.adsSensitivity, _p.Weapons.Ads)); c.Fire.Set(_fire, _fire && !c.Fire.Held); c.Ads.Set(_aim, _aim && !c.Ads.Held);
            }
        }
    }
}
