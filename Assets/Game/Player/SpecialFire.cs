using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>The two weapons that do not fire bullets: the flamethrower's cone and the chain-lightning pistol.</summary>
    public static class SpecialFire
    {
        const float FlameRange = 9.5f, FlameAngle = 13f, BurnSeconds = 2.6f, ArcRange = 32f, ArcJump = 6.5f; const int ArcTargets = 10;
        struct Burn { public Actor Who, By; public WeaponDef Weapon; public float Left, Next, Damage; public GameObject Fx; }
        static readonly List<Burn> Burning = new(); static readonly List<Actor> Struck = new(); static GameObject _flame; static Transform _nozzle; static IAudioLoop _roar; static bool _streaming; static float _flameLeft;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Forget(default); SceneManager.sceneUnloaded -= Forget; SceneManager.sceneUnloaded += Forget; _flame = null; _nozzle = null; _roar = null; _streaming = false; _flameLeft = 0f; }
        /// <summary>The last ones it struck would keep their whole match in memory.</summary>
        static void Forget(Scene _) { Burning.Clear(); Struck.Clear(); }

        public static void Flame(in Shot shot, PlayerActor by)
        {
            var w = shot.Weapon; _flameLeft = Mathf.Max(0.12f, w.ShotInterval * 1.8f);
            if (!_nozzle) _nozzle = new GameObject("Nozzle").transform;
            if (!_streaming) { _streaming = true; Aim(by); _flame = Services.Vfx.Play("weapon/flame", _nozzle.position, _nozzle.rotation, _nozzle); _roar = Services.Audio.PlayLoop(Cues.ZmFlame, shot.Origin, _nozzle); }
            for (var k = Actor.All.Count - 1; k >= 0; k--)   // backwards: a death may take an actor off the list
            {
                if (k >= Actor.All.Count) continue; var a = Actor.All[k];
                if (!InCone(a, shot.Shooter, shot.Origin, shot.Direction, FlameRange, FlameAngle, out var distance)) continue;
                var damage = w.DamageAt(distance) * shot.DamageMul; Hurt(a, shot, damage, distance, DamageType.Fire); Ignite(a, shot.Shooter, w, damage);
            }
        }

        static void Aim(PlayerActor by) => _nozzle.SetPositionAndRotation(by.GunView.MuzzleWorld(), Quaternion.LookRotation(by.View.Forward));

        static void Ignite(Actor a, Actor by, WeaponDef w, float damage)
        {
            for (var k = 0; k < Burning.Count; k++) if (Burning[k].Who == a) { var b = Burning[k]; b.Left = BurnSeconds; Burning[k] = b; return; }
            if (a.IsAlive) Burning.Add(new Burn { Who = a, By = by, Weapon = w, Left = BurnSeconds, Next = 0.25f, Damage = damage * 0.6f, Fx = Services.Vfx.Play("fire/body", a.BodyCenter, Quaternion.identity, a.transform) });
        }

        /// <summary>Shuts the stream off at once: when it runs dry, when its owner dies, and when the player leaves with the scene.</summary>
        public static void Stop()
        {
            if (!_streaming) return;
            _streaming = false; _roar?.Stop(); _roar = null; if (_flame) _flame.SetActive(false); _flame = null;
        }

        /// <summary>Called once a frame by the player, dead or alive: the stream needs its owner, what burns does not.</summary>
        public static void Tick(PlayerActor by, float dt)
        {
            if (_streaming)
            {
                _flameLeft -= dt; if (_flameLeft <= 0f || !by.IsAlive || !_nozzle) Stop(); else { Aim(by); Haptics.Hold(RumbleLane.Weapon, by.CurrentUpgraded ? 0.6f : 0.45f); }
            }
            for (var k = Burning.Count - 1; k >= 0; k--)
            {
                var b = Burning[k]; b.Left -= dt; b.Next -= dt;
                if (b.Next <= 0f && b.Who && b.Who.IsAlive) { b.Next += 0.25f; b.Who.ApplyDamage(new DamageInfo { Amount = b.Damage, Type = DamageType.Fire, Zone = HitZone.Chest, Point = b.Who.BodyCenter, Direction = Vector3.up, Normal = Vector3.up, Attacker = b.By, Weapon = b.Weapon, ShotId = Ballistics.NextShotId() }); }
                if (b.Left <= 0f || !b.Who || !b.Who.IsAlive) { if (b.Fx) b.Fx.SetActive(false); Burning.RemoveAt(k); } else Burning[k] = b;
            }
        }

        public static void Arc(in Shot shot)
        {
            Struck.Clear(); Actor first = null; var best = 0f;
            foreach (var a in Actor.All) if (InCone(a, shot.Shooter, shot.Origin, shot.Direction, ArcRange, 7f, out var d)) { var score = Vector3.Dot((a.BodyCenter - shot.Origin).normalized, shot.Direction) - d * 0.0005f; if (score > best) { best = score; first = a; } }
            if (!first)
            {
                var end = Physics.Raycast(shot.Origin, shot.Direction, out var wall, ArcRange, Layers.BulletMask, QueryTriggerInteraction.Ignore) ? wall.point : shot.Origin + shot.Direction * ArcRange; Bolt(Clear(shot, end), end); if (wall.collider) Services.Vfx.Impact(Surface.Of(wall.collider), wall.point, wall.normal, shot.Direction); return;
            }
            var from = Clear(shot, first.BodyCenter); var damage = shot.Weapon.DamageAt(0f) * shot.DamageMul; var now = first; var limit = Random.Range(4, ArcTargets + 1); Services.Audio.PlayAt(Cues.ZmArc, first.BodyCenter);
            while (now && Struck.Count < limit)
            {
                Struck.Add(now); var at = now.BodyCenter; Bolt(from, at); Services.Vfx.Play("zm/arc_hit", at, Quaternion.identity); Hurt(now, shot, damage, Vector3.Distance(shot.Origin, at), DamageType.Electric); from = at; damage *= Tempering.ArcHands;
                now = null; var near = ArcJump * ArcJump; foreach (var a in Actor.All) { if (!a.IsAlive || Struck.Contains(a) || !shot.Shooter.IsHostileTo(a)) continue; var d = (a.BodyCenter - at).sqrMagnitude; if (d < near && !Physics.Linecast(at, a.BodyCenter, Layers.SightMask, QueryTriggerInteraction.Ignore)) { near = d; now = a; } }
            }
        }

        /// <summary>Starts the first bolt a little way out: seen end-on from the eye it would white out the screen.</summary>
        static Vector3 Clear(in Shot shot, Vector3 to) => Vector3.MoveTowards(shot.VisualOrigin, to, Mathf.Min(1.1f, Vector3.Distance(shot.VisualOrigin, to) * 0.4f)) - Vector3.up * 0.05f;

        /// <summary>The effect grows with its length, so a long bolt is laid as short ones end to end.</summary>
        static void Bolt(Vector3 from, Vector3 to)
        {
            var d = to - from; var length = d.magnitude; if (length < 0.1f) return;
            var n = Mathf.CeilToInt(length / 5f); var turn = Quaternion.LookRotation(d); for (var k = 0; k < n; k++) Services.Vfx.Play("weapon/arc", from + d * ((float)k / n), turn, null, length / n);
        }

        static bool InCone(Actor a, Actor by, Vector3 from, Vector3 dir, float range, float angle, out float distance)
        {
            var to = a.BodyCenter - from; distance = to.magnitude; if (!a.IsAlive || !by.IsHostileTo(a) || distance > range) return false;
            // Wider up close, where a body fills more of the view.
            return Vector3.Angle(to, dir) <= angle + Mathf.Atan2(0.45f, distance) * Mathf.Rad2Deg && !Physics.Linecast(from, a.BodyCenter, Layers.SightMask, QueryTriggerInteraction.Ignore);
        }

        static void Hurt(Actor a, in Shot shot, float damage, float distance, DamageType type) => a.ApplyDamage(new DamageInfo { Amount = damage, Type = type, Zone = HitZone.Chest, Point = a.BodyCenter, Direction = shot.Direction, Normal = -shot.Direction, Attacker = shot.Shooter, Weapon = shot.Weapon, Flags = shot.Flags, Distance = distance, ShotId = shot.ShotId, Force = 45f });
    }
}
