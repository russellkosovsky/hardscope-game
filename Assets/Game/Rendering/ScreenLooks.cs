using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope
{
    /// <summary>The looks ScreenState needs at run time. One asset at Resources/ScreenLooks, written by LookBuilder.</summary>
    public class ScreenLooks : ScriptableObject { public VolumeProfile lowHealth, flash; }
}
