using System;
using System.Collections.Generic;
using System.Linq;

namespace Hardscope
{
    /// <summary>The engine on a tape, driven frame by frame, and what came out.</summary>
    public sealed class Felt : IDisposable
    {
        public readonly TapeMotor Tape = new(); public readonly HapticsEngine Engine; public readonly List<PadPulse> Pulses = new(); public readonly float Fps; readonly PadPulse[] _into = new PadPulse[64];
        public Felt(float fps = 120) { Fps = fps; Engine = new HapticsEngine(Tape); Run(0.1f); }
        public double Now => Tape.Now;
        /// <summary>each: called every frame with the seconds since this run began.</summary>
        public Felt Run(float seconds, Action<float> each = null)
        {
            var from = Tape.Now; var frames = (int)Math.Round(seconds * Fps);
            for (var i = 1; i <= frames; i++) { Tape.Advance(from + i / (double)Fps); each?.Invoke((float)(Tape.Now - from)); Engine.Tick(true); Read(); }
            return this;
        }
        /// <summary>Shots at the gun's own rate, each in the frame it falls due, as the game fires them. The hair of slack is for rates that fall exactly on a frame.</summary>
        public Felt Fire(WeaponDef gun, int rounds, float after = 0.6f, Action<float> each = null, float every = 0f)
        {
            var gap = every > 0f ? every : gun.ShotInterval; var fired = 0; Run(gap * rounds + after, t => { if (fired < rounds && t >= fired * gap - 1e-4f) { fired++; Engine.Play(gun.weaponClass is WeaponClass.Sniper or WeaponClass.Shotgun or WeaponClass.Launcher ? HapticKind.ShotHeavy : HapticKind.Shot, 0.8f, gun); } each?.Invoke(t); }); return this;
        }
        void Read() { int n; while ((n = Tape.History(_into)) > 0) Pulses.AddRange(_into.Take(n)); }
        /// <summary>How hard a pulse hits: its push, or its strongest tone where there is none, times its strength.</summary>
        public static float Weight(in PadPulse p) { var w = PadWave.All[(int)p.Shape]; return p.Strength * (w.Base > 0 ? w.Base : 0.3f * w.A.Amplitude); }
        /// <summary>Everything felt, as strength times time.</summary>
        public float Energy => Pulses.Sum(p => p.Strength * PadWave.All[(int)p.Shape].Length);
        public IEnumerable<PadPulse> Blows => Pulses.Where(p => p.Rank == 5);
        public static double End(in PadPulse p) => p.At + PadWave.All[(int)p.Shape].Length;
        public void Dispose() => Tape.Close();
    }
}
