using UnityEngine;

namespace Hardscope
{
    /// <summary>Out until the next round: the own eyes go behind a friend's shoulder. Where one looks is still up to oneself.</summary>
    [DefaultExecutionOrder(300)]
    public class ZmWatch : MonoBehaviour
    {
        ZombiesMode _mode; ZmPerson _friend; float _until; Transform _eye; Vector3 _home;
        /// <summary>The friend one is with, null while nobody is.</summary>
        public ZmPerson Friend => enabled ? _friend : null;
        public static ZmWatch On(ZombiesMode mode) { if (!mode.TryGetComponent<ZmWatch>(out var w)) w = mode.gameObject.AddComponent<ZmWatch>(); w._mode = mode; w._friend = null; if (!w._eye && mode.Player?.Camera is { } c && c) { w._eye = c.transform; w._home = c.transform.localPosition; } w.enabled = true; return w; }
        /// <summary>The player only ever turns its camera and moves what it hangs on: whoever takes it off has to hang it up again.</summary>
        void OnDisable() { if (_eye) _eye.localPosition = _home; _eye = null; HudState.Watched = null; }
        void LateUpdate()
        {
            var cam = _mode.Player?.Camera; if (!_mode.Me.Out || !cam) { enabled = false; return; }
            if (_friend == null || !_friend.Actor || !_friend.Up && Time.time > _until) { _friend = _mode.Nearest(_friend != null && _friend.Actor ? _friend.Actor.transform.position : cam.transform.position); _until = Time.time + 2f; }
            if (_friend == _mode.Me || !_friend.Actor) return; HudState.Watched = _friend.Actor.DisplayName;
            var head = _friend.Actor.EyePosition + Vector3.up * 0.12f; var way = cam.transform.rotation * new Vector3(0.55f, 0.1f, -2.1f); var far = way.magnitude;
            if (Physics.SphereCast(head, 0.18f, way / far, out var h, far, Layers.MoveMask, QueryTriggerInteraction.Ignore)) far = Mathf.Max(0.3f, h.distance - 0.05f); cam.transform.position = head + way.normalized * far;
        }
    }
}
