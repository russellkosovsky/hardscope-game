using UnityEngine;

namespace Hardscope
{
    /// <summary>Runs something once the pose of the frame is final. A scenario itself runs earlier, when bodies have already moved on but still wear the last frame's pose.</summary>
    [DefaultExecutionOrder(1000)]
    public class AfterPose : MonoBehaviour
    {
        public System.Action Do;
        void LateUpdate() => Do?.Invoke();
    }
}
