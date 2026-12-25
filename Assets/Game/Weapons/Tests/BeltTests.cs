using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = NUnit.Framework.Is;

namespace Hardscope
{
    /// <summary>The belt of the HMG-60 as the player sees it run, end and come back, and the order of work in the Warden's reload.</summary>
    public class BeltTests
    {
        const float Picture = 1 / 60f;
        GameObject _go; ViewmodelRig _rig; AmmoBelt _belt; Transform[] _rounds; VmClip _idle;

        [SetUp] public void Take()
        {
            _go = Object.Instantiate(WeaponCatalog.Get("lmg").viewmodelPrefab); _rig = _go.GetComponent<ViewmodelRig>(); _rig.TryGet(VmAction.Idle, out _idle); Pose(_idle, 0f); _belt = AmmoBelt.Of(_rig);
            _rounds = Enumerable.Range(0, 10).Select(k => Bone("gun_bullet" + k)).ToArray();
        }
        [TearDown] public void Away() => Object.DestroyImmediate(_go);

        Transform Bone(string n) => _rig.animator.GetComponentsInChildren<Transform>().First(t => t.name == n);
        void Pose(VmClip c, float t) => c.clip.SampleAnimation(_rig.animator.gameObject, t);
        void Tick(int left = 99, float dt = Picture) { Pose(_idle, 0f); _belt.Tick(dt, left, 99, false); }
        bool There(Transform t) => t.localScale.x > 0.5f;

        [Test] public void OnlyTheMachineGunHasOne() { foreach (var d in WeaponCatalog.Instance.weapons) { var g = Object.Instantiate(d.viewmodelPrefab); try { Assert.AreEqual(d.id == "lmg", AmmoBelt.Of(g.GetComponent<ViewmodelRig>()) != null, d.id); } finally { Object.DestroyImmediate(g); } } }

        [TestCase(0.1f, 60), TestCase(0.075f, 60), TestCase(0.1f, 120), TestCase(0.1f, 30)]
        public void EveryShotDrawsItOnByOneRound(float interval, int pictures)
        {
            // Never still from one picture to the next, never half a round or more: it would seem to stand still or run backwards.
            float time = 0f, next = 0f, least = 9f, most = 0f, before = 0f; var shots = 0; var places = _rounds.Select(t => t.localPosition).ToArray(); var stillest = 9f;
            while (shots < 40 || time < next)
            {
                if (time >= next - 1e-4f && shots < 40) { next += interval; shots++; _belt.Shot(interval); }
                Tick(dt: 1f / pictures); time += 1f / pictures; var step = _belt.Fed - before; before = _belt.Fed; if (shots > 1) { least = Mathf.Min(least, step); most = Mathf.Max(most, step); }
                var moved = _rounds.Select((t, k) => (t.localPosition - places[k]).magnitude * 1000f).Where(d => d < 30f).Max(); if (shots > 1) stillest = Mathf.Min(stillest, moved); places = _rounds.Select(t => t.localPosition).ToArray();
            }
            TestContext.Out.WriteLine($"{60f / interval:0} rounds a minute, {pictures} pictures a second: {least:0.00} to {most:0.00} rounds from picture to picture, some round moves at least {stillest:0.0} mm");
            Assert.Greater(least, 0.02f); Assert.Less(most, 0.5f); Assert.Greater(stillest, 0.5f); for (var i = 0; i < 60; i++) Tick(); Assert.AreEqual(40f, _belt.Fed, 0.001f);
        }

        [Test] public void ItEndsWithTheLastRound()
        {
            for (var left = 14; left >= 0; left--) { Tick(left); Assert.AreEqual(Mathf.Min(left, 10), _rounds.Count(There), $"{left} rounds left"); if (left > 0) { _belt.Shot(0.1f); for (var i = 0; i < 12; i++) Tick(left - 1); } }
        }

        [Test] public void ItHangsTogetherWhateverTheGunDoes()
        {
            Random.InitState(3); var spin = Vector3.zero; float near = 9f, far = 0f, off = 0f; var rest = _rounds.Select(t => t.localPosition).ToArray(); var pitch = (rest[5] - rest[4]).magnitude;
            for (var i = 0; i < 600; i++)
            {
                if (i % 6 == 0 && i % 150 < 90) _belt.Shot(0.1f); spin = Vector3.Lerp(spin, Random.insideUnitSphere * 40f, 0.2f); _go.transform.SetPositionAndRotation(Random.insideUnitSphere * 0.03f + new Vector3(i * 0.08f, 0f, 0f), Quaternion.Euler(spin)); Tick();
                foreach (var a in _rounds) { var gap = _rounds.Where(b => b != a).Min(b => (b.localPosition - a.localPosition).magnitude) / pitch; near = Mathf.Min(near, gap); far = Mathf.Max(far, gap); }
                foreach (var a in _rounds) off = Mathf.Max(off, rest.Min(p => (p - a.localPosition).magnitude) / pitch);
            }
            TestContext.Out.WriteLine($"distance to the next round {near:0.00} to {far:0.00} of a round, at most {off:0.00} off its line"); Assert.Greater(near, 0.6f); Assert.Less(far, 1.35f); Assert.Less(off, 2.2f);
        }

        [Test] public void RunningItCostsNoMemory() { _belt.Shot(0.1f); Tick(); Assert.That(() => { _belt.Shot(0.1f); _belt.Tick(Picture, 50, 99, false); }, Is.Not.AllocatingGCMemory()); }

        [TestCase(VmAction.Reload), TestCase(VmAction.ReloadEmpty)]
        public void TheOldBoxTurnsIntoTheNewOneOutOfThePicture(VmAction action)
        {
            _rig.TryGet(action, out var c); var at = c.moments.First(m => m.name == "belt").time; Tick(3); Pose(c, at); var hand = new Vector3(0.09f, -0.13f, 0.26f); var q = Quaternion.Euler(-7, 5, -15); _go.transform.SetPositionAndRotation(hand + q * (_rig.hipPosition + new Vector3(-0.045f, 0.05f, 0.015f) - hand), q * Quaternion.Euler(_rig.hipEuler));
            _belt.Tick(Picture, 3, 99, true); Assert.AreEqual(3, _rounds.Count(There), "the old belt"); foreach (var r in _rounds.Where(There)) { var p = r.position; Assert.Less(p.y / (p.z * Mathf.Tan(_rig.modelFov * 0.5f * Mathf.Deg2Rad)), -1f, r.name + " is seen when it changes"); }
            _belt.Renew(); Pose(c, at); _belt.Tick(Picture, 3, 99, true); Assert.AreEqual(10, _rounds.Count(There), "the new belt"); Tick(3); Assert.AreEqual(3, _rounds.Count(There), "broken off: what is really in the gun");
        }

        [TestCase(VmAction.Reload), TestCase(VmAction.ReloadEmpty)]
        public void TheWardenIsReloadedStepByStep(VmAction action)
        {
            var d = WeaponCatalog.Get("warden"); var go = Object.Instantiate(d.viewmodelPrefab);
            try
            {
                var r = go.GetComponent<ViewmodelRig>(); r.TryGet(action, out var c); var order = new[] { "boltup", "boltback", "magout", "magin", "tap", "bolthome", "boltdown" }; CollectionAssert.AreEqual(order, c.moments.Select(m => m.name).ToArray());
                for (var i = 1; i < order.Length; i++) Assert.Greater(c.moments[i].time - c.moments[i - 1].time, 0.08f, $"{order[i]} right after {order[i - 1]}");
                Transform Part(string n) => r.animator.GetComponentsInChildren<Transform>().First(t => t.name == n); Transform gun = Part("gun_base"), bolt = Part("gun_boltrear"), magazine = Part("gun_clip"); Vector3 At(Transform t, float time) { c.clip.SampleAnimation(r.animator.gameObject, time); return gun.InverseTransformPoint(t.position); }
                var home = At(bolt, 0f); var seat = At(magazine, 0f); float When(string n) => c.moments.First(m => m.name == n).time;
                for (var t = When("boltback") + 0.06f; t < When("bolthome") - 0.12f; t += 0.05f) Assert.Greater((At(bolt, t) - home).magnitude, 0.08f, $"the bolt is open at {t:0.00}"); Assert.Less((At(bolt, When("boltdown") + 0.05f) - home).magnitude, 0.002f);
                Assert.That((At(magazine, When("tap") - 0.05f) - seat).magnitude, Is.InRange(0.002f, 0.006f), "not quite home before the tap"); Assert.Less((At(magazine, When("tap") + 0.05f) - seat).magnitude, 0.001f); Assert.AreEqual(action == VmAction.Reload ? d.reloadTime : d.reloadEmptyTime, c.clip.length, 0.05f, "made for its time in the game");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
