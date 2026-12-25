using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The walking dead (and the Brute). Each one gets its own body, wounds, height, gaits and rhythm from a seed, and can be taken apart.</summary>
    [DefaultExecutionOrder(200)]
    public partial class UndeadBody : UndeadVisual
    {
        [SerializeField] UndeadKind kind;
        [SerializeField] Animator animator;
        [SerializeField] BodyRig rig;
        [SerializeField] ClipSet clips;
        [SerializeField] Ragdoll ragdoll;
        [SerializeField] Hitbox[] hitboxes;
        [SerializeField] BodyAsset[] bodies;
        [SerializeField] Vector2 size = new(0.95f, 1.05f);
        [SerializeField, ColorUsage(false, true)] Color eyes = new(0.80f, 0.29f, 0.035f);      // stays amber only below 1; the shader makes it stronger with distance
        [SerializeField] bool canLoseLimbs = true;
        [SerializeField, Tooltip("Brute: steel over the face. The first Dismember(Head) knocks it off")] MeshRenderer plate;

        static readonly string[] GaitNames = { "Shamble_", "Walk_", "Jog_", "Sprint_", "Crawl_" };
        static readonly (Bone bone, HitZone zone)[] PartRoot = { default, (Bone.Neck, HitZone.Head), (Bone.L_UpperArm, HitZone.Arm), (Bone.R_UpperArm, HitZone.Arm), (Bone.L_Thigh, HitZone.Leg), (Bone.R_Thigh, HitZone.Leg) };

        ClipPlayer _player; readonly int[] _gait = new int[5]; int _idle, _climb, _rise, _tear, _crawlAttack, _stagger; int[] _attacks; int _lastAttack;
        UndeadGait _want = UndeadGait.Walk; float _speedScale = 1f, _phase, _rate, _idlePhase, _burn, _burnWant, _bloodBase, _lastStep, _quirk; bool _moving = true, _dead, _posed; int _gone; float _deadAt, _staggerReady; Vector3 _lastPos; float _speed;
        Spring3 _flinch; readonly FootPlacement _feet = new(); readonly Prone _prone = new(); float _fallAt = -1f, _pullFrom; bool _slump, _sink; readonly Unearth _unearth = new(); int _way; bool _wayLeft; bool _thud; float _paw, _lurch, _hold; Vector3 _holdL, _holdR, _fingers, _back; readonly Vault _vault = new(); GameObject _fire; Material _own; Quaternion _headLook = Quaternion.identity;

        public override UndeadKind Kind => kind;
        public override Transform Head => rig[Bone.Head];
        public override bool LegsGone => (_gone & (1 << 4 | 1 << 5)) != 0;
        public BodyRig Rig => rig;
        public Ragdoll Body => ragdoll;
        public int BodyCount => bodies.Length;

        /// <summary>Too heavy to be thrown about by a hit: the Brute and the bosses.</summary>
        protected bool Heavy => kind == UndeadKind.Brute || kind >= UndeadKind.Butler;
        protected ClipPlayer Player => _player; protected ClipSet Clips => clips; protected bool IsDead => _dead; protected float DeadFor => Time.time - _deadAt; protected float Speed => _speed;
        /// <summary>How he moved in his last picture alive, metres a second.</summary>
        protected Vector3 Going { get; private set; }
        /// <summary>His legs are busy in the ground, on a sill or under him: nobody else may move them.</summary>
        protected bool LegsBusy => _unearth.Active || _vault.Active || _prone.Falling || LegsGone;
        /// <summary>A body has been picked and put on.</summary>
        protected virtual void Dressed(System.Random r) { }
        /// <summary>Clip, feet, flinch and look are done: what a special body adds comes last.</summary>
        protected virtual void AfterPose(float dt) { }

        readonly AshBody _ash = new(); DamageInfo _wave; float _knees = -1f;

        // Climbing out of the ground: until here he is mostly in it and slides back when he dies; from here on his trunk is out and drops onto the floor; from there on he stands on it. Both without legs: up to here the arms still pull.
        const float RiseOut = 0.5f, RiseUp = 0.72f, RisePulled = 0.62f, SillCrossed = 0.6f;
        const float Open = 0.5f;      // how far the fingers stay bent on the ground

        // ------------------------------------------------------------ set-up
        void Awake() { Setup(); if (!rig.Body) Randomize(UnityEngine.Random.Range(0, 1 << 20)); }
        void Setup()
        {
            if (_player != null) return;
            _player = new ClipPlayer(animator, clips); animator.cullingMode = Culling;
            _climb = clips.IndexOf("Climb"); _rise = clips.IndexOf("Rise"); _tear = clips.IndexOf("TearBoard"); _crawlAttack = clips.IndexOf("CrawlAttack"); _stagger = clips.Find("Stagger");
            _attacks = new int[clips.CountOf("Attack_")]; for (var i = 0; i < _attacks.Length; i++) _attacks[i] = clips.IndexOf("Attack_" + i); _lastPos = transform.position; Claim(); Fingers(); _unearth.Broke = Earth; ragdoll.Light = kind == UndeadKind.Walker;
        }
        static AnimatorCullingMode Culling => Application.isBatchMode ? AnimatorCullingMode.AlwaysAnimate : AnimatorCullingMode.CullUpdateTransforms;
        protected virtual void OnDestroy() { _player?.Dispose(); if (_own) Destroy(_own); }
        void OnTransformParentChanged() => Claim();
        void OnDisable() { if (rig.Body) rig.ReferencePose(); SetBurning(false); }
        void Claim() { var a = GetComponentInParent<Actor>(); if (a) foreach (var h in hitboxes) h.Owner = a; }

        public override void Randomize(int seed)
        {
            Setup(); var r = new System.Random(seed); float R(float a, float b) => Mathf.Lerp(a, b, (float)r.NextDouble());
            var worn = _set ? _set.bodies : bodies; var wear = worn[r.Next(worn.Length)]; if (_one != null) foreach (var b in worn) if (b.name == _one) wear = b; rig.Wear(wear, R(size.x, size.y)); var m = rig.Material;
            for (var g = 0; g < 5; g++) _gait[g] = clips.IndexOf(GaitNames[g] + r.Next(clips.CountOf(GaitNames[g]))); _idle = clips.IndexOf("Idle_" + r.Next(clips.CountOf("Idle_")));
            _phase = R(0, 1); _idlePhase = R(0, 1); _quirk = R(-1, 1); _bloodBase = R(0.05f, 0.24f);
            var v = R(0.62f, 1f); var warm = R(-0.06f, 0.06f); m.SetColor("_ClothTint", new Color(v + warm, v, v - warm)); var s = R(0.78f, 1.02f); m.SetColor("_SkinTint", new Color(s * R(0.94f, 1.04f), s, s * R(0.92f, 1.02f)));
            m.SetVector("_GrimeOffset", new Vector4(R(0, 1), R(0, 1), R(1.2f, 1.9f), 0)); m.SetFloat("_Blood", _bloodBase); m.SetFloat("_Dirt", R(0.2f, 0.6f)); m.SetFloat("_Wet", R(0f, 0.3f)); m.SetColor("_GlowColor", eyes * R(0.75f, 1.05f));
            _gone = 0; m.SetFloat("_Gone", 0); _frost = _frostWant = 0f; m.SetFloat("_Frost", 0); foreach (var h in hitboxes) h.gameObject.SetActive(true); Fingers();
            _way = r.Next(Unearth.Count); _wayLeft = r.Next(2) == 0; var j = rig.Body.joints; _paw = Mathf.Max(0f, 0.5f - Vector3.Distance(j[(int)Bone.L_UpperArm], j[(int)Bone.L_Forearm]) - Vector3.Distance(j[(int)Bone.L_Forearm], j[(int)Bone.L_Hand])) * 1.3f;      // short arms end in long claws
            Dressed(r);
        }

        /// <summary>0: claws. 1: this hand (0 left, 1 right) is a fist around something.</summary>
        protected virtual float Fist(int side) => 0f;
        protected void Fingers(float curl = 1f)
        {
            // Half-closed claws, a little different on every finger. On the ground they open, or they would claw through it.
            for (var side = 0; side < 2; side++)
            {
                var first = (int)(side == 0 ? Bone.L_Index1 : Bone.R_Index1); var axis = new Vector3(side == 0 ? -0.0014f : 0.0014f, -0.0085f, -0.0647f).normalized; var sg = side == 0 ? -1f : 1f; var fist = Fist(side);
                for (var f = 0; f < 4; f++) for (var k = 0; k < 3; k++) rig.bones[first + f * 3 + k].localRotation = Quaternion.AngleAxis(sg * Mathf.Lerp((k == 0 ? 6 : k == 1 ? 34 : 26) * curl + ((f * 37 + side * 17) % 11 - 5) * 1.6f, k == 0 ? 62 : k == 1 ? 78 : 48, fist), axis);
            }
        }

        // ------------------------------------------------------------ orders
        public override float GaitSpeed(UndeadGait gait) { Setup(); return clips.entries[_gait[(int)gait]].Speed * rig.Root.localScale.x; }
        public override void SetGait(UndeadGait gait, float speedScale = 1f) { _want = gait; _speedScale = Mathf.Max(0f, speedScale); }
        UndeadGait Gait => LegsGone || _slump ? UndeadGait.Crawl : _want;

        public override float PlayAttack()
        {
            var hangs = LegsGone && _player.Acting(out _) == _tear; if (Gait == UndeadGait.Crawl && !hangs) { _player.Play(_crawlAttack, false); return clips.entries[_crawlAttack].hit; }
            var i = _attacks.Length < 2 ? 0 : (_lastAttack + 1 + UnityEngine.Random.Range(0, _attacks.Length - 1)) % _attacks.Length; _lastAttack = i;
            if ((_gone & 1 << 2) != 0 && _attacks.Length > 1) i = 1; else if ((_gone & 1 << 3) != 0 && _attacks.Length > 2) i = 2;   // swing the arm that is left
            _player.Play(_attacks[i], _speed > 0.6f && !hangs, 1f, 0.18f, hangs); return clips.entries[_attacks[i]].hit;
        }
        // Without legs he hangs on the sill by his arms: up in a pull, and he does not let go between two boards.
        public override float PlayTearBoard() => LegsGone ? _player.Play(_tear, false, 1f, 0.18f, true, false, 0.4f) : _player.Play(_tear, false);
        public override float PlayClimb() => _player.Play(_climb, false, 1f, 0.25f, false, false, LegsGone ? 0.4f : 0.09f);
        /// <summary>The walkers work their way out by hand (Unearth), a runner in more of a hurry. The Brute has a clip of its own.</summary>
        /// <summary>With both legs he climbs by hand and foot (Vault); without them his arms drag him through, which is a clip.</summary>
        public override float PlayClimb(Vector3 sill, Vector3 way, float thick, float outside, float inside) { Setup(); if (LegsGone || Heavy) return PlayClimb(); _player.StopAll(); return _vault.Begin(rig, sill, way, thick, outside, inside, _wayLeft); }
        public override float PlayRise() { Setup(); if (Heavy) return _player.Play(_rise, false, 1f, 0.3f, false, true); Fingers(0.7f); _lurch = 0f; return _unearth.Begin(rig, _way, _wayLeft, _want switch { UndeadGait.Sprint => 1.35f, UndeadGait.Jog => 1.18f, _ => 1f }); }
        public override Vector3 Hole => transform.position + transform.forward * (Heavy ? 0f : _unearth.Hole * rig.Root.localScale.y);

        public override void StopActions() { Setup(); _dancing = false; _unearth.Stop(); _vault.Stop(); _lurch = 0f; _player.StopAll(); _prone.Reset(); _fallAt = -1f; _posed = false; }

        /// <summary>Falls at once, unless his arms are just pulling him out of the ground or over a sill: then as soon as they have.</summary>
        public override float PlayFall()
        {
            Setup(); if (_prone.Falling) return Prone.Rest; var act = _player.Acting(out var share); var pulls = act == _rise ? RisePulled : act == _climb ? SillCrossed : 0f; var wait = Mathf.Max(0f, pulls - share) * (act < 0 ? 0f : clips.entries[act].clip.length); if (_unearth.Active) wait = _unearth.UntilOut; else if (_vault.Active) wait = _vault.UntilOver;
            _fallAt = Time.time + wait; var fall = wait > 0f ? act == _climb || _vault.Active ? 0.55f : 0.3f : Prone.TimeFor(rig, transform.position.y); _pullFrom = _fallAt + fall + Prone.Rest; return wait + fall + Prone.Rest;
        }
        void Fall() { _fallAt = -1f; _unearth.Stop(); _vault.Stop(); animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; _feet.Reset(); _prone.Begin(rig, transform.position.y, (_gone >> 5 & 1) - (_gone >> 4 & 1)); _player.StopAll(); _posed = false; _phase = 0.25f; _pullFrom = Mathf.Max(_pullFrom, Time.time + 0.2f); }      // that point of the crawl has both hands in front of him

        public override void PlayHit(in DamageInfo info)
        {
            if (_dead) { if (!_ash.On) ragdoll.Push(info); return; } if (Heavy && (info.Flags & ShotFlags.Ash) != 0) _knees = Time.time;
            var d = transform.InverseTransformDirection(info.Direction); var f = Mathf.Clamp(info.Amount / 60f, 0.4f, 1.8f) * (info.Zone == HitZone.Head ? 1.6f : 1f) * (Heavy ? 0.3f : 1f); _flinch.Kick(new Vector3(d.z * 170f, UnityEngine.Random.Range(-1f, 1f) * 130f, -d.x * 190f) * f);
            _bloodBase = Mathf.Min(0.42f, _bloodBase + 0.025f); rig.Material.SetFloat("_Blood", _bloodBase);
            var big = info.Type == DamageType.Explosion || info.Amount > 90f || info.Type == DamageType.Melee; if (!Heavy && big && Time.time > _staggerReady && Gait != UndeadGait.Crawl && !_player.Busy(false)) { _staggerReady = Time.time + 2.5f; if (Waits) _staggers = true; else _player.Play(_stagger, _speed > 0.6f, 1.15f); }
        }

        public override bool Dismember(HitZone zone, in DamageInfo info)
        {
            Setup(); if (plate && plate.enabled && zone is HitZone.Head or HitZone.Neck)
            {
                plate.enabled = false; var t = plate.transform; var dir = info.Direction == Vector3.zero ? -transform.forward : info.Direction.normalized; Gib.Throw(plate.GetComponent<MeshFilter>().sharedMesh, plate.sharedMaterial, t.position, t.rotation, t.lossyScale, dir * -1.5f + Vector3.up * 3.5f + transform.forward, UnityEngine.Random.insideUnitSphere * 9f, 6f);
                Services.Vfx.Impact(SurfaceType.Metal, t.position, transform.forward, dir, 1.5f); Services.Audio.PlayImpact(SurfaceType.Metal, t.position); _flinch.Kick(new Vector3(-220f, 90f, 60f)); return true;
            }
            if (!canLoseLimbs) return false;
            var part = 0; if (zone is HitZone.Head or HitZone.Neck) part = 1;
            else if (zone is HitZone.Arm or HitZone.Leg)
            {
                var left = zone == HitZone.Arm ? 2 : 4; var a = rig[PartRoot[left].bone].position; var b = rig[PartRoot[left + 1].bone].position; part = info.Point == Vector3.zero ? left + UnityEngine.Random.Range(0, 2) : (info.Point - a).sqrMagnitude < (info.Point - b).sqrMagnitude ? left : left + 1;
                if ((_gone & 1 << part) != 0) part ^= 1;
            }
            if (part == 0 || (_gone & 1 << part) != 0) return false;
            Sever(part, info); return true;
        }

        void Sever(int part, in DamageInfo info)
        {
            _gone |= 1 << part; ragdoll.Gone = _gone; rig.Material.SetFloat("_Gone", _gone); var root = rig[PartRoot[part].bone]; foreach (var h in hitboxes) if (h.transform.IsChildOf(root) && !(part == 1 && h.Zone == HitZone.Neck)) h.gameObject.SetActive(false);
            if (!rig.Body.TryGetSevered(part, out var s)) return;
            var cut = part == 1 ? rig[Bone.Neck] : root; var at = cut.TransformPoint(s.at - rig.Body.joints[(int)PartRoot[part].bone]); var dir = info.Direction == Vector3.zero ? transform.forward * -1f : info.Direction.normalized; var out_ = (at - rig[Bone.Spine2].position).normalized;
            var blast = info.Type == DamageType.Explosion ? 5f : 2.6f; var v = dir * blast + Vector3.up * UnityEngine.Random.Range(1.5f, 3.2f) + out_ * 1.2f;
            Gib.Throw(s.mesh, rig.Material, at, cut.rotation, rig.Root.localScale, v, UnityEngine.Random.insideUnitSphere * 11f, part == 1 ? 4f : part < 4 ? 3.5f : 7f);
            var down = part == 1 ? cut.up : (cut.rotation * (s.at - rig.Body.joints[(int)PartRoot[part].bone])).normalized; Services.Vfx.Blood(at, down, dir, part == 1 ? HitZone.Head : HitZone.Arm, true, cut); Services.Vfx.Play("zm/gib", at, Quaternion.LookRotation(down)); if (part == 1) Services.Audio.PlayAt(Cues.HeadshotCrunch, at);
        }

        public override void SetBurning(bool on)
        {
            _burnWant = on ? 0.85f : 0f; if (on && !_fire) _fire = Services.Vfx.Play("fire/body", rig[Bone.Spine1].position, Quaternion.identity, rig[Bone.Spine1]);
            else if (!on && _fire) { _fire.transform.SetParent(null); _fire.SetActive(false); _fire = null; }
        }

        float _frost, _frostWant;
        public override void SetFrost(bool on) => _frostWant = on ? 1f : 0f;

        // ------------------------------------------------------------ every frame
        void Update()
        {
            var dt = Time.deltaTime; if (_burn != _burnWant) { _burn = Mathf.MoveTowards(_burn, _burnWant, dt * (_burnWant > _burn ? 0.7f : 0.15f)); rig.Material.SetFloat("_Burn", _burn); }
            if (_frost != _frostWant) { _frost = Mathf.MoveTowards(_frost, _frostWant, dt * (_frostWant > _frost ? 5f : 1.2f)); rig.Material.SetFloat("_Frost", _frost); }
            if (_dead && _knees >= 0f && Time.time > _knees + KneeTime) BlowAway(); if (_dead && !_slump && _knees < 0f) { FadeCorpse(); return; }
            if (_fallAt >= 0f ? Time.time >= _fallAt : LegsGone && _player.Acting(out var share) == _climb && share > SillCrossed) Fall();
            var p = transform.position; if (dt > 0) { var v = (p - _lastPos) / dt; v.y = 0; Going = Vector3.ClampMagnitude(v, 12f); _speed = Smooth.Damp(_speed, Mathf.Min(v.magnitude, 12f), 0.06f, dt); } _lastPos = p; Locomotion(dt);
        }

        void Locomotion(float dt)
        {
            _player.ClearWeights(); var g = Gait; var clip = _gait[(int)g]; var e = clips.entries[clip]; var natural = Mathf.Max(0.05f, e.Speed * rig.Root.localScale.x);
            // Feet follow the ground actually covered; the ordered speed only decides which gait to use.
            _moving = _speed > (_moving ? 0.12f : 0.25f); var w = g == UndeadGait.Crawl ? 1f : _moving ? 1f : 0f; _player.Add(clip, w); _player.Add(_idle, 1f - w);
            var pace = Time.time < _pullFrom ? 0f : _speed; _rate = Mathf.Clamp(pace / natural, 0f, 2.2f) / e.clip.length; if (g != UndeadGait.Crawl) _rate = _feet.Pace(_rate, pace); _phase = Mathf.Repeat(_phase + _rate * dt, 1f); _idlePhase = Mathf.Repeat(_idlePhase + dt / clips.entries[_idle].clip.length, 1f); _player.Apply(_phase, _idlePhase, _posed ? 0.11f : 0f, dt); _posed = true;
            var step = _phase < 0.5f ? 0f : 1f; if (step != _lastStep) { _lastStep = step; if (_moving && _speed > 0.5f && g != UndeadGait.Crawl) Footstep(step == 0f ? Bone.L_Foot : Bone.R_Foot); }
        }
        protected void Footstep(Bone b)
        {
            if (kind == UndeadKind.Detail) return;      // his boots are heard from the logic (WhCues.DetailStep)
            var foot = rig[b].position; if (Heavy) { Services.Audio.PlayAt(Cues.ZmBruteStep, foot); Services.Vfx.Shake(foot, 0.12f, 12f); return; }
            var s = Physics.Raycast(foot + Vector3.up * 0.4f, Vector3.down, out var h, 1f, Layers.MoveMask, QueryTriggerInteraction.Ignore) ? Surface.Of(h.collider) : SurfaceType.Concrete; Services.Audio.PlayFootstep(s, foot, Mathf.Lerp(0.2f, 0.7f, _speed / 5f), false);
        }

        void LateUpdate()
        {
            if (_dead && _cloth) Drape(); if (_sink) { var q0 = Quaternion.Euler(38f * Mathf.Clamp01((Time.time - _deadAt) / 0.2f), 0, 12f * _quirk); rig[Bone.Neck].localRotation *= q0; return; }
            if (_dead && _unearth.Active) { _unearth.Apply(rig, _paw, Time.deltaTime); return; }
            if (_dead && !_slump) { if (_knees >= 0f && (animator.cullingMode == AnimatorCullingMode.AlwaysAnimate || rig.IsVisible)) { Kneel(); ragdoll.Track(Time.deltaTime); } else if (_knees < 0f) Dying(Time.deltaTime); return; } var dt = Time.deltaTime; _flinch.Step(Vector3.zero, 3.6f, 0.38f, dt); var rising = _unearth.Active;
            if (!rising && animator.cullingMode != AnimatorCullingMode.AlwaysAnimate && !rig.IsVisible) { _hold = 0f; return; }      // the animator is not writing bones, so nothing may be added to them
            if (rising) { if (_unearth.Apply(rig, _paw, dt)) { _feet.Reset(); Fingers(); } } else _feet.Apply(rig, transform.position.y, Gait != UndeadGait.Crawl && !_player.Busy(false) && !_vault.Active, _phase, _rate, dt);
            if (_prone.Falling) Fingers(Mathf.Lerp(1f, Open, _prone.Share));
            if (!rising && !_vault.Active && Gait == UndeadGait.Crawl && (_prone.Falling || _player.Acting(out _) is var act && (act < 0 || act == _crawlAttack)) && _prone.Apply(rig, transform, dt)) { Fingers(Open); Thud(); animator.cullingMode = Culling; if (_slump) { Limp(); return; } }
            if (_hold > 0f) HoldOn(); if (_vault.Active) _vault.Apply(rig, transform, dt); if (_serves > 0f || _flares) Service(dt); Lurch(dt);
            if (_flinch.Value.sqrMagnitude > 0.04f)
            {
                var q = transform.rotation * Quaternion.Euler(Vector3.ClampMagnitude(_flinch.Value, 42f)) * Quaternion.Inverse(transform.rotation); Twist(Bone.Spine, q, 0.25f); Twist(Bone.Spine2, q, 0.35f); Twist(Bone.Neck, q, 0.6f);
            }
            // A twitch now and then: the head snaps to a new angle and drifts back.
            var n = Time.time * (0.7f + 0.2f * _quirk) + _quirk * 50f; var snap = Mathf.PerlinNoise(n * 2.3f, 3.1f) > 0.68f ? 1f : 0f; var calm = kind >= UndeadKind.Butler ? 0.25f : 1f; _headLook = Smooth.Damp(_headLook, Quaternion.Euler(0, (Mathf.PerlinNoise(n, 7f) - 0.5f) * 36f * calm, ((Mathf.PerlinNoise(n, 1f) - 0.5f) * 30f + snap * 14f * Mathf.Sign(_quirk)) * calm), 0.05f, dt);
            rig[Bone.Neck].localRotation *= Quaternion.Slerp(Quaternion.identity, _headLook, 0.4f); rig[Bone.Head].localRotation *= Quaternion.Slerp(Quaternion.identity, _headLook, 0.6f); if (_staggers) { _staggers = false; _player.Play(_stagger, _speed > 0.6f, 1.15f); } if (_knees >= 0f) Kneel(); Waltz(dt); AfterPose(dt); ragdoll.Track(dt);
        }
        public override void Hold(Vector3 left, Vector3 right, Vector3 fingers, Vector3 back, float weight) => (_holdL, _holdR, _fingers, _back, _hold) = (left, right, fingers, back, weight);
        /// <summary>Both hands where they were told to be. What the arms do not reach the trunk does, and the hips give a little; the feet stay.</summary>
        void HoldOn()
        {
            var w = _hold; _hold = 0f; Fingers(Mathf.Lerp(1f, 1.75f, w)); var size = rig.Root.localScale.y; var mid = (_holdL + _holdR) * 0.5f; var fl = rig[Bone.L_Foot].position; var fr = rig[Bone.R_Foot].position; var ql = rig[Bone.L_Foot].rotation; var qr = rig[Bone.R_Foot].rotation; var a = rig[Bone.L_UpperArm]; var b = rig[Bone.R_UpperArm]; var arm = ((rig[Bone.L_Forearm].position - a.position).magnitude + (rig[Bone.L_Hand].position - rig[Bone.L_Forearm].position).magnitude) * 0.9f; var hips = rig.bones[0]; var spine = rig[Bone.Spine]; var start = hips.position;
            for (var i = 0; i < 4; i++)
            {
                var s = (a.position + b.position) * 0.5f; var far = (mid - s).magnitude - arm; if (far < 0.005f) break; var axis = Vector3.Cross(s - spine.position, mid - spine.position); if (axis.sqrMagnitude > 1e-5f) { var q = Quaternion.AngleAxis(Mathf.Min(16f, far * 75f) * w, axis); spine.rotation = q * spine.rotation; rig[Bone.Neck].rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(q), 0.8f) * rig[Bone.Neck].rotation; }
                var by = hips.position + (mid - s).normalized * (Mathf.Min(0.09f, far * 0.5f) * w) - start; by.y = Mathf.Clamp(by.y, -0.16f * size, (mid.y > s.y + 0.4f * size ? 0.24f : 0.07f) * size); hips.position = start + Vector3.ClampMagnitude(by, 0.3f * size);      // up on whatever lies there, to the highest board
            }
            Poser.Foot(rig, true, fl); Poser.Foot(rig, false, fr); rig[Bone.L_Foot].rotation = ql; rig[Bone.R_Foot].rotation = qr; Poser.Hand(rig, true, _holdL, _fingers, _back, w); Poser.Hand(rig, false, _holdR, _fingers, _back, w);
        }

        /// <summary>The first steps out of the ground are a stumble: trunk ahead of the legs, swaying, until he has his balance.</summary>
        void Lurch(float dt)
        {
            if (_unearth.Leaving) _lurch = 1f; if (_lurch <= 0f || LegsGone) return; _lurch = Mathf.Max(0f, _lurch - dt / 1.2f); var k = Mathf.SmoothStep(0f, 1f, _lurch) * (1f - _unearth.Weight); if (k <= 0f) return;
            var r = transform.right; Twist(Bone.Spine, Quaternion.AngleAxis(20f * k, r) * Quaternion.AngleAxis(Mathf.Sin(_lurch * 9f + _quirk * 3f) * 11f * k, transform.forward), 1f); Twist(Bone.Neck, Quaternion.AngleAxis(-14f * k, r), 1f);
        }
        protected void Twist(Bone b, Quaternion q, float share) { var t = rig[b]; t.rotation = Quaternion.Slerp(Quaternion.identity, q, share) * t.rotation; }

        /// <summary>The earth gives way where he comes through it, and thuds where a hand comes down.</summary>
        void Earth(Vector3 at, float size, bool down)
        {
            var s = down && Through != SurfaceType.Dirt ? SurfaceType.Concrete : Through; Services.Vfx.Dust(s, at + Vector3.up * 0.02f, Vector3.up, size * (down ? 0.8f : 1.4f)); if (size < 0.6f) return; Services.Audio.PlayImpact(s, at); if (size >= 1f) Services.Audio.PlayAt(Cues.Land, at, 0.5f * size, down ? 0.75f : 0.6f);
        }

        /// <summary>Belly and hands on the floor.</summary>
        void Thud()
        {
            var p = rig[Bone.Spine2].position; var ground = Physics.Raycast(p + Vector3.up * 0.4f, Vector3.down, out var h, 1.2f, Layers.MoveMask, QueryTriggerInteraction.Ignore); _flinch.Kick(new Vector3(90f, 50f * _quirk, 0f));
            Services.Audio.PlayAt(Cues.Land, p, 0.9f, 0.8f); if (ground) for (var s = -1; s < 2; s += 2) Services.Vfx.Dust(Surface.Of(h.collider), h.point + transform.right * (s * 0.24f), h.normal * 0.35f + transform.right * s, 1.1f);      // out from under him to both sides
        }

        // ------------------------------------------------------------ death
        public override void Die(in KillInfo kill)
        {
            if (_dead) return; _dead = true; _deadAt = Time.time; foreach (var h in hitboxes) h.gameObject.SetActive(false); rig.Material.SetColor("_GlowColor", Color.black);
            if ((kill.Final.Flags & ShotFlags.Ash) != 0) { SetBurning(false); if (plate && plate.enabled) Dismember(HitZone.Head, kill.Final); _wave = kill.Final; if (Heavy) _knees = Time.time; else BlowAway(); return; }
            if (_unearth.Active && _unearth.State != Unearth.Depth.Up)
            {
                if (_unearth.State == Unearth.Depth.Buried) { _sink = true; _unearth.Sink(); } else if (_unearth.State == Unearth.Depth.Half) _unearth.Drop(); else { _slump = true; Fall(); }
                return;
            }
            _unearth.Stop(); _vault.Stop();
            // Physics cannot free legs that are in the ground: it would leave him standing in it up to the waist.
            if (_player.Acting(out var share) == _rise && share < RiseUp) { if (share < RiseOut) { _sink = true; Services.Vfx.Dust(SurfaceType.Dirt, transform.position + Vector3.up * 0.05f, Vector3.up, 3f); _player.Rewind(Mathf.Max(1.2f, share * clips.entries[_rise].clip.length / 0.6f)); } else { _slump = true; Fall(); } return; }
            animator.enabled = false; if (Sinks(kill)) return;
            _thud = kill.Final.Weapon && kill.Final.Weapon.weaponClass == WeaponClass.Shotgun && kill.Final.Distance < 7f; ragdoll.Enter(kill.Final, true, (_gone >> 5 & 1) - (_gone >> 4 & 1));
        }
        /// <summary>A clip that answers a hit begins one picture later. For whoever can be hit and killed by the same shot (the vest first, then he): an animator that is switched off with a new clip in it shows him once with his arms straight out.</summary>
        protected virtual bool Waits => false; bool _staggers;
        /// <summary>He does not fall at once: true, and from now on Dying poses him, until it calls GoDown.</summary>
        protected virtual bool Sinks(in KillInfo kill) => false;
        /// <summary>Every picture of a dead man, also when physics has him.</summary>
        protected virtual void Dying(float dt) { }
        /// <summary>From here on he falls, that way.</summary>
        protected void GoDown(Vector3 way) { _thud = true; ragdoll.Soft = true; ragdoll.Enter(new DamageInfo { Type = DamageType.Fall, Point = rig[Bone.Spine1].position, Direction = way }, false); }
        /// <summary>The wave of the Nuke takes him off his feet and burns him in the air. Who still sticks in the ground burns where he is.</summary>
        void BlowAway()
        {
            _knees = -1f; var trunk = rig[Bone.Spine1]; _ash.Light(rig, trunk, trunk.up, Heavy ? 1.5f : 1f); var stuck = _unearth.Active && _unearth.State != Unearth.Depth.Up; _unearth.Stop(); _vault.Stop(); animator.enabled = false; if (!stuck) ragdoll.Enter(_wave, true, (_gone >> 5 & 1) - (_gone >> 4 & 1));
        }
        const float KneeTime = 0.5f, KneeRise = 0.45f;
        /// <summary>A Brute is too heavy to be swept off his feet: the wave drives him down on his knees. If he lives he gets up again, if not he burns from there.</summary>
        void Kneel()
        {
            var t = Time.time - _knees; if (!_dead && t > KneeTime + KneeRise) { _knees = -1f; return; } var k = Mathf.SmoothStep(0f, 1f, t / 0.17f) * (_dead ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (t - KneeTime) / KneeRise));
            var size = rig.Root.lossyScale.y; var hips = rig[Bone.Hips]; var left = rig[Bone.L_Foot].position; var right = rig[Bone.R_Foot].position; var ahead = transform.forward; hips.position += (Vector3.down * 0.42f + ahead * 0.10f) * (k * size); Leg(Bone.L_Thigh, left - ahead * (0.12f * k * size), ahead); Leg(Bone.R_Thigh, right - ahead * (0.30f * k * size), ahead);
            var bow = Quaternion.AngleAxis(46f * k, transform.right); Twist(Bone.Spine, bow, 0.4f); Twist(Bone.Spine2, bow, 0.4f); Twist(Bone.Neck, bow, 0.5f);
        }
        void Leg(Bone thigh, Vector3 ankle, Vector3 ahead) => Limb.Reach(rig[thigh], rig[thigh + 1], rig[thigh + 2], ankle, rig[thigh].position + ahead * 3f, Vector3.right);

        /// <summary>The trunk has dropped onto the floor and the legs have come out behind it: the rest is physics.</summary>
        void Limp() { _slump = false; animator.enabled = false; ragdoll.Track(Time.deltaTime); ragdoll.Enter(new DamageInfo { Type = DamageType.Fall, Point = rig[Bone.Spine1].position, Direction = transform.forward }, false, 0); }

        const float CorpseTime = 6f;
        void FadeCorpse()
        {
            if (_ash.On) { Dwindle(1f - (Time.time - _deadAt) / 0.6f); if (_ash.Tick()) rig.Show(false); return; }
            if (_thud && Time.time > _deadAt + 0.25f && rig[Bone.Spine1].position.y < transform.position.y + 0.32f * rig.Root.localScale.y) { _thud = false; Thud(); }
            if (_sink) { if (Time.time < _deadAt + 0.75f) return; _sink = false; animator.enabled = false; rig.Show(false); return; }
            var t = Time.time - _deadAt - CorpseTime; if (t < 0) return; var c = new Color(1, 1, 1, Mathf.Clamp01(1f - t)); rig.Fade(c); Dwindle(1f - t); if (t > 1f) rig.Show(false);
            if (plate && plate.enabled) { _own ??= plate.material; _own.SetColor("_BaseColor", c); if (t > 1f) plate.enabled = false; }      // the steel goes with the face
        }

        public override void Revive()
        {
            Setup(); EndWaltz(); Dismiss(); ragdoll.Leave(); rig.ReferencePose(); _player.StopAll(); _ash.Reset(); _knees = -1f; _dead = false; _posed = false; animator.enabled = true; _gone = 0; _burn = _burnWant = 0f; SetBurning(false); _flinch = default; _feet.Reset(); _prone.Reset(); _unearth.Stop(); _vault.Stop(); _lurch = _hold = 0f; _fallAt = -1f; _pullFrom = 0f; _slump = _sink = false; animator.cullingMode = Culling; _speed = 0f; Going = Vector3.zero; _staggers = false; _lastPos = transform.position; Fingers(); foreach (var h in hitboxes) h.gameObject.SetActive(true);
            var m = rig.Material; m.SetFloat("_Gone", 0); m.SetFloat("_Burn", 0); m.SetColor("_BaseColor", Color.white); m.SetColor("_GlowColor", eyes); rig.Show(true); if (plate) plate.enabled = true; if (_own) _own.SetColor("_BaseColor", Color.white);
        }

        /// <summary>Shows a gait at once, as if moving at its natural speed. For pictures and tests.</summary>
        public void Settle(UndeadGait gait, float phase, bool moving = true)
        {
            Setup(); _want = gait; _posed = false; _speed = moving ? GaitSpeed(gait) : 0f; _moving = moving; _phase = phase; _idlePhase = phase; Locomotion(0.0001f); _player.Evaluate();
        }
        /// <summary>Holds one frame of a named clip. For pictures and tests.</summary>
        public void Hold(string clip, float time) { Setup(); rig.ReferencePose(); Fingers(); clips.entries[clips.IndexOf(clip)].clip.SampleAnimation(gameObject, time); }
    }
}
