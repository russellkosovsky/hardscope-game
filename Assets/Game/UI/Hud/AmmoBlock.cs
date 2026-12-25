using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>Right edge, just above where any gun or arm reaches (HudMoments measures it with all of them): count and reserve, the magazine as a mil scale with one mark per round, grenades. The silhouette and the name only show for a moment after a change of weapon; the gun itself is in your hands. A full magazine says nothing: a few seconds after the last change the block is gone until the next shot, reload, grenade or change of weapon.</summary>
    public class AmmoBlock : HudPart
    {
        /// <summary>Height of the numbers' foot above the bottom of the screen.</summary>
        const float Lift = 236;
        readonly RectTransform _root; readonly CanvasGroup _group; readonly TextMeshProUGUI _mag, _reserve, _name; readonly Ticks _ticks; readonly Image _icon, _lethal, _tactical; readonly TextMeshProUGUI _lethalN, _tacticalN; readonly Shape _infinite;
        WeaponDef _weapon; bool _upgraded; int _m = -1, _r = -1, _l = -1, _t = -1; LethalType _lt = (LethalType)99; TacticalType _tt = (TacticalType)99; float _nameUntil, _busyUntil, _kick; bool _alive; Color _magC;
        public AmmoBlock(RectTransform parent)
        {
            _root = Ui.Rect(parent, "Ammo", Ui.BottomRight, new Vector2(-Style.Margin, Lift), new Vector2(240, 220)); _group = _root.Fader(); Ui.Shade(_root, "Ground", 0.6f, Ui.BottomRight, new Vector2(Style.Margin, 56), new Vector2(430, 210));
            _reserve = Ui.Text(_root, "Reserve", "", 32, Style.Steel, Face.Numerals, TextAlignmentOptions.BaselineRight, true); _reserve.Place(Ui.BottomRight, Vector2.zero, new Vector2(80, 1));
            _mag = Ui.Text(_root, "Magazine", "", 80, Style.Paper, Face.Numerals, TextAlignmentOptions.BaselineRight, true); _mag.Place(Ui.BottomRight, new Vector2(-62, 0), new Vector2(200, 1)); _mag.rectTransform.pivot = new Vector2(1, 0);
            _ticks = Ui.Add<Ticks>(_root, "Rounds", Style.Paper); _ticks.Place(Ui.BottomRight, new Vector2(0, 72), new Vector2(200, 16)); _ticks.FromRight = true; _ticks.Off = Style.Paper.A(0.35f); _ticks.Rim = 0.4f; _ticks.MarkWidth = 3f;
            _infinite = Ui.Line(_root, "Blade", Style.Paper).Rimmed(); _infinite.Place(Ui.BottomRight, new Vector2(0, 72), new Vector2(200, 2));
            _lethal = Ui.Icon(_root, "Lethal", "frag", Style.Paper); _lethal.Edge().Place(Ui.BottomRight, new Vector2(-78, 102), new Vector2(30, 30)); _lethalN = Ui.Text(_root, "LethalCount", "", 23, Style.Paper, Face.Numerals, TextAlignmentOptions.CaplineLeft, true); _lethalN.Place(Ui.BottomRight, new Vector2(-54, 106), new Vector2(22, 22));
            _tactical = Ui.Icon(_root, "Tactical", "flash", Style.Paper); _tactical.Edge().Place(Ui.BottomRight, new Vector2(-13, 102), new Vector2(30, 30)); _tacticalN = Ui.Text(_root, "TacticalCount", "", 23, Style.Paper, Face.Numerals, TextAlignmentOptions.CaplineRight, true); _tacticalN.Place(Ui.BottomRight, new Vector2(0, 106), new Vector2(22, 22));
            _icon = Ui.Add<Image>(_root, "Weapon", Style.Paper); _icon.preserveAspect = true; _icon.Edge(0.45f).Place(Ui.BottomRight, new Vector2(6, 142), new Vector2(200, 50)); _name = Ui.Text(_root, "Name", "", 21, Style.Paper, Face.Text, TextAlignmentOptions.CaplineRight, true); _name.Place(Ui.BottomRight, new Vector2(0, 198), new Vector2(360, 24));
        }
        public override void Clear() { _weapon = null; _m = _r = -1; _busyUntil = 0; }
        public override void Tick(float dt)
        {
            var w = HudState.Weapon; var alive = HudState.Alive || HudState.DownedLeft > 0; if (alive != _alive) { _alive = alive; if (alive) Stir(3); } var full = HudState.Mag >= HudState.MagSize && !HudState.Reloading; if (!full) Stir(1.6f);
            var a = !w || !alive || Time.time > _busyUntil ? 0 : HudState.ScopeOverlay ? 0.75f : 1; _group.Alpha(Mathf.MoveTowards(_group.alpha, a, dt / (a < _group.alpha && alive ? 0.5f : 0.12f))); if (!w) return;
            var blade = w.weaponClass == WeaponClass.Melee || HudState.MagSize <= 0;
            if (w != _weapon || HudState.Upgraded != _upgraded)
            {
                _weapon = w; _upgraded = HudState.Upgraded; _icon.SetSprite(w.icon); _icon.color = _upgraded ? Style.Amber : HudState.Zombies ? Style.Bone : Style.Paper; _name.text = _upgraded && !string.IsNullOrEmpty(w.forgeName) ? w.forgeName : string.IsNullOrEmpty(w.displayName) ? w.name : w.displayName; _nameUntil = Time.time + 2.4f; Stir(2.8f); _m = _r = -1;
                _mag.enabled = _reserve.enabled = !blade; _infinite.enabled = blade;
            }
            var told = 1 - Ease.Ramp(Time.time, _nameUntil, _nameUntil + 0.4f); _name.Alpha(told); _icon.Alpha(told); _name.rectTransform.anchoredPosition = new Vector2(0, w.icon ? 198 : 146);
            _ticks.enabled = !blade && !full; if (!blade)
            {
                var low = HudState.Mag <= Mathf.Max(1, HudState.MagSize / 4); var c = HudState.Mag == 0 ? Style.Foe : low ? Style.Amber : HudState.Zombies ? Style.Bone : Style.Paper;
                if (HudState.Mag != _m || c != _magC) { if (HudState.Mag < _m) _kick = 1; _m = HudState.Mag; _magC = c; _mag.SetText("{0}", _m); _mag.color = c; _ticks.color = c; }
                if (HudState.Reserve != _r) { Stir(2.4f); _r = HudState.Reserve; _reserve.SetText("{0}", _r); _reserve.color = _r == 0 ? Style.Foe : Style.Paper.A(0.85f); }
                // While reloading the scale fills up again, so you see how far along it is.
                _ticks.Set(HudState.MagSize, HudState.Reloading ? Mathf.Max(_m, Mathf.FloorToInt(HudState.ReloadProgress * HudState.MagSize)) : _m); _mag.Alpha(HudState.Reloading ? 0.45f : 1);
                if (_kick > 0) { _kick = Mathf.MoveTowards(_kick, 0, dt / 0.08f); var s = 1 + 0.045f * _kick; _mag.rectTransform.localScale = new Vector3(s, s, 1); }
            }
            Equip(_lethal, _lethalN, HudState.Lethal != LethalType.None, HudState.LethalCount, ref _l, HudState.Lethal != _lt, HudState.Lethal == LethalType.Sticky ? "sticky" : "frag"); _lt = HudState.Lethal;
            Equip(_tactical, _tacticalN, HudState.Tactical != TacticalType.None, HudState.TacticalCount, ref _t, HudState.Tactical != _tt, HudState.Tactical == TacticalType.Smoke ? "smoke" : "flash"); _tt = HudState.Tactical;
        }
        void Stir(float seconds) => _busyUntil = Mathf.Max(_busyUntil, Time.time + seconds);
        void Equip(Image icon, TextMeshProUGUI n, bool has, int count, ref int shown, bool changed, string art)
        {
            if (changed) { icon.SetIcon(art); icon.enabled = has && icon.sprite; n.enabled = has; } if (!has || count == shown && !changed) return; Stir(2.4f); shown = count; n.SetText("{0}", count); icon.Alpha(count > 0 ? 1 : 0.28f); n.Alpha(count > 0 ? 1 : 0.28f);
        }
    }
}
