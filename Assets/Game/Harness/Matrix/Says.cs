using UnityEngine;

namespace Hardscope
{
    /// <summary>For pictures: something to use that says these words, like a machine, on a map that has none.</summary>
    public class Says : MonoBehaviour, IInteractable
    {
        public string Words;
        public string Prompt(Actor user) => Words;
        public float HoldSeconds => 0f;
        public bool RepeatWhileHeld => false;
        public void Interact(Actor user) { }
    }
}
