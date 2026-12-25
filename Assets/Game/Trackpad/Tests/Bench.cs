using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A hand, an engine and a camera without a game: steps at a frame rate and adds up where the view went.</summary>
    public sealed class Bench
    {
        public readonly SyntheticHand Hand; public readonly AimEngine Aim = new(); public readonly PadReader Reader; public Vector2 View; public float Zoom = 1f, Fps = 120f; public int Pointer;
        public int Shots, Zooms, AimStarts; public Vector2 ViewAtShot, LastStep; public float MaxStep; public readonly List<string> Log = new(); bool _aimed;
        public Bench(int seed = 1, Action<SyntheticHand> setup = null) { Hand = new SyntheticHand(seed); setup?.Invoke(Hand); Reader = new PadReader(Hand, Aim) { Log = s => Log.Add(s) }; }
        public double Now => Hand.Now;
        public void Frame()
        {
            var dt = 1f / Fps; Hand.Advance(dt); Aim.Begin(Hand.Now); Reader.Read(Hand.Now, Pointer); LastStep = Aim.End(dt) / Zoom; View += LastStep; MaxStep = Mathf.Max(MaxStep, LastStep.magnitude);
            if (Aim.FirePressed) { Shots++; ViewAtShot = View; } if (Aim.ZoomToggled) Zooms++; if (Aim.AimHeld && !_aimed) AimStarts++; _aimed = Aim.AimHeld;
        }
        public void Run(double seconds, Action each = null) { var end = Hand.Now + seconds; while (Hand.Now < end - 1e-6) { Frame(); each?.Invoke(); } }
        /// <summary>Moves a finger along a natural bell-shaped speed curve; with part below 1 it stops there, still at speed.</summary>
        public void Swipe(int id, Vector2 by, double seconds, bool lift = false, float part = 1f)
        {
            var from = Hand.At(id); var start = Hand.Now; Hand.Script = t => { var u = Mathf.Clamp01((float)((t - start) / seconds)); Hand.Place(id, from + by * (u * u * u * (10 - 15 * u + 6 * u * u))); };
            Run(seconds * part); Hand.Script = null; if (lift) Hand.Lift(id);
        }
        /// <summary>Moves fingers at a constant speed (mm/s) until Script is replaced.</summary>
        public void Drift(Vector2 speed, params int[] ids) => Hand.Script = _ => { foreach (var i in ids) Hand.Move(i, speed * (float)SyntheticHand.Interval); };
    }
}
