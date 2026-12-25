using UnityEngine;

namespace Hardscope
{
    /// <summary>The least an actor can be: carries a body and passes hits and death to it. Only used to prove the bodies.</summary>
    public class DummyActor : Actor
    {
        public SoldierBody Soldier; public UndeadVisual Undead; public Vector3 Move; public bool Sprint, Slide, Air; public Stance Pose; public float AimWeight = 1f, Turn; public System.Func<Vector3, float> Ground;
        /// <summary>For staged pictures. Lift: off the ground and moved by the script alone; Rise: its speed upwards. Where the gun points, degrees up and to the right of the feet.</summary>
        public bool Lift; public float Rise, AimUp, AimSide;
        public override Vector3 EyePosition => (Soldier ? Soldier.Head : Undead.Head).position;
        public override Vector3 AimDirection => transform.rotation * (Quaternion.Euler(-AimUp, AimSide, 0) * Vector3.forward);
        public override Vector3 Velocity => Move;
        public override bool IsUndead => Undead;
        void Update()
        {
            if (!IsAlive) return; transform.Rotate(0, Turn * Time.deltaTime, 0); if (Air) Move.y += Physics.gravity.y * Time.deltaTime; var v = transform.rotation * Move + Vector3.up * Rise; transform.position += v * Time.deltaTime; if (Ground != null && !Lift) { var p = transform.position; p.y = Ground(p); transform.position = p; }
            if (Soldier) { Soldier.SetLocomotion(v, !Air && !Lift, Pose, Sprint, Slide); Soldier.SetAim(AimDirection, AimWeight); }
        }
        protected override void OnDamaged(in DamageInfo info, bool killed) { if (killed) return; if (Soldier) Soldier.PlayHit(info); else Undead.PlayHit(info); }
        protected override void OnDeath(in KillInfo kill) { if (Soldier) Soldier.Die(kill); else Undead.Die(kill); }
        public void Respawn() { ResetHealth(MaxHealth); if (Soldier) Soldier.Revive(); else Undead.Revive(); }

        public static DummyActor Make(string prefab, Vector3 at, float yaw, int seed, Team team)
        {
            var go = new GameObject(prefab + seed); go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var a = go.AddComponent<DummyActor>(); a.Team = team; var body = Instantiate(Resources.Load<GameObject>(prefab), go.transform);
            a.Soldier = body.GetComponent<SoldierBody>(); a.Undead = body.GetComponent<UndeadVisual>(); if (a.Soldier) a.Soldier.SetSkin(team, seed); else a.Undead.Randomize(seed); return a;
        }
    }
}
