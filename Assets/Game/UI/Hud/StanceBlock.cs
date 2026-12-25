using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>Bottom left, above the rewards: the stance for a moment when it changes, and what is left of the tactical sprint while it is not whole. Otherwise nothing.</summary>
    public class StanceBlock : HudPart
    {
        readonly Image _icon; readonly Shape _back, _bar; readonly RectTransform _root; readonly CanvasGroup _group; string _shown; float _posedUntil = -9, _spentUntil = -9, _w = -1; const float W = 46;
        public StanceBlock(RectTransform parent)
        {
            _root = Ui.Rect(parent, "Stance", Ui.BottomLeft, new Vector2(Style.Margin, Style.Margin + 104), new Vector2(W, 60)); _group = _root.Fader(); _group.alpha = 0;
            _icon = Ui.Icon(_root, "Icon", "stand", Style.Paper); _icon.Edge().Place(Ui.Top, Vector2.zero, new Vector2(46, 46)); _back = Ui.Line(_root, "Back", Style.Paper.A(0.35f)).Rimmed(); _back.Place(Ui.BottomLeft, Vector2.zero, new Vector2(W, 4)); _bar = Ui.Line(_root, "Sprint", Style.Paper); _bar.Place(Ui.BottomLeft, Vector2.zero, new Vector2(W, 4));
        }
        public override void Tick(float dt)
        {
            _root.Show(!HudState.Zombies && HudState.Alive); if (HudState.Zombies || !HudState.Alive) return;
            var s = HudState.Sliding ? "slide" : HudState.Stance == Stance.Crouch ? "crouch" : HudState.Stance == Stance.Prone ? "prone" : "stand"; if (!ReferenceEquals(s, _shown)) { if (_shown != null) _posedUntil = Time.time + 1.6f; _shown = s; _icon.SetIcon(s); }
            var t = Mathf.Clamp01(HudState.TacSprintLeft); var spent = t < 0.99f; if (spent) _spentUntil = Time.time + 0.4f; if (Mathf.Abs(t - _w) > 0.01f) { _w = t; _bar.rectTransform.sizeDelta = new Vector2(W * t, 4); _bar.color = t < 0.99f ? Style.Amber : Style.Paper; _bar.enabled = t > 0.02f; }
            var posed = Time.time < _posedUntil; var tired = Time.time < _spentUntil; _icon.Alpha(Mathf.MoveTowards(_icon.color.a, posed ? 1 : 0, dt / (posed ? 0.08f : 0.3f))); _group.Alpha(Mathf.MoveTowards(_group.alpha, posed || tired ? 1 : 0, dt / (posed || tired ? 0.1f : 0.3f)));
        }
    }
}
