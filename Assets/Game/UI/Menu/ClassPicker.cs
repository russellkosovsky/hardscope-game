using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>Pick a class before the match, or from the pause menu for the next life. One press deploys. Under the cards, in words, what the highlighted one carries.</summary>
    public class ClassPicker : MenuScreen
    {
        class Card { public MenuEntry Item; public Shape Frame, Mark; public TextMeshProUGUI Name, Number, Guns, Perks; public Image Primary, Secondary, Lethal, Tactical; public Image[] Perk; public Image[][] Parts; }
        readonly List<Card> _cards = new(); readonly (TextMeshProUGUI name, TextMeshProUGUI line)[] _about = new (TextMeshProUGUI, TextMeshProUGUI)[Columns]; const int Columns = Classes.Defaults; SetSwitch _sets; TurnHint _turn; int _set; TextMeshProUGUI _where, _hint, _back; int _left = -1, _version = -1; public bool Opening = true;
        static readonly GearSlot[] Slots = { GearSlot.Sight, GearSlot.Muzzle, GearSlot.Magazine };
        protected override void Build()
        {
            Header("Choose a class"); _back = Root.Find("Back/Label").GetComponent<TextMeshProUGUI>(); _where = Ui.Text(Root, "Where", "", 24, Style.Steel, Face.Text, TextAlignmentOptions.CaplineRight); _where.Place(Ui.TopRight, new Vector2(-M, -84), new Vector2(800, 28));
            _sets = new SetSwitch(Root, new Vector2(M + 330, -74), k => { Fill(k); About(Classes.Get(k * Columns)); }); _turn = new TurnHint(Root, new Vector2(M + 620, -84)); for (var i = 0; i < Columns; i++)
            {
                var k = i; var r = Column("Class " + (i + 1), i, -196, -720); var a = Column("About " + (i + 1), i, -752, -910); var what = Ui.Text(a, "What", new[] { "Primary", "Secondary", "Perk", "Perk", "Perk" }[i], 18, Style.Steel); what.Place(Ui.TopLeft, new Vector2(20, 0), new Vector2(200, 20)); _about[i].name = Ui.Text(a, "Name", "", 27, Style.Paper, Face.Display); _about[i].name.Place(Ui.TopLeft, new Vector2(20, -27), new Vector2(280, 30)); _about[i].line = Ui.Text(a, "Line", "", 20, Style.Steel, Face.Text, TextAlignmentOptions.TopLeft); _about[i].line.textWrappingMode = TextWrappingModes.Normal; _about[i].line.Fill(20, 0, 12, 66);
                var c = new Card { Perk = new Image[3] }; Ui.Box(r, "Plate", Style.Ink.A(0.6f), 3).Fill(); c.Frame = Ui.Box(r, "Frame", Color.clear, 3, 2, Style.Paper.A(0.22f)); c.Frame.Fill();
                c.Mark = Ui.Line(r, "Picked", Style.Amber); c.Mark.rectTransform.anchorMin = Ui.BottomLeft; c.Mark.rectTransform.anchorMax = Ui.BottomRight; c.Mark.rectTransform.pivot = Ui.Bottom; c.Mark.rectTransform.offsetMin = Vector2.zero; c.Mark.rectTransform.offsetMax = new Vector2(0, 6); c.Number = Ui.Text(r, "Key", "", 20, Style.Steel, Face.Text, TextAlignmentOptions.CaplineRight); c.Number.Place(Ui.TopRight, new Vector2(-18, -24), new Vector2(40, 22)); c.Name = Ui.Text(r, "Name", "", 34, Style.Paper, Face.Display); c.Name.Place(Ui.TopLeft, new Vector2(20, -18), new Vector2(250, 36));
                Image Gun(float y, float h) { var g = Ui.Add<Image>(r, "Gun", Style.Paper); g.preserveAspect = true; g.rectTransform.anchorMin = new Vector2(0, 1); g.rectTransform.anchorMax = Vector2.one; g.rectTransform.pivot = Ui.Top; g.rectTransform.offsetMin = new Vector2(16, y - h); g.rectTransform.offsetMax = new Vector2(-16, y); return g; } c.Primary = Gun(-82, 72); c.Secondary = Gun(-214, 50);
                c.Guns = Ui.Text(r, "Primary", "", 21, Style.Steel); c.Guns.Place(Ui.TopLeft, new Vector2(20, -162), new Vector2(260, 24)); c.Perks = Ui.Text(r, "Secondary", "", 21, Style.Steel); c.Perks.Place(Ui.TopLeft, new Vector2(20, -272), new Vector2(260, 24)); c.Lethal = Ui.Icon(r, "Lethal", null, Style.Paper); c.Lethal.Place(Ui.TopLeft, new Vector2(20, -330), new Vector2(40, 40)); c.Tactical = Ui.Icon(r, "Tactical", null, Style.Paper); c.Tactical.Place(Ui.TopLeft, new Vector2(76, -330), new Vector2(40, 40)); for (var p = 0; p < 3; p++) { c.Perk[p] = Ui.Icon(r, "Perk", null, Style.Amber); c.Perk[p].Place(Ui.TopLeft, new Vector2(20 + p * 58, -408), new Vector2(44, 44)); }
                c.Parts = new Image[2][]; for (var g = 0; g < 2; g++) { c.Parts[g] = new Image[3]; for (var p = 0; p < 3; p++) { c.Parts[g][p] = Ui.Icon(r, "Part", null, Style.Paper); c.Parts[g][p].Place(Ui.TopRight, new Vector2(-18 - (2 - p) * 32, g == 0 ? -160 : -270), new Vector2(27, 27)); } } c.Item = MenuEntry.Make(r, () => Pick(_set * Columns + k)); c.Item.Focused = () => { c.Frame.Second = Style.Paper; c.Frame.Border = 3; About(Classes.Get(_set * Columns + k)); }; c.Item.Blurred = () => { c.Frame.Second = Style.Paper.A(0.22f); c.Frame.Border = 2; }; _cards.Add(c);
            }
            _hint = Ui.Text(Root, "Hint", "", 23, Style.Steel); _hint.Place(Ui.BottomLeft, new Vector2(M + 200, 56), new Vector2(1100, 26));
        }
        RectTransform Column(string name, int i, float top, float bottom) { const float gap = 14; var r = Ui.Rect(Root, name); r.anchorMin = new Vector2(i / 5f, 1); r.anchorMax = new Vector2((i + 1) / 5f, 1); r.pivot = Ui.TopLeft; r.offsetMin = new Vector2(Mathf.Lerp(M, -M, i / 5f) + (i > 0 ? gap / 2 : 0), bottom); r.offsetMax = new Vector2(Mathf.Lerp(M, -M, (i + 1) / 5f) - (i < 4 ? gap / 2 : 0), top); return r; }
        void About(Loadout l)
        {
            void Gun(int i, string id, GunSetup gear) { var w = Gear.Fit(WeaponCatalog.Get(id), gear); _about[i].name.text = w ? w.displayName : "None"; _about[i].line.text = w ? $"{GunBars.Kind(w)}, {w.magSize} rounds" + string.Concat(Slots.Select(s => Gear.On(w, gear, s)).Where(p => p != null).Select((p, k) => (k == 0 ? "\n" : ", ") + p.Name)) : ""; }
            Gun(0, l.primary, l.primaryGear); Gun(1, l.secondary, l.secondaryGear); for (var i = 0; i < Classes.PerkSlots; i++) { var id = i < l.perks.Count ? l.perks[i] : null; var p = System.Array.Find(Classes.Perks, x => x.id == id); _about[2 + i].name.text = p.name ?? "None"; _about[2 + i].line.text = p.help ?? ""; }
        }
        protected override void OnShow()
        {
            Fill(Classes.Chosen / Columns); First = _cards[Classes.Chosen % Columns].Item; _left = -1; var m = Match.Current; _where.text = m == null ? "" : Play.ModeName(m.Mode) + ", " + Play.MapName;
        }
        /// <summary>The five default classes, or the custom ones. The switch between them is only there once there are any.</summary>
        void Fill(int set)
        {
            _set = set; _sets.Show(Classes.Count > Columns); _sets.Set(set);
            for (var i = 0; i < _cards.Count; i++) { var k = set * Columns + i; var c = _cards[i]; c.Item.Show(k < Classes.Count); if (k >= Classes.Count) continue; var l = Classes.Get(k); c.Number.SetText("{0}", Classes.Number(k)); WeaponDef a = WeaponCatalog.Get(l.primary), b = WeaponCatalog.Get(l.secondary); c.Name.text = l.name; c.Primary.SetSprite(a ? a.icon : null); c.Secondary.SetSprite(b ? b.icon : null); c.Guns.text = a ? a.displayName : l.primary; c.Perks.text = b ? b.displayName : l.secondary; c.Lethal.SetIcon(l.lethal == LethalType.None ? null : l.lethal.ToString().ToLowerInvariant()); c.Tactical.SetIcon(l.tactical == TacticalType.None ? null : l.tactical.ToString().ToLowerInvariant()); for (var p = 0; p < 3; p++) c.Perk[p].SetIcon(p < l.perks.Count ? l.perks[p] : null); for (var g = 0; g < 2; g++) for (var p = 0; p < 3; p++) c.Parts[g][p].SetSprite(ClassEditor.PartIcon(Gear.On(g == 0 ? a : b, g == 0 ? l.primaryGear : l.secondaryGear, Slots[p])?.Id)); c.Mark.enabled = k == Classes.Chosen; }
            if (_cards.Find(c => c.Item.HasFocus) is { } on) About(Classes.Get(set * Columns + _cards.IndexOf(on)));
        }
        protected override void OnHide() => Opening = true;
        public override bool CanLeave { get { if (!Opening) return true; Host.Open<PauseMenu>(); return false; } }
        public override void Tick(float dt)
        {
            var left = Opening && Match.Current is { Phase: MatchPhase.Loading } m ? Mathf.CeilToInt(m.TimeLeft) : 0; if (left != _left || _version != InputHints.Version) { _left = left; _version = InputHints.Version; _back.text = Opening ? "Menu" : "Back"; var pad = InputHints.Device == Device.Gamepad; if (left > 0) _hint.SetText(pad ? "Pick a class to deploy. The match starts by itself in {0} s." : "Press a class to deploy, or its number. The match starts by itself in {0} s.", left); else _hint.text = pad ? "Pick a class for your next life." : "Press a class for your next life, or its number."; }
            _turn.Tick(); if (Classes.Count <= Columns) _turn.Hide(); else if (Host.Turn != 0) { var on = _cards.FindIndex(c => c.Item.HasFocus); Fill(1 - _set); Services.Audio.Play2D(Cues.UiHover, 0.8f); if (on >= 0 && !_cards[on].Item.isActiveAndEnabled) _cards[0].Item.Focus(); }
            if (Keys && Classes.Pressed(Keyboard.current) is >= 0 and var picked) Pick(picked);
        }
        void Pick(int i) { var opening = Opening; Classes.Select(i); Services.Audio.Play2D(Cues.UiConfirm); if (opening || !MenuHost.PlayerAlive || Match.Current is { Phase: MatchPhase.Warmup }) Match.Current?.RequestSpawn(GameSession.Loadout); Host.CloseAll(); }
    }
}
