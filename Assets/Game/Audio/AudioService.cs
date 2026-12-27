using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// The game's sound engine behind Services.Audio. Creates itself before the first scene and owns the only AudioListener, which follows Local.View.
    /// Levels live in Audio/Cues.txt, clips in Audio/Clips/[cue id]/. Body hits, near misses, map ambience and reverb come from SoundDirector, Ambience and Acoustics without anyone asking.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public class AudioService : MonoBehaviour, IAudioService
    {
        const int MaxVoices = 48, Spare = 12, RaysPerFrame = 6;
        public static AudioService Instance { get; private set; }
        public Transform Ear { get; private set; }
        public MasterLimiter Limiter { get; private set; }
        public Acoustics Room { get; private set; }
        public MusicPlayer Music { get; private set; }
        public int ActiveVoices { get; private set; }
        /// <summary>The sound engine's own time: real seconds, unaffected by slow motion, but in step with the game when a test runs it faster than real time.</summary>
        internal static float Now { get; private set; }
        internal static float Dt => Mathf.Min(Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime, 0.05f);
        /// <summary>Headless runs stay silent on the owner's speakers; sound tests turn this off and record instead.</summary>
        public static bool SilenceBatchRuns = true;
        /// <summary>For tests that listen: on = what is played goes onto the tape (AudioRenderer) and never to the speakers; off = first quiet, then stop. The other way round the owner heard the game's rain while a test wrote its file.</summary>
        public static bool Tape(bool on)
        {
            if (on) { var runs = AudioRenderer.Start(); SilenceBatchRuns = !runs; return runs; }
            SilenceBatchRuns = true; if (Application.isBatchMode) AudioListener.volume = 0f; return AudioRenderer.Stop();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void QuietFromTheFirstPicture() { if (Application.isBatchMode) AudioListener.volume = 0f; }

        readonly Voice[] _voices = new Voice[MaxVoices + Spare]; readonly Dictionary<SoundCue, float> _lastPlayed = new(), _lastTurn = new(); readonly Dictionary<SoundCue, int> _lastClip = new(); readonly Dictionary<WeaponDef, Gun> _guns = new();
        readonly float[] _bus = new float[5]; readonly Emitter[] _emitters = new Emitter[16]; readonly Emitter _own = new();
        SoundCue[] _walk, _run, _impact; SoundCue _gear, _ricochet, _choke, _breath, _burst, _fuse; SoundBank _bank; Mix _mix; float _muffle, _muffleTarget, _duckDb, _duckHold; int _rays, _step; Camera _view, _cleared; AudioListener _ears;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (!SoundBank.Instance) { Debug.LogWarning("No SoundBank in Resources: the game is silent"); return; }
            var go = new GameObject("Audio"); DontDestroyOnLoad(go); Services.Audio = Instance = go.AddComponent<AudioService>();
        }

        void Awake()
        {
            _bank = SoundBank.Instance; for (var i = 0; i < _voices.Length; i++) _voices[i] = new Voice(transform, i); for (var i = 0; i < _emitters.Length; i++) _emitters[i] = new Emitter();
            var ear = new GameObject("Ear"); Ear = ear.transform; Ear.SetParent(transform, false); _ears = ear.AddComponent<AudioListener>(); Limiter = ear.AddComponent<MasterLimiter>();
            Room = ear.AddComponent<Acoustics>(); Music = gameObject.AddComponent<MusicPlayer>(); gameObject.AddComponent<Ambience>(); gameObject.AddComponent<HouseAmbience>(); gameObject.AddComponent<SoundDirector>();
            var n = System.Enum.GetValues(typeof(SurfaceType)).Length; _walk = new SoundCue[n]; _run = new SoundCue[n]; _impact = new SoundCue[n];
            for (var i = 0; i < n; i++) { var s = ((SurfaceType)i).ToString().ToLowerInvariant(); _walk[i] = _bank.Find($"foot/{s}/walk"); _run[i] = _bank.Find($"foot/{s}/run"); _impact[i] = _bank.Find("impact/" + s); }
            _gear = _bank.Find("foot/gear"); _ricochet = _bank.Find("impact/ricochet"); if (_bank.Has(WhCues.WailerChoke)) { _choke = _bank.Find(WhCues.WailerChoke); _breath = _bank.Find(WhCues.WailerBreath); } if (_bank.Has(WhCues.BursterBurst)) { _burst = _bank.Find(WhCues.BursterBurst); _fuse = _bank.Find(WhCues.BursterFuse); } _mix.Bus = _bus; _mix.Duck = 1f; _mix.TimePitch = 1f; ReadBuses();
            SceneManager.sceneLoaded += OnScene; SceneManager.sceneUnloaded += OnSceneGone;
        }
        void OnDestroy() { SceneManager.sceneLoaded -= OnScene; SceneManager.sceneUnloaded -= OnSceneGone; if (Instance == this) Instance = null; }
        void OnScene(Scene s, LoadSceneMode m) { _view = null; _muffle = _muffleTarget = 0f; foreach (var l in FindObjectsByType<AudioListener>(FindObjectsInactive.Include)) if (l.transform != Ear) l.enabled = false; }
        void OnSceneGone(Scene s) { foreach (var v in _voices) if (!v.Free && v.Cue.bus != AudioBus.Ui) v.FadeOut(0.1f); }

        // ---- IAudioService -----------------------------------------------------------------------
        public void PlayAt(string cue, Vector3 position, float volume = 1f, float pitch = 1f, Transform follow = null) => Play(_bank.Find(cue), position, volume, pitch, follow);
        public void Play2D(string cue, float volume = 1f, float pitch = 1f) { var c = _bank.Find(cue); if (cue == WhCues.Waltz && c != null && c.clips.Length > 0) Music.MakeRoom(c.clips[0].length - 3f); if (c != null) Begin(c, Vector3.zero, true, volume, pitch); }
        public IAudioLoop PlayLoop(string cue, Vector3 position, Transform follow = null, float volume = 1f)
        {
            var c = _bank.Find(cue); var v = c == null ? null : Begin(c, position, c.far <= 0f, volume, 1f, follow, fadeIn: 0.12f, loop: true); return new Loop(v, volume * Gain(c));
        }
        public void PlayMusic(string cue, float fade = 1.5f) => Music.Play(cue, fade);
        public void SetMuffle(float amount) => _muffleTarget = Mathf.Clamp01(amount);
        public void Hush(float seconds) => _hushUntil = Now + seconds;
        float _hushUntil = -1f, _hush = 1f;
        public void PlayImpact(SurfaceType surface, Vector3 position)
        {
            Play(_impact[(int)surface], position); if (surface is SurfaceType.Metal or SurfaceType.Concrete or SurfaceType.Brick && Random.value < 0.12f) Play(_ricochet, position);
        }
        public void PlayFootstep(SurfaceType surface, Vector3 position, float loudness, bool firstPerson)
        {
            var run = loudness >= 0.6f; var c = (run ? _run : _walk)[(int)surface]; if (c == null) return; var level = Mathf.Clamp(loudness, 0.15f, 1f); level = run ? level : Mathf.Min(1f, level * 1.6f);
            if (!firstPerson) { Play(c, position, level); return; }
            _step ^= 1; Begin(c, position, true, level * 0.7f, 1f, pan: _step == 0 ? -0.18f : 0.18f); if (run && _gear != null) Begin(_gear, position, true, level, 1f, pan: _step == 0 ? 0.12f : -0.12f);
        }

        public void PlayShot(WeaponDef weapon, Vector3 position, bool firstPerson, bool suppressed = false, bool upgraded = false)
        {
            if (HudState.Quiet) return;
            if (!weapon) return; var plain = weapon.plain ? weapon.plain : weapon; if (!_guns.TryGetValue(plain, out var gun)) _guns[plain] = gun = new Gun(_bank, plain);
            if (firstPerson)
            {
                _own.Choke(0.045f); _own.Add(Begin(suppressed ? gun.Quiet : gun.Fire, position, true, 1f, 1f, noDuck: true));
                if (upgraded) _own.Extra(Begin(gun.Forge, position, true, 1f, 1f, noDuck: true)); if (suppressed) return;
                _own.Tail(Begin(Room.Indoor > 0.5f ? gun.TailIndoor : Room.Open > 0.5f ? gun.TailOpen : gun.TailTown, position, true, 1f, 1f, noDuck: true)); return;
            }
            var e = EmitterFor(weapon, position); e.Choke(0.06f); if (suppressed) { e.Add(Play(gun.Quiet3p, position)); return; }
            var d = Vector3.Distance(position, _mix.Ear); var near = gun.Fire3p; if (near == null) return; var delay = near.delay ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(45f, 75f, d)) * d / 343f : 0f;
            // In a big firefight the two nearest shooters stay at full level and the rest sink into the background. Otherwise the master limiter would turn everything down, the player's own gun included.
            var nearer = 0; foreach (var x in _emitters) if (x != e && Now - x.Time < 0.35f && (x.Position - _mix.Ear).sqrMagnitude < d * d) nearer++; var level = 1f / (1f + 0.42f * Mathf.Max(0, nearer - 1));
            if (d < near.farTo) { var v = Begin(near, position, false, level, 1f, delay: delay); e.Add(v); Band(v, near, false); if (upgraded) e.Extra(Begin(gun.Forge3p, position, false, 1f, 1f, delay: delay)); }
            if (d > near.farFrom) { var v = Begin(gun.Far, position, false, level, 1f, delay: delay); e.Tail(v); Band(v, near, true); }
        }

        // ---- playing -----------------------------------------------------------------------------
        static float Gain(SoundCue c) => c == null ? 0f : Mathf.Pow(10f, c.volume / 20f);
        static void Band(Voice v, SoundCue near, bool far) { if (v == null) return; v.BandFrom = near.farFrom; v.BandTo = near.farTo; v.IsFar = far; }

        internal Voice Play(SoundCue c, Vector3 at, float volume = 1f, float pitch = 1f, Transform follow = null)
        {
            if (c == null) return null; if (c.far <= 0f) return Begin(c, at, true, volume, pitch, follow);
            var d = Vector3.Distance(at, _mix.Ear); var delay = c.delay ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(45f, 75f, d)) * d / 343f : 0f;
            if (string.IsNullOrEmpty(c.farCue)) return Begin(c, at, false, volume, pitch, follow, delay: delay);
            Voice v = null; if (d < c.farTo) { v = Begin(c, at, false, volume, pitch, follow, delay: delay); Band(v, c, false); if (v == null) return null; }
            if (d > c.farFrom) { var f = Begin(_bank.Find(c.farCue), at, false, volume, pitch, follow, delay: delay); Band(f, c, true); v ??= f; }
            else if (_bank.Find(c.farCue) is { } quiet) _lastPlayed[quiet] = Now;   // whoever also asks for the far version of this bang does not get it twice
            return v;
        }

        internal Voice Begin(SoundCue c, Vector3 at, bool flat, float volume, float pitch, Transform follow = null, float delay = 0f, float fadeIn = 0f, float pan = 0f, bool noDuck = false, bool loop = false)
        {
            if (c == null || c.clips.Length == 0) return null; var now = Now;
            if (c.gap > 0f) { if (_lastPlayed.TryGetValue(c, out var last) && now - last < c.gap) return null; _lastPlayed[c] = now; }
            if (c == _choke) Silence(_breath, at); else if (c == _burst) Silence(_fuse, at);
            // How loud will it be? Do not spend a voice on what nobody can hear.
            var level = Gain(c) * volume; var heard = level; if (!flat) { heard *= Voice.Falloff(Vector3.Distance(at, _mix.Ear), c.near, c.far); if (heard < 0.002f && !loop) return null; }
            var v = Take(c, heard, loop); if (v == null) return null;
            int i; var known = _lastClip.TryGetValue(c, out var prev);
            if (c.inOrder > 0f) { i = known && _lastTurn.TryGetValue(c, out var turn) && now - turn < c.inOrder ? (prev + 1) % c.clips.Length : 0; _lastTurn[c] = now; }
            else { i = c.clips.Length == 1 ? 0 : Random.Range(0, c.clips.Length); if (known && prev == i) i = (i + 1) % c.clips.Length; }
            _lastClip[c] = i; var clip = c.clips[i]; if (!clip) return null;
            if (c.volumeJitter > 0f) level *= Mathf.Pow(10f, Random.Range(-c.volumeJitter, c.volumeJitter) / 20f); if (c.pitchJitter > 0f) pitch *= Mathf.Pow(2f, Random.Range(-c.pitchJitter, c.pitchJitter) / 12f);
            v.Play(c, clip, at, flat, level, pitch, pan, follow, delay, fadeIn, loop); v.NoDuck = noDuck || c.duck > 0f;
            if (c.duck > 0f) { var amount = c.duck * Mathf.Clamp01(heard * 2.5f); if (amount > _duckDb) { _duckDb = amount; _duckHold = 0.09f; } }
            if (!flat && c.bus != AudioBus.Ui) { v.OcclusionTarget = v.Occlusion = Muffled(c, at); v.NextCheck = now + 0.3f; }
            v.Tick(0f, _mix); v.Begin(delay); return v;
        }

        /// <summary>Cuts off the nearest voice of this cue: a breath that is choked, a fuse that has done its work.</summary>
        void Silence(SoundCue c, Vector3 at)
        {
            Voice best = null; var near = 16f; foreach (var v in _voices) if (!v.Free && !v.Dying && v.Cue == c && (v.Tf.position - at).sqrMagnitude is var d && d < near) { near = d; best = v; } best?.FadeOut(0.04f);
        }

        Voice Take(SoundCue c, float heard, bool loop)
        {
            Voice free = null, weakest = null, same = null; var active = 0; var count = 0; var score = float.MaxValue;
            foreach (var v in _voices)
            {
                if (v.Free) { free ??= v; continue; } if (v.Dying) continue; active++;
                if (v.Cue == c) { count++; if (same == null || v.Start < same.Start) same = v; }
                var s = v.Cue.priority + Mathf.Min(1f, v.Audible) + (v.Src.loop ? 2f : 0f); if (s < score) { score = s; weakest = v; }
            }
            if (count >= c.max && same != null) { if (loop) return null; same.FadeOut(0.03f); active--; }
            else if (active >= MaxVoices) { if (score > c.priority + Mathf.Min(1f, heard)) return null; weakest.FadeOut(0.02f); }
            if (free == null) { foreach (var v in _voices) if (v.Dying) { free = v; break; } free ??= weakest; free?.Cut(); }
            return free;
        }

        /// <summary>0 = clear, 1 = behind a wall. Thunder, sirens and gulls come from all over the sky and bend around buildings: only a roof overhead dulls those.</summary>
        float Muffled(SoundCue c, Vector3 at) => c.clear ? 0f : c.bus == AudioBus.Ambience && c.near >= 20f ? Room.Indoor : Blocked(at) ? 1f : 0f;
        /// <summary>Seconds since anyone played this cue.</summary>
        internal float SinceLast(string cue) => _bank.Find(cue) is { } c && _lastPlayed.TryGetValue(c, out var t) ? Now - t : float.MaxValue;
        bool Blocked(Vector3 at)
        {
            if (_rays >= RaysPerFrame * 3) return false; _rays++; var to = at - _mix.Ear; var d = to.magnitude; if (d < 1.5f) return false;
            return Physics.Raycast(_mix.Ear, to / d, d - 0.6f, Layers.SightMask, QueryTriggerInteraction.Ignore);
        }

        // ---- every frame -------------------------------------------------------------------------
        /// <summary>Everything that belongs to the place, beds and single sounds alike. HouseAmbience takes it down when the house holds its breath.</summary>
        internal float PlaceLevel = 1f;
        void ReadBuses()
        {
            var s = GameSettings.Data; var quiet = Application.isBatchMode && SilenceBatchRuns; AudioListener.volume = quiet ? 0f : s.master * s.master;
            _bus[(int)AudioBus.Sfx] = _bus[(int)AudioBus.Ui] = s.sfx * s.sfx; _bus[(int)AudioBus.Voice] = s.voice * s.voice; _bus[(int)AudioBus.Music] = s.music * s.music; _bus[(int)AudioBus.Ambience] = s.sfx * s.sfx * PlaceLevel;
        }
        internal float BusGain(AudioBus b) => _bus[(int)b] * (b == AudioBus.Ui ? 1f : _mix.Duck) * (1f - 0.5f * _muffle);
        internal float Muffle => _muffle;

        void LateUpdate()
        {
            var dt = Dt; Now += dt; ReadBuses(); var paused = Time.timeScale <= 0f; if (AudioListener.pause != paused) AudioListener.pause = paused;
            var view = Local.View ? Local.View : _view ? _view : _view = Camera.main;
            if (view)
            {
                Ear.SetPositionAndRotation(view.transform.position, view.transform.rotation);
                // Cameras may bring a listener of their own (kill cam, spectator). There is only ever one pair of ears: these.
                if (view != _cleared || !_ears.enabled) { _cleared = view; foreach (var l in view.GetComponentsInChildren<AudioListener>(true)) l.enabled = false; _ears.enabled = true; }
            }
            _muffle = Mathf.MoveTowards(_muffle, _muffleTarget, dt * (_muffleTarget > _muffle ? 8f : 1.4f)); if (_duckHold > 0f) _duckHold -= dt; else _duckDb = Mathf.MoveTowards(_duckDb, 0f, dt * Mathf.Max(6f, _duckDb * 3f));
            _mix.Ear = Ear.position; _mix.Forward = Ear.forward; var still = Now < _hushUntil; _hush = Mathf.MoveTowards(_hush, still ? 0.02f : 1f, dt * (still ? 7f : 40f)); _mix.Duck = Mathf.Pow(10f, -_duckDb / 20f) * _hush; _mix.Muffle = _muffle; _mix.TimePitch = Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(Time.timeScale)); _mix.Paused = paused; _rays = 0; ActiveVoices = 0; var now = Now;
            foreach (var v in _voices)
            {
                if (v.Free) continue; if (!v.Tick(dt, _mix)) { v.Cut(); continue; } ActiveVoices++;
                if (v.Src.spatialBlend > 0f && now > v.NextCheck && _rays < RaysPerFrame) { v.OcclusionTarget = Muffled(v.Cue, v.Tf.position); v.NextCheck = now + 0.25f; }
            }
        }

        // ---- guns --------------------------------------------------------------------------------
        Emitter EmitterFor(WeaponDef w, Vector3 p)
        {
            var now = Now; var oldest = _emitters[0];
            foreach (var e in _emitters) { if (e.Weapon == w && now - e.Time < 0.8f && (e.Position - p).sqrMagnitude < 4f) { e.Position = p; e.Time = now; return e; } if (e.Time < oldest.Time) oldest = e; }
            oldest.Forget(); oldest.Weapon = w; oldest.Position = p; oldest.Time = now; return oldest;
        }

        /// <summary>Someone who is shooting. A new shot fades the one before last, so full-auto fire never piles up voices.</summary>
        class Emitter
        {
            public WeaponDef Weapon; public Vector3 Position; public float Time = -99f; VoiceRef _last, _older, _extra, _tail;
            public void Choke(float fade) { _older.Voice?.FadeOut(fade); _older = _last; _last = default; }
            public void Add(Voice v) => _last = new VoiceRef(v);
            public void Extra(Voice v) { _extra.Voice?.FadeOut(0.05f); _extra = new VoiceRef(v); }
            public void Tail(Voice v) { if (v == null) return; _tail.Voice?.FadeOut(0.14f); _tail = new VoiceRef(v); }
            public void Forget() => _last = _older = _extra = _tail = default;
        }

        /// <summary>The cues of one weapon, looked up once.</summary>
        class Gun
        {
            public readonly SoundCue Fire, Fire3p, Far, Quiet, Quiet3p, Forge, Forge3p, TailIndoor, TailTown, TailOpen;
            public Gun(SoundBank b, WeaponDef w)
            {
                var id = string.IsNullOrEmpty(w.audioId) ? w.id : w.audioId;
                if (!b.Has($"weapon/{id}/fire")) id = w.weaponClass switch { WeaponClass.AssaultRifle => "carbine", WeaponClass.Smg => "smg9", WeaponClass.Sniper => "longbow", WeaponClass.Shotgun => "spx", WeaponClass.Lmg => "lmg", WeaponClass.Launcher => "gl6", _ => "p9" };
                var k = w.weaponClass switch { WeaponClass.Sniper => "sniper", WeaponClass.Shotgun or WeaponClass.Launcher => "shotgun", WeaponClass.Pistol or WeaponClass.Smg or WeaponClass.Special => "pistol", _ => "rifle" };
                Fire = b.Find($"weapon/{id}/fire"); Fire3p = b.Find($"weapon/{id}/fire_3p"); Far = b.Find($"weapon/{id}/fire_far"); Quiet = b.Find($"suppressed/{k}/fire"); Quiet3p = b.Find($"suppressed/{k}/fire_3p"); Forge = b.Find($"forge/{k}/fire"); Forge3p = b.Find($"forge/{k}/fire_3p");
                TailIndoor = b.Find($"tail/{k}/indoor"); TailTown = b.Find($"tail/{k}/town"); TailOpen = b.Find($"tail/{k}/open");
            }
        }

        class Loop : IAudioLoop
        {
            readonly VoiceRef _r; readonly float _gain; public Loop(Voice v, float gain) { _r = new VoiceRef(v); _gain = gain; }
            public void Stop(float fade = 0.15f) => _r.Voice?.FadeOut(fade);
            public void Set(float volume, float pitch) => _r.Voice?.Set(_gain * volume, pitch);
        }
    }
}
