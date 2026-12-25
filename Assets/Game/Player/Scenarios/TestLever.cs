using UnityEngine;

namespace Hardscope
{
    /// <summary>A usable thing that counts its uses.</summary>
    public class TestLever : MonoBehaviour, IInteractable
    {
        public float Hold; public int Used;
        public string Prompt(Actor user) => "Pull";
        public float HoldSeconds => Hold;
        public bool RepeatWhileHeld => false;
        public void Interact(Actor user) => Used++;
    }
}
