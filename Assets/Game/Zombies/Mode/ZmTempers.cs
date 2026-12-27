using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// What the effects of the second forging do to the dead (Tempering has the guns). Each is good for something else: fire for a crowd one cannot stay to finish, lightning to hold a crowd, frost to get away from one, burst for a crowd that stands close.
    /// Strengths are shares of what the gun itself does in a second (Might), so a slow rifle gets as much out of one as a fast one. Hits are only noted here and worked off once a frame: no physics, a few distances to at most 24 bodies.
    /// </summary>
    public sealed class ZmTempers
    {
        /// <summary>Fire: seconds it burns, its whole damage, and to how many within these metres somebody who falls burning passes it.</summary>
        public const float BurnFor = 5f, BurnShare = 0.4f, PassReach = 2f; public const int PassTo = 2;
        /// <summary>Lightning: seconds between two strikes, to how many, how far each jump goes, damage of each.</summary>
        public const float JumpEvery = 0.7f, JumpReach = 5.5f, JumpShare = 0.18f; public const int JumpTo = 3;
        /// <summary>Frost: how fast they still are and for how long; who falls frozen shatters and chills those around him.</summary>
        public const float ChillPace = 0.45f, ChillFor = 2.5f, ShatterEvery = 0.2f, ShatterReach = 2.6f, ShatterShare = 0.12f;
        /// <summary>Burst: who falls takes along those around him.</summary>
        public const float BurstEvery = 0.25f, BurstReach = 2.6f, BurstShare = 0.3f;
        /// <summary>No effect counts more than a gun of so many healths of the round a second.</summary>
        public const float MightCap = 3f;
        const float Beat = 0.5f;

        struct Hit { public Actor Who; public ZmPerson By; public WeaponDef Gun; public Vector3 At; public bool Killed; }
        struct Fire { public Actor Who; public ZmPerson By; public WeaponDef Gun; public float Until, Next, Each; public Vector3 At; }
        readonly ZombiesMode _mode; readonly List<Hit> _hits = new(32); readonly List<Fire> _fires = new(32); readonly List<ZombieActor> _near = new(32); float _nextJump, _nextShatter, _nextBurst, _nextSound, _nextBoss;
        /// <summary>For tests: strikes so far, by effect.</summary>
        public readonly int[] Struck = new int[5]; public int Burning => _fires.Count;

        public ZmTempers(ZombiesMode mode) { _mode = mode; GameEvents.ActorDamaged += Note; }
        public void Close() { GameEvents.ActorDamaged -= Note; _hits.Clear(); _fires.Clear(); }

        /// <summary>The next effect, never the one it has. Every other one is as likely.</summary>
        public static Temper Draw(Temper now) { var t = (Temper)Random.Range(1, now == Temper.None ? 5 : 4); return now != Temper.None && t >= now ? t + 1 : t; }

        /// <summary>Damage a second to one of the dead, body hits, reloading included, as it comes out of the Forge so far.</summary>
        public static float Might(WeaponDef w, float against)
        {
            var one = (w.blastDamage > 0f ? w.blastDamage : w.DamageAt(0f) * Mathf.Max(1, w.pellets)) * against * w.forgeDamageMul; var n = Mathf.Max(1, Mathf.RoundToInt(w.magSize * w.forgeMagMul));
            var reload = w.shellReload ? w.shellStartTime + n * w.shellLoopTime + w.shellEndTime : w.reloadEmptyTime; return one * n / (n * w.ShotInterval + reload);
        }
        float Share(WeaponDef gun, float share, ZmPerson by) => share * Mathf.Min(Might(gun, _mode.Against(gun, by)), MightCap * _mode.Numbers.Health(Mathf.Max(1, _mode.Round)));

        void Note(DamageEvent e)
        {
            var d = e.Info; if (!d.Weapon || d.Weapon.temper == Temper.None || (d.Flags & ShotFlags.Temper) != 0 || d.Type == DamageType.Melee || !e.Victim.IsUndead || _mode.Of(d.Attacker) is not { } by) return;
            for (var i = 0; i < _hits.Count; i++) if (_hits[i].Who == e.Victim) { if (e.Killed) { var h = _hits[i]; h.Killed = true; _hits[i] = h; } return; }      // pellets
            _hits.Add(new Hit { Who = e.Victim, By = by, Gun = d.Weapon, At = e.Victim.BodyCenter, Killed = e.Killed });
        }

        public void Tick(float now)
        {
            for (var i = 0; i < _hits.Count; i++) Strike(_hits[i], now); _hits.Clear();
            for (var i = _fires.Count - 1; i >= 0; i--)
            {
                var f = _fires[i]; if (!f.Who || !f.Who.IsAlive || !f.Who.gameObject.activeInHierarchy) { _fires.RemoveAt(i); if (f.Who) Pass(f, now); continue; }
                f.At = f.Who.BodyCenter; if (now >= f.Next) { f.Next += Beat; Harm(f.By, f.Who, f.Each, DamageType.Fire, Vector3.up); }
                // Whoever fell of this very beat is seen to in the next frame.
                if (now >= f.Until && f.Who.IsAlive) _fires.RemoveAt(i); else _fires[i] = f;
            }
        }

        void Strike(in Hit h, float now)
        {
            var z = h.Who as ZombieActor; if (!z && !(h.Who is ZmBoss)) return;
            switch (h.Gun.temper)
            {
                case Temper.Fire: if (h.Killed) { if (!Burns(h.Who)) Pass(new Fire { By = h.By, Gun = h.Gun, At = h.At, Each = Share(h.Gun, BurnShare, h.By) * Beat / BurnFor }, now); break; } Light(h.By, h.Who, h.Gun, Share(h.Gun, BurnShare, h.By) * Beat / BurnFor, now); break;
                case Temper.Lightning: if (now < _nextJump) break; _nextJump = now + JumpEvery; if (!z) { Shock(h.By, h.Who, h.At, 1f); break; } Jump(h, now); break;
                case Temper.Frost: Freeze(z, h, now); break;
                case Temper.Burst: if (!z) { if (now >= _nextBoss) { _nextBoss = now + Beat; Boom(h.At, 0.6f, now); Harm(h.By, h.Who, 1f, DamageType.Explosion, Vector3.up); } } else if (h.Killed && now >= _nextBurst) { _nextBurst = now + BurstEvery; Boom(h.At, 1f, now); Around(h.At, BurstReach, 99, z); foreach (var o in _near) Harm(h.By, o, Share(h.Gun, BurstShare, h.By), DamageType.Explosion, (o.BodyCenter - h.At).normalized); } break;
            }
        }

        // ---- fire

        void Light(ZmPerson by, Actor who, WeaponDef gun, float each, float now)
        {
            for (var i = 0; i < _fires.Count; i++) if (_fires[i].Who == who) { var f = _fires[i]; f.Until = now + BurnFor; f.Each = each; f.By = by; _fires[i] = f; return; }
            _fires.Add(new Fire { Who = who, By = by, Gun = gun, Until = now + BurnFor, Next = now, Each = each, At = who.BodyCenter }); Struck[1]++; Sound(WhCues.ShotFire, who.BodyCenter, now);
        }
        void Pass(in Fire f, float now)
        {
            Around(f.At, PassReach, PassTo, null, true); foreach (var o in _near) Light(f.By, o, f.Gun, f.Each, now);
        }
        bool Burns(Actor a) { foreach (var f in _fires) if (f.Who == a) return true; return false; }

        // ---- lightning

        void Jump(in Hit h, float now)
        {
            var from = h.At; Around(from, JumpReach, JumpTo, h.Who as ZombieActor); if (_near.Count == 0) return; Struck[2]++; Sound(WhCues.ShotLightning, from, now); var each = Share(h.Gun, JumpShare, h.By);
            foreach (var o in _near) { Shock(h.By, o, from, each); from = o.BodyCenter; }
        }
        void Shock(ZmPerson by, Actor who, Vector3 from, float damage)
        {
            var at = who.BodyCenter; var way = at - from; if (way.magnitude > 0.3f) Services.Vfx.Play("weapon/arc", from, Quaternion.LookRotation(way), null, way.magnitude); Services.Vfx.Play("zm/arc_hit", at, Quaternion.identity); Harm(by, who, damage, DamageType.Electric, way.sqrMagnitude > 0.01f ? way.normalized : Vector3.up);
        }

        // ---- frost

        void Freeze(ZombieActor z, in Hit h, float now)
        {
            if (!z) return; if (!h.Killed) { if (!z.Chilled) { Struck[3]++; Services.Vfx.Play("zm/frost", h.At, Quaternion.identity); Sound(WhCues.ShotFrost, h.At, now); } z.Chill(ChillFor); return; }
            if (now < _nextShatter) return; _nextShatter = now + ShatterEvery; Services.Vfx.Play("zm/frost_break", h.At, Quaternion.identity); Services.Audio.PlayAt(WhCues.FrostBreak, h.At); Around(h.At, ShatterReach, 99, z); var each = Share(h.Gun, ShatterShare, h.By); foreach (var o in _near) { o.Chill(ChillFor); Harm(h.By, o, each, DamageType.Gas, (o.BodyCenter - h.At).normalized); }
        }

        // ---- burst

        void Boom(Vector3 at, float size, float now) { Struck[4]++; Services.Vfx.Play("zm/temper_burst", at, Quaternion.identity, null, size); Services.Vfx.Shake(at, 0.16f * size, 9f); Sound(WhCues.ShotBurst, at, now); }

        // ----

        /// <summary>The nearest of the dead around a place, at most so many, whom nothing solid hides from it.</summary>
        void Around(Vector3 at, float reach, int most, ZombieActor but, bool cold = false)
        {
            _near.Clear(); foreach (var z in _mode.Undead.Alive) if (z != but && z.IsAlive && z.Inside && (z.BodyCenter - at).sqrMagnitude < reach * reach && !(cold && Burns(z))) _near.Add(z);
            if (_near.Count > most) { _from = at; _near.Sort(ByDistance); _near.RemoveRange(most, _near.Count - most); }
            for (var i = _near.Count - 1; i >= 0; i--) if (Physics.Linecast(at, _near[i].BodyCenter, Layers.SightMask, QueryTriggerInteraction.Ignore)) _near.RemoveAt(i);
        }
        static Vector3 _from; static readonly System.Comparison<ZombieActor> ByDistance = (a, b) => (a.BodyCenter - _from).sqrMagnitude.CompareTo((b.BodyCenter - _from).sqrMagnitude);
        void Harm(ZmPerson by, Actor who, float amount, DamageType type, Vector3 way) => who.ApplyDamage(new DamageInfo { Amount = amount, Type = type, Zone = HitZone.Chest, Point = who.BodyCenter, Direction = way, Normal = -way, Attacker = by.Actor, Flags = ShotFlags.Temper, ShotId = Ballistics.NextShotId(), Force = type == DamageType.Explosion ? 90f : 30f });
        /// <summary>At most about five a second.</summary>
        void Sound(string cue, Vector3 at, float now) { if (now < _nextSound) return; _nextSound = now + 0.2f; Services.Audio.PlayAt(cue, at); }
    }
}
