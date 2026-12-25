using UnityEngine;

namespace Hardscope
{
    /// <summary>Sounds nobody has to ask for: bullets passing the player's head, hits on bodies, and soldiers in pain.</summary>
    public class SoundDirector : MonoBehaviour
    {
        const float NearMiss = 3.5f; AudioService _a; SoundCue _whiz, _crack, _body, _head, _soldierHurt, _soldierDeath;

        void Start()
        {
            _a = AudioService.Instance; var b = SoundBank.Instance; _whiz = b.Find(Cues.BulletWhiz); _crack = b.Find(Cues.BulletCrack); _body = b.Find(Cues.BodyHit); _head = b.Find(Cues.HeadshotCrunch); _soldierHurt = b.Find("voice/soldier_hurt"); _soldierDeath = b.Find("voice/soldier_death");
            GameEvents.ShotFired += OnShot; GameEvents.ActorDamaged += OnDamaged;
        }
        void OnDestroy() { GameEvents.ShotFired -= OnShot; GameEvents.ActorDamaged -= OnDamaged; }

        void OnShot(ShotEvent e)
        {
            if (!e.Weapon || e.Shooter && e.Shooter == Local.Actor || !Local.View || e.Weapon.weaponClass is WeaponClass.Melee or WeaponClass.Launcher or WeaponClass.Special) return;
            var ear = _a.Ear.position; var along = Vector3.Dot(ear - e.Origin, e.Direction); if (along < 4f || along > e.Weapon.maxRange) return;
            var closest = e.Origin + e.Direction * along; var miss = Vector3.Distance(closest, ear); if (miss > NearMiss || Physics.Linecast(e.Origin, closest, Layers.SightMask, QueryTriggerInteraction.Ignore)) return;
            // Heard just past the head, on the side it went by.
            var at = closest + e.Direction * 1.2f; var level = Mathf.Lerp(1f, 0.35f, miss / NearMiss); var fast = e.Weapon.weaponClass is WeaponClass.Sniper or WeaponClass.AssaultRifle or WeaponClass.Lmg;
            if (fast) _a.Play(_crack, at, level * (e.Weapon.IsSniper ? 1f : 0.75f)); _a.Play(_whiz, at, level, fast ? 1f : 0.85f);
        }

        void OnDamaged(DamageEvent e)
        {
            if (!e.Victim || e.Victim.Skin != SurfaceType.Flesh) return; var bullet = e.Info.Type is DamageType.Bullet or DamageType.Melee; var at = e.Info.Point;
            if (e.Victim == Local.Actor) return;   // the player module plays its own pain
            if (bullet) { _a.Play(_body, at); if (e.Info.Zone == HitZone.Head) _a.Play(_head, at); }
            if (!e.Victim.IsUndead) _a.Play(e.Killed ? _soldierDeath : _soldierHurt, e.Victim.EyePosition, 1f, 0.94f + e.Victim.Id % 7 * 0.02f);
        }
    }
}
