using System.Runtime.InteropServices;

namespace Hardscope
{
    /// <summary>The pieces every feeling is built from. Each is one waveform of the pad's motor, 5 to 20 ms long.</summary>
    public enum PadShape : short { Tick, Click, Latch, Snap, Crack, Punch, Thump, Ring, Low, Rough, Buzz, Soft }

    public enum ToneWave { Sine = 1, Square = 2, Sawtooth = 3 }

    /// <summary>A tone on top of the push: amplitude as a share of the strongest one Apple plays on this pad.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct PadTone { public float Amplitude, DelayMs, DurationMs, KHz; public ToneWave Wave; public PadTone(float a, float delay, float ms, float khz, ToneWave w = ToneWave.Sine) { Amplitude = a; DelayMs = delay; DurationMs = ms; KHz = khz; Wave = w; } }

    /// <summary>
    /// One waveform: a push (Base, a share of this pad's own full click, 4 to 8 ms long) and up to five tones. The motor cannot hum below 94 Hz, a tone lasts 10.6 ms at most,
    /// and a push below about a quarter of a click is always played at that quarter; anything fainter is tones alone. See docs/HAPTICS.md.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct PadWave
    {
        public float Base, BaseMs; public int Tones, Preset; public PadTone A, B, C, D, E;
        public PadWave(float strength, float ms, int preset, params PadTone[] t) { Base = strength; BaseMs = ms; Preset = preset; Tones = t.Length; A = t.Length > 0 ? t[0] : default; B = t.Length > 1 ? t[1] : default; C = t.Length > 2 ? t[2] : default; D = t.Length > 3 ? t[3] : default; E = t.Length > 4 ? t[4] : default; }
        /// <summary>Seconds from start to rest.</summary>
        public float Length { get { var ms = Base > 0 ? BaseMs : 0f; for (var i = 0; i < Tones; i++) { var t = this[i]; ms = UnityEngine.Mathf.Max(ms, t.DelayMs + t.DurationMs); } return ms / 1000f; } }
        public PadTone this[int i] => i switch { 0 => A, 1 => B, 2 => C, 3 => D, _ => E };

        public static readonly PadWave[] All =
        {
            /* Tick  */ new(0.42f, 5, 1),
            /* Click */ new(0.66f, 6, 2, new PadTone(0.12f, 1.5f, 2, 0.7f, ToneWave.Sawtooth)),
            /* Latch */ new(0.56f, 4, 2, new PadTone(0.16f, 1.5f, 3, 0.95f, ToneWave.Square), new PadTone(0.10f, 5, 2, 1.6f)),                    // metal on metal
            /* Snap  */ new(0.84f, 5, 4, new PadTone(0.35f, 2, 5, 0.30f)),                                                                       // pistol, SMG: short and dry
            /* Crack */ new(1.02f, 6, 6, new PadTone(0.55f, 1.5f, 8, 0.19f), new PadTone(0.12f, 1, 2, 0.85f, ToneWave.Square)),                  // rifle
            /* Punch */ new(1.22f, 8, 6, new PadTone(0.95f, 2, 10, 0.125f)),                                                                     // LMG, sniper: pushes, then rolls
            /* Thump */ new(1.30f, 8, 6, new PadTone(0.80f, 0, 10.6f, 0.095f), new PadTone(0.60f, 9.5f, 9, 0.11f)),                              // shotgun, blast: the longest, lowest one
            /* Ring  */ new(0f, 6, 3, new PadTone(0.62f, 0, 9, 0.17f)),
            /* Low   */ new(0f, 6, 3, new PadTone(0.95f, 0, 10.4f, 0.096f)),
            /* Rough */ new(0f, 6, 1, new PadTone(0.45f, 0, 6, 0.24f, ToneWave.Sawtooth), new PadTone(0.12f, 1, 4, 0.9f, ToneWave.Square)),      // gravel, flame
            /* Buzz  */ new(0f, 6, 1, new PadTone(0.34f, 0, 10, 0.36f, ToneWave.Square)),                                                        // electricity
            /* Soft  */ new(0.40f, 8, 3, new PadTone(0.45f, 0, 10, 0.10f)),                                                                      // heartbeat, cloth, a foot
        };
    }

    /// <summary>One pulse on its way to the motor. At: seconds from now.</summary>
    [StructLayout(LayoutKind.Sequential, Size = 24)]
    public struct PadPulse
    {
        public double At; public float Strength; public PadShape Shape; public byte Lane, Rank, Flags;
        /// <summary>Comes a little later instead of being lost when something stronger is in the way.</summary>
        public const byte Waits = 1;
    }
}
