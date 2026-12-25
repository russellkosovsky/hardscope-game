using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The numbers of a gun in the class editor: five mil scales, and in green and red what a part or another gun would change. Everything is read from the WeaponDef that Gear.Fit gives.</summary>
    public class GunBars
    {
        public static readonly string[] Names = { "Damage", "Range", "Fire rate", "Control", "Speed to aim" }; const int Marks = 30;
        readonly RectTransform _root; readonly Ticks[] _bars = new Ticks[5]; readonly TextMeshProUGUI[] _numbers = new TextMeshProUGUI[5], _changes = new TextMeshProUGUI[5];
        public GunBars(Transform parent, Vector2 at)
        {
            _root = Ui.Rect(parent, "Stats", Ui.BottomRight, at, new Vector2(620, 5 * 38)); for (var i = 0; i < 5; i++)
            {
                var y = -i * 38f; var t = Ui.Text(_root, Names[i], Names[i], 22, Style.Paper, Face.Text, TextAlignmentOptions.CaplineLeft, true); t.Place(Ui.TopLeft, new Vector2(0, y), new Vector2(150, 30)); var b = _bars[i] = Ui.Add<Ticks>(_root, "Bar", Style.Paper); b.Place(Ui.TopLeft, new Vector2(150, y - 5), new Vector2(310, 20)); b.Spacing = 10; b.MarkWidth = 3; b.Off = Style.Paper.A(0.24f);
                _numbers[i] = Ui.Text(_root, "Number", "", 22, Style.Paper, Face.Text, TextAlignmentOptions.CaplineRight, true); _numbers[i].Place(Ui.TopRight, new Vector2(0, y), new Vector2(82, 30)); _changes[i] = Ui.Text(_root, "Change", "", 22, Style.Gain, Face.Text, TextAlignmentOptions.CaplineRight, true); _changes[i].Place(Ui.TopRight, new Vector2(-82, y), new Vector2(76, 30));
            }
        }
        /// <summary>worn: what the class carries now, to compare with.</summary>
        public void Show(WeaponDef gun, WeaponDef worn)
        {
            _root.Show(gun); if (!gun) return;
            for (var i = 0; i < 5; i++)
            {
                var (now, was) = (Number(gun, i), Number(worn ? worn : gun, i)); int lit = Lit(gun, i), then = Lit(worn ? worn : gun, i); var by = now - was; if (by != 0 && lit == then) lit = Mathf.Clamp(lit + (by > 0 == i < 4 ? 1 : -1), 1, Marks); // a small change is a change all the same
                _bars[i].Set(Marks, lit, then); _numbers[i].text = Say(i, now); var on = Mathf.Abs(by) > (i == 4 ? 0.004f : 0.4f); _changes[i].text = !on ? "" : (by > 0 ? "+" : "\u2212") + Say(i, Mathf.Abs(by)); _changes[i].color = by > 0 == i < 4 ? Style.Gain : Style.Foe;
            }
        }
        static int Lit(WeaponDef w, int i) => Mathf.RoundToInt(Share(w, i) * Marks);
        static string Say(int i, float v) => i == 1 ? v.ToString("0") + " m" : i == 4 ? v.ToString("0.00") + " s" : v.ToString("0");

        /// <summary>In the gun's own units: health, metres, rounds a minute, 0 to 100, seconds.</summary>
        public static float Number(WeaponDef w, int i) => i switch
        {
            0 => Mathf.Round(w.DamageAt(4) * w.pellets * w.chestMul), 1 => Reach(w), 2 => Mathf.Round(w.rechamberTime > 0 ? 60f / (w.rechamberTime + 0.1f) : w.rpm), 3 => Mathf.Round(100f / (1f + 1.1f * Climb(w))), _ => Mathf.Round(w.adsInTime * 100f) / 100f
        };
        /// <summary>The same as 0 to 1, for the scale.</summary>
        public static float Share(WeaponDef w, int i) => Mathf.Clamp(i switch { 0 => Number(w, 0) / 110f, 1 => Reach(w) / 100f, 2 => Number(w, 2) / 1000f, 3 => 1f / (1f + 1.1f * Climb(w)), _ => Mathf.InverseLerp(0.5f, 0.12f, w.adsInTime) }, 0.04f, 1f);
        /// <summary>How far the gun keeps four fifths of its damage.</summary>
        static float Reach(WeaponDef w) { var full = w.DamageAt(0); var r = 0f; while (r < 100 && w.DamageAt(r) >= full * 0.8f) r += 1; return r; }
        static float Climb(WeaponDef w) => w.recoilPattern.Length > 0 ? w.recoilPattern.Average(v => v.magnitude) : 0.5f;

        /// <summary>What a part does to this gun, in words with numbers: the good first. a = without it, b = with it.</summary>
        public static IEnumerable<(string text, bool good)> Changes(WeaponDef a, WeaponDef b)
        {
            var all = new List<(string, bool)>(); void Share(float was, float now, string more, string less, bool moreIsGood) { var p = was > 0 ? Mathf.RoundToInt((now / was - 1) * 100) : 0; if (p != 0) all.Add(($"{Mathf.Abs(p)} % {(p > 0 ? more : less)}", p > 0 == moreIsGood)); }
            if (Mathf.Abs(b.adsZoom - a.adsZoom) > 0.02f) all.Add(($"{b.adsZoom:0.##}\u00d7 zoom", true)); if (b.quiet && !a.quiet) all.Add(("Quiet", true)); if (b.magSize != a.magSize) all.Add(($"{b.magSize - a.magSize:+0;\u22120} rounds", b.magSize > a.magSize)); Share(Climb(a), Climb(b), "more climb", "less climb", false);
            Share(a.adsInTime, b.adsInTime, "slower to aim", "faster to aim", false); Share(a.reloadTime, b.reloadTime, "slower to reload", "faster to reload", false); Share(a.hipSpread, b.hipSpread, "wider from the hip", "tighter from the hip", false); Share(a.moveScale, b.moveScale, "faster on foot", "slower on foot", true); Share(Reach(a), Reach(b), "more range", "less range", true); return all.OrderBy(c => c.Item2 ? 0 : 1);
        }
        public static string Kind(WeaponDef w) => w.weaponClass switch { WeaponClass.AssaultRifle => "Assault rifle", WeaponClass.Smg => "Submachine gun", WeaponClass.Sniper => w.fireMode == FireMode.Semi ? "Semi-automatic sniper rifle" : "Bolt-action sniper rifle", WeaponClass.Shotgun => "Shotgun", WeaponClass.Lmg => "Machine gun", WeaponClass.Pistol => "Pistol", _ => "" };
        /// <summary>"Assault rifle, 45 rounds, 2.8 s to reload", with what differs from the worn one in colour. For text that reads tags.</summary>
        public static string Line(WeaponDef w, WeaponDef worn)
        {
            string In(string s, float now, float was, bool more) => Mathf.Abs(now - was) < 0.004f ? s : $"<color=#{ColorUtility.ToHtmlStringRGB(now > was == more ? Style.Gain : Style.Foe)}>{s}</color>"; var time = w.shellReload ? "" : ", " + In($"{w.reloadTime:0.0} s to reload", w.reloadTime, worn ? worn.reloadTime : w.reloadTime, false);
            return $"{Kind(w)}, {In(w.magSize + " rounds", w.magSize, worn ? worn.magSize : w.magSize, true)}{time}";
        }
        /// <summary>What the finger will feel, for the trackpad.</summary>
        public static string Hand(WeaponDef w) => (w.triggerWeight < 0.95f ? "Light trigger" : w.triggerWeight < 1.2f ? "Medium trigger" : "Heavy trigger") + (w.hapticKick < 0.35f ? ", soft kick" : w.hapticKick < 0.62f ? ", firm kick" : ", hard kick");
    }
}
