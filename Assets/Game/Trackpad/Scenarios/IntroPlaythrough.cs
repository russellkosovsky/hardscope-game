using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hardscope
{
    /// <summary>Plays the introduction from start to finish with the scripted hand and a simulated keyboard, taking a picture in each lesson.</summary>
    public class IntroPlaythrough : Scenario
    {
        public override string Scene => "Practice_Range";
        Keyboard _keys; bool _slid; void Keys(params Key[] down) => InputSystem.QueueStateEvent(_keys, new KeyboardState(down));
        public override IEnumerator Run(ScenarioRunner t)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            HandDriver.FactorySettings(); _keys = InputSystem.AddDevice<Keyboard>(); var m = RangeMaster.Current; t.Expect(m && m.Player != null, "range has a player"); if (!m) yield break; var speed = GameSettings.Data.trackpadSpeed; var done = GameSettings.Data.trackpadIntroDone; var (firm, firm2, fire, letGo, aimAt, aimOff, rest) = (GameSettings.Data.trackpadFirmness, GameSettings.Data.trackpadAimFirmness, GameSettings.Data.trackpadFireForce, GameSettings.Data.trackpadReleaseForce, GameSettings.Data.trackpadAimForce, GameSettings.Data.trackpadAimReleaseForce, GameSettings.Data.trackpadRestForce); yield return new WaitForSeconds(0.4f); var d = HandDriver.Attach(9); var h = d.Hand; var mid = new Vector2(78, 55); m.Coach.Begin(); var last = (Lesson?)null; var limit = Time.time + 150;
            while (m.Coach.Running && Time.time < limit)
            {
                var l = m.Coach.Current; if (l != last) { t.Log($"{m.Coach.Seconds,5:0.0} s  {l}"); last = l; d.Target = null; h.LiftAll(); h.Script = null; yield return new WaitForSeconds(0.25f); yield return Until(0.3f); if (m.Coach.Current != l) continue; }
                switch (l)
                {
                    case Lesson.Look: case Lesson.Precise: d.Man = new Marksman(h, TrackpadService.Instance.Aim, 5) { LookOnly = true }; d.Size = l == Lesson.Look ? new Vector2(0.9f, 0.9f) : new Vector2(0.25f, 0.25f); d.Man.Begin(h.Now); d.Target = () => m.Hud.Mark; yield return new WaitForSeconds(0.5f); if (l == Lesson.Look && Shoot("intro_look")) t.Shot("intro_look"); while (m.Coach.Current == l && Time.time < limit) { if (d.Man.Settled && l == Lesson.Look) d.Man.Begin(h.Now); yield return null; } h.LiftAll(); h.Script = null; d.Target = null; break;
                    case Lesson.Flick: yield return Swipe(h, new Vector2(35, 55), new Vector2(85, 0), 0.2f, 0.7f, true); yield return new WaitForSeconds(0.5f); break;
                    case Lesson.Edge: yield return Swipe(h, new Vector2(80, 55), new Vector2(73, 0), 0.25f, 1, false); yield return new WaitForSeconds(0.5f); if (Shoot("intro_edge")) t.Shot("intro_edge"); yield return new WaitForSeconds(0.6f); h.LiftAll(); yield return new WaitForSeconds(0.2f); break;
                    case Lesson.Aim: h.Land(mid); h.Land(mid + new Vector2(22, 3)); yield return new WaitForSeconds(0.9f); if (Shoot("intro_aim")) t.Shot("intro_aim"); h.LiftAll(); yield return new WaitForSeconds(0.2f); break;
                    case Lesson.Press:
                        if (!PadCalibrate.IsOpen) break; var a = h.Land(mid); h.Land(mid + new Vector2(22, 3)); yield return new WaitForSeconds(1.2f); t.Shot("calibrate_rest"); yield return new WaitForSeconds(1.7f); var t0 = h.Now; h.Script = x => h.Place(a, mid + new Vector2(18 * Mathf.Sin((float)(x - t0) * 3), 0)); yield return new WaitForSeconds(4.2f); h.Script = null;
                        for (var i = 0; i < 6; i++) { h.Press(a, 80); yield return new WaitForSeconds(0.18f); h.Release(); yield return new WaitForSeconds(0.35f); if (i == 2) t.Shot("calibrate_fire"); }
                        h.Press(a, 80); yield return new WaitForSeconds(0.2f); t.Shot("calibrate_try"); h.Release(); yield return new WaitForSeconds(0.2f); Keys(Key.Enter); yield return null; yield return null; Keys(); yield return new WaitForSeconds(0.3f); h.LiftAll(); t.Expect(GameSettings.Data.trackpadFirmness == 4 && GameSettings.Data.trackpadFireForce is > 25 and < 65, $"calibration saved its points ({GameSettings.Data.trackpadFireForce:0} and {GameSettings.Data.trackpadReleaseForce:0})"); break;
                    case Lesson.Fire: yield return Hunt(d, m.Coach.gong.transform.GetChild(0), new Vector2(0.25f, 0.25f), false); break;
                    case Lesson.Track: yield return Hunt(d, m.Coach.mover.transform.GetChild(0), new Vector2(0.2f, 0.3f), false, 1.1f); break;
                    case Lesson.Quickscope: if (m.Coach.popup.IsAlive) { yield return Hunt(d, m.Coach.popup.chest, new Vector2(0.24f, 0.4f), true); if (Shoot("intro_quickscope")) t.Shot("intro_quickscope"); } break;
                    case Lesson.SlideShot:
                        Keys(Key.W); yield return new WaitForSeconds(1.3f); Keys(Key.W, Key.C); yield return new WaitForSeconds(0.25f); if (Shoot("intro_slide")) t.Shot("intro_slide"); _slid |= Local.Actor.IsSliding; t.Log($"sliding {Local.Actor.IsSliding}, speed {Local.Actor.Velocity.magnitude:0.0} m/s"); Keys(Key.W, Key.Space); yield return new WaitForSeconds(0.1f); Keys(Key.W);
                        for (var i = 0; i < 6 && m.Coach.Current == l; i++) yield return Hunt(d, m.Coach.last.chest, new Vector2(0.24f, 0.4f), i == 0); Keys(); if (m.Coach.Current == l) m.Player.Teleport(m.Coach.laneStart.position, 0); break;
                    case Lesson.Choose: var f = h.Land(new Vector2(130, 50)); yield return new WaitForSeconds(0.9f); if (Shoot("intro_choose")) t.Shot("intro_choose"); h.Press(f); yield return new WaitForSeconds(0.4f); h.Release(); yield return new WaitForSeconds(0.3f); h.LiftAll(); break;
                }
                yield return null;
            }
            Keys(); yield return null; InputSystem.RemoveDevice(_keys); t.Expect(_slid, "C slides in the lane"); t.Expect(!m.Coach.Running, "the introduction can be finished with the pad alone"); t.Expect(m.Coach.Seconds < 110, $"it takes about a minute ({m.Coach.Seconds:0} s)"); t.Expect(Mathf.Approximately(GameSettings.Data.trackpadSpeed, speed * 1.25f), "answering faster raised the speed"); t.Expect(GameSettings.Data.trackpadIntroDone, "and it will not start again"); (GameSettings.Data.trackpadFirmness, GameSettings.Data.trackpadAimFirmness, GameSettings.Data.trackpadFireForce, GameSettings.Data.trackpadReleaseForce, GameSettings.Data.trackpadAimForce, GameSettings.Data.trackpadAimReleaseForce, GameSettings.Data.trackpadRestForce) = (firm, firm2, fire, letGo, aimAt, aimOff, rest); GameSettings.Data.trackpadSpeed = speed; GameSettings.Data.trackpadIntroDone = done; GameSettings.Save(); yield return new WaitForSeconds(0.6f); t.Shot("after_intro");
        }
        readonly System.Collections.Generic.HashSet<string> _taken = new(); bool Shoot(string n) => _taken.Add(n);
        static IEnumerator Until(float s) { yield return new WaitForSeconds(s); }
        static IEnumerator Swipe(SyntheticHand h, Vector2 from, Vector2 by, float seconds, float part, bool lift) { var f = h.Land(from); yield return new WaitForSeconds(0.08f); var start = h.Now; h.Script = t => { var u = Mathf.Clamp01((float)((t - start) / seconds)); h.Place(f, from + by * (u * u * u * (10 - 15 * u + 6 * u * u))); }; yield return new WaitForSeconds(seconds * part); h.Script = null; if (lift) h.Lift(f); }
        static IEnumerator Hunt(HandDriver d, Transform target, Vector2 size, bool snap, float hold = 0.14f) { d.Man = new Marksman(d.Hand, TrackpadService.Instance.Aim, Random.Range(1, 999)) { Snap = snap, Hold = hold }; d.Size = size; d.Man.Begin(d.Hand.Now); d.Target = () => target; var end = Time.time + 2.6f; while (Time.time < end && !d.Man.Idle) yield return null; d.Target = null; d.Hand.Release(); yield return new WaitForSeconds(0.12f); d.Hand.LiftAll(); d.Hand.Script = null; yield return new WaitForSeconds(0.35f); }
    }
}
