using UnityEngine;

namespace Hardscope
{
    /// <summary>The hound: a burnt shepherd split open over embers. Same orders as the other undead; it has no limbs to lose and answers a board or a window with a leap.</summary>
    [DefaultExecutionOrder(200)]
    public class HoundBody : UndeadVisual
    {
        [SerializeField] Animator animator;
        [SerializeField] BodyRig rig;
        [SerializeField] ClipSet clips;
        [SerializeField] Ragdoll ragdoll;
        [SerializeField] Hitbox[] hitboxes;
        [SerializeField] BodyAsset body;
        [SerializeField] Transform head, chest, neck;
        [SerializeField, ColorUsage(false, true)] Color embers = new(1.9f, 0.30f, 0.025f);

        protected ClipPlayer Player => _player; protected ClipSet Clips => clips; protected bool IsDead => _dead;
        /// <summary>It shows its teeth to whom it looks at.</summary>
        protected virtual bool Snarls => true;
        protected virtual Color Coat(System.Random r) { var v = Mathf.Lerp(0.75f, 1.1f, (float)r.NextDouble()); return new Color(v, v * 0.97f, v * 0.94f); }

        ClipPlayer _player; HoundGait _run; readonly int[] _gait = new int[5]; int _idle, _leap, _snap, _rise, _stagger; float _idlePhase, _deadAt, _pulse, _burn; bool _dead; Vector3 _prey; float _preyAt = -1f, _gaze; Spring3 _flinch; GameObject _fire; Transform _jaw; Renderer[] _teeth;

        public override UndeadKind Kind => UndeadKind.Hound;
        public override Transform Head => head;
        public override bool LegsGone => false;
        public BodyRig Rig => rig;
        public Ragdoll Body => ragdoll;

        void Awake() { Setup(); Randomize(Random.Range(0, 1 << 20)); }
        void Setup()
        {
            if (_player != null) return;
            _player = new ClipPlayer(animator, clips); _run = new HoundGait(body); animator.cullingMode = Application.isBatchMode ? AnimatorCullingMode.AlwaysAnimate : AnimatorCullingMode.CullUpdateTransforms;
            _gait[0] = clips.IndexOf("Shamble_0"); _gait[1] = clips.IndexOf("Walk_0"); _gait[2] = clips.IndexOf("Jog_0"); _gait[3] = clips.IndexOf("Sprint_0"); _gait[4] = clips.IndexOf("Crawl_0"); _idle = clips.IndexOf("Idle_0"); _leap = clips.IndexOf("Attack_0"); _snap = clips.IndexOf("Attack_1"); _rise = clips.IndexOf("Rise"); _stagger = clips.IndexOf("Stagger"); Claim();
        }
        void OnDestroy() => _player?.Dispose();
        void OnTransformParentChanged() => Claim();
        void OnDisable() { if (rig.Body) rig.ReferencePose(); SetBurning(false); }
        void Claim() { var a = GetComponentInParent<Actor>(); if (a) foreach (var h in hitboxes) h.Owner = a; }

        public override void Randomize(int seed)
        {
            Setup(); var r = new System.Random(seed); float R(float a, float b) => Mathf.Lerp(a, b, (float)r.NextDouble()); rig.Wear(body, R(0.94f, 1.08f)); var m = rig.Material; if (_teeth == null) Teethe(); _idlePhase = R(0, 1); _pulse = R(0, 6);
            m.SetColor("_SkinTint", Coat(r)); m.SetVector("_GrimeOffset", new Vector4(R(0, 1), R(0, 1), 1.6f, 0)); m.SetFloat("_Blood", Snarls ? R(0.05f, 0.2f) : 0f); m.SetFloat("_Dirt", Snarls ? R(0.1f, 0.4f) : 0.05f); m.SetFloat("_Gone", 0);
        }
        void Teethe()
        {
            if (!Snarls) { _jaw = head.Find("Jaw"); _teeth = System.Array.Empty<Renderer>(); return; }
            _jaw = head.Find("Jaw"); _teeth = HoundTeeth.Give(head, body.joints[System.Array.IndexOf(rig.bones, head)], _jaw, body.joints[System.Array.IndexOf(rig.bones, _jaw)], rig.Material);
            if (!rig.lodGroup) return; var l = rig.lodGroup.GetLODs(); var near = new System.Collections.Generic.List<Renderer>(l[0].renderers); near.AddRange(_teeth); l[0].renderers = near.ToArray(); rig.lodGroup.SetLODs(l);
        }
        void Show(bool on) { rig.Show(on); foreach (var r in _teeth) r.enabled = on; }
        public override float GaitSpeed(UndeadGait gait) { Setup(); return clips.entries[_gait[(int)gait]].Speed * rig.Root.localScale.x; }
        /// <summary>Nothing to choose: its gait follows from how fast it is moved.</summary>
        public override void SetGait(UndeadGait gait, float speedScale = 1f) { }
        /// <summary>Leaps, and only snaps at somebody who lies on the ground. Out of a gallop it goes on running until it takes off (ZombieActor.TakeOff), and takes off from its hind legs.</summary>
        public override float PlayAttack() { var c = Watching && _prey.y - transform.position.y < 0.8f ? _snap : _leap; if (c == _leap) _run.Leaps(0.19f); _player.Play(c, false, 1.05f, 0.14f, fadeIn: c == _leap && _run.Galloping > 0.5f ? 0.19f : 0.09f); return clips.entries[c].hit / 1.05f; }
        public override void Watch(Vector3 point) { _prey = point; _preyAt = Time.time; }
        bool Watching => Time.time - _preyAt < 0.1f;
        public override float PlayTearBoard() => _player.Play(_snap, false);
        public override float PlayClimb() => _player.Play(_leap, false);
        public override float PlayRise() => _player.Play(_rise, false, 1f, 0.2f, false, true);
        public override void StopActions() { Setup(); _player.StopAll(); }
        public override void PlayHit(in DamageInfo info)
        {
            if (_dead) { ragdoll.Push(info); return; }
            var d = transform.InverseTransformDirection(info.Direction); _flinch.Kick(new Vector3(d.z * 130f, d.x * 160f, -d.x * 120f)); if (info.Amount > 90f && !_player.Busy(false)) _player.Play(_stagger, false, 1.2f);
        }
        public override bool Dismember(HitZone zone, in DamageInfo info) => false;
        public override void SetBurning(bool on)
        {
            _burn = on ? 1f : 0f; if (on && !_fire) _fire = Services.Vfx.Play("fire/body", chest.position, Quaternion.identity, chest); else if (!on && _fire) { _fire.transform.SetParent(null); _fire.SetActive(false); _fire = null; }
        }

        protected virtual void Update()
        {
            var dt = Time.deltaTime; var heat = _dead ? Mathf.Clamp01(1f - (Time.time - _deadAt) / 2.5f) : 0.8f + 0.35f * Mathf.Sin(Time.time * 5f + _pulse) * Mathf.PerlinNoise(Time.time * 1.7f, _pulse); rig.Material.SetColor("_GlowColor", embers * (heat + _burn));
            if (_dead && _ash.On) { if (_ash.Tick()) Show(false); return; }
            if (_dead) { var t = Time.time - _deadAt - 5f; if (t >= 0) { rig.Material.SetColor("_BaseColor", new Color(1, 1, 1, Mathf.Clamp01(1f - t))); if (t > 1f) Show(false); } return; }
            Stand(dt);
        }
        /// <summary>Under everything lies the pose of one who stands and breathes. How it moves its body over the ground is up to HoundGait.</summary>
        void Stand(float dt) { _player.ClearWeights(); _player.Add(_idle, 1f); _idlePhase = Mathf.Repeat(_idlePhase + dt / 3f, 1f); _player.Apply(0f, _idlePhase, 0f, dt); }
        void LateUpdate()
        {
            if (_dead) return; _flinch.Step(Vector3.zero, 4.5f, 0.42f, Time.deltaTime);
            if (animator.cullingMode != AnimatorCullingMode.AlwaysAnimate && !rig.IsVisible) { _run.Forget(); return; }
            _run.Apply(rig, 1f - _player.Covered, Time.deltaTime);
            if (_flinch.Value.sqrMagnitude > 0.04f) { var q = transform.rotation * Quaternion.Euler(Vector3.ClampMagnitude(_flinch.Value, 26f)) * Quaternion.Inverse(transform.rotation); neck.rotation = q * neck.rotation; }
            _gaze = Smooth.Damp(_gaze, Watching ? 1f : 0f, 0.05f, Time.deltaTime); if (_gaze > 0.01f) { Turn(neck, 0.55f, 45f); Turn(head, 1f, 40f); if (Snarls) _jaw.localRotation = Quaternion.Euler((9f + 2.5f * Mathf.Sin(Time.time * 31f + _pulse)) * _gaze, 0f, 0f) * _jaw.localRotation; }      // it snarls at whom it looks at
            ragdoll.Track(Time.deltaTime);
        }
        /// <summary>Turns this bone so that the muzzle points at the prey, or a part of the way there. Nobody looks behind himself.</summary>
        void Turn(Transform bone, float share, float most)
        {
            Quaternion.FromToRotation(head.rotation * Muzzle, _prey - head.position).ToAngleAxis(out var angle, out var axis); bone.rotation = Quaternion.AngleAxis(Mathf.Min(angle * share, most) * _gaze * Mathf.InverseLerp(150f, 110f, angle), axis) * bone.rotation;
        }
        static readonly Vector3 Muzzle = new Vector3(0f, -0.35f, 1f).normalized;

        public override void Die(in KillInfo kill) { if (_dead) return; _dead = true; _deadAt = Time.time; animator.enabled = false; foreach (var h in hitboxes) h.gameObject.SetActive(false); if ((kill.Final.Flags & ShotFlags.Ash) != 0) { SetBurning(false); foreach (var r in _teeth) r.enabled = false; _ash.Light(rig, chest, transform.forward); } ragdoll.Enter(kill.Final); }
        readonly AshBody _ash = new();
        public override void Revive()
        {
            Setup(); ragdoll.Leave(); rig.ReferencePose(); _player.StopAll(); _ash.Reset(); _run.Forget(); _dead = false; animator.enabled = true; SetBurning(false); _flinch = default; foreach (var h in hitboxes) h.gameObject.SetActive(true); rig.Material.SetColor("_BaseColor", Color.white); Show(true);
        }
        /// <summary>Shows a gait at once. For pictures and tests.</summary>
        public void Settle(UndeadGait gait, float phase, bool moving = true) { Setup(); _idlePhase = phase; Stand(0f); _player.Evaluate(); _run.Show(rig, moving ? GaitSpeed(gait) : 0f, phase); rig.Material.SetColor("_GlowColor", embers); }
        public void Hold(string clip, float time) { Setup(); rig.ReferencePose(); clips.entries[clips.IndexOf(clip)].clip.SampleAnimation(gameObject, time); rig.Material.SetColor("_GlowColor", embers); }
    }
}
