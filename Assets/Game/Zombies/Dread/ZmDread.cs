using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

namespace Hardscope
{
    /// <summary>
    /// The dread of the White House. Two things: it keeps the moving ruin (DreadPiece) alive near the player and asleep elsewhere, and it is the director of small frights: it feels how tense the night is (DreadMind) and does something in the quiet after a fight (ZmDread.Acts).
    /// Rules: rare; never the same kind or place twice in a row; never costs health, never blocks a way; stays away from the things of the secret; nothing during a boss, an event or while somebody is down. Everything here belongs to this player's eyes only, so it needs no network.
    /// </summary>
    public sealed partial class ZmDread : MonoBehaviour
    {
        public static ZmDread Current { get; private set; }
        /// <summary>Only on the White House, so Blackridge stays as it is.</summary>
        public static ZmDread Create(ZombiesMode mode) => MapInfo.Current && MapInfo.Current.ambienceCue == WhCues.Ambience ? mode.gameObject.AddComponent<ZmDread>() : null;
        /// <summary>Tests: no frights by themselves; the pieces go on.</summary>
        public static bool Asleep;
        public const string TickMarkerName = "Zombies.Dread"; static readonly Unity.Profiling.ProfilerMarker TickMarker = new(TickMarkerName);

        /// <summary>What happened, for tests: seconds of the night, what, where.</summary>
        public struct Event { public float At; public string Kind; public Vector3 Where; public int Round; public float Tension; public bool Quietly; }
        public readonly List<Event> Diary = new(64);
        public DreadMind Mind { get; private set; } public DreadGuest Guest { get; private set; } public HouseWeather Weather { get; private set; } public bool Busy => _busy;

        ZombiesMode _mode; ZmPowerGrid _grid; Transform _root; readonly Plane[] _view = new Plane[6]; int _turn; float _shotAt = -9f; Vector3 _eye, _look; bool _busy, _held; HouseMood.Event _happening; Volume _shade; ColorAdjustments _dark; float _blinkFrom = -9f, _blinkFor, _sinkFrom = -9f, _sinkFor, _sinkDeep; Vector3[] _secret = Array.Empty<Vector3>();

        void Awake()
        {
            Current = this; _mode = GetComponent<ZombiesMode>(); Mind = new DreadMind(Time.time); _root = new GameObject("Dread").transform; _root.SetParent(_mode.WorldRoot ? _mode.WorldRoot : transform, false); GameEvents.ShotFired += OnShot; Listen(true); Weather = gameObject.AddComponent<HouseWeather>();
            var p = ScriptableObject.CreateInstance<VolumeProfile>(); _dark = p.Add<ColorAdjustments>(); _dark.postExposure.Override(0f); _shade = new GameObject("Shade").AddComponent<Volume>(); _shade.transform.SetParent(_root, false); _shade.isGlobal = true; _shade.priority = 58f; _shade.weight = 0f; _shade.sharedProfile = p; _shade.enabled = false;
        }
        void Start() { _grid = GetComponent<ZmPowerGrid>(); Guest = new DreadGuest(_root); FindChandeliers(); var l = new List<Vector3>(); foreach (var m in MapMarker.Find(MarkerType.ZmQuest)) l.Add(m.transform.position); _secret = l.ToArray(); Learn(); foreach (var p in DreadPiece.All) if (p.what == DreadPiece.What.Dying) p.Shine(0f); Barrels(); _mode.PowerChanged += Current_; if (_mode.PowerOn) Current_(); }
        /// <summary>The strong light of a barrel is baked beside it (BuildWhiteHouse.D). Where the scene has none yet, the live lamp does it all.</summary>
        static void Barrels()
        {
            var baked = new List<Vector3>(); foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include)) if (l.name == "Fire_Baked") baked.Add(l.transform.position); foreach (var p in DreadPiece.All) if (p.what == DreadPiece.What.Fire && p.loop == WhCues.BarrelFire && !baked.Exists(b => (b - p.Middle).sqrMagnitude < 9f)) p.BurnAlone();
        }
        void Current_() { foreach (var p in DreadPiece.All) p.CurrentFrom = Time.time + (_grid ? _grid.Delay(p.Middle) : 0f); }
        void OnDestroy() { GameEvents.ShotFired -= OnShot; Listen(false); _mode.PowerChanged -= Current_; if (_shade) Destroy(_shade.sharedProfile); if (Current == this) Current = null; }
        void OnShot(ShotEvent e) { if (e.Shooter && e.Shooter.IsLocalPlayer) _shotAt = Time.time; }

        /// <summary>The lamps belong to the Wailer or a blackout just now.</summary>
        public bool LampsLocked => _grid && _grid.Dark || HouseMood.Happening == HouseMood.Event.Blackout;

        void Update() => Tick();
        /// <summary>One picture. Tests call it many times over to weigh it.</summary>
        public void Tick()
        {
            var cam = Local.View; var hero = _mode.Hero; if (!cam || !hero || Time.deltaTime <= 0f) return; using var _ = TickMarker.Auto(); var now = Time.time; var dt = Time.deltaTime; _eye = cam.transform.position; _look = cam.transform.forward; GeometryUtility.CalculateFrustumPlanes(cam, _view);
            Pieces(now, dt, hero); Shade(now); Swinging(now, dt); Breath(now, hero, cam.transform); Events(now); if (_threadsUntil > 0f && now > _threadsUntil) { _threadsUntil = 0f; foreach (var r in _threads) r.enabled = false; }
            if (_mode.Phase != MatchPhase.Playing) return; Feel(now, dt, hero); if (_busy) return; if (!Asleep && HouseMood.Now == HouseMood.Kind.Gala) Quietly(now);
            if (Asleep || !Mind.Due(now)) return; if (!May(hero)) { Mind.Later(now); return; } if (!Something()) Mind.Later(now);
        }

        bool May(Actor hero) => hero.IsAlive && _mode.HeroUp && HouseMood.MayScare && HouseMood.Happening == HouseMood.Event.None && HouseMood.Now == HouseMood.Kind.Gala && !ZmBosses.Here && !(_grid && _grid.Dark);

        void Feel(float now, float dt, Actor hero)
        {
            var dead = 0f; foreach (var z in _mode.Undead.Alive) { if (!z || !z.IsAlive) continue; var d = z.transform.position - hero.transform.position; if (Mathf.Abs(d.y) > 3f) continue; dead += Mathf.InverseLerp(16f, 5f, d.magnitude); }
            Mind.Feel(dt, now, dead, 1f - hero.Health / Mathf.Max(1f, hero.MaxHealth), now - _shotAt < 1.2f);
        }

        // ---- the moving ruin

        void Pieces(float now, float dt, Actor hero)
        {
            var all = DreadPiece.All; if (all.Count == 0) return; var gone = false; for (var i = 0; i < 6 && i < all.Count; i++) { _turn = (_turn + 1) % all.Count; all[_turn].Consider(_eye, gone); }
            var locked = LampsLocked; var v = hero.Velocity; var at = hero.transform.position; for (var i = 0; i < all.Count; i++) { var p = all[i]; if (!p.Awake_) continue; if (p.what == DreadPiece.What.Still) p.Thin(_eye); else if (p.InView(_view)) p.Tick(now, dt, locked, at, v); }
        }

        // ---- light: a blink (everything gone for a moment, as when all lamps drop at once) and a sink (the house holds its breath)

        public void Blink(float seconds) { _blinkFrom = Time.time; _blinkFor = seconds; }
        public void Sink(float seconds, float deep) { _sinkFrom = Time.time; _sinkFor = seconds; _sinkDeep = deep; }
        void Shade(float now)
        {
            // By weight, never by a value near 0: the look of the map stands at +1.25, and what goes on top of it replaces it. The picture would lose more than half its light at once, and get it back at once.
            var b = now - _blinkFrom; var s = now - _sinkFrom; var k = 0f; var to = 0f; if (s >= 0f && s < _sinkFor + 1.2f) { k = Mathf.SmoothStep(0f, 1f, s / 0.8f) * (1f - Mathf.SmoothStep(0f, 1f, (s - _sinkFor) / 1.2f)); to = -_sinkDeep; }
            if (b >= 0f && b < _blinkFor + 0.12f) { var lid = b < _blinkFor ? 1f : 0.4f * (1f - (b - _blinkFor) / 0.12f); if (lid > 0.2f || lid > k) { k = lid; to = -9f; } }
            var on = k > 0.001f; if (_shade.enabled != on) _shade.enabled = on; if (on) { _shade.weight = k; _dark.postExposure.value = to; }
        }

        // ---- chandeliers of the house

        class Hanger { public Transform T; public Vector3 Pivot, Home; public Quaternion Turn; public float Swing, Phase; public bool Moving; public IAudioLoop Sound; }
        readonly List<Hanger> _hangers = new(); int _moving;
        void FindChandeliers()
        {
            foreach (var m in MapMarker.Find(MarkerType.ZmPowerLight)) { Renderer top = null; foreach (var r in m.GetComponentsInChildren<Renderer>(true)) if (r.name.Contains("Chandelier") || r.transform.parent && r.transform.parent.name.Contains("Chandelier")) { if (!top || r.bounds.max.y > top.bounds.max.y) top = r; } if (top) _hangers.Add(new Hanger { T = m.transform, Home = m.transform.position, Turn = m.transform.rotation, Pivot = new Vector3(m.transform.position.x, top.bounds.max.y, m.transform.position.z), Phase = Random.value * 6f }); }
        }
        /// <summary>Those within reach begin to swing: 1 = hard. Returns how many.</summary>
        public int Push(Vector3 at, float reach, float hard)
        {
            var n = 0; foreach (var h in _hangers) { var d = h.Home - at; if (Mathf.Abs(d.y) > 7f || new Vector2(d.x, d.z).magnitude > reach) continue; h.Swing = Mathf.Max(h.Swing, hard); if (!h.Moving) { h.Moving = true; _moving++; h.Phase = 0f; if (n == 0) h.Sound = Services.Audio.PlayLoop(WhCues.LampSwing, h.Home, null, 0.8f); } n++; }
            foreach (var p in DreadPiece.All) if (p.what is DreadPiece.What.Swing or DreadPiece.What.Sparks && (p.Middle - at).sqrMagnitude < reach * reach) p.Kick = Mathf.Max(p.Kick, hard); return n;
        }
        void Swinging(float now, float dt)
        {
            if (_moving == 0) return; foreach (var h in _hangers)
            {
                if (!h.Moving) continue; h.Phase += dt; h.Swing = Mathf.MoveTowards(h.Swing, 0f, dt / 16f); var up = Mathf.Clamp01(h.Phase / 3f); var a = 9f * h.Swing * up; if (h.Swing <= 0f) { h.Moving = false; _moving--; h.Sound?.Stop(0.8f); h.Sound = null; h.T.SetPositionAndRotation(h.Home, h.Turn); continue; }
                var q = Quaternion.Euler(Mathf.Sin(h.Phase * 2.1f) * a, 0f, Mathf.Sin(h.Phase * 1.87f + 0.6f) * a * 0.55f); h.T.SetPositionAndRotation(h.Pivot + q * (h.Home - h.Pivot), q * h.Turn);
            }
        }

        // ---- the hero's own breath in the cold

        Renderer _breath; MaterialPropertyBlock _air; float _nextBreath; static readonly int T0 = Shader.PropertyToID("_T0"), LevelId = Shader.PropertyToID("_Level");
        void Breath(float now, Actor hero, Transform eye)
        {
            if (now < _nextBreath || !Kit || !Kit.breath || !hero.IsAlive) return; if (!_breath) { var g = new GameObject("Breath", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(_root, false); g.GetComponent<MeshFilter>().sharedMesh = Kit.cards; _breath = g.GetComponent<MeshRenderer>(); _breath.sharedMaterial = Kit.breath; _breath.shadowCastingMode = ShadowCastingMode.Off; _air = new MaterialPropertyBlock(); }
            var fast = Mathf.InverseLerp(3f, 7f, hero.Velocity.magnitude); _nextBreath = now + Mathf.Lerp(4.2f, 1.7f, Mathf.Max(fast, Mind.Tension * 0.7f)) * Random.Range(0.9f, 1.15f); if (QualitySettings.GetQualityLevel() == 0 || !Cold(_eye)) { _breath.enabled = false; return; }
            _breath.enabled = true; var way = eye.forward; _breath.transform.SetPositionAndRotation(eye.position + way * 0.30f - eye.up * 0.17f + hero.Velocity * 0.12f, Quaternion.LookRotation(way * 0.7f + hero.Velocity * 0.25f - Vector3.up * 0.12f)); _air.SetFloat(T0, Time.timeSinceLevelLoad); _breath.SetPropertyBlock(_air);
        }
        // ---- plaster that trickles from a ceiling

        readonly List<Renderer> _threads = new(); int _thread;
        /// <summary>A little sand and pale dust fall from here.</summary>
        public void Trickle(Vector3 from)
        {
            if (!Kit || !Kit.sand) { Services.Vfx.Dust(SurfaceType.Plaster, from, Vector3.down, 0.5f); return; } _air ??= new MaterialPropertyBlock();
            for (var i = 0; i < 2; i++) { Renderer r; if (_threads.Count < 16) { var g = new GameObject("Trickle", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(_root, false); g.GetComponent<MeshFilter>().sharedMesh = i == 0 ? Kit.grains : Kit.cards; r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = i == 0 ? Kit.sand : Kit.haze; r.shadowCastingMode = ShadowCastingMode.Off; _threads.Add(r); } else { r = _threads[_thread]; _thread = (_thread + 1) % 16; } r.enabled = true; r.transform.SetPositionAndRotation(from, Quaternion.LookRotation(Vector3.down, Vector3.forward)); _air.SetFloat(T0, Time.timeSinceLevelLoad); _air.SetFloat(LevelId, Random.Range(0.35f, 1f)); r.transform.localScale = new Vector3(Random.Range(0.5f, 1.5f), Random.Range(0.5f, 1.5f), Random.Range(0.75f, 1.2f)); r.SetPropertyBlock(_air); _air.SetFloat(LevelId, 1f); }
            _threadsUntil = Time.time + 4f;
        }
        float _threadsUntil, _told = -9f;
        static bool Cold(Vector3 p) { foreach (var x in DreadPiece.All) if (x.what == DreadPiece.What.Fire && x.Awake_ && (x.Middle - p).sqrMagnitude < 9f) return false; return HouseMood.Now == HouseMood.Kind.Gala; }

        DreadKit _kit; public DreadKit Kit => _kit ? _kit : _kit = DreadKit.Get();

        // ---- what the round does

        partial void Learn();
        void Listen(bool on) { if (on) ZmBosses.Nears += BossNears; else ZmBosses.Nears -= BossNears; }
        /// <summary>Seven seconds before the Butler or the Gardener steps out: the lamps over that place begin to swing, the candles about it go out, and a door shuts.</summary>
        void BossNears(UndeadKind kind, Vector3 place, float seconds)
        {
            _told = Time.time; Push(place, 16f, 1f); Services.Audio.PlayAt(WhCues.ScareDoor, place + Vector3.up * 1.5f, 1f, 0.85f); if (!LampsLocked) Blink(0.08f); foreach (var p in DreadPiece.All) if (p.what == DreadPiece.What.Candles && (p.Middle - place).sqrMagnitude < 256f) StartCoroutine(Gutter(p));
        }
        void Events(float now)
        {
            if (HouseMood.Holding != _held) { _held = !_held; if (_held) { if (now - _told > 2f) Sink(Mathf.Max(0.5f, HouseMood.HoldUntil - now - 0.6f), 1.1f); Push(_eye, 14f, 0.35f); foreach (var p in DreadPiece.All) if (p.what == DreadPiece.What.Candles && p.Awake_) StartCoroutine(Gutter(p)); } }
            if (HouseMood.Happening == _happening) return; _happening = HouseMood.Happening; Weather.Storm(_happening == HouseMood.Event.Whiteout); if (_happening is HouseMood.Event.Siege or HouseMood.Event.DinnerBell) { if (!LampsLocked) Blink(0.09f); Push(_eye, 18f, 0.6f); }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Current = null; Asleep = false; }
    }
}
