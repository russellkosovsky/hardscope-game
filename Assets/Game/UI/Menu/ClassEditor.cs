using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>
    /// The player's classes: five default ones, and custom ones with names of their own. On the left the slots of one, and under each gun what is on it; beside them the choices for the slot that is open; on the right the gun itself, turning, with its numbers.
    /// Slots 0 to 6 are the rows. 10 and up are the places on the guns: 10 + 4 * gun + place, where the places are sight, muzzle, magazine and paint. Looking at a choice shows it on the gun and in the numbers; pressing it keeps it.
    /// </summary>
    public class ClassEditor : MenuScreen
    {
        class Slot { public MenuEntry Item; public TextMeshProUGUI Value; public Image Icon; public Shape Post; }
        static readonly string[] Names = { "Primary", "Secondary", "Lethal", "Tactical", "Perk", "Perk", "Perk" }, Places = { "Sight", "Muzzle", "Magazine", "Camo" }; const int OnGun = 10, Paint = 3, Wide = 380;
        readonly List<(MenuEntry item, TextMeshProUGUI text, Shape post, Shape news)> _classes = new(); readonly Slot[] _slots = new Slot[7]; readonly GearCell[] _cells = new GearCell[8]; ScrollList _list; readonly List<(MenuEntry item, Shape mark, string id)> _choices = new(); int _slot, _version = -1; MenuEntry _back;
        SetSwitch _sets; int _set; readonly int[] _lastOf = { 0, Classes.Defaults }; MenuEntry _reset, _rename, _delete, _asked; float _askedFor; bool _naming, _hush; string _typed = ""; float _again; int _since;
        TextMeshProUGUI _name, _kind, _hand, _help, _how; GunBars _bars; Image _flat; TurnHint _turn; TextMeshProUGUI _goal, _news; Shape _newsMark; Ticks _goalMarks;
        public override float Scrim => 0; int Sel => Classes.Chosen; Loadout L => Classes.Get(Sel);
        /// <summary>The tab of the class in use; while the custom ones are looked at and there is none yet, the way to a new one.</summary>
        MenuEntry Tab => _classes[(Sel >= Defaults ? 1 : 0) == _set ? Sel % Defaults : 0].item; const int Defaults = Classes.Defaults;
        static int GunOf(int slot) => slot >= OnGun ? (slot - OnGun) / 4 : slot < 2 ? slot : -1; static int PlaceOf(int slot) => slot >= OnGun ? (slot - OnGun) % 4 : -1;
        WeaponDef Bare(int gun) => WeaponCatalog.Get(gun == 0 ? L.primary : L.secondary); GunSetup Setup(int gun) => gun == 0 ? L.primaryGear ??= new GunSetup() : L.secondaryGear ??= new GunSetup(); WeaponDef Worn(int gun) => Gear.Fit(Bare(gun), Setup(gun));

        protected override void Build()
        {
            var g = Ui.Gradient(Root, "Shade", Style.Ink.A(0.985f), Style.Ink.A(0)); g.Fill(0, -20, 0, -20); g.rectTransform.anchorMax = new Vector2(0.66f, 1); var g2 = Ui.Gradient(Root, "Shade, under the lists", Style.Ink.A(0.5f), Style.Ink.A(0)); g2.Fill(0, -20, 0, -20); g2.rectTransform.anchorMax = new Vector2(0.6f, 1); var low = Ui.Gradient(Root, "Low", Style.Ink.A(0.92f), Style.Ink.A(0), true); low.Fill(0, -20); low.rectTransform.anchorMax = new Vector2(1, 0.42f); Header("Loadouts"); _back = Root.Find("Back").GetComponent<MenuEntry>();
            var stage = Ui.Rect(Root, "Turntable"); stage.anchorMin = new Vector2(0, 0); stage.anchorMax = Vector2.one; stage.offsetMin = new Vector2(M + Wide + 440, 240); stage.offsetMax = new Vector2(-M + 30, -300); GunTurn.Make(stage);
            _sets = new SetSwitch(Root, new Vector2(M + 330, -74), Show); for (var i = 0; i < Defaults; i++) { var k = i; var r = Ui.Rect(Root, "Class " + (i + 1), Ui.TopLeft, new Vector2(M + i * 196, -166), new Vector2(190, 58)); var t = Ui.Text(r, "Name", "", 27, Style.Steel, Face.Display, TextAlignmentOptions.CaplineLeft); t.Fill(4); var p = Ui.Line(r, "Post", Style.Amber); p.Place(Ui.BottomLeft, new Vector2(4, 4), new Vector2(170, 5)); var m = MenuEntry.Make(r, () => Press(k)); m.Focused = PaintTabs; m.Blurred = PaintTabs; _classes.Add((m, t, p, Ui.Mark(r, Ui.TopRight, new Vector2(-18, -14)))); }
            var y = 246f; for (var i = 0; i < 7; i++)
            {
                var k = i; var h = i < 2 ? 76f : 70f; var r = Ui.Rect(Root, Names[i] + i, Ui.TopLeft, new Vector2(M, -y), new Vector2(Wide, h)); var plate = Ui.Box(r, "Plate", Style.Ink.A(0.5f), 3); plate.Fill(); var s = new Slot { Post = Ui.Line(r, "Post", Style.Amber) }; s.Post.Place(Ui.Left, Vector2.zero, new Vector2(7, h)); var n = Ui.Text(r, "Slot", Names[i], 17, Style.Steel); n.Place(Ui.TopLeft, new Vector2(24, -10), new Vector2(200, 20)); s.Value = Ui.Text(r, "Value", "", 26, Style.Paper, Face.Display); s.Value.Place(Ui.TopLeft, new Vector2(24, -34), new Vector2(230, 30)); s.Icon = Ui.Add<Image>(r, "Icon", Style.Paper); s.Icon.preserveAspect = true; s.Icon.Place(Ui.Right, new Vector2(-14, 0), i < 2 ? new Vector2(156, 40) : new Vector2(42, 42));
                s.Item = MenuEntry.Make(r, () => { Choices(k); if (MenuEntry.ByKeys) Landing()?.Focus(); }); s.Item.Focused = () => { plate.color = Style.Paper.A(0.16f); if (MenuEntry.ByKeys) Open(k); }; s.Item.Blurred = () => plate.color = Style.Ink.A(0.5f); _slots[i] = s; y += h + (i < 2 ? 4 : 8); if (i > 1) continue;
                for (var c = 0; c < 4; c++) { var slot = OnGun + 4 * i + c; _cells[4 * i + c] = new GearCell(Root, Places[c] + i, Places[c], new Vector2(M + c * 96, -y), new Vector2(92, 62), () => { Choices(slot); if (MenuEntry.ByKeys) Landing()?.Focus(); }, () => { if (MenuEntry.ByKeys) Open(slot); }); } y += 62 + 14;
            }
            _news = Ui.Text(Root, "News", "", 24, Style.Paper, Face.Display, TextAlignmentOptions.CaplineRight); _news.Place(Ui.TopRight, new Vector2(-M, -92), new Vector2(800, 30)); _newsMark = Ui.Mark(Root, Ui.TopRight, new Vector2(-M, -107)); First = _slots[0].Item; _turn = new TurnHint(Root, new Vector2(M + Defaults * 196 + 4, -182)); _list = ScrollList.Make(Root, "Choices"); var lr = (RectTransform)_list.transform; lr.anchorMin = new Vector2(0, 0); lr.anchorMax = new Vector2(0, 1); lr.pivot = Ui.TopLeft; lr.offsetMin = new Vector2(M + 400, 118); lr.offsetMax = new Vector2(M + 400 + 390, -246);
            _name = Ui.Text(Root, "Weapon", "", 54, Style.Paper, Face.Display, TextAlignmentOptions.CaplineRight); _name.Place(Ui.TopRight, new Vector2(-M, -186), new Vector2(700, 58)); _kind = Ui.Text(Root, "Kind", "", 23, Style.Steel, Face.Text, TextAlignmentOptions.CaplineRight); _kind.richText = true; _kind.Place(Ui.TopRight, new Vector2(-M, -248), new Vector2(700, 26)); _hand = Ui.Text(Root, "Hand", "", 20, Style.Steel, Face.Text, TextAlignmentOptions.CaplineRight); _hand.Place(Ui.TopRight, new Vector2(-M, -280), new Vector2(700, 22)); _flat = Ui.Add<Image>(Root, "Flat", Style.Paper); _flat.preserveAspect = true; _flat.Place(Ui.Right, new Vector2(-M - 40, 90), new Vector2(420, 260)); _flat.enabled = false;
            _help = Ui.Text(Root, "Help", "", 24, Style.Paper, Face.Text, TextAlignmentOptions.CaplineRight, true); _help.Place(Ui.BottomRight, new Vector2(-M, 250), new Vector2(700, 28)); _bars = new GunBars(Root, new Vector2(-M, 52)); _how = Ui.Text(Root, "How", "", 20, Style.Steel); _how.Place(Ui.BottomLeft, new Vector2(M + 520, 59), new Vector2(500, 22));
            _reset = Button(Root, "Reset", Ui.BottomLeft, new Vector2(M + 184, 40), new Vector2(150, 58), () => { if (!Sure(_reset)) return; Classes.Reset(Sel); Turn(Sel); _back.Focus(); }); _rename = Button(Root, "Rename", Ui.BottomLeft, new Vector2(M + 184, 40), new Vector2(150, 58), () => Name(L.name)); _delete = Button(Root, "Delete", Ui.BottomLeft, new Vector2(M + 348, 40), new Vector2(150, 58), () => { if (!Sure(_delete)) return; Classes.Remove(Sel); Turn(Sel); Tab.Focus(); });
        }
        protected override void OnShow() { MenuStage.Go(MenuStage.Spot.Bench); _version = -1; _set = Sel >= Defaults ? 1 : 0; _lastOf[_set] = Sel; PaintAll(); Choices(0); }
        /// <summary>Nothing of the page stays: no gun on the turntable, no patterns.</summary>
        protected override void OnHide() { Named(true); _hush = false; Unask(); MenuStage.Look(null); MenuStage.Show(null); foreach (var c in _choices) UnityEngine.Object.Destroy(c.item.gameObject); _choices.Clear(); foreach (var c in _cells) c.Show(false, null, null, "", false); Swatches.Release(); GunPaint.Forget(); GameSettings.Save(); Classes.Publish(); }
        public override void Tick(float dt)
        {
            _turn.Tick(); if (_hush && HandsOff) _hush = false; if (_naming) Typing(); if (_asked && (_askedFor -= dt) <= 0) Unask(); if (_version != InputHints.Version) { _version = InputHints.Version; How(); Look(_slot, Id(_slot)); }
            if (Host.Turn == 0) return; var cur = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject; var inList = cur && cur.transform.IsChildOf(_list.Content); Turn((Sel + Host.Turn + Classes.Count) % Classes.Count); Services.Audio.Play2D(Cues.UiHover, 0.8f); if (inList) (_choices.FirstOrDefault(c => c.mark.enabled).item ?? Owner(_slot)).Focus(); else if (cur && !cur.GetComponent<MenuEntry>().IsInteractable()) Owner(_slot).Focus(); // the list is new: the highlight goes to what this class carries
        }
        /// <summary>To another class, with the same slot open if its gun has one.</summary>
        void Turn(int k) { Classes.Select(k); _set = k >= Defaults ? 1 : 0; _lastOf[_set] = k; Unask(); How(); PaintAll(); Choices(_slot >= OnGun && !_cells[_slot - OnGun].Item.IsInteractable() ? GunOf(_slot) : _slot); }
        /// <summary>One of the five tabs: its class, or behind the last custom one a new one.</summary>
        void Press(int tab)
        {
            var k = _set * Defaults + tab; if (k < Classes.Count) { Turn(k); return; } if (!Classes.Add()) return; Turn(Sel); Name("");
        }
        /// <summary>The other five, with the one of them that was in use last. Without a custom class yet, only the way to a new one: a copy of the class whose guns are still shown below.</summary>
        void Show(int set) { if (set == 1 && Classes.Count == Defaults) { _set = 1; How(); PaintAll(); Ways(); } else if (Sel / Defaults != set) Turn(Mathf.Min(_lastOf[set], Classes.Count - 1)); else { _set = set; How(); PaintAll(); Ways(); } }
        void How() => _how.text = _naming ? "Type a name, then press Enter." : _set == 1 && Classes.Count == Defaults ? $"It starts as a copy of {L.name}." : InputHints.Device switch { Device.Trackpad => "Two fingers on the gun turn it.", Device.Gamepad => "The right stick turns the gun.", _ => "Drag the gun to turn it." };

        // ---------- names, and what is asked twice
        /// <summary>Not while a name is typed, nor until the key that ended it is let go: neither may move the highlight.</summary>
        public override bool Listens => !_naming && !_hush;
        public override bool CanLeave { get { if (!_naming) return true; var no = Keyboard.current is { escapeKey: { wasPressedThisFrame: true } } || Gamepad.current is { buttonEast: { wasPressedThisFrame: true } }; Named(!no); return !no; } }
        static bool HandsOff => Keyboard.current is not { anyKey: { isPressed: true } } && Gamepad.current is not { buttonSouth: { isPressed: true } };
        /// <summary>The name of the custom class in use is typed in its tab. "" keeps the one it has.</summary>
        void Name(string from) { Named(true); _naming = true; _since = Time.frameCount; _typed = from; if (Keyboard.current != null) Keyboard.current.onTextInput += Type; How(); PaintName(); }
        void Type(char c) { if (_typed.Length >= Classes.LongestName || char.IsControl(c) || c is >= '\uE000' and <= '\uF8FF' || c == ' ' && _typed.Length == 0 || !_classes[0].text.font.HasCharacter(c, true, true)) return; _typed += c; PaintName(); }
        void Typing()
        {
            if (Time.frameCount == _since) return; // the press that asked for it is not the one that ends it
            var k = Keyboard.current; var now = Time.unscaledTime; if (k != null && (k.backspaceKey.wasPressedThisFrame || k.backspaceKey.isPressed && now > _again) && _typed.Length > 0) { _again = now + (k.backspaceKey.wasPressedThisFrame ? 0.4f : 0.05f); _typed = _typed[..^1]; }
            if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) || Gamepad.current is { buttonSouth: { wasPressedThisFrame: true } } || Mouse.current is { leftButton: { wasPressedThisFrame: true } }) { Named(true); Services.Audio.Play2D(Cues.UiConfirm, 0.8f); } else PaintName();
        }
        void Named(bool keep) { if (!_naming) return; _naming = false; _hush = true; if (Keyboard.current != null) Keyboard.current.onTextInput -= Type; if (keep) Classes.Rename(Sel, _typed); How(); PaintAll(); }
        void PaintName() { var t = _classes[Sel % Defaults].text; t.text = (_typed == "" ? L.name : _typed) + (Time.unscaledTime % 1f < 0.55f ? "|" : ""); t.color = _typed == "" ? Style.Steel : Style.Amber; }
        /// <summary>True for the second press within three seconds. The first only turns the word into a question.</summary>
        bool Sure(MenuEntry button) { if (_asked == button) { Unask(); return true; } Unask(); _asked = button; _askedFor = 3; Label(button).text = "Sure?"; Label(button).color = Style.Amber; return false; }
        void Unask() { if (!_asked) return; Label(_asked).text = _asked.name; Label(_asked).color = Style.Paper; _asked = null; }
        static TextMeshProUGUI Label(MenuEntry button) => button.transform.Find("Label").GetComponent<TextMeshProUGUI>();

        MenuEntry Owner(int slot) => slot >= OnGun ? _cells[slot - OnGun].Item : _slots[slot].Item;
        void PaintTabs() { _sets.Set(_set); for (var i = 0; i < _classes.Count; i++) { var (m, t, p, _) = _classes[i]; var on = _set * Defaults + i == Sel; p.enabled = on; t.color = on || m.HasFocus ? Style.Paper : Style.Steel; } }
        void PaintAll()
        {
            for (var i = 0; i < Defaults; i++) { var k = _set * Defaults + i; _classes[i].item.Show(k <= Classes.Count); _classes[i].text.text = k < Classes.Count ? Classes.Get(k).name : "+  New class"; } PaintTabs(); _reset.Show(Classes.Changed(Sel)); _rename.Show(Classes.IsCustom(Sel)); _delete.Show(Classes.IsCustom(Sel)); _how.rectTransform.anchoredPosition = new Vector2(M + (_delete.gameObject.activeSelf ? 520 : _reset.gameObject.activeSelf ? 356 : 200), 59); for (var i = 0; i < 7; i++) { var (name, icon) = Describe(i, Id(i)); _slots[i].Value.text = name; _slots[i].Icon.SetSprite(icon); _slots[i].Post.enabled = i == _slot; }
            Tell(); for (var i = 0; i < 8; i++) { var gun = Bare(i / 4); var id = Id(OnGun + i); var fits = gun && (i % 4 == Paint || Gear.For(gun, (GearSlot)(i % 4)).Any()); _cells[i].Show(fits, i % 4 == Paint ? null : PartIcon(id), i % 4 == Paint ? Swatches.Of(id) : null, id, _slot == OnGun + i); }
        }
        /// <summary>Gold that nobody has looked at yet: one line, and marks on the class and on the camo of the gun that has it.</summary>
        void Tell()
        {
            _news.text = Earned.News; _newsMark.enabled = _news.text != ""; _newsMark.rectTransform.anchoredPosition = new Vector2(-M - _news.preferredWidth - 18, -107); for (var i = 0; i < Defaults; i++) { var k = _set * Defaults + i; var c = k < Classes.Count ? Classes.Get(k) : null; var t = _classes[i]; t.news.enabled = c != null && (Earned.IsNew(c.primary) || Earned.IsNew(c.secondary)); t.news.rectTransform.anchoredPosition = new Vector2(t.text.preferredWidth + 16 - ((RectTransform)t.item.transform).sizeDelta.x, -14); }
            for (var g = 0; g < 2; g++) _cells[4 * g + Paint].New = Bare(g) && Earned.IsNew(Bare(g).id);
        }
        /// <summary>What the class carries there. "" = the gun as it comes.</summary>
        string Id(int slot) => slot switch { 0 => L.primary, 1 => L.secondary, 2 => L.lethal.ToString(), 3 => L.tactical.ToString(), < OnGun => slot - 4 < L.perks.Count ? L.perks[slot - 4] : "", _ when PlaceOf(slot) == Paint => Gear.Camo(Setup(GunOf(slot)).camo)?.Id ?? "", _ => Gear.On(Bare(GunOf(slot)), Setup(GunOf(slot)), (GearSlot)PlaceOf(slot))?.Id ?? "" };
        public static Sprite PartIcon(string id) => string.IsNullOrEmpty(id) ? null : IconSet.Get("gear_" + id);
        static (string, Sprite) Describe(int slot, string id)
        {
            if (slot < 2) { var w = WeaponCatalog.Get(id); return (w ? w.displayName : string.IsNullOrEmpty(id) ? "Empty" : id, Ui.WeaponIcon(w)); } if (slot < 4) return id == "None" ? ("None", null) : (id switch { "Frag" => "Frag grenade", "Sticky" => "Sticky charge", "Flash" => "Flashbang", "Smoke" => "Smoke grenade", _ => id }, IconSet.Get(id.ToLowerInvariant()));
            foreach (var p in Classes.Perks) if (p.id == id) return (p.name, IconSet.Get(id)); return ("None", null);
        }
        IEnumerable<(string id, string group)> Offers(int slot)
        {
            if (slot < 2) { var all = WeaponCatalog.Instance ? WeaponCatalog.Instance.weapons : Array.Empty<WeaponDef>(); foreach (var w in all.Where(w => w && w.inMultiplayer && w.isSecondary == (slot == 1) && w.weaponClass != WeaponClass.Melee).OrderBy(w => Order(w.weaponClass))) yield return (w.id, ClassName(w.weaponClass)); }
            else if (slot == 2) { yield return ("Frag", null); yield return ("Sticky", null); yield return ("None", null); } else if (slot == 3) { yield return ("Flash", null); yield return ("Smoke", null); yield return ("None", null); } else foreach (var p in Classes.Perks) yield return (p.id, null);
        }
        static int Order(WeaponClass c) => c switch { WeaponClass.Sniper => 0, WeaponClass.AssaultRifle => 1, WeaponClass.Smg => 2, WeaponClass.Shotgun => 3, WeaponClass.Lmg => 4, _ => 5 + (int)c };
        static string ClassName(WeaponClass c) => c switch { WeaponClass.AssaultRifle => "Assault rifles", WeaponClass.Smg => "Submachine guns", WeaponClass.Sniper => "Sniper rifles", WeaponClass.Shotgun => "Shotguns", WeaponClass.Lmg => "Machine guns", WeaponClass.Pistol => "Pistols", _ => "Special" };

        // ---------- the list in the middle
        void Choices(int slot)
        {
            _slot = slot; for (var i = 0; i < 7; i++) _slots[i].Post.enabled = i == slot; for (var i = 0; i < 8; i++) _cells[i].Open(OnGun + i == slot); foreach (Transform c in _list.Content) UnityEngine.Object.Destroy(c.gameObject); _choices.Clear(); _goal = null; var y = slot < OnGun ? Rows(slot) : PlaceOf(slot) == Paint ? Camos(slot) : Parts(slot);
            _list.Height = y; _list.Top(); Ways(); Look(slot, Id(slot));
        }
        /// <summary>The keys came to a slot: its list, or back from its list to what the class carries.</summary>
        void Open(int slot) { if (_slot != slot) Choices(slot); else Look(slot, Id(slot)); }
        /// <summary>One choice. It lights up and shows itself on the gun when somebody looks at it, and is kept when pressed.</summary>
        RectTransform Choice(string id, string name, Vector2 at, Vector2 size)
        {
            var slot = _slot; var r = Ui.Rect(_list.Content, name, Ui.TopLeft, new Vector2(at.x, -at.y), size); var plate = Ui.Box(r, "Plate", Style.Ink.A(0.45f), 3, 1.4f, Color.clear); plate.Fill(); var mark = Ui.Line(r, "Mark", Style.Amber); mark.Place(Ui.Left, Vector2.zero, new Vector2(7, size.y)); mark.enabled = id == Id(slot);
            var m = MenuEntry.Make(r, () => Keep(id)); m.Focused = () => { plate.color = slot < OnGun ? Style.Paper.A(0.16f) : Style.Paper.A(0.05f); plate.Second = slot < OnGun ? Style.Paper.A(0.4f) : Style.Paper; Look(slot, id); if (MenuEntry.ByKeys) _list.Reveal(r); }; m.Blurred = () => { plate.color = Style.Ink.A(0.45f); plate.Second = Color.clear; if (slot >= OnGun && _slot == slot && !MenuEntry.ByKeys) Look(slot, Id(slot)); }; _choices.Add((m, mark, id)); return r;
        }
        float Head(string text, float y) { var h = Ui.Text(_list.Content, text, text, 20, Style.Steel); h.Place(Ui.TopLeft, new Vector2(6, -y - 4), new Vector2(340, 22)); return y + 34; }
        float Rows(int slot)
        {
            var y = 0f; string group = null; foreach (var (id, gr) in Offers(slot))
            {
                if (gr != group) { group = gr; y = Head(gr, y + (y > 0 ? 16 : 0)); } var (name, icon) = Describe(slot, id); var r = Choice(id, name, new Vector2(0, y), new Vector2(352, 76)); var t = Ui.Text(r, "Name", name, 25, Style.Paper); t.Fill(24); y += 82;
                if (slot < 2 && Earned.IsNew(id)) Ui.Mark(r, Ui.TopRight, new Vector2(-12, -12));
                if (icon) { var ic = Ui.Add<Image>(r, "Icon", Style.Steel); ic.preserveAspect = true; ic.sprite = icon; ic.Place(Ui.Right, new Vector2(-12, 0), slot < 2 ? new Vector2(140, 36) : new Vector2(44, 44)); }
            }
            return y;
        }
        float Parts(int slot)
        {
            var gun = GunOf(slot); var bare = Bare(gun); var place = (GearSlot)PlaceOf(slot); var y = Head($"{Places[PlaceOf(slot)]}, {bare.displayName}", 0); var without = Gear.Fit(bare, With(gun, place, ""));
            foreach (var p in new GearDef[] { null }.Concat(Gear.For(bare, place)))
            {
                var h = p == null ? 84 : 112; var r = Choice(p?.Id ?? "", p?.Name ?? "As it comes", new Vector2(0, y), new Vector2(352, h)); y += h + 6; var t = Ui.Text(r, "Name", p?.Name ?? "As it comes", 25, Style.Paper); t.Place(Ui.TopLeft, new Vector2(24, -14), new Vector2(240, 28)); var line = Ui.Text(r, "Line", p?.Line ?? Own(bare, place), 18, Style.Steel); line.Place(Ui.TopLeft, new Vector2(24, -46), new Vector2(316, 22)); if (p == null) continue;
                var changes = Ui.Text(r, "Changes", string.Join("   ", GunBars.Changes(without, Gear.Fit(bare, With(gun, place, p.Id))).Select(c => $"<color=#{ColorUtility.ToHtmlStringRGB(c.good ? Style.Gain : Style.Foe)}>{c.text}</color>")), 18, Style.Paper); changes.richText = true; changes.Place(Ui.TopLeft, new Vector2(24, -76), new Vector2(316, 22));
                var icon = Ui.Add<Image>(r, "Icon", Style.Steel); icon.preserveAspect = true; icon.SetSprite(PartIcon(p.Id)); icon.Place(Ui.TopRight, new Vector2(-14, -12), new Vector2(34, 34));
            }
            return y;
        }
        static string Own(WeaponDef gun, GearSlot place) => place switch { GearSlot.Sight => $"Its own sight, {gun.adsZoom:0.##}\u00d7 zoom.", GearSlot.Magazine => gun.magSize + " rounds.", _ => "The barrel as it is." };
        float Camos(int slot)
        {
            var gun = GunOf(slot); var bare = Bare(gun); var y = Head($"{Places[Paint]}, {bare.displayName}", 0); var own = Choice("", "As it comes", new Vector2(0, y), new Vector2(352, 60)); Ui.Text(own, "Name", "As it comes", 25, Style.Paper).Fill(24); y += 68;
            for (var i = 0; i < Gear.Camos.Length; i++)
            {
                var c = Gear.Camos[i]; var open = Earned.Open(c, bare.id); var r = Choice(c.Id, c.Name, new Vector2(i % 3 * 119, y + i / 3 * 122), new Vector2(114, 116)); var picture = Ui.Add<RawImage>(r, "Pattern", open ? Color.white : new Color(0.32f, 0.32f, 0.32f)); picture.texture = Swatches.Of(c.Id); if (!picture.texture) picture.color = Style.Steel.A(0.25f); picture.Place(Ui.Top, new Vector2(0, -5), new Vector2(104, 78)); var t = Ui.Text(r, "Name", c.Name, 18, open ? Style.Paper : Style.Steel, Face.Text, TextAlignmentOptions.Capline); t.Place(Ui.Bottom, new Vector2(0, 8), new Vector2(110, 20)); if (open && c.Headshots > 0 && Earned.IsNew(bare.id)) Ui.Mark(r, Ui.TopRight, new Vector2(-11, -11)); if (open) continue;
                Ui.Icon(r, "Lock", "lock", Style.Paper).Place(Ui.Top, new Vector2(0, -26), new Vector2(34, 34));
            }
            Earned.Seen(bare.id); Tell(); y += (Gear.Camos.Length + 2) / 3 * 122 + 14; var locked = Gear.Camos.FirstOrDefault(c => !Earned.Open(c, bare.id)); if (locked == null) return y; var have = Earned.Headshots(bare.id);
            _goal = Ui.Text(_list.Content, "Goal", $"{locked.Name}: headshots {have} of {locked.Headshots}", 20, Style.Steel); _goal.Place(Ui.TopLeft, new Vector2(6, -y), new Vector2(340, 22)); _goalMarks = Ui.Add<Ticks>(_list.Content, "Goal marks", Style.Amber); _goalMarks.Place(Ui.TopLeft, new Vector2(6, -y - 30), new Vector2(346, 14)); _goalMarks.Spacing = 340f / locked.Headshots; _goalMarks.MarkWidth = 2.4f; _goalMarks.Off = Style.Paper.A(0.25f); _goalMarks.Set(locked.Headshots, have); return y + 52;
        }
        /// <summary>Where the highlight lands in a list that opens: on what is on, and at a gun's place with nothing on it straight on the first part, so that one more press has it.</summary>
        MenuEntry Landing() => _slot >= OnGun && Id(_slot) == "" && _choices.Count > 1 ? _choices[1].item : _choices.FirstOrDefault(c => c.mark.enabled).item ?? _choices.FirstOrDefault().item;

        // ---------- the arrows
        /// <summary>Up and down go through the rows, left and right through the places of a gun and on into the list; left in the list leads back to where it was opened.</summary>
        void Ways()
        {
            var rows = new List<List<MenuEntry>> { _sets.Items.ToList(), _classes.Select(c => c.item).Where(c => c.gameObject.activeSelf).ToList() }; for (var i = 0; i < 7; i++) { rows.Add(new List<MenuEntry> { _slots[i].Item }); if (i < 2) rows.Add(_cells.Skip(4 * i).Take(4).Select(c => c.Item).Where(c => c.IsInteractable()).ToList()); } rows.Add(new[] { _back, _reset, _rename, _delete }.Where(b => b == _back || b.gameObject.activeSelf).ToList()); var end = rows.Count - 1; var into = _choices.FirstOrDefault(c => c.mark.enabled).item ?? _choices.FirstOrDefault().item;
            for (var y = 0; y < rows.Count; y++) for (var x = 0; x < rows[y].Count; x++) Way(rows[y][x], y == 0 ? null : y == 1 ? _sets.Items[_set] : y == 2 ? Tab : rows[y - 1].FirstOrDefault(), y == end ? null : y == 0 ? Tab : rows[y + 1].FirstOrDefault(), x > 0 ? rows[y][x - 1] : null, x + 1 < rows[y].Count ? rows[y][x + 1] : y > 1 && y < end ? into : null);
            var owner = Owner(_slot); var grid = PlaceOf(_slot) == Paint; MenuEntry At(int i) => i >= 0 && i < _choices.Count ? _choices[i].item : null;
            for (var i = 0; i < _choices.Count; i++) { if (!grid || i == 0) { Way(_choices[i].item, At(i - 1), At(i + 1), owner, null); continue; } var col = (i - 1) % 3; Way(_choices[i].item, i < 4 ? At(0) : At(i - 3), At(i + 3), col > 0 ? At(i - 1) : owner, col < 2 ? At(i + 1) : null); }
        }
        static void Way(MenuEntry of, MenuEntry up, MenuEntry down, MenuEntry left, MenuEntry right) => of.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right };

        // ---------- keeping and looking
        void Keep(string id)
        {
            if (_slot >= OnGun)
            {
                var gun = GunOf(_slot); if (PlaceOf(_slot) != Paint) Setup(gun)[(GearSlot)PlaceOf(_slot)] = id; else if (Earned.Open(Gear.Camo(id), Bare(gun).id)) Setup(gun).camo = id; else { Services.Audio.Play2D(Cues.UiDeny); _goal.color = Style.Paper; return; }
            }
            else switch (_slot) { case 0: L.primary = id; L.primaryGear = Kept(L.primaryGear, WeaponCatalog.Get(id)); break; case 1: L.secondary = id; L.secondaryGear = Kept(L.secondaryGear, WeaponCatalog.Get(id)); break; case 2: L.lethal = Enum.Parse<LethalType>(id); break; case 3: L.tactical = Enum.Parse<TacticalType>(id); break; default: while (L.perks.Count < Classes.PerkSlots) L.perks.Add(""); var at = L.perks.IndexOf(id); if (at >= 0) L.perks[at] = L.perks[_slot - 4]; L.perks[_slot - 4] = id; break; } // a perk already worn swaps places
            GameSettings.Write(); Services.Audio.Play2D(Cues.UiConfirm, 0.8f); foreach (var c in _choices) c.mark.enabled = c.id == id; PaintAll(); Ways(); Look(_slot, id); if (MenuEntry.ByKeys) Owner(_slot).Focus();
        }
        /// <summary>What another gun can take over: the parts that fit it, and the paint if it has been earned on that gun.</summary>
        static GunSetup Kept(GunSetup s, WeaponDef gun) { var k = new GunSetup(); if (s == null || !gun) return k; k.camo = Gear.Camo(s.camo) is { } c && Earned.Open(c, gun.id) ? c.Id : ""; foreach (GearSlot p in Enum.GetValues(typeof(GearSlot))) k[p] = Gear.On(gun, s, p)?.Id ?? ""; return k; }
        GunSetup With(int gun, GearSlot place, string part) { var k = Kept(Setup(gun), Bare(gun)); k[place] = part; return k; }
        /// <summary>Shows a choice on the turntable and in the numbers, without keeping it.</summary>
        void Look(int slot, string id)
        {
            var gun = GunOf(slot); if (gun >= 0)
            {
                var bare = slot < 2 ? WeaponCatalog.Get(id) : Bare(gun); var setup = Kept(Setup(gun), bare); if (PlaceOf(slot) == Paint) setup.camo = id; else if (slot >= OnGun) setup[(GearSlot)PlaceOf(slot)] = id; var now = Gear.Fit(bare, setup); var worn = Worn(gun);
                _name.text = bare ? bare.displayName : id; _kind.text = now ? GunBars.Line(now, worn) : ""; _hand.text = now && InputHints.Device == Device.Trackpad ? GunBars.Hand(now) : ""; _help.text = ""; _bars.Show(now, worn); _flat.sprite = Ui.WeaponIcon(bare); _flat.enabled = !MenuStage.Show(now) && _flat.sprite; MenuStage.Look(slot >= OnGun && PlaceOf(slot) != Paint ? (GearSlot)PlaceOf(slot) : null, PlaceOf(slot) == Paint); return;
            }
            var w = slot < 4 && id != "None" ? WeaponCatalog.Get(id.ToLowerInvariant()) : null; var (name, icon) = Describe(slot, id); _name.text = name; _kind.text = _hand.text = ""; _bars.Show(null, null); MenuStage.Look(null);
            _help.text = slot == 2 ? id switch { "Frag" => "Hold to cook it. Bounces. Clears a room.", "Sticky" => "Sticks to walls, and to people.", _ => "" } : slot == 3 ? id switch { "Flash" => "Blinds everyone who sees it go off, you too.", "Smoke" => "Eight seconds of cover. Bots cannot see through it.", _ => "" } : Classes.Perks.FirstOrDefault(p => p.id == id).help ?? ""; var solid = MenuStage.Show(w && w.worldPrefab ? w : null); _flat.enabled = !solid && icon; _flat.sprite = icon;
        }
    }
}
