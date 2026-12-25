using System;

namespace Hardscope
{
    /// <summary>Stands between the game and the haptics engine while the range is open, passes everything on, and lets the trigger gauge show what the pad is told to play.</summary>
    public sealed class HapticsEcho : IHaptics
    {
        readonly IHaptics _engine; public event Action<HapticKind, float> Played; public event Action<RumbleLane, float, float> Shook;
        HapticsEcho(IHaptics engine) => _engine = engine;
        /// <summary>Null when there is no engine to listen to.</summary>
        public static HapticsEcho Insert() { if (Haptics.Current == null) return null; var e = Haptics.Current as HapticsEcho ?? new HapticsEcho(Haptics.Current); Haptics.Current = e; return e; }
        public void Remove() { if (Haptics.Current == this) Haptics.Current = _engine; }

        public bool Available => _engine.Available;
        public void Play(HapticKind kind, float strength = 1f, WeaponDef gun = null) { _engine.Play(kind, strength, gun); Played?.Invoke(kind, strength); }
        public void Shake(RumbleLane lane, float strength, float seconds) { _engine.Shake(lane, strength, seconds); Shook?.Invoke(lane, strength, seconds); }
        public void Hold(RumbleLane lane, float level) => _engine.Hold(lane, level);
        public float SincePulse => _engine.SincePulse;
        public bool Shaking(double hostTime) => _engine.Shaking(hostTime);
        public void StopAll() => _engine.StopAll();
    }
}
