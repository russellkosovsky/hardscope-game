using System.Linq;
using Hardscope.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What each gun does to the hand: limits, order between classes, agreement with the picture, and real presses by the synthetic hand.</summary>
    public class HandFeelTests
    {
        static readonly string[] Ids = { "longbow", "warden", "reaper", "carbine", "ak", "smg45", "smg9", "lmg", "spx", "sawnoff", "p9", "r357", "gl6", "inferno", "arc", "knife" };
        static WeaponDef Get(string id) => WeaponCatalog.Get(id);
        static float Gap(WeaponDef d) => Mathf.Max(d.ShotInterval, d.rechamberTime);
        static bool Held(WeaponDef d) => d.fireMode is FireMode.Auto or FireMode.Stream;

        [Test] public void StaysWithinWhatAHandCanTake([ValueSource(nameof(Ids))] string id, [Values] bool forged)
        {
            var d = Get(id); var f = d.Feel(forged); Assert.That(f.Weight, Is.InRange(0.7f, Gap(d) >= 0.3f && !Held(d) && d.weaponClass != WeaponClass.Sniper ? 1.5f : 1.2f)); Assert.That(f.Reset, Is.InRange(0.35f, 0.8f)); Assert.That(f.Kick, Is.InRange(0f, 1f)); Assert.That(f.Tail, Is.InRange(0f, 0.7f));
            if (Held(d)) Assert.Less(f.Weight * f.Reset, 0.63f, "force needed to keep firing"); if (d.fireMode == FireMode.Auto) Assert.LessOrEqual(d.hapticTail, d.ShotInterval, "tail runs into the next shot");
        }

        [Test] public void DataAndTableMatchTheSource()
        {
            foreach (var id in Ids) { var a = Get(id).Feel(); var b = WeaponTuning.Of(id).def.Feel(); Assert.AreEqual((b.Weight, b.Reset, b.Kick, b.Tail), (a.Weight, a.Reset, a.Kick, a.Tail), $"{id}: run Hardscope/Weapons/Write Data"); }
            Assert.AreEqual(WeaponTuning.HandTable(), System.IO.File.ReadAllText(WeaponTuning.HandTablePath));
        }

        [Test] public void ForgeIsMoreNeverLess() { foreach (var id in Ids) { var d = Get(id); var a = d.Feel(); var b = d.Feel(true); Assert.GreaterOrEqual(b.Weight, a.Weight, id); Assert.GreaterOrEqual(b.Kick, a.Kick, id); Assert.GreaterOrEqual(b.Tail, a.Tail, id); } }

        [Test] public void ClassesPullInOrder()
        {
            float W(string id) => Get(id).triggerWeight; float R(string id) => Get(id).triggerReset;
            foreach (var bolt in new[] { "longbow", "warden" }) { Assert.LessOrEqual(W(bolt), 0.8f, bolt); foreach (var o in Ids.Where(x => x is not ("longbow" or "warden" or "knife"))) Assert.Less(W(bolt), W(o), $"{bolt} against {o}"); }
            foreach (var smg in new[] { "smg45", "smg9" }) { Assert.Less(W(smg), W("p9")); Assert.Less(W(smg), W("carbine")); Assert.Greater(R(smg), R("carbine")); }
            Assert.AreEqual(1f, W("p9"), 0.05f); Assert.Less(W("carbine"), W("ak")); Assert.Less(W("ak"), W("lmg")); Assert.Less(W("lmg"), W("sawnoff")); Assert.Less(W("sawnoff"), W("spx")); Assert.AreEqual(Ids.Max(W), W("r357"));
        }

        [Test] public void ClassesHitInOrder()
        {
            var order = new[] { "inferno", "smg9", "smg45", "carbine", "p9", "ak", "lmg", "warden", "longbow", "spx", "sawnoff" }; for (var i = 1; i < order.Length; i++) Assert.Greater(Get(order[i]).hapticKick, Get(order[i - 1]).hapticKick, $"{order[i]} over {order[i - 1]}");
            Assert.AreEqual(Get("sawnoff").hapticKick, Ids.Max(i => Get(i).hapticKick)); Assert.AreEqual("arc", Ids.OrderByDescending(i => Get(i).hapticTail).First()); // the lightning gun is the one that lingers
        }

        [Test] public void HandAndEyeAgree()
        {
            foreach (var a in Ids) foreach (var b in Ids) { if (a == "knife" || b == "knife") continue; var x = Get(a); var y = Get(b); if (WeaponTuning.Picture(x) > WeaponTuning.Picture(y) + 0.03f) Assert.Greater(x.hapticKick, y.hapticKick - 0.001f, $"{a} looks bigger than {b}"); }
        }

        /// <summary>Aiming, the player module moves the gun back by 0.75 of its kick and lets 18 % of the clip's own travel through. All of it at once must still leave the sight in front of the eye.</summary>
        [Test] public void NoKickPushesTheSightIntoTheEye([ValueSource(nameof(Ids))] string id)
        {
            var d = Get(id); if (d.scopeOverlay || d.weaponClass == WeaponClass.Melee) return; var go = Object.Instantiate(d.viewmodelPrefab);
            try
            {
                var r = go.GetComponent<ViewmodelRig>(); go.transform.SetPositionAndRotation(r.adsPosition, Quaternion.Euler(r.adsEuler)); r.TryGet(VmAction.Idle, out var idle); idle.clip.SampleAnimation(r.animator.gameObject, 0); var rest = r.sight.position.z; var back = 0f;
                r.TryGet(VmAction.Fire, out var fire); for (var t = 0f; t < 0.15f; t += 1 / 120f) { fire.clip.SampleAnimation(r.animator.gameObject, t); back = Mathf.Max(back, rest - r.sight.position.z); }
                var near = rest - 0.75f * d.gunKick.x - 0.18f * back; TestContext.Out.WriteLine($"{id}: {rest * 100:0.0} cm at rest, {near * 100:0.0} cm at the worst"); Assert.Greater(near, 0.08f);
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---------------------------------------------------------------- a real press

        /// <summary>The trackpad's own trigger with this gun's weight and reset on top of a player's firmness.</summary>
        static Bench Hold(WeaponDef d, int firmness, bool forged, out int finger)
        {
            var b = new Bench(1, h => h.ClickAt = 400) { Fps = 240 }; var t = b.Aim.Trigger; var f = d.Feel(forged); t.Firmness = firmness; t.GunWeight = f.Weight; t.GunReset = f.Reset;
            finger = b.Hand.Land(new Vector2(78, 55)); b.Run(0.4); return b;
        }
        static float PointOf(string id, int firmness = 2, bool forged = false) => Hold(Get(id), firmness, forged, out _).Aim.Trigger.FirePoint;

        /// <summary>People tell two forces apart from about 7 to 10 percent. Kinds of gun are at least that far apart at the real trigger.</summary>
        [Test] public void TheSpreadCanBeFelt()
        {
            var kinds = new[] { new[] { "warden", "longbow" }, new[] { "smg9", "smg45" }, new[] { "p9", "carbine" }, new[] { "ak", "lmg", "reaper" }, new[] { "sawnoff", "spx" }, new[] { "r357" } }; var points = kinds.Select(k => k.Average(id => PointOf(id))).ToArray();
            for (var i = 0; i < kinds.Length; i++) TestContext.Out.WriteLine($"{string.Join(", ", kinds[i]),-20} fires at {points[i]:0.0} above rest{(i > 0 ? $", {(points[i] / points[i - 1] - 1) * 100:0} % more" : "")}");
            for (var i = 1; i < kinds.Length; i++) Assert.Greater(points[i], points[i - 1] * 1.08f, string.Join(", ", kinds[i])); Assert.Greater(PointOf("r357"), PointOf("warden") * 1.75f);
        }

        /// <summary>The player's own firmness never turns the order around, whatever limits the trigger puts on top.</summary>
        [Test] public void OrderHoldsAtEveryFirmness([Values(0, 1, 2, 3)] int firmness)
        {
            var last = 0f; foreach (var id in new[] { "warden", "longbow", "smg9", "smg45", "p9", "ak", "lmg", "sawnoff", "spx", "r357" }) { var now = PointOf(id, firmness); Assert.GreaterOrEqual(now, last - 0.01f, id); Assert.GreaterOrEqual(PointOf(id, firmness, true), now - 0.01f, id + " forged"); last = now; }
        }

        static double PressDelay(WeaponDef d, int firmness = 2, bool forged = false) { var b = Hold(d, firmness, forged, out var f); var t = b.Now; b.Hand.Press(f); while (b.Shots == 0 && b.Now - t < 1) b.Frame(); return (b.Now - t) * 1000; }

        [Test] public void EveryGunFiresOnAnOrdinaryPress([ValueSource(nameof(Ids))] string id, [Values] bool forged) => Assert.Less(PressDelay(Get(id), 2, forged), 60);

        [Test] public void TimeFromRestToPressPoint()
        {
            foreach (var id in Ids.OrderBy(i => Get(i).triggerWeight)) TestContext.Out.WriteLine($"{id,-8} light {PressDelay(Get(id), 0):0} ms, medium {PressDelay(Get(id), 1):0} ms, standard {PressDelay(Get(id)):0} ms, firm {PressDelay(Get(id), 3):0} ms, forged {PressDelay(Get(id), 2, true):0} ms");
            var normal = ScriptableObject.CreateInstance<WeaponDef>(); normal.triggerWeight = 1; normal.triggerReset = 0.55f; for (var firmness = 0; firmness < 4; firmness++) { var before = PressDelay(normal, firmness); foreach (var id in new[] { "longbow", "warden" }) Assert.LessOrEqual(PressDelay(Get(id), firmness), before, $"{id} must not be slower than an ordinary trigger, firmness {firmness}"); } Assert.Greater(PressDelay(Get("r357")), PressDelay(Get("warden"))); Object.DestroyImmediate(normal);
        }

        [Test] public void FastTapsAllCount([Values("p9", "arc", "sawnoff")] string id) { var b = Hold(Get(id), 2, false, out var f); b.Hand.PressTime = 0.045f; for (var i = 0; i < 10; i++) { b.Hand.Press(f, 110); b.Run(0.08); b.Hand.Release(18, 0.045f); b.Run(0.08); } Assert.AreEqual(10, b.Shots); }

        [Test] public void HoldingFireForgivesATiringHand([Values("carbine", "ak", "smg45", "smg9", "lmg", "inferno")] string id)
        {
            var b = Hold(Get(id), 2, true, out var f); b.Hand.Press(f, 80); b.Run(0.3); Assert.IsTrue(b.Aim.FireHeld); b.Hand.Release(48, 2.5f); var broke = false; b.Run(3.5, () => broke |= !b.Aim.FireHeld); Assert.IsFalse(broke);
        }
    }
}
