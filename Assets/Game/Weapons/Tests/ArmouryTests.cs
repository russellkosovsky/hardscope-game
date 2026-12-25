using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hardscope
{
    public class ArmouryTests
    {
        static readonly string[] Ids = { "carbine", "ak", "smg45", "smg9", "longbow", "warden", "reaper", "spx", "sawnoff", "lmg", "p9", "r357", "gl6", "inferno", "arc", "knife" };

        static ViewmodelRig Rig(WeaponDef d) => d.viewmodelPrefab.GetComponent<ViewmodelRig>();

        [Test] public void EveryWeaponIsInTheCatalog() { foreach (var id in Ids) Assert.IsNotNull(WeaponCatalog.Get(id), id); Assert.AreEqual(Ids.Length, WeaponCatalog.Instance.weapons.Length); }

        [Test] public void EveryGrenadeIsInTheCatalog()
        {
            foreach (var d in new[] { WeaponCatalog.Get(LethalType.Frag), WeaponCatalog.Get(LethalType.Sticky), WeaponCatalog.Get(TacticalType.Flash), WeaponCatalog.Get(TacticalType.Smoke) })
            {
                Assert.IsNotNull(d); Assert.IsNotNull(d.icon, d.id); Assert.IsNotNull(d.worldPrefab, d.id); var r = Rig(d); Assert.IsNotNull(r.weaponRoot);
                Assert.IsTrue(r.TryGet(VmAction.ThrowStart, out _)); Assert.IsTrue(r.TryGet(VmAction.ThrowEnd, out var end)); Assert.IsTrue(end.moments.Any(m => m.name == "release"));
            }
        }

        [TestCaseSource(nameof(Ids))]
        public void HasEverythingItNeeds(string id)
        {
            var d = WeaponCatalog.Get(id); var r = Rig(d); var w = d.worldPrefab.GetComponent<WorldWeapon>();
            Assert.IsNotNull(d.icon); Assert.IsNotEmpty(d.displayName); Assert.IsNotEmpty(d.forgeName); Assert.AreEqual(id, d.audioId);
            Assert.IsTrue(r.animator && r.weaponRoot && r.muzzle && r.ejectPort && r.sight, "rig sockets"); Assert.IsTrue(w.muzzle && w.leftHandGrip && w.rightHandGrip && w.ejectPort, "world sockets");
            var need = new List<VmAction> { VmAction.Idle, VmAction.Fire, VmAction.Draw, VmAction.Holster, VmAction.Melee, VmAction.Inspect };
            if (d.shellReload) need.AddRange(new[] { VmAction.ReloadStart, VmAction.ReloadLoop, VmAction.ReloadEnd }); else if (d.weaponClass != WeaponClass.Melee) need.Add(VmAction.Reload);
            if (d.rechamberTime > 0) need.Add(VmAction.Rechamber);
            foreach (var a in need) Assert.IsTrue(r.TryGet(a, out _), $"clip {a}");
            foreach (var c in r.clips) foreach (var m in c.moments) Assert.That(m.time, Is.InRange(0, c.clip.length), $"{c.action} {m.name}");
            foreach (var x in r.weaponRenderers.Concat(r.armRenderers).Concat(w.renderers)) foreach (var m in x.sharedMaterials) Assert.IsTrue(m && m.shader && m.shader.isSupported, $"material on {x.name}");
            Assert.IsNotEmpty(r.forgeSkins); Assert.IsTrue(r.forgeSkins.All(s => s.renderer && s.forged.All(m => m)));
            Assert.Greater(w.muzzle.localPosition.z, 0.05f, "+Z goes to the muzzle"); Assert.AreEqual(d.scopeOverlay, r.hideWhenScoped.Length > 0);
        }

        [TestCaseSource(nameof(Ids))]
        public void SightSitsOnTheCameraAxisWhenAiming(string id)
        {
            var d = WeaponCatalog.Get(id); if (d.weaponClass == WeaponClass.Melee) return;
            var go = Object.Instantiate(d.viewmodelPrefab);
            try
            {
                var r = go.GetComponent<ViewmodelRig>(); r.TryGet(VmAction.Idle, out var idle); idle.clip.SampleAnimation(r.animator.gameObject, 0); go.transform.SetPositionAndRotation(r.adsPosition, Quaternion.Euler(r.adsEuler)); var p = r.sight.position;
                Assert.Less(new Vector2(p.x, p.y).magnitude * 1000, 0.2f, "mm off axis"); Assert.Less(Vector3.Angle(r.sight.forward, Vector3.forward), 0.05f); Assert.That(p.z, Is.InRange(0.05f, 0.4f));
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Puts the gun where GunView holds it: a shift, and a turn about the right hand.</summary>
        static void Hold(ViewmodelRig r, Vector3 shift, Vector3 turn) { var q = Quaternion.Euler(turn); var hand = new Vector3(0.09f, -0.13f, 0.26f); r.transform.SetPositionAndRotation(hand + q * (r.hipPosition + shift - hand), q * Quaternion.Euler(r.hipEuler)); }
        /// <summary>Where the player sees a point: 0, 0 is the middle of the picture, 1 its right and upper edge. On the owner's screen, 3456 x 2234.</summary>
        static Vector2 OnScreen(ViewmodelRig r, Transform t) { var p = t.position; var up = p.z * Mathf.Tan(r.modelFov * 0.5f * Mathf.Deg2Rad); return p.z < 0.03f ? Vector2.one * 9 : new Vector2(p.x / (up * 3456 / 2234), p.y / up); }
        static bool HandSeen(ViewmodelRig r) => r.animator.GetComponentsInChildren<Transform>().Any(t => t.name.StartsWith("L_") && char.IsDigit(t.name[^1]) && OnScreen(r, t) is var p && Mathf.Abs(p.x) < 1 && Mathf.Abs(p.y) < 0.95f);

        [TestCase("carbine"), TestCase("ak"), TestCase("smg45"), TestCase("warden"), TestCase("reaper")]
        public void TheMagazineIsChangedInThePicture(string id)
        {
            var d = WeaponCatalog.Get(id); var go = Object.Instantiate(d.viewmodelPrefab);
            try
            {
                // The hand may leave the picture for as long as a grab into the pouch takes.
                var r = go.GetComponent<ViewmodelRig>(); r.TryGet(VmAction.Reload, out var c); Hold(r, new Vector3(-0.045f, 0.05f, 0.015f), new Vector3(-7, 5, -15)); var gone = 0f; const float step = 1 / 60f;
                for (var t = 0f; t < d.reloadTime; t += step) { c.clip.SampleAnimation(r.animator.gameObject, t / d.reloadTime * c.clip.length); if (!HandSeen(r)) gone += step; }
                TestContext.Out.WriteLine($"{id}: hand out of the picture for {gone:0.00} s of {d.reloadTime:0.00}"); Assert.Less(gone, 0.35f);
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Guns loaded round by round: hands and gun go through the parts of the reload without a jump, a round is in the hand or in its place, and it gets into the hand where nobody sees it.</summary>
        [TestCase("spx", "gun_slug"), TestCase("r357", "gun_bullet2")]
        public void NoRoundFliesOnItsOwn(string id, string round)
        {
            var go = Object.Instantiate(WeaponCatalog.Get(id).viewmodelPrefab);
            try
            {
                var r = go.GetComponent<ViewmodelRig>(); var all = r.animator.GetComponentsInChildren<Transform>(); Transform Bone(string n) => all.First(t => t.name == n); var shell = Bone(round); var hand = new[] { Bone("L_point3"), Bone("L_thumb3") }; var steady = new[] { Bone("L_wrist"), Bone("R_wrist"), Bone("gun_base") };
                r.TryGet(VmAction.Idle, out var idle); idle.clip.SampleAnimation(r.animator.gameObject, 0); var seat = shell.localPosition; Hold(r, new Vector3(-0.045f, 0.05f, 0.015f), new Vector3(-7, 5, -15)); var worst = 0f; var before = Array.Empty<Vector3>();
                foreach (var a in new[] { VmAction.ReloadStart, VmAction.ReloadLoop, VmAction.ReloadLoop, VmAction.ReloadEnd })
                {
                    r.TryGet(a, out var c); var n = Mathf.RoundToInt(c.clip.length * 240);
                    for (var i = 0; i <= n; i++)
                    {
                        c.clip.SampleAnimation(r.animator.gameObject, c.clip.length * i / n * 0.999f); var p = OnScreen(r, shell); var seen = Mathf.Abs(p.x) < 1 && Mathf.Abs(p.y) < 1;
                        if (i == 0) { for (var k = 0; k < before.Length; k++) Assert.Less(Vector3.Distance(before[k], steady[k].position), 0.005f, $"{steady[k].name} jumps at the beginning of {a}"); if (a == VmAction.ReloadLoop) Assert.IsFalse(seen, "the next round appears in the picture"); }
                        if (seen) worst = Mathf.Max(worst, Mathf.Min(Vector3.Distance(shell.position, shell.parent.TransformPoint(seat)), hand.Min(h => Vector3.Distance(h.position, shell.position))));
                    }
                    before = steady.Select(t => t.position).ToArray();
                }
                TestContext.Out.WriteLine($"{id}: a round gets {worst * 100:0.0} cm away from hand and gun"); Assert.Less(worst, 0.05f);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ThePumpIsWorkedInFrontOfTheShoulder()
        {
            var go = Object.Instantiate(WeaponCatalog.Get("spx").viewmodelPrefab);
            try
            {
                // Kick and sway of the hand come on top of this in GunView.
                var r = go.GetComponent<ViewmodelRig>(); var gun = r.animator.GetComponentsInChildren<Transform>().First(t => t.name == "gun_base"); r.TryGet(VmAction.Idle, out var idle); idle.clip.SampleAnimation(r.animator.gameObject, 0); var at = gun.position; var look = gun.rotation;
                foreach (var a in new[] { VmAction.Fire, VmAction.Rechamber })
                {
                    r.TryGet(a, out var c); float far = 0, turned = 0; for (var i = 0; i <= 60; i++) { c.clip.SampleAnimation(r.animator.gameObject, c.clip.length * i / 60); far = Mathf.Max(far, Vector3.Distance(gun.position, at)); turned = Mathf.Max(turned, Quaternion.Angle(gun.rotation, look)); }
                    TestContext.Out.WriteLine($"{a}: {far * 100:0.0} cm, {turned:0} degrees"); Assert.Less(far, 0.03f); Assert.Less(turned, 14f);
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [TestCase("carbine"), TestCase("lmg"), TestCase("gl6")]
        public void SprintingTheGunIsSeenBelowTheMiddle(string id)
        {
            var go = Object.Instantiate(WeaponCatalog.Get(id).viewmodelPrefab);
            try
            {
                var r = go.GetComponent<ViewmodelRig>(); r.TryGet(VmAction.Idle, out var idle); idle.clip.SampleAnimation(r.animator.gameObject, 0); Hold(r, r.sprintPosition, r.sprintEuler); var sight = OnScreen(r, r.sight); var muzzle = OnScreen(r, r.muzzle);
                TestContext.Out.WriteLine($"{id}: sight {sight}, muzzle {muzzle}"); Assert.IsTrue(HandSeen(r), "left hand"); foreach (var p in new[] { sight, muzzle }) { Assert.That(p.y, Is.InRange(-0.95f, -0.08f)); Assert.That(p.x, Is.InRange(-1f, 1f)); }
            }
            finally { Object.DestroyImmediate(go); }
        }

        static int ShotsToKill(WeaponDef d, float range, HitZone zone = HitZone.Chest) => Mathf.CeilToInt(100f / (d.DamageAt(range) * d.ZoneMul(zone) * d.pellets) - 1e-4f);
        static float KillTime(string id, float range) { var d = WeaponCatalog.Get(id); return (ShotsToKill(d, range) - 1) * d.ShotInterval; }

        [Test] public void RiflesAndSmgsKillInFourWhereTheyShould() { foreach (var id in new[] { "carbine", "ak", "smg45", "smg9" }) Assert.AreEqual(4, ShotsToKill(WeaponCatalog.Get(id), 5), id); Assert.AreEqual(4, ShotsToKill(WeaponCatalog.Get("ak"), 50)); }
        [Test] public void SmgsWinCloseRiflesWinBeyond() { Assert.Less(KillTime("smg9", 8), KillTime("carbine", 8)); Assert.Less(KillTime("carbine", 25), KillTime("smg9", 25)); Assert.Less(KillTime("carbine", 25), KillTime("smg45", 25)); Assert.LessOrEqual(KillTime("ak", 52), KillTime("carbine", 52)); }
        [TestCase("longbow", 100), TestCase("warden", 50), TestCase("reaper", 100)]
        public void SnipersKillInOne(string id, float range)
        {
            var d = WeaponCatalog.Get(id); foreach (var z in new[] { HitZone.Head, HitZone.Neck, HitZone.Chest }) Assert.AreEqual(1, ShotsToKill(d, range, z), z.ToString());
            Assert.AreEqual(id == "reaper" ? 1 : 2, ShotsToKill(d, range, HitZone.Stomach)); Assert.AreEqual(2, ShotsToKill(d, range, HitZone.Leg)); Assert.That(d.adsInTime, Is.InRange(0.2f, 0.32f)); Assert.AreEqual(0, d.adsSpread);
        }
    }
}
