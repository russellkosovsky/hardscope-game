using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardscope
{
    /// <summary>
    /// The first minute: one skill at a time, on the device in the player's hand, moving on the moment it is done. Enter skips a step, holding it leaves.
    /// </summary>
    public class IntroCoach : MonoBehaviour
    {
        [Tooltip("Orange discs to look at: left, right, high")] public Transform[] discs; [Tooltip("Small plate for careful aim")] public Transform fine; public SteelTarget gong; [Tooltip("Steel on a rail")] public SteelTarget mover; public RangeDummy popup, last; [Tooltip("Where the slide lane starts")] public Transform laneStart; public RangeHud Hud;

        sealed class Step
        {
            public Lesson Picture; public string Title, Pad, Mouse, Stick, Hint; public bool PadOnly; public Action Enter; public Func<float> Done; public Func<Transform> Mark;
        }
        readonly List<Step> _all = new(); List<Step> _run = new(); int _at = -1; float _since, _pause, _held, _choice; HandDevice _device; bool _hinted; Step Now => _run[_at];
        // What the current step counts
        int _discs, _count; float _yaw, _turned, _timer; bool _slid; bool _steelHit, _calibrated;

        public bool Running => _at >= 0;
        /// <summary>For scenarios: which lesson is on, or null.</summary>
        public Lesson? Current => Running ? Now.Picture : null;
        public float Seconds { get; private set; }

        void Awake()
        {
            _all.Add(new Step { Picture = Lesson.Look, Title = "Look around", Pad = "One finger looks. Find the three orange discs.", Mouse = "Move the mouse to look. Find the three orange discs.", Stick = "The right stick looks. Find the three orange discs.", Mark = () => discs[Mathf.Min(_discs, 2)], Done = () => { if (_discs < 3 && Off(discs[_discs]) < 5) { _discs++; Tick(); } return _discs / 3f; } });
            _all.Add(new Step { Picture = Lesson.Precise, Title = "Go slow to be exact", Pad = "Slow finger, small steps. Hold the crosshair on the little plate.", Mouse = "Hold the crosshair on the little plate.", Stick = "Tilt the stick gently. Hold the crosshair on the little plate.", Mark = () => fine, Done = () => { _timer = Off(fine) < 0.9f ? _timer + Time.deltaTime : 0; return _timer / 0.5f; } });
            _all.Add(new Step { Picture = Lesson.Flick, PadOnly = true, Title = "Flick to turn round", Pad = "Swipe fast and let go: the view coasts on. Touch to stop. Turn all the way round.", Hint = "Swipe like throwing a card, and lift the finger while it still moves.", Enter = () => _turned = 0, Done = () => { _turned = _turned * Mathf.Exp(-Time.deltaTime * 1.5f) + Yaw(); return Mathf.Abs(_turned) / 140f; } });
            _all.Add(new Step { Picture = Lesson.Edge, PadOnly = true, Title = "Never run out of pad", Pad = "Slide to the left or right edge and rest there. The turn keeps going.", Hint = "Right up to the rim, then keep the finger down.", Done = () => { var s = TrackpadService.Instance; if (s != null && s.Aim.GlideRate > 0) _timer += Time.deltaTime; return s is { Active: true } && s.Aim.HasPositions && GameSettings.Data.trackpadEdgeGlide ? _timer / 0.7f : 1; } });
            _all.Add(new Step { Picture = Lesson.Aim, Title = "Aim", Mark = () => gong.transform, Pad = null, Mouse = "Hold the right button to aim.", Stick = "Hold the left trigger to aim.", Enter = () => Give("longbow"), Done = () => { if (HudState.AdsProgress > 0.9f) _timer += Time.deltaTime; return _timer / 0.4f; } });
            _all.Add(new Step { Picture = Lesson.Press, PadOnly = true, Title = "Your kind of press", Pad = "Fifteen seconds, and the trigger fits your finger.", Enter = () => { _calibrated = MenuHooks.TrackpadCalibrate == null; if (_calibrated) return; Local.Player?.SetFrozen(true); PadCalibrate.Open(() => _calibrated = true); }, Done = () => _calibrated ? 1 : 0 });
            _all.Add(new Step { Picture = Lesson.Fire, Title = "Fire", Mark = () => gong.transform, Pad = null, Mouse = "Aim at the big gong and press the left button.", Stick = "Aim at the big gong and pull the right trigger.", Done = () => _steelHit ? 1 : 0 });
            _all.Add(new Step { Picture = Lesson.Track, Title = "Follow and fire", Mark = () => mover.transform, Pad = null, Mouse = "Hold the button down and stay on the moving plate. Five hits.", Stick = "Hold the trigger and stay on the moving plate. Five hits.", Enter = () => { Give("carbine"); _count = 0; }, Done = () => _count / 5f });
            _all.Add(new Step { Picture = Lesson.Quickscope, Title = "Quickscope", Mark = () => popup.IsAlive ? popup.chest : null, Pad = null, Mouse = "When the dummy pops up: flick to it, right button, left button, all in one go. Twice.", Stick = "When the dummy pops up: flick to it, left trigger, right trigger, all in one go. Twice.", Hint = "Fire a moment early if you like: the shot waits for the scope.", Enter = () => { Give("longbow"); _count = 0; _timer = Time.time + 1.2f; popup.Lower(); }, Done = () => { if (!popup.IsAlive && Time.time > _timer) popup.Raise(); return _count / 2f; } });
            _all.Add(new Step { Picture = Lesson.SlideShot, Title = "Slide, jump, shoot", Mark = () => last.IsAlive ? last.chest : null, Pad = null, Mouse = null, Stick = "Run down the lane, B to slide, A to jump, then quickscope the dummy.", Hint = "Any hit will do. Style comes with practice.", Enter = () => { Local.Player?.Teleport(laneStart.position, laneStart.eulerAngles.y); _slid = false; _count = 0; last.Lower(); }, Done = () => { if (Local.Actor && Local.Actor.IsSliding) _slid = true; if (_slid || _since > 12) last.Raise(); return Mathf.Max(_slid ? 0.4f : 0, _count); } });
            _all.Add(new Step { Picture = Lesson.Choose, PadOnly = true, Title = "How did that feel?", Pad = "Finger to the left for slower, the middle for just right, the right for faster. Press to choose.", Enter = () => Local.Player?.SetFrozen(true), Done = Choose });
        }

        /// <summary>The words for the pad depend on the aiming scheme.</summary>
        static string PadWords(Lesson l)
        {
            var s = GameSettings.Data.trackpadScheme; var key = Bindings.Key("aimkey", "Option"); var crouch = Bindings.Key("crouch", "C"); var jump = Bindings.Key("jump", "Space");
            var aim = s switch { TrackpadScheme.Squeeze => "Press to aim, and keep it pressed.", TrackpadScheme.Toggle => "Tap with two fingers to aim, and again to stop.", TrackpadScheme.KeyAim => $"Hold {key} to aim.", _ => "Rest a second finger beside the first to aim. Lift it to stop." }; var fire = s == TrackpadScheme.Squeeze ? "press deeper" : "press"; var start = s switch { TrackpadScheme.Squeeze => "press", TrackpadScheme.Toggle => "two-finger tap", TrackpadScheme.KeyAim => key, _ => "second finger" };
            return l switch
            {
                Lesson.Aim => aim, Lesson.Fire => $"Aim at the big gong and {fire} to fire. Pressing never knocks your aim.", Lesson.Track => $"{char.ToUpper(fire[0]) + fire.Substring(1)} and hold while the finger follows the moving plate. Five hits.",
                Lesson.Quickscope => $"When the dummy pops up: flick, {start}, {fire}, all in one go. Twice.", Lesson.SlideShot => $"Run down the lane with W, {crouch} to slide, {jump} to jump, then quickscope the dummy.", _ => null
            };
        }

        public void Begin()
        {
            _device = Device(); _run = _all.FindAll(s => !s.PadOnly || _device == HandDevice.Pad); Seconds = 0; if (RangeMaster.Current) { RangeMaster.Current.Drill.Stop(); if (RangeMaster.Current.Player != null) RangeMaster.Current.Player.Teleport(RangeMaster.Current.start.position, RangeMaster.Current.start.eulerAngles.y); } _at = -1; Next();
        }
        static HandDevice Device() => Trackpad.Active ? HandDevice.Pad : Gamepad.current != null && Mouse.current == null ? HandDevice.Gamepad : HandDevice.Mouse;
        void Next() { Local.Player?.SetFrozen(false); _at++; if (_at >= _run.Count) { End(); return; } _since = _timer = _turned = 0; _discs = _count = 0; _steelHit = _hinted = _slid = false; _yaw = float.NaN; _held = Keyboard.current is { enterKey: { isPressed: true } } ? -99 : 0; Now.Enter?.Invoke(); Card(); }
        void Card()
        {
            var s = Now; var jump = Bindings.Key("jump", "Space"); var crouch = Bindings.Key("crouch", "C"); var line = _device switch { HandDevice.Pad => s.Pad ?? PadWords(s.Picture), HandDevice.Gamepad => s.Stick, _ => s.Mouse ?? $"Run down the lane with W, {crouch} to slide, {jump} to jump, then quickscope the dummy." };
            Hud.Show(s.Picture, _device, s.Title, line, _at, _run.Count, "Enter: next    Hold Enter: leave");
        }
        void End() { Local.Player?.SetFrozen(false); _at = -1; Hud.Hide(); var d = GameSettings.Data; if (!d.trackpadIntroDone) { d.trackpadIntroDone = true; } GameSettings.Save(); popup.Lower(); last.Lower(); var m = RangeMaster.Current; if (m && m.Player != null) m.Player.Teleport(m.start.position, m.start.eulerAngles.y); GameEvents.Announce("The range is yours", "Take any gun from the rack, or start the drill", AnnounceKind.Good); }
        static void Give(string id) { var p = Local.Player; var w = WeaponCatalog.Get(id); if (p == null || !w) return; if (p.CurrentWeapon != w) p.GiveWeapon(w); p.RefillAmmo(true); }
        static void Tick() { Services.Audio.Play2D(Cues.UiClick); Trackpad.Haptic(HapticKind.Tick); }

        void OnEnable() { SteelTarget.Struck += OnSteel; RangeDummy.Fell += OnFell; }
        void OnDisable() { SteelTarget.Struck -= OnSteel; RangeDummy.Fell -= OnFell; }
        void OnSteel(SteelTarget t, DamageInfo i) { if (!Running || i.Attacker != Local.Actor) return; if (t == gong) _steelHit = true; if (t == mover) _count++; }
        void OnFell(RangeDummy d, KillInfo k) { if (!Running || k.Killer != Local.Actor) return; if (d == popup || d == last) { _count++; _timer = Time.time + 1.1f; } }

        void Update()
        {
            if (!Running || UiState.MenuOpen || !Local.View || PadCalibrate.IsOpen) return; var dt = Time.deltaTime; Seconds += dt;
            if (_pause > 0) { if ((_pause -= dt) <= 0) Next(); return; }
            var k = Keyboard.current; if (k != null) { if (k.enterKey.isPressed) { _held += Time.unscaledDeltaTime; if (_held > 0.8f) { _held = -99; End(); return; } } else { if (_held > 0) { _held = 0; Next(); return; } _held = 0; } }
            var device = Device(); if (device != _device && _since > 0.5f && (device == HandDevice.Pad) != (_device == HandDevice.Pad) && Now.Picture != Lesson.Choose) { _device = device; var here = Now; _run = _all.FindAll(s => !s.PadOnly || _device == HandDevice.Pad || s == here); _at = _run.IndexOf(here); if (here.PadOnly && _device != HandDevice.Pad) { _run.Remove(here); _at--; Next(); return; } Card(); }
            _since += dt; Hud.Mark = Now.Mark?.Invoke(); var done = Mathf.Clamp01(Now.Done()); Hud.Progress(done);
            if (!_hinted && _since > 14 && Now.Hint != null) { _hinted = true; Hud.Say(Now.Hint); }
            if (done < 1) return; Hud.Flash(); Hud.Mark = null; Services.Audio.Play2D(Cues.UiConfirm); Trackpad.Haptic(HapticKind.UiClick); _pause = Now.Picture == Lesson.Choose ? 0.3f : 0.75f;
        }
        static float Off(Transform t) { var v = Local.View.transform; return Vector3.Angle(v.forward, t.position - v.position); }
        float Yaw() { var y = Local.View.transform.eulerAngles.y; var d = float.IsNaN(_yaw) ? 0 : Mathf.DeltaAngle(_yaw, y); _yaw = y; return d; }

        /// <summary>The last question is answered with the finger: where it rests when it presses. The number keys work too.</summary>
        float Choose()
        {
            var s = TrackpadService.Instance; var pick = -1; var k = Keyboard.current; if (k != null) { if (k.digit1Key.wasPressedThisFrame) pick = 0; else if (k.digit2Key.wasPressedThisFrame) pick = 1; else if (k.digit3Key.wasPressedThisFrame) pick = 2; }
            var at = new Vector2(0.5f, 0.5f); if (s is { Active: true } && s.Aim.HasPositions) foreach (var f in s.Aim.Fingers) if (f.Looks) { at = new Vector2(f.Raw.x / s.Aim.Width, f.Raw.y / s.Aim.Height); break; } var third = Mathf.Clamp((int)(at.x * 3), 0, 2); Hud.Follow(at);
            if (_since > 0.6f && Trackpad.Active && Trackpad.Current.FirePressed) pick = third; if (_since > 0.3f) Hud.Say(third switch { 0 => "Make it slower.  Press to choose, or slide along the pad.", 2 => "Make it faster.  Press to choose, or slide along the pad.", _ => "Just right.  Press to choose, or slide along the pad." });
            if (pick < 0) return 0; var d = GameSettings.Data; d.trackpadSpeed = Mathf.Clamp(d.trackpadSpeed * (pick switch { 0 => 0.8f, 2 => 1.25f, _ => 1f }), 0.3f, 2.5f); GameSettings.Save(); return 1;
        }
    }
}
