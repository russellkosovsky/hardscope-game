using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Every lesson's drawing at its two telling moments, the card in place, and the trackpad check with a scripted hand on it.</summary>
    public class PadPictures : Scenario
    {
        public override string Scene => "Practice_Range";
        /// <summary>In shares of the lesson's length, in the order of Lesson.</summary>
        static readonly Vector2[] Moments = { new(0.25f, 0.75f), new(0.3f, 0.7f), new(0.26f, 0.5f), new(0.2f, 0.53f), new(0.18f, 0.53f), new(0.33f, 0.48f), new(0.33f, 0.48f), new(0.3f, 0.7f), new(0.19f, 0.33f), new(0.37f, 0.487f), new(0.25f, 0.75f) };
        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return new WaitForSeconds(0.5f); var c = PadUi.Canvas("Sheet", 90); var bg = PadUi.Fill(PadUi.Rect(c.transform, "Bg", Vector2.zero, Vector2.zero, Vector2.zero)).gameObject.AddComponent<PadArt>(); bg.Draw = (p, s) => p.Box(s * 0.5f, s + Vector2.one * 8, 0, new Color(0.13f, 0.14f, 0.14f));
            foreach (var device in new[] { HandDevice.Pad, HandDevice.Mouse })
            {
                var root = PadUi.Fill(PadUi.Rect(c.transform, "Root", Vector2.zero, Vector2.zero, Vector2.zero)); for (var l = 0; l < 11; l++) for (var k = 0; k < 2; k++) { var lesson = (Lesson)l; var at = PadLesson.Length(lesson) * Moments[l][k]; PadUi.Art(root, lesson + "" + k, new Vector2(0, 1), new Vector2(20 + k * 390 + (l % 2) * 790, -20 - l / 2 * 170), new Vector2(370, 150), (p, s) => PadLesson.Draw(p, s, lesson, device, at)); }
                yield return null; yield return null; t.Shot("lessons_" + device); Object.Destroy(root.gameObject);
            }
            Object.Destroy(c.gameObject); var m = RangeMaster.Current; t.Expect(m && m.Player != null, "range has a player"); if (!m) yield break;
            var d = HandDriver.Attach(); d.Man = new Marksman(new SyntheticHand(1), new AimEngine(), 1); m.Coach.Begin(); t.Expect(m.Coach.Running, "introduction starts"); yield return new WaitForSeconds(1.2f); t.Shot("card_look");
            m.Hud.Show(Lesson.Quickscope, HandDevice.Pad, "Quickscope", "When the dummy pops up: flick, second finger, press, all in one go. Twice.", 8, 11, "Enter: next    Hold Enter: leave"); yield return new WaitForSeconds(0.75f); t.Shot("card_quickscope");
            var f = d.Hand.Land(new Vector2(70, 50)); d.Hand.LandThumb(new Vector2(48, 12)); d.Hand.LandPalm(new Vector2(128, 22)); yield return new WaitForSeconds(0.2f); PadCheck.Open(null); d.Hand.Script = _ => d.Hand.Move(f, new Vector2(1.1f, 0.35f)); yield return new WaitForSeconds(0.2f); d.Hand.Script = null; d.Hand.Land(d.Hand.At(f) + new Vector2(22, 3)); yield return new WaitForSeconds(0.1f); d.Hand.Press(f); yield return new WaitForSeconds(0.35f); t.Shot("check"); PadCheck.Open(null, true); yield return new WaitForSeconds(0.3f); t.Shot("check_small");
        }
    }
}
