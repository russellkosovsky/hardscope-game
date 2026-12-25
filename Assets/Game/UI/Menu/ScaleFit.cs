using UnityEngine;

namespace Hardscope
{
    /// <summary>Spreads a row's marks across whatever width it has, and keeps the caret on the value.</summary>
    public class ScaleFit : MonoBehaviour
    {
        public Ticks Ticks; public int Count; public RectTransform Caret; public float Value; float _w = -1, _v = -1, _px;
        void OnEnable() { _w = -1; Canvas.preWillRenderCanvases += Fit; }
        void OnDisable() => Canvas.preWillRenderCanvases -= Fit;
        void Fit()
        {
            var w = ((RectTransform)transform).rect.width; var px = Ticks.canvas ? Ticks.canvas.scaleFactor : 1; if (w < 2 || Mathf.Approximately(px, _px) && Mathf.Approximately(w, _w) && Mathf.Approximately(Value, _v)) return; _w = w; _v = Value; _px = px; var n = Count; while (n > 1 && w / n < 5) n = Mathf.CeilToInt(n / 2f); Ticks.Spacing = w / n; Ticks.Set(n + 1, Mathf.FloorToInt(Value * n + 0.01f) + 1); Caret.anchoredPosition = new Vector2(1.2f + Value * n * Ticks.Snap(w / n, px), 0);
        }
    }
}
