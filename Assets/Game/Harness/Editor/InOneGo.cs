using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>Several builders in one start of the editor, which is what one waits for: python3 -I Tools/u.py method Hardscope.EditorTools.InOneGo.Run -- -hsRun BuildZmChalk.Signs,SoundBankBuilder.Build,FxBundle.Build [their arguments]</summary>
    public static class InOneGo
    {
        public static void Run()
        {
            foreach (var name in ScenarioRunner.Arg("-hsRun", "").Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var dot = name.LastIndexOf('.'); var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Hardscope.EditorTools." + name[..dot])).FirstOrDefault(t => t != null); var m = type?.GetMethod(name[(dot + 1)..], Type.EmptyTypes);
                if (m == null) throw new Exception("no such builder: " + name); var t0 = EditorApplication.timeSinceStartup; m.Invoke(null, null); Debug.Log($"[HS] {name}: {EditorApplication.timeSinceStartup - t0:0} s");
            }
        }
    }
}
