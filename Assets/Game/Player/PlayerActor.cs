using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The human. Runs its parts in one fixed order each frame (read input, look, move, weapons, camera, gun, HUD) so nothing is a frame late.</summary>
    [DefaultExecutionOrder(-200)]
    public class PlayerActor : Actor, IPlayer
    {
        const float RegenDelay = 3.5f, RegenRate = 45f, UseReach = 2.3f;

        public MovementTuning Tuning; public PlayerView View; public GunView GunView; public ScopeOverlay Scope; public CapsuleCollider Body;
        [Tooltip("Head, chest, stomach, legs")] public Hitbox[] Hitboxes;

        public PlayerMotor Motor { get; private set; }
        public PlayerWeapons Weapons { get; private set; }
        public PlayerModifiers Modifiers { get; } = new();
        public bool Downed { get; private set; }
        /// <summary>The low-health heartbeat is being felt.</summary>
        public bool HeartPounding { get; private set; }
        public PlayerBody Figure { get; private set; }
        /// <summary>A finger on the trackpad aims, and presses to fire as well.</summary>
        public bool Touch { get; private set; }
        /// <summary>Where commands come from. Tests put a script here.</summary>
        public ICommandSource Source;
        public PlayerCommand Command;

        static readonly Collider[] Near = new Collider[24];
        bool _frozen, _frozenLook, _spawned; float _flash, _flashTime = 1f, _flashLeft, _muffle = -1f, _heart, _hold; int _strides; IInteractable _target; readonly AimAssist _assist = new();

        // ---------------------------------------------------------------- Actor

        public override bool IsLocalPlayer => true;
        public override Vector3 EyePosition => View.EyePosition;
        public override Vector3 AimDirection => View.Forward;
        public override Vector3 Velocity => Motor.Velocity;
        public override Vector3 BodyCenter => Motor.Position + Vector3.up * (Motor.Height * 0.6f);
        public override Stance Stance => Motor.Stance;
        public override bool IsGrounded => Motor.Grounded;
        public override bool IsSliding => Motor.Sliding;
        public override WeaponDef CurrentWeapon => Weapons.Def;
        public override float Aimed => Weapons.Ads;
        public override bool IsSprinting => Motor.Sprinting;
        public override float GunUp => Motor.Sprinting ? 0f : Mathf.Max(0.5f, Weapons.Ads);

        protected override void Awake()
        {
            base.Awake(); DisplayName = "You"; Motor = new PlayerMotor(Tuning, Body, this); View.Init(this); GunView.Init(this); Weapons = new PlayerWeapons(this); Figure = new PlayerBody(this); Source ??= Controls.Current;
            Motor.Jumped += () => { GunView.OnJump(); Services.Audio.Play2D(Cues.Jump, 0.6f); };
            Motor.Landed += OnLand; Motor.SlideStarted += () => { Services.Audio.Play2D(Cues.Slide); Haptics.Play(HapticKind.Slide, 0.6f); GunView.Push(new Vector3(-0.01f, -0.025f, 0f), new Vector3(5f, 0f, -6f)); Noise(16f); };
            Motor.Mantled += (h, vault) => { Services.Audio.Play2D(Cues.Mantle); Haptics.Play(HapticKind.Mantle, vault ? 0.45f : 0.7f); View.Jolt(vault ? new Vector3(1.2f, 0f, 1.5f) : new Vector3(1.8f, 0f, -1f)); GameEvents.RaiseAct(new ActEvent { Actor = this, Act = BodyAct.Climb, Seconds = Motor.MantleSeconds, From = Motor.MantleFrom, To = Motor.MantleEnd }); };
            View.World.enabled = false; Weapons.Clear();
        }

        protected override void OnEnable() { base.OnEnable(); Local.Player = this; }
        protected override void OnDisable()
        {
            base.OnDisable(); SpecialFire.Stop(); Figure?.Hide(); if (ReferenceEquals(Local.Player, this)) Local.Player = null; if (Local.View == View.World) Local.View = null; if (Local.Gun == View.Gun) Local.Gun = null; if (_muffle > 0f) Services.Audio.SetMuffle(0f); HudState.Visible = false; HudState.FlashAmount = 0f; HudState.ScopeOverlay = false;
        }

        void OnDestroy() => Figure?.Destroy();

        // ---------------------------------------------------------------- IPlayer

        Actor IPlayer.Actor => this;
        public Camera Camera => View.World;
        public bool CurrentUpgraded => Weapons.Current is { Upgraded: true };

        public void Spawn(Vector3 position, float yaw, Loadout loadout)
        {
            ResetHealth(MaxHealth); _spawned = true; Downed = false; _flashLeft = 0f; _hold = 0f; _target = null; Command = default; Controls.Current?.ClearLatches(); Weapons.Clear(); Teleport(position, yaw);
            if (loadout != null)
            {
                Weapons.Give(Gear.Fit(Find(loadout.primary), loadout.primaryGear), false, false); Weapons.Give(Gear.Fit(Find(loadout.secondary), loadout.secondaryGear), false, false);
                SetGrenades(loadout.lethal, loadout.lethal == LethalType.None ? 0 : 1, loadout.tactical, loadout.tactical == TacticalType.None ? 0 : 1);
            }
            View.World.enabled = true; Local.View = View.World; Local.Gun = View.Gun; HudState.Visible = true; HudState.LastDeath = null; GunView.SetHidden(false); GunView.Tick(0f, Vector2.zero, 0f, 0f); Figure.Spawn(); WriteHud();
        }
        static WeaponDef Find(string id) => string.IsNullOrEmpty(id) ? null : WeaponCatalog.Get(id);

        public void Teleport(Vector3 position, float yaw)
        {
            // The body first: the eyes hang under it, and moving it afterwards carries them away. That was one wrong picture after every respawn.
            Motor.Teleport(position); _strides = Mathf.FloorToInt(Motor.Strides); transform.SetPositionAndRotation(Motor.Position, Quaternion.Euler(0f, yaw, 0f)); View.ResetView(yaw); Follow(); Physics.SyncTransforms();
        }
        public void SetFrozen(bool frozen, bool allowLook = false) { _frozen = frozen; _frozenLook = allowLook; }
        public void GiveWeapon(WeaponDef weapon, bool upgraded = false, bool switchTo = true) => Weapons.Give(weapon, upgraded, switchTo);
        public bool HasWeapon(string id) => Weapons.Find(id) != null;
        public void RemoveCurrentWeapon() => Weapons.RemoveCurrent();
        public void RefillAmmo(bool refillMagazines) { Weapons.RefillAmmo(refillMagazines); if (!refillMagazines) return; if (Weapons.Lethal != LethalType.None) Weapons.LethalCount = Mathf.Max(Weapons.LethalCount, _lethalFull); if (Weapons.Tactical != TacticalType.None) Weapons.TacticalCount = Mathf.Max(Weapons.TacticalCount, _tacticalFull); }
        public void AddAmmo(string weaponId, int rounds) => Weapons.AddAmmo(weaponId, rounds);
        public bool NeedsAmmo(string weaponId) => Weapons.NeedsAmmo(weaponId);
        public void SetWeaponSlots(int slots) => Weapons.SetSlots(slots);
        int _lethalFull, _tacticalFull;
        public void SetGrenades(LethalType lethal, int lethalCount, TacticalType tactical, int tacticalCount) { Weapons.Lethal = lethal; Weapons.LethalCount = _lethalFull = lethalCount; Weapons.Tactical = tactical; Weapons.TacticalCount = _tacticalFull = tacticalCount; }
        public void PlayGesture(string id, float seconds) => Weapons.Gesture(seconds);
        public void PlayDrink(Drink bottle) => Weapons.Gesture(Drink.Length, bottle);
        public void Carry(Transform thing) => Weapons.Carry(thing);
        public bool HandWanted => Weapons.HandWanted;
        public void SetHidden(bool hidden) { GunView.SetHidden(hidden || !IsAlive); Figure.SetHidden(hidden); }
        public void SetDowned(bool downed) { if (Downed && !downed) Motor.StandUp(); Downed = downed; }
        public void Flash(float strength, float seconds)
        {
            if (!IsAlive || strength <= 0f) return;
            _flash = Mathf.Max(strength, _flashLeft > 0f ? _flash * _flashLeft / _flashTime : 0f); _flashTime = _flashLeft = Mathf.Max(0.05f, seconds); Services.Audio.Play2D(Cues.Tinnitus, strength);
        }

        // ---------------------------------------------------------------- frame

        bool _letGo;
        void Update()
        {
            // Read even while paused, so nothing piles up and jerks the view on return.
            var dt = Time.deltaTime; (Source ??= Controls.Current)?.Read(ref Command, dt > 0f ? dt : Time.unscaledDeltaTime);
            var pad = Vector2.zero; var touch = Trackpad.Active && Source is Controls; Touch = touch || Command.Touch;
            if (touch) pad = Trackpad.Current.ConsumeLook(new LookContext { Shooter = this, Eye = View.EyePosition, View = View.transform.rotation, Zoom = View.Zoom, Ads = Weapons.Ads, Scoped = Weapons.Scoped, CanFire = Weapons.CanFire, Weapon = Weapons.Def, Climb = View.Climb.Left, DeltaTime = dt });
            if (dt <= 0f || !_spawned) return;

            if (UiState.MenuOpen) Controls.Current?.ClearLatches();   // clicks in a menu do not aim a gun
            var c = Command; var blocked = UiState.MenuOpen || _frozen; if (blocked) c = new PlayerCommand { Look = _frozenLook && !UiState.MenuOpen ? c.Look : Vector2.zero, Gamepad = c.Gamepad }; if (blocked && !(_frozenLook && !UiState.MenuOpen)) pad = Vector2.zero;
            if (_letGo && !c.Fire.Held) _letGo = false; if (_letGo) c.Fire = default; // the press that ended the kill cam is not a shot
            if (!IsAlive) { if (c.Fire.Down || c.Jump.Down || c.Use.Down) { HudState.SkipAt = Time.time; _letGo = c.Fire.Held; } View.DeathTick(dt); Weapons.Idle(dt); SpecialFire.Tick(this, dt); Scope.Tick(null, 0f, 1f, Vector2.zero, dt); Fade(dt); WriteHud(); return; }

            // 1. Look. Trackpad degrees come ready to use; mouse and stick are slowed here by the zoom.
            var look = pad;
            if (!touch) { var d = GameSettings.Data; look = c.Look / View.Zoom * Mathf.Lerp(1f, Weapons.Scoped ? d.scopeSensitivity : d.adsSensitivity, Weapons.Ads); if (c.Gamepad && d.aimAssist) look = _assist.Apply(look, c.Move, this, dt); }
            View.Look(look);

            // 2. Move.
            Use(ref c, dt); var data = GameSettings.Data; var w = Weapons.Def;
            Motor.Tick(new MoveInput
            {
                Move = c.Move, Yaw = View.AimYaw, JumpDown = c.Jump.Down, JumpHeld = c.Jump.Held, CrouchDown = c.Crouch.Down, CrouchHeld = c.Crouch.Held, ProneDown = c.Prone.Down, SprintDown = c.Sprint.Down && !Weapons.Scoped, SprintHeld = c.Sprint.Held && !Weapons.Scoped,
                ToggleCrouch = data.toggleCrouch, AutoSprint = data.autoSprint, NoSprint = Weapons.BlocksSprint(data.autoSprint && !c.Sprint.Held), Downed = Downed,
                Speed = (w ? w.moveScale : 1f) * Modifiers.Move, SprintSpeed = Modifiers.Sprint, Aim = Mathf.Lerp(1f, w ? w.adsMoveScale : 1f, Weapons.Ads)
            }, dt);
            if (!IsAlive) return;   // the landing was fatal: no shot after death
            Follow(); Steps(); Figure.Tick();
            if (Motor.Sliding) Haptics.Hold(RumbleLane.Body, 0.22f * Mathf.InverseLerp(Tuning.slideEndSpeed * 0.8f, Tuning.slideSpeed, Motor.Speed));

            // 3. Eyes, then hands: the shot leaves along the view this frame will show.
            View.Tick(dt, Weapons.Sway); Weapons.Tick(c, look, dt); SpecialFire.Tick(this, dt); if (!IsAlive) return;
            View.Lens(dt); GunView.Tick(dt, look, Weapons.Ads, Weapons.SprintPose);
            Scope.Tick(w, Weapons.Ads, View.Zoom, look / dt, dt);

            Mend(dt); Fade(dt); WriteHud();
            if (MapInfo.Current && Motor.Position.y < MapInfo.Current.killY) ApplyDamage(new DamageInfo { Amount = 1e6f, Type = DamageType.World, Point = Motor.Position, Direction = Vector3.down, Normal = Vector3.up });
        }

        /// <summary>Puts the visible body and its hitboxes where the motor is.</summary>
        void Follow()
        {
            transform.SetPositionAndRotation(Motor.Position, Quaternion.Euler(0f, View.AimYaw, 0f)); if (Hitboxes.Length < 4) return;
            var eye = View.EyePosition.y - Motor.Position.y; var k = Mathf.Clamp(eye / Tuning.standEye, 0.2f, 1.05f); var prone = Motor.Stance == Stance.Prone && !Motor.Sliding ? 1f : 0f;
            Place(0, new Vector3(0f, eye + 0.02f, 0f), prone); Place(1, Vector3.Lerp(new Vector3(0f, 1.28f * k, 0f), new Vector3(0f, 0.2f, -0.4f), prone), prone); Place(2, Vector3.Lerp(new Vector3(0f, 0.98f * k, 0f), new Vector3(0f, 0.2f, -0.75f), prone), prone); Place(3, Vector3.Lerp(new Vector3(0f, 0.44f * k, 0f), new Vector3(0f, 0.16f, -1.25f), prone), prone);
        }
        void Place(int k, Vector3 at, float prone) { var t = Hitboxes[k].transform; t.localPosition = at; t.localRotation = Quaternion.Euler(prone * 90f, 0f, 0f); }

        void Steps()
        {
            var now = Mathf.FloorToInt(Motor.Strides); if (now == _strides) return; _strides = now; if (!Motor.Grounded) return;
            var loud = Modifiers.Footsteps * (Motor.Stance switch { Stance.Prone => 0.15f, Stance.Crouch => 0.3f, _ => Motor.TacSprinting ? 1.15f : Motor.Sprinting ? 1f : Mathf.Lerp(0.7f, 0.4f, Weapons.Ads) });
            Services.Audio.PlayFootstep(Surface.Of(Motor.Ground), Motor.Position, loud, true); if (Motor.Stance == Stance.Stand) Noise(16f * loud);
        }
        void Noise(float radius) => GameEvents.RaiseNoise(new NoiseEvent { Position = Motor.Position, Radius = radius, Source = this });

        void OnLand(float impact, float drop)
        {
            View.OnLand(impact); GunView.OnLand(impact); Services.Audio.PlayFootstep(Surface.Of(Motor.Ground), Motor.Position, Mathf.Clamp(impact / 7f, 0.4f, 1.4f), true); Services.Audio.Play2D(Cues.Land, Mathf.Clamp01(impact / 10f)); Noise(14f);
            if (impact > 3f) Haptics.Play(HapticKind.Land, Mathf.Lerp(0.15f, 1f, Mathf.InverseLerp(3f, 15f, impact)));
            if (drop <= Tuning.safeFall) return;
            var hurt = Mathf.Lerp(12f, MaxHealth, Mathf.InverseLerp(Tuning.safeFall, Tuning.deadlyFall, drop)); ApplyDamage(new DamageInfo { Amount = hurt, Type = DamageType.Fall, Zone = HitZone.Leg, Point = Motor.Position, Direction = Vector3.up, Normal = Vector3.up });
        }

        void Use(ref PlayerCommand c, float dt)
        {
            _target = Downed ? null : FindUsable(); var prompt = _target?.Prompt(this); HudState.Prompt = prompt; if (string.IsNullOrEmpty(prompt)) _target = null;
            if (_target == null) { _hold = 0f; HudState.PromptHold = 0f; return; }
            if (c.Gamepad) c.Reload.Down = false;   // the same button reloads and uses; something to use wins
            var need = _target.HoldSeconds;
            if (need <= 0f) { if (c.Use.Down) _target.Interact(this); HudState.PromptHold = 0f; return; }
            if (!c.Use.Held) _hold = 0f; else if (c.Use.Down || _hold > 0f) _hold += dt;
            if (_hold >= need) { _target.Interact(this); _hold = _target.RepeatWhileHeld ? _hold - need + 1e-4f : 0f; }
            HudState.PromptHold = Mathf.Clamp01(_hold / need);
        }

        /// <summary>The usable thing nearest the middle of the view.</summary>
        IInteractable FindUsable()
        {
            var eye = View.EyePosition; var ahead = View.Forward; IInteractable best = null; var score = 0.45f;
            var n = Physics.OverlapSphereNonAlloc(eye + ahead * (UseReach * 0.4f), UseReach, Near, Layers.InteractMask, QueryTriggerInteraction.Collide);
            for (var k = 0; k < n; k++)
            {
                var near = Near[k].ClosestPoint(eye); var to = near - eye; var d = to.magnitude; if (d > UseReach) continue;
                var s = d < 0.35f ? 1f : Mathf.Max(Vector3.Dot(to / d, ahead), Vector3.Dot((Near[k].bounds.center - eye).normalized, ahead)) - d * 0.06f; if (s <= score) continue;
                var use = Near[k].GetComponentInParent<IInteractable>(); if (use == null || string.IsNullOrEmpty(use.Prompt(this))) continue;
                if (Physics.Linecast(eye, near, out var wall, Layers.SightMask, QueryTriggerInteraction.Ignore) && (wall.point - near).sqrMagnitude > 0.09f) continue;
                best = use; score = s;
            }
            return best;
        }

        // ---------------------------------------------------------------- health

        void Mend(float dt) { if (!Online.Guest /* the host heals */ && !Downed && Health < MaxHealth && Time.time - LastDamageTime > RegenDelay) Heal(RegenRate * Modifiers.Regen * dt); }

        void Fade(float dt)
        {
            _flashLeft = Mathf.Max(0f, _flashLeft - dt); var u = _flashLeft / _flashTime; HudState.FlashAmount = IsAlive && _flashLeft > 0f ? _flash * Mathf.Clamp01(u * 1.7f) * Curve.InOut(u * 1.7f) : 0f;
            var low = IsAlive ? Mathf.InverseLerp(0.4f, 0.12f, Health / MaxHealth) : 0f; var muffle = Mathf.Max(low * 0.7f, HudState.FlashAmount); if (Mathf.Abs(muffle - _muffle) > 0.01f || muffle == 0f && _muffle != 0f) { _muffle = muffle; Services.Audio.SetMuffle(muffle); }
            HeartPounding = low > 0.2f; if (HeartPounding && (_heart -= dt) <= 0f) { _heart = Mathf.Lerp(0.95f, 0.6f, low); Services.Audio.Play2D(Cues.Heartbeat, low); Haptics.Play(HapticKind.Heartbeat, Mathf.Lerp(0.3f, 0.7f, low)); }
        }

        protected override float ModifyIncomingDamage(in DamageInfo info) => info.Amount * (info.Type == DamageType.Explosion ? Modifiers.ExplosiveTaken : 1f);
        protected override void OnDamaged(in DamageInfo info, bool killed) { View.OnHurt(info); if (!killed) Services.Audio.Play2D(Cues.Hurt, Mathf.Clamp(info.Amount / 40f, 0.4f, 1f)); }
        protected override void OnDeath(in KillInfo kill) { SpecialFire.Stop(); Weapons.OnDeath(); Figure.Die(kill); View.Die(kill); Downed = false; HudState.LastDeath = kill; HudState.Prompt = null; HudState.PromptHold = 0f; Services.Audio.Play2D(Cues.Death); }

        // ---------------------------------------------------------------- HUD

        void WriteHud()
        {
            HudState.Alive = IsAlive; HudState.Health = Health; HudState.MaxHealth = MaxHealth; HudState.Stance = Motor.Stance; HudState.Sliding = Motor.Sliding; HudState.TacSprintLeft = Motor.TacLeft;
            var s = Weapons.Current; HudState.Weapon = s?.Def; HudState.OtherWeapon = Weapons.Other?.Def; HudState.Upgraded = s is { Upgraded: true }; HudState.Mag = s?.Mag ?? 0; HudState.MagSize = s?.MagSize ?? 0; HudState.Reserve = s?.Reserve ?? 0;
            HudState.Reloading = Weapons.Reloading; HudState.ReloadProgress = Weapons.ReloadProgress; HudState.SpreadDegrees = Weapons.Spread() + (s != null && s.Def.pellets > 1 ? s.Def.pelletSpread : 0f); HudState.AdsProgress = Weapons.Ads; HudState.ScopeOverlay = Weapons.Scoped; HudState.ScopeSway = Weapons.Sway; HudState.BreathLeft = Weapons.BreathLeft; HudState.Zoom = View.Zoom;
            HudState.Lethal = Weapons.Lethal; HudState.LethalCount = Weapons.LethalCount; HudState.Tactical = Weapons.Tactical; HudState.TacticalCount = Weapons.TacticalCount;
            var seen = IsAlive && Glass.Look(View.EyePosition, View.Forward, 200f, Layers.BulletMask, out var hit) && hit.collider.TryGetComponent<Hitbox>(out var box) ? box.Owner : null; if (seen && (!seen.IsAlive || seen == this || SmokeVolumes.Blocks(View.EyePosition, seen.BodyCenter))) seen = null;
            HudState.TargetIsEnemy = seen && IsHostileTo(seen); HudState.TargetName = seen && seen.Team != Team.Undead ? seen.DisplayName : null;      // the dead have no names
        }
    }
}
