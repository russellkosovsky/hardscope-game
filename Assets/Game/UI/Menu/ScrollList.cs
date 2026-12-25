using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>
    /// A list that follows two fingers. macOS keeps sending scroll steps after the fingers lift, so the glide is the system's own; this adds the soft ends, smooth steps for a wheel, and keeps the
    /// focused row in view when the keys move it.
    /// </summary>
    public class ScrollList : MonoBehaviour, IScrollHandler
    {
        public RectTransform Content; float _y, _to, _height; Shape _thumb, _rail; RectTransform _view; int _steps; float _sum, _most;
        public static ScrollList Make(Transform parent, string name)
        {
            var r = Ui.Rect(parent, name); r.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 26); var a = Ui.Add<HitArea>(r, "Catch", Color.clear); a.Fill(); a.raycastTarget = true; var s = r.gameObject.AddComponent<ScrollList>(); s._view = r; s.Content = Ui.Rect(r, "Content"); s.Content.anchorMin = new Vector2(0, 1); s.Content.anchorMax = Vector2.one; s.Content.pivot = new Vector2(0.5f, 1); s.Content.sizeDelta = new Vector2(-24, 0);
            s._rail = Ui.Line(r, "Rail", Style.Paper.A(0.14f)); s._rail.Place(Ui.TopRight, Vector2.zero, new Vector2(3, 10)); s._thumb = Ui.Line(r, "Thumb", Style.Paper.A(0.6f)); s._thumb.Place(Ui.TopRight, Vector2.zero, new Vector2(3, 40)); return s;
        }
        public float Height { set { _height = value; Content.sizeDelta = new Vector2(Content.sizeDelta.x, value); _to = Mathf.Clamp(_to, 0, Max); } }
        float Max => Mathf.Max(0, _height - _view.rect.height);
        public float Offset { get => _to; set { _y = _to = Mathf.Clamp(value, 0, Max); Apply(); } }
        public void Top() { _y = _to = 0; Apply(); }
        public void OnScroll(PointerEventData e)
        {
            var ticks = e.scrollDelta.y / 6f; if (ticks == 0) return; _steps++; _sum += Mathf.Abs(ticks); _most = Mathf.Max(_most, Mathf.Abs(ticks)); var wheel = Mathf.Abs(ticks) >= 1 && Mathf.Approximately(ticks, Mathf.Round(ticks)) && !Trackpad.Active; _to -= ticks * (wheel ? 96f : 14f); var soft = 90f; _to = Mathf.Clamp(_to, -soft, Max + soft); if (!wheel) _y = Mathf.Lerp(_y, _to, 0.6f);
        }
        /// <summary>What a two-finger scroll is worth on a real pad can only be seen with a hand on it: one line in the player's own log, when a scrolled list closes.</summary>
        void OnDisable() { if (_steps > 0) Debug.Log($"Scroll: {_steps} steps, {_sum:0.0} ticks, largest {_most:0.00}, {(Trackpad.Active ? "trackpad" : "mouse")}"); _steps = 0; _sum = _most = 0; }
        public void Reveal(RectTransform row) { var top = -row.anchoredPosition.y; var h = row.rect.height; var v = _view.rect.height; if (top - 40 < _to) _to = Mathf.Max(0, top - 40); else if (top + h + 40 > _to + v) _to = Mathf.Min(Max, top + h + 40 - v); }
        void Update()
        {
            var dt = UiTime.Delta; var inside = Mathf.Clamp(_to, 0, Max); _to = Smooth.Damp(_to, inside, 0.07f, dt); _y = Smooth.Damp(_y, _to, 0.035f, dt); Apply();
        }
        void Apply() { Content.anchoredPosition = new Vector2(Content.anchoredPosition.x, _y); var m = Max; var on = m > 1; if (_rail.enabled != on) _rail.enabled = _thumb.enabled = on; if (!on) return; var v = _view.rect.height; _rail.rectTransform.sizeDelta = new Vector2(3, v); var th = Mathf.Max(40, v * v / _height); _thumb.rectTransform.sizeDelta = new Vector2(3, th); _thumb.rectTransform.anchoredPosition = new Vector2(0, -(v - th) * Mathf.Clamp01(_y / m)); }
    }
}
