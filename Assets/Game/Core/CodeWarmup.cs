using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;

using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// The Mac the game runs on compiles its code itself, each method when it is first called, and the picture waits: a tenth of a millisecond each, up to four, many at once when something happens for the first time. So all of it is compiled before somebody plays: a little in every picture at the menu, more while a map loads, what is left behind the loading card, and nothing in a match.
    /// The GPU's programs are another matter, see ShaderWarmup.
    /// </summary>
    public class CodeWarmup : MonoBehaviour
    {
        /// <summary>Milliseconds of one picture: at the menu, which has to stay smooth, and while nobody can see it.</summary>
        const double Calm = 3, Card = 24;
        /// <summary>What a match needs first comes first; the rest in any order.</summary>
        static readonly string[] First = { "Hardscope.Core", "Hardscope.Zombies", "Hardscope.Characters", "Hardscope.Weapons", "Hardscope.Vfx", "Hardscope.Player", "Hardscope.Audio", "Hardscope.Multiplayer", "Hardscope.Impact" };
        static readonly string[] Tools = { "Scenarios", "Tests", "Gallery", "Harness", "Editor" };
        static IEnumerator<int> _work; static double _spent, _longest; static int _count, _failed; static string _slowest = "";
        /// <summary>Everything is compiled.</summary>
        public static bool Ready { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (Application.isEditor || Array.IndexOf(Environment.GetCommandLineArgs(), "-hsNoWarmup") >= 0) return; _work = Work(); var g = new GameObject("CodeWarmup"); DontDestroyOnLoad(g); g.AddComponent<CodeWarmup>();
            var was = GameSession.Preparing; GameSession.Preparing = scene => { var share = was?.Invoke(scene) ?? 1f; Step(Card); return Ready ? share : Mathf.Min(share, 0.99f); };
        }
        void Update() { if (Ready) { Destroy(gameObject); return; } if (Match.Current == null) Step(SceneManager.sceneCount > SceneManager.loadedSceneCount ? Card : Calm); }
        /// <summary>All of it at once, for tests that go straight into a map.</summary>
        public static void Finish() { _work ??= Work(); Step(double.MaxValue); }

        static void Step(double most)
        {
            if (Ready) return; var t = Stopwatch.StartNew(); while (t.Elapsed.TotalMilliseconds < most) if (!_work.MoveNext()) { Ready = true; break; } _spent += t.Elapsed.TotalMilliseconds;
            if (Ready) UnityEngine.Debug.Log($"Code ready: {_count} methods in {_spent / 1000:0.0} s, {Time.realtimeSinceStartup:0.0} s after the start; the slowest {_slowest} {_longest:0} ms{(_failed > 0 ? $"; {_failed} could not be compiled" : "")}");
        }

        static IEnumerator<int> Work()
        {
            var all = new List<Assembly>(); foreach (var a in AppDomain.CurrentDomain.GetAssemblies()) { var n = a.GetName().Name; if (n.StartsWith("Hardscope") && !Array.Exists(Tools, n.Contains)) all.Add(a); }
            int Place(Assembly a) { var i = Array.IndexOf(First, a.GetName().Name); return i < 0 ? First.Length : i; } all.Sort((a, b) => Place(a) - Place(b)); var watch = new Stopwatch();
            foreach (var a in all)
            {
                Type[] types; try { types = a.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types; } yield return 0;
                foreach (var t in types)
                {
                    if (t == null || t.IsInterface || t.ContainsGenericParameters) continue; const BindingFlags own = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
                    foreach (var m in t.GetMethods(own)) if (Compile(m)) yield return 0; foreach (var m in t.GetConstructors(own)) if (!m.IsStatic && Compile(m)) yield return 0;
                }
            }
            bool Compile(MethodBase m)
            {
                if (m.IsAbstract || m.ContainsGenericParameters || (m.Attributes & MethodAttributes.PinvokeImpl) != 0 || (m.GetMethodImplementationFlags() & (MethodImplAttributes.InternalCall | MethodImplAttributes.Runtime)) != 0) return false;
                watch.Restart(); try { m.MethodHandle.GetFunctionPointer(); } catch (Exception e) { if (_failed++ < 3) UnityEngine.Debug.LogWarning($"CodeWarmup: {m.DeclaringType}.{m.Name}: {(e.InnerException ?? e).Message}"); return true; }
                _count++; var ms = watch.Elapsed.TotalMilliseconds; if (ms > _longest) { _longest = ms; _slowest = $"{m.DeclaringType?.Name}.{m.Name}"; } return true;
            }
        }
    }
}
