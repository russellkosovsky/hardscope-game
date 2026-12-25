using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// What a soldier's body does by itself, in numbers: how far a hit throws him (against a twin who is left alone), whether his hands are where they should be at the pump, the bolt, the port, the edge and the grenade.
    /// Pictures of the same things are reel A: ReelA --only A10,A16,A17,A19,A20,A22.
    /// </summary>
    public class BodyActs : Scenario
    {
        public override string Scene => "MP_Drydock";
        static readonly Vector3 Place = new(26, 0, 7.4f); ScenarioRunner _t; Quaternion _face; readonly List<GameObject> _made = new();
        static WaitForSeconds W(float s) => new(s);

        DummyActor Man(float side, string gun, float aim = 1f)
        {
            Random.InitState(5); var a = DummyActor.Make("Soldier", Place + _face * new Vector3(side, 0, 3), _face.eulerAngles.y, 1, Team.Bravo); a.Soldier.SetWeapon(WeaponCatalog.Get(gun)); a.AimWeight = aim; a.ResetHealth(100000); _made.Add(a.gameObject); return a;
        }
        void Clear() { foreach (var g in _made) if (g) Object.Destroy(g); _made.Clear(); }
        static Vector3 In(DummyActor a, Vector3 p) => a.transform.InverseTransformPoint(p);

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; _face = Quaternion.Euler(0, 45, 0); var cam = new GameObject("Eye").AddComponent<Camera>(); cam.transform.SetPositionAndRotation(Place + _face * new Vector3(4, 1.4f, 5), Quaternion.LookRotation(_face * new Vector3(-4, -0.4f, -2))); Local.View = _cam = cam; var what = ScenarioRunner.Arg("-hsActs", "stock,reach,hits,pump,bolt,shells,throw,climb,mags,stab"); bool Wants(string n) => what.Contains(n);
            if (Wants("stock")) yield return Stocks();
            if (Wants("reach")) yield return Reach();
            if (Wants("mags")) yield return Magazines();
            if (Wants("stab")) yield return Stabs();
            if (Wants("hits")) yield return Hits();
            if (Wants("pump")) { yield return Shots("spx", "pump", 1f, 0.75f, new Vector3(1.5f, 1.55f, 1.6f), 4); yield return Shots("spx", "pump_left", 1f, 0.75f, new Vector3(-1.5f, 1.6f, 1.5f), 4); }
            if (Wants("bolt")) { yield return Shots("longbow", "bolt", 1f, 1.05f, new Vector3(1.6f, 1.6f, 1.2f), 5); yield return Shots("warden", "warden", 1f, 0.95f, new Vector3(1.5f, 1.6f, 0.2f), 5); }
            if (Wants("throw")) { yield return Toss("throw", new Vector3(-2.3f, 1.5f, 1.4f)); yield return Toss("throw_front", new Vector3(-0.5f, 1.6f, 3f)); }
            if (Wants("climb")) { yield return Climbs(1.1f, "climb"); yield return Climbs(1.1f, "climb_left", new Vector3(-2.2f, 1.9f, 2.2f)); yield return Climbs(0.75f, "climb_low"); yield return Climbs(1.8f, "climb_high"); }
            if (Wants("shells")) { yield return Shells("spx", "shells", new Vector3(-1.6f, 1.5f, 1.7f), 1.6f); yield return Shells("spx", "shells_right", new Vector3(1.6f, 1.4f, 1.8f), 1.6f); yield return Shells("r357", "revolver", new Vector3(-1.5f, 1.5f, 1.5f), 1.8f); }
        }
        Camera _cam;

        // ------------------------------------------------------------ grenade
        IEnumerator Toss(string name, Vector3 eye)
        {
            var a = Man(0, "carbine", 0.25f); yield return W(0.5f); var at = Time.time; var gone = false; var off = 0f; var frag = a.Soldier.Rig[Bone.L_Hand].Cast<Transform>().FirstOrDefault(c => c.name.Contains("frag")); var held = 0; a.Soldier.PlayThrow();
            a.gameObject.AddComponent<AfterPose>().Do = () => { if (frag && frag.gameObject.activeSelf) held++; if (gone || Time.time - at < 0.4999f) return; gone = true; off = Vector3.Distance(a.Soldier.Rig[Bone.L_Middle1].position, a.transform.position + Vector3.up * 1.62f + (a.transform.forward * 13 + Vector3.up * 5).normalized * 0.35f); };
            yield return Strip(a, name, 1f, eye, 4, 1.2f, 46); _t.Expect(held > 10 && !frag.gameObject.activeSelf && off < 0.2f, $"{name}: the grenade is in his hand for {held} frames and flies off {off * 100:0} cm from it"); Clear(); yield return null;
        }

        // ------------------------------------------------------------ edge
        /// <summary>A block as high as asked, climbed the way bots do it (BotMotor.StepLink).</summary>
        IEnumerator Climbs(float high, string name, Vector3? eye = null)
        {
            var a = Man(0, "carbine", 0.5f); var from = a.transform.position; var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.transform.SetPositionAndRotation(from + _face * new Vector3(0, high / 2, 1.35f), _face); box.transform.localScale = new Vector3(3, high, 1.7f); _made.Add(box); Physics.SyncTransforms();
            var to = from + _face * new Vector3(0, high, 1.05f); var time = 0.3f + 0.14f * high; yield return W(0.4f); var start = Time.time; a.Lift = true; a.Soldier.PlayClimb(from, to, time); var edge = from + _face * new Vector3(0, high, 0.5f); float frames = 0, deep = 0; int left = 0, right = 0; var worst = "";
            a.gameObject.AddComponent<AfterPose>().Do = () =>
            {
                var u = (Time.time - start) / time; if (u is < 0f or > 1.1f) return; var r = a.Soldier.Rig; frames++; var l = Quaternion.Inverse(_face) * (r[Bone.L_Hand].position - edge); var g = Quaternion.Inverse(_face) * (r[Bone.R_Hand].position - edge); if (l.y is > 0f and < 0.1f && l.z is > -0.12f and < 0.08f) left++; if (g.y is > 0f and < 0.13f && g.z is > -0.12f and < 0.12f) right++;
                foreach (var b in new[] { Bone.L_Foot, Bone.R_Foot, Bone.L_Calf, Bone.R_Calf, Bone.Hips, Bone.Spine2, Bone.Head }) { var p = Quaternion.Inverse(_face) * (r[b].position - edge); if (p.z > 0f && -p.y > deep) { deep = -p.y; worst = $"{b} at {u:0.00}"; } }
            };
            a.Rise = 0; var move = StartCoroutineOn(a, Move()); yield return Strip(a, name, time + 0.4f, eye ?? new Vector3(2.9f, 1.3f, -0.3f), 3, 0.9f, 48); _t.Expect(Mathf.Min(left, right) / frames > 0.25f, $"{name}: on the edge the left hand {left / frames * 100:0} %, the right {right / frames * 100:0} % of the way"); _t.Expect(deep < 0.05f, $"{name}: {deep * 100:0} cm inside the block at worst {worst}"); Clear(); yield return null;
            IEnumerator Move()
            {
                while (true)
                {
                    var u = (Time.time - start + Time.deltaTime) / time; if (u >= 1f) { a.transform.position = to; a.Lift = false; a.Rise = 0; a.Move = Vector3.zero; yield break; }
                    var p = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.35f, 1f, u))); p.y = Mathf.Lerp(from.y, to.y, Mathf.SmoothStep(0, 1, u / 0.7f)); var v = (p - a.transform.position) / Mathf.Max(0.001f, Time.deltaTime); a.Rise = v.y; a.Move = Quaternion.Inverse(a.transform.rotation) * new Vector3(v.x, 0, v.z); yield return null;
                }
            }
        }
        static Coroutine StartCoroutineOn(MonoBehaviour on, IEnumerator what) => on.StartCoroutine(what);

        // ------------------------------------------------------------ hands at the gun
        /// <summary>Pictures of one act, every so many frames, close to the man. eye = in his frame.</summary>
        IEnumerator Strip(DummyActor a, string name, float seconds, Vector3 eye, int every, float height = 1.3f, float fov = 38)
        {
            var n = Mathf.RoundToInt(seconds * 60); for (var f = 0; f <= n; f++)
            {
                if (f % every == 0) { var number = f; _t.AtFrameEnd(() => { if (!a) return; var o = a.transform.position; var from = o + a.transform.rotation * eye; _cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(o + a.transform.rotation * new Vector3(0, height, 0.25f) - from)); _cam.fieldOfView = fov; _t.Shot($"{name}_{number:000}", _cam, 520, 560); }); }
                yield return null;
            }
        }
        /// <summary>How far the wrists are from where the take wants them, in centimetres, while it runs.</summary>
        float _miss; void Watch(DummyActor a, GunTake take, float start, float length)
        {
            var gun = a.GetComponentInChildren<WorldWeapon>().transform; a.gameObject.AddComponent<AfterPose>().Do = () => { var t = (Time.time - start) / length; if (t is < 0.02f or > 0.98f) return; var at = gun.TransformPoint(take.At(t).Hand); _miss = Mathf.Max(_miss, Vector3.Distance(at, a.Soldier.Rig[take.Right ? Bone.R_Hand : Bone.L_Hand].position) * 100f); };
        }
        IEnumerator Shots(string gun, string name, float aim, float seconds, Vector3 eye, int every)
        {
            var a = Man(0, gun, aim); yield return W(0.5f); var d = WeaponCatalog.Get(gun); _miss = 0; a.Soldier.PlayFire(); Watch(a, GunTake.Of(d, "Rechamber"), Time.time + d.rechamberTime * 0.12f, d.rechamberTime * 0.88f); yield return Strip(a, name, seconds, eye, every); _t.Expect(_miss < 2f, $"{name}: the hand stays on it, {_miss:0.0} cm off at most"); Clear(); yield return null;
        }
        IEnumerator Shells(string gun, string name, Vector3 eye, float seconds)
        {
            var a = Man(0, gun, 0.25f); yield return W(0.5f); var d = WeaponCatalog.Get(gun); var rounds = 0; var shown = false; var all = d.shellStartTime + d.shellLoopTime * 4 + d.shellEndTime; for (var i = 0; i < 4; i++) a.Soldier.PlayFire(); yield return W(0.9f);
            a.gameObject.AddComponent<AfterPose>().Do = () => { var it = a.Soldier.Rig[Bone.L_Hand].Find("Round"); var on = it && it.gameObject.activeSelf; if (on && !shown) rounds++; shown = on; }; a.Soldier.PlayReload(all); yield return Strip(a, name, seconds, eye, 6, 1.25f); yield return W(all - seconds - 0.25f); yield return Strip(a, name + "_end", 0.4f, eye, 8, 1.25f); _t.Expect(rounds == 4, $"{name}: four shots, {rounds} rounds put back one by one"); Clear(); yield return null;
        }

        // ------------------------------------------------------------ knife and butt
        IEnumerator Stabs()
        {
            foreach (var (gun, far) in new[] { ("knife", 1.9f), ("knife", 1.2f), ("knife", 2.1f), ("carbine", 1.8f), ("ak", 1.3f), ("lmg", 1.7f), ("spx", 1.6f), ("p9", 1.7f) })
            {
                var a = Man(0, gun, 0.5f); a.transform.position -= _face * Vector3.forward * far; var foe = Man(0, "ak", 0.25f); foe.transform.rotation = _face * Quaternion.Euler(0, 150, 0); foe.ResetHealth(100); yield return W(0.5f); var g = a.GetComponentInChildren<WorldWeapon>(); var chest = foe.GetComponentsInChildren<Hitbox>().Where(h => h.Zone is HitZone.Chest or HitZone.Stomach).Select(h => h.GetComponent<Collider>()).ToArray(); var start = Time.time; var gap = -1f; var when = 0f; var hand = 0f; var low = 9f; var struck = false; var feet = 0f; var b = g.renderers[0].localBounds;
                a.gameObject.AddComponent<AfterPose>().Do = () =>
                {
                    var t = Time.time - start; var tip = g.transform.TransformPoint(gun == "knife" ? new Vector3(b.center.x, b.center.y, b.max.z) : gun == "p9" ? g.muzzle.localPosition : a.Soldier.Butt is { } butt ? g.transform.InverseTransformPoint(butt) : new Vector3(0f, 0.02f, -0.1f)); var r = a.Soldier.Rig; feet = Mathf.Max(feet, Mathf.Max(a.transform.position.y - r[Bone.L_Foot].position.y + 0.06f, a.transform.position.y - r[Bone.R_Foot].position.y + 0.06f)); if (t < 0.3f && a.Soldier.Short.y > hand) { hand = a.Soldier.Short.y; when = t; }
                    low = Mathf.Min(low, (r[Bone.Hips].position.y - a.transform.position.y) / r.Root.localScale.x); if (struck || t < 0.1399f) return; struck = true; Physics.SyncTransforms(); gap = chest.Min(c => Vector3.Distance(c.ClosestPoint(tip), tip)); var way = a.transform.forward; foe.ApplyDamage(new DamageInfo { Amount = 135, Type = DamageType.Melee, Zone = HitZone.Chest, Point = foe.BodyCenter, Direction = way, Normal = -way, Attacker = a, Weapon = WeaponCatalog.Get("knife"), Distance = far, Force = 90 });
                };
                a.Soldier.PlayMelee(foe); yield return Strip(a, $"stab_{gun}_{far * 10:0}", 1.2f, new Vector3(2.9f, 1.4f, 1.3f), 3, 0.95f, 48); _t.Expect(gap is >= 0f and < 0.04f && hand < (gun is "knife" or "p9" ? 0.05f : 0.09f), $"{gun}, {far:0.0} m away: {gap * 100:0} cm from his body when it lands, hand {hand * 100:0.0} cm short of it at {when:0.00} s, hips down to {low * 100:0} cm, feet {feet * 100:0} cm in the ground at most"); Clear(); yield return null;
            }
        }

        // ------------------------------------------------------------ a new magazine
        IEnumerator Magazines()
        {
            var only = ScenarioRunner.Arg("-hsGuns", "carbine,ak,smg9,smg45,lmg,longbow,warden,reaper,p9,sawnoff").Split(','); var eye = ScenarioRunner.Arg("-hsEye") == "front" ? new Vector3(-0.3f, 1.5f, 2.3f) : new Vector3(-1.9f, 1.5f, 1.3f);
            foreach (var id in only.Concat(new[] { "carbine+", "p9+" })) foreach (var empty in new[] { false, true })
            {
                var d = WeaponCatalog.Get(id.TrimEnd('+')); var big = id.EndsWith("+"); if (big && empty) continue; if (empty && ScenarioRunner.Arg("-hsShort") != null) continue; var a = Man(0, d.id, 0.25f); if (big) a.Soldier.SetWeapon(Gear.Fit(d, new GunSetup { magazine = "extended", camo = Gear.Camos[2].Id })); yield return W(0.5f); var seconds = empty ? d.reloadEmptyTime : d.reloadTime; var r = a.Soldier.Rig; var gun = a.GetComponentInChildren<WorldWeapon>(); var body = gun.GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("_LOD0")); var long_ = big ? gun.GetComponentsInChildren<Transform>().First(t => t.name.StartsWith("extended")) : null; var seat = big ? gun.transform.InverseTransformPoint(long_.position) : default; var full = body.sharedMesh; float left = 0, right = 0, l = 0, far = 0; int outside = 0, bare = 0, wrong = 0; var start = Time.time; var at = 0f;
                a.gameObject.AddComponent<AfterPose>().Do = () =>
                {
                    if (a.Soldier.Short.x > left) { left = a.Soldier.Short.x; at = (Time.time - start) / seconds; } right = Mathf.Max(right, a.Soldier.Short.y); l = Mathf.Max(l, Vector3.Angle(r[Bone.L_Hand].position - r[Bone.L_Forearm].position, r[Bone.L_Middle1].position - r[Bone.L_Hand].position));
                    var it = big ? long_ : gun.transform.Find("Magazine"); var on = it && it.gameObject.activeSelf && (!big || Vector3.Distance(gun.transform.InverseTransformPoint(it.position), seat) > 0.002f); if (body.sharedMesh != full) bare++; if (on) { outside++; far = Mathf.Max(far, Vector3.Distance(it.position, gun.transform.position)); } if (on && !big && body.sharedMesh == full) wrong++;
                };
                a.Soldier.PlayReload(seconds); yield return Strip(a, $"mag_{id.Replace('+', 'L')}{(empty ? "_empty" : "")}", seconds + 0.1f, eye, 5, 1.2f, 36);
                _t.Expect(left < 0.02f && right < 0.02f && wrong == 0 && (bare > 10 || big && outside > 10 || id == "sawnoff"), $"{id}{(empty ? ", shot empty" : "")}: hands off their way {left * 100:0.0} cm at {at:0.00} and {right * 100:0.0}, left wrist {l:0} deg at most; magazine out of the gun for {bare} frames, seen in his hand for {outside}, up to {far * 100:0} cm away"); Clear(); yield return null;
            }
        }

        // ------------------------------------------------------------ the butt in the shoulder, on every body
        IEnumerator Stocks()
        {
            foreach (var d in WeaponCatalog.Instance.weapons)
            {
                if (!d.worldPrefab || d.weaponClass is WeaponClass.Melee or WeaponClass.Pistol) continue; var worst = new float[4]; var none = false; var beside = 0f;
                for (var body = 0; body < 9; body++) for (var how = 0; how < 4; how++)
                {
                    Random.InitState(5); var a = DummyActor.Make("Soldier", Place + _face * new Vector3(0, 0, 3), _face.eulerAngles.y, body % 5, body < 5 ? Team.Alpha : Team.Bravo); a.Soldier.SetWeapon(d); a.AimWeight = how == 1 ? 1f : how == 3 ? 0.6f : 0.1f; a.Pose = how == 3 ? Stance.Crouch : Stance.Stand; _made.Add(a.gameObject); yield return W(0.35f);
                    if (how == 2) { a.Soldier.PlayFire(); yield return W(0.12f); } if (a.Soldier.Butt == null) { none = true; Clear(); continue; }
                    var off = 0f; a.gameObject.AddComponent<AfterPose>().Do = () => { var v = Quaternion.Inverse(a.Soldier.Muzzle.rotation) * (a.Soldier.Butt.Value - a.Soldier.Pocket); off = Mathf.Max(off, v.z * 100f); if (how is 0 or 2) off = Mathf.Max(off, v.magnitude * 100f); else beside = Mathf.Max(beside, new Vector2(v.x, v.y).magnitude * 100f); }; yield return null; yield return null; worst[how] = Mathf.Max(worst[how], off);
                    if (body is 0 or 6 && d.id is "ak" or "carbine" or "longbow" or "reaper" or "lmg") yield return Strip(a, $"stock_{d.id}_{body}_{how}", 0f, new Vector3(1.9f, 1.55f, 0.9f), 1, 1.35f, 34); Clear();
                }
                if (none) _t.Log($"{d.id}: no stock"); else _t.Expect(worst.Max() < 3f && beside < 9f, $"{d.id}, nine bodies: butt off the shoulder at most {worst[0]:0.0} cm carried, {worst[2]:0.0} fired from there; in front of it {worst[1]:0.0} aimed, {worst[3]:0.0} crouched; beside its hollow {beside:0.0} aimed"); yield return null;
            }
        }

        // ------------------------------------------------------------ both hands on every gun
        IEnumerator Reach()
        {
            foreach (var d in WeaponCatalog.Instance.weapons) foreach (var aim in new[] { 0.25f, 1f })
            {
                if (!d.worldPrefab || d.weaponClass == WeaponClass.Melee) continue; var a = Man(0, d.id, aim); var g = a.GetComponentInChildren<WorldWeapon>(); yield return W(0.4f); var l = 0f; var r = 0f; a.gameObject.AddComponent<AfterPose>().Do = () => { l = Vector3.Distance(a.Soldier.Palm(false), a.Soldier.Palm(g.leftHandGrip)) * 100; r = Vector3.Distance(a.Soldier.Palm(true), a.Soldier.Palm(g.rightHandGrip)) * 100; }; yield return null; yield return null;
                _t.Expect(l < 2.5f && r < 1f, $"{d.id}, {(aim < 1 ? "carried" : "aimed")}: left hand {l:0.0} cm from its place, right {r:0.0}; front hand {g.transform.InverseTransformPoint(g.leftHandGrip.position).z - (a.Soldier.Butt is { } butt ? g.transform.InverseTransformPoint(butt).z : 0f):0.00} m from the butt"); if (d.id is "spx" or "sawnoff" or "carbine" or "lmg") yield return Strip(a, $"hold_{d.id}{(aim < 1 ? "" : "_aim")}", 0f, new Vector3(-1.7f, 1.5f, 1.5f), 1); Clear(); yield return null;
            }
        }

        // ------------------------------------------------------------ hits
        IEnumerator Hits()
        {
            foreach (var (name, zone, bone, way, amount, count) in new (string, HitZone, Bone, Vector3, float, int)[]
            {
                ("chest, from the front", HitZone.Chest, Bone.Spine2, Vector3.back, 30, 1), ("belly, from the front", HitZone.Stomach, Bone.Spine, Vector3.back, 30, 1), ("left arm, from the front", HitZone.Arm, Bone.L_Forearm, Vector3.back, 30, 1), ("right arm, from the right", HitZone.Arm, Bone.R_Forearm, Vector3.left, 30, 1),
                ("left leg, from the front", HitZone.Leg, Bone.L_Calf, Vector3.back, 30, 1), ("head, from the front", HitZone.Head, Bone.Head, Vector3.back, 40, 1), ("chest, from behind", HitZone.Chest, Bone.Spine2, Vector3.forward, 30, 1), ("chest, from the left", HitZone.Chest, Bone.Spine2, Vector3.right, 30, 1),
                ("chest, five rounds in a burst", HitZone.Chest, Bone.Spine2, Vector3.back, 30, 5), ("chest, eight pellets at once", HitZone.Chest, Bone.Spine2, Vector3.back, 15, 8), ("a scratch, 5 points", HitZone.Chest, Bone.Spine2, Vector3.back, 5, 1)
            })
            {
                var a = Man(0, "carbine"); var twin = Man(2, "carbine"); float head = 0, chest = 0, twist = 0, hips = 0, hand = 0, gun = 0, late = 0; var hit = -1f; var after = a.gameObject.AddComponent<AfterPose>();
                after.Do = () =>
                {
                    if (hit < 0) return; var r = a.Soldier.Rig; var s = twin.Soldier.Rig; float D(Bone b) => (In(a, r[b].position) - In(twin, s[b].position)).magnitude;
                    head = Mathf.Max(head, D(Bone.Head)); chest = Mathf.Max(chest, Mathf.Max(D(Bone.L_UpperArm), D(Bone.R_UpperArm))); hips = Mathf.Max(hips, D(Bone.Hips)); hand = Mathf.Max(hand, Mathf.Max(D(Bone.L_Hand), D(Bone.R_Hand))); twist = Mathf.Max(twist, Quaternion.Angle(r[Bone.Spine2].rotation, s[Bone.Spine2].rotation)); gun = Mathf.Max(gun, Vector3.Angle(a.Soldier.Muzzle.forward, twin.Soldier.Muzzle.forward));
                    if (Time.time - hit > 0.6f) late = Mathf.Max(late, Mathf.Max(D(Bone.L_UpperArm), D(Bone.L_Hand)));
                };
                yield return W(0.4f); var p = a.Soldier.Rig[bone].position; if (bone is Bone.L_Forearm or Bone.R_Forearm or Bone.L_Calf) p = (p + a.Soldier.Rig[bone + 1].position) / 2;
                for (var i = 0; i < count; i++) { a.ApplyDamage(new DamageInfo { Amount = amount, Zone = zone, Point = p - _face * way * 0.12f, Direction = _face * way, Type = DamageType.Bullet }); if (hit < 0) hit = Time.time; if (amount == 30 && count > 1) yield return W(0.077f); }
                if (count > 1) hit = Time.time; yield return Strip(a, "hit_" + name.Replace(",", "").Replace(" ", "_"), 0.5f, new Vector3(2.2f, 1.5f, 1.9f), 5, 1.05f, 44); yield return W(0.5f); _t.Log($"{name}: head {head * 100:0.0} cm, shoulder {chest * 100:0.0}, hips {hips * 100:0.0}, hand {hand * 100:0.0}, back {twist:0} deg, muzzle {gun:0} deg, after 0.6 s {late * 100:0.0} cm"); Clear(); yield return null;
            }
        }
    }
}
