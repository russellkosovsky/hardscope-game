using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Beats the recorder's engine once a frame, after everything has said what it wants felt.</summary>
    [DefaultExecutionOrder(20001)]
    public class FeltPump : MonoBehaviour
    {
        public Action Beat;
        void LateUpdate() => Beat?.Invoke();
    }
}
