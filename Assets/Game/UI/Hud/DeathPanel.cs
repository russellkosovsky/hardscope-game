using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>Who got you, with what, from how far, when you are back, and a one-key change of class for the next life. All of it at the foot of the picture on a dark band of its own: above it the kill cam is clear, and no word lies on the gun in it.</summary>
    public class DeathPanel : HudPart
    {
        const float By = 212, With = 164, Wait = 114; // above the foot of the screen
        readonly RectTransform _root; readonly CanvasGroup _fade; readonly TextMeshProUGUI _by, _how, _wait; readonly Image _weapon, _head; readonly KeyHint _use; readonly Shape _ring, _ringBack; readonly TextMeshProUGUI[] _classes = new TextMeshProUGUI[Classes.Most]; readonly Shape[] _marks = new Shape[Classes.Most]; readonly RectTransform _row; readonly KeyHint _turn; readonly TextMeshProUGUI _title; float _t, _victimAt = -1; int _wait10 = -1, _picked = -1, _version = -1; bool _open;
        public DeathPanel(RectTransform parent)
        {
            _root = Ui.Rect(parent, "Death", Ui.Bottom, Vector2.zero, new Vector2(1000, 230), Ui.Bottom); _fade = _root.Fader(); _fade.alpha = 0; var band = Ui.Gradient(_root, "Band", Style.Ink.A(0.94f), Style.Ink.A(0), true); band.Place(Ui.Bottom, Vector2.zero, new Vector2(8000, 330));
            _by = Ui.Text(_root, "By", "", 40, Style.Paper, Face.Display, TextAlignmentOptions.Capline, true); _by.Place(Ui.Bottom, new Vector2(0, By), new Vector2(1000, 44), Ui.Center); _weapon = Ui.Add<Image>(_root, "Weapon", Style.Paper); _weapon.preserveAspect = true; _head = Ui.Icon(_root, "Headshot", "headshot", Style.Gold); _how = Ui.Text(_root, "How", "", 22, Style.Paper, Face.Text, TextAlignmentOptions.CaplineLeft, true);
            _title = Ui.Text(_root, "KillCam", "KILL CAM", 22, Style.Amber, Face.Display, TextAlignmentOptions.Capline, true); _title.Place(Ui.Bottom, new Vector2(0, By + 40), new Vector2(400, 26), Ui.Center); _title.Show(false); _ringBack = Ui.Ring(_root, "WaitBack", Style.Paper.A(0.25f), 3); _ringBack.Place(Ui.Bottom, new Vector2(-104, Wait), new Vector2(30, 30), Ui.Center); _ring = Ui.Ring(_root, "Wait", Style.Amber, 5); _ring.Place(Ui.Bottom, new Vector2(-104, Wait), new Vector2(31, 31), Ui.Center); _use = new KeyHint(_root, 32); _wait = Ui.Text(_root, "Respawn", "", 24, Style.Paper, Face.Text, TextAlignmentOptions.CaplineLeft, true); _wait.Place(Ui.Bottom, new Vector2(-76, Wait), new Vector2(300, 26), Ui.Left);
            _row = Ui.Rect(_root, "Classes", Ui.Bottom, new Vector2(0, Style.Margin), new Vector2(760, 26)); for (var i = 0; i < Classes.Most; i++) { _classes[i] = Ui.Text(_row, "Class", "", 20, Style.Paper, Face.Text, TextAlignmentOptions.CaplineLeft, true); _marks[i] = Ui.Line(_row, "Mark", Style.Amber); } _turn = new KeyHint(_row, 24);
        }
        public override void Clear() { _title.Show(false); _open = false; _fade.alpha = 0; }
        public override void Tick(float dt)
        {
            var on = !HudState.Alive && HudState.LastDeath.HasValue && !HudState.Zombies && Match.Current is { Phase: MatchPhase.Playing }; if (on && !_open) Open(HudState.LastDeath.Value); _open = on; _fade.Alpha(Mathf.MoveTowards(_fade.alpha, on ? 1 : 0, dt / (on ? 0.12f : 0.08f))); if (!on) return;
            _t += dt; var left = HudState.RespawnIn; var whole = Mathf.CeilToInt(left); if (left > 0 && _victimAt < left) _victimAt = left; var ready = left <= 0; _ring.Length = _victimAt > 0 ? Mathf.PI * 2 * (1 - left / _victimAt) : 7; var key = _t > 1f && !ready;
            // While the kill cam runs one press ends it; just before it begins no number flashes up.
            var cam = HudState.KillCam; var hush = !cam && _t < 0.5f && GameSettings.Data.killCams; var state = cam ? 1000 : hush ? 1001 : ready ? 0 : whole + (key ? 100 : 0); if (state != _wait10 && state >= 1000) { _wait10 = state; _title.Show(cam); _ring.Show(false); _ringBack.Show(false); _use.Rect.Show(cam); if (cam) { _use.Set("fire"); _use.Rect.Place(Ui.Bottom, new Vector2(-104, Wait), new Vector2(_use.Width, 32), Ui.Center); _wait.text = $"or {InputHints.Key("jump")} to skip"; } else _wait.text = ""; }
            else if (state != _wait10) { _wait10 = state; _title.Show(false); _use.Set("use"); _use.Rect.Show(key); _ring.Show(!key); _ringBack.Show(!key); if (key) { _use.Rect.Place(Ui.Bottom, new Vector2(-104, Wait), new Vector2(_use.Width, 32), Ui.Center); _wait.SetText("Respawn now, or wait {0}", whole); } else if (ready) _wait.text = "Respawning"; else _wait.SetText("Respawning in {0}", whole); }
            // Not in the first moment: the numbers are also the keys for guns and streaks, and a press a moment too late would change the class.
            if (UiState.MenuOpen || !Classes.Allowed || _t < 0.6f) return; var d = Gamepad.current?.dpad; var pick = Classes.Pressed(Keyboard.current); var n = Classes.Count;
            if (d != null && (d.left.wasPressedThisFrame || d.right.wasPressedThisFrame)) pick = (Classes.Chosen + (d.right.wasPressedThisFrame ? 1 : n - 1)) % n;
            if (pick >= 0) { Classes.Select(pick); Match.Current?.RequestSpawn(GameSession.Loadout); Services.Audio.Play2D(Cues.UiClick); } if (_picked != Classes.Chosen || _version != InputHints.Version) Row();
        }
        void Open(KillInfo k)
        {
            _t = 0; _victimAt = -1; _wait10 = -1; var self = !k.Killer || k.Killer == k.Victim; _by.text = self ? k.Final.Type == DamageType.Fall ? "You fell" : "You killed yourself" : $"{Together.Name(k.Killer.DisplayName)} killed you"; var w = k.Final.Weapon; _weapon.SetSprite(Ui.WeaponIcon(w)); if (!_weapon.sprite) _weapon.SetIcon(k.Final.Type switch { DamageType.Melee => "knife", DamageType.Explosion => "explosion", DamageType.Fire => "fire", _ => "death" }); _head.enabled = k.Headshot;
            var name = w ? w.displayName : k.Final.Type == DamageType.Explosion ? "Explosion" : k.Final.Type == DamageType.Melee ? "Knife" : ""; _how.text = self ? "" : k.Final.Distance > 1 ? $"{name}, {Mathf.RoundToInt(k.Final.Distance)} m" : name;
            // The gun, its name, and the sign of a headshot, side by side in the middle.
            var gun = _weapon.sprite ? w && w.icon ? 132f : 34f : 0; var said = _how.text.Length > 0 ? _how.GetPreferredValues().x : 0; var x = -(gun + said + (gun > 0 && said > 0 ? 16 : 0) + (k.Headshot ? 40 : 0)) / 2; _weapon.Place(Ui.Bottom, new Vector2(x, With), new Vector2(gun, 34), Ui.Left); if (gun > 0) x += gun + 16; _how.Place(Ui.Bottom, new Vector2(x, With), new Vector2(said, 24), Ui.Left); _head.Place(Ui.Bottom, new Vector2(x + said + 12, With), new Vector2(28, 28), Ui.Left); _row.Show(Classes.Allowed); _picked = -1; if (Classes.Allowed) Row();
        }
        void Row()
        {
            // By number on a keyboard, left and right on a gamepad. With many custom classes the whole row gets smaller, so that it stays one row.
            _picked = Classes.Chosen; _version = InputHints.Version; var pad = InputHints.Device == Device.Gamepad; _turn.Rect.Show(pad); if (pad) _turn.Set("menu_dpad"); float x = pad ? _turn.Width + 24 : 0; var n = Classes.Count; var ws = new float[n]; for (var i = 0; i < Classes.Most; i++) { _classes[i].Show(i < n); _marks[i].Show(i < n); } for (var i = 0; i < n; i++) { _classes[i].text = pad ? Classes.Get(i).name : $"{Classes.Number(i)}  {Classes.Get(i).name}"; ws[i] = _classes[i].GetPreferredValues().x; x += ws[i] + 34; } _row.localScale = Vector3.one * Mathf.Min(1, 1250 / x); x = (760 - x + 34) / 2; if (pad) { _turn.Rect.anchoredPosition = new Vector2(x, 0); x += _turn.Width + 24; }
            for (var i = 0; i < n; i++) { var sel = i == _picked; _classes[i].color = sel ? Style.Amber : Style.Paper; _classes[i].Place(Ui.Left, new Vector2(x, 0), new Vector2(ws[i], 24), Ui.Left); _marks[i].enabled = sel; _marks[i].Place(Ui.Left, new Vector2(x, -15), new Vector2(ws[i], 3), Ui.Left); x += ws[i] + 34; }
        }
    }
}
