using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardscope
{
    /// <summary>Development builds: F8 shows the trackpad check over the running game.</summary>
    public class PadCheckKey : MonoBehaviour { void Update() { if (Keyboard.current is { } k && k.f8Key.wasPressedThisFrame) PadCheck.Toggle(); } }
}
