using UnityEngine;
using UnityEngine.Rendering;

namespace Hardscope
{
    /// <summary>
    /// The player's body in the world. Alive it is only a shadow on the ground; dead it becomes the ragdoll the death camera looks at.
    /// Its hitboxes are switched off: the player has their own, and arms in front of the eyes would hide the enemy from the crosshair. Does nothing when there is no Soldier prefab.
    /// </summary>
    public sealed class PlayerBody
    {
        readonly PlayerActor _p; SoldierVisual _body; WeaponDef _weapon; bool _tried, _upgraded, _fallen;
        public PlayerBody(PlayerActor p) => _p = p;
        /// <summary>What a death camera should watch, or null.</summary>
        public Transform Watch => _fallen && _body ? _body.Head : null;

        public void Spawn()
        {
            if (!_tried) { _tried = true; var prefab = Resources.Load<GameObject>("Soldier"); if (prefab) { _body = Object.Instantiate(prefab).GetComponent<SoldierVisual>(); if (_body) { _body.name = "PlayerBody"; foreach (var h in _body.GetComponentsInChildren<Hitbox>(true)) foreach (var c in h.GetComponents<Collider>()) c.enabled = false; } } }
            if (!_body) return;
            if (_fallen) _body.Revive(); _fallen = false; _body.gameObject.SetActive(true); _body.SetSkin(_p.Team, 0); _weapon = null; Tick(true); Shadow(true);
        }

        public void Tick(bool force = false)
        {
            if (!_body || _fallen) return;
            var m = _p.Motor; var w = _p.Weapons; if (force || w.Def != _weapon || _upgraded != _p.CurrentUpgraded) { _weapon = w.Def; _upgraded = _p.CurrentUpgraded; _body.SetWeapon(_weapon, _upgraded); Shadow(true); }
            _body.transform.SetPositionAndRotation(m.Position, Quaternion.Euler(0f, _p.View.AimYaw, 0f)); _body.SetLocomotion(m.Velocity, m.Grounded, m.Stance, m.Sprinting, m.Sliding); _body.SetAim(_p.View.Forward, Mathf.Max(0.5f, w.Ads));
        }

        void Shadow(bool only)
        {
            foreach (var r in _body.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = only ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
                if (r.gameObject.layer == Layers.Default) r.gameObject.layer = Layers.Actor;   // not part of the world; GunShade asks for the world's shade above this body, so it does not darken its own gun
            }
        }

        public void Die(in KillInfo kill) { if (!_body) return; Tick(); Shadow(false); _fallen = true; _body.Die(kill); }
        public void SetHidden(bool hidden) { if (_body) _body.SetVisible(!hidden); }
        public void Hide() { if (_body) _body.gameObject.SetActive(false); }
        public void Destroy() { if (_body) Object.Destroy(_body.gameObject); }
    }
}
