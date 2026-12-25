using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    public class BotAimTests
    {
        static BotAim Turn(float degrees, float fps, float seconds, out float peak)
        {
            var a = new BotAim(); a.Reset(0); a.NewTarget(); peak = 0; for (var t = 0f; t < seconds; t += 1f / fps) { a.Step(new Vector2(degrees, 0), 2.4f, 0.6f, 440f, 0f, 14f, 1f / fps); peak = Mathf.Max(peak, a.Angles.x); } return a;
        }
        [Test] public void SettlesOnTheTarget() { Assert.AreEqual(40f, Turn(40f, 60f, 1.5f, out _).Angles.x, 0.2f); }
        [Test] public void OvershootsLikeAHand() { Turn(40f, 120f, 1.5f, out var peak); Assert.That(peak, Is.InRange(41f, 50f)); }
        [Test] public void SameTurnAtAnyFrameRate([Values(30f, 60f, 144f, 240f)] float fps) { Assert.AreEqual(Turn(60f, 1000f, 0.25f, out _).Angles.x, Turn(60f, fps, 0.25f, out _).Angles.x, 5f); }
        [Test] public void NeverTurnsFasterThanItsLimit() { var a = new BotAim(); a.Reset(0); var last = 0f; for (var i = 0; i < 60; i++) { a.Step(new Vector2(170f, 0), 4f, 0.7f, 300f, 0f, 14f, 1f / 60f); Assert.LessOrEqual(Mathf.Abs(Mathf.DeltaAngle(last, a.Angles.x)), 5.05f); last = a.Angles.x; } }
        [Test] public void TurnsTheShortWayRound() { var a = new BotAim(); a.Reset(170f); a.Step(new Vector2(-170f, 0), 2.4f, 0.6f, 440f, 0f, 14f, 1f / 60f); Assert.Greater(a.Angles.x, 170f); }
        [Test] public void WanderHasTheAskedSize()
        {
            var a = new BotAim(); a.Reset(0); var sum = 0f; const int n = 60000; for (var i = 0; i < n; i++) { a.Step(Vector2.zero, 3f, 0.7f, 500f, 1.5f, 14f, 1f / 60f); sum += a.Wander.x * a.Wander.x; } Assert.AreEqual(1.5f, Mathf.Sqrt(sum / n), 0.12f);
        }
        [Test] public void MagnifyingSightsSteadyTheHandOnlyFarAway()
        {
            var gun = ScriptableObject.CreateInstance<WeaponDef>(); gun.adsZoom = 1.35f; Assert.AreEqual(1f, BotAim.Sight(gun, 1f, 40f)); gun.adsZoom = 3f; Assert.AreEqual(1f, BotAim.Sight(gun, 1f, 20f)); Assert.AreEqual(1f, BotAim.Sight(gun, 0.3f, 40f));
            Assert.That(BotAim.Sight(gun, 1f, 40f), Is.InRange(0.8f, 0.97f)); Assert.AreEqual(1f, BotAim.Sight(null, 1f, 40f)); Object.DestroyImmediate(gun);
        }
        /// <summary>Share of the time a hand with this error has its crosshair on a chest 35 m away.</summary>
        static float OnChest(float error)
        {
            var a = new BotAim(); a.Reset(0); var on = 0; const int n = 400000; for (var i = 0; i < n; i++) { a.Step(Vector2.zero, 2f, 0.6f, 400f, error, 14f, 1f / 60f); if (Mathf.Abs(a.Angles.x) < 0.39f && Mathf.Abs(a.Angles.y) < 0.8f) on++; } return on / (float)n;
        }
        [Test] public void AMagnifyingSightIsWorthAFewMoreHits() { Random.InitState(5); Assert.That(OnChest(1.2f * BotAim.Magnified) / OnChest(1.2f), Is.InRange(1.05f, 1.35f)); }
        [Test] public void AnglesAndDirectionsAgree() { var d = BotAim.ToDirection(new Vector2(35f, -12f)); var a = BotAim.ToAngles(d); Assert.AreEqual(35f, a.x, 0.01f); Assert.AreEqual(-12f, a.y, 0.01f); }
        [Test] public void AssetHoldsTheNumbersInTheCode()
        {
            var fresh = ScriptableObject.CreateInstance<BotTuning>(); var asset = Resources.Load<BotTuning>("BotTuning"); Assert.IsNotNull(asset);
            foreach (BotDifficulty d in System.Enum.GetValues(typeof(BotDifficulty))) Assert.AreEqual(JsonUtility.ToJson(fresh.For(d)), JsonUtility.ToJson(asset.For(d)), "run Hardscope/Bots/Build Assets after changing BotTuning.cs"); Object.DestroyImmediate(fresh);
        }
        [Test] public void DifficultiesGetHarder()
        {
            var t = ScriptableObject.CreateInstance<BotTuning>(); BotSkill last = null; foreach (BotDifficulty d in System.Enum.GetValues(typeof(BotDifficulty))) { var s = t.For(d); if (last != null) { Assert.Less(s.reaction, last.reaction); Assert.Less(s.aimError, last.aimError); Assert.Less(s.latency, last.latency); } last = s; }
            Assert.GreaterOrEqual(t.recruit.firstDamage, 0.35f); Assert.GreaterOrEqual(t.regular.firstDamage, 0.35f); Assert.GreaterOrEqual(t.veteran.firstDamage, 0.25f); Object.DestroyImmediate(t);
        }
    }
}
