using UnityEngine;

namespace Hardscope
{
    /// <summary>Hands that stand still, look at one point and hold a key: the way a person uses a machine.</summary>
    public class Reach : ICommandSource
    {
        public Vector3 At; public bool Use, Fire, Reload; bool _used, _fired, _loaded;
        public void Read(ref PlayerCommand c, float dt)
        {
            c = default; var me = Local.Actor as PlayerActor; if (!me || !me.IsAlive || UiState.MenuOpen) return;
            var to = At - me.EyePosition; var view = me.AimDirection; var yaw = Mathf.DeltaAngle(Mathf.Atan2(view.x, view.z) * Mathf.Rad2Deg, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg); var pitch = (Mathf.Asin(Mathf.Clamp(to.normalized.y, -1, 1)) - Mathf.Asin(Mathf.Clamp(view.y, -1, 1))) * Mathf.Rad2Deg;
            c.Look = Vector2.ClampMagnitude(new Vector2(yaw, pitch) * Mathf.Min(1f, 14f * dt), 600f * dt) * me.View.Zoom; c.Use.Set(Use, Use && !_used); c.Fire.Set(Fire, Fire && !_fired); c.Reload.Set(Reload, Reload && !_loaded); _used = Use; _fired = Fire; _loaded = Reload;
        }
    }
}
