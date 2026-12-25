using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.UI;

namespace Hardscope
{
    public enum Device { Trackpad, Mouse, Gamepad }

    /// <summary>What the player is holding, and how to show a control on it: a drawn gesture for the pad, a key cap for a key.</summary>
    public static class InputHints
    {
        public static Device Device { get; private set; } = Device.Trackpad;
        public static int Version { get; private set; }
        static bool _pad; static Gamepad _held;
        /// <summary>Shows hints for this device whatever is plugged in. For pictures.</summary>
        public static Device? Forced;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Device = Device.Trackpad; Version = 0; Forced = null; _pad = false; _held = null; _names.Clear(); }
        public static void Poll()
        {
            var g = Gamepad.current; if (g != _held) { _held = g; Forget(); } // another make has other names on its buttons
            if (g != null && (g.leftStick.value.sqrMagnitude > 0.2f || g.rightStick.value.sqrMagnitude > 0.2f || g.buttonSouth.isPressed || g.buttonEast.isPressed || g.rightTrigger.value > 0.4f || g.dpad.value.sqrMagnitude > 0.2f)) _pad = true;
            else if (Keyboard.current is { anyKey: { isPressed: true } } || Mouse.current != null && (Mouse.current.delta.value.sqrMagnitude > 4 || Mouse.current.leftButton.isPressed)) _pad = false;
            var d = _pad ? Device.Gamepad : Trackpad.Current == null || Trackpad.Active ? Device.Trackpad : Device.Mouse; if (Forced is { } f) d = f; if (d == Device) return; Device = d; Bindings.OnGamepad = d == Device.Gamepad; Forget();
        }

        /// <summary>Picture for an action, or null when it is a key: then use Key.</summary>
        public static string Picture(string action)
        {
            if (action.StartsWith("pad_")) return action; // a gesture asked for by name
            if (Device == Device.Gamepad) return null; var pad = Device == Device.Trackpad;
            switch (action)
            {
                case "look": return pad ? "pad_look" : null;
                case "aim":
                    if (!pad) return Key(action) == "Mouse 2" ? "mouse_right" : null;
                    return GameSettings.Data.trackpadScheme switch { TrackpadScheme.TwoFinger => "pad_aim", TrackpadScheme.Squeeze => "pad_press", TrackpadScheme.Toggle => "pad_tap2", _ => null };
                case "fire": return pad ? GameSettings.Data.trackpadScheme == TrackpadScheme.Squeeze ? "pad_deep" : "pad_press" : Key(action) == "Mouse 1" ? "mouse_left" : null;
                case "zoom": return pad ? "pad_spread" : null;
                case "scroll": return pad ? "pad_scroll" : "mouse_wheel";
                default: return null;
            }
        }
        static string Fallback(string action, bool pad) => action switch
        {
            "use" => pad ? "X" : "F", "reload" => pad ? "X" : "R", "melee" => pad ? "R3" : "V", "scoreboard" => pad ? "View" : "Tab", "streak1" => pad ? "Up" : "3", "streak2" => pad ? "Right" : "4", "streak3" => pad ? "Down" : "5", "streak4" => pad ? "Left" : "6",
            "aim" => pad ? "LT" : Device == Device.Trackpad ? "Option" : "Mouse 2", "aimkey" => "Option", "fire" => pad ? "RT" : "Mouse 1", "sprint" => pad ? "L3" : "Shift", "zoom" => "R3", "jump" => pad ? "A" : "Space", "crouch" => pad ? "B" : "C", "prone" => pad ? "B" : "Ctrl", "lethal" => pad ? "RB" : "G", "tactical" => pad ? "LB" : "Q", "swap" => pad ? "Y" : "1 / 2", _ => "?"
        };
        static readonly System.Collections.Generic.Dictionary<string, string> _names = new();
        /// <summary>The key's name on the device in use. Remembered, because the bindings spell it out anew on every call and hints ask every frame.</summary>
        public static string Key(string action)
        {
            if (_names.TryGetValue(action, out var name)) return name; if (action.StartsWith("menu_")) return _names[action] = MenuKey(action); var pad = Device == Device.Gamepad; name = Bindings.Key(action == "aim" ? Device == Device.Trackpad ? "aimkey" : "ads" : action, Fallback(action, pad), pad); if (Bindings.Current != null) _names[action] = name; return name;
        }
        /// <summary>The menus' own keys, which cannot be rebound: menu_ok, menu_back, menu_previous, menu_next, and menu_dpad for left and right.</summary>
        static string MenuKey(string action)
        {
            var sony = _held is DualShockGamepad; var k = Keyboard.current; string Printed(Key key) { var n = k?[key].displayName; return string.IsNullOrEmpty(n) ? key.ToString() : n.ToUpperInvariant(); } // the letter on this keyboard, wherever it sits
            if (Device == Device.Gamepad) return action switch { "menu_ok" => sony ? "Cross" : "A", "menu_back" => sony ? "Circle" : "B", "menu_previous" => sony ? "L1" : "LB", "menu_next" => sony ? "R1" : "RB", _ => "D-Pad" };
            return action switch { "menu_ok" => "Return", "menu_back" => "Esc", "menu_previous" => Printed(UnityEngine.InputSystem.Key.Q), "menu_next" => Printed(UnityEngine.InputSystem.Key.E), _ => "?" };
        }
        /// <summary>A key was rebound, or a setting changed that hints depend on: every hint looks itself up again.</summary>
        public static void Forget() { _names.Clear(); Version++; }
    }

    /// <summary>A control hint: key cap or gesture, sized by its height. Rebuilds itself when the device or the binding changes.</summary>
    public class KeyHint
    {
        public readonly RectTransform Rect; readonly Shape _cap; readonly TextMeshProUGUI _key; readonly Image _pic; readonly float _h; string _action, _shown; int _version = -1; Color _c = Style.Paper;
        /// <summary>Current width in units.</summary>
        public float Width { get; private set; }
        public Shape Cap => _cap;
        public KeyHint(Transform parent, float height, string action = null, bool world = false)
        {
            _h = height; Rect = Ui.Rect(parent, "Key", Ui.Left, Vector2.zero, new Vector2(height, height), Ui.Left);
            _cap = Ui.Box(Rect, "Cap", Style.Ink.A(0.55f), height * 0.16f, 1.8f, Style.Paper.A(0.85f)); _cap.Fill();
            _key = Ui.Text(Rect, "Label", "", height * 0.56f, Style.Paper, Face.Text, TextAlignmentOptions.Capline, world); _key.Fill();
            _pic = Ui.Add<Image>(Rect, "Gesture", Style.Paper); _pic.preserveAspect = true; _pic.Fill(); if (world) _pic.Edge(); if (action != null) Set(action);
        }
        public void Tint(Color c) { if (_c == c) return; _c = c; _key.color = c; _pic.color = c; _cap.Second = c.A(0.85f); }
        /// <summary>Returns true when its width may have changed.</summary>
        public bool Set(string action)
        {
            var key = InputHints.Key(action); if (_action == action && _version == InputHints.Version && ReferenceEquals(key, _shown)) return false; _action = action; _version = InputHints.Version; _shown = key;
            var pic = InputHints.Picture(action); var on = pic != null && IconSet.Get(pic); var arrow = on ? -1 : key switch { "D-Pad Right" => 0, "D-Pad Up" => 90, "D-Pad Left" => 180, "D-Pad Down" => 270, _ => -1 }; _cap.enabled = !on; _key.enabled = !on && arrow < 0; _pic.enabled = on || arrow >= 0;
            var inset = arrow < 0 ? 0 : _h * 0.24f; _pic.Fill(inset, inset, inset, inset); _pic.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Max(0, arrow)); if (arrow >= 0) { _pic.SetIcon("chevron"); Width = _h; } else if (on) { _pic.SetIcon(pic); Width = _h * (pic.StartsWith("pad") ? 1.5f : 1f); } else { _key.text = key; Width = Mathf.Max(_h, _key.GetPreferredValues(key).x + _h * 0.5f); }
            Rect.sizeDelta = new Vector2(Width, _h); return true;
        }
    }
}
