using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardscope
{
    /// <summary>The front page. Opens on the title; on the very first launch the introduction is offered before anything else.</summary>
    public class MainMenu : MenuScreen
    {
        const float Step = 74; public override float Scrim => 0; RectTransform _list, _title; CanvasGroup _listFade, _titleFade; TurretScale _turret; TextMeshProUGUI _help, _level, _totals, _press; Ticks _xp; readonly List<(MenuEntry item, TextMeshProUGUI text)> _items = new(); int _at; static bool _titleSeen; float _t; int _version = -1; bool _offered;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => _titleSeen = false;
        public override bool CanLeave => false;
        protected override void Build()
        {
            var g = Ui.Gradient(Root, "Shade", Style.Ink.A(0.93f), Style.Ink.A(0)); g.Fill(0, -20, 0, -20); g.rectTransform.anchorMax = new Vector2(0.62f, 1); var low = Ui.Gradient(Root, "Low", Style.Ink.A(0.7f), Style.Ink.A(0), true); low.Fill(0, -20); low.rectTransform.anchorMax = new Vector2(1, 0.22f);
            var mark = Ui.Text(Root, "Name", "HARDSCOPE", 108, Style.Paper, Face.Display); mark.Place(Ui.TopLeft, new Vector2(M - 4, -92), new Vector2(700, 100)); mark.characterSpacing = -1; var d = Ui.Duplex(Root, "Rule", Style.Amber, Style.Paper.A(0.45f), 110, 7); d.Place(Ui.TopLeft, new Vector2(0, -206), new Vector2(M + 560, 7)); 
            _title = Ui.Fill(Ui.Rect(Root, "TitleCard")); _titleFade = _title.Fader(); _press = Ui.Text(_title, "Press", "", 27, Style.Paper); _press.Place(Ui.TopLeft, new Vector2(M, -262), new Vector2(700, 30));
            _list = Ui.Fill(Ui.Rect(Root, "List")); _listFade = _list.Fader();
            var entries = new List<(string, string, Action)> { ("Multiplayer", "Five modes against bots, up to 6 v 6", () => Host.Open<PlayScreen>()), ("Play together", "Friends on the same Wi-Fi", () => Host.Open<TogetherScreen>()), ("Zombies", "Survive as many rounds as you can", () => Host.Open<ZombiesScreen>()) };
            if (Play.CanLoad(MenuHooks.PracticeScene)) entries.Add(("Firing range", "Targets, every gun, no pressure", Play.Range)); entries.Add(("Loadouts", "Your classes, guns and camos", () => Host.Open<ClassEditor>())); entries.Add(("Settings", "Trackpad, picture, sound, keys", () => Host.Open<SettingsScreen>())); entries.Add(("Credits", "Who made the pieces", () => Host.Open<CreditsScreen>())); entries.Add(("Quit", "Back to the desktop", Application.Quit));
            _turret = Ui.Add<TurretScale>(_list, "Turret", Color.white); _turret.Entries = entries.Count; _turret.Spacing = Step; _turret.Place(Ui.TopLeft, new Vector2(M, -318), new Vector2(60, Step * (entries.Count - 1)));
            for (var i = 0; i < entries.Count; i++)
            {
                var k = i; var (name, help, act) = entries[i]; var r = Ui.Rect(_list, name, Ui.TopLeft, new Vector2(M, -318 - i * Step + Step / 2), new Vector2(520, Step)); var t = Ui.Text(r, "Name", name, 44, Style.Steel, Face.Display); t.Fill(78); var m = MenuEntry.Make(r, act); m.Focused = () => { _at = k; _help.text = help; }; _items.Add((m, t)); if (i == 0) First = m;
            }
            _help = Ui.Text(_list, "Help", "", 23, Style.Steel); _help.Place(Ui.BottomLeft, new Vector2(M, 54), new Vector2(800, 26));
            _level = Ui.Text(Root, "Level", "", 24, Style.Paper, Face.Text, TextAlignmentOptions.CaplineRight); _level.Place(Ui.TopRight, new Vector2(-M, -82), new Vector2(400, 26)); _xp = Ui.Add<Ticks>(Root, "Experience", Style.Amber); _xp.Place(Ui.TopRight, new Vector2(-M, -118), new Vector2(202, 14)); _xp.Spacing = 10; _xp.Off = Style.Paper.A(0.3f); _totals = Ui.Text(Root, "Totals", "", 20, Style.Steel, Face.Text, TextAlignmentOptions.CaplineRight); _totals.Place(Ui.TopRight, new Vector2(-M, -150), new Vector2(500, 22));
            var v = Ui.Text(Root, "Version", "Version " + Application.version, 18, Style.Steel, Face.Text, TextAlignmentOptions.CaplineRight); v.Place(Ui.BottomRight, new Vector2(-M, 54), new Vector2(300, 20));
        }
        protected override void OnShow()
        {
            var d = GameSettings.Data; string Count(long n, string what) => $"{n:N0} {what}{(n == 1 ? "" : "s")}"; _totals.text = d.totalKills == 0 ? "" : (d.totalQuickscopes > 0 ? Count(d.totalQuickscopes, "quickscope") + ", " : "") + Count(d.totalKills, "kill"); var (l, p, _, _) = Rank.Of(d.xp); _level.SetText("Level {0}", l); _xp.Set(20, Mathf.FloorToInt(p * 20)); MenuStage.Go(MenuStage.Spot.Hero); Services.Audio.PlayMusic(Cues.MenuMusic); _t = 0; if (_titleSeen) return; _listFade.alpha = 0; _listFade.interactable = _listFade.blocksRaycasts = false;
        }
        public override void Tick(float dt)
        {
            _t += dt; if (!_titleSeen)
            {
                if (_version != InputHints.Version) { _version = InputHints.Version; _press.text = InputHints.Device == Device.Gamepad ? $"Press {InputHints.Key("menu_ok")} to begin" : InputHints.Device == Device.Trackpad ? "Press the pad to begin" : "Click to begin"; } _titleFade.Alpha(Ease.Ramp(_t, 0.5f, 1.0f)); var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current;
                if (_t > 0.4f && Keys && (k != null && k.anyKey.wasPressedThisFrame || m != null && m.leftButton.wasPressedThisFrame || g != null && (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame))) Begin(); return;
            }
            _titleFade.Alpha(Mathf.MoveTowards(_titleFade.alpha, 0, dt / 0.1f)); _listFade.Alpha(Mathf.MoveTowards(_listFade.alpha, 1, dt / 0.2f)); _turret.Step(_at, dt);
            for (var i = 0; i < _items.Count; i++) { var on = _items[i].item.HasFocus; var t = _items[i].text; var x = t.rectTransform.offsetMin.x; var to = on ? 92f : 78f; if (Mathf.Abs(x - to) > 0.1f) t.rectTransform.offsetMin = new Vector2(Smooth.Damp(x, to, 0.03f, dt), 0); var c = on ? Style.Paper : Style.Steel; if (t.color != c) t.color = c; }
        }
        /// <summary>Everything as on the first launch. For tests.</summary>
        public void Forget() { _titleSeen = _offered = false; }
        /// <summary>Past the title.</summary>
        public void Begin()
        {
            if (_titleSeen) return; _titleSeen = true; Services.Audio.Play2D(Cues.UiConfirm); Trackpad.Haptic(HapticKind.UiClick); _listFade.interactable = _listFade.blocksRaycasts = true; First.Focus(); if (!_offered && !GameSettings.Data.trackpadIntroDone && Play.CanLoad(MenuHooks.PracticeScene)) { _offered = true; Host.Open<IntroOffer>(); }
        }
    }

    /// <summary>First launch: one minute on the range, or straight to the menu.</summary>
    public class IntroOffer : MenuScreen
    {
        PadPicture _pic; TextMeshProUGUI _title, _body; RectTransform _keys; int _version = -1; readonly List<(KeyHint hint, string action)> _hints = new(); public override float Scrim => 0.93f;
        protected override void Build()
        {
            var b = Ui.Rect(Root, "Box", Ui.Center, Vector2.zero, new Vector2(1120, 420)); _pic = PadPicture.Make(b, TrackpadScheme.TwoFinger, new Vector2(480, 296)); ((RectTransform)_pic.transform).Place(Ui.Left, Vector2.zero, new Vector2(480, 296)); _pic.Playing = true; _keys = Ui.Rect(b, "Keys", Ui.Left, Vector2.zero, new Vector2(480, 296));
            _title = Ui.Text(b, "Title", "", 52, Style.Paper, Face.Display, TextAlignmentOptions.TopLeft); _title.textWrappingMode = TextWrappingModes.Normal; _title.Place(Ui.TopLeft, new Vector2(550, -44), new Vector2(570, 120)); _body = Ui.Text(b, "Body", "", 25, Style.Steel, Face.Text, TextAlignmentOptions.TopLeft); _body.textWrappingMode = TextWrappingModes.Normal; _body.lineSpacing = 14; _body.Place(Ui.TopLeft, new Vector2(550, -184), new Vector2(560, 120));
            First = Button(b, "Start on the range", Ui.BottomLeft, new Vector2(550, 24), new Vector2(300, 68), Play.Introduction, primary: true); Button(b, "Not now", Ui.BottomLeft, new Vector2(870, 24), new Vector2(180, 68), Skip);
        }
        void Skip() { GameSettings.Data.trackpadIntroDone = true; GameSettings.Save(); Host.Back(); }
        public override void Tick(float dt)
        {
            if (_version == InputHints.Version) return; _version = InputHints.Version; var pad = InputHints.Device == Device.Trackpad; _pic.Show(pad); _keys.Show(!pad); _title.text = pad ? "This game is made for your trackpad" : "One minute on the range"; _body.text = pad ? "One finger looks. A second finger aims. Press to fire. A minute on the firing range and your hand will know it." : "Move, aim, scope in and slide on a quiet range before anyone shoots back. You can come back to it from the main menu.";
            foreach (var (h, a) in _hints) h.Set(a); if (pad || _hints.Count > 0) return; var y = 110f; foreach (var (a, what) in new[] { ("aim", "Aim"), ("fire", "Fire"), ("jump", "Jump"), ("crouch", "Crouch, or slide while sprinting"), ("reload", "Reload") }) { var h = new KeyHint(_keys, 44, a); _hints.Add((h, a)); h.Rect.anchoredPosition = new Vector2(60, y); var t = Ui.Text(_keys, what, what, 25, Style.Paper); t.Place(Ui.Left, new Vector2(170, y), new Vector2(320, 28), Ui.Left); y -= 58; }
        }
    }

    /// <summary>Experience to level: each level asks a little more than the last.</summary>
    public static class Rank
    {
        static int Need(int level) => 600 + 250 * level;
        public static (int level, float progress, int into, int need) Of(int xp) { var l = 1; while (xp >= Need(l)) { xp -= Need(l); l++; } return (l, xp / (float)Need(l), xp, Need(l)); }
    }
}
