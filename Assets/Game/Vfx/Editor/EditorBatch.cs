using System;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Several editor jobs in one Unity launch, because every launch waits for a free slot.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.EditorBatch.Run -- -hsSteps "fx;looks;build"
    /// </summary>
    public static class EditorBatch
    {
        public static void Run()
        {
            foreach (var step in ScenarioRunner.Arg("-hsSteps", "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var p = step.Trim().Split(' '); var t = System.Diagnostics.Stopwatch.StartNew();
                switch (p[0])
                {
                    case "fx": FxBuilder.Build(); break;
                    case "looks": LookBuilder.Build(); break;
                    case "setup": ProjectSetup.Apply(); break;
                    case "bench": ShaderBench.Build(); break;
                    case "build": EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); GameBuild.Mac(); break;
                    default: throw new Exception("unknown step " + step);
                }
                Debug.Log($"[HS] step {step} done in {t.Elapsed.TotalSeconds:0}s");
            }
        }
    }
}
