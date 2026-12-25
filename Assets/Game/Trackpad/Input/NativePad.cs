using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The real trackpad, through HSTrackpad.bundle (source in Tools/native/trackpad).</summary>
    public sealed unsafe class NativePad : ITouchSource
    {
        const string Lib = "HSTrackpad";
        [StructLayout(LayoutKind.Sequential)]
        public struct Info
        {
            public int FrameworkLoaded, Devices, BuiltInOpen, Running, Monitor, MouseAttached, StructVerified, Force, Opaque;
            public float Width, Height;
            public long FramesReceived, FramesRejected, FramesDropped, EventsReceived;
            public double LastFrameArrived;
            public ulong DeviceId;
        }
        [DllImport(Lib)] static extern double hs_now();
        [DllImport(Lib)] static extern int hs_start();
        [DllImport(Lib)] static extern void hs_stop();
        [DllImport(Lib)] static extern int hs_frames(int backend, TouchFrame* into, int max);
        [DllImport(Lib)] static extern int hs_events(PadEvent* into, int max);
        [DllImport(Lib)] static extern void hs_info(out Info info);
        [DllImport(Lib)] static extern void hs_pressure_mode(int deep);
        [DllImport(Lib)] static extern void hs_block_gestures(int block);
        [DllImport(Lib)] static extern int hs_active();
        [DllImport(Lib)] static extern int hs_mouse();

        int _backends; bool _stopped;
        NativePad() { }

        /// <summary>Null when this is not a Mac or the plugin is missing.</summary>
        public static NativePad Open()
        {
            if (Application.platform != RuntimePlatform.OSXPlayer && Application.platform != RuntimePlatform.OSXEditor) return null;
            try { return new NativePad { _backends = hs_start() }; }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException) { Debug.LogWarning("Trackpad plugin not loaded, using the mouse path: " + e.Message); return null; }
        }

        /// <summary>Looks again for pads that came or went (a Magic Trackpad waking up). Cheap.</summary>
        public void Rescan() { if (!_stopped) _backends = hs_start(); }
        public void Close() { if (_stopped) return; _stopped = true; hs_stop(); }

        public Info Status { get { hs_info(out var i); return i; } }
        public double Now => hs_now();
        /// <summary>The pad being touched, as MultitouchSupport names it.</summary>
        public ulong DeviceId => Status.DeviceId;
        public bool Present => Status.Devices > 0;
        public bool Force => Status.Force != 0;
        public bool Focused => hs_active() != 0;
        public bool MouseAttached => hs_mouse() > 0;
        public Vector2 SizeMm { get { var i = Status; return i.Width > 0 ? new Vector2(i.Width, i.Height) : new Vector2(156, 96); } }
        public bool Has(TouchBackend b) => (_backends & 1 << (int)b) != 0;
        public int Frames(TouchBackend b, TouchFrame[] into) { fixed (TouchFrame* p = into) return hs_frames((int)b, p, into.Length); }
        public int Events(PadEvent[] into) { fixed (PadEvent* p = into) return hs_events(p, into.Length); }
        public void SetDeepClick(bool on) => hs_pressure_mode(on ? 1 : 0);
        public void BlockGestures(bool on) => hs_block_gestures(on ? 1 : 0);
    }
}
