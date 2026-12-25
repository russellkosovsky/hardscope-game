using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The undead of the White House that do more than walk and hit, bosses included: moves of their own (clips named like the act, Tools/characters/clips_house.py), a carriage between them, things in their hands, armour that comes off, a coat of fire.
    /// </summary>
    public class SpecialBody : UndeadBody
    {
        /// <summary>A thing it carries, by the name the boss calls it. during: only seen in this act. until: gone once the blow of that act has fallen.</summary>
        [Serializable] public struct Thing { public string name; public Transform at; public string during; public bool untilHit; }

        [SerializeField, Tooltip("Colour over the clothes")] Color cloth = Color.white;
        [SerializeField] Thing[] things = Array.Empty<Thing>();
        [SerializeField, Tooltip("Hands closed around something: left, right")] bool fistLeft, fistRight;
        [SerializeField, Tooltip("Body armour, in the order in which it goes if nobody says where it was hit")] MeshRenderer[] armour = Array.Empty<MeshRenderer>();
        [SerializeField, Tooltip("Gardener: the half of the shears that turns")] Transform half;
        [SerializeField, Tooltip("General: flames around the whole body")] Material coat;
        [SerializeField, ColorUsage(false, true), Tooltip("Light from inside at full strength; nothing for those whose eyes are all that glows")] Color inside = Color.black;

        static readonly int Burn = Shader.PropertyToID("_Burn"), GlowColor = Shader.PropertyToID("_GlowColor"), Blood = Shader.PropertyToID("_Blood"), Strength = Shader.PropertyToID("_Strength"), Seed = Shader.PropertyToID("_Seed");
        // Where the Butler's hands are when the tray is his shield: metres of a man of normal size.
        static readonly Vector3 GuardR = new(0.215f, 1.10f, 0.45f), GuardL = new(-0.215f, 1.08f, 0.45f), UpR = new(-0.55f, 0.83f, 0.05f), UpL = new(0.55f, 0.83f, 0.05f);

        string _stance = "", _act = ""; float _heat, _heatWant, _guard, _bow, _bowWant, _swell, _swellWant, _swellRate, _hitAt, _look, _lookUp, _watchedAt = -9f; bool _gone, _upper, _breaks, _ran = true; int _worn; DamageInfo _lastHit; Vector3 _watch; Material _coat; GameObject _flames; StepRound _round; GardenTools _tools; Collapse _end; Keepsake[] _kept; Keepsake _prop; bool _propLeft, _open; Color _eyes;

        public override Transform Part(string name) { foreach (var t in things) if (t.name == name) return t.at; return null; }
        public override void SetStance(string stance)
        {
            _stance = stance ?? ""; _heatWant = _stance switch { "fire" => 1f, "wet" => 0.22f, "burnt" => 0.05f, _ => Kind == UndeadKind.General ? 0.6f : 0f }; _bowWant = _stance switch { "wet" => 30f, "burnt" => 22f, _ => 0f };
        }
        protected override float Fist(int side) => _open ? 0f : (side == 0 ? fistLeft || _act is "bell" or "plant" || _act == "slam" && fistRight : fistRight) ? 1f : 0f;

        protected override void Dressed(System.Random r)
        {
            Rig.Material.SetColor("_ClothTint", cloth); Body.Stiff = true; _round ??= new StepRound(); if (half) _tools ??= new GardenTools(Part("shears"), half, Part("sack"));
            if (coat && !_coat) { _coat = new Material(coat); _coat.SetFloat(Seed, (float)r.NextDouble()); }
            if (coat) foreach (var l in Rig.lods) l.sharedMaterials = new[] { Rig.Material, _coat };      // a second material on the last part of a mesh draws it once more
            if (Rig.Extra.Count == 0) { Rig.Extra.AddRange(armour); foreach (var t in things) if (t.at) Rig.Extra.AddRange(t.at.GetComponentsInChildren<Renderer>(true)); if (Kind >= UndeadKind.Butler) { _kept = new Keepsake[things.Length]; for (var i = 0; i < things.Length; i++) if (things[i].at && things[i].name is ("tray" or "shears" or "sabre")) _kept[i] = Keepsake.Of(things[i].at, transform.parent ? transform.parent.parent : null); } } Whole(); SetStance(""); _heat = _heatWant; Shine();
        }
        void Whole()
        {
            foreach (var a in armour) a.enabled = true; _worn = armour.Length; foreach (var t in things) if (t.at) t.at.gameObject.SetActive(string.IsNullOrEmpty(t.during)); _gone = _breaks = false; _act = ""; _ran = true; _swell = _swellWant = 0f; _guard = _bow = 0f; _round?.Reset(); _tools?.Reset(); Swell(0f); _end = null; _prop = null; _propLeft = false; _eyes = default; if (_open) { _open = false; Fingers(); } if (_kept != null) foreach (var k in _kept) if (k) k.Hide();
        }
        protected override void OnDestroy() { base.OnDestroy(); if (_coat) Destroy(_coat); if (_kept != null) foreach (var k in _kept) if (k) Destroy(k.gameObject); }

        // ------------------------------------------------------------ moves
        /// <summary>The clip of this name, run so that its blow falls after so many seconds. What comes behind the blow has its own time.</summary>
        public override bool PlayAct(string act, float seconds)
        {
            if (IsDead) return false; var i = Clips.Find(act); if (i < 0) return base.PlayAct(act, seconds); var e = Clips.entries[i]; var hit = Mathf.Max(0.05f, e.hit);
            _upper = Speed > 0.6f && act is ("swipe" or "slash" or "lunge" or "brand" or "throw" or "catch" or "bell" or "shears"); Player.Play(i, _upper, hit / Mathf.Max(0.05f, seconds), 0.25f); _act = act; _hitAt = Time.time + seconds; _ran = false;
            foreach (var t in things) if (t.at && !string.IsNullOrEmpty(t.during)) t.at.gameObject.SetActive(t.during == act); Fingers(); return true;
        }
        void EndAct() { _act = ""; foreach (var t in things) if (t.at && !string.IsNullOrEmpty(t.during)) t.at.gameObject.SetActive(false); Fingers(); }

        public override void Act(UndeadAct act, float seconds)
        {
            switch (act)
            {
                case UndeadAct.ArmourBreaks: while (BreakPiece(_lastHit)) { } _breaks = true; break;      // see Waits
                case UndeadAct.Swell: _swellWant = 1f; _swellRate = 1f / Mathf.Max(0.1f, seconds); PlayAct("swell", seconds); break;
                case UndeadAct.Burst: Burst(); break;
                case UndeadAct.BreatheIn: PlayAct("breathe", seconds); break;
                case UndeadAct.Scream: PlayAct("scream", 0.14f); break;
                case UndeadAct.Choke: PlayAct("choke", 0.15f); break;
            }
        }
        protected override bool Waits => true;
        public override void StopActions() { base.StopActions(); if (_act != "") EndAct(); _round?.Reset(); _tools?.Reset(); }
        public override void PlayHit(in DamageInfo info) { _lastHit = info; base.PlayHit(info); if (coat) Rig.Material.SetFloat(Blood, 0f); }

        // ------------------------------------------------------------ armour
        public override void ArmourLeft(float share) { var keep = Mathf.CeilToInt(Mathf.Clamp01(share) * armour.Length - 0.001f); while (_worn > Mathf.Max(1, keep) && BreakPiece(_lastHit)) { } }
        bool BreakPiece(in DamageInfo info)
        {
            MeshRenderer pick = null; var best = float.MaxValue; foreach (var a in armour) { if (!a.enabled) continue; var d = info.Point == Vector3.zero ? 0f : (a.bounds.center - info.Point).sqrMagnitude; if (d < best) { best = d; pick = a; } }
            if (!pick) return false; _worn--; pick.enabled = false; var mesh = pick.GetComponent<MeshFilter>().sharedMesh; var t = pick.transform; var dir = info.Direction == Vector3.zero ? -transform.forward : info.Direction.normalized; var mid = pick.bounds.center; var side = mid - Rig[Bone.Spine1].position; side.y = 0f; side.Normalize();
            Gib.Throw(mesh, pick.sharedMaterial, t.position, t.rotation, t.lossyScale, side * 2.2f - dir * 0.6f + Vector3.up * 2.0f, UnityEngine.Random.insideUnitSphere * 9f, 5f); Services.Vfx.Impact(SurfaceType.Metal, mid, side, dir, 1.2f); return true;
        }

        // ------------------------------------------------------------ the Burster
        void Swell(float k) { foreach (var l in Rig.lods) if (l.sharedMesh && l.sharedMesh.blendShapeCount > 0) l.SetBlendShapeWeight(0, k * 100f); }
        /// <summary>Nothing is left of it but rags and limbs in the air.</summary>
        void Burst()
        {
            if (_gone) return; _gone = true; Rig.Show(false); var root = Rig.Root;
            foreach (var s in Rig.Body.severed) { var at = root.TransformPoint(s.at); var d = at - Rig[Bone.Spine1].position; Gib.Throw(s.mesh, Rig.Material, at, root.rotation, root.lossyScale, d.normalized * 4.5f + Vector3.up * UnityEngine.Random.Range(2f, 4.5f), UnityEngine.Random.insideUnitSphere * 13f, 5f); }
            var mid = Rig[Bone.Spine1].position; Services.Vfx.Play("zm/gib", mid, Quaternion.LookRotation(Vector3.up)); for (var i = 0; i < 3; i++) Services.Vfx.Blood(mid + UnityEngine.Random.insideUnitSphere * 0.25f, UnityEngine.Random.onUnitSphere, Vector3.up, HitZone.Chest, true, null);
        }

        // ------------------------------------------------------------ every frame, over the clip
        /// <summary>He keeps his eyes on this point.</summary>
        public override void Watch(Vector3 point) { _watch = point; _watchedAt = Time.time; }

        protected override void AfterPose(float dt)
        {
            if (_breaks) { _breaks = false; PlayAct("break", 0.1f); }
            if (_act != "") { if (!_ran && Time.time >= _hitAt) { _ran = true; Player.Pace(_upper, 1f); foreach (var t in things) if (t.untilHit && t.at) t.at.gameObject.SetActive(false); } if (_ran && !Player.Busy(_upper)) EndAct(); }
            var covered = _upper && _act != "" ? 1f : Player.Covered; var free = 1f - covered;
            if (_bow != _bowWant) _bow = Mathf.MoveTowards(_bow, _bowWant, dt * 45f); if (_bow > 0.01f) { var q = Quaternion.AngleAxis(_bow * free, transform.right); Twist(Bone.Spine, q, 0.4f); Twist(Bone.Spine2, q, 0.6f); }
            if (LegsBusy) _round.Reset(); else { var foot = _round.Apply(Rig, transform, Speed < 0.15f && covered < 0.02f, dt); if (foot >= 0) Footstep(foot == 0 ? Bone.L_Foot : Bone.R_Foot); }
            LookAt(dt, free); Guard(dt, free); _tools?.Apply(Rig, transform, _act is "shears" or "roots" or "furrow", dt);
            if (_swell != _swellWant || _swell > 0f) { _swell = Mathf.MoveTowards(_swell, _swellWant, dt * _swellRate); Swell(Mathf.Clamp01(_swell * _swell + Mathf.Sin(Time.time * Mathf.Lerp(9f, 34f, _swell)) * 0.10f * _swell)); }
            Shine(dt);
        }
        void LookAt(float dt, float free)
        {
            var on = Time.time < _watchedAt + 0.5f && Kind >= UndeadKind.Butler; var to = on ? _watch - Head.position : transform.forward; var flat = new Vector2(to.x, to.z).magnitude; var yaw = on ? Mathf.Clamp(Mathf.DeltaAngle(transform.eulerAngles.y, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), -55f, 55f) : 0f; var up = on ? Mathf.Clamp(-Mathf.Atan2(to.y, flat) * Mathf.Rad2Deg, -25f, 30f) : 0f;
            _look = Smooth.Damp(_look, yaw, 0.10f, dt); _lookUp = Smooth.Damp(_lookUp, up, 0.10f, dt); var k = Mathf.Lerp(0.35f, 1f, free); if (Mathf.Abs(_look) + Mathf.Abs(_lookUp) < 0.1f) return; var q = Quaternion.AngleAxis(_look * k, Vector3.up) * Quaternion.AngleAxis(_lookUp * k, transform.right); Twist(Bone.Neck, q, 0.45f); Twist(Bone.Head, q, 0.55f);
        }
        void Guard(float dt, float free)
        {
            _guard = Mathf.MoveTowards(_guard, _stance == "guard" ? 1f : 0f, dt / 0.35f); var w = Mathf.SmoothStep(0f, 1f, _guard) * free; if (w <= 0f) return; var root = Rig.Root; var breath = Mathf.Sin(Time.time * 1.7f) * 0.006f; var back = -root.forward; var lift = Vector3.up * breath;
            Poser.Hand(Rig, false, root.TransformPoint(GuardR + lift), root.TransformDirection(UpR), back, w); Poser.Hand(Rig, true, root.TransformPoint(GuardL + lift), root.TransformDirection(UpL), back, w);
        }

        // ------------------------------------------------------------ light from inside
        void Shine(float dt = 0f)
        {
            if (inside.maxColorComponent <= 0f) return; _heat = Mathf.MoveTowards(_heat, _heatWant, dt * (_heatWant > _heat ? 0.9f : 1.6f)); var t = Time.time;
            var beat = 0.88f + 0.12f * Mathf.PerlinNoise(t * 3.1f, 0.3f) + 0.05f * Mathf.Sin(t * 2.2f); var k = coat ? Mathf.Lerp(0.04f, 1f, _heat) : Mathf.Lerp(0.55f, 2.6f, _swell * _swell); if (!IsDead) Rig.Material.SetColor(GlowColor, inside * (k * beat)); if (!coat) return;
            _coat.SetFloat(Strength, IsDead ? 0f : Mathf.Clamp01((_heat - 0.45f) / 0.55f)); Rig.Material.SetFloat(Burn, _heatWant < 0.1f ? 0.25f * (1f - _heat) : 0f);
            var fire = _stance == "fire" && !IsDead; if (fire && !_flames) _flames = Services.Vfx.Play("fire/body", Rig[Bone.Spine1].position, Quaternion.identity, Rig[Bone.Spine1]); else if (!fire && _flames) { _flames.transform.SetParent(null); _flames.SetActive(false); _flames = null; }
        }

        /// <summary>A dead hand lets go: stiff things would stand out of the corpse, and the sack hangs on no bone at all.</summary>
        void LetGo(Vector3 push)
        {
            for (var i = 0; i < things.Length; i++)
            {
                var t = things[i]; if (!t.at || !t.at.gameObject.activeSelf) continue; if (Kind >= UndeadKind.Butler && Keep(i)) { t.at.gameObject.SetActive(false); continue; }
                foreach (var f in t.at.GetComponentsInChildren<MeshFilter>()) { var r = f.GetComponent<MeshRenderer>(); if (r.enabled) Gib.Throw(f.sharedMesh, r.sharedMaterial, f.transform.position, f.transform.rotation, f.transform.lossyScale, push + Vector3.up * 1.2f + transform.right * UnityEngine.Random.Range(-0.6f, 0.6f), UnityEngine.Random.insideUnitSphere * 2.5f, 8f); }
                t.at.gameObject.SetActive(false);
            }
        }
        
        // ------------------------------------------------------------ the end of a boss: on his knees, one breath, and over
        protected override bool Sinks(in KillInfo kill) { if (Kind < UndeadKind.Butler) return false; _end = new Collapse(); _end.Begin(Rig, transform, Going, Time.time < _watchedAt + 1f ? _watch : Vector3.down * 999f); return true; }
        protected override void Dying(float dt)
        {
            if (_end is not { Active: true }) return; var over = _end.Apply(Rig, transform, _watch, dt); if (_prop) HoldOnTo(_prop); Rig.Material.SetColor(GlowColor, _eyes * Eyes(_end.Share)); Body.Track(dt);
            if (_end.Struck) { var at = _end.KneesAt; at.y -= 0.08f * Rig.Root.lossyScale.y; Services.Vfx.Dust(Physics.Raycast(at + Vector3.up * 0.4f, Vector3.down, out var h, 1f, Layers.SightMask, QueryTriggerInteraction.Ignore) ? Surface.Of(h.collider) : SurfaceType.Concrete, at, Vector3.up, 1.7f); Services.Audio.PlayAt(Cues.Land, at, 1f, 0.62f); Services.Vfx.Shake(at, 0.4f, 18f); }
            if (!over) return; _prop = null; _open = true; Fingers(0.6f); GoDown(_end.Way);
        }
        /// <summary>The light in his eyes flares when he is hit, sinks with him, comes back while he looks up, and goes out.</summary>
        static float Eyes(float share) => share < 0.12f ? 1.8f : share < 0.6f ? Mathf.Lerp(1.4f, 0.25f, (share - 0.12f) / 0.4f) : share < 0.86f ? Mathf.Lerp(0.25f, 1.1f, (share - 0.6f) / 0.14f) : Mathf.Lerp(1.1f, 0f, (share - 0.86f) / 0.12f);

        /// <summary>Things of a boss stay in the world. A blade he drives into the ground to hold on to it, where there is ground for it; the tray rolls away.</summary>
        bool Keep(int i)
        {
            var t = things[i]; if (!_kept[i]) return false; if (t.name == "tray") { _kept[i].Drop(t.at, transform.right * 0.8f + transform.forward * 0.25f); return true; }      // to his side, never back through himself
            var size = Rig.Root.lossyScale.y; var left = _end is { Active: true } && Vector3.Dot(_end.Way, transform.right) > 0.25f; var from = transform.position + Vector3.up * (0.8f * size);
            foreach (var (x, z) in new[] { (0.43f, 0.40f), (0.45f, 0.14f), (0.40f, -0.10f) })
            {
                var to = transform.TransformPoint((left ? -x : x) * size, 0f, z * size); if (Physics.Linecast(from, to + Vector3.up * 0.3f, Layers.SightMask, QueryTriggerInteraction.Ignore) || !Physics.Raycast(to + Vector3.up * 0.6f, Vector3.down, out var h, 1f, Layers.SightMask, QueryTriggerInteraction.Ignore) || h.normal.y < 0.9f || Mathf.Abs(h.point.y - transform.position.y) > 0.25f || Surface.Of(h.collider) is SurfaceType.Metal or SurfaceType.Glass) continue;
                _kept[i].Drive(t.at, h.point, to - transform.position); if (_end is { Active: true }) { _prop = _kept[i]; _propLeft = left; } return true;
            }
            return false;
        }
        /// <summary>His hand on the shaft of what stands in the ground beside him, lower and lower, until he has no strength left.</summary>
        void HoldOnTo(Keepsake k)
        {
            var w = Mathf.SmoothStep(0f, 1f, _end.Share / 0.12f) * (1f - Mathf.SmoothStep(0f, 1f, (_end.Share - 0.9f) / 0.08f)); if (w <= 0f) return; var size = Rig.Root.lossyScale.y; var at = k.Shaft(Mathf.Lerp(0.98f, 0.80f, Mathf.InverseLerp(0.15f, 0.6f, _end.Share)) * size); var arm = at - Rig[_propLeft ? Bone.L_UpperArm : Bone.R_UpperArm].position; arm.y = 0f; arm = arm.sqrMagnitude > 0.001f ? arm.normalized : transform.forward; var back = Vector3.Cross(Vector3.up, arm) * (_propLeft ? -1f : 1f);
            Poser.Hand(Rig, _propLeft, at - (arm * 0.085f - back * 0.03f) * size, arm, back, w);
        }
        public override void Die(in KillInfo kill) { if (IsDead) return; _eyes = Rig.Material.GetColor(GlowColor); base.Die(kill); if (_act != "") EndAct(); LetGo(Vector3.ClampMagnitude(kill.Final.Direction, 1f)); if (_coat) _coat.SetFloat(Strength, 0f); if (_flames) { _flames.transform.SetParent(null); _flames.SetActive(false); _flames = null; } }
        public override void Revive() { base.Revive(); Whole(); SetStance(""); _heat = _heatWant; Shine(); }

        /// <summary>For pictures: this moment of an act or a gait, with everything the code adds to it.</summary>
        public void Show(string clip, float time, string stance = "") { Hold(clip, time); SetStance(stance); _heat = _heatWant; _guard = stance == "guard" ? 1f : 0f; _act = clip; foreach (var t in things) if (t.at && !string.IsNullOrEmpty(t.during)) t.at.gameObject.SetActive(t.during == clip); Fingers(); _tools?.Reset(); for (var i = 0; i < 12; i++) { Guard(0.1f, 1f); _tools?.Apply(Rig, transform, clip is "shears" or "roots" or "furrow", 0.1f); } Shine(1f); }
    }
}
