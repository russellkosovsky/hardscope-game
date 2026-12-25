using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// A scripted run of the real game: loads a scene, drives it, takes pictures, checks expectations.
    /// Subclass it in your module (needs a reference to Hardscope.Harness) and run it with
    ///   python3 -I Tools/u.py play MyScenario out/dir --seconds 60
    /// It also works in a built player:  Hardscope -scenario MyScenario -hsOut dir
    /// </summary>
    public abstract class Scenario
    {
        /// <summary>Match to set up before the scene loads. Null leaves GameSession alone.</summary>
        public virtual MatchConfig Config => null;
        /// <summary>Scene to load when neither Config nor --scene names one.</summary>
        public virtual string Scene => null;
        public abstract IEnumerator Run(ScenarioRunner t);
    }

    public static class Capture
    {
        /// <summary>
        /// A texture to draw a camera into that makes URP work as it does for the window. URP copies format and samples of its working buffer from the camera's target: a plain 8-bit texture cuts off all light above 1
        /// before bloom, exposure and tone curve, and costs the GPU less than the real thing. samples: 0 = what the quality tier has.
        /// </summary>
        public static RenderTexture Target(int w, int h, int samples = 0)
        {
            var urp = UniversalRenderPipeline.asset; var ldr = urp && !urp.supportsHDR; var format = ldr ? RenderTextureFormat.ARGB32 : urp && urp.hdrColorBufferPrecision == HDRColorBufferPrecision._32Bits ? RenderTextureFormat.RGB111110Float : RenderTextureFormat.ARGBHalf;
            return new RenderTexture(w, h, 24, format, ldr ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear) { antiAliasing = samples > 0 ? samples : Mathf.Max(1, urp ? urp.msaaSampleCount : 4) };
        }

        /// <summary>Renders a camera (and optionally every overlay canvas on top) to PNG bytes. The canvases are laid out for w x h, whatever the size of the real window.</summary>
        public static byte[] Render(Camera cam, int w, int h, bool withUi) { var tex = Take(cam, w, h, withUi); var png = tex.EncodeToPNG(); UnityEngine.Object.DestroyImmediate(tex); return png; }

        /// <summary>The same as a texture, for whoever needs more than a PNG. Destroy it afterwards.</summary>
        public static Texture2D Take(Camera cam, int w, int h, bool withUi)
        {
            var light = Target(w, h); var shown = Shown(w, h); var hud = withUi ? new Overlays(w, h) : null; var old = cam.targetTexture; var wasEnabled = cam.enabled; cam.targetTexture = light; Draw(cam); Finish(light, shown, hud); hud?.Dispose(); cam.targetTexture = old; cam.enabled = wasEnabled;
            var tex = Read(shown, false); light.Release(); UnityEngine.Object.DestroyImmediate(light); shown.Release(); UnityEngine.Object.DestroyImmediate(shown); return tex;
        }

        /// <summary>
        /// cam.Render() with every skinned mesh in the pose of this very moment. From a coroutine a plain Render shows last frame's bones under this frame's root: housing and hands of a firing gun up to 16 mm beside its own glass, which the game never does.
        /// </summary>
        public static void Draw(Camera cam)
        {
            var skins = new List<SkinnedMeshRenderer>(); foreach (var s in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude)) if (!s.forceMatrixRecalculationPerRender) { s.forceMatrixRecalculationPerRender = true; skins.Add(s); }
            cam.Render(); foreach (var s in skins) s.forceMatrixRecalculationPerRender = false;
        }

        /// <summary>
        /// Draws one small picture and throws it away. Without a window nothing is drawn by itself, but only when it draws does the render pipeline let go of the decals and reflections of a map that is gone, and with them of their textures.
        /// The real game draws all the time: whoever counts memory calls this for a few frames first.
        /// </summary>
        public static void Glimpse()
        {
            var cam = Local.View ? Local.View : Camera.main; if (!cam) return; var to = Target(320, 200, 1); var old = cam.targetTexture; var on = cam.enabled; cam.targetTexture = to; cam.Render(); cam.targetTexture = old; cam.enabled = on; to.Release(); UnityEngine.Object.DestroyImmediate(to);
        }

        /// <summary>8 bits a colour, like the window. Depth and stencil are for the canvases.</summary>
        public static RenderTexture Shown(int w, int h) => new(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        /// <summary>From what a camera drew into a Target to what the window shows: 8 bits only now, then the canvases.</summary>
        public static void Finish(RenderTexture light, RenderTexture shown, Overlays hud) { var prev = RenderTexture.active; if (hud == null) Graphics.Blit(light, shown); else hud.Draw(light, shown); RenderTexture.active = prev; }
        public static Texture2D Read(RenderTexture rt, bool mips) { var prev = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, mips); tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); RenderTexture.active = prev; return tex; }

        /// <summary>
        /// Every overlay canvas, in front of a camera of its own and laid out for w x h until Dispose, whatever the size of the real window. (A stacked overlay camera made on the spot draws nothing here.)
        /// As long as it lives, scripts that place things on the HUD see this size too.
        /// </summary>
        public sealed class Overlays : IDisposable
        {
            // Several can live at once (a still during a film): the canvases are shared, and go in front of whoever is drawing.
            static readonly List<Overlays> Alive = new(); static readonly List<(Canvas c, int order)> Moved = new(); readonly Camera _ui; readonly RenderTexture _flat; readonly GameObject _back;
            public Overlays(int w, int h)
            {
                _ui = new GameObject("CaptureUi").AddComponent<Camera>(); _ui.enabled = false; _ui.cullingMask = 1 << 5; _ui.orthographic = true; _ui.nearClipPlane = 0.1f; _ui.farClipPlane = 10f; _ui.transform.position = new Vector3(0, -5000, 0); _ui.clearFlags = CameraClearFlags.SolidColor; _ui.backgroundColor = Color.black;
                _flat = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); _ui.targetTexture = _flat; _back = new GameObject("CaptureWorld"); var back = _back.AddComponent<Canvas>(); back.renderMode = RenderMode.ScreenSpaceOverlay; back.sortingOrder = -32000;
                var pic = new GameObject("Picture").AddComponent<UnityEngine.UI.RawImage>(); pic.transform.SetParent(_back.transform, false); pic.texture = _flat; pic.rectTransform.anchorMin = Vector2.zero; pic.rectTransform.anchorMax = Vector2.one; pic.rectTransform.offsetMin = pic.rectTransform.offsetMax = Vector2.zero; UnityEngine.Object.DontDestroyOnLoad(_ui.gameObject); UnityEngine.Object.DontDestroyOnLoad(_back); /* a film may go on while the next scene loads */ Alive.Add(this); Collect();
            }
            static void Collect()
            {
                foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
                {
                    if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay || !c.enabled) continue;
                    Moved.Add((c, c.sortingOrder)); c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = Alive[0]._ui; c.planeDistance = 1f;
                }
                foreach (var (c, _) in Moved) if (c) foreach (var t in c.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
            }
            public void Draw(RenderTexture light, RenderTexture shown)
            {
                // Overlay canvases are drawn at full resolution in the game, whatever the world is upscaled from.
                Graphics.Blit(light, _flat); Collect(); Front(this); _ui.targetTexture = shown; var urp = UniversalRenderPipeline.asset; var scale = urp ? urp.renderScale : 1f; if (urp) urp.renderScale = 1f; Canvas.ForceUpdateCanvases(); _ui.Render(); if (urp) urp.renderScale = scale; if (Alive[0] != this) Front(Alive[0]);
            }
            static void Front(Overlays o) { if (Alive.Count > 1) foreach (var x in Alive) x._back.SetActive(x == o); foreach (var (c, _) in Moved) if (c && c.worldCamera != o._ui) c.worldCamera = o._ui; }
            public void Dispose()
            {
                Alive.Remove(this); if (Alive.Count > 0) Front(Alive[0]); else { foreach (var (c, o) in Moved) if (c) { c.renderMode = RenderMode.ScreenSpaceOverlay; c.worldCamera = null; c.sortingOrder = o; } Moved.Clear(); }
                UnityEngine.Object.DestroyImmediate(_back); _ui.targetTexture = null; UnityEngine.Object.DestroyImmediate(_ui.gameObject); _flat.Release(); UnityEngine.Object.DestroyImmediate(_flat);
            }
        }
    }
}
