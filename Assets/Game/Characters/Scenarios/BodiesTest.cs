using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Bodies in play: gaits, hitboxes under fire, ragdolls, revival, dismemberment, and what a full house costs.</summary>
    public class BodiesTest : Scenario
    {
        public override string Scene => "Dev_Range";
        Camera _cam;
        void Look(Vector3 from, Vector3 to, float fov = 40) { _cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from)); _cam.fieldOfView = fov; }
        static WeaponDef Rifle() { var r = WeaponCatalog.Get("carbine"); if (r) return r; r = ScriptableObject.CreateInstance<WeaponDef>(); r.maxPierce = 0; return r; }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _cam = new GameObject("Cam").AddComponent<Camera>(); Local.View = _cam; var gun = Rifle(); var o = new Vector3(0, 0, -12);
            // One soldier shot in the chest, in pictures.
            var s = DummyActor.Make("Soldier", o, 180, 0, Team.Alpha); s.Soldier.SetWeapon(gun); Look(o + new Vector3(3.6f, 1.6f, -3.6f), o + Vector3.up * 0.8f); yield return new WaitForSeconds(0.5f); t.Shot("doll_0");
            foreach (var zone in new[] { HitZone.Head, HitZone.Chest, HitZone.Stomach, HitZone.Leg, HitZone.Arm })
            {
                var box = s.GetComponentsInChildren<Hitbox>().First(h => h.Zone == zone).GetComponent<Collider>(); Physics.SyncTransforms(); var c = box.bounds.center; var from = c + new Vector3(0.2f, 0.1f, -12f); var hits = Physics.RaycastAll(from, (c - from).normalized, 40, 1 << Layers.Hitbox); t.Expect(hits.Any(h => h.collider.GetComponent<Hitbox>().Owner == s && h.collider == box), $"{zone} hitbox is where the body is");
            }
            t.Expect(Vector3.Angle(s.Soldier.Muzzle.forward, s.transform.forward) < 4f, "gun points where the soldier aims");
            var shot = new DamageInfo { Amount = 999, Zone = HitZone.Chest, Point = s.Soldier.Rig[Bone.Spine2].position + new Vector3(0, 0, -0.12f), Direction = Vector3.forward, Force = 50, Type = DamageType.Bullet }; s.ApplyDamage(shot);
            var fall = new[] { 0.1f, 0.2f, 0.3f, 0.5f, 1.2f }; for (var i = 0; i < fall.Length; i++) { yield return new WaitForSeconds(fall[i]); t.Shot("doll_" + (i + 1)); }
            t.Expect(s.Soldier.Rig[Bone.Hips].position.y < 0.45f, "body is on the floor"); yield return t.Until(() => s.Soldier.Body.Frozen, 6f, "corpse comes to rest and freezes");
            var spread = 0f; foreach (var b in s.Soldier.Body.bodies) spread = Mathf.Max(spread, Vector3.Distance(b.position, s.Soldier.Rig[Bone.Hips].position)); t.Expect(spread < 1.25f, $"no stretched limbs ({spread:0.00} m)"); var low = s.Soldier.Body.bodies.Min(b => b.position.y); t.Expect(low > -0.05f, $"nothing sank through the floor ({low:0.00})");
            s.Respawn(); yield return new WaitForSeconds(0.3f); t.Expect(s.Soldier.Head.position.y > 1.4f, "revived and standing"); t.Shot("revived");
            // Pools switch bodies off and on again.
            for (var round = 0; round < 2; round++)
            {
                s.ApplyDamage(shot); yield return new WaitForSeconds(0.4f); s.gameObject.SetActive(false); yield return null; yield return null; s.gameObject.SetActive(true); s.Respawn(); s.Move = new Vector3(0, 0, 5.3f); var thigh = s.Soldier.Rig[Bone.L_Thigh]; var a0 = thigh.localRotation; var swing = 0f;
                for (var f = 0; f < 20; f++) { yield return null; swing = Mathf.Max(swing, Quaternion.Angle(a0, thigh.localRotation)); } t.Expect(swing > 20f, $"animates again after pooling ({swing:0} deg)");
                s.Move = Vector3.zero; s.transform.position = o; s.ApplyDamage(shot); yield return new WaitForSeconds(1.2f); spread = 0f; foreach (var b in s.Soldier.Body.bodies) spread = Mathf.Max(spread, Vector3.Distance(b.position, s.Soldier.Rig[Bone.Hips].position)); t.Expect(spread < 1.25f && s.Soldier.Rig[Bone.Hips].position.y < 0.5f, "falls properly after pooling"); s.Respawn(); yield return new WaitForSeconds(0.2f);
            }
            Object.Destroy(s.gameObject);
            foreach (var kind in new[] { "Undead_Hound", "Undead_Brute" })
            {
                var x = DummyActor.Make(kind, o + new Vector3(0, 0, 3), 180, 2, Team.Undead); x.Undead.SetGait(UndeadGait.Sprint); x.Move = new Vector3(0, 0, x.Undead.GaitSpeed(UndeadGait.Sprint)); Look(o + new Vector3(4.2f, 1.7f, -4.5f), o + new Vector3(0, 0.8f, 0), 46); yield return new WaitForSeconds(0.5f); t.Shot(kind + "_run"); if (kind == "Undead_Brute") t.Expect(x.Undead.Dismember(HitZone.Head, new DamageInfo { Direction = Vector3.forward }) && !x.Undead.Dismember(HitZone.Head, default), "the face plate comes off once");
                x.ApplyDamage(new DamageInfo { Amount = 999, Zone = HitZone.Chest, Point = x.EyePosition, Direction = Vector3.forward, Force = 60 }); yield return new WaitForSeconds(0.35f); t.Shot(kind + "_fall"); yield return new WaitForSeconds(1.6f); t.Shot(kind + "_dead"); Object.Destroy(x.gameObject);
            }

            // Eight deaths at once, running, from all sides.
            var many = new List<DummyActor>(); for (var i = 0; i < 8; i++) { var a = DummyActor.Make(i % 2 == 0 ? "Soldier" : "Undead_Walker", o + new Vector3(-6 + i * 1.7f, 0, 1), 180 + i * 20, i, i % 2 == 0 ? Team.Alpha : Team.Undead); if (a.Soldier) { a.Soldier.SetWeapon(gun); a.Move = new Vector3(0, 0, 5.3f); } else { a.Undead.SetGait(UndeadGait.Sprint); a.Move = new Vector3(0, 0, a.Undead.GaitSpeed(UndeadGait.Sprint)); } many.Add(a); }
            Look(o + new Vector3(0, 3.5f, -11), o + new Vector3(0, 0.6f, -1), 50); yield return new WaitForSeconds(0.45f); t.Shot("many_0"); var k = 0;
            foreach (var a in many) { var d = Quaternion.Euler(0, k * 45, 0) * Vector3.forward; a.ApplyDamage(new DamageInfo { Amount = 999, Zone = k % 3 == 0 ? HitZone.Head : HitZone.Leg, Point = a.EyePosition - Vector3.up * (k % 3 * 0.5f), Direction = d, Force = k == 5 ? 200 : 55, Type = k == 5 ? DamageType.Explosion : DamageType.Bullet }); k++; }
            yield return new WaitForSeconds(0.25f); t.Shot("many_1"); yield return new WaitForSeconds(0.5f); t.Shot("many_2"); yield return new WaitForSeconds(3f); t.Shot("many_3"); foreach (var a in many) Object.Destroy(a.gameObject);

            // Taking one apart.
            var z = DummyActor.Make("Undead_Walker", o, 180, 4, Team.Undead); Look(o + new Vector3(2.2f, 1.7f, -3.4f), o + Vector3.up * 0.9f); z.Undead.SetGait(UndeadGait.Walk); yield return new WaitForSeconds(0.4f); var hit = new DamageInfo { Direction = Vector3.forward };
            t.Expect(z.Undead.Dismember(HitZone.Arm, hit), "an arm comes off"); yield return new WaitForSeconds(0.12f); t.Shot("cut_arm"); t.Expect(z.Undead.Dismember(HitZone.Leg, hit) && z.Undead.LegsGone, "a leg comes off"); z.Undead.SetGait(UndeadGait.Crawl); z.Move = new Vector3(0, 0, z.Undead.GaitSpeed(UndeadGait.Crawl)); yield return new WaitForSeconds(0.9f); t.Shot("cut_crawl"); t.Expect(z.Undead.Head.position.y < 0.9f, "legless ones crawl"); t.Expect(z.Undead.Dismember(HitZone.Head, hit) && !z.Undead.Dismember(HitZone.Head, hit), "a head comes off once"); z.ApplyDamage(shot); yield return new WaitForSeconds(0.8f); t.Shot("cut_dead"); Object.Destroy(z.gameObject);

            // Severed pieces: a long session must not make fresh ones vanish.
            var someone = DummyActor.Make("Undead_Walker", o + new Vector3(0, 0, 20), 180, 4, Team.Undead); var worn = ((UndeadBody)someone.Undead).Rig; worn.Body.TryGetSevered(1, out var sev); var chunk = sev.mesh; var look = worn.Material; int Loose() => Object.FindObjectsByType<Gib>(FindObjectsInactive.Exclude).Length;
            void Piece(int i) => Gib.Throw(chunk, look, o + new Vector3(-6 + i % 12, 1.5f, 6 + i / 12), Quaternion.identity, Vector3.one, Vector3.up, Vector3.zero, 3f);
            for (var i = 0; i < 48; i++) Piece(i); yield return null; t.Expect(Loose() == 40, $"never more than 40 pieces lie about ({Loose()})"); yield return new WaitForSeconds(10.5f); t.Expect(Loose() == 0, "old pieces clear away"); for (var i = 0; i < 30; i++) Piece(i); yield return new WaitForSeconds(0.3f); t.Expect(Loose() == 30, $"thirty new pieces all stay ({Loose()})"); Object.Destroy(someone.gameObject);

            // Do planted feet stay put? Walk every gait and watch the lower foot.
            foreach (UndeadGait g in System.Enum.GetValues(typeof(UndeadGait)))
            {
                if (g == UndeadGait.Crawl) continue; z = DummyActor.Make("Undead_Walker", o + new Vector3(0, 0, 2), 90, 11, Team.Undead); z.Undead.SetGait(g); z.Move = new Vector3(0, 0, z.Undead.GaitSpeed(g)); yield return new WaitForSeconds(0.7f); yield return Slide(t, ((UndeadBody)z.Undead).Rig, g.ToString(), z.Move.z); Object.Destroy(z.gameObject);
            }
            foreach (var (n, v) in new[] { ("run", new Vector3(0, 0, 5.3f)), ("strafe", new Vector3(4.9f, 0, 0)), ("back-left", new Vector3(-3.3f, 0, -3.3f)), ("sprint", new Vector3(0, 0, 7.4f)), ("slow", new Vector3(0, 0, 2f)) })
            {
                s = DummyActor.Make("Soldier", o + new Vector3(0, 0, 2), 90, 1, Team.Alpha); s.Soldier.SetWeapon(gun); s.Move = v; s.Sprint = n == "sprint"; yield return new WaitForSeconds(0.7f); yield return Slide(t, s.Soldier.Rig, n, v.magnitude); Object.Destroy(s.gameObject);
            }

            // A full house.
            many.Clear(); for (var i = 0; i < 36; i++) { var und = i >= 12; var a = DummyActor.Make(und ? "Undead_Walker" : "Soldier", o + new Vector3(-9 + i % 12 * 1.6f, 0, 4 + i / 12 * 2.5f), 180, i, und ? Team.Undead : Team.Alpha); a.Turn = 60; if (a.Soldier) { a.Soldier.SetWeapon(gun); a.Move = new Vector3(0, 0, 4); } else { a.Undead.SetGait((UndeadGait)(i % 4)); a.Move = new Vector3(0, 0, a.Undead.GaitSpeed((UndeadGait)(i % 4))); } many.Add(a); }
            Look(o + new Vector3(0, 4f, -9), o + new Vector3(0, 0.5f, 5), 60); yield return new WaitForSeconds(0.6f); t.Shot("crowd"); t.ResetFrameStats(); yield return new WaitForSeconds(3f);
        }

        /// <summary>How far the best-planted foot drifts: at any moment one foot should be still (the other may drag).</summary>
        static IEnumerator Slide(ScenarioRunner t, BodyRig rig, string what, float speed)
        {
            var drift = 0f; var n = 0; var toes = new[] { rig[Bone.L_Toe], rig[Bone.R_Toe] }; var last = new[] { toes[0].position, toes[1].position }; var floor = 1f; var list = new List<(float h, float v)>();
            for (var f = 0; f < 70; f++) { yield return null; for (var i = 0; i < 2; i++) { var p = toes[i].position; list.Add((p.y, Vector3.ProjectOnPlane(p - last[i], Vector3.up).magnitude / Mathf.Max(1e-4f, Time.deltaTime))); floor = Mathf.Min(floor, p.y); last[i] = p; } }
            for (var k = 2; k < list.Count; k += 2) { var a = list[k].h < floor + 0.02f ? list[k].v : 99f; var b = list[k + 1].h < floor + 0.02f ? list[k + 1].v : 99f; var m = Mathf.Min(a, b); if (m < 99f) { drift += m; n++; } }
            drift /= Mathf.Max(1, n); t.Expect(drift < Mathf.Max(0.22f, speed * 0.16f), $"{what}: planted foot drifts {drift:0.00} m/s at {speed:0.0} m/s");
        }
    }
}
