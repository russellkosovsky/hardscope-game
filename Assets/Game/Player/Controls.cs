using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;

namespace Hardscope
{
    /// <summary>
    /// All key, mouse and gamepad bindings: defaults, rebinding, names for hints, and reading them into a PlayerCommand.
    /// Laid out for a left hand on a MacBook keyboard with the right hand on the trackpad: everything but look, aim and fire is within reach of WASD.
    /// </summary>
    public sealed class Controls : IInputBindings, ICommandSource
    {
        const string WheelUp = "<Mouse>/scroll/up", WheelDown = "<Mouse>/scroll/down";

        sealed class Bind
        {
            public string Id, Label, Group, Pad, DefaultPad; public string[] Keys, DefaultKeys;
            public InputAction Key, Mouse, Gamepad; public bool Up, Down;
        }
        [Serializable] class Saved { public List<Entry> list = new(); }
        [Serializable] class Entry { public string id, path; public bool pad; }

        public static Controls Current { get; private set; }
        readonly List<Bind> _all = new(); readonly Dictionary<string, Bind> _byId = new(); readonly List<BindableAction> _actions = new();
        readonly Bind _forward, _back, _left, _right, _jump, _sprint, _crouch, _prone, _fire, _ads, _aimKey, _reload, _melee, _use, _lethal, _tactical, _slot1, _slot2, _swap, _next, _previous, _inspect, _zoom, _streak4;
        Bind _rebinding; bool _rebindPad; Action<bool> _rebindDone; int _rebindFrame; bool _rebindEscaped;
        bool _aimLatched, _padSprint, _pad; float _padCrouch, _wheel, _wheelRest, _padTurn;

        public IReadOnlyList<BindableAction> Actions => _actions;

        // Before the first scene, so the main menu can list the keys too.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install() { Current?.Dispose(); Bindings.Current = Current = new Controls(); QualitySettings.maxQueuedFrames = 1; }

        Controls()
        {
            _forward = Add("forward", "Forward", "Movement", null, "<Keyboard>/w"); _back = Add("back", "Back", "Movement", null, "<Keyboard>/s"); _left = Add("left", "Left", "Movement", null, "<Keyboard>/a"); _right = Add("right", "Right", "Movement", null, "<Keyboard>/d");
            _jump = Add("jump", "Jump, mantle", "Movement", "<Gamepad>/buttonSouth", "<Keyboard>/space"); _sprint = Add("sprint", "Sprint, hold breath", "Movement", "<Gamepad>/leftStickPress", "<Keyboard>/leftShift");
            _crouch = Add("crouch", "Crouch, slide", "Movement", "<Gamepad>/buttonEast", "<Keyboard>/c"); _prone = Add("prone", "Prone", "Movement", null, "<Keyboard>/leftCtrl", "<Keyboard>/z");
            _fire = Add("fire", "Fire (mouse)", "Combat", "<Gamepad>/rightTrigger", "<Mouse>/leftButton"); _ads = Add("ads", "Aim (mouse)", "Combat", "<Gamepad>/leftTrigger", "<Mouse>/rightButton"); _aimKey = Add("aimkey", "Aim (left hand)", "Combat", null, "<Keyboard>/leftAlt");
            _reload = Add("reload", "Reload", "Combat", "<Gamepad>/buttonWest", "<Keyboard>/r"); _melee = Add("melee", "Melee", "Combat", "<Gamepad>/rightStickPress", "<Keyboard>/v", "<Keyboard>/e");
            _lethal = Add("lethal", "Lethal grenade", "Combat", "<Gamepad>/rightShoulder", "<Keyboard>/g"); _tactical = Add("tactical", "Tactical grenade", "Combat", "<Gamepad>/leftShoulder", "<Keyboard>/q");
            _swap = Add("swap", "Swap weapon", "Weapons", "<Gamepad>/buttonNorth", "<Keyboard>/x"); _slot1 = Add("weapon1", "Weapon 1", "Weapons", null, "<Keyboard>/1"); _slot2 = Add("weapon2", "Weapon 2", "Weapons", null, "<Keyboard>/2");
            _next = Add("nextweapon", "Next weapon", "Weapons", null, WheelUp); _previous = Add("prevweapon", "Previous weapon", "Weapons", null, WheelDown);
            _zoom = Add("zoom", "Change scope zoom", "Weapons", "<Gamepad>/dpad/left", "<Keyboard>/t", "<Mouse>/middleButton"); _inspect = Add("inspect", "Inspect weapon", "Weapons", null, "<Keyboard>/b");
            _use = Add("use", "Use, pick up", "Interact", "<Gamepad>/buttonWest", "<Keyboard>/f"); Add("scoreboard", "Scoreboard", "Interact", "<Gamepad>/select", "<Keyboard>/tab");
            Add("streak1", "Killstreak 1", "Interact", "<Gamepad>/dpad/right", "<Keyboard>/3"); Add("streak2", "Killstreak 2", "Interact", "<Gamepad>/dpad/up", "<Keyboard>/4"); Add("streak3", "Killstreak 3", "Interact", "<Gamepad>/dpad/down", "<Keyboard>/5"); _streak4 = Add("streak4", "Killstreak 4", "Interact", "<Gamepad>/dpad/left", "<Keyboard>/6");
            Load(); InputSystem.onAfterUpdate += WatchRebind; Application.quitting += Dispose;
        }

        Bind Add(string id, string label, string group, string pad, params string[] keys)
        {
            var b = new Bind { Id = id, Label = label, Group = group, Pad = pad, DefaultPad = pad, Keys = keys, DefaultKeys = keys };
            _all.Add(b); _byId[id] = b; _actions.Add(new BindableAction { Id = id, Label = label, Group = group }); return b;
        }

        void Dispose()
        {
            InputSystem.onAfterUpdate -= WatchRebind; Application.quitting -= Dispose;
            foreach (var b in _all) { b.Key?.Dispose(); b.Mouse?.Dispose(); b.Gamepad?.Dispose(); }
            if (Current == this) Current = null;
        }

        // ---------------------------------------------------------------- bindings

        void Load()
        {
            foreach (var b in _all) { b.Keys = b.DefaultKeys; b.Pad = b.DefaultPad; }
            var json = GameSettings.Data.bindings;
            if (!string.IsNullOrEmpty(json))
                try { foreach (var e in JsonUtility.FromJson<Saved>(json).list) if (_byId.TryGetValue(e.id, out var b)) { if (e.pad) b.Pad = e.path; else b.Keys = string.IsNullOrEmpty(e.path) ? Array.Empty<string>() : e.path.Split('|'); } }
                catch (Exception e) { Debug.LogWarning("Bindings reset: " + e.Message); }
            foreach (var b in _all) Apply(b);
        }

        void Save()
        {
            var s = new Saved();
            foreach (var b in _all)
            {
                if (b.Keys != b.DefaultKeys) s.list.Add(new Entry { id = b.Id, path = string.Join("|", b.Keys) });
                if (b.Pad != b.DefaultPad) s.list.Add(new Entry { id = b.Id, path = b.Pad, pad = true });
            }
            GameSettings.Data.bindings = s.list.Count == 0 ? "" : JsonUtility.ToJson(s); GameSettings.Save();
        }

        /// <summary>One action per kind of device, so mouse buttons can be ignored while the trackpad is in use.</summary>
        static void Apply(Bind b)
        {
            b.Key?.Dispose(); b.Mouse?.Dispose(); b.Gamepad?.Dispose(); b.Key = b.Mouse = b.Gamepad = null; b.Up = b.Down = false;
            foreach (var path in b.Keys)
            {
                if (path == WheelUp) b.Up = true; else if (path == WheelDown) b.Down = true;
                else if (path.StartsWith("<Mouse>")) (b.Mouse ??= new InputAction(b.Id, InputActionType.Button)).AddBinding(path);
                else (b.Key ??= new InputAction(b.Id, InputActionType.Button)).AddBinding(path);
            }
            if (!string.IsNullOrEmpty(b.Pad)) (b.Gamepad = new InputAction(b.Id, InputActionType.Button)).AddBinding(b.Pad);
            b.Key?.Enable(); b.Mouse?.Enable(); b.Gamepad?.Enable();
        }

        /// <summary>To the keys of a new player, which the house settings may have changed.</summary>
        public void ResetAll() { GameSettings.Data.bindings = GameSettings.Fresh().bindings; Load(); GameSettings.Save(); }

        public void StartRebind(string actionId, bool gamepad, Action<bool> done)
        {
            CancelRebind(); if (!_byId.TryGetValue(actionId, out _rebinding)) { done?.Invoke(false); return; }
            _rebindPad = gamepad; _rebindDone = done; _rebindFrame = Time.frameCount; _rebindEscaped = false;
        }

        public void CancelRebind() { if (_rebinding != null) FinishRebind(null); }

        void FinishRebind(string path)
        {
            var b = _rebinding; var done = _rebindDone; _rebinding = null; _rebindDone = null;
            if (path != null)
            {
                // The key moves here; whatever held it before is left unbound rather than doing two things at once.
                foreach (var o in _all)
                {
                    if (o == b) continue;
                    if (_rebindPad) { if (o.Pad == path && !(o == _use || o == _reload || o == _zoom && b == _streak4 || o == _streak4 && b == _zoom)) { o.Pad = ""; Apply(o); } }
                    else if (Array.IndexOf(o.Keys, path) >= 0) { o.Keys = Array.FindAll(o.Keys, k => k != path); Apply(o); }
                }
                if (_rebindPad) b.Pad = path; else b.Keys = new[] { path };
                Apply(b); Save();
            }
            done?.Invoke(path != null);
        }

        void WatchRebind()
        {
            // Not on the frame it was asked for: that press is the click on the settings row.
            if (_rebinding == null || Time.frameCount <= _rebindFrame) return;
            // Escape cancels a frame late: the menu sees the same press and must still find a rebind to cancel, or it would close itself.
            var keys = Keyboard.current; if (_rebindEscaped) { FinishRebind(null); return; } if (keys != null && keys.escapeKey.wasPressedThisFrame) { _rebindEscaped = true; return; }
            if (_rebindPad)
            {
                var pad = Gamepad.current; if (pad == null) return;
                foreach (var c in pad.allControls) if (c is ButtonControl { synthetic: false, wasPressedThisFrame: true } && c.parent is not StickControl) { FinishRebind("<Gamepad>" + c.path.Substring(pad.path.Length)); return; }
                return;
            }
            if (keys != null) foreach (var k in keys.allKeys) if (k != null && k.wasPressedThisFrame) { FinishRebind("<Keyboard>/" + k.name); return; }
            var mouse = Mouse.current; if (mouse == null) return;
            foreach (var c in mouse.allControls) if (c is ButtonControl { synthetic: false, wasPressedThisFrame: true }) { FinishRebind("<Mouse>/" + c.name); return; }
            var y = mouse.scroll.ReadValue().y; if (!Trackpad.Active && Mathf.Abs(y) > 0.5f) FinishRebind(y > 0 ? WheelUp : WheelDown);
        }

        public string KeyName(string actionId, bool gamepad)
        {
            if (!_byId.TryGetValue(actionId, out var b)) return null;
            if (gamepad) return PadName(b.Pad);
            return b.Keys.Length == 0 ? null : KeyboardName(b.Keys[0]);
        }

        static string PadName(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            var sony = Gamepad.current is DualShockGamepad;
            return path.Substring(path.IndexOf('/') + 1) switch
            {
                "buttonSouth" => sony ? "Cross" : "A", "buttonEast" => sony ? "Circle" : "B", "buttonWest" => sony ? "Square" : "X", "buttonNorth" => sony ? "Triangle" : "Y",
                "leftTrigger" => sony ? "L2" : "LT", "rightTrigger" => sony ? "R2" : "RT", "leftShoulder" => sony ? "L1" : "LB", "rightShoulder" => sony ? "R1" : "RB", "leftStickPress" => sony ? "L3" : "LS", "rightStickPress" => sony ? "R3" : "RS",
                "start" => sony ? "Options" : "Menu", "select" => sony ? "Create" : "View", "dpad/up" => "D-Pad Up", "dpad/down" => "D-Pad Down", "dpad/left" => "D-Pad Left", "dpad/right" => "D-Pad Right", var other => other
            };
        }

        static string KeyboardName(string path)
        {
            switch (path)
            {
                case WheelUp: return "Wheel Up"; case WheelDown: return "Wheel Down";
                case "<Mouse>/leftButton": return "Mouse 1"; case "<Mouse>/rightButton": return "Mouse 2"; case "<Mouse>/middleButton": return "Mouse 3"; case "<Mouse>/backButton": return "Mouse 4"; case "<Mouse>/forwardButton": return "Mouse 5";
            }
            var key = path.Substring(path.IndexOf('/') + 1);
            switch (key)
            {
                case "leftShift": return "Shift"; case "rightShift": return "Right Shift"; case "leftCtrl": return "Control"; case "rightCtrl": return "Right Control"; case "leftAlt": return "Option"; case "rightAlt": return "Right Option";
                case "leftMeta": return "Command"; case "rightMeta": return "Right Command"; case "space": return "Space"; case "tab": return "Tab"; case "capsLock": return "Caps Lock"; case "enter": return "Return"; case "backspace": return "Delete";
            }
            // The letter printed on the key in the current layout.
            var c = Keyboard.current?.TryGetChildControl<KeyControl>(key); var shown = c?.displayName; if (string.IsNullOrEmpty(shown)) shown = key;
            return shown.Length == 1 ? shown.ToUpperInvariant() : char.ToUpperInvariant(shown[0]) + shown.Substring(1);
        }

        // ---------------------------------------------------------------- reading

        // While the pad is in use its two-finger presses arrive as right clicks, taps as left clicks and scrolls as wheel turns: all noise.
        static bool Held(Bind b) => b.Key != null && b.Key.IsPressed() || b.Mouse != null && !Trackpad.Active && b.Mouse.IsPressed() || b.Gamepad != null && b.Gamepad.IsPressed();
        static bool Down(Bind b) => b.Key != null && b.Key.WasPressedThisFrame() || b.Mouse != null && !Trackpad.Active && b.Mouse.WasPressedThisFrame() || b.Gamepad != null && b.Gamepad.WasPressedThisFrame();
        static void Read(Bind b, ref Button to) => to.Set(Held(b), Down(b));

        public bool Held(string actionId) => _byId.TryGetValue(actionId, out var b) && !Zooming(b) && Held(b);
        public bool Down(string actionId) => _byId.TryGetValue(actionId, out var b) && !Zooming(b) && Down(b);
        /// <summary>A pad has no button to spare, so the fourth killstreak shares one with the scope's zoom: with a scope at the eye it zooms, otherwise it calls.</summary>
        bool Zooming(Bind b) => b == _streak4 && b.Pad == _zoom.Pad && HudState.ScopeOverlay && b.Gamepad != null && b.Gamepad.IsPressed();

        /// <summary>Drops latched states (toggled aim, stick sprint): on death, spawn and in menus.</summary>
        public void ClearLatches() { _aimLatched = _padSprint = false; _padCrouch = 0f; }

        public void Read(ref PlayerCommand c, float dt)
        {
            var data = GameSettings.Data; var pad = Gamepad.current;
            var move = new Vector2((Held(_right) ? 1 : 0) - (Held(_left) ? 1 : 0), (Held(_forward) ? 1 : 0) - (Held(_back) ? 1 : 0)); if (move.sqrMagnitude > 1f) move.Normalize();
            var stick = pad != null ? Curved(pad.leftStick.ReadValue(), 1f) : Vector2.zero; var right = pad != null ? pad.rightStick.ReadValue() : Vector2.zero;
            var mouse = Mouse.current; var delta = RawMouse.Read(mouse != null ? mouse.delta.ReadValue() : Vector2.zero);
            if (stick.sqrMagnitude > 0.01f || right.sqrMagnitude > 0.04f || pad != null && (pad.rightTrigger.isPressed || pad.leftTrigger.isPressed || pad.buttonSouth.isPressed)) _pad = true;
            else if (move != Vector2.zero || delta.sqrMagnitude > 4f || Trackpad.Active) _pad = false;
            c.Gamepad = _pad; c.Move = move == Vector2.zero ? stick : move;

            var scale = 0.022f * data.sensitivity; var look = delta * scale + StickLook(right, data.gamepadSensitivity, dt); if (data.invertY) look.y = -look.y; c.Look = look;

            Read(_jump, ref c.Jump); Read(_reload, ref c.Reload); Read(_melee, ref c.Melee); Read(_use, ref c.Use); Read(_lethal, ref c.Lethal); Read(_tactical, ref c.Tactical); Read(_inspect, ref c.Inspect); Read(_zoom, ref c.Zoom); Read(_swap, ref c.Swap); Read(_crouch, ref c.Crouch); Read(_prone, ref c.Prone);

            // On a stick, sprint stays on until the stick lets go, and holding crouch goes prone.
            if (_pad) { if (Down(_sprint)) _padSprint = true; if (c.Move.y < 0.3f) _padSprint = false; c.Sprint.Set(_padSprint || Held(_sprint), Down(_sprint)); }
            else Read(_sprint, ref c.Sprint);
            if (_pad && _crouch.Gamepad != null && _crouch.Gamepad.IsPressed()) { var before = _padCrouch; _padCrouch += dt; if (before < 0.35f && _padCrouch >= 0.35f) c.Prone.Down = true; } else _padCrouch = 0f;

            if (Trackpad.Active)
            {
                var t = Trackpad.Current; c.Fire.Set(t.FireHeld, t.FirePressed);
                var aim = t.AimHeld || Held(_aimKey); c.Ads.Set(aim, aim && !c.Ads.Held); _aimLatched = false;
                if (t.ZoomToggled) c.Zoom.Down = true;
            }
            else
            {
                Read(_fire, ref c.Fire);
                var down = Down(_ads) || Down(_aimKey); var held = Held(_ads) || Held(_aimKey);
                if (data.toggleAds) { if (down) _aimLatched = !_aimLatched; if (c.Reload.Down || c.Melee.Down || c.Swap.Down || c.Lethal.Down || c.Tactical.Down) _aimLatched = false; held = _aimLatched; down = held && !c.Ads.Held; }
                c.Ads.Set(held, down);
            }

            c.Slot = Down(_slot1) ? 1 : Down(_slot2) ? 2 : 0; c.Wheel = Down(_next) ? 1 : Down(_previous) ? -1 : 0;
            // One notch, one swap: smooth-scrolling wheels send a stream of tiny steps.
            _wheelRest -= dt; if (mouse != null && !Trackpad.Active) { var y = mouse.scroll.ReadValue().y; _wheel = y == 0f ? Mathf.MoveTowards(_wheel, 0f, dt * 4f) : _wheel + y; }
            else _wheel = 0f;
            if (Mathf.Abs(_wheel) < 0.4f) return;
            if (_wheelRest <= 0f)
            {
                var up = _wheel > 0f; _wheelRest = 0.16f;
                if (up ? _next.Up : _next.Down) c.Wheel = 1; else if (up ? _previous.Up : _previous.Down) c.Wheel = -1;
                Wheel(_melee, up, ref c.Melee); Wheel(_jump, up, ref c.Jump); Wheel(_use, up, ref c.Use); Wheel(_swap, up, ref c.Swap); Wheel(_zoom, up, ref c.Zoom);
            }
            _wheel = 0f;
        }

        static void Wheel(Bind b, bool up, ref Button to) { if (up ? b.Up : b.Down) to.Down = true; }

        static Vector2 Curved(Vector2 v, float power)
        {
            var m = v.magnitude; if (m < 0.12f) return Vector2.zero;
            return v / m * Mathf.Pow(Mathf.InverseLerp(0.12f, 0.95f, m), power);
        }

        Vector2 StickLook(Vector2 raw, float sensitivity, float dt)
        {
            var v = Curved(raw, 1.9f); if (v == Vector2.zero) { _padTurn = 0f; return v; }
            // Held hard over, the turn builds up: fine aim in the middle, quick about-turns at the rim.
            _padTurn = raw.sqrMagnitude > 0.88f ? Mathf.Min(1f, _padTurn + dt / 0.35f) : 0f;
            return new Vector2(v.x * Mathf.Lerp(210f, 330f, _padTurn), v.y * 140f) * (sensitivity * dt);
        }
    }
}
