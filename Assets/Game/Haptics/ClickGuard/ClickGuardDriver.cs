using UnityEngine;

namespace Hardscope
{
    /// <summary>Carries the frame's wish to the helper after everyone had a chance to state it. Its silence is what the helper takes for a hang.</summary>
    public sealed class ClickGuardDriver : MonoBehaviour
    {
        internal ClickGuard Guard; internal bool Check;
        void LateUpdate()
        {
            Guard?.Tick(); if (!Check || Guard == null || (Guard.State == ClickGuard.Starting && Time.realtimeSinceStartup < 30f)) return;
            Check = false; Debug.Log($"[HS] click guard check: state {Guard.State}, {(Guard.State == ClickGuard.Normal ? "the helper runs and the click reads on" : Guard.State == ClickGuard.Never ? "no such switch, or the helper may not run" : "NOT as expected")}"); Application.Quit();
        }
        void OnApplicationQuit() => Guard?.Stop();
        void OnDestroy() => Guard?.Stop();
    }
}
