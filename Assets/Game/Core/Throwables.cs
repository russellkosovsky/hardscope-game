using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Grenades for the player and bots alike: same arc, same bounce, same blast. The player module installs it before the first scene loads.</summary>
    public interface IThrowables
    {
        /// <summary>from = where it leaves the hand. The way there from the thrower's eye is as solid as the flight, so nobody has to look for walls first. fuse below 0 = the full fuse. A cooked frag passes what is left.</summary>
        void Throw(Actor by, LethalType type, Vector3 from, Vector3 velocity, float fuse = -1f);
        void Throw(Actor by, TacticalType type, Vector3 from, Vector3 velocity, float fuse = -1f);
        /// <summary>Velocity that lands a throw on the target; high = lob it over cover. False when it is out of reach.</summary>
        bool Solve(Vector3 from, Vector3 target, bool high, out Vector3 velocity);

        // ---- with other people playing
        /// <summary>Somebody else's throw, already that many seconds under way. It flies like any other, but waits for GoOff at the end of its fuse, half a second at most.</summary>
        void Show(in ThrowEvent t, float age);
        /// <summary>That throw goes off here and now. False when nothing with this number is in flight.</summary>
        bool GoOff(int number, Vector3 at);
        /// <summary>That throw sticks to this (null: it lies still) at this place.</summary>
        void Stick(int number, Transform to, Vector3 at);
    }

    public enum ThrowKind : byte { Frag, Sticky, Flash, Smoke, Round }
    /// <summary>One grenade or launcher round as it leaves: everything another Mac needs to fly the same way.</summary>
    public struct ThrowEvent { public int Number; public Actor By; public ThrowKind Kind; public WeaponDef Weapon; public Vector3 From, Velocity; public float Fuse, DamageMul; public ShotFlags Flags; }
    /// <summary>Told about everything thrown on this Mac. The network part of a match listens.</summary>
    public interface IThrowLink
    {
        /// <summary>It has left the hand. Returns the number it gets, the same on every Mac.</summary>
        int Left(in ThrowEvent t);
        /// <summary>It sticks to this collider.</summary>
        void Stuck(int number, Collider to, Vector3 at);
        /// <summary>It is about to go off here, before anybody is hurt.</summary>
        void WentOff(int number, Vector3 at);
    }

    public static class Throwables
    {
        public static IThrowables Current;
        /// <summary>Null when nobody else is playing.</summary>
        public static IThrowLink Link;
        /// <summary>Lethal grenades in flight or on the ground with a fuse running. Whoever makes them adds and removes them; bots run from them.</summary>
        public static readonly System.Collections.Generic.List<Transform> Live = new();
        /// <summary>A flashbang went off: position, radius, thrower. Bots blind themselves; the player module blinds the player.</summary>
        public static event Action<Vector3, float, Actor> Flashed;
        public static void RaiseFlashed(Vector3 position, float radius, Actor by) => Flashed?.Invoke(position, radius, by);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Current = null; Link = null; Flashed = null; Live.Clear(); }
    }

    /// <summary>What IVfxService.Shake calls. The player's camera listens. Strength 1 is a grenade at your feet; it fades to nothing at the radius.</summary>
    public static class CameraShake
    {
        public static event Action<Vector3, float, float> Requested;
        public static void Raise(Vector3 source, float strength, float radius = 25f) => Requested?.Invoke(source, strength, radius);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Requested = null;
    }
}
