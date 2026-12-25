using System.Collections;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Lets the director run for ten minutes while a tester walks and fights through the house, and lists what it did, when and where. Fails when it is too often, the same twice in a row, near the secret, in the middle of a fight, or costs health.
    ///   app.py play DreadNight .swarm/night --seconds 700 --fixed 30 -- -hsDread $PWD/.swarm/dread.bundle [-hsMinutes 10]
    /// </summary>
    public class DreadNight : DreadStage
    {
        public override IEnumerator Run(ScenarioRunner t)
        {
            T = t; yield return Quiet(); foreach (var (n, x, y, z, yaw) in Dressed) if (Pieces.Count > 0) Put(n, x, y, z, yaw); ZmKit.OpenEverything(M); M.Undead.Hold = false; ZmDread.Asleep = false; H.Fight = true; H.Power = 6f; foreach (var g in new[] { "carbine" }) H.GiveWeapon(WeaponCatalog.Get(g)); ZmBosses.Quiet = true;
            var minutes = float.Parse(ScenarioRunner.Arg("-hsMinutes", "10"), System.Globalization.CultureInfo.InvariantCulture); var from = Time.time; var stops = Ways.ToArray(); var at = 0; var pause = 0f; var quiet = 0f; var frames = 0; var shown = 0; var hurt = 0f; var health = H.Health; var busyBefore = false;
            while (Time.time < from + minutes * 60f)
            {
                if (!H.Walking && Time.time > pause) { pause = Time.time + Random.Range(1f, 4f); H.WalkTo(stops[at++ % stops.Length]); } if (Time.time % 20f < Time.deltaTime) H.RefillAmmo(true); if (D.Mind.Quiet(Time.time)) quiet += Time.deltaTime; frames++;
                if (D.Busy && !busyBefore) health = H.Health; if (busyBefore && !D.Busy) hurt += Mathf.Max(0f, M.Undead.Alive.Any(z => (z.transform.position - H.transform.position).sqrMagnitude < 9f) ? 0f : health - H.Health); busyBefore = D.Busy;
                if (D.Diary.Count > shown) { shown = D.Diary.Count; var e = D.Diary[^1]; T.Log($"{(e.Quietly ? "      (quietly)" : "")}{Clock(e.At - from)} round {e.Round,2} tension {e.Tension:0.00} {e.Kind,-13} in {M.HeroZone,-11} at ({e.Where.x:0.0}, {e.Where.y:0.0}, {e.Where.z:0.0}), {Vector3.Distance(e.Where, H.transform.position):0} m away"); } yield return null;
            }
            var d = D.Diary.Where(e => !e.Quietly).ToList(); var gaps = d.Zip(d.Skip(1), (a, b) => b.At - a.At).ToArray(); T.Log($"{d.Count} in {minutes:0} minutes, round {M.Round}, quiet {quiet / (minutes * 60f):P0} of the time, gaps {(gaps.Length > 0 ? $"{gaps.Min():0} to {gaps.Max():0} s, mean {gaps.Average():0}" : "none")}"); foreach (var g in d.GroupBy(e => e.Kind).OrderByDescending(g => g.Count())) T.Log($"  {g.Key}: {g.Count()}"); T.Log("  never: " + string.Join(", ", D.Kinds.Where(k => D.Diary.All(e => e.Kind != k))));
            T.Log($"  and {D.Diary.Count - d.Count} small changes behind his back"); T.Expect(d.Count >= minutes * 0.3f, "something happens at all"); T.Expect(d.Count <= minutes + 1, "at most one a minute"); T.Expect(gaps.All(g => g >= DreadMind.Least), "never closer than a minute"); T.Expect(d.Zip(d.Skip(1), (a, b) => a.Kind != b.Kind).All(x => x), "never the same twice in a row"); T.Expect(d.All(e => e.Tension <= DreadMind.QuietBelow + 0.01f), "never in a fight");
            var secret = MapMarker.Find(MarkerType.ZmQuest).Select(m => m.transform.position).ToArray(); T.Expect(d.All(e => e.Kind is "steps" or "lamps_behind" || secret.All(s => Vector3.Distance(s, e.Where) > 2.4f)), "never at a thing of the secret"); T.Expect(hurt < 0.5f, $"costs no health ({hurt:0.0})");
        }
        static string Clock(float s) => $"{(int)s / 60:00}:{(int)s % 60:00}";
        static readonly Vector3[] Ways = { new(0, 0, 0.5f), new(11, 0, 0.5f), new(19, 0, 6), new(19, 0, -8), new(10, 0, -5), new(0, 0, -6), new(-11, 0, 0.5f), new(-19, 0, -9), new(-19, 0, 6), new(-32, Low, 4.75f), new(-45, Low, 4), new(-44, Low, -2), new(-58, Low, -2), new(-45, Low, -7), new(-52, Deep, -6), new(-30, Deep, -6), new(0, Deep, 5), new(26, Deep, -4), new(45, Deep, -2), new(54, Low, 3), new(45, Low, 5), new(34, Low, 9), new(20, 0, 3), new(10, Up, 7), new(-12, Up, 0.5f), new(16, Up, 0.5f), new(17, Up, -6) };
        static readonly (string, float, float, float, float)[] Dressed = { ("PaintingTurns", 4.4f, 1.9f, -1.33f, 0), ("SheetBody", -20, 0, 0, 90), ("SheetBody", -18.8f, 0, 0, 90), ("ShadowPane", -53.82f, Low, -2, 90), ("CandleHeap", 3, 0, -9.4f, 0), ("BarrelFire", -5.2f, 0, 9.2f, 0), ("WallHands", 30, Deep, -5.42f, 0), ("DoorAjar", 57.8f, Low, -4, 270), ("ChairRocks", 9, Up, -9, 20), ("SheetStanding", -8, Up, 1.6f, 90), ("CoatsSwing", 44, Low, 8, 0), ("ChairTurns", -58, Low, -10, 0) };
    }
}
