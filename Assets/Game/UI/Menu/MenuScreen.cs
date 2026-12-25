using System;
using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>One full-screen page of the menus. Built once, on first use.</summary>
    public abstract class MenuScreen
    {
        public RectTransform Root; public CanvasGroup Fade; public MenuEntry First; MenuEntry _last; bool _built; protected const float M = 72f;
        protected MenuHost Host => MenuHost.I;
        /// <summary>Darkness over the world behind this page.</summary>
        public virtual float Scrim => 0.955f;
        protected abstract void Build();
        protected virtual void OnShow() { }
        protected virtual void OnHide() { }
        public virtual void Tick(float dt) { }
        /// <summary>False while the loading card is up: pages prepare themselves under it but take no keys.</summary>
        protected static bool Keys => !LoadingCard.Up;
        /// <summary>Esc or B. Returns false when the page wants to stay.</summary>
        public virtual bool CanLeave => true;
        /// <summary>False while the page wants no help from the menus' own keys: it is waiting for a key to bind, or has only just come up under busy fingers.</summary>
        public virtual bool Listens => true;
        public void Show(RectTransform parent)
        {
            if (!_built) { _built = true; Root = Ui.Fill(Ui.Rect(parent, GetType().Name)); Fade = Root.Fader(); Build(); } Root.Show(true); Root.SetAsLastSibling(); Fade.alpha = 0; Arrive(0); OnShow(); var f = _last && _last.IsActive() && _last.IsInteractable() ? _last : First; if (f) f.Focus();
        }
        /// <summary>A page fades in while it settles the last few units into place.</summary>
        public void Arrive(float dt) { var a = Fade.alpha; if (a >= 1 && dt > 0) return; a = Mathf.MoveTowards(a, 1, dt / 0.14f); Fade.alpha = a; Root.anchoredPosition = new Vector2(0, -16 * (1 - Ease.Out(a))); }
        public void Hide(bool forget) { if (Root) { var es = UnityEngine.EventSystems.EventSystem.current; var cur = es && es.currentSelectedGameObject ? es.currentSelectedGameObject.GetComponent<MenuEntry>() : null; _last = !forget && cur && cur.transform.IsChildOf(Root) ? cur : null; Root.Show(false); OnHide(); } }

        /// <summary>Page title over a duplex rule, and a Back button with its key.</summary>
        protected void Header(string title)
        {
            var t = Ui.Text(Root, "Title", title, 58, Style.Paper, Face.Display, TextAlignmentOptions.CaplineLeft); t.Place(Ui.TopLeft, new Vector2(M, -66), new Vector2(900, 60)); var d = Ui.Duplex(Root, "Rule", Style.Amber, Style.Paper.A(0.35f), 64, 5); d.anchorMin = new Vector2(0, 1); d.anchorMax = Vector2.one; d.offsetMin = new Vector2(M, -150); d.offsetMax = new Vector2(-M, -144);
            Button(Root, "Back", Ui.BottomLeft, new Vector2(M, 40), new Vector2(170, 58), Host.Back, "menu_back");
        }
        /// <summary>A text button. The amber post slides in from its left when it has the focus.</summary>
        public static MenuEntry Button(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Action click, string key = null, bool primary = false)
        {
            var r = Ui.Rect(parent, label, anchor, pos, size); var plate = Ui.Box(r, "Plate", primary ? Style.Amber : Style.Ink.A(0.5f), 3, primary ? 0 : 1.4f, Style.Paper.A(0.28f)); plate.Fill(); var post = Ui.Line(r, "Post", primary ? Style.Paper : Style.Amber); post.Place(Ui.Left, Vector2.zero, new Vector2(0, size.y), Ui.Left);
            var t = Ui.Text(r, "Label", label, primary ? 30 : 25, primary ? Style.Ink : Style.Paper, primary ? Face.Display : Face.Text, TextAlignmentOptions.CaplineLeft); t.Fill(24, 0, 8, 0);
            if (key != null) { var k = Ui.Text(r, "Key", "", 18, Style.Steel, Face.Text, TextAlignmentOptions.CaplineRight); k.Fill(0, 0, 18, 0); KeyLabel.Make(k, key); }
            var m = MenuEntry.Make(r, click); var idle = plate.color; m.Focused = () => { plate.color = primary ? Color.Lerp(Style.Amber, Color.white, 0.28f) : Style.Paper.A(0.16f); post.rectTransform.sizeDelta = new Vector2(7, size.y); plate.Second = Style.Paper.A(0.55f); }; m.Blurred = () => { plate.color = idle; post.rectTransform.sizeDelta = new Vector2(0, size.y); plate.Second = Style.Paper.A(0.28f); }; return m;
        }
    }
}
