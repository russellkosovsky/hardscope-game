using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Audio by cue id. Ids are listed in Cues. A missing cue logs once and stays silent, so gameplay never waits for sound.</summary>
    public interface IAudioService
    {
        void PlayAt(string cue, Vector3 position, float volume = 1f, float pitch = 1f, Transform follow = null);
        void Play2D(string cue, float volume = 1f, float pitch = 1f);
        /// <summary>Returns a handle; call Stop on it. Follows the transform if given.</summary>
        IAudioLoop PlayLoop(string cue, Vector3 position, Transform follow = null, float volume = 1f);
        /// <summary>Gunshot with layers, distance filtering, tail and occlusion.</summary>
        void PlayShot(WeaponDef weapon, Vector3 position, bool firstPerson, bool suppressed = false, bool upgraded = false);
        void PlayFootstep(SurfaceType surface, Vector3 position, float loudness, bool firstPerson);
        void PlayImpact(SurfaceType surface, Vector3 position);
        void PlayMusic(string cue, float fade = 1.5f);
        /// <summary>0 = normal, 1 = muffled (near death, flashbang).</summary>
        void SetMuffle(float amount);
        /// <summary>Everything but the interface is gone for so many seconds, and back at once: the breath before a blast.</summary>
        void Hush(float seconds) { }
    }
    public interface IAudioLoop { void Stop(float fade = 0.15f); void Set(float volume, float pitch); }

    public interface IVfxService
    {
        void MuzzleFlash(Transform muzzle, WeaponDef weapon, bool firstPerson, bool upgraded = false);
        void Tracer(Vector3 from, Vector3 to, WeaponDef weapon);
        void Impact(SurfaceType surface, Vector3 point, Vector3 normal, Vector3 direction, float scale = 1f, Transform attach = null);
        /// <summary>The dust and chips of an impact without the bullet's mark: for things that land, break or are hung up.</summary>
        void Dust(SurfaceType surface, Vector3 point, Vector3 normal, float scale = 1f);
        void Blood(Vector3 point, Vector3 normal, Vector3 direction, HitZone zone, bool fatal, Transform attach = null);
        /// <summary>A blade or a butt: a little blood where it went in and a few drops to the ground. No mist, nothing on the walls.</summary>
        void Stab(Vector3 point, Vector3 normal);
        void Explosion(Vector3 point, float radius, string id = "explosion/frag");
        void Shell(Transform port, WeaponDef weapon, Vector3 inheritVelocity, bool firstPerson);
        /// <summary>
        /// Named effect. Returns the instance (pooled, returned by itself) or null if unknown. Looping ones (marked *) run until you deactivate the instance.
        /// grenade/flash, grenade/smoke (8 s, also blocks bot sight). fire/small*, fire/large*, fire/body* (parent it), weapon/flame* (parent to the muzzle), weapon/arc (scale = length, +Z along the bolt).
        /// zm/rise, zm/board, zm/box_light*, zm/box_light_house*, zm/box_ready, zm/engine_smoke, zm/vault_dust (at a ceiling), zm/perk_buy, zm/power_on, zm/powerup_grab, zm/nuke_breath and SmallBomb.Breath seconds later zm/nuke (on the floor under the player), zm/ash (parent it to the trunk, +Z along the body), zm/forge, zm/trap*, zm/hound_spawn, zm/gib, zm/eyes* (parent to the head), zm/arc_hit, zm/fire. The Burster: zm/burst, zm/gas (on the floor, 5 s and it thins out by itself).
        /// Bosses (FxBuilder.Bosses): boss/soot, earth, embers_in (they step out of it), vanish, fall, glint, tray_hit, bell, wine*, drinks, slam, root_stirs, root_breaks, coat* (on the chest), coat_hit, steam, douse, slash, brand*, brand_mark, brand_ground*, ember_wave.
        /// mp/mortar_marker, mp/heli_smoke*, mp/flag*. Explosion ids: explosion/frag, sticky, launcher, mortar, heli. The killstreak: explosion/nuke (origin 900 m from the eye, +Z towards it; brings light, look, cloud and shock wave) and Bomb.Arrives seconds later explosion/nuke_wave (at the eye, +Z the way it blows).
        /// </summary>
        GameObject Play(string id, Vector3 position, Quaternion rotation, Transform parent = null, float scale = 1f);
        /// <summary>Makes so many copies of a named effect while the map loads, so that none has to be made in the middle of a fight.</summary>
        void Prepare(string id, int count) { }
        /// <summary>Camera shake from a point in the world; strength 1 is a close grenade.</summary>
        void Shake(Vector3 source, float strength, float radius = 25f);
    }

    public static class Services
    {
        public static IAudioService Audio = new SilentAudio();
        public static IVfxService Vfx = new NoVfx();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Audio = new SilentAudio(); Vfx = new NoVfx(); }
        /// <summary>For tests that only count: from now on nobody hears or sees anything.</summary>
        public static void Mute() { if (Audio is MonoBehaviour a) a.enabled = false; if (Vfx is MonoBehaviour v) v.enabled = false; Reset(); }

        class SilentAudio : IAudioService, IAudioLoop
        {
            public void PlayAt(string c, Vector3 p, float v, float pi, Transform f) { }
            public void Play2D(string c, float v, float p) { }
            public IAudioLoop PlayLoop(string c, Vector3 p, Transform f, float v) => this;
            public void PlayShot(WeaponDef w, Vector3 p, bool f, bool s, bool u) { }
            public void PlayFootstep(SurfaceType s, Vector3 p, float l, bool f) { }
            public void PlayImpact(SurfaceType s, Vector3 p) { }
            public void PlayMusic(string c, float f) { }
            public void SetMuffle(float a) { }
            public void Stop(float f) { }
            public void Set(float v, float p) { }
        }
        class NoVfx : IVfxService
        {
            public void MuzzleFlash(Transform m, WeaponDef w, bool f, bool u) { }
            public void Tracer(Vector3 a, Vector3 b, WeaponDef w) { }
            public void Impact(SurfaceType s, Vector3 p, Vector3 n, Vector3 d, float sc, Transform a) { }
            public void Dust(SurfaceType s, Vector3 p, Vector3 n, float sc) { }
            public void Blood(Vector3 p, Vector3 n, Vector3 d, HitZone z, bool f, Transform a) { }
            public void Stab(Vector3 p, Vector3 n) { }
            public void Explosion(Vector3 p, float r, string i) { }
            public void Shell(Transform p, WeaponDef w, Vector3 v, bool f) { }
            public GameObject Play(string i, Vector3 p, Quaternion r, Transform t, float s) => null;
            public void Shake(Vector3 s, float a, float r) { }
        }
    }

    /// <summary>The killstreak's bomb. Arrives: seconds from its flash until the shock wave is at the eye, and with it the sound.</summary>
    public static class Bomb { public const float Arrives = 3.7f; }

    /// <summary>The Nuke of Zombies: one clock for the mode, the effect and the hand. Seconds count from the moment it is taken.</summary>
    public static class SmallBomb
    {
        /// <summary>The silence between the click and the flash.</summary>
        public const float Breath = 0.34f;
        /// <summary>How many metres the wave has come. It gains speed on its way, so that those nearby are caught one after the other and everybody within 26 m inside a second.</summary>
        public static float Radius(float t) { t -= Breath; return t <= 0f ? 0f : 0.5f + 9f * t + 17f * t * t; }
    }

    /// <summary>Audio cue ids. Weapon cues are built from WeaponDef.audioId: weapon/{id}/{fire|reload|reload_empty|magout|magin|bolt|draw|dry}, and any moment a clip names (boltback, tap, belt...).</summary>
    public static class Cues
    {
        public const string
            HitMarker = "ui/hit", HitMarkerHead = "ui/hit_head", HitMarkerKill = "ui/kill", Medal = "ui/medal", UiHover = "ui/hover", UiClick = "ui/click", UiBack = "ui/back", UiConfirm = "ui/confirm", UiDeny = "ui/deny",
            Countdown = "ui/countdown", MatchStart = "ui/match_start", Victory = "music/victory", Defeat = "music/defeat", MenuMusic = "music/menu", StreakReady = "ui/streak",
            AdsIn = "player/ads_in", AdsOut = "player/ads_out", ScopeIn = "player/scope_in", Slide = "player/slide", Jump = "player/jump", Land = "player/land", Mantle = "player/mantle", Melee = "player/melee", MeleeHit = "player/melee_hit",
            Hurt = "player/hurt", Heartbeat = "player/heartbeat", Death = "player/death", HeadshotCrunch = "impact/headshot", BodyHit = "impact/body", BulletWhiz = "bullet/whiz", BulletCrack = "bullet/crack",
            GrenadeThrow = "grenade/throw", GrenadeBounce = "grenade/bounce", GrenadePin = "grenade/pin", ExplosionNear = "explosion/near", ExplosionFar = "explosion/far", FlashBang = "explosion/flash", SmokePop = "explosion/smoke", Tinnitus = "player/tinnitus",
            ShellDrop = "impact/shell", ShellDropShotgun = "impact/shell_shotgun", FireLoop = "amb/fire", SteamLoop = "amb/steam", Thunder = "amb/thunder", ThunderFar = "amb/thunder_far",
            StreakUav = "streak/uav", StreakMortar = "streak/mortar_incoming", StreakHeliLoop = "streak/heli_loop", StreakHeliGun = "streak/heli_gun", StreakNuke = "streak/nuke_siren", StreakNukeBlast = "streak/nuke_blast", CaptureTick = "mode/capture_tick", FlagTaken = "mode/flag_taken", FlagLost = "mode/flag_lost",
            ZmRoundStart = "zm/round_start", ZmRoundEnd = "zm/round_end", ZmGameOver = "zm/game_over", ZmHoundRound = "zm/hound_round", ZmIdle = "zm/idle", ZmChase = "zm/chase", ZmAttack = "zm/attack", ZmPain = "zm/pain", ZmDeath = "zm/death", ZmBruteRoar = "zm/brute_roar", ZmBruteStep = "zm/brute_step", ZmHound = "zm/hound",
            ZmBoardBreak = "zm/board_break", ZmBoardFix = "zm/board_fix", ZmDoor = "zm/door", ZmDebris = "zm/debris", ZmPurchase = "zm/purchase", ZmPowerOn = "zm/power_on", ZmPowerHum = "zm/power_hum", ZmRelay = "zm/relay", ZmNeon = "zm/neon", ZmPerkDrink = "zm/perk_drink", ZmBottleOut = "zm/bottle_out", ZmBottleOpen = "zm/bottle_open", ZmGulp = "zm/gulp", ZmBottleBreak = "zm/bottle_break", ZmPerkJingle = "zm/perk_idle", ZmBoxOpen = "zm/box_open", ZmBoxSpin = "zm/box_spin", ZmBoxReady = "zm/box_ready", ZmBoxLeave = "zm/box_leave", ZmForge = "zm/forge", ZmForgeReady = "zm/forge_ready",
            ZmPowerUpSpawn = "zm/powerup_spawn", ZmPowerUpGrab = "zm/powerup_grab", ZmPowerUpLoop = "zm/powerup_loop", ZmNuke = "zm/nuke", ZmTrap = "zm/trap_loop", ZmArc = "zm/arc", ZmFlame = "weapon/inferno/loop",
            AmbDrydock = "amb/drydock", AmbOutpost = "amb/outpost", AmbBlackridge = "amb/blackridge", AmbHighline = "amb/highline", MusicZombies = "music/zombies", MusicZombiesHigh = "music/zombies_high";
    }

    /// <summary>Component pool for anything spawned often.</summary>
    public class Pool<T> where T : Component
    {
        readonly T _prefab; readonly Stack<T> _free = new(); readonly Transform _root;
        public Pool(T prefab, int warm = 0, Transform root = null) { _prefab = prefab; _root = root; for (var i = 0; i < warm; i++) Return(Object.Instantiate(prefab, _root)); }
        public T Get(Vector3 p, Quaternion r)
        {
            while (_free.Count > 0) { var t = _free.Pop(); if (!t) continue; t.transform.SetPositionAndRotation(p, r); t.gameObject.SetActive(true); return t; }
            return Object.Instantiate(_prefab, p, r, _root);
        }
        public void Return(T t) { if (!t) return; t.gameObject.SetActive(false); _free.Push(t); }
    }

    /// <summary>Frame-rate independent smoothing.</summary>
    public static class Smooth
    {
        /// <summary>halfLife = seconds to cover half the distance.</summary>
        public static float Damp(float a, float b, float halfLife, float dt) => halfLife <= 0 ? b : Mathf.Lerp(b, a, Mathf.Pow(2f, -dt / halfLife));
        public static Vector3 Damp(Vector3 a, Vector3 b, float halfLife, float dt) => halfLife <= 0 ? b : Vector3.Lerp(b, a, Mathf.Pow(2f, -dt / halfLife));
        public static Quaternion Damp(Quaternion a, Quaternion b, float halfLife, float dt) => halfLife <= 0 ? b : Quaternion.Slerp(b, a, Mathf.Pow(2f, -dt / halfLife));
    }

    /// <summary>Critically-tunable spring for recoil, bob, sway and landing dips. Stable at any frame rate: of a very long frame it only plays the first tenth of a second, or it would shoot out.</summary>
    public struct Spring3
    {
        public Vector3 Value, Velocity;
        public void Kick(Vector3 impulse) => Velocity += impulse;
        public void Step(Vector3 target, float frequency, float damping, float dt)
        {
            dt = Mathf.Min(dt, 0.1f); var w = frequency * 2f * Mathf.PI; var steps = Mathf.Clamp(Mathf.CeilToInt(dt * w * 2f), 1, 8); var h = dt / steps;
            for (var i = 0; i < steps; i++) { Velocity += (w * w * (target - Value) - 2f * damping * w * Velocity) * h; Value += Velocity * h; }
        }
    }
}
