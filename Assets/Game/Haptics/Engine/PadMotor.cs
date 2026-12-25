using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Hardscope
{
    /// <summary>Whatever takes the pulses: the pad, or a stand-in that writes them down.</summary>
    public interface IPadMotor
    {
        bool Ready { get; }
        double Now { get; }
        /// <summary>replace: a bit per lane whose waiting pulses of the same or a lower rank make room.</summary>
        void Submit(PadPulse[] pulses, int count, uint replace);
        void Clear(uint lanes);
        /// <summary>Every frame. The motor falls silent by itself 0.15 s after the last one.</summary>
        void Beat(bool wanted);
        double Since { get; }
        bool Moving(double time, double settle);
        /// <summary>What was really played since the last call; At is then motor time.</summary>
        int History(PadPulse[] into);
        void Close();
    }

    /// <summary>The motor in the pad, through HSHaptics.bundle (source in Tools/native/haptics), which plays on its own thread.</summary>
    public sealed unsafe class NativeMotor : IPadMotor
    {
        const string Lib = "HSHaptics";
        [StructLayout(LayoutKind.Sequential)]
        public struct Info { public int Mode, Motors, Open, LastResult; public long Submitted, Played, Dropped, Failed, Reopened; public float RefBase, RefTone, Load; public int Revision; public double MeanCall, WorstCall, WorstLate, LastCall; }
        [DllImport(Lib)] static extern int hh_start();
        [DllImport(Lib)] static extern void hh_stop();
        [DllImport(Lib)] static extern double hh_now();
        [DllImport(Lib)] static extern void hh_define(int index, in PadWave wave);
        [DllImport(Lib)] static extern void hh_beat(int wanted);
        [DllImport(Lib)] static extern int hh_submit(PadPulse* p, int n, uint replace);
        [DllImport(Lib)] static extern void hh_clear(uint lanes);
        [DllImport(Lib)] static extern void hh_target(ulong id);
        [DllImport(Lib)] static extern double hh_since();
        [DllImport(Lib)] static extern int hh_moving(double time, double settle);
        [DllImport(Lib)] static extern int hh_history(PadPulse* into, int max);
        [DllImport(Lib)] static extern void hh_info(out Info info);

        bool _closed; ulong _pad;
        NativeMotor() { }

        /// <summary>Null when this is not a Mac or the plugin is missing.</summary>
        public static NativeMotor Open()
        {
            if (UnityEngine.Application.platform is not (UnityEngine.RuntimePlatform.OSXPlayer or UnityEngine.RuntimePlatform.OSXEditor)) return null;
            try { for (var i = 0; i < PadWave.All.Length; i++) hh_define(i, PadWave.All[i]); hh_start(); return new NativeMotor(); }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException) { UnityEngine.Debug.LogWarning("Haptics plugin not loaded: " + e.Message); return null; }
        }

        public Info Status { get { hh_info(out var i); return i; } }
        /// <summary>Own waveforms (3) or at least the built-in clicks (2). Below that only the system's feedback is left, which the click guard also silences.</summary>
        public bool Ready { get { if (_closed) return false; var i = Status; return i.Mode >= 2 && i.Motors > 0; } }
        public double Now => hh_now();
        public void Submit(PadPulse[] p, int n, uint replace) { if (!_closed) fixed (PadPulse* q = p) hh_submit(q, n, replace); }
        public void Clear(uint lanes) { if (!_closed) hh_clear(lanes); }
        public void Beat(bool wanted) { if (!_closed) hh_beat(wanted ? 1 : 0); }
        /// <summary>The pad under the hand; 0 = the built-in one.</summary>
        public void Target(ulong pad) { if (pad == _pad || _closed) return; _pad = pad; hh_target(pad); }
        public double Since => hh_since();
        public bool Moving(double time, double settle) => hh_moving(time, settle) != 0;
        public int History(PadPulse[] into) { fixed (PadPulse* p = into) return hh_history(p, into.Length); }
        public void Close() { if (_closed) return; _closed = true; hh_stop(); }
    }

    /// <summary>The same scheduler as the real motor, but with a clock that is moved by hand and a tape instead of a pad. For tests, pictures and unattended runs.</summary>
    public sealed unsafe class TapeMotor : IPadMotor
    {
        const string Lib = "HSHaptics";
        [DllImport(Lib)] static extern IntPtr hh_core_new();
        [DllImport(Lib)] static extern void hh_core_free(IntPtr c);
        [DllImport(Lib)] static extern void hh_core_length(IntPtr c, int shape, float seconds);
        [DllImport(Lib)] static extern int hh_core_submit(IntPtr c, PadPulse* p, int n, double now, uint replace);
        [DllImport(Lib)] static extern void hh_core_clear(IntPtr c, uint lanes);
        [DllImport(Lib)] static extern int hh_core_next(IntPtr c, double now, out PadPulse p);
        [DllImport(Lib)] static extern double hh_core_when(IntPtr c);
        [DllImport(Lib)] static extern double hh_core_end(IntPtr c);
        [DllImport(Lib)] static extern float hh_core_load(IntPtr c, double now);
        [DllImport(Lib)] static extern long hh_core_dropped(IntPtr c);

        IntPtr _core; readonly PadPulse[] _tape = new PadPulse[16384]; int _head, _tail; double _beat = -9;
        public TapeMotor() { _core = hh_core_new(); for (var i = 0; i < PadWave.All.Length; i++) hh_core_length(_core, i, PadWave.All[i].Length); }
        public bool Ready => true;
        public double Now { get; private set; }
        public float Load => hh_core_load(_core, Now);
        /// <summary>Pulses that had to give way.</summary>
        public long Dropped => hh_core_dropped(_core);
        public void Submit(PadPulse[] p, int n, uint replace) { if (Now - _beat > 0.15) return; fixed (PadPulse* q = p) hh_core_submit(_core, q, n, Now, replace); }
        public void Clear(uint lanes) => hh_core_clear(_core, lanes);
        public void Beat(bool wanted) => _beat = wanted ? Now : -9;
        public double Since => Math.Max(0, Now - hh_core_end(_core));
        /// <summary>In a running game: how far the clock moves with the next frame, and the clock of the touch frames. Scripted runs step through game time slower or faster than the wall clock.</summary>
        public double Step; public Func<double> Host;
        public bool Moving(double time, double settle) { if (Host != null) time = Now + Step - (Host() - time); for (var i = _head - 1; i >= 0 && i > _head - 64; i--) { ref var p = ref _tape[i % _tape.Length]; if (time >= p.At && time <= p.At + PadWave.All[(int)p.Shape].Length + settle) return true; } return false; }
        /// <summary>Moves the clock and plays what falls due on the way.</summary>
        public void Advance(double to)
        {
            for (;;)
            {
                var due = Math.Max(hh_core_when(_core), Now); if (due > to) break;
                if (due - _beat > 0.15) { Clear(~0u); break; }
                if (hh_core_next(_core, due, out var p) != 0) { p.At = due; _tape[_head++ % _tape.Length] = p; }
            }
            Now = to;
        }
        public int History(PadPulse[] into) { _tail = Math.Max(_tail, _head - _tape.Length); var n = 0; while (_tail < _head && n < into.Length) into[n++] = _tape[_tail++ % _tape.Length]; return n; }
        public const string Header = "group,name,title,at,shape,strength,lane,rank,base,length";
        public static string Row(string group, string name, string title, in PadPulse p, double from) => FormattableString.Invariant($"{group},{name},{title},{p.At - from:0.0000},{p.Shape},{p.Strength:0.000},{p.Lane},{p.Rank},{PadWave.All[(int)p.Shape].Base:0.00},{PadWave.All[(int)p.Shape].Length:0.0000}");
        /// <summary>Everything still on the tape, read or not. Tools/native/haptics/draw.py makes a picture of it.</summary>
        public void Save(string path) { using var o = new StreamWriter(path); o.WriteLine(Header); for (var i = Math.Max(0, _head - _tape.Length); i < _head; i++) o.WriteLine(Row("run", "run", "run", _tape[i % _tape.Length], 0)); }
        public void Close() { if (_core != IntPtr.Zero) hh_core_free(_core); _core = IntPtr.Zero; }
    }
}
