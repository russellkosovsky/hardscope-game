using UnityEngine;

namespace Hardscope
{
    /// <summary>The last word of a frame: everything written in it leaves now, in as few packets as possible.</summary>
    [DefaultExecutionOrder(32000)]
    public sealed class NetFlush : MonoBehaviour { void LateUpdate() => NetDriver.Session?.Flush(); }
}
