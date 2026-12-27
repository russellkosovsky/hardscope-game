using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>The game's effects. Installs itself in Services.Vfx before the first scene and survives scene loads.</summary>
    [DefaultExecutionOrder(5000)]
    public class VfxService : MonoBehaviour, IVfxService
    {
        static VfxService _me; static readonly int FxTime = Shader.PropertyToID("_HsFxTime"), Rain = Shader.PropertyToID("_HsRain");
        VfxLibrary _lib; readonly Dictionary<string, FxEffect> _prefab = new(), _burst = new(); readonly Dictionary<string, Stack<FxEffect>> _free = new(); readonly List<FxEffect> _timed = new();
        readonly VfxLibrary.SurfaceFx[] _surface = new VfxLibrary.SurfaceFx[32]; FxLights _lights; FlashBatch _flash, _ownFlash; DecalBatch _impact, _splat, _specks, _glass; StreakBatch _tracers, _trails; FxShells _shells;
        Transform _ownMuzzle; FxEffect _ownFx;
        struct Later { public float At; public Vector3 P, N; public Quaternion R; public int Cell; public float Size; public Color32 Tint; public Transform On; public bool Small; } readonly List<Later> _later = new(96);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            var lib = Resources.Load<VfxLibrary>("VfxLibrary"); if (!lib) { Debug.LogWarning("No VfxLibrary: effects are off. Run Hardscope/Effects/Build"); return; }
            var g = new GameObject("Vfx"); DontDestroyOnLoad(g); _me = g.AddComponent<VfxService>(); _me.Init(lib); Services.Vfx = _me;
        }

        void Init(VfxLibrary lib)
        {
            _lib = lib; _lights = new FxLights(10, transform); _shells = new FxShells(48, transform, lib.shells.Length > 0 ? lib.shells[0].material : null); _flash = new FlashBatch("Flashes", lib.flash, 64, 0, transform); _ownFlash = new FlashBatch("OwnFlash", lib.flash, 16, Layers.Viewmodel, transform);
            _impact = new DecalBatch("ImpactMarks", lib.impactMarks, 256, 8, transform); _splat = new DecalBatch("SplatMarks", lib.splatMarks, 128, 4, transform); _specks = new DecalBatch("SpeckMarks", lib.splatMarks, 192, 4, transform); _glass = new DecalBatch("GlassMarks", lib.glassMarks, 48, 8, transform); _tracers = new StreakBatch("Tracers", lib.tracer, 128, transform); _trails = new StreakBatch("Trails", lib.trail, 24, transform);
            foreach (var e in lib.effects) if (e) { _prefab[e.id] = e; _free[e.id] = new Stack<FxEffect>(); }
            foreach (var e in lib.bursts) if (e) { var b = Instantiate(e, transform); b.name = e.id; b.MakeShared(); _burst[e.id] = b; }
            if (_burst.TryGetValue("blood/drops", out var drops)) _drops = drops.GetComponentInChildren<ParticleSystem>();
            foreach (var k in lib.flashes) { _burst.TryGetValue(k.id, out var world); _burst.TryGetValue(k.id.Replace("muzzle/", "muzzle/fp_"), out var own); _muzzles[k.id] = new Muzzle { Flash = k, World = world, Own = own }; }
            foreach (var s in lib.surfaces) _surface[(int)s.surface] = s;
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded += Unloaded;
            _ring = gameObject.AddComponent<NukeRing>(); var wave = _prefab.TryGetValue("zm/nuke", out var nuke) ? nuke.transform.Find("Wave") : null; _ring.Install(wave ? wave.GetComponent<Renderer>().sharedMaterial : null);
            // Common effects are ready before they are needed, so the first grenade does not hitch.
            foreach (var id in new[] { "explosion/frag", "explosion/frag", "grenade/smoke", "grenade/flash" }) if (_prefab.TryGetValue(id, out var p)) { var i = Make(p); i.gameObject.SetActive(false); }
        }
        void Unloaded(UnityEngine.SceneManagement.Scene _) => Wipe();
        void OnDestroy() { UnityEngine.SceneManagement.SceneManager.sceneUnloaded -= Unloaded; _lights?.Dispose(); _flash?.Dispose(); _ownFlash?.Dispose(); _impact?.Dispose(); _splat?.Dispose(); _specks?.Dispose(); _glass?.Dispose(); _tracers?.Dispose(); _trails?.Dispose(); _shells?.Dispose(); if (_me == this) _me = null; }
        /// <summary>Smoke, fire, cases and marks of the last match must not hang in the next one: time stands still while it loads, so nothing of it would have run out.</summary>
        void Wipe()
        {
            _impact.Clear(); _splat.Clear(); _specks.Clear(); _glass.Clear(); _later.Clear(); _shells?.Clear();
            for (var i = _timed.Count - 1; i >= 0; i--) { var e = _timed[i]; _timed.RemoveAt(i); if (e) { e.EndsAt = 0; e.gameObject.SetActive(false); } }
            // Nor what runs until somebody stops it, when that somebody has gone with his scene.
            foreach (Transform c in transform) if (c.gameObject.activeSelf && c.TryGetComponent<FxEffect>(out var left) && left.loop) c.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            Shader.SetGlobalFloat(FxTime, Time.time); var now = Time.time;
            for (var i = _timed.Count - 1; i >= 0; i--) { var e = _timed[i]; if (!e) { _timed.RemoveAt(i); continue; } if (now < e.EndsAt) continue; _timed.RemoveAt(i); e.EndsAt = 0; e.gameObject.SetActive(false); }
            for (var i = _later.Count - 1; i >= 0; i--) { if (now < _later[i].At) continue; var l = _later[i]; _later.RemoveAt(i); (l.Small ? _specks : _splat).Add(l.Cell, l.P, l.R, l.Size, l.Small ? 0.12f : 0.3f, l.Tint, 45f, l.Small ? 0.05f : 0.16f, l.On); }
            if (_ownMuzzle && _ownMuzzle.gameObject.activeInHierarchy) { _ownFlash.T.SetPositionAndRotation(_ownMuzzle.position, _ownMuzzle.rotation); if (_ownFx) _ownFx.Stick(_ownMuzzle.position, _ownMuzzle.rotation); } else if (_ownFx || _ownMuzzle) { _ownMuzzle = null; _ownFx = null; _ownFlash.Stop(); }
            _flash.Tick(); _ownFlash.Tick(); _lights.Tick(); _impact.Tick(); _specks.Tick(); _glass.Tick(); _shells.Tick(Time.deltaTime);
        }

        // ---- pool
        FxEffect Make(FxEffect prefab) { var e = Instantiate(prefab, transform); e.id = prefab.id; return e; }
        internal static void Returned(FxEffect e) { if (_me && _me._free.TryGetValue(e.id, out var s) && !s.Contains(e)) { s.Push(e); _me._timed.Remove(e); e.EndsAt = 0; } }
        internal static void Retire(FxEffect e) { if (_me) _me._timed.Add(e); }
        internal static void ReleaseLight(FxLights.Handle h) { if (_me) _me._lights.Release(h); }

        NukeRing _ring;
        public void Prepare(string id, int count)
        {
            if (id == "zm/nuke") _ring.Ready();
            if (!_prefab.TryGetValue(id, out var p)) return; var free = _free[id]; var made = new FxEffect[count]; for (var i = 0; i < count; i++) { while (!made[i] && free.Count > 0) made[i] = free.Pop(); if (!made[i]) made[i] = Make(p); made[i].gameObject.SetActive(true); } foreach (var e in made) e.gameObject.SetActive(false);
        }
        public GameObject Play(string id, Vector3 position, Quaternion rotation, Transform parent = null, float scale = 1f)
        {
            if (id == null || !_prefab.TryGetValue(id, out var prefab)) { if (id != null && _burst.TryGetValue(id, out var b)) { b.Burst(position, rotation, scale, Color.white); return b.gameObject; } return null; }
            var free = _free[id]; FxEffect e = null;
            if (prefab.loop && parent) for (var i = 0; i < parent.childCount; i++) if (parent.GetChild(i).TryGetComponent<FxEffect>(out var old) && old.id == id) { e = old; break; }
            while (!e && free.Count > 0) { e = free.Pop(); if (e && e.gameObject.activeSelf) e = null; }
            if (!e) e = Make(prefab);
            var t = e.transform; t.SetParent(parent ? parent : transform, false); t.SetPositionAndRotation(position, rotation); t.localScale = Vector3.one * scale; _timed.Remove(e); e.EndsAt = 0; e.gameObject.SetActive(true); e.Restart(); e.ReleaseLights();
            if (e.lights.Length > 0) { if (e.Held == null || e.Held.Length != e.lights.Length) e.Held = new FxLights.Handle[e.lights.Length]; for (var i = 0; i < e.lights.Length; i++) { var h = _lights.Add(position + rotation * (e.lights[i].offset * scale), e.lights[i], scale, e.loop ? t : null); if (e.lights[i].steady) e.Held[i] = h; } }
            if (e.shake > 0) Shake(position, e.shake, e.shakeRadius * scale);
            if (!e.loop) { e.EndsAt = Time.time + e.seconds; _timed.Add(e); }
            if (id == "grenade/smoke") SmokeVolumes.Add(position + Vector3.up * 1.2f, 3.4f * scale, 9.5f);
            return e.gameObject;
        }
        void Burst(string id, Vector3 p, Quaternion r, float scale, Color tint, float amount = 1f) { if (_burst.TryGetValue(id, out var b)) b.Burst(p, r, scale, tint, amount); }
        static Quaternion Out(Vector3 n) => Quaternion.LookRotation(n, Mathf.Abs(n.y) > 0.99f ? Vector3.forward : Vector3.up);

        // ---- guns. The weapon names its own effects: muzzleFx, tracerFx, shellFx.
        struct Muzzle { public VfxLibrary.FlashKind Flash; public FxEffect World, Own; }
        readonly Dictionary<string, Muzzle> _muzzles = new();

        public void MuzzleFlash(Transform muzzle, WeaponDef weapon, bool firstPerson, bool upgraded = false)
        {
            if (HudState.Quiet) return;
            if (!muzzle || !muzzle.gameObject.activeInHierarchy || weapon && weapon.fireMode == FireMode.Stream) return;   // no flash in the scope picture, where the gun is put away; streams run weapon/flame instead
            if (!weapon || weapon.muzzleFx == null || !_muzzles.TryGetValue(weapon.muzzleFx, out var m)) m = _muzzles["muzzle/rifle"];
            // A suppressor leaves a wisp and hardly any light.
            var p = muzzle.position; var r = muzzle.rotation; var k = m.Flash; var quiet = weapon && weapon.quiet; var size = quiet ? 0.3f : 1f; var hot = weapon && weapon.temper != Temper.None; var tint = hot ? Tempering.Of(weapon.temper).Flash : upgraded ? new Color(1.1f, 0.62f, 0.42f) : Color.white; var glow = hot ? k.color * tint : k.color;
            var eye = Local.View ? Local.View.transform : null; firstPerson &= eye;
            var aimed = firstPerson ? Mathf.InverseLerp(9f, 3f, Vector3.Angle(eye.forward, p - eye.position)) : 0f; var light = new FxLight { color = glow, intensity = 7f * k.light * (quiet ? 0.08f : 1f), range = 10f * Mathf.Sqrt(k.light), seconds = 0.07f };
            // Along the viewer's own gun the flash sticks to the muzzle and is smaller, most of all when aimed, because then it lies over the target.
            var fx = firstPerson ? m.Own : m.World; if (fx) fx.Burst(p, r, size, tint);
            if (firstPerson) { _ownMuzzle = muzzle; _ownFx = fx; _ownFlash.T.gameObject.layer = muzzle.gameObject.layer; if (k.star > 0f) _ownFlash.Add(k, Vector3.zero, Quaternion.identity, 0.62f * (1f - 0.4f * aimed) * size, tint); }
            else if (k.star > 0f) _flash.Add(k, p, r, size, tint);
            if (firstPerson)
            {
                // One light for the room, which the gun does not see, and a weak, redder one just off the muzzle for gun and hands; weaker still when aimed, as it grazes the barrel straight into the eye.
                _lights.Add(RoomLight(eye), light, 1f, null, FxLightFor.Room);
                _lights.Add(p, new FxLight { color = Color.Lerp(k.color, k.color * k.color, 0.4f), intensity = 0.42f * Mathf.Sqrt(k.light) * (1f - 0.6f * aimed) * (quiet ? 0.2f : 1f), range = 1.8f, seconds = 0.07f, offset = new Vector3(-0.12f, 0.2f, 0.16f) }, 1f, muzzle, FxLightFor.OwnGun);
            }
            // Other people's stands off from the gun, so that it shows the shooter instead of bleaching them.
            else _lights.Add(p + r * new Vector3(0f, 0.2f, 0.6f), light);
            if (k.dust && !quiet && Physics.Raycast(firstPerson ? eye.TransformPoint(new Vector3(0.1f, -0.1f, 0.75f)) : p, Vector3.down, out var h, 0.95f, Layers.SolidMask, QueryTriggerInteraction.Ignore)) Burst("muzzle/ground_dust", h.point, Quaternion.LookRotation(Vector3.ProjectOnPlane(r * Vector3.forward, h.normal) + h.normal * 0.15f, h.normal), 1f - h.distance * 0.5f, DustColor(Surface.Of(h.collider)));
        }

        struct Face { public Vector3 P, N; public bool Body; } readonly Face[] _near = new Face[32];
        /// <summary>
        /// Where the player's own flash lights the room from: well ahead of the eye when there is space. If somebody or a wall is close, it moves back, if need be behind the player, until nothing in sight gets more light
        /// than it would at a good two metres: a body at arm's length turns warm, not white. (Light falls off with the square of the distance; only distance keeps it even.)
        /// </summary>
        Vector3 RoomLight(Transform eye)
        {
            if (Local.Player == null || Local.Player.Camera is not { } mine || mine.transform != eye) return eye.TransformPoint(new Vector3(0f, 0.6f, -0.9f));   // a replay: nobody knows how close its puppets stand, so from behind the eye
            var p = eye.position; var z = eye.forward; var y = eye.up; var n = 0;
            for (var i = -2; i < 4; i++) { var way = i < 3 ? Quaternion.AngleAxis(i * 20f, y) * z : Quaternion.AngleAxis(22f, eye.right) * z; if (Physics.Raycast(p, way, out var h, 4f, Layers.SolidMask, QueryTriggerInteraction.Ignore)) _near[n++] = new Face { P = h.point, N = h.normal }; }
            for (var i = 0; i < Actor.All.Count && n < _near.Length; i++) { var a = Actor.All[i]; if (!a || !a.IsAlive || a.IsLocalPlayer) continue; var to = a.BodyCenter - p; var d = to.magnitude; if (d > 0.3f && d < 4.5f && Vector3.Dot(to, z) > 0f) _near[n++] = new Face { P = p + to * (1f - 0.3f / d), Body = true }; }
            for (var ahead = 1.7f; ; ahead -= 0.3f)
            {
                var at = p + z * ahead + y * 0.4f; var most = 0f;
                for (var i = 0; i < n; i++)
                {
                    ref var f = ref _near[i]; var l = at - f.P; var over = Vector3.Dot(f.N, l); most = Mathf.Max(most, (f.Body ? 1f : Mathf.Max(0f, over) / l.magnitude) / l.sqrMagnitude);
                    if (!f.Body && over > 0f && Vector3.Angle(at - f.N * over - p, z) < 42f) most = Mathf.Max(most, 1f / (over * over));   // the wall's brightest spot, right opposite the light, is in sight
                }
                if (most <= 0.2f || ahead < -1.5f) return at;
            }
        }

        public void Tracer(Vector3 from, Vector3 to, WeaponDef weapon)
        {
            if (HudState.Quiet) return;
            var d = Vector3.Distance(from, to); if (d < 1.5f) return; var fx = weapon ? weapon.tracerFx : null; var sniper = fx == "tracer/sniper"; var pellets = weapon && weapon.pellets > 1;
            if (fx == "tracer/arc") { Play("weapon/arc", from, Quaternion.LookRotation(to - from), null, d); return; }
            _tracers.Add(from, to, sniper ? 620f : 380f, sniper ? 22f : pellets ? 4f : 11f, pellets ? 0.005f : sniper ? 0.016f : 0.010f, (weapon && weapon.temper != Temper.None ? (Vector4)Tempering.Of(weapon.temper).Flash : new Vector4(1f, 0.42f, 0.10f, 1f)) * (pellets ? 5f : 11f), d / (sniper ? 620f : 380f) + 0.08f);
            if (sniper) _trails.Add(from, to, 1600f, 0f, 0.028f, new Vector4(0.9f, 0.93f, 0.97f, 0.55f), 0.42f);
        }

        public void Shell(Transform port, WeaponDef weapon, Vector3 inheritVelocity, bool firstPerson)
        {
            if (HudState.Quiet) return;
            if (!port || _lib.shells.Length == 0) return; var id = weapon ? weapon.shellFx : "shell/rifle"; if (string.IsNullOrEmpty(id)) return; var k = 0; for (var i = 0; i < _lib.shells.Length; i++) if (_lib.shells[i].id == id) k = i;
            var view = Local.View; var gun = firstPerson && view ? Local.Gun : null;
            // The gun has its own field of view: find the world point that lands on the same pixel at the same size.
            Vector3 Seen(Vector3 at) { if (!gun) return at; var v = gun.WorldToViewportPoint(at); if (v.z <= 0.05f) return at; v.z *= Mathf.Tan(gun.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad); return view.ViewportToWorldPoint(v); }
            // +Z of the port is the way out; the casing lies along the barrel, which is square to that.
            var o = port.forward; _shells.Add(_lib.shells[k], Seen(port.position), Quaternion.LookRotation(-port.right, port.up), inheritVelocity + o * Random.Range(1.8f, 2.8f) + Vector3.up * Random.Range(1.1f, 1.9f) + port.right * Random.Range(-0.4f, 0.4f), 1f);
            // A belt falls apart as it is fired: with every case goes a link, from a little further up the barrel, slower and lower.
            if (weapon && weapon.weaponClass == WeaponClass.Lmg && (gun || view && (port.position - view.transform.position).sqrMagnitude < 200f)) _shells.AddLink(Seen(port.position - port.right * 0.03f + port.up * 0.012f), Quaternion.LookRotation(-port.right, port.up), inheritVelocity + o * Random.Range(1.2f, 2.1f) + Vector3.up * Random.Range(0.7f, 1.5f) - port.right * Random.Range(-0.2f, 0.5f));
        }

        // ---- hits
        Color DustColor(SurfaceType s) => _surface[(int)s].tint;
        /// <summary>Dust and chips fly out between the surface's normal and the way the bullet bounces. Returns how far away that is, squared.</summary>
        float Chips(in VfxLibrary.SurfaceFx s, Vector3 point, Vector3 normal, Vector3 away, float scale)
        {
            var view = Local.View; var far = view ? (point - view.transform.position).sqrMagnitude : 0f; Burst(s.burst, point + normal * 0.05f, Out((normal * 1.4f + away * 0.6f).normalized), scale, s.tint, far > 3600f ? 0.35f : far > 900f ? 0.65f : 1f); return far;
        }
        public void Dust(SurfaceType surface, Vector3 point, Vector3 normal, float scale = 1f) { ref var s = ref _surface[(int)surface]; if (s.burst != null) Chips(s, point, normal, normal, scale); }
        public void Impact(SurfaceType surface, Vector3 point, Vector3 normal, Vector3 direction, float scale = 1f, Transform attach = null)
        {
            ref var s = ref _surface[(int)surface]; if (s.burst == null) return; var far = Chips(s, point, normal, Vector3.Reflect(direction, normal), scale);
            if (s.marks < 0 || far > 14400f || surface == SurfaceType.Glass && attach && attach.TryGetComponent<GlassPane>(out _)) return;   // a pane that breaks draws its own holes
            var set = s.marks; if (surface == SurfaceType.Metal && Mathf.Abs(Vector3.Dot(direction, normal)) < 0.35f) set = 12;
            var size = Random.Range(s.size.x, s.size.y) * Mathf.Lerp(0.8f, 1.1f, scale); var up = s.upright ? Vector3.up : set == 12 ? Vector3.Cross(normal, direction) : Random.onUnitSphere; if (Mathf.Abs(Vector3.Dot(up.normalized, normal)) > 0.95f) up = Mathf.Abs(normal.x) < 0.9f ? Vector3.right : Vector3.forward;
            var body = attach && attach.TryGetComponent<Hitbox>(out _); // the wall you see may stand 20 cm in front of or behind its collider, skin does not
            (surface == SurfaceType.Glass ? _glass : _impact).Add(set * 4 + Random.Range(0, 4), point + (surface == SurfaceType.Glass ? normal * 0.002f : Vector3.zero), Quaternion.LookRotation(normal, up), size, surface == SurfaceType.Glass ? 0.002f : body ? 0.12f : 0.4f, Color.white, 60f, 0f, attach);
        }

        public void Blood(Vector3 point, Vector3 normal, Vector3 direction, HitZone zone, bool fatal, Transform attach = null)
        {
            var undead = attach && attach.TryGetComponent<Hitbox>(out var box) && box.Owner && box.Owner.IsUndead; var c = undead ? new Color(0.85f, 0.75f, 0.70f) : Color.white;
            if (!GameSettings.Data.bloodAndGore) { Burst("impact/cloth", point, Out(normal), 1f, new Color(0.5f, 0.48f, 0.44f)); return; }
            var head = zone == HitZone.Head; var big = head || fatal; var back = Exit(point, direction, attach, head, fatal);
            Burst(head ? "blood/head" : "blood/hit", back, Quaternion.LookRotation(direction, Vector3.up), fatal ? 1.2f : 1f, c); Burst("blood/entry", point + direction * (head ? 0.07f : -0.1f), Out(normal), 1f, c);   // a face lies inside its hitbox; pouches, gun and arms stand out of theirs, and the shooter has to see it
            // What the mist leaves on a wall close behind, and the heavy drops, most of them with the bullet, a few back towards the shooter.
            if (Physics.Raycast(back, (direction + Vector3.down * 0.06f + Random.insideUnitSphere * 0.08f).normalized, out var h, big ? 3.5f : 2.2f, Layers.SolidMask, QueryTriggerInteraction.Ignore)) Mark(h, h.normal.y > 0.6f ? Random.Range(4, 8) : Random.Range(0, 4), (big ? 0.7f : 0.42f) * Random.Range(0.8f, 1.2f), h.distance / 9f, c);
            Drops(back, direction, 5.5f, big ? 9 : 5, c); Drops(point, normal, 2f, big ? 3 : 2, c);
        }
        public void Stab(Vector3 point, Vector3 normal)
        {
            if (!GameSettings.Data.bloodAndGore) { Burst("impact/cloth", point, Out(normal), 1f, new Color(0.5f, 0.48f, 0.44f)); return; }
            Burst("blood/entry", point, Out(normal), 1f, Color.white); Drops(point, (normal * 0.6f + Vector3.down).normalized, 1.3f, 5, Color.white);
        }
        readonly RaycastHit[] _body = new RaycastHit[32]; ParticleSystem _drops; int _dropFrame, _dropsNow;
        /// <summary>
        /// Where the bullet leaves the body: what comes out there would otherwise spend its short life inside, unseen. A body that has just died has no hitboxes any more; then, and in a replay (no body at all), it is as deep as most.
        /// Torn limbs and blows that name no hitbox have no way through: those stay where they are.
        /// </summary>
        Vector3 Exit(Vector3 point, Vector3 dir, Transform attach, bool head, bool fatal)
        {
            const float Deep = 0.8f; var far = 0f; var box = attach ? attach.GetComponent<Hitbox>() : null; if (!box && (attach || !fatal)) return point;
            if (box) for (var i = Physics.RaycastNonAlloc(point + dir * Deep, -dir, _body, Deep, 1 << Layers.Hitbox, QueryTriggerInteraction.Collide) - 1; i >= 0; i--) if (_body[i].collider.TryGetComponent<Hitbox>(out var b) && b.Owner == box.Owner) far = Mathf.Max(far, Deep - _body[i].distance);
            return point + dir * (far > 0.02f ? far : head ? 0.2f : 0.3f);
        }
        /// <summary>Heavy drops fall like everything else: each gets its own path, is drawn along it until it lands, and leaves a small stain there and then.</summary>
        void Drops(Vector3 from, Vector3 way, float speed, int n, Color c)
        {
            if (!_drops) return; var view = Local.View; if (view && (from - view.transform.position).sqrMagnitude > 1600f) return; if (_dropFrame != Time.frameCount) { _dropFrame = Time.frameCount; _dropsNow = 0; }
            const float Step = 0.09f; const int Steps = 14;
            for (; n > 0 && _dropsNow < 24; n--, _dropsNow++)
            {
                var v = (way + Random.insideUnitSphere * 0.42f + Vector3.up * 0.1f) * (speed * Random.Range(0.25f, 1f)); var size = Random.Range(0.008f, 0.017f); var at = from; var fall = v; var life = Step * Steps;
                for (var i = 0; i < Steps; i++)
                {
                    var next = at + fall * Step + Physics.gravity * (0.5f * Step * Step); if (!Physics.Linecast(at, next, out var h, Layers.SolidMask, QueryTriggerInteraction.Ignore)) { at = next; fall += Physics.gravity * Step; continue; }
                    life = Step * (i + h.distance / Mathf.Max(0.001f, Vector3.Distance(at, next))); Mark(h, Random.Range(4, 8), size * Random.Range(5f, 9f), life, c, true); break;
                }
                _drops.Emit(new ParticleSystem.EmitParams { position = from, velocity = v, startSize = size, startLifetime = life, startColor = c * Random.Range(0.8f, 1f) }, 1);
            }
        }
        void Mark(in RaycastHit h, int cell, float size, float delay, Color32 tint, bool small = false)
        {
            var flat = Mathf.Abs(h.normal.y) > 0.6f; var up = flat ? Vector3.ProjectOnPlane(Random.onUnitSphere, h.normal) : Vector3.up; if (up.sqrMagnitude < 0.01f) up = Vector3.forward; if (_later.Count >= 96) return;
            _later.Add(new Later { At = Time.time + delay, P = h.point, R = Quaternion.LookRotation(h.normal, up), Cell = cell, Size = size, Tint = tint, On = h.rigidbody ? h.transform : null, Small = small });
        }

        // ---- explosions
        const int Solid = Layers.SolidMask;
        /// <summary>What an explosion tears out of a floor: explosion/frag has explosion/frag_ground; whoever has none of their own takes explosion/ground.</summary>
        string Ground(string id) { if (!_ground.TryGetValue(id, out var g)) { g = id + "_ground"; if (!_burst.ContainsKey(g)) g = "explosion/ground"; _ground[id] = g; } return g; }
        readonly Dictionary<string, string> _ground = new();

        public void Explosion(Vector3 point, float radius, string id = "explosion/frag")
        {
            var scale = Mathf.Clamp(radius / 6f, 0.5f, 3f); if (!_prefab.ContainsKey(id)) id = "explosion/frag"; var floor = Physics.Raycast(point + Vector3.up * 0.4f, Vector3.down, out var h, 2.2f, Solid, QueryTriggerInteraction.Ignore);
            var wall = default(RaycastHit); var onWall = (!floor || h.distance > 0.9f) && Wall(point, out wall); var on = onWall ? wall : h; var dust = DustColor(onWall || floor ? Surface.Of(on.collider) : SurfaceType.Concrete);
            // On a wall the cloud stands in the room, not half in the bricks.
            var fx = Play(id, onWall ? point + wall.normal * (0.55f * scale) : point, Quaternion.identity, null, scale); if (fx && fx.TryGetComponent<FxEffect>(out var e)) e.Dye(Smoky(dust));
            if (onWall) Scorch(wall, 2.4f * scale); if (floor) { if (!onWall) Scorch(h, 3.1f * scale); Burst(Ground(id), h.point, Out(h.normal), scale, id == "explosion/heli" ? dust : Smoky(DustColor(Surface.Of(h.collider))), onWall ? 0.4f : Level(h, scale)); }
            if (id != "explosion/heli") Splinters(point + (onWall ? wall.normal : Vector3.up) * 0.3f, scale);
        }
        /// <summary>The ground's dust with the grey of the explosive in it.</summary>
        static Color Smoky(Color dust) => Color.Lerp(dust, new Color(0.47f, 0.455f, 0.43f), 0.5f);
        /// <summary>The wall something sticks to. Looked for from outside, because the point itself may lie in it.</summary>
        static bool Wall(Vector3 p, out RaycastHit hit)
        {
            hit = default; var near = 1f; for (var i = 0; i < 8; i++) { var d = Quaternion.AngleAxis(i * 45f, Vector3.up) * Vector3.forward; if (Physics.Raycast(p + d * 0.5f, -d, out var h, 0.9f, Solid, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.normal.y) < 0.5f && (h.point - p).magnitude is var far && far < near) { near = far; hit = h; } } return near < 0.45f;
        }
        /// <summary>How much of the dust front has a floor to run on: on a ledge or a car roof it must not go on through the air.</summary>
        static float Level(in RaycastHit h, float scale)
        {
            var n = 0; for (var i = 0; i < 6; i++) if (Physics.Raycast(h.point + Quaternion.AngleAxis(i * 60f, Vector3.up) * Vector3.forward * (1.8f * scale) + Vector3.up * 0.7f, Vector3.down, 1.5f, Solid, QueryTriggerInteraction.Ignore)) n++; return n >= 5 ? 1f : n / 12f;
        }
        /// <summary>A crater with thrown earth in soft ground, a star of soot on hard floors and walls; both in the ground's own colour.</summary>
        void Scorch(in RaycastHit h, float size)
        {
            var s = Surface.Of(h.collider); var soft = s is SurfaceType.Dirt or SurfaceType.Sand or SurfaceType.Gravel or SurfaceType.Grass; if (s == SurfaceType.Water) return; var up = Vector3.ProjectOnPlane(Random.onUnitSphere, h.normal); if (up.sqrMagnitude < 0.01f) up = Vector3.Cross(h.normal, Vector3.right);
            _splat.Add(soft ? Random.Range(12, 14) : Random.Range(14, 16), h.point, Quaternion.LookRotation(h.normal, up), size, 0.5f, DustColor(s).linear, 60f, 0f, null);
        }
        /// <summary>Splinters strike whatever stands around: a puff of its dust, and here and there a hole.</summary>
        void Splinters(Vector3 from, float scale)
        {
            for (var i = 0; i < 9; i++)
            {
                var way = Quaternion.AngleAxis(i * 40f + Random.Range(0f, 40f), Vector3.up) * Quaternion.AngleAxis(Random.Range(-4f, 32f), Vector3.right) * Vector3.forward; if (!Physics.Raycast(from, way, out var h, 7f * scale, Solid, QueryTriggerInteraction.Ignore) || h.distance < 2.6f * scale) continue; // nearer ones would only puff inside the cloud
                var s = Surface.Of(h.collider); if (i % 3 == 0) Impact(s, h.point, h.normal, way, 0.8f); else Dust(s, h.point, h.normal, 0.8f);
            }
        }

        public void Shake(Vector3 source, float strength, float radius = 25f) => CameraShake.Raise(source, strength, radius);
        /// <summary>Scorch, slash and similar marks for other effects. set: see Tools/vfx/make_decals.py.</summary>
        public static void StampImpact(int set, Vector3 p, Vector3 n, float size) { if (_me) _me._impact.Add(set * 4 + Random.Range(0, 4), p, Quaternion.LookRotation(n, Mathf.Abs(n.y) > 0.9f ? Vector3.forward : Vector3.up), size, 0.2f, Color.white, 45f, 0f, null); }
        public static void SetRain(float amount) => Shader.SetGlobalVector(Rain, new Vector4(amount, Time.time));
    }
}
