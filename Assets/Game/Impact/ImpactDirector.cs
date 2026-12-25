using UnityEngine;
using T = Hardscope.ImpactTuning;

namespace Hardscope
{
    /// <summary>
    /// What the world does to the player's hand: hits taken, blasts, near misses, rounds, rewards. Starts by itself and only listens.
    /// The player's own actions (shots, bolt, landing, heartbeat) belong to the player module, hits given to the trackpad module.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class ImpactDirector : MonoBehaviour
    {
        public static ImpactDirector Instance { get; private set; }
        public readonly ImpactMixer Mixer = new();

        // Everything that hit the player this frame is one blow: eight pellets are not eight hits.
        float _bullet, _blast, _claw, _knife, _burn, _shock, _fall, _calibre; bool _died;
        float _pain, _painAt, _burnAt = -9f, _blastAt = -9f, _miss, _medalAt = -1f, _medalLast = -9f, _medal, _flash, _down, _trapAt; bool _missSniper; int _streaks, _perks;
        int _nukeFrame = -1000; float _ringUntil = -1f;
        // Effects shake the camera by themselves, before or after the event that says what happened. Both are kept until the end of the frame and matched by place.
        struct Tremor { public Vector3 At; public float Strength, Radius; }
        readonly Tremor[] _tremors = new Tremor[8]; readonly Vector3[] _known = new Vector3[8]; int _tremorCount, _knownCount;
        readonly Vector3[] _traps = new Vector3[4]; int _trapCount; float _besideTrap = -1f;
        Actor _ship; float _shipAway, _shipLook; bool _shipNears;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install() { var go = new GameObject("Impact"); DontDestroyOnLoad(go); Instance = go.AddComponent<ImpactDirector>(); }

        void OnEnable()
        {
            GameEvents.ActorDamaged += OnDamaged; GameEvents.ActorKilled += OnKilled; GameEvents.ShotFired += OnShot; GameEvents.Exploded += OnExploded; GameEvents.MomentHappened += OnMoment; GameEvents.MedalEarned += OnMedal;
            GameEvents.Announced += OnAnnounced; GameEvents.PhaseChanged += OnPhase; CameraShake.Requested += OnShake; Weather.Thunder += OnThunder; UnityEngine.SceneManagement.SceneManager.sceneUnloaded += OnSceneGone;
        }
        void OnDisable()
        {
            GameEvents.ActorDamaged -= OnDamaged; GameEvents.ActorKilled -= OnKilled; GameEvents.ShotFired -= OnShot; GameEvents.Exploded -= OnExploded; GameEvents.MomentHappened -= OnMoment; GameEvents.MedalEarned -= OnMedal;
            GameEvents.Announced -= OnAnnounced; GameEvents.PhaseChanged -= OnPhase; CameraShake.Requested -= OnShake; Weather.Thunder -= OnThunder; UnityEngine.SceneManagement.SceneManager.sceneUnloaded -= OnSceneGone;
        }
        void OnSceneGone(UnityEngine.SceneManagement.Scene s) { Mixer.Clear(); _trapCount = _tremorCount = _knownCount = 0; _ship = null; _pain = _flash = _down = 0f; _medalAt = -1f; _streaks = _perks = 0; }

        static bool Mine(Actor a) => a && a == Local.Actor;
        /// <summary>Alive, no menu, and looking through the player's own eyes: not a kill cam, a replay or a spectator.</summary>
        static bool Present
        {
            get
            {
                var p = Local.Player; if (p == null || !p.Actor || !p.Actor.IsAlive || UiState.MenuOpen || Time.timeScale <= 0f) return false;
                return (!Local.View || Local.View == p.Camera) && Match.Current is not { Phase: MatchPhase.Ended };
            }
        }
        static float Away(Vector3 p) => Vector3.Distance(p, Local.Actor.EyePosition);

        void Feel(string why, FeltRank rank, HapticKind kind, float strength, RumbleLane lane = RumbleLane.World, float shake = 0f, float seconds = 0f, float delay = 0f, bool always = false) =>
            Mixer.Add(new Felt { Why = why, Rank = rank, Kind = kind, Strength = strength, Lane = lane, Shake = shake, Seconds = seconds, Always = always }, Time.time, delay);

        // ---------------------------------------------------------------- being hit

        void OnDamaged(DamageEvent e)
        {
            if (!Mine(e.Victim)) return; var share = e.Info.Amount / Mathf.Max(1f, e.Victim.MaxHealth);
            switch (e.Info.Type)
            {
                case DamageType.Bullet: _bullet += share; _calibre = Mathf.Max(_calibre, T.Calibre(e.Info.Weapon)); break;
                case DamageType.Melee: if (e.Info.Attacker && e.Info.Attacker.IsUndead) _claw += share; else _knife += share; break;
                case DamageType.Explosion: _blast += share; break;
                case DamageType.Fire: _burn += share; break;
                case DamageType.Electric: _shock += share; break;
                case DamageType.Fall: _fall += share; break;
            }
        }
        void OnKilled(KillInfo k) { if (Mine(k.Victim)) _died = true; }

        void Hits(float now)
        {
            float bullet = _bullet, blast = _blast, claw = _claw, knife = _knife, burn = _burn, shock = _shock, fall = _fall, calibre = _calibre; var died = _died; var total = bullet + blast + claw + knife + burn + shock + fall;
            _bullet = _blast = _claw = _knife = _burn = _shock = _fall = _calibre = 0f; _died = false;

            var down = HudState.DownedLeft; var fell = down > 0f && _down <= 0f; var rose = down <= 0f && _down > 0f; _down = down;
            if (died)
            {
                // Felt at once, whoever's eyes the camera takes next.
                Mixer.Clear(); _pain = 0f; _medalAt = -1f; if (!UiState.MenuOpen) Feel("death", FeltRank.Vital, HapticKind.Death, 1f, RumbleLane.Damage, 1f, 0.8f, always: true); return;
            }
            if (fell) { Feel("down", FeltRank.Vital, HapticKind.Death, 0.8f, RumbleLane.Damage, 0.8f, 0.6f); _pain = 0f; return; }
            if (rose) { Feel("up", FeltRank.Vital, HapticKind.Pickup, 0.6f); Feel("up", FeltRank.Vital, HapticKind.Pickup, 0.8f, delay: 0.13f); Feel("up", FeltRank.Vital, HapticKind.Shield, 1f, delay: 0.28f); }
            if (total <= 0f) return;

            _pain *= Mathf.Pow(2f, -(now - _painAt) / T.PainHalf); _painAt = now; var hurt = Mathf.Min(1f, Mathf.Lerp(T.HurtLeast, 1f, total / T.HurtMostAt) + _pain * T.PainGain); _pain = Mathf.Min(1.5f, _pain + total);
            if (blast > 0f) Feel("hit by blast", FeltRank.Hurt, HapticKind.HurtHeavy, hurt, RumbleLane.Damage, hurt * 0.8f, 0.55f);
            else if (claw > 0f) { Feel("claw", FeltRank.Hurt, HapticKind.HurtHeavy, hurt, RumbleLane.Damage, hurt * 0.5f, 0.3f); Feel("claw second", FeltRank.Hurt, HapticKind.HurtHeavy, hurt * T.ClawSecond, delay: T.ClawGap); }
            else if (bullet > 0f) { hurt *= calibre; var heavy = bullet >= T.HeavyShare || calibre >= T.HeavyCalibre; Feel("bullet", FeltRank.Hurt, heavy ? HapticKind.HurtHeavy : HapticKind.Hurt, hurt, RumbleLane.Damage, hurt * 0.5f, heavy ? 0.3f : 0.14f); }
            else if (knife > 0f) Feel("knife", FeltRank.Hurt, HapticKind.HurtHeavy, hurt, RumbleLane.Damage, hurt * 0.4f, 0.15f);
            else if (fall > 0f) Feel("fall", FeltRank.Hurt, HapticKind.Hurt, hurt * T.FallShare, RumbleLane.Damage, hurt * T.FallShare, 0.25f);
            else if (now - _burnAt >= T.BurnGap)
            {
                _burnAt = now; if (burn > 0f) Feel("burn", FeltRank.Hurt, HapticKind.Hurt, 0.4f);
                else for (var i = 0; i < 3; i++) Feel("shock", FeltRank.Hurt, HapticKind.Hurt, 0.7f - 0.15f * i, delay: i * T.ShockGap);
            }
        }

        // ---------------------------------------------------------------- around the player

        void OnShot(ShotEvent e)
        {
            var w = e.Weapon; if (!w) return; if (Mine(e.Shooter)) { Mixer.OwnShot(w.Feel(HudState.Upgraded).Kick, Time.time); return; }
            if (!Present || !Trackpad.Active || w.weaponClass is WeaponClass.Melee or WeaponClass.Launcher or WeaponClass.Special) return;
            var ear = Local.Actor.EyePosition; var along = Vector3.Dot(ear - e.Origin, e.Direction); if (along < 4f || along > w.maxRange) return;
            var closest = e.Origin + e.Direction * along; var miss = Vector3.Distance(closest, ear); if (miss > T.MissDistance || Physics.Linecast(e.Origin, closest, Layers.SightMask, QueryTriggerInteraction.Ignore)) return;
            var level = Mathf.Lerp(T.MissNear, T.MissFar, miss / T.MissDistance) * (w.IsSniper ? T.MissSniper : 1f); if (level > _miss) { _miss = level; _missSniper = w.IsSniper; }
        }

        /// <summary>How strong a blast is at a distance, 0-1.</summary>
        public static float BlastAt(float distance, float radius) => radius <= 0f ? 0f : Mathf.Min(1f, Mathf.Sqrt(radius / T.FragRadius) * Mathf.Pow(Mathf.Clamp01(1f - distance / (radius * T.BlastReach)), T.BlastFade));

        /// <summary>How long a blast shakes the hand, given how long ago the last one was.</summary>
        public static float BlastShake(float strength, float since) => T.BlastShake + (since < T.BlastSoon ? 0f : T.BlastRing * strength);

        void OnExploded(ExplosionEvent e)
        {
            Known(e.Position); if (!Present) return; if (e.Radius >= T.NukeRadius) { Nuke(); return; }
            var s = BlastAt(Away(e.Position), e.Radius); var near = s >= T.BlastNear; if (s < T.WorldLeast) return;
            Feel(near ? "blast" : "far blast", near ? FeltRank.Blast : FeltRank.World, HapticKind.Explosion, s, RumbleLane.Blast, near ? s * 0.75f : 0f, BlastShake(s, Time.time - _blastAt)); if (near) _blastAt = Time.time;
        }
        void Nuke() { if (Time.frameCount == _nukeFrame) return; _nukeFrame = Time.frameCount; Feel("nuke", FeltRank.Vital, HapticKind.Explosion, 1f, RumbleLane.Blast, 1f, 2.2f); }

        void OnShake(Vector3 source, float strength, float radius)
        {
            if (!Present) return; if (strength >= T.NukeShake) { Nuke(); return; }
            if (_tremorCount < _tremors.Length) _tremors[_tremorCount++] = new Tremor { At = source, Strength = strength, Radius = radius };
        }
        void Known(Vector3 at) { if (_knownCount < _known.Length) _known[_knownCount++] = at; }

        /// <summary>The strongest shake of this frame that nothing else explains.</summary>
        void Tremors(bool open)
        {
            var best = 0f;
            if (open && Time.time > _ringUntil) for (var i = 0; i < _tremorCount; i++)
            {
                var t = _tremors[i]; var known = false; for (var k = 0; k < _knownCount && !known; k++) known = (t.At - _known[k]).sqrMagnitude < T.SamePlace * T.SamePlace;
                if (!known) best = Mathf.Max(best, (1f - Mathf.Clamp01(Away(t.At) / Mathf.Max(0.1f, t.Radius))) * Mathf.Sqrt(t.Strength) * T.WorldShake);
            }
            _tremorCount = _knownCount = 0; if (best >= T.WorldLeast) Feel("world shake", FeltRank.World, HapticKind.Land, best * 0.8f, RumbleLane.World, best, 0.12f + 0.3f * best);
        }

        /// <summary>One soft flutter each time a gunship has come as near as it will.</summary>
        void Flyby(float now)
        {
            if (now < _shipLook) return; _shipLook = now + 0.2f; var me = Local.Actor.EyePosition; Actor ship = null; var away = float.MaxValue;
            foreach (var a in Actor.All) { if (!a.IsAlive || a.IsGrounded || a.BodyCenter.y < me.y + T.FlybyAbove) continue; var d = Vector3.Distance(a.BodyCenter, me); if (d < away) { away = d; ship = a; } }
            if (ship && ship == _ship) { var nears = away < _shipAway; if (_shipNears && !nears && away < T.FlybyReach) Feel("fly-by", FeltRank.World, HapticKind.Tick, 0f, RumbleLane.World, T.FlybyStrength * (1f - away / T.FlybyReach), T.FlybySeconds); _shipNears = nears; } else _shipNears = false;
            _ship = ship; _shipAway = away;
        }

        void OnThunder(float delay) { if (Present) Feel("thunder", FeltRank.Faint, HapticKind.Tick, 0f, RumbleLane.World, Mathf.Lerp(T.ThunderClose, T.ThunderFar, delay / T.ThunderLate), 0.7f, delay); }

        void OnMoment(MomentEvent e)
        {
            Known(e.Position);
            if (e.Kind == WorldMoment.TrapStart && _trapCount < _traps.Length) { _traps[_trapCount++] = e.Position; _trapAt = Time.time + 0.4f; }
            if (e.Kind == WorldMoment.TrapEnd) { for (var i = _trapCount - 1; i >= 0; i--) if ((_traps[i] - e.Position).sqrMagnitude < 0.25f) _traps[i] = _traps[--_trapCount]; return; }
            if (!Present) return; var (f, reach) = T.Of(e.Kind); if (f.Why == null) return; var k = Mathf.Clamp01(e.Strength);
            if (reach > 0f) { var d = Away(e.Position); if (d > reach) return; k *= 1f - 0.7f * d / reach; }
            if (e.Kind == WorldMoment.Nuke) { _ringUntil = Time.time + 3f; foreach (var (at, blow, shake, seconds) in T.Ring) Feel("zm nuke", FeltRank.Vital, HapticKind.Explosion, blow, RumbleLane.Blast, shake, seconds, SmallBomb.Breath + at); }
            f.Strength *= k; f.Shake *= k; Mixer.Add(f, Time.time);
        }

        void Surroundings(float now, bool hurt)
        {
            // A bullet that hit was no near miss.
            if (_miss > 0f && !hurt) Feel(_missSniper ? "near miss, sniper" : "near miss", FeltRank.Faint, HapticKind.Tick, _miss); _miss = 0f;
            var flash = HudState.FlashAmount; if (flash - _flash > T.FlashLeast && Time.frameCount - _nukeFrame > 3 && Time.time > _ringUntil) Feel("flash", FeltRank.Blast, HapticKind.HurtHeavy, flash * 0.6f, RumbleLane.Blast, flash * 0.7f, 0.4f + 0.5f * flash); _flash = flash;
            Flyby(now); if (_trapCount == 0) { _besideTrap = -1f; return; } if (now < _trapAt) return; var d = float.MaxValue; for (var i = 0; i < _trapCount; i++) d = Mathf.Min(d, Away(_traps[i]));
            if (d >= T.TrapNear) { _besideTrap = -1f; _trapAt = now + T.TrapGapLeast; return; } if (_besideTrap < 0f) _besideTrap = now;
            _trapAt = now + Random.Range(T.TrapGapLeast, T.TrapGapMost) * Mathf.Min(T.TrapSlowest, 1f + (now - _besideTrap) / T.TrapTire); Feel("trap crackle", FeltRank.Faint, HapticKind.Tick, T.TrapStrength * (1f - 0.6f * d / T.TrapNear));
        }

        // ---------------------------------------------------------------- rounds and rewards

        void OnMedal(MedalEvent e) { if (!Mine(e.Actor)) return; _medal = Mathf.Max(_medal, Mathf.Lerp(0.45f, 1f, e.Points / T.MedalPoints)); if (_medalAt < 0f) _medalAt = Mathf.Max(Time.time + T.MedalDelay, _medalLast + T.MedalGap); }
        void OnPhase(MatchPhase p) { if (p == MatchPhase.Playing && GameSession.Config.mode != GameMode.Zombies) Feel("go", FeltRank.Reward, HapticKind.RoundStart, 0.7f); }

        void OnAnnounced(AnnounceEvent e)
        {
            if (!Local.Actor) return; var slow = Time.timeScale; // a match ends in slow motion; the beat keeps its real length
            switch (e.Kind)
            {
                case AnnounceKind.Round: Feel("round", FeltRank.Reward, HapticKind.RoundStart, 0.85f, RumbleLane.World, 0.3f, 0.5f); break;
                case AnnounceKind.Victory: Feel("victory", FeltRank.Vital, HapticKind.Medal, 0.6f, always: true); Feel("victory", FeltRank.Vital, HapticKind.Medal, 0.8f, delay: 0.16f * slow, always: true); Feel("victory", FeltRank.Vital, HapticKind.RoundStart, 1f, delay: 0.34f * slow, always: true); break;
                // In zombies the end is the player's own death, which is felt already.
                case AnnounceKind.Defeat when GameSession.Config.mode != GameMode.Zombies: Feel("defeat", FeltRank.Vital, HapticKind.Land, 0.8f, always: true); Feel("defeat", FeltRank.Vital, HapticKind.Death, 0.5f, delay: 0.32f * slow, always: true); break;
            }
        }

        void Rewards(float now)
        {
            if (_medalAt >= 0f && now >= _medalAt) { Feel("medal", FeltRank.Reward, HapticKind.Medal, _medal); _medalLast = now; _medalAt = -1f; _medal = 0f; }
            var ready = 0; for (var i = 0; i < HudState.Streaks.Count; i++) if (HudState.Streaks[i].Ready) ready |= 1 << i;
            var gained = ready & ~_streaks; _streaks = ready; if (gained != 0) for (var i = 0; i < 3; i++) Feel("streak ready", FeltRank.Reward, HapticKind.Pickup, (gained >= 8 ? 1f : 0.8f) * (0.6f + 0.2f * i), delay: 0.09f * i);
            var perks = HudState.Perks.Count; if (perks > _perks) { Feel("perk", FeltRank.Reward, HapticKind.Shield, 0.6f); Feel("perk", FeltRank.Reward, HapticKind.Shield, 0.8f, delay: 0.22f); } _perks = perks;
        }

        void LateUpdate()
        {
            var now = Time.time; var hurt = _bullet > 0f || _died; var open = Present; Hits(now); Tremors(open); if (open) Surroundings(now, hurt); else { _miss = 0f; _flash = HudState.FlashAmount; }
            Rewards(now); Mixer.Tick(now, open);
        }
    }
}
