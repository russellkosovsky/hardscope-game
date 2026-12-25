using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// Remembers the last few seconds of everybody's movements and shots, and plays them back through the eyes of whoever made the kill:
    /// at full speed as a kill cam while the player waits to respawn, in slow motion for the last kill of the match.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public class Replay : MonoBehaviour
    {
        const float Rate = 30f, Before = 2.0f, After = 1.4f; const int Frames = 210, Seats = 18, MaxShots = 512; // twelve friends on one side against six bots
        struct Pose { public Vector3 At, Aim, Velocity; public float Yaw, Eye, Ads, Zoom; public Stance Stance; public bool Alive, Grounded, Sliding; public WeaponDef Weapon; }
        struct Fired { public float Time; public int Seat; public Vector3 Aim; public WeaponDef Weapon; }

        MultiplayerMatch _m; readonly Pose[] _poses = new Pose[Frames * Seats]; readonly float[] _times = new float[Frames]; int _head = -1, _count; float _nextFrame;
        readonly Fired[] _shots = new Fired[MaxShots]; int _shotHead; KillInfo _last, _mine; bool _hasLast;
        readonly SoldierVisual[] _puppets = new SoldierVisual[Seats]; readonly WeaponDef[] _held = new WeaponDef[Seats]; readonly bool[] _down = new bool[Seats]; int _seats;
        KillInfo _kill; int _killer, _victim; float _clock, _end, _shown; bool _slow; Transform _eyes; Camera _cam, _lens; Camera _live, _oldView; IScope _scope; ReplayHud _hud; Vector3 _side;
        ViewmodelRig _gun; AmmoBelt _belt; WeaponDef _gunOf; Matrix4x4 _sightRest; Spring3 _kick, _flip; Vector3 _pace; float _ads, _firedAt = -9f; int _tracer;

        public bool Playing { get; private set; }

        public void Begin(MultiplayerMatch m) { _m = m; GameEvents.ShotFired += OnShot; }
        /// <summary>The match went away, perhaps in the middle of a replay. The scene takes bodies, cameras and canvas with it; only what outlives a scene needs putting right.</summary>
        void OnDestroy() { GameEvents.ShotFired -= OnShot; if (!Playing) return; Playing = false; if (_slow) Time.timeScale = 1f; if (Local.View == _cam) Local.View = null; }
        void OnShot(ShotEvent e) { var seat = _m.Everyone.IndexOf(e.Shooter); if (seat is < 0 or >= Seats || !e.Weapon) return; _shots[_shotHead++ % MaxShots] = new Fired { Time = Time.time, Seat = seat, Aim = e.Direction, Weapon = e.Weapon }; }
        /// <summary>Remembers the match's latest kill for the finale, and the player's own latest death for the kill cam: others may die in between.</summary>
        public void Mark(in KillInfo k) { _last = k; _hasLast = true; if (k.Victim.IsLocalPlayer) _mine = k; }

        // ---------------------------------------------------------------- recording
        void Record(float now)
        {
            if (now < _nextFrame) return; _nextFrame = now + 1f / Rate; _head = (_head + 1) % Frames; if (_count < Frames) _count++; _times[_head] = now; var n = Mathf.Min(Seats, _m.Everyone.Count);
            for (var i = 0; i < n; i++)
            {
                var a = _m.Everyone[i]; ref var p = ref _poses[_head * Seats + i]; p.Alive = a.IsAlive; p.At = a.transform.position; p.Aim = a.AimDirection; p.Yaw = Mathf.Atan2(p.Aim.x, p.Aim.z) * Mathf.Rad2Deg; p.Eye = a.EyePosition.y - p.At.y; p.Velocity = a.Velocity; p.Stance = a.Stance; p.Grounded = a.IsGrounded; p.Sliding = a.IsSliding; p.Weapon = a.CurrentWeapon; if (a is BotActor b) { p.Ads = b.Gun.Ads; p.Zoom = Zoom(p.Weapon, p.Ads); } else if (!a.IsLocalPlayer) { p.Ads = a.Aimed; p.Zoom = Zoom(p.Weapon, p.Ads); } else { p.Ads = HudState.AdsProgress; p.Zoom = HudState.Zoom; }
            }
        }
        /// <summary>The two frames around a moment and how far between them it lies.</summary>
        bool Around(float t, out int a, out int b, out float k)
        {
            b = _head; for (var i = 0; i < _count; i++) { a = (_head - i + Frames) % Frames; if (_times[a] <= t) { k = a == b ? 0f : Mathf.InverseLerp(_times[a], _times[b], t); return true; } b = a; }
            a = b; k = 0f; return false;
        }

        // ---------------------------------------------------------------- playing
        public void KillCam(Actor victim) { if (_mine.Victim == victim && Time.time - _mine.Time < 2f && _mine.Killer && _mine.Killer != victim && !Streaks.Owns(_mine.Final.Weapon)) Play(_mine, 1.7f, 0.35f, false); }
        public void FinalKill() { if (_hasLast && _last.Killer && _last.Victim && _last.Killer != _last.Victim && Time.time - _last.Time < Frames / Rate - Before - 0.6f) { Stop(); if (Play(_last, Before, After, true)) GameEvents.Announce("FINAL KILL", _last.Killer.DisplayName, AnnounceKind.Info); } }

        bool Play(in KillInfo kill, float before, float after, bool slow)
        {
            var start = kill.Time - before; if (Playing || !Around(start, out _, out _, out _)) return false;
            _kill = kill; _kill.Final.Collider = null; _killer = _m.Everyone.IndexOf(kill.Killer); _victim = _m.Everyone.IndexOf(kill.Victim); if (_killer < 0 || _victim < 0) return false;
            Playing = true; _slow = slow; _clock = _shown = start; _end = kill.Time + after; _firedAt = -9f; _side = Quaternion.Euler(0, Random.Range(0, 360), 0) * new Vector3(0, 1.4f, 3.4f); _seats = Mathf.Min(Seats, _m.Everyone.Count);
            for (var i = 0; i < _seats; i++) { var a = _m.Everyone[i]; _puppets[i] = BodyPool.Puppet(transform, a.Team, a is BotActor b ? b.Persona.Skin : a is NetActor o ? o.Skin : 0); _held[i] = null; _down[i] = false; _puppets[i].SetVisible(false); }
            Hide(true); if (!_cam) Rig(); _oldView = Local.View; _live = _oldView; _kick = _flip = default;
            if (_live) _live.enabled = false; _eyes.gameObject.SetActive(true); Local.View = _cam; _hud.enabled = slow; return true;
        }
        public void Stop()
        {
            if (!Playing) return; Playing = false; if (_slow) Time.timeScale = 1f; for (var i = 0; i < _seats; i++) { BodyPool.Return(_puppets[i]); _puppets[i] = null; }
            Hide(false); if (_cam) { _eyes.gameObject.SetActive(false); _hud.enabled = false; Scope(null); } if (_live) _live.enabled = true; Local.View = _oldView;
        }
        void Hide(bool on) { if (BotWorld.Exists) foreach (var b in BotWorld.Instance.Bots) if (b.Body) b.Body.SetVisible(!on); if (_m.Net != null) foreach (var a in _m.Everyone) if (a is NetActor n) n.SetVisible(!on); BodyPool.ShowCorpses(!on); Local.Player?.SetHidden(on); }
        /// <summary>The player's own pair of eyes once more (PlayerBuilder): a camera for the world, and one for the gun that sees 4 m far. Only that one opens the window in a dot sight, and it draws the gun as large and as lit as in play. The scope is the player's too.</summary>
        void Rig()
        {
            _eyes = new GameObject("ReplayEyes").transform; _eyes.SetParent(transform, false); _cam = Eye("ReplayCamera", 0.03f, 1200f, ~(1 << Layers.Viewmodel)); _cam.depth = 20; _lens = Eye("ReplayGun", 0.01f, 4f, 1 << Layers.Viewmodel | 1 << Layers.Default);
            var world = _cam.GetUniversalAdditionalCameraData(); var gun = _lens.GetUniversalAdditionalCameraData(); world.volumeLayerMask = gun.volumeLayerMask = ~0; gun.volumeTrigger = _cam.transform; gun.renderType = CameraRenderType.Overlay; gun.SetRenderer(1); gun.renderPostProcessing = true; world.cameraStack.Add(_lens);
            var prefab = Resources.Load<GameObject>("Player"); if (prefab && prefab.GetComponentInChildren<IScope>(true) is Component scope) _scope = Instantiate(scope.gameObject, transform).GetComponent<IScope>(); _hud = gameObject.AddComponent<ReplayHud>(); _hud.enabled = false;
            Camera Eye(string n, float near, float far, int sees) { var c = new GameObject(n).AddComponent<Camera>(); c.transform.SetParent(_eyes, false); c.nearClipPlane = near; c.farClipPlane = far; c.cullingMask = sees; return c; }
        }

        void LateUpdate() { if (_m != null && Time.timeScale > 0f && _m.Phase == MatchPhase.Playing && !(_slow && Playing)) Record(Time.time); }
        /// <summary>Before the bodies pose themselves for this frame.</summary>
        void Update()
        {
            if (!Playing || Time.timeScale == 0f) return;
            // The last kill slows right down as the bullet goes in.
            if (_slow) Time.timeScale = Mathf.Lerp(1f, 0.22f, Mathf.Clamp01(1f - Mathf.Abs(_clock - _kill.Time - 0.12f) / 0.55f) * 1.6f);
            _clock += Time.deltaTime; if (_clock >= _end) { Stop(); return; }
            if (!Around(_clock, out var a, out var b, out var k)) return;
            for (var i = 0; i < _seats; i++) Puppet(i, _poses[a * Seats + i], _poses[b * Seats + i], k);
            for (var i = Mathf.Max(0, _shotHead - MaxShots); i < _shotHead; i++) { var s = _shots[i % MaxShots]; if (s.Time > _shown && s.Time <= _clock) Shoot(s); }
            if (_shown < _kill.Time && _clock >= _kill.Time) { _down[_victim] = true; _puppets[_victim].Die(_kill); Services.Vfx.Blood(_kill.Final.Point, _kill.Final.Normal, _kill.Final.Direction, _kill.Final.Zone, true); }
            _shown = _clock; View(_poses[a * Seats + _killer], _poses[b * Seats + _killer], k);
        }
        void Puppet(int i, in Pose a, in Pose b, float k)
        {
            var p = _puppets[i]; if (_down[i]) return; p.SetVisible(a.Alive && i != _killer); if (!a.Alive) return; if (!b.Alive || (a.At - b.At).sqrMagnitude > 9f) k = 0f;
            if (a.Weapon != _held[i] && a.Weapon) { _held[i] = a.Weapon; p.SetWeapon(a.Weapon); }
            p.transform.SetPositionAndRotation(Vector3.Lerp(a.At, b.At, k), Quaternion.Euler(0, Mathf.LerpAngle(a.Yaw, b.Yaw, k), 0)); var v = Vector3.Lerp(a.Velocity, b.Velocity, k); var fast = new Vector2(v.x, v.z).sqrMagnitude > 38f && a.Stance == Stance.Stand; p.SetLocomotion(v, a.Grounded, a.Stance, fast, a.Sliding); p.SetAim(Vector3.Slerp(a.Aim, b.Aim, k), fast ? 0f : 1f);
        }
        void Shoot(in Fired s)
        {
            var own = s.Seat == _killer; var p = _puppets[s.Seat]; if (!own && _down[s.Seat]) return; var w = s.Weapon; var from = own ? Muzzle() : p.Muzzle ? p.Muzzle.position : p.transform.position + Vector3.up * 1.4f;
            var end = Physics.Raycast(from, s.Aim, out var h, 300f, Layers.SightMask, QueryTriggerInteraction.Ignore) ? h.point : from + s.Aim * 150f; if (w.IsSniper || w.pellets > 1 || _tracer++ % 3 == 0) Services.Vfx.Tracer(from, end, w); Services.Audio.PlayShot(w, from, own, w.quiet);
            if (!own) { p.PlayFire(); if (p.Muzzle) Services.Vfx.MuzzleFlash(p.Muzzle, w, false); return; }
            _firedAt = Time.time; Kick(w); _belt?.Shot(w.ShotInterval); if (!_gun || !_gun.gameObject.activeSelf) return; Services.Vfx.MuzzleFlash(_gun.muzzle, w, true); if (w.rechamberTime <= 0f && w.weaponClass != WeaponClass.Shotgun) Services.Vfx.Shell(_gun.ejectPort, w, _pace, true);
        }

        /// <summary>Where the muzzle shows on the screen, as a point in the world: the gun has a lens of its own. As GunView.MuzzleWorld.</summary>
        Vector3 Muzzle()
        {
            if (!_gun || !_gun.muzzle || !_gun.gameObject.activeInHierarchy) return _eyes.TransformPoint(new Vector3(0f, -0.08f, 0.7f));
            var v = _lens.WorldToViewportPoint(_gun.muzzle.position); return _cam.ViewportToWorldPoint(new Vector3(v.x, v.y, Mathf.Max(0.4f, v.z)));
        }

        void View(in Pose a, in Pose b, float k)
        {
            if (!a.Alive || Streaks.Owns(_kill.Final.Weapon)) // the killer died first, or it came from the sky: watch the victim instead
            {
                var body = _puppets[_victim].transform.position; _eyes.position = body + _side; _eyes.LookAt(body + Vector3.up * 0.9f); _cam.fieldOfView = 50f; if (_gun) _gun.gameObject.SetActive(false); Scope(null); return;
            }
            var jump = !b.Alive || (a.At - b.At).sqrMagnitude > 9f; var at = jump ? a.At : Vector3.Lerp(a.At, b.At, k); var eye = Mathf.Lerp(a.Eye, b.Eye, k); var aim = jump ? a.Aim : Vector3.Slerp(a.Aim, b.Aim, k); var ads = Mathf.Lerp(a.Ads, b.Ads, k); var zoom = Mathf.Lerp(a.Zoom, b.Zoom, k); var w = a.Weapon; _pace = a.Velocity;
            _eyes.SetPositionAndRotation(at + Vector3.up * eye, Quaternion.LookRotation(aim)); _cam.fieldOfView = Zoomed(2f * Mathf.Atan(Half(GameSettings.Data.fov)) * Mathf.Rad2Deg, zoom);
            // The dark edge of a scope lags behind the hand. The climb after a shot is not the hand.
            var turning = jump || Time.time - _firedAt < 0.3f ? Vector2.zero : new Vector2(Mathf.DeltaAngle(a.Yaw, b.Yaw), (b.Aim.y - a.Aim.y) * Mathf.Rad2Deg) * Rate; Scope(w, ads, zoom, turning); Hold(w, ads);
        }
        void Scope(WeaponDef w, float ads = 0f, float zoom = 1f, Vector2 turning = default) => _scope?.Tick(w, ads, zoom, turning, Time.deltaTime);

        /// <summary>Half the height of the picture at one metre, for the field of view in the settings (horizontal at 16:9).</summary>
        static float Half(float fov) => Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * 9f / 16f;
        static float Zoomed(float vertical, float zoom) => 2f * Mathf.Atan(Mathf.Tan(vertical * 0.5f * Mathf.Deg2Rad) / zoom) * Mathf.Rad2Deg;
        /// <summary>How much bigger a bot sees the world with its gun raised this far, by the player's rules (PlayerView.Lens): a scope shows the same picture whatever the field of view in the settings.</summary>
        static float Zoom(WeaponDef w, float ads)
        {
            if (!w) return 1f; var most = Mathf.Max(1f, w.adsZoom); if (!w.scopeOverlay) return Mathf.Pow(most, Mathf.SmoothStep(0f, 1f, ads));
            return Mathf.Pow(most * Half(GameSettings.Data.fov) / Half(80f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(w.scopeInAt - 0.22f, w.scopeInAt + 0.06f, ads)));
        }

        /// <summary>As GunView.Fired.</summary>
        void Kick(WeaponDef w) { var k = w.gunKick; var soft = Mathf.Lerp(1f, 0.4f, _ads); _kick.Kick(new Vector3(0f, k.y * 0.0012f * soft, -k.x * Mathf.Lerp(1f, 0.75f, _ads)) * 100f); _flip.Kick(new Vector3(-k.y, Random.Range(-0.3f, 0.3f) * k.y, Random.value < 0.5f ? -k.z : k.z) * (soft * 85f)); }
        /// <summary>The killer's own gun and hands with its parts and paint, posed from its clips as GunView does it for the player.</summary>
        void Hold(WeaponDef w, float ads)
        {
            if (w != _gunOf)
            {
                if (_gun) Destroy(_gun.gameObject); _gun = null; _belt = null; _gunOf = w; if (!w || !w.viewmodelPrefab) return;
                _gun = Instantiate(w.viewmodelPrefab, _lens.transform).GetComponent<ViewmodelRig>(); GearModels.Dress(_gun, w); foreach (var t in _gun.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layers.Viewmodel; GunPaint.Apply(_gun.gameObject, w); _belt = AmmoBelt.Of(_gun);
                if (_gun.sight) _sightRest = _gun.transform.worldToLocalMatrix * Matrix4x4.TRS(_gun.sight.position, _gun.sight.rotation, Vector3.one);
            }
            _ads = ads; if (!_gun) return; var scoped = w.scopeOverlay && ads >= w.scopeInAt; _gun.gameObject.SetActive(!scoped); _kick.Step(Vector3.zero, 8.5f, 0.52f, Time.deltaTime); _flip.Step(Vector3.zero, 7.5f, 0.5f, Time.deltaTime); if (scoped) return;
            var aim = 1f - Mathf.Pow(1f - ads, 2.4f); var at = Vector3.Lerp(_gun.hipPosition, _gun.adsPosition, aim); var turn = Quaternion.Slerp(Quaternion.Euler(_gun.hipEuler), Quaternion.Euler(_gun.adsEuler), aim); _lens.fieldOfView = Zoomed(_gun.modelFov, Mathf.Lerp(1f, 1.12f, aim));
            var since = Time.time - _firedAt; var shot = _gun.TryGet(VmAction.Fire, out var clip) && since < clip.clip.length; if (_gun.animator && (shot || _gun.TryGet(VmAction.Idle, out clip))) clip.clip.SampleAnimation(_gun.animator.gameObject, shot ? since : _clock % Mathf.Max(0.1f, clip.clip.length));

            // Aimed, the sights stay in front of the eye while the clip shakes the gun.
            var root = _gun.transform; root.localPosition = Vector3.zero; root.localRotation = Quaternion.identity;
            if (_gun.sight) { var fix = _sightRest * (root.worldToLocalMatrix * Matrix4x4.TRS(_gun.sight.position, _gun.sight.rotation, Vector3.one)).inverse; var hold = aim * (shot ? 0.82f : 1f); at += turn * (fix.GetPosition() * hold); turn *= Quaternion.Slerp(Quaternion.identity, fix.rotation, hold); }
            at += _kick.Value; var pivot = Vector3.Lerp(new Vector3(0.09f, -0.13f, 0.26f), new Vector3(0f, -0.03f, 0.12f), aim); var flip = Quaternion.Euler(_flip.Value); root.localPosition = pivot + flip * (at - pivot); root.localRotation = flip * turn; _belt?.Tick(Time.deltaTime, 99, 99, false);
        }
    }
}
