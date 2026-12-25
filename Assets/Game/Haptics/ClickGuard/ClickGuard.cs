using System;
using System.Runtime.InteropServices;
using UnityEngine;
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Hardscope.ClickGuard.Tests")]

namespace Hardscope
{
    /// <summary>
    /// Silences the Mac's own click through HSClickGuard.bundle (source and tests in Tools/native/clickguard, explained in docs/CLICKGUARD.md).
    /// The switch is system-wide, so a small helper process owns it and gives the click back however this game ends. Only in the built game, never in the editor or a scripted run.
    /// </summary>
    public sealed class ClickGuard : ISystemClick
    {
        const string Lib = "HSClickGuard";
        [DllImport(Lib)] internal static extern int cg_start(string folder);
        [DllImport(Lib)] internal static extern int cg_want(int silent);
        [DllImport(Lib)] internal static extern void cg_give_back();
        [DllImport(Lib)] internal static extern void cg_stop();
        internal const int Silent = 1, Normal = 0, NotNow = -1, Never = -2, Starting = -3; // click_guard.h
        const double WantLasts = 0.25;
        bool _running, _want; double _wantedAt; int _state = Starting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            // -batchmode -nographics -clickguardCheck: a built app without a window says whether the helper inside it runs, and quits.
            var check = Array.IndexOf(Environment.GetCommandLineArgs(), "-clickguardCheck") >= 0;
            if (Application.platform != RuntimePlatform.OSXPlayer || (!check && (Application.isBatchMode || !GameSettings.Persist))) return;
            var guard = new ClickGuard(); Haptics.SystemClick = guard;
            // Started whatever the settings say: it also repairs what a crash may have left.
            try { System.IO.Directory.CreateDirectory(Application.persistentDataPath); guard._running = cg_start(Application.persistentDataPath) == 1; }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or System.IO.IOException or UnauthorizedAccessException) { Debug.LogWarning("Click guard not loaded, the Mac's own click stays: " + e.Message); return; }
            var go = new GameObject("Click guard"); UnityEngine.Object.DontDestroyOnLoad(go); var driver = go.AddComponent<ClickGuardDriver>(); driver.Guard = guard; driver.Check = check;
        }

        /// <summary>True once the helper runs and the pad has the switch. If macOS does not let the helper run it stays false for this session, and nothing is silenced.</summary>
        public bool Supported => _running && _state >= NotNow;
        public bool Silenced => _running && _state == Silent;
        internal int State => _state;
        public void Want(bool silent) { _want = silent; _wantedAt = Time.realtimeSinceStartupAsDouble; }
        public void GiveBack() { _want = false; if (_running) cg_give_back(); }

        /// <summary>Once a frame. Nobody asking any more counts as "give it back"; so does having no vibration of our own to put in its place.</summary>
        internal void Tick()
        {
            if (!_running) return;
            var silent = _want && Time.realtimeSinceStartupAsDouble - _wantedAt < WantLasts && Application.isFocused && Haptics.Current is { Available: true };
            var state = cg_want(silent ? 1 : 0); if (state == _state) return; _state = state;
            Debug.Log(state switch { Silent => "Click guard: the Mac's own click is silent", Normal => "Click guard: the Mac's own click is normal", NotNow => "Click guard: not now", Never => "Click guard: not possible here, the Mac's own click stays", _ => "Click guard: starting" });
        }
        internal void Stop() { if (!_running) return; _running = false; cg_stop(); }
    }
}
