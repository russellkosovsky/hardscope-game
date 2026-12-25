using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A test game that crashes puts no crash window on the screen of whoever works at this Mac: in batch mode macOS is not told (on 23 December a tool of ours did, while the owner was working). The stack still stands in the player's log.</summary>
    static class QuietCrash
    {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        [DllImport("/usr/lib/libSystem.B.dylib")] static extern uint mach_task_self();
        [DllImport("/usr/lib/libSystem.B.dylib")] static extern int task_set_exception_ports(uint task, uint kinds, uint port, int behaviour, int flavour);
        const uint Crash = 1 << 10, Corpse = 1 << 13;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Close()
        {
            if (!Application.isBatchMode) return;
            try { var r = task_set_exception_ports(mach_task_self(), Crash | Corpse, 0, 1, 0); if (r != 0) Debug.LogWarning($"crash windows stay on, error {r}"); else Debug.Log("a crash of this test game stays off the screen"); }
            catch (Exception e) { Debug.LogWarning($"crash windows stay on: {e.Message}"); }
        }
#endif
    }
}
