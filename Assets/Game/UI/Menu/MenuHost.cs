using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>Runs every menu, in the main menu scene and over a match: a stack of pages, the pause key, the cursor, and the flag that tells the player to let go of the controls.</summary>
    [DefaultExecutionOrder(-50)]
    public class MenuHost : MonoBehaviour
    {
        public static MenuHost I { get; private set; }
        /// <summary>The focus set by opening a page makes no sound.</summary>
        public static int OpenedFrame { get; private set; } = -1;
        readonly List<MenuScreen> _stack = new(); readonly Dictionary<Type, MenuScreen> _pages = new(); Canvas _canvas; RectTransform _root; Shape _scrim; float _scrimA; EventSystem _events; InputSystemUIInputModule _module; bool _paused; float _scale = 1;
        public MenuScreen Top => _stack.Count > 0 ? _stack[^1] : null;
        /// <summary>Kept, not asked for: Scene.name makes a new string on every read.</summary>
        public bool InMenuScene { get; private set; }
        public Canvas Canvas => _canvas;
        /// <summary>Arrow keys, WASD, stick or D-pad: for a page that scrolls instead of moving a highlight.</summary>
        public Vector2 Stick => LoadingCard.Up ? Vector2.zero : _module.move.action.ReadValue<Vector2>();
        /// <summary>-1 or 1 in the frame of a press on Q or E, or on a shoulder button: the tab before or after.</summary>
        public int Turn { get; private set; }

        void Awake()
        {
            I = this; _canvas = Ui.Root("Menus", 30, false, true); _canvas.transform.SetParent(transform, false); _scrim = Ui.Box(_canvas.transform, "Scrim", Style.Ink.A(0)); _scrim.Fill(-4, -4, -4, -4); _root = Ui.Fill(Ui.Rect(_canvas.transform, "Pages")); _canvas.enabled = false;
            var go = new GameObject("Events"); go.transform.SetParent(transform, false); _events = go.AddComponent<EventSystem>(); _events.sendNavigationEvents = true; _module = go.AddComponent<InputSystemUIInputModule>(); _module.AssignDefaultActions(); _module.moveRepeatDelay = 0.35f; _module.moveRepeatRate = 0.08f; _module.deselectOnBackgroundClick = false;
            InMenuScene = SceneManager.GetActiveScene().name == GameSession.MenuScene; SceneManager.sceneLoaded += OnScene;
        }
        void OnDestroy() { SceneManager.sceneLoaded -= OnScene; if (I == this) I = null; }
        void OnScene(Scene s, LoadSceneMode mode) { if (mode == LoadSceneMode.Additive) return; InMenuScene = s.name == GameSession.MenuScene; _scale = 1f; CloseAll(); if (InMenuScene) { HudState.Clear(); Open<MainMenu>(); Together.Follow(this, 0); } } // whatever slow motion was on belongs to the match that is gone, and so do its guns

        public T Page<T>() where T : MenuScreen, new() { if (!_pages.TryGetValue(typeof(T), out var p)) _pages[typeof(T)] = p = new T(); return (T)p; }
        public T Open<T>() where T : MenuScreen, new() { var p = Page<T>(); if (Top == p) return p; OpenedFrame = Time.frameCount; Top?.Hide(false); _stack.Remove(p); _stack.Add(p); p.Show(_root); _canvas.enabled = true; Settle(); return p; }
        public bool Showing<T>() where T : MenuScreen => Top is T;
        /// <summary>On the screen or under the page that is.</summary>
        public bool Holds<T>() where T : MenuScreen { foreach (var p in _stack) if (p is T) return true; return false; }
        /// <summary>Puts these pages on top of each other, as if the player had gone that way. The last one shows.</summary>
        public void Place(params MenuScreen[] pages) { OpenedFrame = Time.frameCount; Top?.Hide(true); _stack.Clear(); _stack.AddRange(pages); Top.Show(_root); _canvas.enabled = true; Settle(); }
        public void Back()
        {
            var t = Top; if (t == null || !t.CanLeave) return; Services.Audio.Play2D(Cues.UiBack); Trackpad.Haptic(HapticKind.UiClick); if (_stack.Count == 1) { if (!InMenuScene) CloseAll(); return; }
            OpenedFrame = Time.frameCount; t.Hide(true); _stack.RemoveAt(_stack.Count - 1); Top.Show(_root); Settle();
        }
        public void CloseAll() { foreach (var p in _stack) p.Hide(true); _stack.Clear(); _events.SetSelectedGameObject(null); Settle(); }
        public void Pause(bool on) { if (on) Open<PauseMenu>(); else if (_paused) CloseAll(); }
        /// <summary>The game stands still exactly while the pause page is open, alone or under another page. With other people in it, it never does.</summary>
        void Settle() { var stop = false; foreach (var p in _stack) stop |= p is PauseMenu && !Online.Active; if (stop == _paused) return; _paused = stop; if (stop) { _scale = Time.timeScale; Time.timeScale = 0; } else Time.timeScale = _scale; }
        /// <summary>HudState.Alive alone can be left over from a match the player walked out of.</summary>
        public static bool PlayerAlive => HudState.Alive && Local.Actor && Local.Actor.IsAlive;
        void OnApplicationQuit() => CloseAll(); // pages save when they close

        void Update()
        {
            var dt = UiTime.Delta; var k = Keyboard.current; var g = Gamepad.current; var esc = k != null && k.escapeKey.wasPressedThisFrame; var start = g != null && g.startButton.wasPressedThisFrame; var b = g != null && g.buttonEast.wasPressedThisFrame; var m = Match.Current; var busy = LoadingCard.Up; if (busy) esc = start = b = false; var listens = !busy && Top is not { Listens: false }; if (_events.sendNavigationEvents != listens) _events.sendNavigationEvents = listens;
            Turn = !listens || Top == null ? 0 : (k != null && k.eKey.wasPressedThisFrame || g != null && g.rightShoulder.wasPressedThisFrame ? 1 : 0) - (k != null && k.qKey.wasPressedThisFrame || g != null && g.leftShoulder.wasPressedThisFrame ? 1 : 0);
            if (Top == null)
            {
                if ((esc || start || !busy && !Application.isFocused && PlayerAlive && !Application.isBatchMode && !Application.isEditor) && !InMenuScene && (m == null || m.Phase != MatchPhase.Ended)) Open<PauseMenu>();
            }
            else if (esc || b || start && Top is PauseMenu) Back();
            Together.Follow(this, dt);
            // The match opens these by itself.
            if (m != null && !InMenuScene)
            {
                if (m.Phase == MatchPhase.Ended && !Showing<EndScreen>() && !(Top is SettingsScreen)) { CloseAll(); Open<EndScreen>(); }
                var pick = m.Phase == MatchPhase.Loading && !GameSession.Config.spectate && Classes.Allowed && !PlayerAlive; if (pick && Top == null) Open<ClassPicker>(); else if (!pick && Top is ClassPicker { Opening: true }) CloseAll();
            }
            Top?.Tick(dt); if (Top != null) { Top.Arrive(dt); if (!_events.currentSelectedGameObject && Top.First && Top.Root.gameObject.activeSelf && (k != null && k.anyKey.wasPressedThisFrame || Stick != Vector2.zero)) Top.First.Focus(); }
            var want = Top?.Scrim ?? 0; _scrimA = Mathf.MoveTowards(_scrimA, want, dt / 0.16f); _scrim.Alpha(_scrimA); _scrim.enabled = _scrimA > 0.003f; _canvas.enabled = Top != null || _scrimA > 0.003f;
            var open = Top != null || busy; if (UiState.MenuOpen != open) UiState.MenuOpen = open;
            var free = open || InMenuScene || !HudState.Visible; if (Application.isBatchMode) return; var mode = free ? CursorLockMode.None : CursorLockMode.Locked; if (Cursor.lockState != mode) Cursor.lockState = mode; free &= !busy && InputHints.Device != Device.Gamepad; if (Cursor.visible != free) Cursor.visible = free;
        }
    }
}
