using UnityEngine;
using UnityEngine.EventSystems;

namespace Hardscope
{
    /// <summary>The part of the page where the gun stands: press and drag, or two fingers, turn it. The right stick does the same.</summary>
    public class GunTurn : MonoBehaviour, IPointerDownHandler, IDragHandler, IScrollHandler, IPointerEnterHandler, IPointerExitHandler
    {
        Canvas _canvas; bool _over, _mine;
        public static GunTurn Make(RectTransform on) { var a = Ui.Add<HitArea>(on, "Hit", Color.clear); a.Fill(); a.raycastTarget = true; var t = on.gameObject.AddComponent<GunTurn>(); t._canvas = on.GetComponentInParent<Canvas>().rootCanvas; return t; }
        public void OnPointerEnter(PointerEventData e) => _over = true;
        public void OnPointerExit(PointerEventData e) => _over = false;
        void OnDisable() => _over = _mine = false;
        public void OnPointerDown(PointerEventData e) => MenuStage.Turn(Vector2.zero);
        public void OnDrag(PointerEventData e) => MenuStage.Turn(e.delta / _canvas.scaleFactor * 0.32f, true);
        /// <summary>Only a mouse wheel, which knows up and down. The system's scrolling for two fingers is left alone: they are read below, in millimetres, like the look in play.</summary>
        public void OnScroll(PointerEventData e) { if (Trackpad.Active) return; var by = e.scrollDelta / 6f; if (by.x == 0) by = new Vector2(by.y, 0); MenuStage.Turn(by * 12f); }
        void Update()
        {
            if (Trackpad.Active) { var by = Trackpad.Current.TurnInMenu(UiTime.Delta, out var down); if (down) _mine = _over; if (_mine && (down || by != Vector2.zero)) MenuStage.Turn(by); }
            var g = UnityEngine.InputSystem.Gamepad.current; if (g == null) return; var s = g.rightStick.ReadValue(); if (s.sqrMagnitude > 0.02f) MenuStage.Turn(s * (150 * UiTime.Delta));
        }
    }
}
