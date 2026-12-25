using System.IO;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Tells the outside twice a second that the game still answers, and what it is doing.</summary>
    public class Heartbeat : MonoBehaviour
    {
        public string File; string _note = ""; float _next;
        public void Note(string what) { _note = what; _next = 0; Update(); }
        void Update() { if (File == null || Time.realtimeSinceStartup < _next) return; _next = Time.realtimeSinceStartup + 0.5f; System.IO.File.WriteAllText(File, $"{Time.realtimeSinceStartup:0.0} s, picture {Time.frameCount}: {_note}"); }
    }
}
