using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Grenades and launcher rounds for everyone, pooled.</summary>
    public sealed class ThrowableService : IThrowables
    {
        public const float ThrowSpeed = 21f, Gravity = 16f;
        static readonly Dictionary<GameObject, Stack<Projectile>> Pools = new(); static Transform _root; static GameObject _plain;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install() { Pools.Clear(); Others.Clear(); _root = null; Throwables.Current = new ThrowableService(); }

        public void Throw(Actor by, LethalType type, Vector3 from, Vector3 velocity, float fuse = -1f)
        {
            if (type == LethalType.None) return; var sticky = type == LethalType.Sticky;
            Leave(new ThrowEvent { Kind = sticky ? ThrowKind.Sticky : ThrowKind.Frag, Weapon = WeaponCatalog.Get(type), By = by, From = from, Velocity = velocity, Fuse = fuse < 0f ? sticky ? 6f : 3.5f : fuse, DamageMul = 1f });
        }

        public void Throw(Actor by, TacticalType type, Vector3 from, Vector3 velocity, float fuse = -1f)
        {
            if (type == TacticalType.None) return; var smoke = type == TacticalType.Smoke;
            Leave(new ThrowEvent { Kind = smoke ? ThrowKind.Smoke : ThrowKind.Flash, Weapon = WeaponCatalog.Get(type), By = by, From = from, Velocity = velocity, Fuse = fuse < 0f ? smoke ? 1.2f : 1.4f : fuse, DamageMul = 1f });
        }

        public static void Launch(in Shot shot, Vector3 carry)
        {
            Leave(new ThrowEvent { Kind = ThrowKind.Round, Weapon = shot.Weapon, By = shot.Shooter, From = shot.Origin + shot.Direction * 0.5f, Velocity = shot.Direction * shot.Weapon.projectileSpeed + carry * 0.3f, Fuse = 8f, DamageMul = shot.DamageMul, Flags = shot.Flags });
        }
        static void Leave(in ThrowEvent t) => Body(t).Launch(t, false, 0f);

        // ---- with other people playing
        /// <summary>What others have thrown and is still under way.</summary>
        static readonly Dictionary<int, Projectile> Others = new();
        public void Show(in ThrowEvent t, float age) { if (t.Kind == ThrowKind.Round && !t.Weapon || Others.ContainsKey(t.Number)) return; var p = Body(t); Others[t.Number] = p; p.Launch(t, true, age); }
        public bool GoOff(int number, Vector3 at) { if (!Others.TryGetValue(number, out var p) || !p) return false; p.GoOffAt(at); return true; }
        public void Stick(int number, Transform to, Vector3 at) { if (Others.TryGetValue(number, out var p) && p) p.StickTo(to, at); }
        internal static void Over(int number) => Others.Remove(number);

        public bool Solve(Vector3 from, Vector3 target, bool high, out Vector3 velocity)
        {
            var d = target - from; var flat = Curve.Flat(d); var x = flat.magnitude; const float v2 = ThrowSpeed * ThrowSpeed; velocity = d.normalized * ThrowSpeed; if (x < 0.5f) return true;
            var root = v2 * v2 - Gravity * (Gravity * x * x + 2f * d.y * v2); if (root < 0f) return false;
            var tan = (v2 + (high ? 1f : -1f) * Mathf.Sqrt(root)) / (Gravity * x); velocity = (flat / x + Vector3.up * tan).normalized * ThrowSpeed; return true;
        }

        static Projectile Body(in ThrowEvent t)
        {
            if (!_root) { _root = new GameObject("Projectiles").transform; Pools.Clear(); Others.Clear(); }
            var def = t.Weapon; var model = def && def.worldPrefab && t.Kind != ThrowKind.Round ? def.worldPrefab : Plain(); if (!Pools.TryGetValue(model, out var free)) Pools[model] = free = new Stack<Projectile>();
            Projectile p = null; while (free.Count > 0 && !p) p = free.Pop();
            if (!p)
            {
                var g = Object.Instantiate(model, _root); g.SetActive(true); foreach (var c in g.GetComponentsInChildren<Collider>()) Object.Destroy(c); foreach (var b in g.GetComponentsInChildren<Rigidbody>()) Object.Destroy(b); foreach (var part in g.GetComponentsInChildren<Transform>()) part.gameObject.layer = Layers.Projectile;
                p = g.AddComponent<Projectile>(); p.Pool = free;
            }
            return p;
        }

        /// <summary>A small steel body for launcher rounds and for anything whose model is missing.</summary>
        static GameObject Plain()
        {
            if (_plain) return _plain;
            _plain = GameObject.CreatePrimitive(PrimitiveType.Capsule); Object.DestroyImmediate(_plain.GetComponent<Collider>()); _plain.name = "Round"; _plain.transform.localScale = new Vector3(0.045f, 0.045f, 0.045f); _plain.SetActive(false); Object.DontDestroyOnLoad(_plain);
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.16f, 0.18f, 0.13f) }; m.SetFloat("_Metallic", 0.5f); m.SetFloat("_Smoothness", 0.4f); _plain.GetComponent<Renderer>().sharedMaterial = m; return _plain;
        }

        /// <summary>One that never left the hand. The others see it go off there too.</summary>
        public static void InHand(Actor by, LethalType type, Vector3 at)
        {
            if (Throwables.Link is { } link) link.WentOff(link.Left(new ThrowEvent { Kind = type == LethalType.Sticky ? ThrowKind.Sticky : ThrowKind.Frag, Weapon = WeaponCatalog.Get(type), By = by, From = at, Fuse = 0f, DamageMul = 1f }), at); Detonate(by, type, at);
        }

        /// <summary>Goes off here and now.</summary>
        public static void Detonate(Actor by, LethalType type, Vector3 at)
        {
            var def = WeaponCatalog.Get(type); var sticky = type == LethalType.Sticky; Boom(by, def, at, def && def.blastRadius > 0f ? def.blastRadius : sticky ? 5.5f : 7f, def && def.blastDamage > 0f ? def.blastDamage : 165f, 0, sticky ? "explosion/sticky" : "explosion/frag");
        }

        public static void Boom(Actor by, WeaponDef def, Vector3 at, float radius, float damage, ShotFlags flags, string fx)
        {
            Ballistics.Explode(at, radius, damage, by, def, flags, fx); Services.Vfx.Shake(at, 1f, radius * 4f); Services.Audio.PlayAt(Cues.ExplosionNear, at); Services.Audio.PlayAt(Cues.ExplosionFar, at);
        }

        public static void Flashbang(Actor by, Vector3 at)
        {
            const float radius = 16f; Services.Vfx.Play("grenade/flash", at, Quaternion.identity); Services.Audio.PlayAt(Cues.FlashBang, at); GameEvents.RaiseNoise(new NoiseEvent { Position = at, Radius = 60f, Source = by }); Throwables.RaiseFlashed(at, radius, by);
            var me = Local.Player; if (me == null || !me.Actor || !me.Actor.IsAlive) return;
            var eye = me.Actor.EyePosition; var d = Vector3.Distance(eye, at); if (d > radius || Physics.Linecast(eye, at + Vector3.up * 0.1f, Layers.SightMask, QueryTriggerInteraction.Ignore)) return;
            var facing = Mathf.InverseLerp(-0.6f, 0.6f, Vector3.Dot(me.Actor.AimDirection, (at - eye) / Mathf.Max(0.1f, d))); var strength = Mathf.Lerp(1f, 0.35f, d / radius) * Mathf.Lerp(0.3f, 1f, facing); me.Flash(strength, 3.6f * strength);
        }

        public static void Smoke(Actor by, Vector3 at) { Services.Vfx.Play("grenade/smoke", at, Quaternion.identity); Services.Audio.PlayAt(Cues.SmokePop, at); }
    }
}
