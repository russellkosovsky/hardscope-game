using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>A scripted player for tests: holds weapons, walks NavMesh paths, turns to the nearest undead and shoots it. Not used by the game.</summary>
    public class ZmTestHero : Actor, IPlayer
    {
        public class Slot { public WeaponDef Def; public bool Upgraded; public int Mag, Reserve; }
        public readonly List<Slot> Slots = new(); public int Current, MaxSlots = 2, Lethals; public bool Fight, Downed; public float Power = 1f, WalkSpeed = 5.3f; public string LastGesture; public int Shots, RefillCalls;
        Camera _cam; readonly PlayerModifiers _mods = new(); Vector3 _velocity; NavMeshPath _path; readonly Vector3[] _corners = new Vector3[32]; int _corner, _count; float _nextShot, _yaw, _pitch; Vector3? _look;

        public bool Mine = true;
        /// <summary>mine false: a friend, whose eyes and pocket are not on this screen.</summary>
        public static ZmTestHero Create() => Create(true);
        public static ZmTestHero Create(bool mine, string name = "Tester")
        {
            var go = new GameObject("TestHero") { layer = Layers.Player }; var c = go.AddComponent<CapsuleCollider>(); c.height = 1.8f; c.center = Vector3.up * 0.9f; c.radius = 0.3f; var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true;
            var cam = new GameObject("Eye").AddComponent<Camera>(); cam.transform.SetParent(go.transform, false); cam.transform.localPosition = Vector3.up * 1.68f; cam.fieldOfView = 55; cam.nearClipPlane = 0.05f; cam.cullingMask = ~(1 << 5);
            var h = go.AddComponent<ZmTestHero>(); h._cam = cam; h._path = new NavMeshPath(); h.Team = Team.Alpha; h.DisplayName = name; h.Mine = mine; if (mine) { Local.Player = h; Local.View = cam; } else cam.enabled = false; return h;
        }

        public override bool IsLocalPlayer => Mine;
        public override Vector3 EyePosition => _cam.transform.position;
        public override Vector3 AimDirection => _cam.transform.forward;
        public override Vector3 Velocity => _velocity;
        public override WeaponDef CurrentWeapon => Slots.Count > 0 ? Slots[Current].Def : null;
        protected override void OnDeath(in KillInfo kill) { Fight = false; }

        public Actor Actor => this;
        public Camera Camera => _cam;
        public PlayerModifiers Modifiers => _mods;
        WeaponDef IPlayer.CurrentWeapon => CurrentWeapon;
        public bool CurrentUpgraded => Slots.Count > 0 && Slots[Current].Upgraded;
        public void Spawn(Vector3 p, float yaw, Loadout l) { Teleport(p, yaw); Slots.Clear(); Current = 0; if (WeaponCatalog.Get(l.primary) is { } a) GiveWeapon(a); if (WeaponCatalog.Get(l.secondary) is { } b) GiveWeapon(b); ResetHealth(100); }
        public void Teleport(Vector3 p, float yaw) { transform.position = p; _yaw = yaw; _count = 0; _velocity = Vector3.zero; Physics.SyncTransforms(); }
        public void SetFrozen(bool f, bool look) { }
        public void GiveWeapon(WeaponDef w, bool upgraded = false, bool switchTo = true)
        {
            var s = new Slot { Def = w, Upgraded = upgraded, Mag = w.magSize, Reserve = w.reserveAmmo }; if (Slots.Count >= MaxSlots) Slots[Current] = s; else { Slots.Add(s); if (switchTo) Current = Slots.Count - 1; }
        }
        public bool HasWeapon(string id) { foreach (var s in Slots) if (s.Def.id == id) return true; return false; }
        public void RemoveCurrentWeapon() { if (Slots.Count > 0) Slots.RemoveAt(Current); Current = 0; }
        public void RefillAmmo(bool mags) { RefillCalls++; foreach (var s in Slots) { s.Reserve = s.Def.reserveAmmo; if (mags) s.Mag = s.Def.magSize; } }
        public void AddAmmo(string id, int rounds) { foreach (var s in Slots) if (s.Def.id == id) s.Reserve = Mathf.Min(s.Def.reserveAmmo, s.Reserve + rounds); }
        public bool NeedsAmmo(string id) { foreach (var s in Slots) if (s.Def.id == id) return s.Reserve < s.Def.reserveAmmo; return true; }
        public void SetWeaponSlots(int n) => MaxSlots = n;
        public void SetGrenades(LethalType l, int n, TacticalType t, int m) { Lethals = n; if (Mine) HudState.LethalCount = n; }
        public void PlayGesture(string id, float seconds) => LastGesture = id;
        public void Flash(float a, float b) { }
        public void SetDowned(bool d) => Downed = d;

        public void WalkTo(Vector3 p) { _count = NavMesh.CalculatePath(transform.position, p, NavMesh.AllAreas, _path) ? _path.GetCornersNonAlloc(_corners) : 0; _corner = 1; }
        public bool Walking => _corner < _count;
        public void LookAt(Vector3 p) => _look = p;
        public void LookFree() => _look = null;
        public void Aim(Vector3 p) { var d = p - EyePosition; _yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; _pitch = -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg; Turn(); }
        void Turn() { transform.rotation = Quaternion.Euler(0, _yaw, 0); _cam.transform.localRotation = Quaternion.Euler(_pitch, 0, 0); }

        ZombieActor Target()
        {
            ZombieActor best = null; var d = 40f * 40f;
            foreach (var a in All) if (a is ZombieActor { IsAlive: true } z) { var s = (z.transform.position - transform.position).sqrMagnitude; if (s < d && !Physics.Linecast(EyePosition, z.EyePosition, Layers.SightMask, QueryTriggerInteraction.Ignore)) { d = s; best = z; } }
            return best;
        }

        void Update()
        {
            var dt = Time.deltaTime; var from = transform.position;
            if (Walking) { var to = _corners[_corner] - from; to.y = 0; var step = WalkSpeed * dt; if (to.magnitude <= step) { transform.position = new Vector3(_corners[_corner].x, _corners[_corner].y, _corners[_corner].z); _corner++; } else { var y = Mathf.MoveTowards(from.y, _corners[_corner].y, dt * 3f); var p = from + to.normalized * step; p.y = y; transform.position = p; if (!Fight && _look == null) { _yaw = Quaternion.LookRotation(to).eulerAngles.y; _pitch = 4; } } }
            _velocity = dt > 0 ? (transform.position - from) / dt : Vector3.zero; if (_look is { } l) Aim(l); else Turn();
            if (!Fight || !IsAlive || Slots.Count == 0 || Time.time < _nextShot || Target() is not { } z) return;
            var s = Slots[Current]; var head = z.EyePosition; Aim(head); _nextShot = Time.time + s.Def.ShotInterval / _mods.FireRate; Shots++; Physics.SyncTransforms();
            Ballistics.Fire(new Shot { Shooter = this, Weapon = s.Def, Origin = EyePosition, Direction = AimDirection, VisualOrigin = EyePosition, DamageMul = Power * _mods.Damage * (s.Upgraded ? s.Def.forgeDamageMul : 1f), ShotId = Ballistics.NextShotId(), Flags = _mods.Deathblow ? ShotFlags.Deathblow : 0 });
            GameEvents.RaiseShot(new ShotEvent { Shooter = this, Weapon = s.Def, Origin = EyePosition, Direction = AimDirection });
        }
    }
}
