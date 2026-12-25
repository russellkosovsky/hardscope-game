using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// Frame times of the running game without a window. Unity draws nothing by itself then, so this draws the player's view once a frame into a picture of the wanted size, at the render scale that screen would get.
    /// Free: frames follow each other as fast as they can, which is what a player's frame rate would be without vsync. Waiting: every frame waits for the GPU, so logic and drawing can be told apart, but not overlapped.
    /// Edges are not smoothed here (one sample instead of the tier's), so the GPU has a little less to do than on the screen. The HUD's own drawing is missing from both (there is no screen for it); its layout work is in.
    /// </summary>
    [DefaultExecutionOrder(31000)]
    public class FrameMeter : MonoBehaviour
    {
        [DllImport("libc")] static extern int getloadavg(double[] averages, int count);
        /// <summary>Processes wanting a core on this Mac over the last minute. A frame time means little without it.</summary>
        public static double Load { get { var l = new double[3]; return getloadavg(l, 3) > 0 ? l[0] : -1; } }

        public int Tier = 2; public bool Waiting; RenderTexture _rt; Texture2D _px; float _scale; double _load;
        readonly Stopwatch _clock = Stopwatch.StartNew(); readonly List<float> _all = new(20000), _logic = new(20000), _draw = new(20000); double _frame, _spent; float _warm;

        public static FrameMeter Create(int w, int h, int tier, bool waiting)
        {
            var m = new GameObject("FrameMeter").AddComponent<FrameMeter>(); m.Tier = tier; m.Waiting = waiting; m._px = new Texture2D(1, 1); m._scale = GraphicsApplier.Scale(tier, w, h, 1f); GraphicsApplier.Preview(tier); m._rt = Capture.Target(w, h, 1); m._warm = Time.realtimeSinceStartup + 1.5f; m._load = Load; return m;
        }
        void OnDestroy() { if (_rt) { _rt.Release(); Destroy(_rt); } Destroy(_px); GraphicsApplier.Preview(-1); }

        void Update()
        {
            // The first moments fill the GPU's queue and settle the new size: not counted.
            var now = _clock.Elapsed.TotalMilliseconds; if (Time.realtimeSinceStartup > _warm && Time.timeScale > 0f && _spent > 0) { _all.Add((float)(now - _frame)); _draw.Add((float)_spent); _logic.Add((float)(now - _frame - _spent)); } _frame = now; _spent = 0;
        }
        void LateUpdate()
        {
            var cam = Local.View; if (!cam) return; if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset urp && Mathf.Abs(urp.renderScale - _scale) > 0.001f) urp.renderScale = _scale;
            var from = _clock.Elapsed.TotalMilliseconds; var old = cam.targetTexture; cam.targetTexture = _rt; cam.Render(); cam.targetTexture = old;
            if (Waiting) { var active = RenderTexture.active; RenderTexture.active = _rt; _px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = active; } _spent = _clock.Elapsed.TotalMilliseconds - from;
        }

        static float At(List<float> l, float q) { l.Sort(); return l.Count == 0 ? 0 : l[Mathf.Min(l.Count - 1, (int)(l.Count * q))]; }
        public string Report()
        {
            var s = $"tier {Tier} {QualitySettings.names[Tier]}, {_rt.width}x{_rt.height} at scale {_scale:0.00}, {(Waiting ? "waiting" : "free")}: median {At(_all, 0.5f):0.0} ms ({1000f / Mathf.Max(0.01f, At(_all, 0.5f)):0} fps), 95% {At(_all, 0.95f):0.0}, 99% {At(_all, 0.99f):0.0}, worst {At(_all, 1f):0} over {_all.Count} frames";
            s += $"; logic {At(_logic, 0.5f):0.0}, {(Waiting ? "drawing with the GPU" : "handing over the drawing")} {At(_draw, 0.5f):0.0}"; return s + $"; load {_load:0} to {Load:0}";
        }
    }
}
