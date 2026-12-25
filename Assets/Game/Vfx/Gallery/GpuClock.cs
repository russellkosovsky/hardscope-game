using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// GPU and render thread time of each picture, from Metal's own clock (Tools/native/gputime). For measuring runs, which name the library with -hsGpuClock path; the game does not contain it.
    /// Back-to-back renders against the wall clock are not enough: they show the slower of processor and GPU, so anything switched off seems free once the processor is the limit.
    /// </summary>
    public static class GpuClock
    {
        [DllImport("libSystem.dylib")] static extern IntPtr dlopen(string path, int mode);
        [DllImport("libSystem.dylib")] static extern IntPtr dlsym(IntPtr lib, string name);
        delegate IntPtr Start(); delegate int WaitFor(int id, int ms); delegate void ReadOut(int id, float[] v); delegate int Heat();
        static IntPtr _begin; static WaitFor _wait; static ReadOut _read; static Heat _heat; static int _id; static readonly float[] V = new float[3];

        public static bool Load()
        {
            if (_begin != IntPtr.Zero) return true; var path = ScenarioRunner.Arg("-hsGpuClock"); var lib = path == null ? IntPtr.Zero : dlopen(path, 2); if (lib == IntPtr.Zero) return false;
            T Get<T>(string n) => Marshal.GetDelegateForFunctionPointer<T>(dlsym(lib, n));
            _wait = Get<WaitFor>("hs_gpu_wait"); _read = Get<ReadOut>("hs_gpu_read"); _heat = Get<Heat>("hs_thermal"); _begin = Get<Start>("hs_gpu_start")(); return _begin != IntPtr.Zero;
        }
        /// <summary>From here on everything belongs to a new picture. Returns its number.</summary>
        public static int Begin() { GL.IssuePluginEvent(_begin, ++_id); return _id; }
        /// <summary>Blocks until the picture is finished, without using processor time.</summary>
        public static bool Wait(int id) { if (id < 1) return true; var t = UnityEngine.Time.realtimeSinceStartupAsDouble; var ok = _wait(id, 3000) == 1; Waited += UnityEngine.Time.realtimeSinceStartupAsDouble - t; return ok; }
        /// <summary>Seconds spent in Wait so far.</summary>
        public static double Waited { get; private set; }
        public static (float gpu, float render, int buffers) Read(int id) { _read(id, V); return (V[0], V[1], (int)V[2]); }
        /// <summary>0 cool, 1 fair, 2 serious, 3 critical: from 2 on the Mac slows itself down.</summary>
        public static int Thermal => _heat();
    }
}
