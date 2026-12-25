using UnityEngine;

namespace Hardscope
{
    /// <summary>How the right hand aims and fires. The Mac trackpad is the game's primary device; a mouse and gamepad still work.</summary>
    public enum TrackpadScheme
    {
        /// <summary>One finger looks. Rest a second finger to aim, lift it to stop. Press to fire. (default)</summary>
        TwoFinger,
        /// <summary>One finger looks. Press to aim, press deeper to fire: a two-stage trigger. One squeeze is a quickscope.</summary>
        Squeeze,
        /// <summary>One finger looks. Two-finger tap or click toggles aim. Press to fire.</summary>
        Toggle,
        /// <summary>One finger looks. A left-hand key aims. Press to fire.</summary>
        KeyAim
    }

    public enum HapticKind { Tick, Shot, ShotHeavy, Hit, HitHead, Kill, DryFire, ScopeIn, Reload, Hurt, Heartbeat, UiHover, UiClick,
        Rechamber, Swap, Melee, MeleeHit, Land, Slide, Mantle, Throw, PinPull, HurtHeavy, Death, Explosion, Shield, Pickup, Medal, RoundStart, TriggerBreak, TriggerReset }

    /// <summary>What the trackpad needs to know to scale look and help the aim. Filled by the player each frame.</summary>
    public struct LookContext
    {
        public Actor Shooter;
        public Vector3 Eye;
        public Quaternion View;
        /// <summary>1 = hip field of view; 4 = a 4x scope. Look slows by this, times the player's own ADS/scope sensitivity.</summary>
        public float Zoom;
        /// <summary>0 hip, 1 fully aimed.</summary>
        public float Ads;
        public bool Scoped, CanFire;
        /// <summary>With recoil help: degrees an automatic has pushed the view, x right, y up, that the finger may pull back. The aim help does not slow that.</summary>
        public Vector2 Climb;
        public WeaponDef Weapon;
        public float DeltaTime;
    }

    /// <summary>
    /// Implemented by the trackpad module (Assets/Game/Trackpad), consumed by the player. While Active, the player takes look, aim and fire from here
    /// instead of the mouse, and treats every other mouse button event as noise (two-finger presses arrive as right clicks, taps as clicks).
    /// Movement, jump, slide, reload, melee, grenades and swaps stay on the left hand's keys.
    /// </summary>
    public interface ITrackpad
    {
        /// <summary>The pad is there and readable.</summary>
        bool Available { get; }
        /// <summary>The pad is what the player is using right now (switches by itself when a real mouse moves).</summary>
        bool Active { get; }
        TrackpadScheme Scheme { get; }
        /// <summary>Call exactly once per frame. Degrees to add: x = yaw right, y = pitch up. Includes the look curve, edge glide, coasting, press stabilising and aim help, already scaled for zoom and sensitivity.</summary>
        Vector2 ConsumeLook(in LookContext context);
        /// <summary>For a thing that two fingers turn in a menu: degrees this frame, x right, y up, with the curve of the look in play, and a soft swing after the fingers have left. Once per frame. down: two fingers are on the pad.</summary>
        Vector2 TurnInMenu(float dt, out bool down) { down = false; return Vector2.zero; }
        bool AimHeld { get; }
        bool FireHeld { get; }
        /// <summary>True for one frame when the press begins.</summary>
        bool FirePressed { get; }
        /// <summary>True for one frame when the player spreads or pinches two fingers while scoped (change magnification).</summary>
        bool ZoomToggled { get; }
        /// <summary>A tap felt in the pad. Cheap; dropped if haptics are off or the pad is not Active.</summary>
        void Haptic(HapticKind kind);
        /// <summary>The gun in hand, as last seen in ConsumeLook.</summary>
        WeaponDef Weapon => null;
        /// <summary>The system's id of the pad under the hand, so that its motor is the one we drive. 0 = not known.</summary>
        ulong DeviceId => 0;
    }

    public static class Trackpad
    {
        /// <summary>Null until the module starts (or on a Mac without a pad).</summary>
        public static ITrackpad Current;
        public static bool Active => Current is { Active: true };
        public static void Haptic(HapticKind kind) { if (!Active) return; if (Haptics.Current != null) Haptics.Current.Play(kind, 1f, Current.Weapon); else Current.Haptic(kind); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Current = null;
    }
}
