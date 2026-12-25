using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// A game started with -batchmode has no window, and Unity then draws nothing at all. With -hsScreen 3456x2234 this draws every picture where the engine would, into a texture with the formats of a window: every camera, then the interface.
    /// So the first use of a GPU program costs what it costs in a window, and a recording of the programs (ShaderWarmup, -hsTrace) holds the ones a window needs.
    /// -hsTurn 24 goes round the four quality tiers, 24 pictures each, for a recording of all of them in one run.
    /// </summary>
    public static class StandInScreen
    {
        static RenderTexture _rt; static readonly List<Camera> _all = new(); static readonly Queue<AsyncGPUReadbackRequest> _ahead = new(); static UniversalRenderPipelineAsset _set; static int _since; /// <summary>Pictures until the next quality tier, 0 = stay.</summary>
        public static int Turn; /// <summary>Degrees of a very wide lens for the last camera, 0 = its own: a recording sees a whole map from a few places.</summary>
        public static float Lens; static int _tier = 2, _turns; static int _tierNow => QualitySettings.GetQualityLevel(); static Camera _blank;
        public static bool On => _rt; public static int Pictures { get; private set; }
        /// <summary>Called right before and right after each picture, on the main thread.</summary>
        public static event Action Before, After;

        // While it records GPU programs the engine puts new ones into the list when a window shows its picture. Without a window nobody does, and the list stays empty: so call that function here. Its place in UnityPlayer.dylib comes from the engine's symbols (Tools/warmup.py, -hsFlush); it ignores its first argument.
        delegate void EndFrame(IntPtr device, int thread, IntPtr nothing); static EndFrame _flush;
        [DllImport("libSystem.dylib")] static extern uint _dyld_image_count(); [DllImport("libSystem.dylib")] static extern IntPtr _dyld_get_image_name(uint i); [DllImport("libSystem.dylib")] static extern IntPtr _dyld_get_image_header(uint i);
        static EndFrame Engine(long at) { for (uint i = 0; i < _dyld_image_count(); i++) if (Marshal.PtrToStringAnsi(_dyld_get_image_name(i)).EndsWith("/UnityPlayer.dylib")) return Marshal.GetDelegateForFunctionPointer<EndFrame>(new IntPtr(_dyld_get_image_header(i).ToInt64() + at)); return null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            var size = ScenarioRunner.Arg("-hsScreen")?.Split('x'); if (size == null || !Application.isBatchMode) return; int.TryParse(ScenarioRunner.Arg("-hsTurn", "0"), out Turn);
            if (ScenarioRunner.Arg("-hsFlush") is { } at) _flush = Engine(Convert.ToInt64(at, 16));
            // What a Mac's window has: 8 bits a colour, sRGB, blue first; depth and stencil for the interface; no MSAA, because the working picture has it.
            Size(int.Parse(size[0]), int.Parse(size[1]));
            var loop = PlayerLoop.GetCurrentPlayerLoop(); var i = Array.FindIndex(loop.subSystemList, s => s.type == typeof(PostLateUpdate)); var list = loop.subSystemList[i].subSystemList.ToList();
            list.Insert(list.FindIndex(s => s.type == typeof(PostLateUpdate.FinishFrameRendering)) + 1, new PlayerLoopSystem { type = typeof(StandInScreen), updateDelegate = Picture }); loop.subSystemList[i].subSystemList = list.ToArray(); PlayerLoop.SetPlayerLoop(loop);
        }

        /// <summary>Another size from the next picture on. Presses only reach the interface inside what Unity takes for the screen, 640 x 480 without a window: make it that small, in the same shape, while a scenario points at things.</summary>
        public static void Size(int width, int height)
        {
            var old = _rt; if (old) foreach (var c in Resources.FindObjectsOfTypeAll<Camera>()) if (c.targetTexture == old) c.targetTexture = null;
            _rt = new RenderTexture(new RenderTextureDescriptor(width, height, GraphicsFormat.B8G8R8A8_SRGB, SystemInfo.GetGraphicsFormat(DefaultFormat.DepthStencil)) { msaaSamples = 1 }) { name = "Screen" }; _rt.Create(); if (old) { while (_ahead.Count > 0) _ahead.Dequeue().WaitForCompletion(); old.Release(); UnityEngine.Object.Destroy(old); }
        }

        static void Picture()
        {
            Before?.Invoke(); if (Turn > 0 && Pictures - _since >= Turn) { _since = Pictures; _tier = (_tier + 1) % 4; _turns++; GraphicsApplier.Preview(_tier); }
            var urp = UniversalRenderPipeline.asset; if (urp != _set) { _set = urp; ScreenMsaa.Install(); } // A recording draws small pictures, but takes the ways of a large screen, which is scaled up, and in every third round those of a small one.
            urp.renderScale = Turn <= 0 ? GraphicsApplier.Scale(_tierNow, _rt.width, _rt.height, GameSettings.Data.renderScale) : _turns / 4 % 3 == 2 ? 1f : GraphicsApplier.Scale(_tierNow, 3456, 2234, 1f);
            _all.Clear(); foreach (var c in Camera.allCameras) if (c.isActiveAndEnabled && (!c.targetTexture || c.targetTexture == _rt) && c.GetUniversalAdditionalCameraData().renderType == CameraRenderType.Base) _all.Add(c);
            if (_all.Count == 0) { if (!_blank) { _blank = new GameObject("NoCamera").AddComponent<Camera>(); _blank.cullingMask = 0; _blank.clearFlags = CameraClearFlags.SolidColor; _blank.backgroundColor = Color.black; _blank.enabled = false; UnityEngine.Object.DontDestroyOnLoad(_blank.gameObject); } _all.Add(_blank); }
            _all.Sort((a, b) => a.depth.CompareTo(b.depth)); ScreenMsaa.Interface = _all[^1]; Canvas.ForceUpdateCanvases(); foreach (var c in _all) { if (c.targetTexture != _rt) c.targetTexture = _rt; var fov = c.fieldOfView; if (Lens > 0 && c == _all[^1]) c.fieldOfView = Lens; c.Render(); c.fieldOfView = fov; }
            // A window lets the game run two pictures ahead of the GPU, not more.
            _ahead.Enqueue(AsyncGPUReadback.Request(_rt, 0, 0, 1, 0, 1, 0, 1)); while (_ahead.Count > 2) _ahead.Dequeue().WaitForCompletion(); Pictures++; _flush?.Invoke(IntPtr.Zero, 0, IntPtr.Zero); After?.Invoke();
        }

        /// <summary>The picture that was drawn last, for a look.</summary>
        public static byte[] Look(int width = 1600) { var small = RenderTexture.GetTemporary(width, width * _rt.height / _rt.width, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(_rt, small); var t = Capture.Read(small, false); RenderTexture.ReleaseTemporary(small); var jpg = t.EncodeToJPG(88); UnityEngine.Object.Destroy(t); return jpg; }
    }
}
