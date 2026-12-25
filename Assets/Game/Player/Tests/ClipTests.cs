using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>The clips as the player sees them: the real rigs, played by ClipPlayer at 60 pictures a second.</summary>
    public class ClipTests
    {
        static readonly string[] Ids = { "carbine", "ak", "smg45", "smg9", "longbow", "warden", "reaper", "spx", "sawnoff", "lmg", "p9", "r357", "gl6", "inferno", "arc", "knife" };
        const float Picture = 1 / 60f;

        static void With(WeaponDef d, Action<ViewmodelRig, ClipPlayer, Func<string, Transform>> what)
        {
            var go = Object.Instantiate(d.viewmodelPrefab); ClipPlayer clips = null;
            try { var rig = go.GetComponent<ViewmodelRig>(); var all = rig.animator.GetComponentsInChildren<Transform>(); clips = new ClipPlayer(rig); what(rig, clips, n => all.First(t => t.name == n)); }
            finally { clips?.Dispose(); Object.DestroyImmediate(go); }
        }

        /// <summary>It used to come up once more before it was gone, because every clip headed home 0.1 s before its end.</summary>
        [TestCaseSource(nameof(Ids))]
        public void AGunThatIsPutAwayStaysAway(string id)
        {
            var d = WeaponCatalog.Get(id);
            With(d, (rig, clips, bone) =>
            {
                clips.Evaluate(0f); var from = rig.muzzle.position; float most = 0, back = 0; clips.Play(VmAction.Holster, d.holsterTime);
                for (var t = 0f; t < d.holsterTime + 0.2f; t += Picture) { clips.Evaluate(Picture); var far = Vector3.Distance(rig.muzzle.position, from); most = Mathf.Max(most, far); if (most > 0.03f) back = Mathf.Max(back, most - far); }
                TestContext.Out.WriteLine($"{id}: the muzzle goes {most * 100:0} cm away, comes back by {back * 1000:0} mm"); Assert.Less(back, 0.01f); Assert.Greater(most, 0.08f);
            });
        }

        /// <summary>The arm that throws: up with the grenade, back, there it waits as long as the key is held, and forward. It used to sink before the throw and to leave the picture for one frame in every six.</summary>
        [Test]
        public void TheThrowingArmWaitsAndDoesNotJump()
        {
            const float pin = 0.32f, wait = 0.6f, toss = 0.42f, release = 0.1f;
            With(WeaponCatalog.Get(LethalType.Frag), (rig, clips, bone) =>
            {
                var hand = bone("L_wrist"); var hold = rig.weaponRoot; float fetch = 0, still = 0, thrown = 0, slip = 0; clips.Play(VmAction.ThrowStart, pin, 0f); clips.Evaluate(0f); var at = hand.position; var grip = Vector3.Distance(at, hold.position); var let = false;
                for (var n = 1; n * Picture < pin + wait + toss; n++)
                {
                    var t = n * Picture; if (!let && t >= pin + wait) { let = true; clips.Play(VmAction.ThrowEnd, toss, 0f); } clips.Evaluate(Picture); var step = Vector3.Distance(at, hand.position); at = hand.position; slip = Mathf.Max(slip, Mathf.Abs(Vector3.Distance(at, hold.position) - grip));
                    if (t < pin + Picture) fetch = Mathf.Max(fetch, step); else if (!let) still = Mathf.Max(still, step); else if (t < pin + wait + release) thrown = Mathf.Max(thrown, step);
                }
                TestContext.Out.WriteLine($"most in one picture: fetching {fetch * 1000:0} mm, waiting {still * 1000:0.0}, throwing {thrown * 1000:0}; the grenade slips {slip * 1000:0.0} mm in the hand");
                Assert.Less(fetch, 0.045f); Assert.Less(still, 0.002f); Assert.Less(thrown, 0.1f); Assert.Less(slip, 0.002f);
            });
        }

        /// <summary>An open slide stays open until the new magazine is in.</summary>
        [TestCase("p9"), TestCase("arc")]
        public void TheSlideGoesHomeAfterTheMagazine(string id)
        {
            With(WeaponCatalog.Get(id), (rig, _, bone) =>
            {
                var gun = bone("gun_base"); var slide = bone("gun_slide"); var magazine = bone("gun_clip"); Vector3 At(Transform t) => gun.InverseTransformPoint(t.position); rig.TryGet(VmAction.Idle, out var idle); idle.clip.SampleAnimation(rig.animator.gameObject, 0); var shut = At(slide); var seat = At(magazine);
                foreach (var a in new[] { VmAction.Reload, VmAction.ReloadEmpty })
                {
                    rig.TryGet(a, out var c); var open = 0f; var home = -1f; var seated = -1f;
                    for (var t = 0f; t <= c.clip.length; t += 1 / 240f) { c.clip.SampleAnimation(rig.animator.gameObject, t); var back = Vector3.Distance(At(slide), shut); if (Vector3.Distance(At(magazine), seat) > 0.002f) seated = t; if (back < open - 0.005f && home < 0f) home = t; open = Mathf.Max(open, back); }
                    TestContext.Out.WriteLine($"{id} {a}: slide open {open * 1000:0} mm, magazine in at {seated:0.00} s, slide home at {home:0.00} s"); if (home >= 0f) Assert.Greater(home, seated + 0.1f, a.ToString());
                }
            });
        }

        /// <summary>The blow lands 0.12 s after the key: then the fist is out in front.</summary>
        [TestCase(VmAction.Fire), TestCase(VmAction.Melee)]
        public void TheKnifeIsOutInFrontWhenItHits(VmAction blow)
        {
            With(WeaponCatalog.Get("knife"), (rig, clips, bone) =>
            {
                var fist = bone("R_wrist"); clips.Evaluate(0f); var rest = fist.position; clips.Play(blow, 0.52f, 0.03f); for (var t = 0f; t < 0.12f; t += Picture) clips.Evaluate(Picture); var p = fist.position;
                TestContext.Out.WriteLine($"{blow}: {(p.z - rest.z) * 100:0} cm further out, {p.x * 100:0} cm beside and {p.y * 100:0} cm above the middle"); Assert.Greater(p.z - rest.z, 0.08f); Assert.Less(Mathf.Abs(p.x), 0.15f); Assert.Less(Mathf.Abs(p.y), 0.12f);
            });
        }
    }
}
