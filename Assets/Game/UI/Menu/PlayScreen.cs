using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Multiplayer setup: mode on the left, map and rules on the right, everything as it was last time.</summary>
    public class PlayScreen : MenuScreen
    {
        readonly List<(MenuEntry item, Shape post, TextMeshProUGUI name, TextMeshProUGUI help)> _modes = new(); readonly List<(string scene, MapCard card)> _maps = new(); RectTransform _rules; static readonly float[] Times = { 300, 600, 900, 0 }; static readonly int[] Bots = { 1, 2, 3, 4, 5, 6 };
        MatchConfig C => Play.Last;
        protected override void Build()
        {
            Header("Multiplayer"); var y = -186f; foreach (var m in Play.Modes)
            {
                var mode = m; var r = Ui.Rect(Root, m.name, Ui.TopLeft, new Vector2(M, y), new Vector2(430, 104)); var post = Ui.Line(r, "Post", Style.Amber); post.Place(Ui.Left, Vector2.zero, new Vector2(7, 96)); var n = Ui.Text(r, "Name", m.name, 34, Style.Steel, Face.Display); n.Place(Ui.TopLeft, new Vector2(28, -18), new Vector2(400, 36)); var h = Ui.Text(r, "Help", m.help, 20, Style.Steel); h.Place(Ui.TopLeft, new Vector2(28, -60), new Vector2(400, 24));
                var i = MenuEntry.Make(r, () => Pick(mode.mode)); i.Focused = PaintModes; i.Blurred = PaintModes; _modes.Add((i, post, n, h)); y -= 112;
            }
            var maps = Play.Maps(false); foreach (var map in maps) { var s = map.scene; _maps.Add((s, new MapCard(Root, map, () => { C.scene = s; PaintMaps(); }))); }
            if (maps.Count == 0) Ui.Text(Root, "None", "No maps in this build yet.", 26, Style.Steel).Place(Ui.TopLeft, new Vector2(M + 500, -290), new Vector2(600, 30));
            _rules = Ui.Rect(Root, "Rules"); _rules.anchorMin = new Vector2(0, 1); _rules.anchorMax = Vector2.one; _rules.pivot = Ui.TopLeft; _rules.offsetMin = new Vector2(M + 500, -820); _rules.offsetMax = new Vector2(-M + 14, -462);
            var start = Button(Root, "Start", Ui.BottomRight, new Vector2(-M, 40), new Vector2(280, 76), Play.Match, primary: true); start.interactable = maps.Count > 0; First = maps.Count > 0 ? start : _modes[0].item;
        }
        protected override void OnShow() { if (Play.Newest(false) is { } map) C.scene = map; foreach (var (_, card) in _maps) card.Fresh(); Pick(C.mode, true); PaintMaps(); _width = 0; Tick(0); }
        protected override void OnHide() => Play.Remember();
        void Pick(GameMode mode, bool keep = false)
        {
            if (mode == GameMode.Zombies) mode = GameMode.TeamDeathmatch; var changed = C.mode != mode; C.mode = mode; var def = System.Array.Find(Play.Modes, m => m.mode == mode); if (def.limits == null) C.scoreLimit = 0; else if (!keep && changed || System.Array.IndexOf(def.limits, C.scoreLimit) < 0) C.scoreLimit = def.limits[mode is GameMode.SnipersOnly ? 1 : 2];
            foreach (Transform t in _rules) Object.Destroy(t.gameObject); var y = 0f; var solo = mode is GameMode.FreeForAll or GameMode.GunGame; if (solo) C.friendlyBots = 0; else if (C.friendlyBots == 0 && changed) C.friendlyBots = 5;
            if (!solo) { Rows.Options(_rules, y, "Bots on your side", null, new[] { "0", "1", "2", "3", "4", "5" }, () => C.friendlyBots, v => C.friendlyBots = v, null); y += Rows.H; }
            var foes = solo ? new[] { 3, 5, 7, 9, 11 } : Bots; if (System.Array.IndexOf(foes, C.enemyBots) < 0) C.enemyBots = foes[^(solo ? 2 : 1)]; Rows.Options(_rules, y, solo ? "Opponents" : "Bots against you", null, System.Array.ConvertAll(foes, b => b.ToString()), () => System.Array.IndexOf(foes, C.enemyBots), v => C.enemyBots = foes[v], null); y += Rows.H;
            Rows.Options(_rules, y, "Bot skill", null, new[] { "Recruit", "Regular", "Hardened", "Veteran" }, () => (int)C.difficulty, v => C.difficulty = (BotDifficulty)v, null); y += Rows.H;
            if (def.limits != null) { Rows.Options(_rules, y, "Score to win", null, System.Array.ConvertAll(def.limits, l => l.ToString()), () => System.Array.IndexOf(def.limits, C.scoreLimit), v => C.scoreLimit = def.limits[v], null); y += Rows.H; }
            Rows.Options(_rules, y, "Time limit", null, new[] { "5 min", "10 min", "15 min", "None" }, () => Mathf.Max(0, System.Array.IndexOf(Times, C.timeLimit)), v => C.timeLimit = Times[v], null); PaintModes();
        }
        void PaintModes() { for (var i = 0; i < _modes.Count; i++) { var (item, post, n, h) = _modes[i]; var on = Play.Modes[i].mode == C.mode; post.enabled = on || item.HasFocus; post.color = on ? Style.Amber : Style.Paper.A(0.5f); n.color = on || item.HasFocus ? Style.Paper : Style.Steel; h.color = on || item.HasFocus ? Style.Steel : Style.Faint; } }
        float _width;
        /// <summary>However many maps there are, they share the row; none grows wider than its picture can bear. Anchors do the sharing, so it is right at any size without another look.</summary>
        public override void Tick(float dt)
        {
            var w = Root.rect.width; if (Mathf.Approximately(w, _width) || _maps.Count == 0) return; _width = w; const float gap = 20, left = M + 500, most = 640; var n = _maps.Count; var share = (gap - M - left) / n; share -= Mathf.Max(0, w / n + share - gap - most);
            for (var i = 0; i < n; i++) { var r = _maps[i].card.Root; r.pivot = Ui.TopLeft; r.anchorMin = new Vector2(i / (float)n, 1); r.anchorMax = new Vector2((i + 1f) / n, 1); r.offsetMin = new Vector2(left + i * share, -434); r.offsetMax = new Vector2(left + (i + 1) * share - gap, -186); }
        }
        void PaintMaps() { foreach (var (s, c) in _maps) c.Picked = s == C.scene; }
    }

    /// <summary>The Zombies maps side by side, each with the best night on it.</summary>
    public class ZombiesScreen : MenuScreen
    {
        readonly List<(string scene, MapCard card, TextMeshProUGUI round, TextMeshProUGUI score)> _maps = new(); string _scene; const float Top = -186, High = 460, Most = 880, Gap = 28;
        protected override void Build()
        {
            Header("Zombies"); var maps = Play.Maps(true); if (maps.Count == 0) { Ui.Text(Root, "None", "No Zombies map in this build yet.", 26, Style.Steel).Place(Ui.TopLeft, new Vector2(M, -220), new Vector2(700, 30)); return; }
            foreach (var map in maps) { var s = map.scene; var card = new MapCard(Root, map, () => { if (_scene == s) Play.Zombies(s); else Pick(s); }); _maps.Add((s, card, Stat(card.Root, "Best round", 0, 76), Stat(card.Root, "Best score", 220, 52))); }
            var t = Ui.Text(Root, "Brief", "Shoot for points. Points open doors, buy guns and pay for perks. Find the power. Keep moving.", 24, Style.Steel); t.Place(Ui.BottomLeft, new Vector2(M, 142), new Vector2(1300, 30)); First = Button(Root, "Start", Ui.BottomRight, new Vector2(-M, 40), new Vector2(280, 76), () => Play.Zombies(_scene), primary: true);
            if (Online.Nights) Button(Root, "With friends", Ui.BottomRight, new Vector2(-M - 300, 40), new Vector2(240, 76), () => { Together.Last.mode = GameMode.Zombies; Together.Fit(Together.Last); Host.Open<TogetherScreen>(); });
        }
        /// <summary>Hangs under its card and moves with it.</summary>
        static TextMeshProUGUI Stat(Transform card, string name, float x, float size)
        {
            Ui.Text(card, name, name, 22, Style.Steel).Place(Ui.BottomLeft, new Vector2(x, -20), new Vector2(200, 26), Ui.TopLeft); var v = Ui.Text(card, name + " value", "", size, Style.Bone, Face.Numerals, TextAlignmentOptions.CaplineLeft, false, true); v.Place(Ui.BottomLeft, new Vector2(x, -52), new Vector2(320, 76), Ui.TopLeft); return v;
        }
        protected override void OnShow()
        {
            if (_maps.Count == 0) return; Pick(Play.Newest(true) ?? (_maps.Exists(m => m.scene == Play.LastNight) ? Play.LastNight : _maps[0].scene)); foreach (var (scene, card, round, score) in _maps) { card.Fresh(); var r = GameSettings.Data.Record(scene); round.SetText("{0}", r.round); score.SetText("{0}", r.score); } Tick(0);
        }
        void Pick(string scene) { _scene = scene; foreach (var m in _maps) m.card.Picked = m.scene == scene; }
        /// <summary>The map that Start starts.</summary>
        public string Chosen => _scene;
        float _width;
        /// <summary>However many there are, they share the row by their anchors, as on the Multiplayer page.</summary>
        public override void Tick(float dt)
        {
            var w = Root.rect.width; if (Mathf.Approximately(w, _width) || _maps.Count == 0) return; _width = w; float n = _maps.Count, share = (Gap - 2 * M) / n; share -= Mathf.Max(0, w / n + share - Gap - Most);
            for (var i = 0; i < _maps.Count; i++) { var r = _maps[i].card.Root; r.pivot = Ui.TopLeft; r.anchorMin = new Vector2(i / n, 1); r.anchorMax = new Vector2((i + 1) / n, 1); r.offsetMin = new Vector2(M + i * share, Top - High); r.offsetMax = new Vector2(M + (i + 1) * share - Gap, Top); }
        }
    }
}
