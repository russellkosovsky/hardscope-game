using UnityEngine;

namespace Hardscope
{
    /// <summary>Something to shoot at.</summary>
    public class Dummy : Actor
    {
        public override Vector3 EyePosition => transform.position + Vector3.up * 1.65f;
        public override Vector3 AimDirection => transform.forward;
        public override Vector3 Velocity => Vector3.zero;
        public DamageInfo Last; public SoldierVisual Body;
        protected override void OnDamaged(in DamageInfo info, bool killed) { Last = info; if (Body && !killed) Body.PlayHit(info); }
        protected override void OnDeath(in KillInfo kill) { if (Body) Body.Die(kill); else foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false; }
        void Update() { if (!Body || !IsAlive) return; Body.SetLocomotion(Vector3.zero, true, Stance.Stand, false, false); Body.SetAim(transform.forward, 1f); }

        /// <summary>An enemy as the player meets him in a match. He stands still.</summary>
        public static Dummy Soldier(Vector3 at, float yaw, int body, string gun)
        {
            var g = new GameObject("Soldier"); g.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var d = g.AddComponent<Dummy>(); d.Team = Team.Bravo; d.ResetHealth(100f);
            d.Body = Instantiate(Resources.Load<GameObject>("Soldier"), g.transform).GetComponent<SoldierVisual>(); d.Body.SetSkin(Team.Bravo, body); d.Body.SetWeapon(WeaponCatalog.Get(gun)); return d;
        }

        public static Dummy Place(Vector3 at, float health = 100f)
        {
            var g = new GameObject("Dummy") { layer = Layers.Actor }; g.transform.position = at; var d = g.AddComponent<Dummy>(); d.Team = Team.Bravo; d.ResetHealth(health);
            Part(d, HitZone.Head, 1.68f, 0.14f, 0.28f); Part(d, HitZone.Chest, 1.25f, 0.24f, 0.6f); Part(d, HitZone.Leg, 0.45f, 0.2f, 0.9f); Physics.SyncTransforms(); return d;
        }
        static void Part(Dummy d, HitZone zone, float y, float radius, float height)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Capsule); g.layer = Layers.Hitbox; g.transform.SetParent(d.transform, false); g.transform.localPosition = new Vector3(0, y, 0); g.transform.localScale = new Vector3(radius * 2, height / 2, radius * 2); var h = g.AddComponent<Hitbox>(); h.Zone = zone; h.Owner = d;
        }
    }
}
