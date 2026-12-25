using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The lit set behind the main menu: a rifle on a bench by an open door, and a turntable for the class editor. The camera drifts and glides between them.</summary>
    public class MenuStage : MonoBehaviour
    {
        public enum Spot { Hero, Bench }
        public Camera view; public Transform heroSpot, benchSpot, heroFocus, benchFocus, heroRest, turntable; public string heroWeapon = "longbow"; public float heroFov = 30, benchFov = 28; public GameObject heroOnly;
        static MenuStage _i; Spot _at; float _k, _turn, _t; GameObject _shown, _hero; WeaponDef _def; float _drop;
        void Awake() { _i = this; Local.View = view; if (turntable) _rest = turntable.position; }
        void OnDestroy() { if (_i == this) _i = null; if (_light) GunLight.Drop(_light); }
        void Start() { var w = WeaponCatalog.Get(heroWeapon); if (w && w.worldPrefab && heroRest) { _hero = Instantiate(w.worldPrefab, heroRest.position, heroRest.rotation, heroRest); Strip(_hero); } }
        static void Strip(GameObject g) { foreach (var b in g.GetComponentsInChildren<Rigidbody>()) Destroy(b); foreach (var c in g.GetComponentsInChildren<Collider>()) c.enabled = false; }
        public static void Go(Spot s) { if (_i) _i._at = s; }
        /// <summary>Puts a weapon on the turntable, with its parts and paint when it comes from Gear.Fit. The same gun with another part stays as it stands. False when there is no stage or no model, so the page can show a drawing instead.</summary>
        public static bool Show(WeaponDef w) => _i && _i.Put(w);
        /// <summary>A turn by hand, degrees to the right and up. A moment after the last one the gun goes back to turning by itself. glide: it turns on a little when let go (two fingers do that without us, the system keeps sending).</summary>
        public static void Turn(Vector2 by, bool glide = false) { if (_i) _i.Push(by, glide); }
        /// <summary>What somebody is choosing: the gun keeps the side in view that shows this part best, or its paint. Null = all around.</summary>
        public static void Look(GearSlot? at, bool paint = false) { if (_i) { _i._look = at; _i._paint = paint; } }
        /// <summary>Width over height of the pictures a test takes: without a window the screen is square-ish and the gun would stand where that has room. 0 = the screen as it is.</summary>
        public static float Shape;
        /// <summary>What stands on the turntable. For tests.</summary>
        public static GameObject Shown => _i ? _i._shown : null; public static float Angle => _i ? _i._turn : 0;

        /// <summary>The room the page leaves for the gun, in units of the interface (1080 to the height): kept free on the left, right, top, bottom.</summary>
        static readonly Vector4 Free = new(890, 58, 300, 262); const float Larger = 1.3f, Largest = 3.2f;
        GearSlot? _look; bool _paint; float _tilt, _idle = 9, _size = 1; Vector2 _spin, _off; Bounds _box; GameObject _light; Vector3 _rest;
        bool Put(WeaponDef w)
        {
            if (w == _def) return _shown; var same = _shown && w && _def && w.id == _def.id; _def = w; if (_shown) { _shown.SetActive(false); Destroy(_shown); } _shown = null; if (!w || !w.worldPrefab || !turntable) return false;
            if (!same) { _turn = -14; _tilt = 0; _spin = Vector2.zero; _drop = 1; _idle = 9; } var pose = turntable.localRotation; turntable.localRotation = Quaternion.identity; // measured straight on, or its size would depend on where it happens to point
            _shown = Instantiate(w.worldPrefab, turntable); Strip(_shown); _shown.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            turntable.localScale = Vector3.one; if (_shown.TryGetComponent<WorldWeapon>(out var model)) GearModels.Dress(model, w); GunPaint.Apply(_shown, w);
            var any = false; foreach (var r in _shown.GetComponentsInChildren<Renderer>()) { if (!any) { _box = r.bounds; any = true; } else _box.Encapsulate(r.bounds); } _shown.transform.localPosition = -turntable.InverseTransformPoint(_box.center); turntable.localRotation = pose; if (!same) Fit(1); turntable.localScale = Vector3.one * _size; return true;
        }
        void Push(Vector2 by, bool glide) { _idle = 0; _turn -= by.x; _tilt = Mathf.Clamp(_tilt + by.y, -38, 38); _spin = glide ? Vector2.ClampMagnitude(Vector2.Lerp(_spin, by / Mathf.Max(0.004f, UiTime.Delta), 0.35f), 400) : Vector2.zero; }
        /// <summary>The side of the gun that shows a part best.</summary>
        static float Side(GearSlot s) => s switch { GearSlot.Sight => 30, GearSlot.Muzzle => 38, _ => 32 };

        /// <summary>As large as the page has room for with everything that is on the gun, and in the middle of that room: seen from the side it fills the width, turned away it comes up to a third closer.</summary>
        void Fit(float k)
        {
            var facing = Quaternion.LookRotation(benchFocus.position - benchSpot.position); var see = Quaternion.Inverse(facing); var away = (see * (_rest - benchSpot.position)).z; var unit = Mathf.Tan(benchFov * 0.5f * Mathf.Deg2Rad) / 540; var half = 540 * (Shape > 0 ? Shape : view.aspect);
            float left = (Free.x - half) * unit, right = (half - Free.y) * unit, top = (540 - Free.z) * unit, low = (Free.w - 540) * unit; Vector2 min = Vector2.one * 9, max = -min; var turn = see * turntable.rotation; var e = _box.extents;
            for (var i = 0; i < 8; i++) { var p = turn * new Vector3((i & 1) == 0 ? e.x : -e.x, (i & 2) == 0 ? e.y : -e.y, (i & 4) == 0 ? e.z : -e.z) * _size; var at = new Vector2(p.x, p.y) / Mathf.Max(0.3f, away + p.z); min = Vector2.Min(min, at); max = Vector2.Max(max, at); }
            var side = (right - left) * away / Mathf.Max(0.05f, 2 * Mathf.Max(e.x, e.z)); var to = Mathf.Min(_size * Mathf.Min((right - left) / (max.x - min.x), (top - low) / (max.y - min.y)), side * Larger, Largest); _size = Mathf.Lerp(_size, to, k);
            _off = Vector2.Lerp(_off, new Vector2(left + right - min.x - max.x, top + low - min.y - max.y) * (0.5f * away), k); turntable.position = benchSpot.position + facing * new Vector3(_off.x, _off.y, away);
        }

        void LateUpdate()
        {
            var dt = UiTime.Delta; _t += dt; _k = Smooth.Damp(_k, _at == Spot.Bench ? 1 : 0, 0.13f, dt); var a = new Vector3(Mathf.Sin(_t * 0.21f) * 0.055f, Mathf.Sin(_t * 0.17f + 1) * 0.025f, Mathf.Sin(_t * 0.13f) * 0.04f); var p = Vector3.Lerp(heroSpot.position + a, benchSpot.position + a * 0.3f, _k); var f = Vector3.Lerp(heroFocus.position + a * 0.25f, benchFocus.position, _k); var facing = Quaternion.LookRotation(f - p);
            view.transform.SetPositionAndRotation(p, facing); view.fieldOfView = Mathf.Lerp(heroFov, benchFov, _k); if (!turntable) return;
            if (_shown && !_light) _light = GunLight.Make(_rest, Quaternion.LookRotation(benchFocus.position - benchSpot.position)); if (_light && !_shown) { GunLight.Drop(_light); _light = null; }
            _idle += dt; if (_idle > dt * 1.5f) { _turn -= _spin.x * dt; _tilt = Mathf.Clamp(_tilt + _spin.y * dt, -38, 38); _spin = Vector2.Lerp(Vector2.zero, _spin, Mathf.Pow(2f, -dt / 0.22f)); } // the hand has let go
            var own = Mathf.Clamp01((_idle - 1.4f) / 1.6f); if (_look != null || _paint) _turn += Mathf.DeltaAngle(_turn, _look is { } part ? Side(part) + 10 * Mathf.Sin(_t * 0.45f) : 26 + 20 * Mathf.Sin(_t * 0.4f)) * (1 - Mathf.Pow(2f, -dt / 0.24f)) * own; else _turn += dt * 14 * own; if (own > 0) _tilt = Smooth.Damp(_tilt, 0, 1.1f - own * 0.6f, dt);
            _drop = Mathf.MoveTowards(_drop, 0, dt / 0.25f); turntable.localRotation = Quaternion.AngleAxis(_tilt, turntable.parent ? turntable.parent.InverseTransformDirection(facing * Vector3.right) : facing * Vector3.right) * Quaternion.Euler(8, -90 + _turn + 40 * Ease.In(_drop), 0);
            if (_shown) { Fit(1 - Mathf.Pow(2f, -dt / 0.16f)); turntable.localScale = Vector3.one * _size; }
        }
    }
}
