using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// Every zombies check in one go, in Blackridge. One launch instead of five, and it proves the mode can be left and started again many times in a session.
    /// -hsParts ZmEdges,ZmPerf: only these. A busy Mac needs longer than one run may take: split it, and the last line of each part says how long every check took.
    /// </summary>
    public class ZmSuite : Scenario
    {
        protected virtual string Map => ZmKit.Blackridge;
        protected virtual List<Scenario> All(ScenarioRunner t)
        {
            var all = new List<Scenario> { new ZmEdges(), new ZmEconomyBlackridge(), new ZmRoundsBlackridge(), new ZmPerf(), new ZmHounds(), new ZmSpecials(), new ZmRealPlayer() };
            // The reviewer's regressions live in an assembly above this one.
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies()) if (a.GetType("Hardscope.ReviewZombies") is { } review) all.Add((Scenario)Activator.CreateInstance(review)); return all;
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            ZmKit.Map = Map; var all = All(t); var took = new List<string>(); if (ScenarioRunner.Arg("-hsParts") is { } parts) { var names = parts.Split(','); foreach (var n in names) if (!all.Exists(s => s.GetType().Name == n)) t.Fail("no part of this suite is called " + n); all.RemoveAll(s => Array.IndexOf(names, s.GetType().Name) < 0); }
            foreach (var s in all)
            {
                var name = s.GetType().Name; var from = Time.realtimeSinceStartup; var failed = t.Failures; t.Log("=== " + name); GameSession.Config = s.Config; Time.timeScale = 1f; yield return SceneManager.LoadSceneAsync(GameSession.Config.scene); yield return null; yield return s.Run(t); took.Add($"{name} {Time.realtimeSinceStartup - from:0} s{(t.Failures > failed ? $" ({t.Failures - failed} FAILED)" : "")}");
            }
            ZmKit.Map = null; t.Log("suite: " + string.Join(", ", took));
        }
    }
}
