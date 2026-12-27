using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    [Serializable]
    public class ActorStats
    {
        public int Kills, Deaths, Assists, Score, Headshots, Streak, BestStreak, Captures;
        public float Kd => Deaths == 0 ? Kills : (float)Kills / Deaths;
        public void Clear() { Kills = Deaths = Assists = Score = Headshots = Streak = BestStreak = Captures = 0; }
    }

    /// <summary>Everyone who can fight: the player, bots and the undead. Owns health, stats and the death event.</summary>
    public abstract class Actor : MonoBehaviour, IDamageable
    {
        /// <summary>Every enabled actor, alive or dead. Do not modify.</summary>
        public static readonly List<Actor> All = new();
        static int _nextId = 1;

        public int Id { get; private set; }
        /// <summary>The same number on every Mac of a match with other people: 1 to 12 a person (their seat), 32 and up bots, 200 and up machines. 0 alone.</summary>
        [NonSerialized] public ushort NetId;
        /// <summary>Set while other people are playing. See IDamageGate.</summary>
        public static IDamageGate Gate;
        public string DisplayName = "Actor";
        public Team Team;
        public ActorStats Stats = new();
        public float MaxHealth = 100f;
        public float Health { get; protected set; } = 100f;
        public bool IsAlive => Health > 0f;
        public bool Invulnerable { get; set; }
        public float LastDamageTime { get; private set; } = -999f;
        public Actor LastAttacker { get; private set; }

        public virtual bool IsLocalPlayer => false;
        public virtual bool IsUndead => false;
        /// <summary>Nobody bumps into it.</summary>
        public virtual bool Bodiless => false;
        /// <summary>Somebody at a keyboard moves it, here or on another Mac.</summary>
        public virtual bool IsPerson => IsLocalPlayer;
        public abstract Vector3 EyePosition { get; }
        public abstract Vector3 AimDirection { get; }
        public abstract Vector3 Velocity { get; }
        public virtual Vector3 BodyCenter => transform.position + Vector3.up;
        public virtual Stance Stance => Stance.Stand;
        public virtual bool IsGrounded => true;
        public virtual bool IsSliding => false;
        public virtual WeaponDef CurrentWeapon => null;
        /// <summary>0 = from the hip, 1 = down the sights.</summary>
        public virtual float Aimed => 0f;
        public virtual bool IsSprinting => false;
        /// <summary>How far the gun is up, as the body shows it: SoldierVisual.SetAim.</summary>
        public virtual float GunUp => Aimed;
        /// <summary>Who called this one in (a gunship). Never hostile to each other, also in free-for-all.</summary>
        [NonSerialized] public Actor Master;
        /// <summary>The Ghost perk of somebody on another Mac: a recon sweep does not show them. Bots and the player on this Mac have their own ways to say so.</summary>
        [NonSerialized] public bool OffRadar;
        /// <summary>What a bullet finds here. Flesh bleeds and cries out; a machine or a training dummy sparks or splinters.</summary>
        public virtual SurfaceType Skin => SurfaceType.Flesh;

        public event Action<Actor, DamageInfo> Damaged;
        public event Action<Actor, KillInfo> Died;
        /// <summary>The mode's last word on incoming damage, after armour: returns the amount to apply, 0 for none. Used for self-revive.</summary>
        public Func<Actor, DamageInfo, float> DamageFilter;

        readonly Dictionary<Actor, (float dmg, float time)> _contributors = new();

        protected virtual void Awake() => Id = _nextId++;
        protected virtual void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        protected virtual void OnDisable() => All.Remove(this);

        /// <summary>Team.None is hostile to everyone (free-for-all).</summary>
        public bool IsHostileTo(Actor o) => o && o != this && o != Master && this != o.Master && (Team == Team.None || o.Team == Team.None || Team != o.Team);

        public void ResetHealth(float max)
        {
            MaxHealth = max; Health = max; LastDamageTime = -999f; LastAttacker = null; _contributors.Clear();
        }

        /// <summary>Not on the field yet: not alive, without a death. A body that has just been made has full health.</summary>
        public void Absent() => Health = 0f;
        public void Heal(float amount) { if (IsAlive) Health = Mathf.Min(MaxHealth, Health + amount); }

        public void ApplyDamage(in DamageInfo raw)
        {
            if (!IsAlive || Gate != null && !Gate.Decides(this, raw) || Invulnerable) return;
            var info = raw;
            info.Amount = ModifyIncomingDamage(info);
            if (DamageFilter != null) info.Amount = DamageFilter(this, info);
            if (info.Amount <= 0f) return;
            var before = Health;
            Health = Mathf.Max(0f, Health - info.Amount);
            info.Amount = before - Health;
            LastDamageTime = Time.time;
            if (info.Attacker && info.Attacker != this)
            {
                LastAttacker = info.Attacker;
                _contributors.TryGetValue(info.Attacker, out var c);
                _contributors[info.Attacker] = (c.dmg + info.Amount, Time.time);
            }
            var killed = Health <= 0f;
            OnDamaged(info, killed);
            Damaged?.Invoke(this, info);
            GameEvents.RaiseDamaged(new DamageEvent { Victim = this, Info = info, Killed = killed });
            if (killed) Kill(info);
        }

        // ---------------------------------------------------------------- what another Mac has decided
        /// <summary>The host's word on this actor's health. Never kills: death comes with MirrorDeath.</summary>
        public void MirrorHealth(float health, float max) { MaxHealth = max; if (IsAlive) Health = Mathf.Max(0.01f, health); }
        /// <summary>The host has applied this damage: shown, felt and heard here, nothing is decided. info.Amount is what was really lost.</summary>
        public void MirrorDamage(in DamageInfo info, bool killed)
        {
            if (!IsAlive) return; if (!killed) Health = Mathf.Max(0.01f, Health - info.Amount); LastDamageTime = Time.time; if (info.Attacker && info.Attacker != this) LastAttacker = info.Attacker;
            FeelDamage(info, killed);
        }
        /// <summary>Only what is seen, felt and heard of a hit; health stays. A guest shows its own hit at once and hears from the host a moment later what it cost.</summary>
        public void FeelDamage(in DamageInfo info, bool killed) { if (!IsAlive) return; OnDamaged(info, killed); Damaged?.Invoke(this, info); GameEvents.RaiseDamaged(new DamageEvent { Victim = this, Info = info, Killed = killed }); }
        /// <summary>The host says it is dead. Statistics are not touched, they come with the score.</summary>
        public void MirrorDeath(in KillInfo kill) { if (!IsAlive) return; Health = 0f; _contributors.Clear(); OnDeath(kill); Died?.Invoke(this, kill); GameEvents.RaiseKilled(kill); }

        void Kill(in DamageInfo info)
        {
            var kill = new KillInfo { Victim = this, Killer = info.Attacker, Final = info, Time = Time.time };
            var best = 0f;
            foreach (var (a, c) in _contributors)
                if (a && a != info.Attacker && Time.time - c.time < 8f && c.dmg > best) { best = c.dmg; kill.Assister = a; }
            _contributors.Clear();
            Stats.Deaths++; Stats.Streak = 0;
            if (kill.Killer && kill.Killer != this)
            {
                var s = kill.Killer.Stats; s.Kills++; s.Streak++; s.BestStreak = Mathf.Max(s.BestStreak, s.Streak);
                if (kill.Headshot) s.Headshots++;
            }
            if (kill.Assister) kill.Assister.Stats.Assists++;
            OnDeath(kill);
            Died?.Invoke(this, kill);
            GameEvents.RaiseKilled(kill);
        }

        /// <summary>What this hit will cost, as far as this Mac can know without the host. For the kill marker of a guest.</summary>
        public virtual float Foresee(in DamageInfo info) => info.Amount;
        /// <summary>Armour, perks, friendly fire and so on. Return the damage to apply.</summary>
        protected virtual float ModifyIncomingDamage(in DamageInfo info) => info.Amount;
        protected virtual void OnDamaged(in DamageInfo info, bool killed) { }
        protected abstract void OnDeath(in KillInfo kill);

        /// <summary>Nearest living hostile, optionally within range. Cheap enough to call a few times per second.</summary>
        public Actor NearestHostile(float range = float.MaxValue)
        {
            Actor best = null; var d = range * range;
            foreach (var a in All)
            {
                if (!a.IsAlive || !IsHostileTo(a)) continue;
                var s = (a.transform.position - transform.position).sqrMagnitude;
                if (s < d) { d = s; best = a; }
            }
            return best;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { All.Clear(); _nextId = 1; Gate = null; }
    }
}
