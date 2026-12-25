using UnityEngine;

namespace Hardscope
{
    /// <summary>Installs the engine before the first scene and keeps it breathing. Runs late, so that a shot is woven into the texture of its own frame.</summary>
    [DefaultExecutionOrder(20000)]
    public class HapticsDriver : MonoBehaviour
    {
        static HapticsDriver _one; HapticsEngine _engine; NativeMotor _pad; TapeMotor _tape; bool _menu, _wanted;
        /// <summary>What an unattended run would have felt; null when the real pad is driven.</summary>
        public static TapeMotor Tape => _one ? _one._tape : null;
        public static NativeMotor Pad => _one ? _one._pad : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            // A run without a person never moves the pad: it writes a tape instead.
            var pad = Application.isBatchMode || !GameSettings.Persist ? null : NativeMotor.Open(); TapeMotor tape = null;
            if (pad == null && (Application.isBatchMode || !GameSettings.Persist)) try { tape = new TapeMotor { Host = () => Time.realtimeSinceStartupAsDouble }; } catch (System.Exception e) when (e is System.DllNotFoundException or System.EntryPointNotFoundException or System.BadImageFormatException) { Debug.LogWarning("Haptics plugin not loaded: " + e.Message); }
            if (pad == null && tape == null) return;
            var go = new GameObject("Haptics"); DontDestroyOnLoad(go); _one = go.AddComponent<HapticsDriver>(); _one._pad = pad; _one._tape = tape; _one._engine = new HapticsEngine((IPadMotor)pad ?? tape); Haptics.Current = _one._engine;
        }

        void LateUpdate()
        {
            if (_menu != UiState.MenuOpen) { _menu = UiState.MenuOpen; _engine.Quiet(); }
            if (_tape != null) { _tape.Step = Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime; _tape.Advance(_tape.Now + _tape.Step); } if (_pad != null && Trackpad.Current != null) _pad.Target(Trackpad.Current.DeviceId);
            var wanted = Trackpad.Active && Application.isFocused && GameSettings.Data.trackpadHaptics > 0.01f; if (_tape != null) wanted = Trackpad.Active;
            if (wanted && !_engine.Available && Haptics.SystemClick is { Silenced: true }) wanted = false; // the system's own feedback is all that is left, and it is switched off
            if (_wanted && !wanted) _engine.StopAll(); _wanted = wanted; _engine.Tick(wanted);
        }
        void OnApplicationFocus(bool focused) { if (!focused) _engine?.StopAll(); }
        void OnApplicationPause(bool paused) { if (paused) _engine?.StopAll(); }
        void OnDestroy()
        {
            if (Haptics.Current == _engine) Haptics.Current = null; _engine?.StopAll();
            if (_pad != null) { var i = _pad.Status; if (i.Played > 0 || i.Failed > 0) Debug.Log($"Haptics: mode {i.Mode}, played {i.Played}, dropped {i.Dropped}, failed {i.Failed}, reopened {i.Reopened}, call {i.MeanCall * 1000:0.00} ms (worst {i.WorstCall * 1000:0.0}), latest {i.WorstLate * 1000:0.0} ms, motor {i.Revision}"); }
            // A scripted run leaves what the hand would have felt next to its pictures.
            var args = System.Environment.GetCommandLineArgs(); var o = System.Array.IndexOf(args, "-hsOut"); if (_tape != null && o >= 0 && o + 1 < args.Length && System.IO.Directory.Exists(args[o + 1])) try { _tape.Save(System.IO.Path.Combine(args[o + 1], "haptics.csv")); } catch (System.IO.IOException) { }
            _pad?.Close(); _tape?.Close(); if (_one == this) _one = null;
        }
    }
}
