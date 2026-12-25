using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A soldier. Mocap drives hips and legs; the torso, head and arms are then aimed at the real target: the weapon is placed first, along the aim, and both hands are brought to it,
    /// so every gun is held properly at every angle and in every stance.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public partial class SoldierBody : SoldierVisual
    {
        [SerializeField] Animator animator;
        [SerializeField] BodyRig rig;
        [SerializeField] ClipSet clips;
        [SerializeField] Ragdoll ragdoll;
        [SerializeField] Hitbox[] hitboxes;
        [SerializeField] Transform bareMuzzle;
        [SerializeField] BodyAsset[] alpha, bravo;

        static readonly string[] Dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        // Reference-pose hand frames: +Z wrist to knuckles, +Y back of the hand.
        static readonly Quaternion RightHandRef = Quaternion.LookRotation(new Vector3(0.615f, -0.722f, 0.317f), new Vector3(0.774f, 0.63f, -0.066f)), LeftHandRef = Quaternion.LookRotation(new Vector3(-0.615f, -0.722f, 0.317f), new Vector3(-0.774f, 0.63f, -0.066f));
        static readonly Vector3 RightElbow = new(-0.684f, -0.715f, -0.144f), LeftElbow = new(-0.684f, 0.715f, 0.144f), RightCurl = new Vector3(0.0014f, -0.0085f, -0.0647f).normalized, LeftCurl = new Vector3(-0.0014f, -0.0085f, -0.0647f).normalized;

        ClipPlayer _player; readonly int[] _run = new int[8], _walk = new int[8], _crouch = new int[8]; int _sprintN, _sprintNE, _sprintNW, _idle, _crouchIdle, _air, _proneIdle, _proneCrawl, _slide;
        readonly Dictionary<WeaponDef, WorldWeapon> _guns = new(); WorldWeapon _gun; WeaponDef _def; HoldStyle _hold = HoldStyle.For(WeaponClass.AssaultRifle);

        Vector3 _velocity, _smoothVelocity, _aim; bool _grounded = true, _sprinting, _sliding; Stance _stance; float _aimWant, _aimWeight, _sprintWeight, _slideWeight, _proneWeight, _phase, _rate, _idlePhase, _hipYaw, _stepUntil;
        Spring3 _kick; readonly HitReaction _hurt = new(); readonly Climb _climb = new(); readonly Blow _blow = new(); Vector3 _tip; float _reloadAt = -99f, _reloadFor = 1f, _throwAt = -99f, _deadAt; bool _dead, _visible = true, _posed, _near; float _lastStep, _since; int _odd; static int _count;
        GunTake _cycle, _feedIn, _feed, _feedOut, _swap, _swapEmpty, _boltEmpty, _doing, _right; GunTake.Moment _work, _rightWork; float _workAt; bool _empty; readonly Dictionary<WeaponDef, Magazine> _mags = new(); Magazine _mag; float _cycleAt = -99f, _slip, _level, _levelUntil; int _rounds, _spent; Transform _action, _round, _frag; Overarm.Moment _toss; Vector3 _actionAt, _slipAt; Quaternion _slipTurn; bool _busy, _cut;
        bool _blade; readonly FootPlacement _feet = new(); readonly Airborne _fly = new(); Transform _dropped;

        public override Transform Head => rig[Bone.Head];
        public override Transform Muzzle => _gun && _gun.muzzle ? _gun.muzzle : bareMuzzle;
        public BodyRig Rig => rig;
        public Ragdoll Body => ragdoll;

        // ------------------------------------------------------------ set-up
        void Awake() { Setup(); if (!rig.Body) SetSkin(Team.Alpha, 0); }
        void Setup()
        {
            if (_player != null) return;
            _player = new ClipPlayer(animator, clips); animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            for (var i = 0; i < 8; i++) { _run[i] = clips.IndexOf("Run_" + Dirs[i]); _walk[i] = clips.IndexOf("Walk_" + Dirs[i]); _crouch[i] = clips.IndexOf("CrouchWalk_" + Dirs[i]); }
            _sprintN = clips.IndexOf("Sprint_N"); _sprintNE = clips.IndexOf("Sprint_NE"); _sprintNW = clips.IndexOf("Sprint_NW"); _idle = clips.IndexOf("Idle"); _crouchIdle = clips.IndexOf("Crouch_Idle"); _air = clips.IndexOf("Air"); _proneIdle = clips.IndexOf("Prone_Idle"); _proneCrawl = clips.IndexOf("Prone_Crawl"); _slide = clips.IndexOf("Slide");
            Gaits(); _phase = UnityEngine.Random.value; _idlePhase = UnityEngine.Random.value; _aim = transform.forward; _hipYaw = transform.eulerAngles.y; _odd = _count++ & 1; Claim();
        }
        void OnDestroy() { _player?.Dispose(); if (_dropped) Destroy(_dropped.gameObject); foreach (var m in _mags.Values) m?.Destroy(); }
        void OnTransformParentChanged() => Claim();
        void OnDisable() { if (rig.Body) rig.ReferencePose(); }   // joints read their rest pose again when the body is switched back on
        void Claim() { var a = GetComponentInParent<Actor>(); if (a) foreach (var h in hitboxes) h.Owner = a; }

        public override void SetSkin(Team team, int variant)
        {
            Setup(); var set = team == Team.Bravo ? bravo : alpha; if (set.Length == 0) return;
            var v = ((variant % set.Length) + set.Length) % set.Length; rig.Wear(set[v], 1f + ((variant * 7919 & 15) - 7.5f) * 0.0022f);
            rig.Material.SetVector("_GrimeOffset", new Vector4(variant * 0.37f % 1f, variant * 0.61f % 1f, 1.7f, 0)); rig.Material.SetFloat("_Dirt", 0.15f + (variant * 5 & 7) * 0.03f);
        }

        public override void SetWeapon(WeaponDef weapon, bool upgraded = false)
        {
            Setup(); if (_gun) _gun.gameObject.SetActive(false);
            _def = weapon; _gun = null; _mag?.Clear(); _mag = null; if (!weapon) return;
            if (!_guns.TryGetValue(weapon, out _gun) && weapon.worldPrefab)
            {
                _gun = Instantiate(weapon.worldPrefab, transform).GetComponent<WorldWeapon>(); _guns[weapon] = _gun; GearModels.Dress(_gun, weapon);
                foreach (var c in _gun.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            }
            _cycle = weapon.rechamberTime > 0f ? GunTake.Of(weapon, "Rechamber") : null; _feed = weapon.shellReload ? GunTake.Of(weapon, "ReloadLoop") : null; _feedIn = GunTake.Of(weapon, "ReloadStart"); _feedOut = GunTake.Of(weapon, "ReloadEnd"); _spent = 0; _doing = _right = null;
            _swap = weapon.shellReload ? null : GunTake.Of(weapon, "Reload"); _swapEmpty = GunTake.Of(weapon, "ReloadEmpty", false); _boltEmpty = GunTake.Of(weapon, "ReloadEmpty", true); if (_gun && !_mags.TryGetValue(weapon, out _mag)) _mags[weapon] = _mag = Magazine.Of(_gun, weapon);
            _action = _gun ? _gun.transform.Find("Action") : null; if (_action) _actionAt = _action.localPosition; if (!_frag) _frag = Grenade(); if (_feed != null && _gun && !_round) _round = Cartridge.Make(rig[Bone.L_Hand], _gun, weapon, _feed.At(0.42f), LeftHandRef);
            _hold = HoldStyle.For(weapon, _gun); _blade = weapon.weaponClass == WeaponClass.Melee; _tip = _gun && _gun.muzzle ? _gun.muzzle.localPosition : Vector3.zero; if (_blade && _gun && _gun.renderers.Length > 0) { var b = _gun.renderers[0].localBounds; _tip = new Vector3(b.center.x, b.center.y, b.max.z); } if (_gun) { _gun.gameObject.SetActive(_visible); _gun.SetUpgraded(upgraded); }
            if (_gun) GunPaint.Apply(_gun.gameObject, weapon);
            Grip(weapon.weaponClass is WeaponClass.Pistol or WeaponClass.Melee); _reloadAt = _cycleAt = -99f;
        }

        /// <summary>What he holds while he winds up.</summary>
        Transform Grenade()
        {
            var d = WeaponCatalog.Get(LethalType.Frag); if (!d || !d.worldPrefab) return null; var t = Instantiate(d.worldPrefab, rig[Bone.L_Hand]).transform; foreach (var c in t.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            t.localPosition = LeftHandRef * new Vector3(0f, -0.045f, 0.09f); t.localRotation = LeftHandRef; t.gameObject.SetActive(false); return t;
        }

        void Grip(bool small)
        {
            Curl(Bone.R_Index1, RightCurl, 18, 32, 22); Curl(Bone.R_Middle1, RightCurl, 52, 62, 38); Curl(Bone.R_Ring1, RightCurl, 58, 64, 38); Curl(Bone.R_Pinky1, RightCurl, 62, 62, 36); Curl(Bone.R_Thumb1, new Vector3(0.75f, 0.35f, -0.55f).normalized, 4, 22, 24);
            var k = small ? 1.15f : 0.85f; Curl(Bone.L_Index1, LeftCurl, 40 * k, 48 * k, 26); Curl(Bone.L_Middle1, LeftCurl, 46 * k, 50 * k, 28); Curl(Bone.L_Ring1, LeftCurl, 50 * k, 50 * k, 28); Curl(Bone.L_Pinky1, LeftCurl, 52 * k, 48 * k, 26); Curl(Bone.L_Thumb1, new Vector3(-0.75f, 0.35f, -0.55f).normalized, 2, 12, 14);
        }
        void Curl(Bone first, Vector3 axis, float a, float b, float c)
        {
            var s = first < Bone.R_Thumb1 ? -1f : 1f; rig[first].localRotation = Quaternion.AngleAxis(s * a, axis); rig[first + 1].localRotation = Quaternion.AngleAxis(s * b, axis); rig[first + 2].localRotation = Quaternion.AngleAxis(s * c, axis);
        }

        // ------------------------------------------------------------ orders
        public override void SetLocomotion(Vector3 worldVelocity, bool grounded, Stance stance, bool sprinting, bool sliding) { _velocity = worldVelocity; _grounded = grounded; _stance = stance; _sprinting = sprinting; _sliding = sliding; }
        public override void SetAim(Vector3 worldDirection, float aimWeight) { if (worldDirection.sqrMagnitude > 1e-4f) _aim = worldDirection.normalized; _aimWant = Mathf.Clamp01(aimWeight); }
        public override void PlayFire()
        {
            var k = _def ? _def.gunKick : new Vector3(0.03f, 1.2f, 0.8f); var heavy = _def && _def.weaponClass is WeaponClass.Sniper or WeaponClass.Shotgun ? 1.7f : 1f;
            _climb.Shoot(); _levelUntil = Time.time + 0.5f; _spent++; if (_cycle != null) _cycleAt = Time.time; if (_reloadAt > 0f) { _cut = true; _reloadAt = -99f; }
            _kick.Kick(new Vector3(UnityEngine.Random.Range(-1f, 1f) * k.z * 14f, k.y * 55f * heavy, Mathf.Max(0.02f, k.x) * 42f * heavy));
        }
        public override void PlayReload(float seconds)
        {
            _reloadAt = Time.time; _reloadFor = Mathf.Max(0.3f, seconds); _empty = _def && (_spent >= _def.magSize || _def.reloadEmptyTime > _def.reloadTime && seconds > _def.reloadEmptyTime - 0.01f); if (_feed == null) { _spent = 0; return; }
            _rounds = Mathf.Clamp(_spent > 0 ? _spent : Mathf.RoundToInt((seconds - _def.shellStartTime - _def.shellEndTime) / _def.shellLoopTime), 1, _def.magSize); _spent = 0;
        }
        public override void PlayClimb(Vector3 from, Vector3 to, float seconds) => _climb.Begin(from, to, seconds, rig);
        public override void PlayMelee() => PlayMelee(null);
        public override void PlayMelee(Actor at) { _blow.Begin(at); if (_reloadAt > 0f) { _cut = true; _reloadAt = -99f; } }
        public override void PlayThrow()
        {
            _throwAt = Time.time; if (_reloadAt > 0f) { _cut = true; _reloadAt = -99f; }
        }
        public override void PlayHit(in DamageInfo info)
        {
            if (_dead) { ragdoll.Push(info); return; }
            _hurt.Take(info, rig, Quaternion.Inverse(transform.rotation));
        }

        // ------------------------------------------------------------ every frame
        void Update()
        {
            if (_dead) { _mag?.Fall(transform.position.y); FadeCorpse(); return; }
            Locomotion(Time.deltaTime);
        }
        void LateUpdate() { if (!_dead) Pose(Time.deltaTime); }

        void Pose(float dt)
        {
            _posed = true; _climb.Step(dt); var climb = _climb.Busy ? _climb.Weight : 0f;
            var toss = Window(_throwAt, Overarm.Seconds); if (toss >= 0f) _toss = Overarm.At(toss * Overarm.Seconds); if (_frag) { var show = toss is > Overarm.Grab / Overarm.Seconds and < Overarm.Release / Overarm.Seconds && _visible; if (_frag.gameObject.activeSelf != show) _frag.gameObject.SetActive(show); }
            var aim = climb > 0f ? Vector3.Slerp(_aim, _climb.Way + Vector3.down * 0.15f, climb).normalized : _aim; var aimRot = Quaternion.LookRotation(aim); var pitch = Mathf.DeltaAngle(0, aimRot.eulerAngles.x); var yaw = Quaternion.Euler(0, aimRot.eulerAngles.y, 0);
            var body = transform.rotation; var free = (1f - _slideWeight) * (1f - _proneWeight); _hurt.Step(dt); var push = Vector3.down * (_fly.Dip * free); if (!_hurt.Still) push += body * _hurt.Hips * free; if (toss >= 0f) push += body * _toss.Hips * free; var bows = Bow(pitch, yaw, free * (1f - climb) * (1f - _sprintWeight), dt, ref push, out var bow);
            var at = transform.position; _blow.Update(at, yaw * Vector3.forward, rig.Root.localScale.x); var seen = Seen.From(at); _near = seen < Seen.Far;
            if (_near) Feet(push, _hurt.Still ? bow : body * Quaternion.Euler(_hurt.Tilt * free) * Quaternion.Inverse(body) * bow, !_hurt.Still || bows && (seen < Seen.Close || Mathf.Abs(pitch) > 12f), at, seen, dt); else { _stand.Reset(); _feet.Unseen(); _fly.Unseen(); }
            if (climb > 0f) _climb.Hips(rig, at.y);
            _kick.Step(Vector3.zero, 7f, 0.55f, dt);
            var reload = Window(_reloadAt, _reloadFor); Work(reload);

            // Trunk: turn the chest side-on to the aim, spread over the spine.
            var low = rig[Bone.Spine]; var mid = rig[Bone.Spine1]; var spine2 = rig[Bone.Spine2]; var hips = climb > 0f || !_near ? rig[Bone.Hips].rotation : _pose.HipsTurn; var q0 = hips * low.localRotation; var q1 = q0 * mid.localRotation; var q2 = q1 * spine2.localRotation; var blade = Mathf.Lerp(_hold.blade * (_hold.butt.z < 0f ? 0.8f : 0.55f), _hold.blade, _aimWeight) * (1f - _sprintWeight * 0.6f) * (1f - _proneWeight); var lean = Mathf.Lerp(Mathf.Lerp(6f, 9f, _aimWeight) + 3f * _runWeight, 17f, _sprintWeight) - _slideWeight * 12f + _feet.Lean + _fly.Lean; var upright = (1f - _proneWeight) * (1f - _slideWeight);
            var chest = body * Quaternion.Euler(_give.z * upright, 0f, -_give.x * upright) * Quaternion.Inverse(body) * yaw * Quaternion.Euler(Bend(pitch), 0f, 0f) * Quaternion.Euler(lean, blade, -_fly.Bank) * Quaternion.Slerp(Quaternion.identity, Sway(), upright); if (_blow.Busy) chest = Quaternion.Slerp(chest, _blow.Front * Quaternion.Euler(7f + (TwoHands ? 8f : 19f) * _blow.Drive + 5f * _blow.Press, 0f, 0f) * Quaternion.Euler(0f, Mathf.Lerp(blade, -40f, _blow.Drive) + 26f * _blow.Wind, 0f), Mathf.Max(_blow.Wind, _blow.Drive)); if (toss >= 0) chest *= Quaternion.Euler(_toss.Back);
            if (climb > 0f) chest = Quaternion.Slerp(chest, _climb.Face * Quaternion.Euler(_climb.Pitch, 0f, 0f), climb);
            var trunk = Quaternion.Slerp(q2, chest, 0.9f); if (_proneWeight > 0.01f) trunk = Quaternion.Slerp(trunk, Quaternion.Euler(0, Mathf.DeltaAngle(_hipYaw, yaw.eulerAngles.y) * 0.6f, 0) * q2, _proneWeight);
            var turn = trunk * Quaternion.Inverse(q2); var part = Quaternion.Slerp(Quaternion.identity, turn, 0.3f); q0 = part * q0; q1 = Quaternion.Slerp(Quaternion.identity, turn, 0.35f) * part * q1;
            low.localRotation = Quaternion.Inverse(hips) * q0; mid.localRotation = Quaternion.Inverse(q0) * q1; spine2.localRotation = Quaternion.Inverse(q1) * trunk; if (!_hurt.Still) { _hurt.Back(rig, body); trunk = spine2.rotation; }

            // Head on the target, cheek on the stock. While he changes a magazine he looks at his hands.
            var look = aimRot * Quaternion.Euler(0, 0, -_hold.cheek * _aimWeight); if (reload >= 0f && _swap != null) look = Quaternion.Slerp(look, yaw * Quaternion.Euler(Bend(pitch) + 36f, 5f, 0f), Between(reload * _reloadFor, 0.05f, 0.3f) * Between((1f - reload) * _reloadFor, 0.12f, 0.42f) * 0.9f); var neck = rig[Bone.Neck]; var head = rig[Bone.Head]; var qn = trunk * neck.localRotation; var qh = qn * head.localRotation;
            part = Quaternion.Slerp(Quaternion.identity, look * Quaternion.Inverse(qh), 0.4f); qn = part * qn; qh = part * qh; qh = Quaternion.Slerp(Quaternion.identity, look * Quaternion.Inverse(qh), Mathf.Lerp(0.95f, 0.6f, _sprintWeight)) * qh; neck.localRotation = Quaternion.Inverse(trunk) * qn; head.localRotation = Quaternion.Inverse(qn) * qh;

            if (_gun) PlaceGun(aimRot, yaw, toss, reload); if (!_hurt.Still) _hurt.Head(rig, body); if (_gun) Hands(yaw, toss, reload);
            // How fast every bone moves is only asked when he falls: every second picture will do.
            _since += dt; if ((Time.frameCount + _odd & 1) == 0 || _since > 0.05f) { ragdoll.Track(_since); _since = 0f; }
        }

        static float Window(float start, float length) { var t = (Time.time - start) / length; return t is >= 0f and < 1f ? t : -1f; }
        /// <summary>Rises to 1 at the peak and back to 0 at both ends; edge = how long it takes.</summary>
        static float Hump(float t, float peak, float edge = 0.3f) => Mathf.SmoothStep(0, 1, 1f - Mathf.Max(0f, Mathf.Abs(t - peak) - Mathf.Max(0f, Mathf.Min(peak, 1f - peak) - edge)) / edge);

        // ------------------------------------------------------------ death
        public override void Die(in KillInfo kill)
        {
            if (_dead) return; _dead = true; if (_round) _round.gameObject.SetActive(false); if (_frag) _frag.gameObject.SetActive(false); _deadAt = Time.time; animator.enabled = false; foreach (var h in hitboxes) h.gameObject.SetActive(false);
            ragdoll.Enter(kill.Final, _grounded || _sliding); _mag?.Lose(); DropGun(kill.Final);
        }

        void DropGun(in DamageInfo hit)
        {
            if (!_gun) return; _dropped = _gun.transform; _dropped.SetParent(null, true); var b = new Bounds(); var first = true;
            foreach (var r in _gun.GetComponentsInChildren<MeshRenderer>()) { var m = _dropped.worldToLocalMatrix * r.localToWorldMatrix; var lb = r.localBounds; var c = m.MultiplyPoint3x4(lb.center); var e = lb.extents; var x = new Vector3(Mathf.Abs(m.m00) * e.x + Mathf.Abs(m.m01) * e.y + Mathf.Abs(m.m02) * e.z, Mathf.Abs(m.m10) * e.x + Mathf.Abs(m.m11) * e.y + Mathf.Abs(m.m12) * e.z, Mathf.Abs(m.m20) * e.x + Mathf.Abs(m.m21) * e.y + Mathf.Abs(m.m22) * e.z) * 2f; if (first) { b = new Bounds(c, x); first = false; } else b.Encapsulate(new Bounds(c, x)); }
            var go = _dropped.gameObject; go.layer = Layers.Debris; var box = go.TryGetComponent<BoxCollider>(out var bc) ? bc : go.AddComponent<BoxCollider>(); box.enabled = true; if (!first) { box.center = b.center; box.size = b.size; }
            var rb = go.TryGetComponent<Rigidbody>(out var g) ? g : go.AddComponent<Rigidbody>(); rb.isKinematic = false; rb.mass = 3.5f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.linearVelocity = ragdoll.HandSpeed(_dropped.position) + hit.Direction * 0.6f + Vector3.up * 0.5f; rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 4f;
        }
        void TakeGunBack()
        {
            if (!_dropped) return; if (_dropped.TryGetComponent<Rigidbody>(out var rb)) rb.isKinematic = true; if (_dropped.TryGetComponent<BoxCollider>(out var b)) b.enabled = false; _dropped.SetParent(transform, false); _dropped.gameObject.layer = Layers.Default; _dropped = null;
        }

        const float CorpseTime = 9f;
        void FadeCorpse()
        {
            var t = Time.time - _deadAt - CorpseTime; if (t < 0 || !_visible) return;
            rig.Material.SetColor("_BaseColor", new Color(1, 1, 1, Mathf.Clamp01(1f - t))); if (t > 1f) { rig.Show(false); if (_dropped) _dropped.gameObject.SetActive(false); }
        }

        public override void Revive()
        {
            Setup(); TakeGunBack(); ragdoll.Leave(); rig.ReferencePose(); _dead = false; _posed = false; animator.enabled = true; foreach (var h in hitboxes) h.gameObject.SetActive(true);
            rig.Material.SetColor("_BaseColor", Color.white); _reloadAt = _throwAt = _cycleAt = -99f; _blow.Clear(); _slip = _level = _levelUntil = 0f; _spent = 0; _kick = default; _hurt.Clear(); _climb.Clear(); _fly.Clear(); _feet.Reset(); _stand.Reset(); _give = _giveSpeed = Vector3.zero; _still = 1f; _ready = false; _velocity = _smoothVelocity = Vector3.zero; _stance = Stance.Stand; _grounded = true; _sliding = _sprinting = false; _aimWeight = _sprintWeight = _slideWeight = _proneWeight = 0f; _hipYaw = transform.eulerAngles.y; _aim = transform.forward;
            _mag?.Clear(); SetVisible(_visible); if (_def) Grip(_def.weaponClass is WeaponClass.Pistol or WeaponClass.Melee);
        }

        public override void SetVisible(bool visible) { _visible = visible; rig.Show(visible); if (_gun) _gun.gameObject.SetActive(visible); }

        /// <summary>Puts the body into its current orders at once. For pictures and tests.</summary>
        public void Settle(float phase)
        {
            Setup(); for (var i = 0; i < 40; i++) Locomotion(1f / 30f); _phase = _idlePhase = phase; _posed = false; _stand.Reset(); Locomotion(0.0001f); _player.Evaluate(); Pose(1f / 60f);
        }
        /// <summary>Freezes Reload, Melee or Throw at a point (0..1) of its course. For pictures.</summary>
        public void ShowAction(string action, float t)
        {
            var now = Time.time; if (action == "Reload") { _reloadFor = 2f; _reloadAt = now - t * 2f; } else if (action == "Melee") _blow.Begin(null, t * Blow.Seconds); else _throwAt = now - t * Overarm.Seconds;
            _player.Evaluate(); Pose(0.0001f);
        }
    }
}
