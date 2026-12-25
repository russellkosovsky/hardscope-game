using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardscope
{
    /// <summary>One line that is typed. It starts empty over what was there, dimmed; Enter or a press elsewhere keeps it, Esc does not. While it is on, a page must not listen to the menus' own keys.</summary>
    public class TextEntry
    {
        readonly TextMeshProUGUI _text; readonly int _most; readonly Func<char, bool> _fits; readonly Func<string> _now; readonly Action<string, bool> _done; readonly string _hint; string _typed = ""; bool _hush; float _again; int _since;
        public bool On { get; private set; }
        /// <summary>False also until the key that ended it is let go: it must not press or move anything.</summary>
        public bool Listens => !On && !_hush;
        /// <summary>done: what was typed, and whether it was Enter. Not called when nothing was.</summary>
        public TextEntry(TextMeshProUGUI text, int most, Func<char, bool> fits, Func<string> now, string hint, Action<string, bool> done) { _text = text; _most = most; _fits = fits; _now = now; _hint = hint; _done = done; }
        public void Begin() { if (On) return; On = true; _typed = ""; _since = Time.frameCount; if (Keyboard.current != null) Keyboard.current.onTextInput += Type; Paint(); }
        public void End(bool keep, bool enter = false) { if (!On) return; On = false; _hush = true; if (Keyboard.current != null) Keyboard.current.onTextInput -= Type; var t = _typed.Trim(); if (keep && (t != "" || enter)) _done(t, enter); Paint(); }
        void Type(char c) { if (Keyboard.current is { leftCommandKey: { isPressed: true } } or { rightCommandKey: { isPressed: true } }) return; Put(c); }
        void Put(char c) { if (_typed.Length >= _most || c == ' ' && _typed.Length == 0 || !_fits(c)) return; _typed += c; Paint(); }
        public void Tick()
        {
            var k = Keyboard.current; var g = Gamepad.current; if (_hush && k is not { anyKey: { isPressed: true } } && g is not { buttonSouth: { isPressed: true } }) _hush = false; if (!On || Time.frameCount == _since) return; // the press that asked for it is not the one that ends it
            var now = Time.unscaledTime; if (k != null)
            {
                if ((k.backspaceKey.wasPressedThisFrame || k.backspaceKey.isPressed && now > _again) && _typed.Length > 0) { _again = now + (k.backspaceKey.wasPressedThisFrame ? 0.4f : 0.05f); _typed = _typed[..^1]; }
                if (k.vKey.wasPressedThisFrame && (k.leftCommandKey.isPressed || k.rightCommandKey.isPressed)) foreach (var c in GUIUtility.systemCopyBuffer ?? "") { if (c is '\n' or '\r') break; Put(c); }
            }
            var enter = k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) || g is { buttonSouth: { wasPressedThisFrame: true } }; if (enter || Mouse.current is { leftButton: { wasPressedThisFrame: true } }) { if (enter) Services.Audio.Play2D(Cues.UiConfirm, 0.8f); End(true, enter); } else Paint();
        }
        /// <summary>For a page's CanLeave: true when it may go, false when Esc only ended the typing.</summary>
        public bool Leave() { if (!On) return true; var no = Keyboard.current is { escapeKey: { wasPressedThisFrame: true } } || Gamepad.current is { buttonEast: { wasPressedThisFrame: true } }; End(!no); return !no; }
        public void Paint()
        {
            var had = _now(); var shown = On && _typed != "" ? _typed : had == "" ? _hint : had; var caret = On && Time.unscaledTime % 1f < 0.55f ? "|" : ""; _text.text = On && _typed == "" ? caret + shown : shown + caret; _text.color = On && _typed != "" ? Style.Amber : On || had == "" ? Style.Faint : Style.Paper;
        }
    }
}
