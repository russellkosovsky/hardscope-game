using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What a Burster leaves: a burst, then a cloud that slows and burns the player and eats the dead who walk through it. One that takes three of them for the player pays extra.</summary>
    public sealed class ZmGas
    {
        class Cloud { public Vector3 At; public Actor By; public float From, Next; public int Took; public bool Burst; public GameObject Look; public IAudioLoop Sound; }
        readonly ZombiesMode _mode; readonly List<Cloud> _live = new(8); readonly Stack<Cloud> _spare = new(8); readonly List<ZombieActor> _near = new(32);
        public int Clouds => _live.Count;
        public ZmGas(ZombiesMode mode) => _mode = mode;

        /// <summary>For test hands, which see it and walk round it: is this floor in a cloud?</summary>
        public bool Reeks(Vector3 floor) { foreach (var c in _live) if (Mathf.Abs(floor.y + 0.9f - c.At.y) < 1.7f && Flat(floor - c.At) < ZmRules.GasReach + 0.4f) return true; return false; }

        /// <summary>By: who shot him, null if he burst by himself. The harm is done in the next tick, so one Burster can set off another without end.</summary>
        public void Release(Vector3 floor, Actor by) { var c = _spare.Count > 0 ? _spare.Pop() : new Cloud(); (c.At, c.By, c.From, c.Next, c.Took, c.Burst) = (floor + Vector3.up * 0.9f, by, Time.time, 0f, 0, false); _live.Add(c); }

        public void Tick(float now)
        {
            for (var i = _live.Count - 1; i >= 0; i--)
            {
                var c = _live[i]; if (!c.Burst) { c.Burst = true; Burst(c); c.Next = now + 0.5f; continue; }
                if (now > c.From + ZmRules.GasFor) { End(c); _live.RemoveAt(i); continue; }
                if (now < c.Next) continue; c.Next += 0.5f; var reach = Mathf.Lerp(1.8f, ZmRules.GasReach, (now - c.From) / 0.8f); Eat(c, reach, ZmRules.GasOnDead * 0.5f, DamageType.Gas, 0f);
                foreach (var p in _mode.People) if (p.Here && p.Up && In(c, p.Actor.BodyCenter, reach)) { _mode.SlowDown(p, ZmRules.GasSlow, 0.7f); Hurt(c, p, ZmRules.GasDamage * 0.5f, DamageType.Gas); }
            }
        }

        void Burst(Cloud c)
        {
            Services.Audio.PlayAt(WhCues.BursterBurst, c.At); Services.Vfx.Play("zm/burst", c.At, Quaternion.identity); Services.Vfx.Shake(c.At, 0.5f, 12f); c.Look = Services.Vfx.Play("zm/gas", c.At - Vector3.up * 0.9f, Quaternion.identity); c.Sound = Services.Audio.PlayLoop(WhCues.BursterGas, c.At);
            foreach (var p in _mode.People) if (p.Here && p.Up && In(c, p.Actor.BodyCenter, ZmRules.BurstReach)) Hurt(c, p, ZmRules.Burst(Flat(p.Actor.BodyCenter - c.At)), DamageType.Explosion); Eat(c, ZmRules.BurstReach, ZmRules.BurstOnDead, DamageType.Explosion, 130f);
        }

        /// <summary>In healths of an ordinary one of this round, so it stays worth it all night and a Brute or a Detail is not simply gone.</summary>
        void Eat(Cloud c, float reach, float share, DamageType type, float force)
        {
            _near.Clear(); foreach (var z in _mode.Undead.Alive) if (z.IsAlive && In(c, z.BodyCenter, reach)) _near.Add(z); var amount = _mode.Numbers.Health(Mathf.Max(1, _mode.Round)) * share;
            for (var i = ZmBosses.Everybody.Count - 1; i >= 0; i--) if (ZmBosses.Everybody[i] is var boss && In(c, boss.BodyCenter, reach)) { var to = (boss.BodyCenter - c.At).normalized; boss.ApplyDamage(new DamageInfo { Amount = amount, Type = type, Zone = HitZone.Chest, Point = boss.BodyCenter, Direction = to, Normal = -to, Attacker = c.By }); }
            foreach (var z in _near)
            {
                var away = (z.BodyCenter - c.At).normalized; z.ApplyDamage(new DamageInfo { Amount = amount, Type = type, Zone = HitZone.Chest, Point = z.BodyCenter, Direction = away, Normal = -away, Attacker = c.By, Force = force });
                if (!z.IsAlive && _mode.Of(c.By) is { } by && ++c.Took == 3) { _mode.Earn(by, ZmRules.CloudPoints, "Gassed"); _mode.PowerUps.Consider(c.At, ZmRules.CleanDrop); }
            }
        }
        void Hurt(Cloud c, ZmPerson who, float amount, DamageType type) { var hero = who.Actor; var away = (hero.BodyCenter - c.At).normalized; _mode.Harm(who, new DamageInfo { Amount = amount, Type = type, Zone = HitZone.Chest, Point = hero.BodyCenter, Direction = away, Normal = -away, Force = 40f }, type == DamageType.Gas ? ZmHarm.Gas : ZmHarm.Burst); }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }
        /// <summary>It fills a room, but it does not go through walls or floors.</summary>
        static bool In(Cloud c, Vector3 chest, float reach) => Mathf.Abs(chest.y - c.At.y) < 1.7f && Flat(chest - c.At) < reach && !Physics.Linecast(c.At, chest, Layers.SightMask, QueryTriggerInteraction.Ignore);

        void End(Cloud c) { c.Look = null; c.Sound?.Stop(0.6f); c.Sound = null; c.By = null; _spare.Push(c); }
        public void Clear() { foreach (var c in _live) { if (c.Look) c.Look.SetActive(false); End(c); } _live.Clear(); }
    }
}
