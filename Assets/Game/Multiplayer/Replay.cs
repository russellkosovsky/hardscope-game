using System.Collections.Generic;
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
        const float Rate = 60f, Before = 2.0f, After = 1.4f, CamBefore = 3.0f, CamAfter = 1.45f, Settle = 0.2f; const int Frames = 540, Seats = 18, MaxShots = 512; // twelve friends on one side against six bots
        struct Pose { public Vector3 At, Aim, Velocity; public float Yaw, Eye, Ads, Zoom; public Stance Stance; public bool Alive, Grounded, Sliding; public WeaponDef Weapon; }
        struct Fired { public float Time; public int Seat; public Vector3 Aim; public WeaponDef Weapon; }

        MultiplayerMatch _m; readonly Pose[] _poses = new Pose[Frames * Seats]; readonly float[] _times = new float[Frames]; int _head = -1, _count; float _nextFrame;
        readonly Fired[] _shots = new Fired[MaxShots]; int _shotHead; KillInfo _last, _mine; bool _hasLast; readonly KillInfo[] _fallen = new KillInfo[32]; int _fallHead; readonly (float Time, int Seat, ActEvent Act)[] _acts = new (float, int, ActEvent)[128]; int _actHead;
        readonly SoldierVisual[] _puppets = new SoldierVisual[Seats]; readonly Dictionary<Actor, SoldierVisual> _bodies = new(); readonly float[] _downAt = new float[Seats]; readonly WeaponDef[] _held = new WeaponDef[Seats]; readonly bool[] _down = new bool[Seats]; int _seats;
        KillInfo _kill; int _killer, _victim; float _clock, _end, _shown; bool _slow; Transform _eyes; Camera _cam, _lens; Camera _live, _oldView; IScope _scope; ReplayHud _hud; Vector3 _side;
        sealed class Gun { public ViewmodelRig Rig; public AmmoBelt Belt; public Matrix4x4 Rest; } readonly Dictionary<WeaponDef, Gun> _guns = new(); ViewmodelRig _gun; AmmoBelt _belt; WeaponDef _gunOf; Matrix4x4 _sightRest; ActEvent _act; float _actAt = -9f, _walked; Spring3 _kick, _flip; Vector3 _pace; float _ads, _firedAt = -9f; int _tracer;

        public bool Playing { get; private set; }
        /// <summary>The moment of the match that is on the screen.</summary>
        public float Clock => _clock;
        /// <summary>Seconds until the kill cam is over, 0 when none runs.</summary>
        public float Left => Playing && !_slow ? Mathf.Max(0f, _end - _clock) : 0f;

        public void Begin(MultiplayerMatch m) { _m = m; GameEvents.ShotFired += OnShot; GameEvents.Acted += OnAct; }
        /// <summary>The match went away, perhaps in the middle of a replay. The scene takes bodies, cameras and canvas with it; only what outlives a scene needs putting right.</summary>
        void OnDestroy() { GameEvents.ShotFired -= OnShot; GameEvents.Acted -= OnAct; if (_small) _small.Release(); if (!Playing) return; Playing = HudState.KillCam = false; if (_slow) Time.timeScale = 1f; if (Local.View == _cam) Local.View = null; }
        void OnShot(ShotEvent e) { var seat = _m.Everyone.IndexOf(e.Shooter); if (seat is < 0 or >= Seats || !e.Weapon) return; _shots[_shotHead++ % MaxShots] = new Fired { Time = Time.time, Seat = seat, Aim = e.Direction, Weapon = e.Weapon }; }
        /// <summary>Remembers the match's latest kill for the finale, and the player's own latest death for the kill cam: others may die in between.</summary>
        void OnAct(ActEvent e) { var seat = _m.Everyone.IndexOf(e.Actor); if (seat is >= 0 and < Seats) _acts[_actHead++ % _acts.Length] = (Time.time, seat, e); }
        public void Mark(in KillInfo k) { var f = k; f.Final.Collider = null; _fallen[_fallHead++ % _fallen.Length] = f; _last = k; _hasLast = true; if (k.Victim.IsLocalPlayer) _mine = k; }

        // ---------------------------------------------------------------- recording
        void Record(float now)
        {
            if (now < _nextFrame - 0.002f) return; _nextFrame = Mathf.Max(now, _nextFrame + 1f / Rate); _head = (_head + 1) % Frames; if (_count < Frames) _count++; _times[_head] = now; var n = Mathf.Min(Seats, _m.Everyone.Count);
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
        public void KillCam(Actor victim) { if (GameSettings.Data.killCams && _mine.Victim == victim && Time.time - _mine.Time < 2f && _mine.Killer && _mine.Killer != victim && !Streaks.Owns(_mine.Final.Weapon)) Play(_mine, CamBefore, CamAfter, false); }
        public void FinalKill() { if (_hasLast && _last.Killer && _last.Victim && _last.Killer != _last.Victim && Time.time - _last.Time < Frames / Rate - Before - 0.6f) { Stop(); if (Play(_last, Before, After, true)) GameEvents.Announce("FINAL KILL", _last.Killer.DisplayName, AnnounceKind.Info); } }

        bool Play(in KillInfo kill, float before, float after, bool slow)
        {
            if (Playing || _count == 0) return false; _kill = kill; _kill.Final.Collider = null; _killer = _m.Everyone.IndexOf(kill.Killer); _victim = _m.Everyone.IndexOf(kill.Victim); if (_killer is < 0 or >= Seats || _victim is < 0 or >= Seats) return false;
            // Not further back than is remembered, and not into the life the killer had before this one.
            var start = Mathf.Max(kill.Time - before, _times[(_head - _count + 1 + Frames) % Frames] + 0.01f); var first = start; start = Path(start, kill.Time); if (start > kill.Time - 0.8f) { _n = 0; start = first; } // his grenade outlived him, and he has only just come back
             if (_n == 0) for (var i = 0; i < _count; i++) { var f = (_head - i + Frames) % Frames; if (_times[f] >= kill.Time - 0.02f) continue; if (!_poses[f * Seats + _victim].Alive) { start = Mathf.Max(start, _times[f] + 0.05f); break; } if (_times[f] < start) break; } // the victim's own last life, watched from outside
            if (start > kill.Time - 0.3f) return false;
            if (_drill != null) { StopCoroutine(_drill); _drill = null; } if (!_cam) Rig(); _cam.targetTexture = null;
            Playing = true; _slow = slow; HudState.KillCam = !slow; _clock = _shown = start; _end = kill.Time + after; _firedAt = _actAt = -9f; _walked = 0f; _seats = Mathf.Min(Seats, _m.Everyone.Count);
            for (var i = 0; i < _seats; i++) { var p = _puppets[i] = Body(_m.Everyone[i]); p.gameObject.SetActive(true); p.Revive(); p.SetVisible(false); _held[i] = null; _down[i] = false; }
            if (_n == 0) Side(); Hide(true); _oldView = Local.View; _live = _oldView; _kick = _flip = default;
            if (_live) _live.enabled = false; _eyes.gameObject.SetActive(true); Local.View = _cam; _hud.enabled = slow; return true;
        }
        public void Stop()
        {
            if (!Playing) return; Playing = HudState.KillCam = false; if (_slow) Time.timeScale = 1f; for (var i = 0; i < _seats; i++) { if (_puppets[i]) { _puppets[i].SetVisible(false); _puppets[i].gameObject.SetActive(false); } _puppets[i] = null; }
            Hide(false); if (_cam) { _eyes.gameObject.SetActive(false); _hud.enabled = false; Scope(null); } if (_live) _live.enabled = true; Local.View = _oldView;
        }
        void Hide(bool on)
        {
            if (BotWorld.Exists) foreach (var b in BotWorld.Instance.Bots) if (b.Body) b.Body.SetVisible(!on); if (_m.Net != null) foreach (var a in _m.Everyone) if (a is NetActor n) n.SetVisible(!on);
            BodyPool.ShowCorpses(!on); Local.Player?.SetHidden(on); _living = Living();
        }
        /// <summary>The match goes on meanwhile. Whoever comes back or falls in it would stand in the picture as a second man.</summary>
        int _living; int Living() { var h = BodyPool.Falls; for (var i = 0; i < _m.Everyone.Count; i++) h = h * 31 + (_m.Everyone[i].IsAlive ? 1 : 2); return h; }

        // ---------------------------------------------------------------- made beforehand, so that nothing stops when the first replay begins
        Coroutine _drill; RenderTexture _small;
        SoldierVisual Body(Actor a) { if (_bodies.TryGetValue(a, out var p) && p) return p; return _bodies[a] = BodyPool.Puppet(transform, a.Team, a is BotActor b ? b.Persona.Skin : a is NetActor o ? o.Skin : 0); }
        void Start() => _drill = StartCoroutine(Drill());
        /// <summary>During the countdown: a body for everybody and every gun that is about, one a picture, each drawn once where nobody sees it.</summary>
        System.Collections.IEnumerator Drill()
        {
            var m = GetComponent<MultiplayerMatch>(); while (m.Phase == MatchPhase.Loading) yield return null; yield return null; if (!GameSettings.Data.killCams) yield break;
            Rig(); _small = new RenderTexture(256, 166, 24, RenderTextureFormat.DefaultHDR); _cam.targetTexture = _small; _eyes.SetPositionAndRotation(new Vector3(0f, -700f, 0f), Quaternion.identity); _eyes.gameObject.SetActive(true);
            foreach (var a in m.Everyone.ToArray()) if (a) { if (!_bodies.ContainsKey(a)) { var p = Body(a); p.transform.position = new Vector3(0f, -701f, 4f); yield return null; if (p) { p.SetVisible(false); p.gameObject.SetActive(false); } } if (a.CurrentWeapon && !_guns.ContainsKey(a.CurrentWeapon)) { Hold(a.CurrentWeapon, 0f); yield return null; } }
            _eyes.gameObject.SetActive(false); _cam.targetTexture = null; _small.Release(); _drill = null;
        }

        // ---------------------------------------------------------------- the killer's eyes
        const int Longest = 420; readonly Vector3[] _rawAt = new Vector3[Longest], _eyeAt = new Vector3[Longest]; readonly Vector2[] _rawLook = new Vector2[Longest], _look = new Vector2[Longest]; float _from; int _n;
        /// <summary>
        /// Where the killer's eyes were and where they looked, 60 times a second, with the trembling and the whipping of a bot's hand taken out: every moment is the mean of its neighbours before and after, so nothing lags.
        /// Close to a shot few neighbours count, and the sights stay on what was hit. Returns when it begins; _n is 0 if the killer was dead before the kill: then the victim is watched instead.
        /// </summary>
        float Path(float start, float kill)
        {
            _n = 0; var stop = Mathf.Min(kill + Settle + 0.12f, _times[_head]); if (Streaks.Owns(_kill.Final.Weapon) || !Around(kill, out var a, out _, out _) || !_poses[a * Seats + _killer].Alive) return start;
            Pose last = default; var any = false;
            for (var t = start; t <= stop && _n < Longest; t += 1f / Rate)
            {
                Around(t, out a, out var b, out var k); ref var p = ref _poses[a * Seats + _killer]; ref var q = ref _poses[b * Seats + _killer]; var alive = p.Alive && q.Alive;
                if (!alive || any && (p.At - last.At).sqrMagnitude > 4f) { if (t > kill) break; _n = 0; any = false; if (!alive) continue; }
                if (_n == 0) _from = t; var aim = Vector3.Slerp(p.Aim, q.Aim, k); var look = new Vector2(Mathf.Atan2(aim.x, aim.z), Mathf.Atan2(aim.y, new Vector2(aim.x, aim.z).magnitude)) * Mathf.Rad2Deg; if (_n > 0) look.x = _rawLook[_n - 1].x + Mathf.DeltaAngle(_rawLook[_n - 1].x, look.x); if (t > kill + 0.03f && _n > 0) look = _rawLook[_n - 1]; // the eyes stay with the one who falls
                _rawLook[_n] = look; _rawAt[_n] = Vector3.Lerp(p.At, q.At, k) + Vector3.up * Mathf.Lerp(p.Eye, q.Eye, k); _n++; last = p; any = true;
            }
            if (_n == 0) return start; var hand = _m.Everyone[_killer] is not BotActor; // a person's hand is calm enough by itself
            for (var i = 0; i < _n; i++)
            {
                var near = Mathf.Exp(-Sq((_from + i / Rate - kill) / 0.15f)); for (var s = Mathf.Max(0, _shotHead - MaxShots); s < _shotHead; s++) { var f = _shots[s % MaxShots]; if (f.Seat == _killer) near = Mathf.Max(near, Mathf.Exp(-Sq((_from + i / Rate - f.Time) / 0.15f))); }
                var wide = (hand ? Mathf.Lerp(0.04f, 0.015f, near) : Mathf.Lerp(0.13f, 0.03f, near)) * Rate; Vector2 look = default; Vector3 at = default; float w = 0f, v = 0f; for (var j = Mathf.Max(0, i - 24); j <= Mathf.Min(_n - 1, i + 24); j++) { var x = Mathf.Exp(-0.5f * Sq((j - i) / wide)); look += _rawLook[j] * x; w += x; x = Mathf.Exp(-0.5f * Sq((j - i) / (0.06f * Rate))); at += _rawAt[j] * x; v += x; }
                _look[i] = look / w; _eyeAt[i] = at / v;
            }
            return Mathf.Max(start, _from);
        }
        static float Sq(float x) => x * x;
        /// <summary>After the kill the killer turns to the next one within a blink. The replay comes to rest on this one instead: its time runs out softly.</summary>
        float Resting(float t) => t <= _kill.Time ? t : _kill.Time + Settle * (1f - Mathf.Exp((_kill.Time - t) / Settle));
        float _reach;
        /// <summary>From where the victim is watched when the killer's eyes cannot be had: the side with most room.</summary>
        void Side()
        {
            Around(_kill.Time - 0.05f, out var a, out _, out _); var body = _poses[a * Seats + _victim].At + Vector3.up * 1.1f; var best = 0f; var turn = Random.Range(0, 360); _side = new Vector3(0f, 0.35f, 1f).normalized;
            for (var i = 0; i < 12; i++) { var d = Quaternion.Euler(0f, turn + i * 30f, 0f) * new Vector3(0f, 0.35f, 1f).normalized; var room = Physics.SphereCast(body, 0.2f, d, out var h, 3.8f, Layers.MoveMask, QueryTriggerInteraction.Ignore) ? h.distance : 3.8f; if (room > best + 0.05f) { best = room; _side = d; } } _reach = best; _chase = Vector3.zero;
        }
        Vector3 _chase;
        /// <summary>The player's own pair of eyes once more (PlayerBuilder): a camera for the world, and one for the gun that sees 4 m far. Only that one opens the window in a dot sight, and it draws the gun as large and as lit as in play. The scope is the player's too.</summary>
        void Rig()
        {
            _eyes = new GameObject("ReplayEyes").transform; _eyes.SetParent(transform, false); _cam = Eye("ReplayCamera", 0.03f, 1200f, ~(1 << Layers.Viewmodel)); _cam.depth = 20; _lens = Eye("ReplayGun", 0.01f, 4f, 1 << Layers.Viewmodel | 1 << Layers.Default);
            var world = _cam.GetUniversalAdditionalCameraData(); var gun = _lens.GetUniversalAdditionalCameraData(); world.volumeLayerMask = gun.volumeLayerMask = ~0; gun.volumeTrigger = _cam.transform; gun.renderType = CameraRenderType.Overlay; gun.SetRenderer(1); gun.renderPostProcessing = true; world.cameraStack.Add(_lens);
            var prefab = Resources.Load<GameObject>("Player"); if (prefab && prefab.GetComponentInChildren<IScope>(true) is Component scope) _scope = Instantiate(scope.gameObject, transform).GetComponent<IScope>(); _hud = gameObject.AddComponent<ReplayHud>(); _hud.enabled = false;
            Camera Eye(string n, float near, float far, int sees) { var c = new GameObject(n).AddComponent<Camera>(); c.transform.SetParent(_eyes, false); c.nearClipPlane = near; c.farClipPlane = far; c.cullingMask = sees; return c; }
        }

        void LateUpdate() { if (Playing && Living() != _living) Hide(true); if (_m != null && Time.timeScale > 0f && _m.Phase == MatchPhase.Playing && !(_slow && Playing)) Record(Time.time); }
        /// <summary>Before the bodies pose themselves for this frame.</summary>
        void Update()
        {
            if (!Playing || Time.timeScale == 0f) return;
            // The last kill slows right down as the bullet goes in.
            if (_slow) Time.timeScale = Mathf.Lerp(1f, 0.22f, Mathf.Clamp01(1f - Mathf.Abs(_clock - _kill.Time - 0.12f) / 0.55f) * 1.6f);
            _clock += Time.deltaTime * (_slow ? 1f : 1f - 0.45f * Mathf.Exp(-Sq((_clock - _kill.Time) / 0.16f))); if (_clock >= _end) { Stop(); return; }
            if (!Around(_clock, out var a, out var b, out var k)) return;
            for (var i = 0; i < _seats; i++) Puppet(i, _poses[a * Seats + i], _poses[b * Seats + i], k);
            for (var i = Mathf.Max(0, _shotHead - MaxShots); i < _shotHead; i++) { var s = _shots[i % MaxShots]; if (s.Time > _shown && s.Time <= _clock) Shoot(s); }
            for (var i = Mathf.Max(0, _actHead - _acts.Length); i < _actHead; i++) { var s = _acts[i % _acts.Length]; if (s.Time > _shown && s.Time <= _clock && s.Seat < _seats) Do(s.Seat, s.Act, s.Time); }
            for (var i = Mathf.Max(0, _fallHead - _fallen.Length); i < _fallHead; i++) { var f = _fallen[i % _fallen.Length]; if (f.Time <= _shown || f.Time > _clock) continue; var seat = _m.Everyone.IndexOf(f.Victim); if (seat < 0 || seat >= _seats || seat == _killer || seat == _victim && Mathf.Abs(f.Time - _kill.Time) < 0.05f || _down[seat]) continue; _down[seat] = true; _downAt[seat] = f.Time; _puppets[seat].Die(f); }
            if (_shown < _kill.Time && _clock >= _kill.Time) { _down[_victim] = true; _downAt[_victim] = _kill.Time + 99f; _puppets[_victim].Die(_kill); Services.Vfx.Blood(_kill.Final.Point, _kill.Final.Normal, _kill.Final.Direction, _kill.Final.Zone, true); }
            _shown = _clock; if (_n > 0) Around(Resting(_clock), out a, out b, out k); View(_poses[a * Seats + _killer], _poses[b * Seats + _killer], k);
        }
        void Puppet(int i, in Pose a, in Pose b, float k)
        {
            var p = _puppets[i]; if (_down[i]) { if (!a.Alive || _clock < _downAt[i] + 0.5f) return; _down[i] = false; _held[i] = null; p.Revive(); }
            var own = i == _killer && _n > 0; if (own || a.Alive) p.SetVisible(a.Alive && !own); if (!a.Alive) return; if (!b.Alive || (a.At - b.At).sqrMagnitude > 9f) k = 0f;
            if (a.Weapon != _held[i] && a.Weapon) { _held[i] = a.Weapon; p.SetWeapon(a.Weapon); }
            p.transform.SetPositionAndRotation(Vector3.Lerp(a.At, b.At, k), Quaternion.Euler(0, Mathf.LerpAngle(a.Yaw, b.Yaw, k), 0)); var v = Vector3.Lerp(a.Velocity, b.Velocity, k); var fast = new Vector2(v.x, v.z).sqrMagnitude > 38f && a.Stance == Stance.Stand; p.SetLocomotion(v, a.Grounded, a.Stance, fast, a.Sliding); p.SetAim(Vector3.Slerp(a.Aim, b.Aim, k), fast ? 0f : 1f);
        }
        /// <summary>A bullet that passes close by the eye would be a white bar across the whole picture.</summary>
        bool Clear(Vector3 from, Vector3 to) { var d = to - from; var eye = _eyes.position - from; var on = Mathf.Clamp01(Vector3.Dot(eye, d) / Mathf.Max(0.01f, d.sqrMagnitude)); return (eye - d * on).sqrMagnitude > 1f; }
        /// <summary>Reloading, a blow, a throw, climbing.</summary>
        void Do(int seat, in ActEvent e, float at)
        {
            if (seat == _killer && _n > 0) { if (at > _kill.Time) return; _act = e; _actAt = at; return; } if (_down[seat]) return; var p = _puppets[seat];
            switch (e.Act) { case BodyAct.Reload: p.PlayReload(e.Seconds); break; case BodyAct.Melee: p.PlayMelee(); break; case BodyAct.Throw: p.PlayThrow(); break; case BodyAct.Climb: p.PlayClimb(e.From, e.To, e.Seconds); break; }
        }
        void Shoot(in Fired s) { HudState.Replaying = true; Again(s); HudState.Replaying = false; }
        void Again(in Fired s)
        {
            var own = s.Seat == _killer && _n > 0; if (s.Seat >= _seats) return; var p = _puppets[s.Seat]; if (!own && _down[s.Seat]) return; var w = s.Weapon; var from = own ? Muzzle() : p.Muzzle ? p.Muzzle.position : p.transform.position + Vector3.up * 1.4f;
            var end = Physics.Raycast(from, s.Aim, out var h, 300f, Layers.SightMask, QueryTriggerInteraction.Ignore) ? h.point : from + s.Aim * 150f; if ((w.IsSniper || w.pellets > 1 || _tracer++ % 3 == 0) && (own || Clear(from, end))) Services.Vfx.Tracer(from, end, w); Services.Audio.PlayShot(w, from, own, w.quiet);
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
            if (_n == 0) // the killer died first, or it came from the sky: watch the victim instead
            {
                var body = _puppets[_victim].transform.position + Vector3.up * 1.1f; _chase = _chase == Vector3.zero ? body : Vector3.Lerp(body, _chase, Mathf.Exp(-Time.deltaTime / 0.12f)); body = _chase;
                var room = Physics.SphereCast(body, 0.2f, _side, out var wall, 3.8f, Layers.MoveMask, QueryTriggerInteraction.Ignore) ? wall.distance : 3.8f; _reach = Mathf.Lerp(room, _reach, Mathf.Exp(-Time.deltaTime / (room < _reach ? 0.06f : 0.4f))); _eyes.position = body + _side * _reach; _eyes.LookAt(body + Vector3.down * 0.2f); _cam.fieldOfView = 50f; if (_gun) _gun.gameObject.SetActive(false); Scope(null); return;
            }
            var x = Mathf.Clamp((Resting(_clock) - _from) * Rate, 0f, _n - 1.001f); var i = (int)x; var j = Mathf.Min(i + 1, _n - 1); var at = Vector3.Lerp(_eyeAt[i], _eyeAt[j], x - i); var look = Vector2.Lerp(_look[i], _look[j], x - i); var ads = Mathf.Lerp(a.Ads, b.Ads, k); var zoom = Mathf.Lerp(a.Zoom, b.Zoom, k); var w = a.Weapon; _pace = a.Velocity;
            _eyes.SetPositionAndRotation(at, Quaternion.Euler(-look.y, look.x, 0f)); _cam.fieldOfView = Zoomed(2f * Mathf.Atan(Half(GameSettings.Data.fov)) * Mathf.Rad2Deg, zoom);
            // The dark edge of a scope lags behind the hand. The climb after a shot is not the hand.
            var turning = Time.time - _firedAt < 0.3f || _clock > _kill.Time ? Vector2.zero : (_look[j] - _look[i]) * Rate; if (a.Grounded && !a.Sliding && _clock < _kill.Time) _walked += new Vector2(_pace.x, _pace.z).magnitude * Time.deltaTime; Scope(w, ads, zoom, turning); Hold(w, ads);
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
                if (_gun) _gun.gameObject.SetActive(false); _gun = null; _belt = null; _gunOf = w; if (!w || !w.viewmodelPrefab) return; if (_guns.TryGetValue(w, out var made)) { _gun = made.Rig; _belt = made.Belt; _sightRest = made.Rest; } else {
                _gun = Instantiate(w.viewmodelPrefab, _lens.transform).GetComponent<ViewmodelRig>(); GearModels.Dress(_gun, w); foreach (var t in _gun.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layers.Viewmodel; GunPaint.Apply(_gun.gameObject, w); _belt = AmmoBelt.Of(_gun);
                if (_gun.sight) _sightRest = _gun.transform.worldToLocalMatrix * Matrix4x4.TRS(_gun.sight.position, _gun.sight.rotation, Vector3.one); _guns[w] = new Gun { Rig = _gun, Belt = _belt, Rest = _sightRest }; }
            }
            _ads = ads; if (!_gun) return; var scoped = w.scopeOverlay && ads >= w.scopeInAt; _gun.gameObject.SetActive(!scoped); _kick.Step(Vector3.zero, 8.5f, 0.52f, Time.deltaTime); _flip.Step(Vector3.zero, 7.5f, 0.5f, Time.deltaTime); if (scoped) return;
            var aim = 1f - Mathf.Pow(1f - ads, 2.4f); var at = Vector3.Lerp(_gun.hipPosition, _gun.adsPosition, aim); var turn = Quaternion.Slerp(Quaternion.Euler(_gun.hipEuler), Quaternion.Euler(_gun.adsEuler), aim); _lens.fieldOfView = Zoomed(_gun.modelFov, Mathf.Lerp(1f, 1.12f, aim));
            var since = Time.time - _firedAt; var shot = _gun.TryGet(VmAction.Fire, out var clip) && since < clip.clip.length; var doing = !shot && _clock - _actAt < _act.Seconds && _clock >= _actAt && _act.Act is BodyAct.Reload or BodyAct.Melee && _gun.TryGet(_act.Act == BodyAct.Melee ? VmAction.Melee : VmAction.Reload, out clip); if (_gun.animator && doing) clip.clip.SampleAnimation(_gun.animator.gameObject, (_clock - _actAt) / _act.Seconds * clip.clip.length); else if (_gun.animator && (shot || _gun.TryGet(VmAction.Idle, out clip))) clip.clip.SampleAnimation(_gun.animator.gameObject, shot ? since : _clock % Mathf.Max(0.1f, clip.clip.length));

            // Aimed, the sights stay in front of the eye while the clip shakes the gun.
            var root = _gun.transform; root.localPosition = Vector3.zero; root.localRotation = Quaternion.identity;
            if (_gun.sight) { var fix = _sightRest * (root.worldToLocalMatrix * Matrix4x4.TRS(_gun.sight.position, _gun.sight.rotation, Vector3.one)).inverse; var hold = aim * (shot ? 0.82f : doing ? 0f : 1f); at += turn * (fix.GetPosition() * hold); turn *= Quaternion.Slerp(Quaternion.identity, fix.rotation, hold); }
            var sway = (1f - aim) * Mathf.Clamp01(_pace.magnitude / 4f); at += new Vector3(Mathf.Sin(_walked * 2.1f) * 0.006f, -Mathf.Abs(Mathf.Cos(_walked * 2.1f)) * 0.008f, 0f) * sway; at += _kick.Value; var pivot = Vector3.Lerp(new Vector3(0.09f, -0.13f, 0.26f), new Vector3(0f, -0.03f, 0.12f), aim); var flip = Quaternion.Euler(_flip.Value); root.localPosition = pivot + flip * (at - pivot); root.localRotation = flip * turn; _belt?.Tick(Time.deltaTime, 99, 99, false);
        }
    }
}
