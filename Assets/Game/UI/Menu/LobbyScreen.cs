using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Hardscope
{
    /// <summary>Before a match with friends, and between two: who is here and on which side, what will be played. The host sets it up with the rows of the match page; everybody else sees every change as it is made.</summary>
    public class LobbyScreen : MenuScreen
    {
        class Seat { public RectTransform Root; public MenuEntry Item; public Shape Plate, Post; public TextMeshProUGUI Name, Tag, Side; }
        class Head { public RectTransform Root; public Shape Post; public TextMeshProUGUI Name, Count; }
        const float Left = 560, Right = M + 620, SeatH = 48, HeadH = 54; readonly Seat[] _seats = new Seat[Together.Room]; readonly Head[] _heads = new Head[2]; readonly List<(MenuEntry item, TextMeshProUGUI name, Shape post, GameMode mode)> _modes = new(); readonly List<(string scene, MapCard card, bool night)> _maps = new(); readonly List<(TextMeshProUGUI name, TextMeshProUGUI value)> _facts = new();
        RectTransform _setup, _shown, _rules; TextMeshProUGUI _title, _nobody, _mode, _brief, _address, _wait, _help; MapCard _card; string _cardOf; MenuEntry _start, _load; Question _ask; IOnline _o; bool _dirty, _host; float _next, _width; GameMode _ruled = (GameMode)(-1);
        static readonly float[] Times = { 300, 600, 900, 0 }; static readonly string[] TimeNames = { "5 min", "10 min", "15 min", "None" }, Skills = { "Recruit", "Regular", "Hardened", "Veteran" }; static readonly int[] Sides = { 1, 2, 3, 4, 5, 6 }, Alone = { 2, 4, 6, 8, 10, 12 };
        /// <summary>The host's own copy, written with every press; everybody else reads Online.Current.Config.</summary>
        static MatchConfig C => Together.Last;

        protected override void Build()
        {
            Header("Lobby"); _title = Root.Find("Title").GetComponent<TextMeshProUGUI>(); Root.Find("Back/Label").GetComponent<TextMeshProUGUI>().text = "Leave"; for (var i = 0; i < 2; i++) _heads[i] = MakeHead(); for (var i = 0; i < _seats.Length; i++) _seats[i] = MakeSeat((byte)(i + 1));
            _nobody = Ui.Text(Root, "Nobody", "Nobody else is here yet. Your friends open Play together and see this game in their list.", 21, Style.Steel, Face.Text, TextAlignmentOptions.TopLeft); _nobody.textWrappingMode = TextWrappingModes.Normal; _nobody.lineSpacing = 12;
            _setup = Ui.Fill(Ui.Rect(Root, "Setup")); foreach (var m in Together.Modes)
            {
                var mode = m.mode; var i = _modes.Count; var r = Ui.Rect(_setup, m.name); Share(r, i, Together.Modes.Length, -176, 56, 0); var t = Ui.Text(r, "Name", m.name, 29, Style.Steel, Face.Display); t.Fill(4); var p = Ui.Line(r, "Post", Style.Amber); p.Place(Ui.BottomLeft, new Vector2(4, 2), new Vector2(170, 5)); var e = MenuEntry.Make(r, () => Pick(mode)); e.Focused = () => { PaintModes(); Help(m.help); _dirty = true; }; e.Blurred = () => { PaintModes(); Help(""); _dirty = true; }; _modes.Add((e, t, p, mode));
            }
            foreach (var night in new[] { false, true }) { if (night && !Online.Nights) break; var maps = Together.Maps(night ? GameMode.Zombies : GameMode.TeamDeathmatch); for (var i = 0; i < maps.Count; i++) { var s = maps[i].scene; var c = new MapCard(_setup, maps[i], () => { if (C.scene == s) return; C.scene = s; Send(); PaintMaps(); }); Share(c.Root, i, maps.Count, -246, 236, 14); _maps.Add((s, c, night)); } } _rules = Ui.Rect(_setup, "Rules"); Wide(_rules, -496, 260, 14);
            _shown = Ui.Fill(Ui.Rect(Root, "Shown")); _mode = Ui.Text(_shown, "Mode", "", 34, Style.Paper, Face.Display); _mode.Place(Ui.TopLeft, new Vector2(Right, -186), new Vector2(600, 38)); _brief = Ui.Text(_shown, "Brief", "", 21, Style.Steel, Face.Text, TextAlignmentOptions.CaplineRight); _brief.Place(Ui.TopRight, new Vector2(-M, -194), new Vector2(500, 24));
            var facts = Ui.Rect(_shown, "Facts"); Wide(facts, -496, 260, 0); for (var i = 0; i < 4; i++) _facts.Add(Fact(facts, i));
            _address = Ui.Text(Root, "Address", "", 21, Style.Steel, Face.Text, TextAlignmentOptions.TopLeft); _address.textWrappingMode = TextWrappingModes.Normal; _address.lineSpacing = 14; Wide(_address.rectTransform, -784, 100, 0);
            _load = Button(Root, "Loadouts", Ui.BottomLeft, new Vector2(M + 184, 40), new Vector2(190, 58), () => Host.Open<ClassEditor>()); _help = Ui.Text(Root, "Help", "", 23, Style.Steel, Face.Text, TextAlignmentOptions.Left); _help.textWrappingMode = TextWrappingModes.Normal; _help.Place(Ui.BottomLeft, new Vector2(M + 400, 31), new Vector2(810, 76)); // two lines, when macOS keeps the game off the network
            _start = Button(Root, "Start", Ui.BottomRight, new Vector2(-M, 40), new Vector2(280, 76), Start, primary: true); _wait = Ui.Text(Root, "Wait", "", 28, Style.Paper, Face.Display, TextAlignmentOptions.CaplineRight); _wait.Place(Ui.BottomRight, new Vector2(-M, 54), new Vector2(800, 32)); _ask = new Question(Root, Ui.BottomLeft, new Vector2(M, 116)); var back = Ui.Box(_ask.Root, "Ground", Style.Ink, 3, 1.4f, Style.Paper.A(0.28f)); back.Fill(-22, 14, -22, -22); back.raycastTarget = true; back.transform.SetAsFirstSibling();
        }
        static (TextMeshProUGUI, TextMeshProUGUI) Fact(RectTransform on, int i) { var r = Ui.Rect(on, "Fact"); r.anchorMin = new Vector2(0, 1); r.anchorMax = Vector2.one; r.pivot = Ui.TopLeft; r.anchoredPosition = new Vector2(0, -i * Rows.H); r.sizeDelta = new Vector2(0, Rows.H - 4); var hair = Ui.Line(r, "Hair", Style.Paper.A(0.12f)); hair.Place(Ui.BottomLeft, new Vector2(0, -2), new Vector2(0, 1.2f)); hair.rectTransform.anchorMax = Ui.BottomRight; var n = Ui.Text(r, "Name", "", 25, Style.Steel); n.Fill(4); var v = Ui.Text(r, "Value", "", 25, Style.Paper, Face.Text, TextAlignmentOptions.CaplineRight); v.Fill(0, 0, 4); return (n, v); }
        /// <summary>What a night with friends is like, in the place of the rules of a match.</summary>
        static (string, string) Rule(int i, string scene) => i switch { 0 => ("Doors, windows, power", "For everybody"), 1 => ("Points, guns, tonics", "Everybody their own"), 2 => ("Whoever goes down", "Can be helped up for a while"), _ => ("Best round together", GameSettings.Data.Record(scene, true).round is > 0 and var best ? best.ToString() : "None yet") };
        static void Wide(RectTransform r, float y, float h, float beyond) { r.anchorMin = new Vector2(0, 1); r.anchorMax = Vector2.one; r.pivot = Ui.TopLeft; r.offsetMin = new Vector2(Right, y - h); r.offsetMax = new Vector2(-M + beyond, y); }
        /// <summary>One of n that share the right column. Anchors do the sharing, so it is right at any width.</summary>
        static void Share(RectTransform r, int i, int n, float y, float h, float gap) { float a = i / (float)n, b = (i + 1f) / n; r.pivot = Ui.TopLeft; r.anchorMin = new Vector2(a, 1); r.anchorMax = new Vector2(b, 1); r.offsetMin = new Vector2(Mathf.Lerp(Right, -M + gap, a), y - h); r.offsetMax = new Vector2(Mathf.Lerp(Right, -M + gap, b) - gap, y); }
        Head MakeHead()
        {
            var h = new Head { Root = Ui.Rect(Root, "Side", Ui.TopLeft, new Vector2(M, -176), new Vector2(Left, HeadH)) }; h.Name = Ui.Text(h.Root, "Name", "", 28, Style.Paper, Face.Display); h.Name.Place(Ui.TopLeft, new Vector2(4, -10), new Vector2(300, 30)); h.Count = Ui.Text(h.Root, "Count", "", 20, Style.Steel, Face.Text, TextAlignmentOptions.CaplineRight); h.Count.Place(Ui.TopRight, new Vector2(-4, -14), new Vector2(300, 22));
            var hair = Ui.Line(h.Root, "Hair", Style.Paper.A(0.35f)); hair.Place(Ui.BottomLeft, new Vector2(0, 5), new Vector2(Left, 1.2f)); h.Post = Ui.Line(h.Root, "Post", Style.Friend); h.Post.Place(Ui.BottomLeft, new Vector2(0, 3), new Vector2(56, 5)); return h;
        }
        Seat MakeSeat(byte id)
        {
            var s = new Seat { Root = Ui.Rect(Root, "Seat " + id, Ui.TopLeft, new Vector2(M, 0), new Vector2(Left, SeatH - 4)) }; s.Plate = Ui.Box(s.Root, "Plate", Style.Ink.A(0.55f), 2); s.Plate.Fill(); s.Post = Ui.Line(s.Root, "Post", Style.Amber); s.Post.Place(Ui.Left, Vector2.zero, new Vector2(6, SeatH - 4)); s.Name = Ui.Text(s.Root, "Name", "", 25, Style.Paper); s.Name.Place(Ui.Left, new Vector2(20, 0), new Vector2(280, 28)); s.Tag = Ui.Text(s.Root, "Tag", "", 19, Style.Steel); s.Tag.Place(Ui.Left, new Vector2(20, 0), new Vector2(200, 22)); s.Side = Ui.Text(s.Root, "Right", "", 20, Style.Steel, Face.Text, TextAlignmentOptions.CaplineRight); s.Side.Place(Ui.Right, new Vector2(-16, 0), new Vector2(260, 24));
            s.Item = MenuEntry.Make(s.Root, () => Turn(id)); s.Item.Focused = s.Item.Blurred = Dirty; s.Root.Show(false); return s;
        }

        protected override void OnShow() { _o = Online.Current; if (_o != null) _o.Changed += Dirty; _ask.Hide(); _ruled = (GameMode)(-1); Help(""); Refresh(); First = _host ? _start : Aside; }
        protected override void OnHide() { if (_o != null) _o.Changed -= Dirty; _o = null; Together.Remember(); }
        void Dirty() => _dirty = true; string _row = ""; void Help(string s) => _row = s ?? "";
        /// <summary>Leaving is asked about only when it takes others along.</summary>
        public override bool CanLeave
        {
            get
            {
                if (!_ask.Leave()) return false; if (_o == null || !Online.Active) return true; if (Online.Host && Together.Others > 0) { _ask.Ask("Close this game? It ends for everybody in it.", () => { Together.Leave(); Host.Back(); }); return false; }
                Together.Leave(); return true;
            }
        }
        bool Night => Now.mode == GameMode.Zombies; /// <summary>There are no sides.</summary>
        bool Solo => Now.mode is GameMode.FreeForAll or GameMode.Zombies; /// <summary>What a guest has in hand: in Zombies nobody brings a loadout.</summary>
        MenuEntry Aside => Night ? Root.Find("Back").GetComponent<MenuEntry>() : _load; MatchConfig Now => _host ? C : _o?.Config ?? C;
        void Turn(byte id) { var s = _o?.Seats.FirstOrDefault(x => x.Id == id); if (s == null || !May(s)) return; _o.SetTeam(id, s.Team == Team.Alpha ? Team.Bravo : Team.Alpha); _dirty = true; }
        /// <summary>Everybody moves themselves, the host anybody. Without sides there is nowhere to go.</summary>
        bool May(LobbySeat s) => !Solo && (s.Me || _host);
        void Start() { if (_o is { State: OnlineState.Lobby }) { Send(); _o.Launch(); } }
        void Send() { _o?.SetConfig(Together.Copy(C)); _dirty = true; }

        public override void Tick(float dt) { if (!_dirty && Time.unscaledTime < _next) return; _dirty = false; _next = Time.unscaledTime + 0.5f; Refresh(); }
        void Refresh()
        {
            if (_o == null) return; _host = Online.Host; var c = Now; var running = _o.Me is { Waiting: true }; _title.text = _host ? "Your game" : Name(Together.HostName) + " game"; _setup.Show(_host); _shown.Show(!_host); _start.Show(_host); _wait.Show(!_host); Seats(c);
            _address.text = !_host ? "" : (_o.Address == "" ? "This Mac is in no network at the moment. Switch on Wi-Fi: the game then shows up on the other Macs.\n" : $"Somebody does not see this game? They can join by address: {_o.Address}\n") + "The first time, macOS asks whether HARDSCOPE may find devices on your network, and perhaps whether it may accept incoming connections. Choose Allow both times."; _start.interactable = _host && _o.State == OnlineState.Lobby && _maps.Exists(m => m.night == Night) && Together.TooMany == 0; ((RectTransform)_start.transform).Fader().Alpha(Together.TooMany > 0 ? 0.4f : 1);
            if (Night) _address.text = (_host ? _address.text + "\n" : "") + $"Everybody needs the same version of HARDSCOPE. This is {Application.version}."; if (_load.gameObject.activeSelf == Night) { if (Night && _load.HasFocus) { First = _host ? _start : Aside; First.Focus(); } _load.Show(!Night); if (!_host) First = Aside; }
            var odd = _o.Me is not { Waiting: true } ? _o.Trouble : ""; var many = Together.TooMany; if (odd == "" && many > 0) odd = $"Zombies is for {Online.NightPeople} at most. {(many == 1 ? "One of you" : many + " of you")} would have to sit this one out."; _help.color = odd != "" ? Style.Amber : Style.Steel; _help.text = odd != "" ? odd : _row != "" ? _row : Solo ? "" : _host ? Together.Others > 0 ? "Press a name to move it to the other side." : "" : "Press your name to change sides.";
            if (_host) { if (_ruled != c.mode) Pick(c.mode, true); PaintModes(); PaintMaps(); }
            else { _wait.text = running ? "A match is running. You are in for the next one." : _o.State == OnlineState.Lobby ? $"Waiting for {Together.HostName} to start" : "Here we go"; Facts(c); }
        }
        static string Name(string n) => n == "the host" ? "The host's" : n + (n.EndsWith("s") ? "'" : "'s");
        void Seats(MatchConfig c)
        {
            var solo = Solo; var y = -172f; var mine = _o.Me?.Team ?? Team.Alpha; for (var i = 0; i < _seats.Length; i++) { var id = (byte)(i + 1); if (_o.Seats.All(s => s.Id != id)) { if (_seats[i].Item.HasFocus) First.Focus(); _seats[i].Root.Show(false); } }
            for (var side = 0; side < 2; side++)
            {
                var h = _heads[side]; var team = side == 0 ? Team.Alpha : Team.Bravo; h.Root.Show(!solo || side == 0); if (solo && side == 1) break; var here = 0; foreach (var s in _o.Seats) if (solo || (s.Team == Team.Bravo ? Team.Bravo : Team.Alpha) == team) here++; var room = Night ? 0 : solo ? c.enemyBots : team == Team.Alpha ? c.friendlyBots : c.enemyBots; var bots = Mathf.Max(0, room - here);
                h.Root.anchoredPosition = new Vector2(M, y); h.Name.text = Night ? "Together against the undead" : solo ? "Everybody for themselves" : side == 0 ? "Alpha" : "Bravo"; h.Post.color = solo ? Style.Amber : team == mine ? Style.Friend : Style.Foe; h.Count.text = (here == 0 ? "" : here == 1 ? "1 person" : here + " people") + (bots == 0 ? "" : (here == 0 ? "" : ", ") + (bots == 1 ? "1 bot" : bots + " bots")); if (Night) h.Count.text = $"{here} of {Online.NightPeople}"; y -= HeadH;
                foreach (var s in _o.Seats) { if (s.Id < 1 || s.Id > _seats.Length || !solo && (s.Team == Team.Bravo ? Team.Bravo : Team.Alpha) != team) continue; Paint(_seats[s.Id - 1], s); _seats[s.Id - 1].Root.anchoredPosition = new Vector2(M, y); y -= SeatH; } y -= 18;
            }
            _nobody.Show(_host && _o.Seats.Count < 2); _nobody.Place(Ui.TopLeft, new Vector2(M + 4, y - 6), new Vector2(Left - 8, 60));
        }
        void Paint(Seat r, LobbySeat s)
        {
            r.Root.Show(true); var may = May(s); if (r.Item.interactable != may) r.Item.interactable = may; var on = r.Item.HasFocus && may; r.Post.enabled = s.Me || on; r.Post.color = s.Me ? Style.Amber : Style.Paper; r.Plate.color = on ? Style.Paper.A(0.2f) : s.Me ? Style.Paper.A(0.11f) : Style.Ink.A(0.55f); r.Name.text = Together.Name(s.Name); r.Name.color = s.Me ? Style.Amber : Style.Paper;
            var late = _o.State == OnlineState.Loading && !s.Loaded && !s.Waiting; var tag = s.Host ? "Host" : s.Waiting ? "In for the next match" : ""; if (r.Tag.text != tag || tag != "") { r.Tag.text = tag; r.Tag.rectTransform.anchoredPosition = new Vector2(20 + r.Name.preferredWidth + 14, -1); }
            r.Side.text = on ? "Change sides" : late ? "Still loading" : s.Host ? "" : s.Ping > 0 ? s.Ping + " ms" : ""; r.Side.color = on ? Style.Paper : Style.Steel;
        }

        // ---------- the host's side of it
        void Pick(GameMode mode, bool keep = false)
        {
            var changed = C.mode != mode; C.mode = mode; if (changed) Together.Fit(C); if (mode == GameMode.Zombies) { if (_ruled == mode) return; _ruled = mode; foreach (Transform t in _rules) UnityEngine.Object.Destroy(t.gameObject); for (var i = 0; i < 4; i++) { var (n, v) = Fact(_rules, i); (n.text, v.text) = Rule(i, C.scene); ((RectTransform)n.transform.parent).sizeDelta = new Vector2(-14, Rows.H - 4); } Send(); PaintModes(); PaintMaps(); return; } var def = Array.Find(Together.Modes, m => m.mode == mode); if (!keep && changed || Array.IndexOf(def.limits, C.scoreLimit) < 0) C.scoreLimit = def.limits[1]; var solo = mode == GameMode.FreeForAll; var many = solo ? Alone : Sides;
            if (solo) C.friendlyBots = 0; if (Array.IndexOf(many, C.enemyBots) < 0 || changed && !keep && solo != (_ruled == GameMode.FreeForAll)) C.enemyBots = solo ? 8 : 4; if (!solo) C.friendlyBots = C.enemyBots; if (_ruled == mode) return; _ruled = mode; foreach (Transform t in _rules) UnityEngine.Object.Destroy(t.gameObject); var y = 0f;
            void Row(string label, string help, string[] names, Func<int> get, Action<int> set) { Rows.Options(_rules, y, label, help, names, get, v => { set(v); Send(); }, s => { Help(s); _dirty = true; }); y += Rows.H; }
            Row(solo ? "Soldiers" : "Soldiers on each side", "Bots fill the places that people leave empty.", Array.ConvertAll(many, b => b.ToString()), () => Array.IndexOf(many, C.enemyBots), v => { C.enemyBots = many[v]; C.friendlyBots = solo ? 0 : many[v]; });
            Row("Bot skill", null, Skills, () => (int)C.difficulty, v => C.difficulty = (BotDifficulty)v); Row("Score to win", null, Array.ConvertAll(def.limits, l => l.ToString()), () => Array.IndexOf(def.limits, C.scoreLimit), v => C.scoreLimit = def.limits[v]); Row("Time limit", null, TimeNames, () => Mathf.Max(0, Array.IndexOf(Times, C.timeLimit)), v => C.timeLimit = Times[v]); Send(); PaintModes();
        }
        void PaintModes() { foreach (var (item, name, post, mode) in _modes) { var on = mode == C.mode; post.enabled = on; name.color = on || item.HasFocus ? Style.Paper : Style.Steel; } }
        void PaintMaps() { foreach (var (s, c, night) in _maps) { c.Root.Show(night == Night); c.Picked = s == C.scene; } }

        // ---------- what everybody else sees of it
        void Facts(MatchConfig c)
        {
            _mode.text = Play.ModeName(c.mode); _brief.text = Array.Find(Together.Modes, m => m.mode == c.mode).help ?? ""; var solo = c.mode == GameMode.FreeForAll; void Fact(int i, string name, string value) { _facts[i].name.text = name; _facts[i].value.text = value; }
            if (Night) for (var i = 0; i < 4; i++) { var (n, v) = Rule(i, c.scene); Fact(i, n, v); } else {
            Fact(0, solo ? "Soldiers" : "Soldiers on each side", c.enemyBots.ToString()); Fact(1, "Bot skill", Skills[Mathf.Clamp((int)c.difficulty, 0, 3)]); Fact(2, "Score to win", c.scoreLimit > 0 ? c.scoreLimit.ToString() : "None"); Fact(3, "Time limit", c.timeLimit > 0 ? Mathf.RoundToInt(c.timeLimit / 60) + " min" : "None"); }
            if (_cardOf == c.scene) return; _cardOf = c.scene; if (_card != null) UnityEngine.Object.Destroy(_card.Root.gameObject); _card = null; if (Play.Entry(c.scene) is not { } map) return; _card = new MapCard(_shown, map, null); _card.Item.interactable = false; Wide(_card.Root, -246, 236, 0);
        }
    }
}
