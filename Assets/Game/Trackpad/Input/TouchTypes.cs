using System.Runtime.InteropServices;
using UnityEngine;

namespace Hardscope
{
    public enum TouchBackend { None, Multitouch, NsTouch, Pointer }

    /// <summary>One finger, thumb or palm on the pad. Mirrors HSTouch in Tools/native/trackpad/hs_trackpad.h.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Contact
    {
        public const int Landing = 3, Touching = 4, Lifting = 5;
        public int Id, State;
        /// <summary>Millimetres from the lower-left corner; mm/s.</summary>
        public Vector2 Pos, Vel;
        /// <summary>0 when the backend cannot tell. Major and Minor are the contact ellipse in mm: a fingertip is about 8 x 7, a palm 17 and up.</summary>
        public float Size, Major, Minor, Angle, Pressure, Density;
    }

    /// <summary>Everything on the pad at one moment. Mirrors HSFrame.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct TouchFrame
    {
        public const int Max = 10;
        /// <summary>Time is the sensor's clock, Arrived the host's.</summary>
        public double Time, Arrived;
        public int Count, Backend;
        Contact _0, _1, _2, _3, _4, _5, _6, _7, _8, _9;
        public Contact this[int i]
        {
            readonly get { fixed (Contact* p = &_0) return p[i]; }
            set { fixed (Contact* p = &_0) p[i] = value; }
        }
        public void Add(in Contact c) { if (Count < Max) this[Count++] = c; }
    }

    public enum PadEventType { None, Pointer, Scroll, Pressure, Down, Up, Magnify }

    /// <summary>What the window server made of the fingers. Mirrors HSEvent.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct PadEvent
    {
        public const int TouchDevice = 1, Precise = 2, Inverted = 4, HasRaw = 8;                            // Flags
        public const int Began = 1, Stationary = 2, Changed = 4, Ended = 8, Cancelled = 16, MayBegin = 32;  // Phase
        public double Time;
        public PadEventType Type; public int Button, Stage, Phase, Momentum, Flags;
        /// <summary>Pointer: points and unaccelerated counts, y up. Scroll: the system's signs.</summary>
        public Vector2 Delta, Raw;
        public float Pressure, Magnification;
        public readonly bool Is(int flag) => (Flags & flag) != 0;
    }

    /// <summary>Where touches come from: the real pad (NativePad) or a scripted hand (SyntheticHand).</summary>
    public interface ITouchSource
    {
        /// <summary>Seconds on the clock that Arrived and event times use.</summary>
        double Now { get; }
        /// <summary>There is a trackpad.</summary>
        bool Present { get; }
        /// <summary>It measures force and says when it is really pressed. Pads with a hinge (before 2015) do not.</summary>
        bool Force { get; }
        /// <summary>False while another app is in front: its touches are not ours.</summary>
        bool Focused { get; }
        bool MouseAttached { get; }
        Vector2 SizeMm { get; }
        bool Has(TouchBackend backend);
        int Frames(TouchBackend backend, TouchFrame[] into);
        int Events(PadEvent[] into);
        void SetDeepClick(bool on);
        void BlockGestures(bool on);
    }
}
