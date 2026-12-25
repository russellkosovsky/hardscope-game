using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>Anything in a menu that can hold the focus. Pointing at it focuses it, so trackpad, mouse, keys and gamepad share one highlight. Press, click, Enter or A activates.</summary>
    public class MenuEntry : Selectable, IPointerClickHandler, ISubmitHandler
    {
        public Action Click, Focused, Blurred; public Func<bool, bool> Adjust; public string Help; public bool Quiet;
        public bool HasFocus { get; private set; }
        /// <summary>True while the keys or a gamepad moved the focus last, so lists know to follow it.</summary>
        public static bool ByKeys { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() => ByKeys = false;
        float _press;
        /// <summary>1 right after a press, back to 0 in a moment.</summary>
        public float Pressed => _press;

        public static MenuEntry Make(RectTransform on, Action click = null, bool fill = true)
        {
            var area = Ui.Add<HitArea>(on, "Hit", Color.clear); if (fill) area.Fill(); area.raycastTarget = true; area.transform.SetAsFirstSibling(); var m = on.gameObject.AddComponent<MenuEntry>(); m.targetGraphic = null; m.transition = Transition.None; m.Click = click; return m;
        }
        public override void OnPointerEnter(PointerEventData e) { base.OnPointerEnter(e); if (e.delta.sqrMagnitude > 0 || !ByKeys) { ByKeys = false; Focus(); } }
        public void Focus() { var es = EventSystem.current; if (es && IsInteractable() && es.currentSelectedGameObject != gameObject) es.SetSelectedGameObject(gameObject); }
        public override void OnSelect(BaseEventData e) { base.OnSelect(e); if (HasFocus) return; HasFocus = true; if (!Quiet && Time.frameCount != MenuHost.OpenedFrame) { Services.Audio.Play2D(Cues.UiHover, 0.7f); Trackpad.Haptic(HapticKind.UiHover); } Focused?.Invoke(); }
        public override void OnDeselect(BaseEventData e) { base.OnDeselect(e); if (!HasFocus) return; HasFocus = false; Blurred?.Invoke(); }
        protected override void OnDisable() { base.OnDisable(); if (HasFocus) { HasFocus = false; Blurred?.Invoke(); } }
        public override void OnMove(AxisEventData e)
        {
            ByKeys = true; if (Adjust != null && e.moveDir is MoveDirection.Left or MoveDirection.Right && Adjust != null && Adjust(e.moveDir == MoveDirection.Right)) { Tick(); return; } base.OnMove(e);
        }
        public void OnPointerClick(PointerEventData e) { if (e.button != PointerEventData.InputButton.Left) return; ByKeys = false; Fire(); }
        public void OnSubmit(BaseEventData e) { ByKeys = true; Fire(); }
        void Fire() { if (!IsInteractable() || Click == null) return; Tick(); Click(); }
        public void Tick() { _press = 1; Services.Audio.Play2D(Cues.UiClick); Trackpad.Haptic(HapticKind.UiClick); }
        void Update() { if (_press > 0) _press = Mathf.MoveTowards(_press, 0, UiTime.Delta / 0.16f); }
    }
}
