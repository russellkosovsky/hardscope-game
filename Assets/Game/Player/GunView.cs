using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Everything seen of the weapon in first person. Clips give the hands their work; on top sit procedural layers (aim, sprint, sway, bob,
    /// inertia, kick, wall tuck), all springs, so it feels heavy but never late. Lives on the gun camera.
    /// </summary>
    public class GunView : MonoBehaviour
    {
        sealed class Held
        {
            public ViewmodelRig Rig; public ClipPlayer Clips; public AmmoBelt Belt; public Matrix4x4 SightRest = Matrix4x4.identity; public Renderer[] Renderers; public Transform Root;
            public Vector3 AimPosition; public Quaternion AimRotation; public Transform Left; public Vector3 LeftAt; public bool LeftMoved;
        }

        PlayerActor _p; readonly Dictionary<WeaponDef, Held> _held = new(); Held _now, _throw; WeaponDef _def; GameObject _grenade; bool _hidden, _scoped; readonly DrinkPose _drink = new();
        Spring3 _kickMove, _kickTurn, _swayTurn, _swayMove, _inertia, _pose, _poseTurn; float _bob, _steady = 1f, _lower, _lowerTo, _lowerTime = 0.15f, _aside, _asideTo, _asideTime = 0.15f, _away, _awayWait, _tuck, _clock, _mantle, _slide, _air, _work, _halt;

        /// <summary>How much of the clip's own motion is held back while a pump is worked through the sight: the target stays in view.</summary>
        public const float Pumping = 0.6f;

        /// <summary>Seconds the left hand needs to leave the gun, or to find it again.</summary>
        const float LeftHand = 0.17f;

        /// <summary>Clip moments by name, for sounds, haptics and shells.</summary>
        public event Action<VmAction, string> Moment;
        public ViewmodelRig Rig => _now?.Rig;
        /// <summary>The arm that throws, while it is up. The gun stays in the other hand.</summary>
        public ViewmodelRig Throwing => _throw?.Rig;
        /// <summary>How far the gun is out of sight, 0 to 1.</summary>
        public float Lowered => _lower;
        /// <summary>The clip the held gun is playing.</summary>
        public VmAction Playing => _now?.Clips?.Current ?? VmAction.Idle;
        public bool Has(VmAction a) => _now?.Clips != null && _now.Clips.Has(a);
        public bool HasMoments(VmAction a) => _now?.Clips != null && _now.Clips.HasMoments(a);
        public float ClipLength(VmAction a) => _now?.Clips?.Length(a) ?? 0f;

        public void Init(PlayerActor p) => _p = p;
        void OnDestroy() { foreach (var h in _held.Values) h.Clips?.Dispose(); _throw?.Clips?.Dispose(); }

        /// <summary>Builds a weapon's model ahead of time so the first swap to it does not hitch.</summary>
        public void Prepare(WeaponDef def) { if (def && !_held.ContainsKey(def)) { var h = Make(def, def.viewmodelPrefab); h.Root.gameObject.SetActive(false); _held[def] = h; } }

        Held Make(WeaponDef def, GameObject prefab)
        {
            ViewmodelRig rig;
            if (prefab && prefab.GetComponent<ViewmodelRig>()) { rig = Instantiate(prefab, transform).GetComponent<ViewmodelRig>(); rig.name = prefab.name; } else rig = BoxViewmodel.Create(def, transform);
            GearModels.Dress(rig, def); GunPaint.Apply(rig.gameObject, def);   // painted at the spawn: the first coat copies the mesh and loads two pictures
            var h = new Held { Rig = rig, Root = rig.transform, Renderers = rig.GetComponentsInChildren<Renderer>(true) };
            foreach (var t in rig.GetComponentsInChildren<Transform>(true)) { t.gameObject.layer = Layers.Viewmodel; if (t.name == "L_arm") h.Left = t; }
            foreach (var r in h.Renderers) if (r is SkinnedMeshRenderer s) { s.updateWhenOffscreen = true; s.quality = SkinQuality.Bone4; }
            h.Root.localPosition = Vector3.zero; h.Root.localRotation = Quaternion.identity;
            if (rig.animator && rig.clips.Length > 0) { rig.animator.applyRootMotion = false; rig.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; h.Clips = new ClipPlayer(rig); h.Belt = AmmoBelt.Of(rig); h.Clips.Moment += (a, m) => { if (m == "belt") h.Belt?.Renew(); Moment?.Invoke(a, m); }; }
            if (rig.sight) h.SightRest = h.Root.worldToLocalMatrix * Matrix4x4.TRS(rig.sight.position, rig.sight.rotation, Vector3.one);
            h.AimPosition = rig.adsPosition; h.AimRotation = Quaternion.Euler(rig.adsEuler); return h;
        }

        /// <summary>Puts a weapon in the hands. Null = empty hands.</summary>
        public void Equip(WeaponDef def, bool upgraded, bool empty)
        {
            if (_now != null) _now.Root.gameObject.SetActive(false);
            _def = def; _now = null; if (!def) return;
            Prepare(def); _now = _held[def]; _now.Root.gameObject.SetActive(true); _now.Rig.SetUpgraded(upgraded);
            GunPaint.Apply(_now.Rig.gameObject, def);
            if (_now.Clips != null) { _now.Clips.Empty = empty; _now.Clips.Idle(0f); }
            _scoped = false; Visible();
        }

        public void Forget(WeaponDef def) { if (def && _held.Remove(def, out var h)) { if (_now == h) { _now = null; _def = null; } h.Clips?.Dispose(); Destroy(h.Root.gameObject); } }

        public bool Play(VmAction a, float seconds = 0f, float fade = 0.06f) => _now?.Clips != null && _now.Clips.Play(a, seconds, fade);
        public void Idle(float fade = 0.12f) => _now?.Clips?.Idle(fade);
        public void SetEmpty(bool empty) { if (_now?.Clips != null) _now.Clips.Empty = empty; }

        /// <summary>Drops the gun out of sight (1) or brings it back (0) over a time. For gestures, grenades and weapons without draw clips.</summary>
        public void Lower(float to, float seconds) { _lowerTo = to; _lowerTime = Mathf.Max(0.01f, seconds); }
        public void LowerNow(float to) => _lower = _lowerTo = to;

        /// <summary>Holds the gun aside in the right hand while the left one has something else to do (1), or takes it in both hands again (0): the left hand comes last.</summary>
        public void Aside(float to, float seconds) { if (_asideTo == to) return; _asideTo = to; _asideTime = Mathf.Max(0.01f, seconds); _awayWait = to > 0f ? 0f : Mathf.Max(0f, seconds - LeftHand); }

        public void SetScoped(bool on) { if (_scoped == on) return; _scoped = on; Visible(); }
        public void SetHidden(bool on) { if (_hidden == on) return; _hidden = on; Visible(); }
        void Visible()
        {
            if (_now != null) foreach (var r in _now.Renderers) if (r) r.forceRenderingOff = _hidden || _scoped || _drink.InHand;
            if (_throw != null) foreach (var r in _throw.Renderers) if (r) r.forceRenderingOff = _hidden;
        }

        // ---------------------------------------------------------------- grenade hand

        /// <summary>The left arm comes up with this grenade, the gun goes aside. False when there is no such arm.</summary>
        public bool ShowThrow(WeaponDef grenade)
        {
            HideThrow(); if (!grenade || !grenade.viewmodelPrefab) return false;
            Arms(grenade); if (grenade.worldPrefab && _throw.Rig.weaponRoot) InHand(Instantiate(grenade.worldPrefab));
            Aside(1f, LeftHand); Visible(); return true;
        }
        void Arms(WeaponDef grenade) { _throw = Make(grenade, grenade.viewmodelPrefab); _throw.Root.localPosition = _throw.Rig.hipPosition; _throw.Root.localRotation = Quaternion.Euler(_throw.Rig.hipEuler); }
        void InHand(GameObject thing)
        {
            _grenade = thing; thing.transform.SetParent(_throw.Rig.weaponRoot, false); foreach (var c in thing.GetComponentsInChildren<Collider>()) c.enabled = false; foreach (var t in thing.GetComponentsInChildren<Transform>()) t.gameObject.layer = Layers.Viewmodel;
            _throw.Renderers = _throw.Rig.GetComponentsInChildren<Renderer>(true);
        }
        /// <summary>Without a fade: each part begins where the one before waits.</summary>
        public void PlayThrow(VmAction a, float seconds) => _throw?.Clips?.Play(a, seconds, 0f);
        public void ReleaseGrenade() { if (_grenade) _grenade.SetActive(false); }
        public void HideThrow() { _drink.End(); Aside(0f, 0.2f); if (_throw == null) return; _throw.Clips?.Dispose(); Destroy(_throw.Root.gameObject); _throw = null; _grenade = null; Visible(); }

        /// <summary>Seconds in which the gun leaves the picture before something else is done with the hands.</summary>
        public const float Away = 0.16f;
        /// <summary>Once the gun is down the right hand takes this bottle, drinks it and throws it away. Ours from now on.</summary>
        public void ShowDrink(Drink bottle, WeaponDef arms) { HideThrow(); if (!arms || !arms.viewmodelPrefab) { Destroy(bottle.gameObject); return; } bottle.ToWorld = ToWorld; _drink.Begin(bottle, arms); }
        /// <summary>The drink is down, the bottle still in the hand or on its way to the floor.</summary>
        public bool Drunk => _drink.Down;
        void BringArm() { Arms(_drink.Arms); InHand(_drink.Bottle.gameObject); _drink.Take(_throw.Rig); LowerNow(0f); Visible(); }

        // ---------------------------------------------------------------- a lantern in the left hand

        CarryPose _carry; Held _carrier; float _carryUp;
        /// <summary>The left arm brings this up and holds it; null lets it go. The gun stays in the right hand. While that hand needs help (a reload), or the left one throws or a bottle is drunk, it is lowered.</summary>
        public void ShowCarry(Transform thing, WeaponDef arms)
        {
            if (_carrier != null) { if (_carry.Thing && _carry.Thing.parent == transform) _carry.Thing.SetParent(null, true); _carrier.Clips?.Dispose(); Destroy(_carrier.Root.gameObject); _carrier = null; _carry = null; } _carryUp = 0f; if (!thing) return;
            thing.SetParent(transform, false); foreach (var t in thing.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layers.Viewmodel; if (!arms || !arms.viewmodelPrefab) return;
            _carrier = Make(arms, arms.viewmodelPrefab); _carrier.Root.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity); _carrier.Clips?.Evaluate(0f); _carry = new CarryPose(_carrier.Rig, thing);
        }
        /// <summary>The thing in the left hand, as it is in the picture.</summary>
        public Transform Carried => _carry?.Thing;
        void HoldUp(float dt, Vector2 looked, Vector3 drift)
        {
            if (_carry == null) return; var busy = _throw != null || _drink.InHand || _p.Weapons.Reloading || _p.Weapons.State is PlayerWeapons.Hand.Gesture or PlayerWeapons.Hand.Cook or PlayerWeapons.Hand.Throw || _hidden; _carryUp = Mathf.MoveTowards(_carryUp, busy ? 0f : 1f, dt / 0.28f);
            foreach (var r in _carrier.Renderers) if (r && r.forceRenderingOff != _hidden) r.forceRenderingOff = _hidden; if (_carry.Thing && _carry.Thing.gameObject.activeSelf == _hidden) _carry.Thing.gameObject.SetActive(!_hidden);
            _carry.Show(transform, _carryUp, drift, dt > 0f ? Vector2.ClampMagnitude(looked / dt, 420f) : Vector2.zero, _bob * (_p.Motor.Sprinting ? 1f : 0.3f), dt);
        }

        /// <summary>How much larger the lens of the hands draws than that of the world.</summary>
        float Lens => Fov.Magnification(_p.View.World.fieldOfView, _p.View.Gun.fieldOfView);
        /// <summary>The place in front of the hands' lens that looks like this place in the world, in position and size.</summary>
        Vector3 ToHands(Vector3 world) { var v = _p.View.World.WorldToViewportPoint(world); return _p.View.Gun.ViewportToWorldPoint(new Vector3(v.x, v.y, v.z * Lens)); }
        Vector3 ToWorld(Vector3 hand) { var v = _p.View.Gun.WorldToViewportPoint(hand); return _p.View.World.ViewportToWorldPoint(new Vector3(v.x, v.y, v.z / Lens)); }

        // ---------------------------------------------------------------- motion

        public void Fired(WeaponDef def, float ads, VmAction clip, float seconds)
        {
            if (def.fireMode != FireMode.Stream) Play(clip, seconds, 0.025f); else if (_now?.Clips != null && _now.Clips.Current != VmAction.Fire) Play(VmAction.Fire, 0f, 0.05f);   // a stream holds one looping clip
            _now?.Belt?.Shot(def.ShotInterval);
            var k = def.gunKick; var soft = Mathf.Lerp(1f, 0.4f, ads); var flip = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            // An aimed automatic kicks back into the shoulder and about its sight line, hardly up: ten rounds a second would keep the sights above the spot where the rounds go.
            var rise = def.fireMode == FireMode.Auto ? Mathf.Lerp(1f, 0.08f, ads) : soft;
            // A spring at this rate and damping peaks at about velocity / 100.
            _kickMove.Kick(new Vector3(UnityEngine.Random.Range(-0.1f, 0.1f) * k.x * rise, k.y * 0.0012f * rise, -k.x * Mathf.Lerp(1f, 0.75f, ads)) * 100f);
            _kickTurn.Kick(new Vector3(-k.y * rise, UnityEngine.Random.Range(-0.3f, 0.3f) * k.y * rise, k.z * flip * soft) * 85f);
        }

        /// <summary>A push on the held weapon: metres and degrees at the peak.</summary>
        public void Push(Vector3 move, Vector3 turn) { _kickMove.Kick(move * 100f); _kickTurn.Kick(turn * 85f); }
        /// <summary>The body's share of a blow, on top of the clip.</summary>
        public void Swing(BlowKey[] way) { _blow = way; _blowAt = 0f; } BlowKey[] _blow; float _blowAt;
        /// <summary>The blade stands still for a moment in what it has hit.</summary>
        public void Halt(float seconds) => _halt = seconds;
        public void OnLand(float impact) { var k = Mathf.Clamp(impact, 1f, 12f); _inertia.Kick(new Vector3(0f, -k * 0.075f, 0f)); _swayTurn.Kick(new Vector3(k * 6f, 0f, UnityEngine.Random.Range(-1f, 1f) * k * 2.5f)); }
        public void OnJump() { _inertia.Kick(new Vector3(0f, -0.28f, -0.05f)); _swayTurn.Kick(new Vector3(26f, 0f, 9f)); }

        public void Tick(float dt, Vector2 looked, float ads, float sprint)
        {
            _clock += dt; if (_drink.Step(dt)) BringArm(); var drinks = _throw != null && _drink.InHand; var held = drinks ? _throw : _now ?? _throw; if (held == null || !held.Rig) { HoldUp(dt, looked, Vector3.zero); return; }
            if (held.LeftMoved) { held.Left.localPosition = held.LeftAt; held.LeftMoved = false; }
            var beat = _halt > 0f ? dt * 0.12f : dt; held.Clips?.Evaluate(beat); _halt -= dt; Vector3 blowMove = default, blowTurn = default; if (_blow != null) { _blowAt += beat; if (_blowAt >= _blow[^1].Time) _blow = null; else (blowMove, blowTurn) = Blows.At(_blow, _blowAt); } var m = _p.Motor; var rig = held.Rig; var hip = 1f - ads;

            // Where the hands want to be.
            var aim = 1f - Mathf.Pow(1f - ads, 2.4f); sprint = Curve.InOut(sprint) * (1f - aim);
            _slide = Smooth.Damp(_slide, m.Sliding ? 1f : 0f, 0.045f, dt); _mantle = Smooth.Damp(_mantle, m.Mantling && !m.Vaulting ? 1f : m.Vaulting ? 0.35f : 0f, 0.05f, dt);
            _lower = Mathf.MoveTowards(_lower, _lowerTo, dt / _lowerTime); var drop = Curve.InOut(_lower);
            _aside = Mathf.MoveTowards(_aside, _asideTo, dt / _asideTime); if ((_awayWait -= dt) <= 0f) _away = Mathf.MoveTowards(_away, _asideTo, dt / LeftHand); var carried = _carry != null ? Curve.InOut(_carryUp) : 0f; var aside = held == _throw ? 0f : Mathf.Max(Curve.InOut(_aside), carried * 0.35f * (1f - aim));
            var position = Vector3.Lerp(rig.hipPosition, held.AimPosition, aim) + rig.sprintPosition * sprint;
            var turn = Quaternion.Slerp(Quaternion.Euler(rig.hipEuler), held.AimRotation, aim);
            var arc = Mathf.Sin(aim * Mathf.PI); position += new Vector3(0f, -0.012f, 0.012f) * arc;   // up and in along a curve, not a straight line
            var extra = rig.sprintEuler * sprint + new Vector3(4f, 9f, -20f) * (_slide * (1f - aim) * (1f - sprint)) + new Vector3(24f, -8f, 14f) * _mantle + new Vector3(2f, 0f, -7f) * arc + new Vector3(48f, 0f, 18f) * drop + new Vector3(12f, 4f, 24f) * aside;
            position += new Vector3(-0.015f, -0.012f, -0.02f) * (_slide * hip) + new Vector3(0f, -0.1f, -0.03f) * _mantle + new Vector3(-0.02f, -0.3f, -0.05f) * drop + new Vector3(0.045f, -0.035f, -0.03f) * aside;
            if (m.Stance != Stance.Stand && !m.Sliding) { position += new Vector3(-0.012f, 0.004f, -0.008f) * hip; extra.z -= 4f * hip; }

            // Working on the gun: bring it up and roll it over so the hands and the magazine are in view.
            _work = Smooth.Damp(_work, _p.Weapons.Reloading ? 1f - Curve.InOut((_p.Weapons.State is PlayerWeapons.Hand.Reload or PlayerWeapons.Hand.ShellEnd ? _p.Weapons.Progress : 0f) * 5f - 3.9f) : 0f, 0.075f, dt); position += new Vector3(-0.045f, 0.05f, 0.015f) * (_work * hip); extra += new Vector3(-7f, 5f, -15f) * (_work * hip);

            // Keep the sights on the axis through the clip's own motion while aiming; let real handling (reload, bolt) show.
            var clip = held.Clips?.Current ?? VmAction.Idle; _steady = Smooth.Damp(_steady, clip is VmAction.Idle or VmAction.IdleEmpty ? 1f : clip is VmAction.Fire or VmAction.FireLast ? 0.82f : clip is VmAction.Rechamber && _def && !_def.scopeOverlay ? Pumping : 0f, 0.03f, dt);
            if (rig.sight && aim * _steady > 0.001f)
            {
                held.Root.localPosition = Vector3.zero; held.Root.localRotation = Quaternion.identity;
                var now = held.Root.worldToLocalMatrix * Matrix4x4.TRS(rig.sight.position, rig.sight.rotation, Vector3.one); var fix = held.SightRest * now.inverse; var w = aim * _steady;
                position += turn * Vector3.Lerp(Vector3.zero, fix.GetPosition(), w); turn *= Quaternion.Slerp(Quaternion.identity, fix.rotation, w);
            }

            // Walls: pull the barrel up and back instead of poking through.
            var room = Physics.Raycast(_p.View.EyePosition, _p.View.Forward, out var wall, 0.85f, Layers.SolidMask, QueryTriggerInteraction.Ignore) ? 1f - Mathf.InverseLerp(0.4f, 0.85f, wall.distance) : 0f;
            _tuck = Smooth.Damp(_tuck, room * (1f - 0.8f * aim), 0.05f, dt); position += new Vector3(0.01f, -0.035f, -0.1f) * _tuck; extra += new Vector3(-16f, -10f, 6f) * _tuck;

            // The gun lags a turning body and catches up.
            var rate = dt > 0f ? Vector2.ClampMagnitude(looked / dt, 420f) : Vector2.zero; var follow = Mathf.Lerp(0.0135f, 0.0028f, aim);
            _swayTurn.Step(new Vector3(rate.y * follow, -rate.x * follow, -rate.x * follow * 0.75f), 4.6f, 0.62f, dt); _swayMove.Step(new Vector3(-rate.x, -rate.y, 0f) * (0.00005f * Mathf.Lerp(1f, 0.12f, aim)), 5f, 0.7f, dt);

            // Steps, breath, and the body moving under the gun.
            var speed = m.Grounded && !m.Sliding ? m.Speed : 0f; _bob = Smooth.Damp(_bob, Mathf.Clamp01(speed / m.T.sprint), 0.055f, dt); var stride = m.Strides * Mathf.PI; var amount = _bob * Mathf.Lerp(1f, 0.1f, aim);
            var run = 1f + sprint * 1.6f; var bob = new Vector3(Mathf.Sin(stride) * 0.0095f * run, -Mathf.Abs(Mathf.Cos(stride)) * 0.0105f * run, 0f) * amount; var bobTurn = new Vector3(Mathf.Cos(stride * 2f) * 0.7f, Mathf.Sin(stride) * 0.9f * run, Mathf.Sin(stride) * 1.5f * run) * amount;
            var calm = (1f - _bob) * Mathf.Lerp(1f, _p.Weapons.Scoped ? 0f : 0.12f, aim); var breath = new Vector3(Mathf.Sin(_clock * 0.9f) * 0.0011f, Mathf.Sin(_clock * 1.75f) * 0.0021f, 0f) * calm; var breathTurn = new Vector3(Mathf.Sin(_clock * 1.75f + 0.6f) * 0.32f, Mathf.Sin(_clock * 0.9f) * 0.25f, 0f) * calm;
            var local = Quaternion.Inverse(Quaternion.Euler(0f, _p.View.AimYaw, 0f)) * m.Velocity; _air = Smooth.Damp(_air, m.Grounded || m.Mantling ? 0f : Mathf.Clamp(m.Velocity.y, -9f, 7f), 0.05f, dt);
            _inertia.Step(new Vector3(-local.x * 0.0016f, -_air * 0.0032f, -local.z * 0.0011f) * Mathf.Lerp(1f, 0.12f, aim), 3.6f, 0.68f, dt); var strafe = -local.x * Mathf.Lerp(0.75f, 0.12f, aim);

            _kickMove.Step(Vector3.zero, 8.5f, 0.52f, dt); _kickTurn.Step(Vector3.zero, 7.5f, 0.5f, dt);
            position += _swayMove.Value + bob + breath + _inertia.Value + _kickMove.Value;
            var spin = extra + _swayTurn.Value + bobTurn + breathTurn + _kickTurn.Value + new Vector3(-_air * 0.55f * (1f - aim * 0.85f), 0f, strafe);
            _p.View.Gun.fieldOfView = Fov.Zoomed(rig.modelFov, Mathf.Lerp(1f, 1.12f, aim));
            // Turn about the grip, or about the eye when aiming so the sights stay near the middle.
            var pivot = Vector3.Lerp(new Vector3(0.09f, -0.13f, 0.26f), new Vector3(0f, -0.03f, 0.12f), aim); var q = Quaternion.Euler(spin);
            q *= Quaternion.Euler(blowTurn); held.Root.localPosition = pivot + blowMove + q * (position - pivot); held.Root.localRotation = q * turn;
            if (drinks) { held.Root.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity); _drink.Show(transform, ToHands, (_swayMove.Value + bob + breath + _inertia.Value) * 0.5f); if (_drink.Gulp()) _p.View.Jolt(new Vector3(-0.3f, 0f, 0f)); } _p.View.Glance = _drink.Glance;
            if (held.Belt != null && _p.Weapons.Current is { } gun) held.Belt.Tick(dt, gun.Mag, Mathf.Min(gun.MagSize, gun.Mag + gun.Reserve), clip is VmAction.Reload or VmAction.ReloadEmpty);

            HoldUp(dt, looked, (_swayMove.Value + bob + breath + _inertia.Value) * 0.8f); if (held == _throw) return;
            var gone = Mathf.Max(Curve.InOut(_away), carried); if (gone > 0f && held.Left) { held.LeftAt = held.Left.localPosition; held.LeftMoved = true; held.Left.position += transform.TransformVector(new Vector3(-0.08f, -0.24f, -0.1f) * gone); }
            if (_throw == null) return;
            // The other arm hangs on the same body: steps, breath and lag, but none of the gun's own kicks.
            _throw.Clips?.Evaluate(dt); q = Quaternion.Euler(_swayTurn.Value + bobTurn + breathTurn + new Vector3(-_air * 0.4f, 0f, strafe)); pivot = new Vector3(-0.12f, -0.2f, 0.05f);
            _throw.Root.localPosition = pivot + q * (_throw.Rig.hipPosition + _swayMove.Value + bob + breath + _inertia.Value - pivot); _throw.Root.localRotation = q * Quaternion.Euler(_throw.Rig.hipEuler);
        }

        /// <summary>Where the muzzle appears on screen, as a point in the world the main camera would draw at that spot.</summary>
        public Vector3 MuzzleWorld()
        {
            var view = _p.View; var rig = Rig; var world = view.World;
            if (_scoped || !rig || !rig.muzzle) return view.EyePosition + view.Forward * 0.7f - view.transform.up * 0.08f;
            var v = view.Gun.WorldToViewportPoint(rig.muzzle.position); return v.z <= 0.05f ? view.EyePosition + view.Forward * 0.5f : world.ViewportToWorldPoint(new Vector3(v.x, v.y, Mathf.Max(0.4f, v.z)));
        }
    }
}
