using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardscope
{
    /// <summary>The table of players, on Tab during a match and on the pause and end screens. With other people in the match, a small figure stands before everybody who is one; bots are a shade quieter.</summary>
    public class ScoreTable
    {
        class Row { public RectTransform Root; public Shape Plate, Post; public TextMeshProUGUI Name; public TextMeshProUGUI[] Cells; public int[] Shown; public int Who = -1; public bool Dead; public RectTransform Person; }
        class Side { public RectTransform Root; public TextMeshProUGUI Title, Total; public Shape Post; public readonly List<Row> Rows = new(); public TextMeshProUGUI[] Heads; public bool Flags = true, Night; }
        static readonly string[] Heads = { "Score", "Kills", "Deaths", "Assists", "K/D", "Flags" }, NightHeads = { "Points", "Kills", "Headshots", "Downs", "", "Flags" }; const float RowH = 40, CellW = 92; readonly Side[] _sides = new Side[2]; readonly List<Actor> _sorted = new(); readonly float _w; public readonly RectTransform Root; public float Height { get; private set; }

        public ScoreTable(Transform parent, float width) { _w = width; Root = Ui.Rect(parent, "Table", Ui.TopLeft, Vector2.zero, new Vector2(width, 100)); for (var i = 0; i < 2; i++) _sides[i] = MakeSide(); }
        Side MakeSide()
        {
            var s = new Side { Root = Ui.Rect(Root, "Side", Ui.TopLeft, Vector2.zero, new Vector2(_w, 60)) }; s.Post = Ui.Line(s.Root, "Post", Style.Friend); s.Post.Place(Ui.TopLeft, new Vector2(0, -48), new Vector2(56, 5)); var hair = Ui.Line(s.Root, "Hair", Style.Paper.A(0.35f)); hair.Place(Ui.TopLeft, new Vector2(56, -50), new Vector2(_w - 56, 1.2f)); s.Title = Ui.Text(s.Root, "Name", "", 28, Style.Paper, Face.Display); s.Title.Place(Ui.TopLeft, new Vector2(74, -8), new Vector2(300, 30)); s.Total = Ui.Text(s.Root, "Total", "", 38, Style.Paper, Face.Numerals); s.Total.Place(Ui.TopLeft, new Vector2(0, -6), new Vector2(80, 36));
            s.Heads = new TextMeshProUGUI[Heads.Length]; for (var i = 0; i < Heads.Length; i++) { s.Heads[i] = Ui.Text(s.Root, Heads[i], Heads[i], 18, Style.Steel, Face.Text, TextAlignmentOptions.CaplineRight); s.Heads[i].Place(Ui.TopRight, new Vector2(-16 - (Heads.Length - 1 - i) * CellW, -14), new Vector2(CellW, 22)); } return s;
        }
        Row MakeRow(Side s)
        {
            var r = new Row { Root = Ui.Rect(s.Root, "Player", Ui.TopLeft, new Vector2(0, -56 - s.Rows.Count * RowH), new Vector2(_w, RowH - 3)), Cells = new TextMeshProUGUI[Heads.Length], Shown = new int[Heads.Length] }; r.Plate = Ui.Box(r.Root, "Plate", Style.Ink.A(0.55f), 2); r.Plate.Fill(); r.Post = Ui.Line(r.Root, "Post", Style.Amber); r.Post.Place(Ui.Left, Vector2.zero, new Vector2(6, RowH - 3)); r.Name = Ui.Text(r.Root, "Name", "", 23, Style.Paper); r.Name.Place(Ui.Left, new Vector2(20, 0), new Vector2(360, 26)); r.Person = Ui.Rect(r.Root, "Person", Ui.Left, new Vector2(20, 0), new Vector2(16, 18)); Ui.Box(r.Person, "Head", Style.Paper, 4).Place(Ui.Top, Vector2.zero, new Vector2(8, 8)); Ui.Box(r.Person, "Shoulders", Style.Paper, 4).Place(Ui.Bottom, Vector2.zero, new Vector2(16, 8)); r.Person.Show(false);
            for (var i = 0; i < Heads.Length; i++) { r.Shown[i] = -1; r.Cells[i] = Ui.Text(r.Root, "Cell", "", 23, i == 0 ? Style.Paper : Style.Steel, Face.Text, TextAlignmentOptions.CaplineRight); r.Cells[i].Place(Ui.Right, new Vector2(-16 - (Heads.Length - 1 - i) * CellW, 0), new Vector2(CellW, 26)); } for (var c = 0; c < Heads.Length; c++) Column(r.Cells[c].rectTransform, c, s.Flags, 0, s.Night); s.Rows.Add(r); return r;
        }
        // Without flags to count, the other columns close up to the edge.
        static void Column(RectTransform t, int i, bool flags, float y, bool night = false) => t.anchoredPosition = new Vector2(-16 - (Heads.Length - (flags ? 1 : night ? 3 : 2) - i) * CellW, y);
        static readonly Comparison<Actor> Best = (a, b) => { var c = b.Stats.Score.CompareTo(a.Stats.Score); if (c == 0) c = b.Stats.Kills.CompareTo(a.Stats.Kills); return c == 0 ? a.Id.CompareTo(b.Id) : c; };
        public void Refresh()
        {
            var m = Match.Current; if (m == null) return; var me = Local.Actor; var solo = m.Mode is GameMode.FreeForAll or GameMode.GunGame or GameMode.Zombies; var mine = me && me.Team != Team.None ? me.Team : Team.Alpha; var y = 0f; var flags = m.Mode == GameMode.Domination; var night = m.Mode == GameMode.Zombies && HudState.WithFriends;
            for (var i = 0; i < 2; i++)
            {
                var s = _sides[i]; s.Root.Show(!solo || i == 0); if (solo && i == 1) continue; var team = i == 0 ? mine : mine == Team.Alpha ? Team.Bravo : Team.Alpha; _sorted.Clear(); foreach (var a in m.Players) if (a && (solo || a.Team == team)) _sorted.Add(a); _sorted.Sort(Best);
                s.Root.anchoredPosition = new Vector2(0, -y); var col = solo ? Style.Amber : i == 0 ? Style.Friend : Style.Foe; s.Post.color = col; s.Total.color = col; s.Total.enabled = !solo; if (!solo) s.Total.SetText("{0}", m.ScoreOf(team)); var title = solo ? "Players" : i == 0 ? "Your team" : "Enemies"; if (s.Title.text != title) s.Title.text = title; s.Title.rectTransform.anchoredPosition = new Vector2(solo ? 0 : 74, -8); s.Heads[5].enabled = flags; if (s.Flags != flags) { s.Flags = flags; for (var c = 0; c < Heads.Length; c++) Column(s.Heads[c].rectTransform, c, flags, -14); foreach (var r in s.Rows) for (var c = 0; c < Heads.Length; c++) Column(r.Cells[c].rectTransform, c, flags, 0); }
                if (s.Night != night) { s.Night = night; for (var c = 0; c < Heads.Length; c++) { s.Heads[c].text = (night ? NightHeads : Heads)[c]; Column(s.Heads[c].rectTransform, c, flags, -14, night); foreach (var r in s.Rows) Column(r.Cells[c].rectTransform, c, flags, 0, night); } }
                while (s.Rows.Count < _sorted.Count) MakeRow(s); for (var k = 0; k < s.Rows.Count; k++) { var r = s.Rows[k]; r.Root.Show(k < _sorted.Count); if (k < _sorted.Count) Fill(r, _sorted[k], me, flags, night); } y += 56 + _sorted.Count * RowH + 30;
            }
            Height = y; Root.sizeDelta = new Vector2(_w, y); _sorted.Clear(); // no table may keep the soldiers of a finished match in memory
        }
        void Fill(Row r, Actor a, Actor me, bool flags, bool night)
        {
            var dead = !a.IsAlive && Match.Current is { Phase: MatchPhase.Playing }; if (r.Who != a.Id || r.Dead != dead) { r.Who = a.Id; r.Dead = dead; r.Name.text = Together.Name(a.DisplayName); var you = a == me; var person = Together.IsPerson(a); r.Person.Show(person); r.Name.rectTransform.anchoredPosition = new Vector2(Online.Active ? 48 : 20, 0); if (person) foreach (var g in r.Person.GetComponentsInChildren<Shape>()) g.color = you ? Style.Amber : dead ? Style.Faint : Style.Paper; r.Post.enabled = you; r.Plate.color = you ? Style.Paper.A(0.16f) : Style.Ink.A(0.55f); r.Name.color = you ? Style.Amber : dead ? Style.Faint : Online.Active && !person ? Style.Steel : Style.Paper; for (var i = 1; i < r.Cells.Length; i++) r.Cells[i].color = you ? Style.Paper : Style.Steel; }
            var s = a.Stats; Set(r, 0, s.Score); Set(r, 1, s.Kills); Set(r, 2, night ? s.Headshots : s.Deaths); Set(r, 3, night ? s.Deaths : s.Assists); r.Cells[4].enabled = !night; var kd = Mathf.RoundToInt(s.Kd * 100); if (r.Shown[4] != kd) { r.Shown[4] = kd; r.Cells[4].SetText("{0:2}", kd / 100f); } r.Cells[5].enabled = flags; Set(r, 5, s.Captures);
        }
        static void Set(Row r, int i, int v) { if (r.Shown[i] == v) return; r.Shown[i] = v; r.Cells[i].SetText("{0}", v); }
    }

    /// <summary>Hold Tab: the table over the running game.</summary>
    public class ScoreOverlay
    {
        readonly Canvas _canvas; readonly CanvasGroup _fade; readonly ScoreTable _table; readonly TextMeshProUGUI _mode, _clock; readonly RectTransform _box; IMatch _match; int _round, _sec = -1; float _next;
        public ScoreOverlay(Transform parent)
        {
            _canvas = Ui.Root("Scoreboard", 20, false, false); _canvas.transform.SetParent(parent, false); var r = Ui.Fill(Ui.Rect(_canvas.transform, "Root")); _fade = r.Fader(); _fade.alpha = 0; var s = Ui.Box(r, "Scrim", Style.Ink.A(0.86f)); s.Fill(); _box = Ui.Rect(r, "Box", Ui.Center, Vector2.zero, new Vector2(1080, 700)); _mode = Ui.Text(_box, "Mode", "", 46, Style.Paper, Face.Display); _mode.Place(Ui.TopLeft, new Vector2(0, 64), new Vector2(900, 50), Ui.TopLeft); _clock = Ui.Text(_box, "Clock", "", 40, Style.Paper, Face.Numerals, TextAlignmentOptions.CaplineRight); _clock.Place(Ui.TopRight, new Vector2(0, 62), new Vector2(200, 44), Ui.TopRight); _table = new ScoreTable(_box, 1080); _canvas.enabled = false;
        }
        public void Tick(float dt)
        {
            var m = Match.Current; var k = Keyboard.current; var g = Gamepad.current; var held = m is { Phase: MatchPhase.Playing or MatchPhase.Warmup } && !UiState.MenuOpen && (Forced || (Bindings.Current != null ? Bindings.Held("scoreboard") : k != null && k.tabKey.isPressed || g != null && g.selectButton.isPressed)); _fade.Alpha(Mathf.MoveTowards(_fade.alpha, held ? 1 : 0, dt / 0.08f)); var on = _fade.alpha > 0; if (_canvas.enabled != on) { _canvas.enabled = on; _next = 0; } if (m == null) _match = null; if (!on || m == null) return;
            if (Time.unscaledTime < _next) return; _next = Time.unscaledTime + 0.2f; _table.Refresh(); _box.sizeDelta = new Vector2(1080, _table.Height); var round = m.Mode == GameMode.Zombies ? HudState.Round : -1; if (m != _match || round != _round) { _match = m; _round = round; var map = Play.MapName; _mode.text = (round >= 0 ? "Round " + round : Play.ModeName(m.Mode)) + (map.Length > 0 ? ", " + map : ""); } var s = Mathf.CeilToInt(Mathf.Max(0, m.TimeLeft)); _clock.enabled = m.Mode != GameMode.Zombies && GameSession.Config.timeLimit > 0; if (s != _sec) { _sec = s; _clock.SetText("{0}:{1:00}", s / 60, s % 60); }
        }
        /// <summary>For pictures.</summary>
        public bool Forced; public bool Open => _canvas.enabled;
    }
}
