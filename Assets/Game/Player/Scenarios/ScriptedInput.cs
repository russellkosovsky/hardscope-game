using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A pair of hands for tests: hold fields down, tap keys for one frame, turn by exact degrees.</summary>
    public class ScriptedInput : ICommandSource
    {
        /// <summary>These hands are on a trackpad: automatic guns get its recoil help.</summary>
        public bool Touch;
        public Vector2 Move, Turn; public bool Fire, Ads, Sprint, Jump, Crouch, Prone, Reload, Melee, Use, Lethal, Tactical, Swap, Zoom, Inspect; public int Slot;
        public void Read(ref PlayerCommand c, float dt)
        {
            c.Touch = Touch; c.Move = Move; c.Look = Turn * dt; Set(ref c.Fire, Fire); Set(ref c.Ads, Ads); Set(ref c.Sprint, Sprint); Set(ref c.Jump, Jump); Set(ref c.Crouch, Crouch); Set(ref c.Prone, Prone); Set(ref c.Reload, Reload); Set(ref c.Melee, Melee); Set(ref c.Use, Use); Set(ref c.Lethal, Lethal); Set(ref c.Tactical, Tactical); Set(ref c.Swap, Swap); Set(ref c.Zoom, Zoom); Set(ref c.Inspect, Inspect); c.Slot = Slot; Slot = 0;
        }
        static void Set(ref Button b, bool now) => b.Set(now, now && !b.Held);
        public void Rest() { Move = Turn = Vector2.zero; Fire = Ads = Sprint = Jump = Crouch = Prone = Reload = Melee = Use = Lethal = Tactical = Swap = Zoom = Inspect = false; }

        /// <summary>For scenarios that measure and take no pictures: the world is simulated but not drawn, which is several times faster on a busy machine. Spawning draws it again.</summary>
        public static void Blind(PlayerActor p) => p.View.World.enabled = false;

        public static PlayerActor Enter(out ScriptedInput hands, Vector3 at, float yaw, Loadout loadout = null)
        {
            var p = Object.Instantiate(Resources.Load<GameObject>("Player")).GetComponent<PlayerActor>(); p.Source = hands = new ScriptedInput(); p.Team = Team.Alpha; p.Spawn(at, yaw, loadout ?? new Loadout()); return p;
        }
    }
}
