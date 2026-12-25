using UnityEngine;

namespace Hardscope
{
    /// <summary>A plain mannequin with real hitboxes, used only when Resources/Soldier is missing, so bots and modes always run.</summary>
    public class StandInSoldier : SoldierVisual
    {
        Transform _hips, _torso, _head, _gun, _muzzle, _legL, _legR; Renderer[] _skin; Stance _stance; float _stride, _fall = -1f, _kick; Vector3 _fallAxis; static readonly int Colour = Shader.PropertyToID("_BaseColor"); static Material _base; MaterialPropertyBlock _block;
        public override Transform Head => _head; public override Transform Muzzle => _muzzle;

        public static StandInSoldier Build(Transform parent)
        {
            var s = new GameObject("StandInSoldier").AddComponent<StandInSoldier>(); s.transform.SetParent(parent, false); s.Make(); return s;
        }
        void Make()
        {
            _block = new MaterialPropertyBlock(); if (!_base) _base = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            _hips = Node("Hips", transform, new Vector3(0, 0.95f, 0)); _torso = Node("Torso", _hips, Vector3.zero); _head = Node("Head", _torso, new Vector3(0, 0.68f, 0));
            Part(PrimitiveType.Sphere, _head, Vector3.zero, new Vector3(0.23f, 0.27f, 0.25f), HitZone.Head); Part(PrimitiveType.Capsule, _torso, new Vector3(0, 0.5f, 0), new Vector3(0.14f, 0.08f, 0.14f), HitZone.Neck);
            Part(PrimitiveType.Cube, _torso, new Vector3(0, 0.32f, 0), new Vector3(0.42f, 0.32f, 0.26f), HitZone.Chest); Part(PrimitiveType.Cube, _torso, new Vector3(0, 0.05f, 0), new Vector3(0.36f, 0.24f, 0.23f), HitZone.Stomach);
            Part(PrimitiveType.Capsule, _torso, new Vector3(-0.27f, 0.26f, 0.08f), new Vector3(0.11f, 0.26f, 0.11f), HitZone.Arm); Part(PrimitiveType.Capsule, _torso, new Vector3(0.27f, 0.26f, 0.08f), new Vector3(0.11f, 0.26f, 0.11f), HitZone.Arm);
            _legL = Node("LegL", _hips, new Vector3(-0.11f, 0, 0)); _legR = Node("LegR", _hips, new Vector3(0.11f, 0, 0)); foreach (var l in new[] { _legL, _legR }) Part(PrimitiveType.Capsule, l, new Vector3(0, -0.47f, 0), new Vector3(0.16f, 0.47f, 0.17f), HitZone.Leg);
            _gun = Node("Gun", _torso, new Vector3(0.12f, 0.36f, 0.3f)); Part(PrimitiveType.Cube, _gun, new Vector3(0, 0, 0.15f), new Vector3(0.05f, 0.09f, 0.75f), null); _muzzle = Node("Muzzle", _gun, new Vector3(0, 0.02f, 0.55f)); _skin = GetComponentsInChildren<Renderer>();
        }
        static Transform Node(string n, Transform p, Vector3 at) { var t = new GameObject(n).transform; t.SetParent(p, false); t.localPosition = at; return t; }
        void Part(PrimitiveType type, Transform p, Vector3 at, Vector3 size, HitZone? zone)
        {
            var g = GameObject.CreatePrimitive(type); g.transform.SetParent(p, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = _base; var c = g.GetComponent<Collider>();
            if (zone is not { } z) { DestroyImmediate(c); return; }
            g.layer = Layers.Hitbox; g.AddComponent<Hitbox>().Zone = z;
        }

        public override void SetSkin(Team team, int variant) { var c = team switch { Team.Alpha => new Color(0.28f, 0.33f, 0.2f), Team.Bravo => new Color(0.09f, 0.09f, 0.1f), _ => new Color(0.32f, 0.27f, 0.2f) } * (1f + (variant % 4) * 0.12f); foreach (var r in _skin) { _block.SetColor(Colour, r.transform.parent == _gun ? Color.black : c); r.SetPropertyBlock(_block); } }
        public override void SetWeapon(WeaponDef weapon, bool upgraded = false) { var l = !weapon ? 1f : weapon.weaponClass switch { WeaponClass.Sniper => 1.35f, WeaponClass.Pistol => 0.35f, WeaponClass.Smg => 0.75f, _ => 1f }; _gun.localScale = new Vector3(1, 1, l); }
        public override void SetLocomotion(Vector3 v, bool grounded, Stance stance, bool sprinting, bool sliding)
        {
            _stance = stance; var flat = new Vector2(v.x, v.z).magnitude; _stride += flat * Time.deltaTime * 2.6f; var swing = grounded && !sliding ? Mathf.Sin(_stride) * Mathf.Min(38f, flat * 7f) : 20f;
            _legL.localRotation = Quaternion.Euler(sliding ? -80 : swing, 0, 0); _legR.localRotation = Quaternion.Euler(sliding ? -60 : -swing, 0, 0);
            var h = sliding ? 0.35f : stance == Stance.Stand ? 0.95f : stance == Stance.Crouch ? 0.5f : 0.18f; _hips.localPosition = Vector3.MoveTowards(_hips.localPosition, new Vector3(0, h, 0), Time.deltaTime * 5f);
        }
        public override void SetAim(Vector3 d, float weight)
        {
            _kick = Mathf.MoveTowards(_kick, 0, Time.deltaTime * 0.6f); var q = Quaternion.LookRotation(d); if (_stance == Stance.Prone) { _torso.rotation = q * Quaternion.Euler(75, 0, 0); _gun.rotation = q; return; }
            _torso.rotation = Quaternion.Slerp(transform.rotation, q, 0.75f); _gun.rotation = q * Quaternion.Euler(Mathf.Lerp(28f, 0, weight), 0, 0); _gun.localPosition = Vector3.Lerp(new Vector3(0.14f, 0.24f, 0.26f), new Vector3(0.06f, 0.55f, 0.3f), weight) - Vector3.forward * _kick;
        }
        public override void PlayFire() => _kick = 0.05f;
        public override void PlayReload(float seconds) { }
        public override void PlayMelee() => _kick = -0.35f;
        public override void PlayThrow() { }
        public override void PlayHit(in DamageInfo info) { }
        public override void Die(in KillInfo kill) { _fall = 0; _fallAxis = Vector3.Cross(Vector3.up, kill.Final.Direction.sqrMagnitude > 0.01f ? kill.Final.Direction : -transform.forward).normalized; }
        public override void Revive() { _fall = -1; transform.localRotation = Quaternion.identity; _hips.localPosition = new Vector3(0, 0.95f, 0); }
        public override void SetVisible(bool visible) { foreach (var r in _skin) r.enabled = visible; }
        void Update() { if (_fall is < 0 or >= 1) return; var d = Mathf.Min(Time.deltaTime * 2.6f, 1 - _fall); _fall += d; transform.Rotate(_fallAxis, 88f * d, Space.World); _hips.localPosition = Vector3.MoveTowards(_hips.localPosition, new Vector3(0, 0.95f, 0), Time.deltaTime * 3f); }
    }
}
