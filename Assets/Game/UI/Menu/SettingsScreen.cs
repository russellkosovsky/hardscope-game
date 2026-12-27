using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardscope
{
    /// <summary>Every setting, applied as it is changed. The trackpad comes first.</summary>
    public class SettingsScreen : MenuScreen
    {
        readonly List<(string name, MenuEntry item, Shape post, TextMeshProUGUI text, Action<Transform> fill)> _tabs = new(); int _tab = -1; ScrollList _list; TextMeshProUGUI _help; float _y; Transform _to; bool _dirty; float _saveAt; readonly List<(Shape frame, Shape mark, PadPicture pic, TrackpadScheme s)> _cards = new(); (TextMeshProUGUI text, string action, bool pad)? _waiting; bool _hush; TurnHint _turn;
        static SettingsData D => GameSettings.Data; public override bool CanLeave { get { if (_away || Time.frameCount == _cameBack) return false; if (_waiting == null) return true; Bindings.Current?.CancelRebind(); return false; } }

        /// <summary>Not while a key is being chosen, nor until that key is let go again: it must not move the highlight or press the row it was bound on. Nor while a screen of the trackpad module lies over this page.</summary>
        public override bool Listens => _waiting == null && !_hush && !_away;

        protected override void Build()
        {
            Header("Settings"); Tab("Trackpad", TrackpadPage); Tab("Mouse", MousePage); Tab("Gamepad", GamepadPage); Tab("Keys", KeysPage); Tab("Game", GamePage); Tab("Picture", PicturePage); Tab("Sound", SoundPage);
            _list = ScrollList.Make(Root, "List"); var r = (RectTransform)_list.transform; r.Fill(M + 300, 118, M - 14, 176); _help = Ui.Text(Root, "Help", "", 23, Style.Steel); _help.Place(Ui.BottomLeft, new Vector2(M + 324, 58), new Vector2(1100, 26)); First = _tabs[0].item; _turn = new TurnHint(Root, new Vector2(M + 26, -186 - _tabs.Count * 66 - 14));
        }
        void Tab(string name, Action<Transform> fill)
        {
            var i = _tabs.Count; var r = Ui.Rect(Root, name, Ui.TopLeft, new Vector2(M, -186 - i * 66), new Vector2(250, 60)); var p = Ui.Line(r, "Post", Style.Amber); p.Place(Ui.Left, Vector2.zero, new Vector2(7, 48)); var t = Ui.Text(r, "Name", name, 32, Style.Steel, Face.Display); t.Fill(26); var m = MenuEntry.Make(r, () => Go(i)); m.Focused = () => { if (MenuEntry.ByKeys) Go(i); Paint(); }; m.Blurred = Paint; _tabs.Add((name, m, p, t, fill));
        }
        /// <summary>Opens on the device in the player's hands the first time, later where it was left.</summary>
        protected override void OnShow() { var t = _tab >= 0 ? _tab : InputHints.Device switch { Device.Mouse => 1, Device.Gamepad => 2, _ => 0 }; _tab = -1; Go(t); First = _tabs[t].item; }
        protected override void OnHide() { if (_dirty) { _dirty = false; GameSettings.Save(); } Bindings.Current?.CancelRebind(); _waiting = null; _hush = false; _test = -1; _away = false; }
        public void Go(string name, bool again = false) { var i = _tabs.FindIndex(t => t.name == name); if (again) _tab = -1; if (i >= 0) Go(i); }
        /// <summary>Fills the page again where it stands: same place, same row in focus.</summary>
        void Rebuild()
        {
            _rebuild = false; var es = UnityEngine.EventSystems.EventSystem.current; var cur = es ? es.currentSelectedGameObject : null; var row = cur && cur.transform.IsChildOf(_list.Content) ? cur.name : null; var y = _list.Offset; var t = _tab; _tab = -1; Go(t); _list.Offset = y; if (row == null) return;
            for (var i = _list.Content.childCount - 1; i >= 0; i--) { var c = _list.Content.GetChild(i); if (c.name == row && c.TryGetComponent<MenuEntry>(out var e)) { e.Quiet = true; e.Focus(); e.Quiet = false; return; } } // from the end: the old rows are still there until this frame is over
        }
        public void ScrollTo(float y) => _list.Offset = y;
        /// <summary>Opens on the device in the player's hands again, as the first time. For tests.</summary>
        public void Forget() => _tab = -1;
        void Go(int i)
        {
            if (_tab == i) return; _tab = i; foreach (Transform c in _list.Content) UnityEngine.Object.Destroy(c.gameObject); _cards.Clear(); _force = null; _testLabel = null; _postAt = -1; _waiting = null; _y = 0; _to = _list.Content; _tabs[i].fill(_to); _list.Height = _y + 20; _list.Top(); _help.text = ""; Paint();
        }
        void Paint() { for (var i = 0; i < _tabs.Count; i++) { var t = _tabs[i]; t.post.enabled = i == _tab; t.text.color = i == _tab || t.item.HasFocus ? Style.Paper : Style.Steel; } }
        // Shown at once, written to disk a moment later.
        void Changed() { _dirty = true; _saveAt = Time.unscaledTime + 0.25f; }
        void Help(string h) => _help.text = h ?? "";
        /// <summary>The next tab, with the highlight on its first row if it was on a row before.</summary>
        void TurnTab(int by)
        {
            var es = UnityEngine.EventSystems.EventSystem.current; var cur = es.currentSelectedGameObject; var onRow = cur && cur.transform.IsChildOf(_list.Content); var old = _list.Content.childCount; Go((_tab + by + _tabs.Count) % _tabs.Count); Services.Audio.Play2D(Cues.UiHover, 0.8f);
            if (onRow) for (var i = old; i < _list.Content.childCount; i++) if (_list.Content.GetChild(i).TryGetComponent<MenuEntry>(out var e) && e.IsInteractable()) { e.Focus(); return; } _tabs[_tab].item.Focus();
        }
        public override void Tick(float dt) { if (_hush && HandsOff) _hush = false; _turn.Tick(); if (Host.Turn != 0) TurnTab(Host.Turn); if (_dirty && Time.unscaledTime > _saveAt) { _dirty = false; GameSettings.Save(); } PlaySamples(dt); if (TestReport.Answer() is { } said) { Help(said); if (_reportLabel && said.StartsWith("Saved")) _reportLabel.text = "Saved"; } if (_recalibrate) { _recalibrate = false; if (MenuHooks.TrackpadCalibrate != null) Calibrate(); return; } var measures = MenuHooks.TrackpadCalibrate != null; if ((measures != _measures || _feelLive != (InputHints.Device == Device.Trackpad)) && _tabs[_tab].name == "Trackpad") _rebuild = true; // plugged in, unplugged or swapped
            _measures = measures; if (_rebuild) Rebuild(); PaintForce(dt); foreach (var c in _cards) c.pic.Playing = c.s == D.trackpadScheme; }

        void Head(string text) { _y += _y > 0 ? 26 : 0; var t = Ui.Text(_to, text, text, 27, Style.Paper, Face.Display); t.Place(Ui.TopLeft, new Vector2(24, -_y - 8), new Vector2(600, 32)); _y += 50; }
        void Scale(string n, string h, float a, float b, float step, Func<float> g, Action<float> s, Func<float, string> f = null) { Rows.Scale(_to, _y, n, h, a, b, step, g, v => { s(v); Changed(); }, f, Help); _y += Rows.H; }
        void Toggle(string n, string h, Func<bool> g, Action<bool> s) { Rows.Toggle(_to, _y, n, h, g, v => { s(v); Changed(); }, Help); _y += Rows.H; }
        void Options(string n, string h, string[] o, Func<int> g, Action<int> s) { Rows.Options(_to, _y, n, h, o, g, v => { s(v); Changed(); }, Help); _y += Rows.H; }
        void Button(string n, string h, string b, Action a) { Rows.Action(_to, _y, n, h, b, a, Help); _y += Rows.H; }
        /// <summary>The words on the button of the last row.</summary>
        TextMeshProUGUI ButtonLabel => _to.GetChild(_to.childCount - 1).Find("Side/Button/Label").GetComponent<TextMeshProUGUI>();
        static string Percent(float v) => Mathf.RoundToInt(v * 100) + " %"; static string Times(float v) => v.ToString("0.00") + "×";

        void TrackpadPage(Transform to)
        {
            _measures = MenuHooks.TrackpadCalibrate != null;
            Head("How you aim and fire"); var names = new[] { ("Two fingers", "Rest a second finger to aim, press to fire"), ("Squeeze", "Press to aim, press harder to fire"), ("Tap to aim", "Two-finger tap raises the sights, press to fire"), ("Aim on a key", "A key raises the sights, press to fire") }; var w = 1f / 4;
            for (var i = 0; i < 4; i++)
            {
                var s = (TrackpadScheme)i; var r = Ui.Rect(to, names[i].Item1); r.anchorMin = new Vector2(i * w, 1); r.anchorMax = new Vector2((i + 1) * w, 1); r.pivot = Ui.TopLeft; r.offsetMin = new Vector2(i == 0 ? 0 : 7, -_y - 272); r.offsetMax = new Vector2(i == 3 ? -14 : -7, -_y); Ui.Box(r, "Plate", Style.Ink.A(0.55f), 3).Fill(); var frame = Ui.Box(r, "Frame", Color.clear, 3, 2, Style.Paper.A(0.25f)); frame.Fill();
                var pic = PadPicture.Make(r, s, new Vector2(232, 143)); ((RectTransform)pic.transform).Place(Ui.Top, new Vector2(0, -20), new Vector2(232, 143)); var n = Ui.Text(r, "Name", names[i].Item1, 27, Style.Paper, Face.Display); n.Place(Ui.TopLeft, new Vector2(20, -178), new Vector2(240, 30)); var d = Ui.Text(r, "Line", names[i].Item2, 18.5f, Style.Steel, Face.Text, TextAlignmentOptions.TopLeft); d.textWrappingMode = TextWrappingModes.Normal; d.rectTransform.anchorMin = new Vector2(0, 0); d.rectTransform.anchorMax = new Vector2(1, 0); d.rectTransform.offsetMin = new Vector2(20, 12); d.rectTransform.offsetMax = new Vector2(-12, 60);
                var mark = Ui.Line(r, "Picked", Style.Amber); mark.rectTransform.anchorMin = Ui.BottomLeft; mark.rectTransform.anchorMax = Ui.BottomRight; mark.rectTransform.pivot = Ui.Bottom; mark.rectTransform.offsetMin = Vector2.zero; mark.rectTransform.offsetMax = new Vector2(0, 6); var m = MenuEntry.Make(r, () => { D.trackpadScheme = s; Changed(); PaintCards(); _rebuild = true; }); m.Focused = () => { frame.Second = Style.Paper; frame.Border = 3; Help(names[(int)s].Item2 + "."); if (MenuEntry.ByKeys) _list.Reveal(r); }; m.Blurred = () => { frame.Second = Style.Paper.A(0.25f); frame.Border = 2; }; _cards.Add((frame, mark, pic, s));
            }
            PaintCards(); _y += 272; FeelGroup();
            Head("Aim");
            Scale("Speed", "How far the view turns when your finger moves.", 0.3f, 2.5f, 0.05f, () => D.trackpadSpeed, v => D.trackpadSpeed = v, Times); Scale("Precision", "How much slow movements are refined. Higher is steadier for small corrections.", 0, 2, 0.1f, () => D.trackpadPrecision, v => D.trackpadPrecision = v, Times);
            Scale("Speed while aiming", "Multiplies the speed with the sights up.", 0.3f, 2, 0.05f, () => D.adsSensitivity, v => D.adsSensitivity = v, Times); Scale("Speed while scoped", "Multiplies the speed through a scope.", 0.3f, 2, 0.05f, () => D.scopeSensitivity, v => D.scopeSensitivity = v, Times);
            Toggle("Edge glide", "Keep turning while your finger rests at the edge of the pad.", () => D.trackpadEdgeGlide, v => D.trackpadEdgeGlide = v); Options("Flick to turn round", "Throw a swipe and let go: the view keeps turning until you touch the pad. How hard you have to throw.", new[] { "Off", "Easy", "Normal", "Hard" }, () => D.trackpadCoast ? D.trackpadFlick + 1 : 0, v => { D.trackpadCoast = v > 0; if (v > 0) D.trackpadFlick = v - 1; }); Toggle("Steady press", "Pressing the pad never knocks your aim.", () => D.trackpadSteadyPress, v => D.trackpadSteadyPress = v); Toggle("Tap to fire", "A light tap fires too, not only a press.", () => D.trackpadTapToFire, v => D.trackpadTapToFire = v);
            Head("Help"); Options("Aim help", "Slows the view near a target and draws the sights towards it.", new[] { "Off", "Light", "Standard" }, () => D.trackpadAssist, v => D.trackpadAssist = v); Options("Recoil help", "Automatic guns climb less and settle by themselves, because the finger that aims also fires. Pulling down still helps.", new[] { "Off", "Normal", "Strong" }, () => D.trackpadRecoil, v => D.trackpadRecoil = v);
            Scale("Quickscope buffer", "A shot pressed this early waits for the scope, then goes off at once.", 0, 0.3f, 0.02f, () => D.quickscopeBuffer, v => D.quickscopeBuffer = v, v => v <= 0 ? "Off" : Mathf.RoundToInt(v * 1000) + " ms"); Toggle("Block system gestures", "Mission Control, swipes between Spaces and Cmd-Tab cannot interrupt a match. Press Esc first.", () => D.trackpadBlockGestures, v => D.trackpadBlockGestures = v); Options("Pointing device", "Automatic follows whatever you are using.", new[] { "Automatic", "Trackpad", "Mouse" }, () => D.pointer, v => D.pointer = v);
            var inMatch = !Host.InMenuScene; if (Play.CanLoad(MenuHooks.PracticeScene) && !inMatch) Button("Introduction", "One minute on the firing range that teaches the pad.", "Replay introduction", Play.Introduction); if (MenuHooks.TrackpadCheck != null) Button("Trackpad check", "Shows what the game sees of your fingers.", "Open the check", () => Outside(MenuHooks.TrackpadCheck));
        }
        /// <summary>Everything the hand feels: how hard to press, what clicks, what shakes. Greyed out, with the reason, while the player is on another device.</summary>
        void FeelGroup()
        {
            var live = InputHints.Device == Device.Trackpad; _feelLive = live; var from = _to.childCount; Head("Trackpad feel"); var why = !live ? InputHints.Device == Device.Gamepad ? "You are using a gamepad. Touch the trackpad to change these." : "You are using a mouse. Touch the trackpad to change these." : null;
            if (why != null) { var t = Ui.Text(_to, "Reason", why, 21, Style.Amber); t.Place(Ui.TopLeft, new Vector2(230, -_y + 40), new Vector2(800, 24)); from = _to.childCount; }
            var steps = new[] { "Feather", "Light", "Medium", "Firm", "Custom" };
            if (MenuHooks.TrackpadCalibrate != null || !live) // a pad that cannot measure force has nothing to set here
            {
                Options("Firmness", "How hard you press to fire. Feather is barely a touch, Firm needs a real push.", steps, () => D.trackpadFirmness, v => { if (v == 4 && D.trackpadFireForce <= 0) { _recalibrate = true; return; } D.trackpadFirmness = v; });
                if (D.trackpadScheme == TrackpadScheme.Squeeze) Options("Aim firmness", "How hard you press to raise the sights. Keep it lighter than the trigger.", steps, () => D.trackpadAimFirmness, v => { if (v == 4 && D.trackpadAimForce <= 0) { _recalibrate = true; return; } D.trackpadAimFirmness = v; });
                if (live && MenuHooks.TrackpadForce != null) ForceBar(); Button("Calibrate", "Press the way you like to fire, and the trigger is set to your finger.", "Calibrate", () => _recalibrate = true);
                Toggle("Weapon trigger weight", "Each gun pulls differently: a light sniper, a heavy revolver. Off makes them all the same.", () => D.trackpadWeaponTriggers, v => D.trackpadWeaponTriggers = v);
            }
            if (Haptics.SystemClick is { Supported: true }) Toggle("Silence the Mac's click", "Only while you play, so you feel the game and nothing else. Your normal click always comes back.", () => D.trackpadSilenceClick, v => { D.trackpadSilenceClick = v; if (!v) Haptics.SystemClick?.GiveBack(); });
            Options("Trigger click", "The click you feel at the moment your press counts.", new[] { "Off", "Soft", "Medium", "Strong" }, () => D.trackpadClick, v => { D.trackpadClick = v; Haptics.Play(HapticKind.TriggerBreak); });
            Scale("Vibration", "The strength of everything the pad does. Zero turns it off.", 0, 1, 0.1f, () => D.trackpadHaptics, v => { D.trackpadHaptics = v; _sample = HapticKind.Shot; }, v => v <= 0 ? "Off" : Percent(v)); Scale("Shakes", "Being hit, explosions and heavy footsteps, on top of Vibration.", 0, 1, 0.1f, () => D.trackpadRumble, v => { D.trackpadRumble = v; _sample = HapticKind.HurtHeavy; }, v => v <= 0 ? "Off" : Percent(v));
            Button("Test", "Rest a finger on the pad and feel five samples.", "Play samples", () => { if (_test < 0) { _test = 0; _testAt = 0; } }); _testLabel = ButtonLabel;
            Button("Reset", "Puts this group back to how it came.", "Back to defaults", () => { ResetFeel(); Changed(); _rebuild = true; });
            if (live) return; for (var i = from; i < _to.childCount; i++) { var g = ((RectTransform)_to.GetChild(i)).Fader(); g.alpha = 0.38f; g.interactable = g.blocksRaycasts = false; }
        }
        static void ResetFeel() { var n = GameSettings.Fresh(); var d = D; d.trackpadFirmness = n.trackpadFirmness; d.trackpadAimFirmness = n.trackpadAimFirmness; d.trackpadWeaponTriggers = n.trackpadWeaponTriggers; d.trackpadSilenceClick = n.trackpadSilenceClick; d.trackpadClick = n.trackpadClick; d.trackpadHaptics = n.trackpadHaptics; d.trackpadRumble = n.trackpadRumble; }

        static readonly (string name, Action play)[] Samples =
        {
            ("Pistol", () => Haptics.Play(HapticKind.Shot, 1, WeaponCatalog.Get("p9"))), ("Sniper rifle", () => Haptics.Play(HapticKind.ShotHeavy, 1, WeaponCatalog.Get("longbow"))), ("Shotgun", () => Haptics.Play(HapticKind.ShotHeavy, 1, WeaponCatalog.Get("spx"))),
            ("Being hit", () => { Haptics.Play(HapticKind.HurtHeavy); Haptics.Shake(RumbleLane.Damage, 0.7f, 0.35f); }), ("Explosion", () => { Haptics.Play(HapticKind.Explosion); Haptics.Shake(RumbleLane.Blast, 1, 0.8f); })
        };
        int _test = -1; float _testAt; TextMeshProUGUI _testLabel; HapticKind? _sample; bool _feelLive;
        void PlaySamples(float dt)
        {
            // A slider's sample waits for the new strength to reach the engine.
            if (_sample is { } k && !_dirty) { _sample = null; Haptics.Play(k, 1, WeaponCatalog.Get("p9")); }
            if (_test < 0) return; _testAt -= dt; if (_testAt > 0) return; if (_test >= Samples.Length) { _test = -1; if (_testLabel) _testLabel.text = "Play samples"; return; } if (_testLabel) _testLabel.text = Samples[_test].name; Samples[_test].play(); _test++; _testAt = 1.1f;
        }
        /// <summary>Steps aside for a screen of the trackpad module, then shows the page afresh: it may have changed settings.</summary>
        void Outside(Action<Action> open) { if (_dirty) { _dirty = false; GameSettings.Save(); } _away = true; Root.Show(false); open(() => { if (!_away) return; _away = false; _cameBack = Time.frameCount; Root.Show(true); Rebuild(); }); } // the Esc that closed it must not close this page too
        void Calibrate() => Outside(MenuHooks.TrackpadCalibrate);
        /// <summary>Live: marks light up with the force on the pad, the amber post stands where the trigger breaks.</summary>
        void ForceBar()
        {
            var row = Rows.Base(_to, _y, "Your press", "Press the pad and watch: the trigger fires where the marks reach the amber post.", Help); _y += Rows.H; _force = Ui.Add<Ticks>(row.Side, "Force", Style.Paper); _force.Place(Ui.Left, Vector2.zero, new Vector2(400, 26)); _force.Spacing = 10; _force.MarkWidth = 3; _force.Off = Style.Paper.A(0.24f); _force.Set(41, 0); _forcePost = Ui.Line(row.Side, "Fires", Style.Amber); _forcePost.Place(Ui.Left, Vector2.zero, new Vector2(5, 42), Ui.Center);
        }
        Ticks _force; Shape _forcePost; float _forceShown, _postAt = -1; bool _away, _recalibrate, _rebuild, _measures; int _cameBack = -1;
        void PaintForce(float dt)
        {
            if (!_force || MenuHooks.TrackpadForce == null) return; var f = MenuHooks.TrackpadForce(); _forceShown = f.x > _forceShown ? f.x : Smooth.Damp(_forceShown, f.x, 0.05f, dt); _force.Set(41, Mathf.RoundToInt(Mathf.Clamp01(_forceShown) * 41)); var past = f.x >= f.y && f.x > 0; var c = past ? Style.Amber : Style.Paper; if (_force.color != c) _force.color = c;
            var x = 1.5f + Mathf.Clamp01(f.y) * 40 * Ticks.Snap(10, _force.canvas.scaleFactor); if (Mathf.Abs(x - _postAt) > 0.05f) { _postAt = x; _forcePost.rectTransform.anchoredPosition = new Vector2(x, 0); }
        }
        void PaintCards() { foreach (var c in _cards) c.mark.enabled = c.s == D.trackpadScheme; }
        void MousePage(Transform to)
        {
            Scale("Sensitivity", "How far the view turns when the mouse moves. The pointer speed of your Mac makes no difference here.", 0.5f, 20, 0.25f, () => D.sensitivity, v => D.sensitivity = v, v => v.ToString("0.00")); Scale("While aiming", "Multiplies the sensitivity with the sights up.", 0.3f, 2, 0.05f, () => D.adsSensitivity, v => D.adsSensitivity = v, Times); Scale("While scoped", "Multiplies the sensitivity through a scope.", 0.3f, 2, 0.05f, () => D.scopeSensitivity, v => D.scopeSensitivity = v, Times); Options("Aim button", "Hold it down, or press once to raise and once to lower.", new[] { "Hold", "Toggle" }, () => D.toggleAds ? 1 : 0, v => D.toggleAds = v == 1); Options("Pointing device", "Automatic follows whatever you are using.", new[] { "Automatic", "Trackpad", "Mouse" }, () => D.pointer, v => D.pointer = v);
        }
        void GamepadPage(Transform to) { Scale("Sensitivity", "Speed of the right stick.", 0.3f, 3, 0.05f, () => D.gamepadSensitivity, v => D.gamepadSensitivity = v, Times); Scale("While aiming", "Multiplies the sensitivity with the sights up.", 0.3f, 2, 0.05f, () => D.adsSensitivity, v => D.adsSensitivity = v, Times); Toggle("Aim help", "Slows the stick near a target. Only for a gamepad.", () => D.aimAssist, v => D.aimAssist = v); }
        void GamePage(Transform to)
        {
            Head("View"); Scale("Field of view", "How wide you see. Wider feels faster and makes targets smaller.", 65, 120, 1, () => D.fov, v => D.fov = v, v => Mathf.RoundToInt(v) + "°"); Scale("HUD size", "Size of everything on screen during a match.", 0.7f, 1.3f, 0.05f, () => D.hudScale, v => D.hudScale = v, Percent); Toggle("Crosshair outline", "A dark edge that keeps the crosshair visible against bright sky.", () => D.streamerCrosshair, v => D.streamerCrosshair = v); Toggle("Blood", "Blood in the world and on the edge of the screen.", () => D.bloodAndGore, v => D.bloodAndGore = v); Toggle("Frame rate", "Shows frames per second in the corner.", () => D.showFps, v => D.showFps = v);
            Head("Movement"); Toggle("Automatic sprint", "Run at full speed whenever you push forward.", () => D.autoSprint, v => D.autoSprint = v); Options("Crouch", "Hold the key, or press once to go down and once to get up.", new[] { "Hold", "Toggle" }, () => D.toggleCrouch ? 1 : 0, v => D.toggleCrouch = v == 1); Toggle("Invert look", "Move up to look down.", () => D.invertY, v => D.invertY = v);
            Head("Matches"); Toggle("Kill cams", "After you die, see it through the eyes of whoever got you. Press to skip one.", () => D.killCams, v => D.killCams = v); Head("Testing"); Button("Test report", "A text file about your Mac, your settings and how the game ran. No names in it, and nothing is sent.", "Save to Desktop", TestReport.Begin); _reportLabel = ButtonLabel;
        }
        TextMeshProUGUI _reportLabel;
        void PicturePage(Transform to)
        {
            Options("Quality", "Sets shadows, fog, edges and sharpness together.", new[] { "Performance", "Balanced", "High", "Ultra" }, () => D.quality, v => D.quality = v); Scale("Resolution scale", "Lower is faster and softer. 100 % is the native look of the quality level.", 0.5f, 1, 0.05f, () => D.renderScale, v => D.renderScale = v, Percent); Toggle("Full screen", "Use the whole display.", () => D.fullscreen, v => { D.fullscreen = v; Screen.fullScreenMode = v ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed; });
            Toggle("Vertical sync", "Stops tearing. Turn it off for the quickest response.", () => D.vsync, v => D.vsync = v); var caps = new[] { 0, 60, 90, 120, 144 }; Options("Frame limit", "Caps the frame rate when vertical sync is off.", new[] { "None", "60", "90", "120", "144" }, () => Mathf.Max(0, Array.IndexOf(caps, D.fpsCap)), v => D.fpsCap = caps[v]); Scale("Brightness", "Raise it if the asylum is too dark to see.", -1, 1, 0.1f, () => D.brightness, v => D.brightness = v, v => v == 0 ? "0" : v.ToString("+0.0;−0.0")); Toggle("Film grain", "A fine texture over the picture.", () => D.filmGrain, v => D.filmGrain = v); Toggle("Motion blur", "Smears fast turns. Off is clearer.", () => D.motionBlur, v => D.motionBlur = v);
        }
        void SoundPage(Transform to) { Scale("Overall", "Everything.", 0, 1, 0.05f, () => D.master, v => D.master = v, Percent); Scale("Effects", "Guns, footsteps, hits.", 0, 1, 0.05f, () => D.sfx, v => D.sfx = v, Percent); Scale("Music", "Menus, round starts, the end of a match.", 0, 1, 0.05f, () => D.music, v => D.music = v, Percent); Scale("Voices", "Soldiers and the undead.", 0, 1, 0.05f, () => D.voice, v => D.voice = v, Percent); }

        void KeysPage(Transform to)
        {
            var b = Bindings.Current; if (b == null || b.Actions == null || b.Actions.Count == 0) { Ui.Text(to, "None", "Keys cannot be changed in this build.", 25, Style.Steel).Place(Ui.TopLeft, new Vector2(24, -20), new Vector2(800, 30)); _y = 80; return; }
            string group = null; foreach (var a in b.Actions)
            {
                if (a.Group != group) { group = a.Group; Head(group); if (_y < 60) { var k = Ui.Text(to, "K", "Keyboard", 19, Style.Steel, Face.Text, TextAlignmentOptions.Capline); k.rectTransform.anchorMin = k.rectTransform.anchorMax = new Vector2(0.62f, 1); k.rectTransform.anchoredPosition = new Vector2(0, -24); var g = Ui.Text(to, "G", "Gamepad", 19, Style.Steel, Face.Text, TextAlignmentOptions.Capline); g.rectTransform.anchorMin = g.rectTransform.anchorMax = new Vector2(0.86f, 1); g.rectTransform.anchoredPosition = new Vector2(0, -24); } }
                var id = a.Id; var row = Rows.Base(to, _y, a.Label, "Press to choose, then press the new key. Esc keeps the old one.", Help); TextMeshProUGUI Cell(bool pad, float x0, float x1)
                {
                    var c = Ui.Rect(row.Side, pad ? "Pad" : "Key"); c.anchorMin = new Vector2(x0, 0.5f); c.anchorMax = new Vector2(x1, 0.5f); c.offsetMin = new Vector2(3, -23); c.offsetMax = new Vector2(-3, 23); var p = Ui.Box(c, "Plate", Style.Ink.A(0.45f), 3, 1.4f, Style.Paper.A(0.22f)); p.Fill(); var t = Ui.Text(c, "Name", b.KeyName(id, pad) ?? "–", 22, Style.Paper, Face.Text, TextAlignmentOptions.Capline); t.Fill(); Tap.Make(c, () => Listen(t, id, pad), on => p.color = on ? Style.Paper.A(0.24f) : Style.Ink.A(0.45f)); return t;
                }
                var key = Cell(false, 0, 0.6f); var button = Cell(true, 0.6f, 1); row.Item.Click = () => { var g = InputHints.Device == Device.Gamepad; Listen(g ? button : key, id, g); }; _y += Rows.H;
            }
            _y += 20; Button("Defaults", "Every key back to how it came.", "Reset all keys", () => { b.ResetAll(); _rebuild = true; });
        }
        static bool HandsOff => Keyboard.current is not { anyKey: { isPressed: true } } && Mouse.current is not { leftButton: { isPressed: true } } && (Gamepad.current is not { } g || !g.buttonSouth.isPressed && g.dpad.value == Vector2.zero);
        void Listen(TextMeshProUGUI cell, string id, bool pad)
        {
            var b = Bindings.Current; if (b == null || !Listens) return; _waiting = (cell, id, pad); cell.text = pad ? "Press a button" : "Press a key"; cell.color = Style.Amber; Services.Audio.Play2D(Cues.UiClick);
            b.StartRebind(id, pad, done => { _waiting = null; _hush = true; _cameBack = Time.frameCount; if (cell) { cell.text = b.KeyName(id, pad) ?? "–"; cell.color = Style.Paper; } Services.Audio.Play2D(done ? Cues.UiConfirm : Cues.UiBack); if (done && cell) Rebuild(); });
        }
    }
}
