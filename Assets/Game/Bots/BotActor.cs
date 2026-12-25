using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>An offline player. Made once per match with Create and reused: Spawn it again after every death. BotWorld ticks it.</summary>
    public class BotActor : Actor
    {
        const float RegenDelay = 3.5f, RegenRate = 45f;

        public BotSkill Skill; public BotPersona Persona; public Loadout Loadout;
        public BotMotor Motor { get; private set; }
        public BotAim Aim { get; } = new();
        public BotSenses Senses { get; private set; }
        public BotGun Gun { get; private set; }
        public BotBrain Brain { get; private set; }
        public SoldierVisual Body { get; private set; }
        /// <summary>Frozen bots stand and look around but do not think, move or shoot (countdown, end of match).</summary>
        public bool Frozen;
        public float SpawnedAt { get; private set; }
        /// <summary>Perks, as multipliers.</summary>
        public float MoveScale { get; private set; } = 1f; public float ReloadScale { get; private set; } = 1f; public float AdsScale { get; private set; } = 1f; float _explosiveTaken = 1f, _protectedUntil;
        CapsuleCollider _capsule;

        public static BotActor Create(string name, Team team, BotSkill skill, BotPersona persona, Transform parent)
        {
            var go = new GameObject(name) { layer = Layers.Actor }; go.SetActive(false); go.transform.SetParent(parent, false);
            var b = go.AddComponent<BotActor>(); b.DisplayName = name; b.Team = team; b.Skill = skill; b.Persona = persona;
            b._capsule = go.AddComponent<CapsuleCollider>(); b._capsule.radius = 0.3f; b._capsule.height = 1.8f; b._capsule.center = Vector3.up * 0.9f; var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var agent = go.AddComponent<NavMeshAgent>(); agent.enabled = false; agent.radius = 0.35f; agent.height = 1.8f; agent.baseOffset = 0f;
            b.Motor = new BotMotor(b, agent, b._capsule); b.Senses = new BotSenses(b, Random.value * BotSenses.LookInterval); b.Gun = new BotGun(b); b.Brain = new BotBrain(b);
            go.SetActive(true); b.Health = 0f; b._capsule.enabled = false; return b;
        }
        protected override void OnEnable() { base.OnEnable(); BotWorld.Instance.Bots.Add(this); }
        protected override void OnDisable() { base.OnDisable(); if (BotWorld.Exists) BotWorld.Instance.Bots.Remove(this); }

        public override Vector3 EyePosition => transform.position + Vector3.up * Motor.EyeHeight;
        public override Vector3 AimDirection => Aim.Direction;
        public override Vector3 Velocity => Motor.Velocity;
        public override Vector3 BodyCenter => transform.position + Vector3.up * (Motor.EyeHeight * 0.68f);
        public override Stance Stance => Motor.Stance;
        public override bool IsGrounded => Motor.Grounded;
        public override bool IsSliding => Motor.Sliding;
        public override WeaponDef CurrentWeapon => Gun.Def;
        public override float Aimed => Gun.Ads;
        public override bool IsSprinting => Motor.Sprinting;
        public override float GunUp => Frozen ? 0.25f : Motor.Sprinting ? 0f : Mathf.Max(Brain.WeaponUp, Gun.Ads);

        public void Spawn(Vector3 position, float yaw, Loadout loadout, float protection = 1f)
        {
            Loadout = loadout; var p = loadout.perks; MoveScale = p.Contains("swift") ? 1.06f : 1f; ReloadScale = p.Contains("sleight") ? 0.55f : 1f; AdsScale = p.Contains("steady") ? 0.7f : 1f; _explosiveTaken = p.Contains("padded") ? 0.55f : 1f;
            DropBody(); Motor.Place(position); Aim.Reset(yaw); _idleYaw = yaw; transform.rotation = Quaternion.Euler(0, yaw, 0); _capsule.enabled = true;
            Body = BodyPool.Get(this, Persona.Skin); ResetHealth(100f); SpawnedAt = Time.time; _protectedUntil = Time.time + protection; Invulnerable = protection > 0f;
            Gun.Equip(Gear.Fit(Arsenal.Get(loadout.primary), loadout.primaryGear), Gear.Fit(Arsenal.Get(loadout.secondary), loadout.secondaryGear)); Gun.Lethal = loadout.lethal; Gun.Tactical = loadout.tactical; Gun.Lethals = loadout.lethal == LethalType.None ? 0 : 1; Gun.Tacticals = loadout.tactical == TacticalType.None ? 0 : 1;
            Senses.Reset(); Brain.Reset(); BotWorld.Instance.TrackOf(this).Clear();
        }
        /// <summary>Spawn protection is over as soon as the bot does something hostile.</summary>
        public void EndProtection() { if (Invulnerable && _protectedUntil > 0f) { _protectedUntil = 0f; Invulnerable = false; } }
        /// <summary>Swaps the primary in place, for Gun Game.</summary>
        public void Rearm(WeaponDef primary, WeaponDef secondary = null) { if (IsAlive) Gun.Equip(primary, secondary); }

        public void Tick(float now, float dt)
        {
            if (!IsAlive) return;
            if (_protectedUntil > 0f && now >= _protectedUntil) EndProtection();
            if (Health < MaxHealth && now - LastDamageTime > RegenDelay) Heal(RegenRate * dt);
            Senses.Tick(now, dt); Brain.Tick(now, dt); Gun.Tick(now, dt); Motor.Step(now, dt);
            transform.rotation = Quaternion.Euler(0, Aim.Angles.x, 0);
            Body.SetLocomotion(Motor.Velocity, Motor.Grounded, Motor.Stance, Motor.Sprinting, Motor.Sliding); Body.SetAim(Aim.Direction, Motor.Sprinting ? 0f : Mathf.Max(Brain.WeaponUp, Gun.Ads));
        }

        /// <summary>Alive but held in place: waiting for the countdown, or after the match.</summary>
        public void Idle(float now, float dt)
        {
            if (!IsAlive) return;
            var sway = new Vector2(_idleYaw + Mathf.Sin(now * 0.7f + Id) * 14f, Mathf.Sin(now * 0.43f + Id * 2f) * 3f); Aim.Step(sway, 0.9f, 1f, 90f, 0.2f, 14f, dt); Gun.WantAds = false; Gun.Tick(now, dt); Motor.Settle(dt);
            transform.rotation = Quaternion.Euler(0, Aim.Angles.x, 0); Body.SetLocomotion(Motor.Velocity, true, Stance.Stand, false, false); Body.SetAim(Aim.Direction, 0.25f);
        }
        float _idleYaw;

        protected override float ModifyIncomingDamage(in DamageInfo info) => info.Type == DamageType.Explosion ? info.Amount * _explosiveTaken : info.Amount;
        protected override void OnDamaged(in DamageInfo info, bool killed) { if (killed) return; Senses.Hurt(info, Time.time); Brain.OnHurt(info); Body.PlayHit(info); }
        protected override void OnDeath(in KillInfo kill)
        {
            _capsule.enabled = false; Motor.Release(); Senses.Reset(); if (!Body) return;
            var body = Body; Body = null; BodyPool.Leave(body, kill);
        }
        /// <summary>Takes a living bot off the field without a death.</summary>
        public void Despawn() { if (IsAlive) { Health = 0f; _capsule.enabled = false; Motor.Release(); Senses.Reset(); } DropBody(); }
        void DropBody() { if (Body) BodyPool.Return(Body); Body = null; }
    }
}
