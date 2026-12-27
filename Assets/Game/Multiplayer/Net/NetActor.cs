using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A soldier somebody else moves. On the host: the people on other Macs (their health is decided here, as for everybody). On a guest: everybody but the guest.
    /// Looks and is hit like a bot; where it is comes from NetPoses.
    /// </summary>
    public class NetActor : Actor
    {
        /// <summary>One moment of an actor, as it travels. Up: how far the gun is raised, as the body shows it.</summary>
        public struct Pose { public Vector3 At, Aim, Velocity; public float Eye, Ads, Up; public Stance Stance; public bool Grounded, Sliding, Sprinting; }
        const float RegenDelay = 3.5f, RegenRate = 45f;

        public Pose Now; public Loadout Loadout { get; private set; } public SoldierVisual Body { get; private set; }
        /// <summary>A person, not a bot of the host.</summary>
        public bool Person; public int Skin;
        /// <summary>Counts every Spawn: poses of an earlier life do not belong to this one.</summary>
        public int Lives { get; private set; }
        WeaponDef _weapon; CapsuleCollider _capsule; Transform _port; float _protectedUntil, _explosiveTaken = 1f, _strides; int _spent, _step; bool _hidden;

        public override bool IsPerson => Person;
        public override Vector3 EyePosition => transform.position + Vector3.up * Now.Eye;
        public override Vector3 AimDirection => Now.Aim;
        public override Vector3 Velocity => Now.Velocity;
        public override Vector3 BodyCenter => transform.position + Vector3.up * (Now.Eye * 0.68f);
        public override Stance Stance => Now.Stance;
        public override bool IsGrounded => Now.Grounded;
        public override bool IsSliding => Now.Sliding;
        public override bool IsSprinting => Now.Sprinting;
        public override WeaponDef CurrentWeapon => _weapon;
        public override float Aimed => Now.Ads;
        public override float GunUp => Now.Up;

        public static NetActor Create(string name, Team team, bool person, int skin, Transform parent)
        {
            var go = new GameObject(name) { layer = Layers.Actor }; go.SetActive(false); go.transform.SetParent(parent, false); var a = go.AddComponent<NetActor>(); a.DisplayName = name; a.Team = team; a.Person = person; a.Skin = skin;
            var c = a._capsule = go.AddComponent<CapsuleCollider>(); c.radius = 0.3f; c.height = 1.8f; c.center = Vector3.up * 0.9f; var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            go.SetActive(true); a.Health = 0f; c.enabled = false; a.Now = Standing(Vector3.zero, 0f); return a;
        }
        static Pose Standing(Vector3 at, float yaw) => new() { At = at, Aim = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, Eye = 1.62f, Up = 0.25f, Grounded = true };

        /// <summary>Alive, here, with this class. On every Mac but the one that moves it. On somebody alive: a new class.</summary>
        public void Spawn(Vector3 position, float yaw, Loadout loadout, float protection)
        {
            Lives++; Loadout = loadout; _explosiveTaken = loadout.perks.Contains("padded") ? 0.55f : 1f; OffRadar = loadout.perks.Contains("ghost"); DropBody(); Place(Standing(position, yaw)); _capsule.enabled = true;
            Body = BodyPool.Get(this, Skin); if (_hidden) Body.SetVisible(false); ResetHealth(100f); _protectedUntil = Time.time + protection; Invulnerable = protection > 0f; _strides = 0f; _step = 0; _weapon = null;
            Hold(Gear.Fit(Arsenal.Get(loadout.primary), loadout.primaryGear)); Dress();
        }
        /// <summary>Spawn protection is over as soon as they do something hostile.</summary>
        public void EndProtection() { if (_protectedUntil <= 0f) return; _protectedUntil = 0f; Invulnerable = false; }

        /// <summary>Takes this gun in hand.</summary>
        public void Hold(WeaponDef weapon)
        {
            if (weapon == _weapon && _port) return; _weapon = weapon; _spent = 0; _port = null; if (!Body) return;
            Body.SetWeapon(weapon); var w = Body.GetComponentInChildren<WorldWeapon>(); _port = w ? w.ejectPort : null; if (_hidden) Body.SetVisible(false);
        }

        /// <summary>Shows a shot somebody else's Mac has fired: flash, shell, sound, recoil of the body. Bullets are NetCombat's.</summary>
        public void ShowShot(WeaponDef weapon)
        {
            EndProtection(); if (!weapon) return; _spent++; var muzzle = Body ? Body.Muzzle : null; Services.Audio.PlayShot(weapon, muzzle ? muzzle.position : EyePosition, false, weapon.quiet);
            if (_hidden || !Body) return; if (muzzle) Services.Vfx.MuzzleFlash(muzzle, weapon, false); if (_port) Services.Vfx.Shell(_port, weapon, Now.Velocity, false); Body.PlayFire();
        }

        /// <summary>Shows a reload, a knife, a throw, a climb.</summary>
        public void Show(in ActEvent act)
        {
            if (!Body || !IsAlive) return;
            switch (act.Act)
            {
                case BodyAct.Reload:
                    var empty = _weapon && _spent >= _weapon.magSize; _spent = 0; Body.PlayReload(act.Seconds); if (_weapon) Services.Audio.PlayAt(empty ? $"weapon/{_weapon.audioId}/reload_empty" : $"weapon/{_weapon.audioId}/reload", EyePosition, 0.7f, 1f, transform); break;
                case BodyAct.Melee: EndProtection(); Body.PlayMelee(act.At); Services.Audio.PlayAt(Cues.Melee, EyePosition, 0.8f, 1f, transform); break;
                case BodyAct.Throw: EndProtection(); Body.PlayThrow(); break;
                case BodyAct.Climb: Services.Audio.PlayAt(Cues.Mantle, act.From, 0.6f, 1f, transform); Body.PlayClimb(act.From, act.To, act.Seconds); break;
            }
        }

        /// <summary>Here it is now. NetPoses calls it before anybody else looks at this frame.</summary>
        public void Place(in Pose p)
        {
            var was = Now; Now = p; var flat = new Vector2(p.Aim.x, p.Aim.z); transform.SetPositionAndRotation(p.At, flat.sqrMagnitude > 1e-6f ? Quaternion.Euler(0f, Mathf.Atan2(flat.x, flat.y) * Mathf.Rad2Deg, 0f) : transform.rotation);
            var h = p.Stance == Stance.Stand ? 1.8f : p.Stance == Stance.Crouch ? 1.25f : 0.7f; if (!Mathf.Approximately(_capsule.height, h)) { _capsule.height = h; _capsule.center = new Vector3(0f, h / 2f, 0f); }
            if (!IsAlive) return; if (p.Sliding && !was.Sliding) { Services.Audio.PlayAt(Cues.Slide, p.At, 0.7f, 1f, transform); Heard(16f); } if (p.Grounded && !was.Grounded) Heard(14f); Walked(was.At, p);
        }
        /// <summary>The ears of the host's bots: a person's feet are as loud as the player's own (PlayerActor.Steps). Everybody's footfalls that can be heard come from the body.</summary>
        void Walked(Vector3 from, in Pose p)
        {
            if (!Person || Online.Guest || !p.Grounded || p.Sliding || p.Stance != Stance.Stand) return; var way = p.At - from; way.y = 0f; var far = way.magnitude; if (far > PoseBuffer.Jump) return;
            _strides += far / (0.75f + 0.19f * new Vector2(p.Velocity.x, p.Velocity.z).magnitude); if ((int)_strides == _step) return; _step = (int)_strides; Heard(16f * (OffRadar ? 0.5f : 1f) * (p.Sprinting ? 1f : Mathf.Lerp(0.7f, 0.4f, p.Ads)));
        }
        void Heard(float radius) { if (Person && !Online.Guest) GameEvents.RaiseNoise(new NoiseEvent { Position = transform.position, Radius = radius, Source = this }); }

        void Update()
        {
            if (!IsAlive) return; if (_protectedUntil > 0f && Time.time >= _protectedUntil) EndProtection();
            if (!Online.Guest && !(NetGame.Current && NetGame.Current.OwnLife) && Health < MaxHealth && Time.time - LastDamageTime > RegenDelay) Heal(RegenRate * Time.deltaTime); Dress();
        }
        void Dress() { if (!Body) return; Body.SetLocomotion(Now.Velocity, Now.Grounded, Now.Stance, Now.Sprinting, Now.Sliding); Body.SetAim(Now.Aim, Now.Up); }

        /// <summary>For the kill cam, which shows the past with bodies of its own.</summary>
        public void SetVisible(bool on) { _hidden = !on; if (Body) Body.SetVisible(on); }
        /// <summary>Off the field without a death: they have left.</summary>
        public void Despawn() { if (IsAlive) Health = 0f; _capsule.enabled = false; DropBody(); }
        void DropBody() { if (Body) BodyPool.Return(Body); Body = null; _port = null; }

        protected override float ModifyIncomingDamage(in DamageInfo info) => info.Type == DamageType.Explosion ? info.Amount * _explosiveTaken : info.Amount;
        protected override void OnDamaged(in DamageInfo info, bool killed) { if (!killed && Body) Body.PlayHit(info); }
        protected override void OnDeath(in KillInfo kill) { _capsule.enabled = false; if (!Body) return; var body = Body; Body = null; _port = null; BodyPool.Leave(body, kill); }
    }
}
