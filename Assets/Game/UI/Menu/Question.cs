using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Hardscope
{
    /// <summary>Asks before something is lost. By keys the highlight waits on No, so that a second press loses nothing.</summary>
    public class Question
    {
        public readonly RectTransform Root; readonly TextMeshProUGUI _question; readonly MenuEntry _no; MenuEntry _asker; Action _yes;
        public bool Open => Root.gameObject.activeSelf;
        public Question(Transform page, Vector2 corner, Vector2 at)
        {
            Root = Ui.Rect(page, "Confirm", corner, at, new Vector2(560, 150)); _question = Ui.Text(Root, "Question", "", 24, Style.Paper); _question.Place(Ui.TopLeft, new Vector2(0, 0), new Vector2(560, 30));
            MenuScreen.Button(Root, "Yes", Ui.TopLeft, new Vector2(0, -46), new Vector2(160, 62), () => { Hide(); _yes?.Invoke(); }, primary: true); _no = MenuScreen.Button(Root, "No", Ui.TopLeft, new Vector2(176, -46), new Vector2(160, 62), Drop); Hide();
        }
        public void Ask(string q, Action yes) { var cur = EventSystem.current.currentSelectedGameObject; _asker = cur ? cur.GetComponent<MenuEntry>() : null; _question.text = q; _yes = yes; Root.Show(true); if (MenuEntry.ByKeys) _no.Focus(); }
        public void Hide() => Root.Show(false);
        public void Drop() { Hide(); if (_asker) _asker.Focus(); }
        /// <summary>For a page's CanLeave: Esc takes the question back first.</summary>
        public bool Leave() { if (!Open) return true; Services.Audio.Play2D(Cues.UiBack); Drop(); return false; }
    }
}
