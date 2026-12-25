using UnityEngine;

namespace Hardscope
{
    /// <summary>The start button of the quickscope drill, and the way back into the introduction.</summary>
    public class DrillPost : MonoBehaviour, IInteractable
    {
        public bool introduction;
        public string Prompt(Actor user) { var m = RangeMaster.Current; if (!m || m.Coach.Running) return null; return introduction ? "Replay the introduction" : m.Drill.Running ? "Stop the drill" : "Start the 60 second quickscope drill"; }
        public float HoldSeconds => introduction ? 0.5f : 0; public bool RepeatWhileHeld => false;
        public void Interact(Actor user) { var m = RangeMaster.Current; if (!m) return; if (introduction) m.Coach.Begin(); else if (m.Drill.Running) m.Drill.Stop(); else m.Drill.Begin(); }
    }
}
