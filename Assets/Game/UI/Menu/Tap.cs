using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Hardscope
{
    /// <summary>A pressable part inside a row (a step button, one of several options, a place on a scale). The row keeps the focus.</summary>
    public class Tap : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Action Click; public Action<bool> Hover; /// <summary>0..1 across the area, on press and while dragging.</summary>
        public Action<float> At;
        public static Tap Make(RectTransform on, Action click, Action<bool> hover = null) { var a = Ui.Add<HitArea>(on, "Hit", Color.clear); a.Fill(); a.raycastTarget = true; var t = on.gameObject.AddComponent<Tap>(); t.Click = click; t.Hover = hover; return t; }
        public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) Click?.Invoke(); }
        public void OnPointerEnter(PointerEventData e) => Hover?.Invoke(true);
        public void OnPointerExit(PointerEventData e) => Hover?.Invoke(false);
        public void OnPointerDown(PointerEventData e) => Report(e);
        public void OnDrag(PointerEventData e) => Report(e);
        void OnDisable() => Hover?.Invoke(false);
        void Report(PointerEventData e) { if (At == null || e.button != PointerEventData.InputButton.Left) return; var r = (RectTransform)transform; if (RectTransformUtility.ScreenPointToLocalPointInRectangle(r, e.position, e.pressEventCamera, out var p)) At(Mathf.InverseLerp(r.rect.xMin, r.rect.xMax, p.x)); }
    }
}
