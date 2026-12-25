using UnityEngine;

namespace Hardscope
{
    public struct Button
    {
        public bool Held, Down, Up;
        public void Set(bool held, bool down) { Up = Held && !held || down && !held; Held = held; Down = down; }
    }

    /// <summary>What the player asked for this frame. Everything downstream reads this and never touches a device.</summary>
    public struct PlayerCommand
    {
        /// <summary>x right, y forward, length up to 1.</summary>
        public Vector2 Move;
        /// <summary>Degrees at the hip field of view: x right, y up. Slowed by zoom later. Unused while the trackpad is active.</summary>
        public Vector2 Look;
        public Button Fire, Ads, Sprint, Jump, Crouch, Prone, Reload, Melee, Use, Lethal, Tactical, Inspect, Zoom, Swap;
        /// <summary>1, 2 or 3 to pick a weapon slot, 0 for none. Wheel is +1 / -1 for next / previous.</summary>
        public int Slot, Wheel;
        public bool Gamepad;
        /// <summary>A finger on the trackpad turns the view. The player finds that out by himself; a script says so to be treated the same.</summary>
        public bool Touch;
    }

    /// <summary>Where commands come from: the devices, or a script in tests.</summary>
    public interface ICommandSource { void Read(ref PlayerCommand c, float dt); }
}
