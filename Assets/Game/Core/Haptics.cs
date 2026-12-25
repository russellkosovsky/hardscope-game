using UnityEngine;

namespace Hardscope
{
    /// <summary>What a running vibration belongs to. One level per lane; the engine mixes them into one felt signal.</summary>
    public enum RumbleLane { Weapon, Damage, Blast, World, Body, Interface }

    /// <summary>
    /// The pad's own motor, driven by us (Assets/Game/Haptics). Everything here is cheap, callable every frame from the main thread, and silent when the pad cannot vibrate,
    /// the player turned it off, or the game is not in front.
    /// </summary>
    public interface IHaptics
    {
        /// <summary>The pad has a motor and we can reach it.</summary>
        bool Available { get; }
        /// <summary>One felt moment. strength 0-1 scales it within its kind. gun shapes Shot, ShotHeavy, DryFire, Rechamber and Reload.</summary>
        void Play(HapticKind kind, float strength = 1f, WeaponDef gun = null);
        /// <summary>A shake that starts at strength (0-1) and dies away over seconds. A stronger one on the same lane replaces a weaker one.</summary>
        void Shake(RumbleLane lane, float strength, float seconds);
        /// <summary>A steady rumble, 0-1. Repeat it every frame while it lasts: it stops by itself about 0.15 s after the last call.</summary>
        void Hold(RumbleLane lane, float level);
        /// <summary>Seconds since the motor came to rest, 0 while it moves. The trigger ignores force jitter that our own vibration causes.</summary>
        float SincePulse { get; }
        /// <summary>Was the motor moving, or still settling, at this moment? Host time in seconds, the clock of the touch frames.</summary>
        bool Shaking(double hostTime) => false;
        void StopAll();
    }

    /// <summary>Turns the Mac's own click (its feel at the click point) off while the game drives the pad, and guarantees that it comes back.</summary>
    public interface ISystemClick
    {
        bool Supported { get; }
        bool Silenced { get; }
        /// <summary>State what you want every frame; only changes reach the system. The guard gives the click back by itself on focus loss, sleep, quit, crash and force quit.</summary>
        void Want(bool silent);
        /// <summary>For the settings screen: turns the normal click on now, whatever the guard believes. Switch trackpadSilenceClick off as well, or the next match silences it again.</summary>
        void GiveBack() { }
    }

    public static class Haptics
    {
        /// <summary>Null until the module starts.</summary>
        public static IHaptics Current;
        public static ISystemClick SystemClick;
        static bool Ready => Current != null && Trackpad.Active;
        public static void Play(HapticKind kind, float strength = 1f, WeaponDef gun = null) { if (Ready) Current.Play(kind, strength, gun); }
        public static void Shake(RumbleLane lane, float strength, float seconds) { if (Ready) Current.Shake(lane, strength, seconds); }
        public static void Hold(RumbleLane lane, float level) { if (Ready) Current.Hold(lane, level); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Current = null; SystemClick = null; }
    }
}
