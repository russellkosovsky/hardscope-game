using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A game that is closed must be gone. The engine's own shutdown has hung now and then on an overloaded Mac (its job threads wait for each other), and nothing in the game runs any more by then to end it.
    /// So when quitting begins the system gets an order: end this process in five seconds, unless it has ended by itself. Settings are saved before that, and the click guard's helper gives the Mac's click back when the game is gone.
    /// What it takes when all is well: a tenth of a second for what is ours, then twice one second in which the engine waits for a sound thread of its own that has already ended; 2.3 s, also with the Mac at a load of 35.
    /// Not a crash for macOS: no window, no report. Tried with the scenario QuitHang.
    /// </summary>
    static class QuitInTime
    {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        const uint Seconds = 5; const int Alarm = 14;
        [DllImport("/usr/lib/libSystem.B.dylib")] static extern uint alarm(uint seconds);
        [DllImport("/usr/lib/libSystem.B.dylib")] static extern IntPtr signal(int number, IntPtr handler);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Arm() { Application.quitting -= Order; Application.quitting += Order; }
        static void Order() { try { signal(Alarm, IntPtr.Zero); alarm(Seconds); } catch (Exception e) { Debug.LogWarning($"no end by the clock: {e.Message}"); } }
#endif
    }
}
