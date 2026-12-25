using UnityEngine;

namespace Hardscope
{
    /// <summary>Hands that walk stubbornly in one direction, jumping again and again if asked: the way a person tries to get out of a hole.</summary>
    public class Push : ICommandSource
    {
        public Vector3 Way; public bool Jumping;
        public void Read(ref PlayerCommand c, float dt)
        {
            c = default; var me = Local.Actor as PlayerActor; if (!me || !me.IsAlive || UiState.MenuOpen || Way.sqrMagnitude < 0.01f) return;
            var view = me.AimDirection; var yaw = Mathf.DeltaAngle(Mathf.Atan2(view.x, view.z) * Mathf.Rad2Deg, Mathf.Atan2(Way.x, Way.z) * Mathf.Rad2Deg); c.Look = new Vector2(Mathf.Clamp(yaw, -720f * dt, 720f * dt), 0) * me.View.Zoom;
            var local = Quaternion.Euler(0, -Mathf.Atan2(view.x, view.z) * Mathf.Rad2Deg, 0) * Way.normalized; c.Move = new Vector2(local.x, local.z); c.Sprint.Set(!Jumping, false); var now = Jumping && Time.time % 0.6f < 0.1f; c.Jump.Set(now, now && (Time.time - dt) % 0.6f >= 0.1f);
        }
    }
}
