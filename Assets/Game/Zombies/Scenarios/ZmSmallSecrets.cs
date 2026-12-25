using System.Collections;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The three small secrets of the White House from the first touch to the reward, by the real player's hands: Good Boy, The Last Dance, the eyes in the paintings. -hsOnly boy,dance,eyes; -hsShots 1: pictures; -hsWalk 1: every way on foot, with the horde about.</summary>
    public class ZmSmallSecrets : SecretRun
    {
        bool _shots;
        IEnumerator Shot(string name, Vector3 at) { if (_shots && !Walks) yield return Look(name, at); }
        IEnumerator Shot(string name, Vector3 from, Vector3 at) { if (_shots && !Walks) yield return Look(name, from, at); }
        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return Begin(t); if (!Me) yield break; _shots = ScenarioRunner.Arg("-hsShots", "0") == "1"; var only = ScenarioRunner.Arg("-hsOnly", "boy,dance,eyes"); T.Expect(S.Small.Count == 3, $"three small secrets are in the house ({S.Small.Count})"); M.TurnPowerOn(); foreach (var g in M.Gates.ToList()) g.Open(Me.transform.position); yield return Wait(1f);
            if (only.Contains("boy")) yield return Boy(); if (only.Contains("dance")) yield return Dance(); if (only.Contains("eyes")) yield return Eyes(); T.Expect(S.State.DoneCount == 0, "the large secret has not moved");
        }

        IEnumerator Boy()
        {
            var p = S.Little<GoodBoySecret>(); if (p == null) yield break; yield return Shot("boy_0_kennel", p.Kennel.Point(0.9f, 0, 3.6f), p.Kennel.Point(0, 0.5f, 0.6f)); yield return Until(() => p.KennelSpot.Prompt(Me) == "He will not come out", 1f, "with empty hands the kennel says: " + p.KennelSpot.Prompt(Me));
            yield return Shot("boy_1_collar", p.CollarSpot.Middle + p.CollarSpot.transform.parent.forward * 1.4f, p.CollarSpot.Middle); yield return Use(p.CollarSpot, "the collar", () => p.Collar, says: "Take the collar"); yield return Shot("boy_2_bowl", p.BowlSpot.Middle + p.BowlSpot.transform.parent.forward * 1.5f, p.BowlSpot.Middle); yield return Use(p.BowlSpot, "the bowl", () => p.Bowl, says: "Take the bowl"); var points = M.Points;
            yield return Use(p.KennelSpot, "both at the kennel, and he comes", () => p.Boy); T.Expect(p.Found && M.Points >= points + SmallSecret.Points, $"it pays ({points} to {M.Points})"); if (!p.Boy) yield break; var boy = p.Boy; yield return Wait(0.7f); yield return Shot("boy_3_comes", boy.BodyCenter);
            // He follows: to another room, and does not stand in the way.
            yield return Go(p.Kennel.Point(1f, 0, 9f), p.Kennel.At, 40f); yield return Until(() => p.Boy && Vector3.Distance(p.Boy.transform.position, Me.transform.position) < 4f, 8f, "he comes along"); yield return Shot("boy_4_sits", boy.BodyCenter);
            // Whoever comes near the hero is bitten, and eagles, lantern and round count them like any other. First he stands and does nothing, then he walks about as people do: the dog alone has to do it both times.
            if (!Walks) foreach (var moves in new[] { false, true })
            {
                Hands.Calm = true; var kills = boy.Kills; var bites = boy.Bites; for (var i = 0; i < 4; i++) { Dead(Me.transform.position + Quaternion.Euler(0, i * 90f, 0) * Vector3.forward * 5f, 400f); yield return Wait(0.2f); } var began = Time.time; var end = began + 25f; var shot = moves; var home = Me.transform.position; var lap = 0f;
                while (Time.time < end && M.Undead.Alive.Any(z => Wanted.Contains(z) && z.IsAlive)) { if (!shot && boy.Bites > bites) { shot = true; yield return Shot("boy_5_bites", boy.BodyCenter); } if (moves && Time.time > lap) { lap = Time.time + 2.2f; Hands.Errand = QuestBoss.Reachable(M, home + Quaternion.Euler(0, Time.time * 60f, 0) * Vector3.forward * 5f); Hands.LookAt = home + Vector3.up; } Sweep(); yield return null; }
                T.Expect(boy.Kills - kills >= 3, $"he brings three of four down by himself while the hero {(moves ? "walks about" : "stands")} ({boy.Kills - kills} dead, {boy.Bites - bites} bites, {Time.time - began:0} s)"); Hands.Errand = null; Hands.Calm = false; foreach (var z in Wanted.ToList()) if (z && z.IsAlive) Kill(z); Wanted.Clear();
            }
            else { M.Undead.Hold = false; var end = Time.time + 90f; while (Time.time < end && boy.Kills < 3) yield return null; T.Expect(boy.Kills >= 3, $"among the horde he brings some down ({boy.Kills} dead, {boy.Bites} bites, {Time.time - end + 90f:0} s)"); }
            yield return Until(() => boy.Finds > 0, 35f, "he digs something out"); yield return Wait(0.4f); yield return Shot("boy_6_finds", boy.transform.position + boy.transform.forward * 0.8f);
            // Down the stairs, over a drop, to the far end of the house: he is there again.
            var far = S.Mark("clock_east"); yield return Go(far.Point(0, 0, 2f), far.Point(0, 1f, 0), 120f); yield return Until(() => p.Boy && Vector3.Distance(p.Boy.transform.position, Me.transform.position) < 6f, 45f, "left behind he finds the hero again"); var from = M.Round; yield return To(from + GoodBoySecret.Stays); T.Expect(!p.Boy || p.Boy.Leaving, "after five rounds he goes home"); yield return Until(() => !p.Boy, 70f, "and is gone"); T.Expect(p.KennelSpot.Prompt(Me) == "He is asleep", "he sleeps");
            yield return To(from + GoodBoySecret.Stays + GoodBoySecret.Sleeps); yield return Wait(0.5f); if (M.Round < from + 8) T.Log($"round {M.Round}"); yield return Use(p.KennelSpot, "called again he comes", () => p.Boy, says: "Call him"); if (p.Boy) p.Boy.GoHome(); yield return Wait(1f);
        }

        IEnumerator Dance()
        {
            var p = S.Little<WaltzSecret>(); if (p == null) yield break; var i = 0;
            foreach (var b in p.Boxes)
            {
                i++; yield return Go(b.At.Point(0.3f, 0, 3.5f), b.At.At, 120f); yield return Wait(0.5f); T.Expect(b.Voice != null, $"box {i} is heard before it is seen"); yield return Shot($"dance_{i}", b.At.Point(0.4f, 0, 1.5f), b.At.Point(0, 0.08f, 0.08f)); if (i == 3 && !Walks) { Me.Teleport(QuestBoss.Reachable(M, b.At.Point(0, 0, 1.2f)), 0f); }
                yield return Use(b.Spot, $"box {i} is wound", () => b.Wound, 15f, false, says: "Wind it up"); if (i == 1) { yield return Wait(1f); yield return Shot("dance_1_open", b.At.Point(0, 0.1f, 0.08f)); }
            }
            if (Walks)
            {
                // Where he stands, with whoever the round sends.
                T.Expect(p.Found, "all three: found"); M.Undead.Hold = false; yield return Until(() => p.Dancing, 4f, "the waltz begins"); var most = 0; var lost = 0f; var had = Me.Health; while (p.Dancing && M.Phase == MatchPhase.Playing) { most = Mathf.Max(most, p.Dancers); lost = Mathf.Max(lost, had - Me.Health); yield return null; } T.Log($"danced: {most}, hurt meanwhile {lost:0}"); T.Expect(most >= Mathf.Min(1, M.Undead.Alive.Count), "whoever is about dances"); yield break;
            }
            T.Expect(p.Found, "all three: found"); var open = QuestBoss.Reachable(M, S.Mark("fountain").Point(0, 0, -11f)); Me.Teleport(open, 0f); for (var k = 0; k < 9; k++) Dead(open + Quaternion.Euler(0, -50f + k * 12f, 0) * Me.transform.forward * (3.5f + k % 3), 1000f); var health = 0f; var hurt = 0f; Hands.Calm = true;
            yield return Until(() => p.Dancing, 4f, "the waltz begins"); yield return Wait(1.5f); T.Expect(p.Dancers >= 6, $"the dead dance ({p.Dancers} of {M.Undead.Alive.Count})"); Me.Invulnerable = false; Me.Heal(999f); yield return null; health = Me.Health; var turned = Wanted.Where(z => z && z.IsAlive).ToDictionary(z => z, z => z.transform.forward); yield return Shot("dance_4_waltz", open + Me.transform.forward * 5f + Vector3.up); yield return Wait(1f); var n = turned.Count(k => Vector3.Angle(k.Key.transform.forward, k.Value) > 20f); T.Expect(n >= 6, $"and turn ({n} of {turned.Count})"); var one = Wanted.First(z => z && z.IsAlive); Kill(one, 100f); while (p.Dancing && M.Phase == MatchPhase.Playing) { hurt = Mathf.Max(hurt, health - Me.Health); Sweep(); yield return null; } T.Expect(hurt <= 0f, $"nobody is hurt meanwhile ({hurt:0})"); Me.Invulnerable = true;
            yield return Wait(2.5f); T.Expect(Wanted.Any(z => z && z.IsAlive && z.State is ZombieActor.Mind.Hunting or ZombieActor.Mind.Attacking), "then they hunt again"); foreach (var z in Wanted.ToList()) if (z && z.IsAlive) Kill(z); Wanted.Clear(); Hands.Calm = false; foreach (var b in p.Boxes) T.Expect(string.IsNullOrEmpty(b.Spot.Prompt(Me)), "once a night");
        }

        /// <summary>What a bullet from his eye to this one hits first.</summary>
        string Between(QuestEye e) => Physics.Linecast(Me.EyePosition, e.transform.position, out var h, Layers.BulletMask, QueryTriggerInteraction.Ignore) ? $"{h.collider.name} of {(h.collider.transform.parent ? h.collider.transform.parent.name : "nothing")}, {h.distance:0.0} m" : "nothing";
        int Shots { get { if (!_counts) { _counts = true; GameEvents.ShotFired += s => { if (s.Shooter == Me) _fired++; }; } return _fired; } } int _fired; bool _counts;

        IEnumerator Eyes()
        {
            var p = S.Little<EyesSecret>(); if (p == null) yield break; var clicks = Hands.Clicks; Hands.Clicks = 2.5f; Hands.Hold = "p9"; yield return Wait(1f);
            for (var i = 0; i < EyesSecret.Pictures; i++)
            {
                var a = p.Eyes[i * 2]; var b = p.Eyes[i * 2 + 1]; if (!a || !b) { T.Fail($"picture {i + 1} has no eyes"); continue; } var at = S.Mark("eyes_" + (i + 1)); var mid = (a.transform.position + b.transform.position) / 2f; if (Walks) { yield return Breathe(); yield return Go(at.Point(0.4f, 0, 2.8f), mid, 120f); } else yield return Look($"eyes_{i + 1}", at.Point(1.6f, 0, 3.2f), mid + Vector3.up * 0.9f + at.Turn * Vector3.right * -0.6f); var seen = a.Looks; T.Expect(!a.Shy && seen.magnitude > 0.05f, $"picture {i + 1} watches him ({seen:0.00})");
                Hands.LookAt = mid; Hands.Errand = Me.transform.position; yield return Until(() => a.Shy || b.Shy, 2f, "and looks away when he aims"); if (_shots && !Walks && i == 0) yield return Look("eyes_shy", mid);
                Hands.Errand = null; Hands.Calm = true; foreach (var e in new[] { a, b }) { var fired = Shots; var end = Time.time + 14f; Hands.Mark = e.transform.position; while (e.IsAlive && Time.time < end) { Sweep(); yield return null; } Hands.Mark = null; T.Expect(!e.IsAlive, $"an eye of picture {i + 1} is shot out ({14f - end + Time.time:0.0} s, {Shots - fired} shots, he at {Me.transform.position:0.0}{(e.IsAlive ? ", in the way: " + Between(e) : "")})"); } if (Walks) Hands.Calm = false; yield return Shot($"eyes_{i + 1}_out", mid);
            }
            Hands.Clicks = clicks; Hands.Hold = null; T.Expect(p.Open, "ten eyes: the sixth picture opens"); if (!p.Open) yield break; var q = p.Prize; yield return Go(q.Point(0.5f, 0, 2.2f), q.At, 120f); yield return Wait(2f); yield return Shot("eyes_prize", q.Point(0.4f, 0, 1.9f), q.Point(0, 1.3f, 0)); var before = M.Perks.Count; yield return Use(p.Spot, "drinks what stands there", () => string.IsNullOrEmpty(p.Spot.Prompt(Me)), says: "Drink it"); yield return Wait(0.8f); if (_shots && !Walks) { T.AtFrameEnd(() => T.Shot("eyes_drink")); yield return null; } yield return Until(() => M.Perks.Count == before + 1, 6f, "a free tonic");
        }
    }
}
