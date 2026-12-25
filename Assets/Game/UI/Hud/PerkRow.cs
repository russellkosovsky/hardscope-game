using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Perk badges beside the tally, in the order they were bought.</summary>
    public class PerkRow : HudPart
    {
        const float Size = 58; readonly RectTransform _root; readonly List<Medal> _badges = new(); readonly List<string> _shown = new(); readonly List<float> _born = new(); float _x;
        public PerkRow(RectTransform parent) => _root = Ui.Rect(parent, "Perks", Ui.BottomLeft, new Vector2(Style.Margin, 40), new Vector2(500, Size));
        public override void Clear() { _shown.Clear(); foreach (var b in _badges) b.Show(false); }
        public override void Tick(float dt)
        {
            _root.Show(HudState.Zombies); if (!HudState.Zombies) return; var p = HudState.Perks; var same = p.Count == _shown.Count; for (var i = 0; same && i < p.Count; i++) same = p[i] == _shown[i];
            if (!same)
            {
                for (var i = 0; i < p.Count; i++)
                {
                    if (i >= _badges.Count) { var b = Ui.Add<Medal>(_root, "Perk", Color.white); b.Place(Ui.BottomLeft, new Vector2(i * (Size + 8) + Size / 2, Size / 2), Vector2.one * Size, Ui.Center); _badges.Add(b); _born.Add(-9); }
                    if (i >= _shown.Count || _shown[i] != p[i]) { _badges[i].Sprite = IconSet.Get("perk_" + Ui.Id(p[i])) ?? IconSet.Get("perk_unknown"); if (!_shown.Contains(p[i])) _born[i] = Time.time; } _badges[i].Show(true);
                }
                for (var i = p.Count; i < _badges.Count; i++) _badges[i].Show(false); _shown.Clear(); _shown.AddRange(p);
            }
            for (var i = 0; i < _shown.Count; i++) { var a = Time.time - _born[i]; if (a > 1.2f) continue; var s = Mathf.LerpUnclamped(1.8f, 1, Ease.Back(a / 0.25f)); _badges[i].rectTransform.localScale = new Vector3(s, s, 1); _badges[i].Glint = Ease.Ramp(a, 0.2f, 0.9f); }
            var x = Style.Margin + RoundTally.Width + 26; if (Mathf.Abs(x - _x) > 0.5f) { _x = Mathf.Abs(_x) < 1 ? x : Smooth.Damp(_x, x, 0.08f, dt); _root.anchoredPosition = new Vector2(_x, 40); }
        }
    }
}
