using System;
using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Esc during a match. The game stands still, unless other people are in it: then the match goes on behind the page, and the page says so. The score is beside the choices.</summary>
    public class PauseMenu : MenuScreen
    {
        ScoreTable _table; float _next; MenuEntry _class, _again, _lobby; TextMeshProUGUI _title, _where, _said, _still; RectTransform _box; Question _ask; const float Row = 80;
        public override float Scrim => Online.Active ? 0.92f : base.Scrim;
        protected override void Build()
        {
            _title = Ui.Text(Root, "Title", "Paused", 58, Style.Paper, Face.Display); _title.Place(Ui.TopLeft, new Vector2(M, -66), new Vector2(900, 60)); _where = Ui.Text(Root, "Where", "", 24, Style.Steel, Face.Text, TextAlignmentOptions.CaplineRight); _where.Place(Ui.TopRight, new Vector2(-M, -84), new Vector2(700, 28)); var d = Ui.Duplex(Root, "Rule", Style.Amber, Style.Paper.A(0.35f), 64, 5); d.anchorMin = new Vector2(0, 1); d.anchorMax = Vector2.one; d.offsetMin = new Vector2(M, -150); d.offsetMax = new Vector2(-M, -144); 
            _box = Ui.Rect(Root, "Choices", Ui.TopLeft, new Vector2(M, -190), new Vector2(340, 600)); MenuEntry B(string n, Action a) => Button(_box, n, Ui.TopLeft, Vector2.zero, new Vector2(340, 68), a);
            First = B("Resume", Host.Back); _class = B("Change class", () => Host.Open<ClassPicker>().Opening = false); B("Settings", () => Host.Open<SettingsScreen>()); _again = B("Start again", () => { if (Online.Host) Ask("Start this match again for everybody?", Online.Current.Launch); else Ask("Start this match again?", GameSession.Restart); }); _lobby = B("Back to the lobby", () => Ask("End this match and take everybody to the lobby?", Online.Current.ToLobby));
            B("Leave", () => { if (Online.Active) Ask(Online.Host ? "Leave? The match ends for everybody." : "Leave this match? The others play on.", () => { Together.Leave(); GameSession.ToMenu(); }); else Ask("Leave for the main menu? This match will be lost.", GameSession.ToMenu); }); _table = new ScoreTable(Root, 1060); _table.Root.Place(Ui.TopRight, new Vector2(-M, -186), new Vector2(1060, 100));
            _still = Ui.Text(Root, "Still", "Your soldier stands still while this is open.", 23, Style.Steel); _still.Place(Ui.BottomLeft, new Vector2(M, 56), new Vector2(1100, 26));
            _ask = new Question(Root, Ui.TopLeft, new Vector2(M, -640));
            Button(Root, "Save report to Desktop", Ui.BottomRight, new Vector2(-M, 40), new Vector2(290, 58), TestReport.Begin); _said = Ui.Text(Root, "Said", "", 23, Style.Steel, Face.Text, TextAlignmentOptions.CaplineRight); _said.Place(Ui.BottomRight, new Vector2(-M - 314, 56), new Vector2(1000, 26));
        }
        /// <summary>Asks before a match is thrown away. On the range there is nothing to lose.</summary>
        void Ask(string q, Action yes) { if (Match.Current == null && !Online.Active) yes(); else _ask.Ask(q, yes); }
        /// <summary>Esc takes the question back first.</summary>
        public override bool CanLeave => _ask.Leave();
        protected override void OnShow() { _said.text = ""; _ask.Hide(); _title.text = Online.Active ? GameSession.Config.mode == GameMode.Zombies ? "The night goes on" : "The match goes on" : "Paused"; _still.enabled = Online.Active; _still.text = Together.AtTheDoor() is { Length: > 0 } late ? late + " Start again takes everybody along." : "Your soldier stands still while this is open."; _again.Show(!Online.Guest); _lobby.Show(Online.Host); _class.interactable = Classes.Allowed && Match.Current != null; _class.Show(_class.interactable); var y = 0f; foreach (RectTransform c in _box) if (c.gameObject.activeSelf) { c.anchoredPosition = new Vector2(0, y); y -= Row; } _ask.Root.anchoredPosition = new Vector2(M, -190 + y - 50); _next = 0; var map = Play.MapName; _where.text = Match.Current == null ? map : Play.ModeName(Match.Current.Mode) + ", " + map; _table.Root.Show(Match.Current != null); }
        public override void Tick(float dt) { if (TestReport.Answer() is { } said) _said.text = said; if (Time.unscaledTime < _next) return; _next = Time.unscaledTime + 0.5f; _table.Refresh(); }
    }
}
