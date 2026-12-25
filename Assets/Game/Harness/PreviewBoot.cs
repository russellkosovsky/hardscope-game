using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// Playable previews before the real menu exists: starts a match, and Esc opens a panel to pick map, gun and aiming scheme.
    /// Does nothing once a MainMenu scene is in the build.
    /// </summary>
    public class PreviewBoot : MonoBehaviour
    {
        readonly List<string> _maps = new(); GUIStyle _text, _mid, _button; bool _open;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Application.isEditor || ScenarioRunner.Arg("-scenario") != null) return;
            var p = new List<string>(); for (var i = 0; i < SceneManager.sceneCountInBuildSettings; i++) p.Add(Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)));
            if (p.Contains(GameSession.MenuScene)) return;
            var b = new GameObject("PreviewBoot").AddComponent<PreviewBoot>(); DontDestroyOnLoad(b.gameObject); b._maps.AddRange(p.FindAll(n => n.StartsWith("MP_"))); b._maps.AddRange(p.FindAll(n => n.StartsWith("ZM_")));
            GameSession.Loadout = new Loadout { primary = "longbow", secondary = "p9" }; b.Load(ScenarioRunner.Arg("-map", "MP_Drydock"));
        }
        void Load(string scene)
        {
            if (!_maps.Contains(scene)) return; var zm = scene.StartsWith("ZM_");
            GameSession.Start(new MatchConfig { mode = zm ? GameMode.Zombies : GameMode.TeamDeathmatch, scene = scene, friendlyBots = 5, enemyBots = 6, difficulty = BotDifficulty.Recruit }); Open(false);
        }
        void Open(bool on) { _open = on; UiState.MenuOpen = on; Time.timeScale = on ? 0 : 1; Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = on; }

        void Update()
        {
            if (Keyboard.current is { } k && k.escapeKey.wasPressedThisFrame) Open(!_open);
            if (!_open && Application.isFocused && Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }

        void OnGUI()
        {
            var u = Screen.height / 100f; _text ??= new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true }; _mid ??= new GUIStyle(_text) { alignment = TextAnchor.MiddleCenter }; _button ??= new GUIStyle(GUI.skin.button) { richText = true };
            _text.fontSize = _mid.fontSize = _button.fontSize = Mathf.RoundToInt(u * 2.1f);
            if (_open) { Panel(u); return; }
            GUI.color = new Color(1, 1, 1, 0.55f); GUI.Label(new Rect(0, u * 1f, Screen.width, u * 4), "Early preview    Esc: map, gun, aiming", _mid); GUI.color = Color.white;
            if (Match.Current is { Phase: MatchPhase.Ended }) GUI.Label(new Rect(0, Screen.height * 0.75f, Screen.width, u * 6), "Esc to play again", _mid);
        }

        void Panel(float u)
        {
            GUI.color = new Color(0, 0, 0, 0.8f); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white; float w = u * 120, x = (Screen.width - w) / 2, y = u * 8;
            GUI.Label(new Rect(x, y, w, u * 5), "<b>HARDSCOPE early preview</b>    unfinished maps and stand-in bodies", _text); y += u * 7;
            Row("Map (starts a new match)", _maps, m => m.Substring(3), m => GameSession.Config.scene == m, Load);
            var guns = new List<string>(); if (WeaponCatalog.Instance) foreach (var g in WeaponCatalog.Instance.weapons) if (g && g.inMultiplayer && !g.isSecondary) guns.Add(g.id);
            Row("Main gun (on the next spawn)", guns, g => WeaponCatalog.Get(g).displayName, g => GameSession.Loadout.primary == g, g => { GameSession.Loadout.primary = g; Match.Current?.RequestSpawn(GameSession.Loadout); });
            var schemes = new List<TrackpadScheme> { TrackpadScheme.TwoFinger, TrackpadScheme.Squeeze, TrackpadScheme.Toggle, TrackpadScheme.KeyAim }; var d = GameSettings.Data;
            Row($"Trackpad aiming ({(Trackpad.Current == null ? "not found" : Trackpad.Active ? "trackpad in use" : "waiting for a finger")})", schemes, s => s switch { TrackpadScheme.TwoFinger => "Second finger aims", TrackpadScheme.Squeeze => "Press aims, deeper fires", TrackpadScheme.Toggle => "Two-finger tap toggles", _ => "Key aims" }, s => d.trackpadScheme == s, s => { d.trackpadScheme = s; GameSettings.Save(); });
            Row("Look speed", new List<float> { 0.6f, 0.8f, 1f, 1.25f, 1.6f }, s => s.ToString("0.0#"), s => Mathf.Abs(d.trackpadSpeed - s) < 0.01f, s => { d.trackpadSpeed = s; GameSettings.Save(); });
            GUI.Label(new Rect(x, y, w, u * 14), "One finger looks. Rest a second finger to aim, lift it to stop. Press to fire.\nWASD move, Space jump, Shift sprint, C crouch or slide, R reload, F use, E melee, G grenade, Q tactical, 1 and 2 swap, 3 to 6 killstreaks.", _text); y += u * 13;
            if (GUI.Button(new Rect(x, y, u * 26, u * 6), "<b>Back to the game</b>", _button)) Open(false); if (GUI.Button(new Rect(x + u * 28, y, u * 16, u * 6), "Quit", _button)) Application.Quit();

            void Row<T>(string title, List<T> items, System.Func<T, string> name, System.Func<T, bool> on, System.Action<T> pick)
            {
                GUI.Label(new Rect(x, y, w, u * 4), title, _text); y += u * 4; var c = Mathf.Min(6, Mathf.Max(1, items.Count)); var bw = (w - (c - 1) * u) / c;
                for (var i = 0; i < items.Count; i++) { var r = new Rect(x + i % c * (bw + u), y + i / c * u * 6, bw, u * 5); GUI.backgroundColor = on(items[i]) ? new Color(1f, 0.65f, 0.2f) : Color.white; if (GUI.Button(r, name(items[i]), _button)) pick(items[i]); }
                GUI.backgroundColor = Color.white; y += Mathf.CeilToInt(items.Count / (float)c) * u * 6 + u * 2;
            }
        }
    }
}
