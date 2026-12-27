using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>The way into a game with friends: your name, a game of your own, and every game on this network, which come up by themselves while the page is open.</summary>
    public class TogetherScreen : MenuScreen
    {
        class Row { public string Address; public RectTransform Root; public MenuEntry Item; public Shape Frame; public CanvasGroup Fade; public Image Picture; public TextMeshProUGUI Name, What, People, Note; }
        const float Left = 560, Right = M + 620, RowH = 104, Soft = 26; readonly List<Row> _rows = new(); ScrollList _list; TextEntry _name, _to; MenuEntry _host, _join; RectTransform _news, _none; TextMeshProUGUI _said, _looking; Shape _saidPost, _sweep; IOnline _o; bool _dirty; string _address = "", _joining = "", _trouble = "", _now = ""; float _t, _next;

        protected override void Build()
        {
            Header("Play together"); First = _host = Button(Root, "Host a game", Ui.TopLeft, new Vector2(M, -316), new Vector2(Left, 84), Host_, primary: true); Say("You choose the map and the rules. Friends on the same Wi-Fi see your game by themselves." + (Online.Nights ? $" Everybody needs version {Application.version}." : ""), -418);
            _name = Field("Your name", -186, Left, Together.LongestName, Together.Fits, () => Together.Mine, "", (s, _) => { if (s != "") Together.Mine = s; });
            _to = Field("Join by address", -536, Left - 176, 40, c => c < 128 && (char.IsLetterOrDigit(c) || c is '.' or ':' or '-'), () => _address, "192.168.", (s, enter) => { if (s != "") _address = s; if (enter && _address != "") Join(_address, _address); }); _join = Button(Root, "Join", Ui.TopLeft, new Vector2(M + Left - 160, -568), new Vector2(160, 64), () => { if (_address != "") Join(_address, _address); else _to.Begin(); }); Say("Only when a game does not show up here. The host finds the address in the lobby.", -648);
            Say("The first time, macOS asks whether HARDSCOPE may find devices on your network, and perhaps whether it may accept incoming connections. Choose Allow, or nobody finds anybody.", -770);
            var head = Ui.Text(Root, "Found", "Games on this Wi-Fi", 28, Style.Paper, Face.Display); head.Place(Ui.TopLeft, new Vector2(Right, -188), new Vector2(500, 32));
            _news = Ui.Rect(Root, "News"); Wide(_news, -232, 64); var plate = Ui.Box(_news, "Plate", Style.Paper.A(0.08f), 3); plate.Fill(); _saidPost = Ui.Line(_news, "Post", Style.Foe); _saidPost.Place(Ui.Left, Vector2.zero, new Vector2(7, 64)); _said = Ui.Text(_news, "Said", "", 24, Style.Paper, Face.Text, TextAlignmentOptions.Left); _said.Fill(26, 0, 14); _said.textWrappingMode = TextWrappingModes.Normal;
            _none = Ui.Rect(Root, "None"); Wide(_none, -250, 120); _looking = Ui.Text(_none, "Looking", "", 24, Style.Steel); _looking.Place(Ui.TopLeft, new Vector2(0, -26), new Vector2(700, 28)); var hair = Ui.Line(_none, "Hair", Style.Paper.A(0.2f)); hair.rectTransform.anchorMin = Ui.TopLeft; hair.rectTransform.anchorMax = Ui.TopRight; hair.rectTransform.sizeDelta = new Vector2(0, 1.2f); _sweep = Ui.Line(_none, "Sweep", Style.Amber); _sweep.Place(Ui.TopLeft, Vector2.zero, new Vector2(64, 5), Ui.Left);
            _list = ScrollList.Make(Root, "Games");
        }
        /// <summary>From the right column's left edge to the margin.</summary>
        static void Wide(RectTransform r, float y, float h) { r.anchorMin = new Vector2(0, 1); r.anchorMax = Vector2.one; r.pivot = Ui.TopLeft; r.offsetMin = new Vector2(Right, y - h); r.offsetMax = new Vector2(-M, y); }
        void Say(string text, float y) { var t = Ui.Text(Root, "Line", text, 21, Style.Steel, Face.Text, TextAlignmentOptions.TopLeft); t.textWrappingMode = TextWrappingModes.Normal; t.lineSpacing = 12; t.Place(Ui.TopLeft, new Vector2(M, y), new Vector2(Left, 60)); }
        TextEntry Field(string label, float y, float w, int most, Func<char, bool> fits, Func<string> now, string hint, Action<string, bool> done)
        {
            var l = Ui.Text(Root, label + " label", label, 20, Style.Steel); l.Place(Ui.TopLeft, new Vector2(M, y - 2), new Vector2(w, 22)); var r = Ui.Rect(Root, label, Ui.TopLeft, new Vector2(M, y - 32), new Vector2(w, 64)); var plate = Ui.Box(r, "Plate", Style.Ink.A(0.5f), 3, 1.4f, Style.Paper.A(0.28f)); plate.Fill(); var post = Ui.Line(r, "Post", Style.Amber); post.Place(Ui.Left, Vector2.zero, new Vector2(0, 64), Ui.Left); var t = Ui.Text(r, "Value", "", 30, Style.Paper); t.Fill(24, 0, 12); var how = Ui.Text(r, "How", "Change", 18, Style.Steel, Face.Text, TextAlignmentOptions.CaplineRight); how.Fill(0, 0, 18); how.enabled = false;
            var e = new TextEntry(t, most, fits, now, hint, done); var m = MenuEntry.Make(r, e.Begin); m.Focused = () => { plate.color = Style.Paper.A(0.16f); plate.Second = Style.Paper.A(0.55f); post.rectTransform.sizeDelta = new Vector2(7, 64); how.enabled = label == "Your name"; }; m.Blurred = () => { plate.color = Style.Ink.A(0.5f); plate.Second = Style.Paper.A(0.28f); post.rectTransform.sizeDelta = new Vector2(0, 64); how.enabled = false; }; return e;
        }

        protected override void OnShow()
        {
            _trouble = Together.News; Together.News = _now = ""; _joining = ""; _o = Online.Current; _next = 0; _t = 0; _name.Paint(); _to.Paint(); if (_o != null) { _o.Changed += Dirty; _o.SetName(Together.Mine); if (!Online.Active) _o.Search(true); } else _trouble = "Playing together is not in this build."; Refresh();
        }
        protected override void OnHide() { _name.End(true); _to.End(true); if (_o == null) return; _o.Changed -= Dirty; if (!Online.Active) { if (_o.State == OnlineState.Connecting) Together.Leave(); _o.Search(false); } _o = null; }
        void Dirty() => _dirty = true;
        public override bool Listens => _name.Listens && _to.Listens;
        /// <summary>Esc ends the typing, then gives up joining, then leaves.</summary>
        public override bool CanLeave { get { if (!_name.Leave() | !_to.Leave()) return false; if (_o is not { State: OnlineState.Connecting }) return true; Together.Leave(); _joining = ""; Services.Audio.Play2D(Cues.UiBack); _o.Search(true); Refresh(); return false; } }

        bool Busy => _o == null || _o.State == OnlineState.Connecting || Online.Active;
        void Host_() { if (Busy) return; _trouble = _joining = ""; _o.SetName(Together.Mine); if (!_o.Host(Together.Copy(Together.Last))) Failed(); Refresh(); }
        void Join(string address, string who) { if (Busy) return; _trouble = ""; _joining = who; _o.SetName(Together.Mine); _o.Join(address); Refresh(); }
        /// <summary>Takes the reason along before the next search wipes it away.</summary>
        void Failed() { _trouble = _o.Trouble.Length > 0 ? _o.Trouble : "That did not work."; _joining = ""; _o.Search(true); }

        public override void Tick(float dt)
        {
            _name.Tick(); _to.Tick(); _t += dt; if (_none.gameObject.activeSelf) { var w = _none.rect.width - 64; _sweep.rectTransform.anchoredPosition = new Vector2(w * (0.5f - 0.5f * Mathf.Cos(_t * 0.9f)), 0); }
            if (!_dirty && Time.unscaledTime < _next) return; _dirty = false; _next = Time.unscaledTime + 0.5f; Refresh();
        }
        void Refresh()
        {
            if (_o != null && !Online.Active)
            {
                if (_joining != "" && _o.State != OnlineState.Connecting) Failed(); else if (_o.State == OnlineState.Connecting) { }
                else if (_o.Trouble.Length > 0) _trouble = _now = _o.Trouble; else if (_now != "") { if (_trouble == _now) _trouble = ""; _now = ""; } // it has passed: Allow was pressed, Wi-Fi is on
            }
            var joining = _o is { State: OnlineState.Connecting }; var say = joining ? _o.Trouble.Length > 0 ? $"Joining {_joining}. {_o.Trouble} Esc gives up." : $"Joining {_joining}" : _trouble; _news.Show(say != ""); _said.text = say; _saidPost.color = joining ? Style.Amber : Style.Foe; var high = say == "" ? 0 : Mathf.Max(64, _said.GetPreferredValues(say, _said.rectTransform.rect.width, 0).y + 30); Wide(_news, -232, high); _saidPost.rectTransform.sizeDelta = new Vector2(7, high); var top = say != "" ? -248f - high : -236f; var r = (RectTransform)_list.transform; /* the list starts a little higher: its upper edge is soft */ r.Fill(Right - 12, 118, M - 14, -top - Soft);
            var games = _o?.Games; for (var i = _rows.Count - 1; i >= 0; i--) if (games == null || games.All(g => g.Address != _rows[i].Address)) Drop(i); if (games != null) foreach (var g in games) { var row = _rows.Find(x => x.Address == g.Address); if (row == null) _rows.Add(row = Make(g.Address)); Fill(row, g); }
            for (var i = 0; i < _rows.Count; i++) _rows[i].Root.anchoredPosition = new Vector2(0, -Soft - i * RowH); _list.Height = Soft + _rows.Count * RowH; var none = _rows.Count == 0 && !joining; _none.Show(none); Wide(_none, top - 14, 120); _list.Show(_rows.Count > 0); _looking.text = _o == null ? "" : _t < 12 ? "Looking for games. When a friend hosts one, it comes up here by itself." : "Nothing yet. Same Wi-Fi on both Macs? Or join by the address in the host's lobby."; _sweep.enabled = _o != null;
        }
        void Drop(int i) { var had = _rows[i].Item.HasFocus; _rows[i].Root.gameObject.SetActive(false); UnityEngine.Object.Destroy(_rows[i].Root.gameObject); _rows.RemoveAt(i); if (had) First.Focus(); }
        Row Make(string address)
        {
            var r = new Row { Address = address, Root = Ui.Rect(_list.Content, "Game") }; r.Root.anchorMin = new Vector2(0, 1); r.Root.anchorMax = Vector2.one; r.Root.pivot = Ui.TopLeft; r.Root.sizeDelta = new Vector2(0, RowH - 10); r.Fade = r.Root.Fader(); Ui.Box(r.Root, "Plate", Style.Ink.A(0.6f), 3).Fill();
            var clip = Ui.Rect(r.Root, "Clip", Ui.Left, Vector2.zero, new Vector2(176, RowH - 10)); clip.gameObject.AddComponent<RectMask2D>(); r.Picture = Ui.Add<Image>(clip, "Picture", Color.white); r.Picture.Place(Ui.Center, Vector2.zero, Vector2.zero); r.Picture.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            r.Name = Ui.Text(r.Root, "Name", "", 31, Style.Paper, Face.Display); r.Name.Place(Ui.TopLeft, new Vector2(200, -16), new Vector2(400, 34)); r.What = Ui.Text(r.Root, "What", "", 21, Style.Steel); r.What.Place(Ui.TopLeft, new Vector2(200, -56), new Vector2(460, 24)); r.People = Ui.Text(r.Root, "People", "", 25, Style.Paper, Face.Text, TextAlignmentOptions.CaplineRight); r.People.Place(Ui.TopRight, new Vector2(-22, -19), new Vector2(200, 28)); r.Note = Ui.Text(r.Root, "Note", "", 20, Style.Steel, Face.Text, TextAlignmentOptions.CaplineRight); r.Note.Place(Ui.TopRight, new Vector2(-22, -57), new Vector2(460, 24));
            r.Frame = Ui.Box(r.Root, "Frame", Color.clear, 3, 2, Style.Paper.A(0.2f)); r.Frame.Fill(); r.Item = MenuEntry.Make(r.Root, () => Join(address, r.Name.text)); r.Item.Focused = () => { r.Frame.Second = Style.Paper; r.Frame.Border = 3; if (MenuEntry.ByKeys) _list.Reveal(r.Root); }; r.Item.Blurred = () => { r.Frame.Second = Style.Paper.A(0.2f); r.Frame.Border = 2; }; return r;
        }
        /// <summary>The version comes with the commit it was made from in brackets.</summary>
        static string Number(string version) { var v = Together.Name(version, 40); var i = v.IndexOf(' '); return i > 0 ? v.Substring(0, i) : v; }
        static void Fill(Row r, FoundGame g)
        {
            var full = g.People >= g.Room; var ok = g.SameVersion && !full; r.Name.text = Together.Name(g.Name); r.Root.name = r.Name.text; r.What.text = $"{Play.ModeName(g.Mode)}, {Together.MapName(g.Scene)}"; r.People.text = $"{g.People} of {g.Room}";
            r.Note.text = !g.SameVersion ? Number(g.Version) == Application.version ? "Has another build of this version" : $"Has version {Number(g.Version)}, you have {Application.version}" : full ? "Full" : g.Running ? "Playing now, wait in the lobby" : "In the lobby"; r.Note.color = !g.SameVersion ? Style.Amber : ok && !g.Running ? Style.Gain : Style.Steel;
            var had = r.Item.HasFocus; if (r.Item.interactable != ok) { r.Item.interactable = ok; if (!ok && had && MenuHost.I.Top is { } top) top.First.Focus(); } r.Fade.Alpha(ok ? 1 : 0.55f); var art = Play.Entry(g.Scene)?.preview; r.Picture.SetSprite(art); if (art) r.Picture.GetComponent<AspectRatioFitter>().aspectRatio = Play.Shape(art);
        }
    }
}
