using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The event rounds of Zombies, for sound, snow and light: "blackout", "siege", "whiteout", "dinnerbell". The mode raises them (ZmEvents), everybody else only listens. What begins also ends, when the night breaks off too. HouseMood.Happening says the same for those who look instead of listening.</summary>
    public static class HouseEvent
    {
        /// <summary>Id; true when it is announced (the first dead set out about 4 s later), false when it is over.</summary>
        public static event Action<string, bool> Changed;
        /// <summary>Blackout: the wave with this number (1, 2, ...) sets out.</summary>
        public static event Action<int> Wave;
        /// <summary>What is on, null for nothing.</summary>
        public static string Now { get; private set; }

        public static void Begin(string id)
        {
            if (Now == id) return; End(); Now = id; HouseMood.Happening = id switch { "blackout" => HouseMood.Event.Blackout, "siege" => HouseMood.Event.Siege, "whiteout" => HouseMood.Event.Whiteout, "dinnerbell" => HouseMood.Event.DinnerBell, _ => HouseMood.Event.None }; Changed?.Invoke(id, true);
        }
        public static void End() { if (Now == null) return; var was = Now; Now = null; HouseMood.Happening = HouseMood.Event.None; Changed?.Invoke(was, false); }
        public static void RaiseWave(int number) => Wave?.Invoke(number);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Changed = null; Wave = null; Now = null; }
    }
}
