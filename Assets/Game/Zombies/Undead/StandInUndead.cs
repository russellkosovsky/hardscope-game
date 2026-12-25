using UnityEngine;

namespace Hardscope
{
    /// <summary>A crude jointed body used only when the characters module has no prefab for a kind, so the mode always runs.</summary>
    public class StandInUndead : UndeadVisual
    {
        UndeadKind _kind; Transform _head, _torso; readonly Transform[] _arms = new Transform[2], _legs = new Transform[2]; readonly Hitbox[] _boxes = new Hitbox[6];
        float _scale = 1f, _phase, _speed, _lift, _attackT = 9f, _workT = 9f, _workLen, _climbT = 9f, _fall; bool _dead;

        public override UndeadKind Kind => _kind;
        public override Transform Head => _head;
        public override bool LegsGone => !_legs[0].gameObject.activeSelf && !_legs[1].gameObject.activeSelf;

        public void Build(UndeadKind kind, Material material)
        {
            _kind = kind; _scale = kind == UndeadKind.Brute ? 1.35f : 1f; var hound = kind == UndeadKind.Hound;
            _torso = Part("Torso", transform, new Vector3(0, hound ? 0.55f : 1.15f, 0), hound ? new Vector3(0.3f, 0.35f, 0.9f) : new Vector3(0.42f, 0.6f, 0.26f), HitZone.Chest, 0);
            _head = Part("Head", transform, hound ? new Vector3(0, 0.7f, 0.6f) : new Vector3(0, 1.62f, 0.05f), Vector3.one * 0.24f, HitZone.Head, 1);
            for (var i = 0; i < 2; i++)
            {
                var x = i == 0 ? -1f : 1f;
                _arms[i] = Part("Arm" + i, transform, hound ? new Vector3(x * 0.12f, 0.25f, 0.35f) : new Vector3(x * 0.28f, 1.35f, 0.25f), hound ? new Vector3(0.1f, 0.5f, 0.1f) : new Vector3(0.11f, 0.11f, 0.6f), HitZone.Arm, 2 + i);
                _legs[i] = Part("Leg" + i, transform, hound ? new Vector3(x * 0.12f, 0.25f, -0.35f) : new Vector3(x * 0.12f, 0.42f, 0), hound ? new Vector3(0.1f, 0.5f, 0.1f) : new Vector3(0.15f, 0.85f, 0.16f), HitZone.Leg, 4 + i);
            }
            foreach (var r in GetComponentsInChildren<Renderer>()) r.sharedMaterial = material;
            transform.localScale = Vector3.one * _scale;
        }

        Transform Part(string n, Transform parent, Vector3 at, Vector3 size, HitZone zone, int i)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.layer = Layers.Hitbox; g.transform.SetParent(parent, false); g.transform.localPosition = at; g.transform.localScale = size;
            var h = g.AddComponent<Hitbox>(); h.Zone = zone; h.Owner = GetComponentInParent<Actor>(); _boxes[i] = h; return g.transform;
        }

        public override void Randomize(int seed) { _phase = seed * 0.37f; transform.localScale = Vector3.one * (_scale * (0.94f + (seed & 15) * 0.008f)); }
        public override float GaitSpeed(UndeadGait g) => _kind == UndeadKind.Hound ? 7f : g switch { UndeadGait.Shamble => 0.9f, UndeadGait.Walk => 1.5f, UndeadGait.Jog => 3.2f, UndeadGait.Sprint => 5.2f, _ => 1.1f };
        public override void SetGait(UndeadGait g, float speedScale) => _speed = GaitSpeed(g) * speedScale;
        public override float PlayAttack() { _attackT = 0; return _kind == UndeadKind.Brute ? 0.75f : 0.4f; }
        public override float PlayTearBoard() { _workT = 0; return _workLen = 1.3f; }
        public override float PlayClimb() { _climbT = 0; return 1.4f; }
        public override float PlayRise() { _lift = -1.9f; return 1.8f; }
        public override void PlayHit(in DamageInfo info) => _torso.localRotation = Quaternion.Euler(-12, 0, 0);
        public override bool Dismember(HitZone zone, in DamageInfo info)
        {
            Transform t = zone switch { HitZone.Head => _head, HitZone.Arm => Hit(_arms, info), HitZone.Leg => Hit(_legs, info), _ => null };
            if (!t || !t.gameObject.activeSelf) return false;
            t.gameObject.SetActive(false); if (zone == HitZone.Leg) foreach (var l in _legs) l.gameObject.SetActive(false);
            return true;
        }
        static Transform Hit(Transform[] pair, in DamageInfo info) => info.Collider && info.Collider.transform == pair[1] ? pair[1] : pair[0];
        public override void SetBurning(bool on) { }
        public override void Die(in KillInfo kill) { _dead = true; _fall = 0; foreach (var b in _boxes) b.GetComponent<Collider>().enabled = false; }
        public override void Revive()
        {
            _dead = false; _fall = 0; _lift = 0; transform.localRotation = Quaternion.identity; transform.localPosition = Vector3.zero;
            foreach (var b in _boxes) { b.gameObject.SetActive(true); b.GetComponent<Collider>().enabled = true; b.Owner = GetComponentInParent<Actor>(); }
        }

        void Update()
        {
            var dt = Time.deltaTime; _phase += dt * (1.5f + _speed * 2.2f); _attackT += dt; _workT += dt; _climbT += dt;
            if (_dead) { _fall = Mathf.Min(1f, _fall + dt * 2.5f); transform.localRotation = Quaternion.Euler(-88f * _fall * _fall, 0, 0); return; }
            _lift = Mathf.MoveTowards(_lift, LegsGone && _kind != UndeadKind.Hound ? -0.8f : 0f, dt * 1.1f); transform.localPosition = new Vector3(0, _lift, 0);
            _torso.localRotation = Quaternion.Slerp(_torso.localRotation, Quaternion.identity, dt * 8f);
            var swing = Mathf.Sin(_phase) * Mathf.Clamp(_speed * 14f, 0, 45f); _legs[0].localRotation = Quaternion.Euler(swing, 0, 0); _legs[1].localRotation = Quaternion.Euler(-swing, 0, 0);
            var reach = _attackT < 0.7f ? Mathf.Sin(_attackT / 0.7f * Mathf.PI) * 70f : _workT < _workLen ? Mathf.Sin(_workT * 9f) * 25f : 0f;
            _arms[0].localRotation = Quaternion.Euler(reach - 10f, 0, 0); _arms[1].localRotation = Quaternion.Euler(reach * 0.7f - 4f, 0, 0);
        }
    }
}
