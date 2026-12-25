using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>"[F] Open door": the key, what it does, and a ring that closes while you hold. The same line warns about reloading when nothing else needs it.
    /// It stands in the middle of the picture on whatever is there, white enamel, fire, snow, the player's own gun: so it brings a small plate of ink, just as wide as its words, with a soft rim. On a dark wall one does not see the plate, only that the words are clear.</summary>
    public class PromptPart : HudPart
    {
        readonly RectTransform _root; readonly CanvasGroup _fade; readonly KeyHint _key; readonly TextMeshProUGUI _text; readonly Shape _ring, _ringBack; string _shown, _action; float _hold = -1;
        /// <summary>Room around key and words, and the part of it in which the plate fades out.</summary>
        const float Room = 13, Above = 8, Rim = 7;
        public PromptPart(RectTransform parent)
        {
            _root = Ui.Rect(parent, "Prompt", Ui.Center, new Vector2(0, -176), new Vector2(300, 36), Ui.Center); _fade = _root.Fader(); _fade.alpha = 0; var plate = Ui.Box(_root, "Ground", Style.Ink.A(0.9f), 12); plate.Soft = Rim; plate.Fill(-Room, -Above, -Room - 3, -Above); _key = new KeyHint(_root, 36);
            _ringBack = Ui.Ring(_key.Rect, "HoldBack", Style.Ink.A(0.6f), 6); _ringBack.Place(Ui.Center, Vector2.zero, new Vector2(62, 62)); _ring = Ui.Ring(_key.Rect, "Hold", Style.Amber, 4.4f); _ring.Place(Ui.Center, Vector2.zero, new Vector2(60, 60)); _text = Ui.Text(_root, "Text", "", 24, Style.Paper, Face.Text, TextAlignmentOptions.CaplineLeft, true).Contour(0.5f);
        }
        public override void Clear() { _shown = null; _fade.alpha = 0; }
        public override void Tick(float dt)
        {
            var s = HudState.Alive || HudState.DownedLeft > 0 ? HudState.Prompt : null; var action = "use"; var warn = false; var w = HudState.Weapon;
            if (string.IsNullOrEmpty(s) && HudState.Alive && w && HudState.MagSize > 0 && !HudState.Reloading && w.weaponClass != WeaponClass.Melee && HudState.Mag <= HudState.MagSize / 4) { warn = true; action = HudState.Reserve > 0 ? "reload" : null; s = HudState.Reserve > 0 ? "Reload" : HudState.Mag > 0 ? "Last magazine" : "No ammo"; }
            var on = !string.IsNullOrEmpty(s); _fade.Alpha(Mathf.MoveTowards(_fade.alpha, on ? 1 : 0, dt / 0.08f)); if (!on) return;
            var keyed = action != null; var moved = keyed && _key.Set(action); if (moved || s != _shown || action != _action)
            {
                _shown = s; _action = action; _key.Rect.Show(keyed); _text.text = s; _text.color = warn && action == null ? Style.Foe : warn ? Style.Amber : HudState.Zombies ? Style.Bone : Style.Paper; var tw = _text.GetPreferredValues(s).x; var kw = keyed ? _key.Width + 16 : 0; _root.sizeDelta = new Vector2(kw + tw, 36); _key.Rect.anchoredPosition = Vector2.zero; _text.Place(Ui.Left, new Vector2(kw, 0), new Vector2(tw, 30), Ui.Left);
            }
            var h = warn ? 0 : Mathf.Clamp01(HudState.PromptHold); if (h != _hold) { _hold = h; _ring.enabled = _ringBack.enabled = h > 0.001f; _ring.Length = h * Mathf.PI * 2; }
        }
    }
}
