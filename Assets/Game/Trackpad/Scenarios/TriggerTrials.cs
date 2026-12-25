using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hardscope
{
    /// <summary>
    /// The force trigger under the real player, real weapons and real movement, pressed by the synthetic hand. Every intended press is known, so accidental and missed shots can be counted.
    /// Force, speed and weight of the hand vary from press to press.
    /// </summary>
    public class TriggerTrials : Scenario
    {
        public override string Scene => "Practice_Range";
        Keyboard _keys; void Keys(params Key[] down) => InputSystem.QueueStateEvent(_keys, new KeyboardState(down));
        SyntheticHand _h; HandDriver _d; ScenarioRunner _t; RangeMaster _m; readonly System.Random _r = new(77); int _shots, _airborne, _sliding, _quick, _accidental, _missed, _pressesAll; readonly List<float> _times = new(); int _one, _two; bool _squeeze;
        static readonly Vector2 Mid = new(78, 55); float R(float a, float b) => Mathf.Lerp(a, b, (float)_r.NextDouble());
        void OnShot(ShotEvent e) { if (e.Shooter != Local.Actor) return; _shots++; _times.Add(Time.time); _allShots.Add(Time.time); if (_times.Count > 400) _times.RemoveRange(0, 200); if ((e.Flags & ShotFlags.Airborne) != 0) _airborne++; if ((e.Flags & ShotFlags.Sliding) != 0) _sliding++; if ((e.Flags & ShotFlags.QuickScope) != 0) _quick++; }

        public override IEnumerator Run(ScenarioRunner t)
        {
            HandDriver.FactorySettings(); _t = t; _m = RangeMaster.Current; t.Expect(_m && _m.Player != null, "range has a player"); if (!_m) yield break; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _keys = InputSystem.AddDevice<Keyboard>(); _d = HandDriver.Attach(31); _h = _d.Hand; GameEvents.ShotFired += OnShot; TrackpadService.Instance.Aim.Trigger.Finished += _seen.Add; var echo = HapticsEcho.Insert(); if (echo != null) echo.Played += OnFelt; else t.Log("no haptics engine: kicks not checked"); var data = GameSettings.Data; var (scheme, firm, aimFirm) = (data.trackpadScheme, data.trackpadFirmness, data.trackpadAimFirmness);
            foreach (var s in new[] { TrackpadScheme.TwoFinger, TrackpadScheme.Squeeze }) foreach (var (weight, firmness) in new[] { (34f, 2), (18f, 1), (80f, 2) })
            {
                _squeeze = s == TrackpadScheme.Squeeze; data.trackpadScheme = s; data.trackpadFirmness = firmness; data.trackpadAimFirmness = 1; GameSettings.Save(); _h.LiftAll(); _h.RestForce = weight; TrackpadService.Instance.Aim.Trigger.ClickForce = Mathf.Max(50, _h.ClickAt - weight); yield return new WaitForSeconds(0.3f); _accidental = _missed = _pressesAll = 0; var name = $"synthetic hand, {s}, weight {weight}, firmness {firmness}"; var parts = new List<string>();
                yield return Quickscopes(12); parts.Add($"quickscopes {_quick} of 12"); yield return Automatic(6, parts); yield return Taps(5f, 12, parts); yield return Taps(7f, 12, parts); yield return Jumps(6); parts.Add($"airborne {_airborne} of 6"); yield return Slides(4); parts.Add($"sliding {_sliding} of 4"); yield return Idle(12);
                t.Log($"{name}: {string.Join(", ", parts)}. {_pressesAll} presses, accidental shots {_accidental}, missed shots {_missed}"); t.Expect(_accidental == 0, name + ": nothing fired by accident"); t.Expect(_missed == 0, name + ": every press fired");
            }
            if (echo != null) yield return Empty();
            if (echo != null) { echo.Played -= OnFelt; var (none, twice, clicks) = Kicks(); int breaks = 0, resets = 0; foreach (var (_, k) in _felt) { if (k == HapticKind.TriggerBreak) breaks++; if (k == HapticKind.TriggerReset) resets++; } t.Log($"felt: {_allShots.Count} shots, {breaks} trigger breaks, {resets} resets; shots without a kick {none}, with two {twice}, with a trigger click on top {clicks}"); t.Expect(twice == 0 && clicks == 0, "no shot is felt twice"); }
            (data.trackpadScheme, data.trackpadFirmness, data.trackpadAimFirmness) = (scheme, firm, aimFirm); GameSettings.Save(); GameEvents.ShotFired -= OnShot; TrackpadService.Instance.Aim.Trigger.Finished -= _seen.Add; Keys(); yield return null; InputSystem.RemoveDevice(_keys);
        }

        // ---------------------------------------------------------------- the hand
        IEnumerator W(float s) { yield return new WaitForSeconds(s); }
        void Give(string id) { var w = WeaponCatalog.Get(id); if (_m.Player.CurrentWeapon != w) _m.Player.GiveWeapon(w); _m.Player.RefillAmmo(true); }
        IEnumerator Fresh(string gun, Transform at = null) { Keys(); at ??= _m.start; _m.Player.Teleport(at.position, at.eulerAngles.y); Give(gun); _h.LiftAll(); _h.Script = null; yield return W(0.9f); _m.Player.RefillAmmo(true); _one = _h.Land(Mid + new Vector2(R(-8, 8), R(-6, 6))); yield return W(0.3f); }
        void Aim(bool on) { if (_squeeze) return; if (on) _two = _h.Land(_h.At(_one) + new Vector2(22, 3)); else _h.Lift(_two); }
        /// <summary>One intended press. The force is what a person might use for this firmness; Squeeze must go through both stages.</summary>
        void Down(float time = 0) { _pressesAll++; _h.PressTime = time > 0 ? time : R(0.045f, 0.11f); var t = TrackpadService.Instance.Aim.Trigger; _h.Press(_one, t.FirePoint * R(1.35f, 2.6f)); }
        /// <summary>Books what one press should have done: exactly 'want' shots since 'before'. A mismatch is written down with what the trigger saw.</summary>
        void Book(int before, int want, string what)
        {
            var got = _shots - before; if (got > want) _accidental += got - want; if (got < want) _missed += want - got; if (got != want) Explain($"{what}: {got} shots instead of {want}"); _seen.Clear();
        }
        readonly List<ForceTrigger.Press> _seen = new(); readonly List<(float at, HapticKind kind)> _felt = new(); readonly List<float> _allShots = new();
        void OnFelt(HapticKind k, float strength) => _felt.Add((Time.time, k));
        /// <summary>One shot must be one kick: no second shot pulse and no trigger click within 40 ms.</summary>
        (int none, int twice, int clicks) Kicks()
        {
            int none = 0, twice = 0, clicks = 0; foreach (var at in _allShots) { int kicks = 0, near = 0; foreach (var (when, kind) in _felt) if (Mathf.Abs(when - at) < 0.04f) { if (kind is HapticKind.Shot or HapticKind.ShotHeavy) kicks++; else if (kind == HapticKind.TriggerBreak) near++; } if (kicks == 0) none++; if (kicks > 1) twice++; clicks += near; } return (none, twice, clicks);
        }
        void Explain(string what) { if (_explained++ > 12) return; var t = TrackpadService.Instance.Aim.Trigger; var s = new System.Text.StringBuilder($"mismatch, {what}. Trigger: fires {t.FirePoint:0} lets go {t.FireRelease:0} aims {t.AimPoint:0}/{t.AimRelease:0}, stage {t.Stage}, over {t.Over:0}, pad clicks at {t.ClickForce:0}, healthy {t.Healthy}. Presses:"); foreach (var p in _seen) s.Append($" [rest {p.Rest:0} peak {p.Peak:0} from {p.Broke - _h.Now:0.00} to {p.Ended - _h.Now:0.00}]"); s.Append(" Shots:"); foreach (var x in _times) if (Time.time - x < 2.2f) s.Append($" {x - Time.time:0.00}"); _t.Log(s.ToString()); }
        int _explained;

        IEnumerator Quickscopes(int n)
        {
            _quick = 0; yield return Fresh("longbow"); for (var i = 0; i < n; i++)
            {
                if (i % 5 == 0) _m.Player.RefillAmmo(true); var before = _shots; var side = _r.Next(2) * 2 - 1; var from = _h.At(_one); var t0 = _h.Now; _h.Script = x => _h.Place(_one, from + new Vector2(side * 9 * Mathf.SmoothStep(0, 1, (float)((x - t0) / 0.13)), 0));
                yield return W(R(0.08f, 0.12f)); Aim(true); yield return W(R(0.1f, 0.16f)); Down(); yield return W(0.3f); _h.Release(); yield return W(0.07f); Aim(false); _h.Script = null; yield return W(1.1f); Book(before, 1, "quickscope"); if (Mathf.Abs(_h.At(_one).x - 78) > 25) { _h.Lift(_one); yield return W(0.15f); _one = _h.Land(Mid); yield return W(0.2f); }
            }
        }
        IEnumerator Automatic(int n, List<string> parts)
        {
            yield return Fresh("carbine"); var gap = WeaponCatalog.Get("carbine").ShotInterval; var worst = 0f; var late = 0; var rounds = 0; for (var i = 0; i < n; i++)
            {
                _m.Player.RefillAmmo(true); Aim(true); yield return W(0.3f); var before = _shots; _times.Clear(); var t0 = _h.Now; var from = _h.At(_one); _h.Script = x => _h.Place(_one, from + new Vector2(10 * Mathf.Sin((float)(x - t0) * 4), 0)); _h.ForceDrift = x => 9 * Mathf.Sin((float)(x - t0) * 11); Down(); yield return W(1.1f); var held = _shots - before; _h.Release(); yield return W(0.1f); var end = _shots; yield return W(0.35f); _h.Script = null; _h.ForceDrift = null;
                for (var k = 1; k < _times.Count; k++) worst = Mathf.Max(worst, _times[k] - _times[k - 1]); rounds += held; if (held < 11) { _missed++; Explain($"automatic, only {held} rounds"); } if (_shots > end) { late++; _accidental += _shots - end; Explain($"automatic, {_shots - end} rounds after letting go"); } _seen.Clear(); Aim(false); yield return W(0.3f);
            }
            parts.Add($"automatic {rounds / (float)n:0.0} rounds a second, longest gap {worst * 1000:0} ms (gun {gap * 1000:0}), {late} ran on after letting go");
        }
        IEnumerator Taps(float rate, int n, List<string> parts)
        {
            yield return Fresh("p9"); var before = _shots; var half = 0.5f / rate; for (var i = 0; i < n; i++) { var b = _shots; Down(Mathf.Min(0.06f, half * 0.7f)); yield return W(half); _h.Release(i % 3 == 2 ? 0 : TrackpadService.Instance.Aim.Trigger.FireRelease * 0.6f, Mathf.Min(0.05f, half * 0.7f)); yield return W(half); if (i == n - 1) yield return W(0.1f); Book(b, 1, "tap"); } _h.Release(); yield return W(0.3f); parts.Add($"taps at {rate:0}/s {_shots - before} of {n}");
        }
        IEnumerator Jumps(int n) { _airborne = 0; yield return Fresh("p9"); for (var i = 0; i < n; i++) { var before = _shots; Keys(Key.Space); yield return W(0.05f); Keys(); yield return W(R(0.08f, 0.15f)); Down(); yield return W(0.2f); _h.Release(); yield return W(0.7f); Book(before, 1, "jump shot"); } }
        IEnumerator Slides(int n)
        {
            _sliding = 0; for (var i = 0; i < n; i++) { yield return Fresh("p9", _m.Coach.laneStart); Keys(Key.W); yield return W(1.0f); var before = _shots; if (i == 0) _t.Log($"before the slide: {Local.Actor.Velocity.magnitude:0.0} m/s, grounded {Local.Actor.IsGrounded}, {Local.Actor.Stance}"); Keys(Key.W, Key.C); yield return W(0.16f); Down(); yield return W(0.2f); _h.Release(); yield return W(0.5f); Keys(); Book(before, 1, "slide shot"); yield return W(0.3f); }
        }
        /// <summary>A press that fires is one kick, a press on an empty gun is one click: never both, never nothing.</summary>
        IEnumerator Empty()
        {
            GameSettings.Data.trackpadScheme = TrackpadScheme.TwoFinger; GameSettings.Save(); yield return Fresh("sawnoff"); var said = new List<string>(); var fine = true;
            for (var i = 0; i < 3; i++)
            {
                var from = _felt.Count; var before = _shots; Down(0.06f); yield return W(0.12f); int kicks = 0, clicks = 0; for (var k = from; k < _felt.Count; k++) { if (_felt[k].kind is HapticKind.Shot or HapticKind.ShotHeavy) kicks++; else if (_felt[k].kind is HapticKind.TriggerBreak or HapticKind.DryFire) clicks++; }
                var fired = _shots > before; fine &= fired ? kicks == 1 && clicks == 0 : kicks == 0 && clicks == 1; said.Add($"{(fired ? "shot" : "empty")}: {kicks} kicks, {clicks} clicks"); _h.Release(); yield return W(0.45f);
            }
            _t.Expect(fine, $"two shots, then empty, each felt exactly once ({string.Join("; ", said)})"); yield return W(3f);
        }
        /// <summary>Everything a hand does without meaning to fire: swiping, gripping again, aiming on and off, a thumb coming and going, the weight wandering.</summary>
        IEnumerator Idle(float seconds)
        {
            yield return Fresh("p9"); var before = _shots; var t0 = _h.Now; var end = Time.time + seconds; _h.ForceDrift = x => 8 * Mathf.Sin((float)(x - t0) * 1.7f) + 5 * Mathf.Sin((float)(x - t0) * 6.1f); var thumb = 0; var i = 0;
            while (Time.time < end)
            {
                var from = _h.At(_one); var s0 = _h.Now; var by = new Vector2((i % 2 == 0 ? 1 : -1) * R(15, 45), R(-8, 8)); var time = R(0.12f, 0.3f); _h.Script = x => _h.Place(_one, from + by * Mathf.SmoothStep(0, 1, (float)((x - s0) / time))); yield return W(time + 0.05f); _h.Script = null; if (i % 3 == 0) { Aim(true); yield return W(R(0.1f, 0.5f)); Aim(false); }
                if (i % 4 == 1) { if (thumb == 0) thumb = _h.LandThumb(new Vector2(44, 13)); else { _h.Lift(thumb); thumb = 0; } } if (i % 5 == 2) { _h.Lift(_one); yield return W(0.09f); _one = _h.Land(Mid); } yield return W(R(0.05f, 0.4f)); i++;
            }
            _h.ForceDrift = null; _h.LiftAll(); yield return W(0.2f); Book(before, 0, "idle hand");
        }
    }
}
