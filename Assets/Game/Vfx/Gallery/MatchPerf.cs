using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// What a real match costs, windowless: 11 bots (MP) or round 16 with a full horde (ZM), the player's gun, at the pixel sizes of the owner's screen, on High and Performance. Run it with Tools/perf.sh.
    /// The picture is taken through the eyes of the living bots in turn, one second each, or, in Zombies, from the player's place while turning round once with the horde around.
    /// "game" = scripts, physics, animation; "submit" = preparing the picture; both on the main thread, counting only what the thread itself used. "main" = the same two by the clock on the wall, with the time it waits for its helper threads.
    /// "render thread" = turning that into Metal commands. "gpu" = the GPU's own clock. main, render thread and gpu run side by side, two pictures ahead at most as in the real game: a frame lasts as long as the longest of the three. "frame" is what the clock on the wall says.
    /// Not in it: drawing the HUD (see Hud), handing the picture to the screen, and sound going to the speakers.
    /// </summary>
    public class MatchPerf : Scenario
    {
        protected int W = 3456, H = 2234;
        [DllImport("libSystem.dylib")] static extern ulong clock_gettime_nsec_np(int clock);
        [DllImport("libSystem.dylib")] static extern int getloadavg(double[] load, int n);
        /// <summary>Milliseconds of processor time this thread has used.</summary>
        protected static double Cpu => clock_gettime_nsec_np(16) / 1e6;
        protected static double Load { get { var l = new double[3]; getloadavg(l, 3); return l[0]; } }
        static string Map => ScenarioRunner.Arg("-hsScene") ?? "MP_Drydock"; protected static bool Zombies => Map.StartsWith("ZM_");
        static IEnumerable<(int, int)> Sizes => (ScenarioRunner.Arg("-hsSizes") ?? "3456x2234,3200x1960").Split(',').Select(s => s.Split('x')).Select(s => (int.Parse(s[0]), int.Parse(s[1])));
        static float LiveSeconds => float.Parse(ScenarioRunner.Arg("-hsLive") ?? "10");
        public override MatchConfig Config => new() { mode = Zombies ? GameMode.Zombies : GameMode.TeamDeathmatch, scene = Map, friendlyBots = 5, enemyBots = 6, difficulty = BotDifficulty.Regular, scoreLimit = 500, timeLimit = 3600 };
        protected Camera View, Ui; protected RenderTexture Rt; protected bool Ready, WithHud, Before;
        /// <summary>Millions of pixels instead of the tier's own number. 0 = the tier's.</summary>
        protected float Mp; protected Counts Drawn; Camera _eye; protected Camera Eye => _eye;

        protected static UniversalRenderPipelineAsset Urp => (UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
        /// <summary>One picture, as the player gets it: world, gun, screen effects. Returns its number for the GPU clock.</summary>
        protected int Draw()
        {
            Canvas.ForceUpdateCanvases(); var v = View.transform.parent /* with the gun beside it */; var p = v.position; var r = v.rotation; v.SetPositionAndRotation(_eye.transform.position, _eye.transform.rotation); var id = GpuClock.Begin(); View.Render();
            if (WithHud) { var s = Urp.renderScale; Urp.renderScale = 1; Ui.Render(); Urp.renderScale = s; }
            GL.Flush(); v.SetPositionAndRotation(p, r); GpuClock.Wait(id - 2); return id;
        }
        /// <summary>The rest of the game (which lamps get shadows, for one) has to believe that the player looks from here.</summary>
        protected void Look(Vector3 p, Quaternion r) { _eye.transform.SetPositionAndRotation(p, r); Local.View = _eye; }
        /// <summary>Before = High with 4x MSAA. (Until 23 December 2026 it had screen space reflections too; they are gone from the renderer.)</summary>
        protected IEnumerator Tier(int tier, int w, int h)
        {
            GraphicsApplier.Preview(tier); if (Before) Urp.msaaSampleCount = 4; yield return null; yield return null; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; W = w; H = h; _eye.aspect = (float)W / H; Size(W, H, Mp > 0 ? Mathf.Sqrt(Mp * 1e6f / ((float)W * H)) : GraphicsApplier.Scale(tier, W, H, 1f)); yield return null;
        }
        /// <summary>The working picture gets the format of the quality tier, the finished one the 8 bits per channel of the screen. thick = the finished one in the working format too, as in tools that only choose a target texture.</summary>
        protected void Size(int w, int h, float scale, bool thick = false)
        {
            var wide = Urp.hdrColorBufferPrecision == HDRColorBufferPrecision._64Bits; ScreenMsaa.Working = wide ? GraphicsFormat.R16G16B16A16_SFloat : GraphicsFormat.B10G11R11_UFloatPack32;
            if (Rt) Rt.Release(); Rt = new RenderTexture(w, h, 24, !thick ? RenderTextureFormat.ARGB32 : wide ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.RGB111110Float); View.targetTexture = Ui.targetTexture = Rt; Urp.renderScale = scale;
        }
        static void SamplesLikeOnScreen()
        {
            foreach (var d in Urp.rendererDataList)
            {
                if (d.rendererFeatures.Any(f => f is ScreenMsaa)) continue;
                d.rendererFeatures.Insert(0, ScriptableObject.CreateInstance<ScreenMsaa>()); d.SetDirty();
            }
        }

        /// <summary>A running match with everybody in it, the player safe, drawing into a picture the size of the screen.</summary>
        protected IEnumerator Begin(ScenarioRunner t)
        {
            t.Expect(GpuClock.Load(), "the GPU clock is there (start this with Tools/perf.sh)"); if (t.Failures > 0) yield break;
            yield return t.Until(() => Match.Current != null && Match.Current.Phase == MatchPhase.Playing && Local.Player != null && Local.View, 40f, "a match is running with a live player"); if (Local.Player == null) yield break;
            Local.Actor.Invulnerable = true; Time.captureDeltaTime = 0;
            if (Zombies) { Match.Current.GetType().GetMethod("SkipTo")?.Invoke(Match.Current, new object[] { 16 }); yield return t.Until(() => Alive() >= 22, 90f, "the horde is out"); } else yield return new WaitForSeconds(12f);
            View = Local.View; View.enabled = false; _eye = new GameObject("PerfEye").AddComponent<Camera>(); _eye.CopyFrom(View); _eye.targetTexture = null; _eye.enabled = false; Look(View.transform.position, View.transform.rotation);
            Hud(); SamplesLikeOnScreen(); Drawn = new Counts(); yield return Tier(2, W, H); Ready = true;
        }
        /// <summary>The very picture that was measured last. Looks at its upper half, where no gun is: a world that got lost on the way has cost less than it should.</summary>
        protected void Picture(ScenarioRunner t, string name, int width = 1728, bool whole = true)
        {
            var small = RenderTexture.GetTemporary(width, width * H / W, 0, RenderTextureFormat.ARGB32); Graphics.Blit(Rt, small); RenderTexture.active = small; var x = new Texture2D(small.width, small.height, TextureFormat.RGB24, false); x.ReadPixels(new Rect(0, 0, small.width, small.height), 0, 0);
            if (whole) { var seen = new HashSet<Color32>(); for (var y = 0; y < 12; y++) for (var k = 0; k < 40; k++) seen.Add(x.GetPixel(x.width * (2 * k + 1) / 80, x.height / 2 + x.height * (2 * y + 1) / 48)); t.Expect(seen.Count >= 20, $"the world is in the picture {name} ({seen.Count} colours in 480 spots)"); }
            RenderTexture.active = null; RenderTexture.ReleaseTemporary(small); File.WriteAllBytes(Path.Combine(t.OutDir, name + ".jpg"), x.EncodeToJPG(88)); Object.Destroy(x);
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return Begin(t); if (!Ready) yield break;
            var tiers = ScenarioRunner.Arg("-hsTiers", "2,1,0").Split(',').Select(int.Parse).ToArray(); foreach (var (w, h) in Sizes) foreach (var tier in tiers) yield return Live(t, tier, w, h, LiveSeconds);
            if (ScenarioRunner.Arg("-hsBefore") == "1") { Before = true; var (w, h) = Sizes.First(); yield return Live(t, 2, w, h, LiveSeconds, "with reflections and 4x MSAA"); Before = false; }
            if (ScenarioRunner.Arg("-hsMp") is { } mp) { Mp = float.Parse(mp, System.Globalization.CultureInfo.InvariantCulture); var (w, h) = Sizes.First(); yield return Live(t, 2, w, h, LiveSeconds, $"with {mp} million pixels"); Mp = 0; }
            GraphicsApplier.Preview(-1);
        }
        protected void Follow(float time, float share)
        {
            if (Zombies) { Look(Local.Actor.EyePosition, Quaternion.Euler(0, 360 * share, 0)); return; }
            var n = 0; foreach (var a in Actor.All) if (a.IsAlive && !a.IsLocalPlayer) n++; if (n == 0) return; var pick = (int)time % n;
            foreach (var a in Actor.All) if (a.IsAlive && !a.IsLocalPlayer && pick-- == 0) { Look(a.EyePosition + a.AimDirection * 0.3f, Quaternion.LookRotation(a.AimDirection)); return; }
        }
        protected IEnumerator Live(ScenarioRunner t, int tier, int w, int h, float seconds, string note = null)
        {
            yield return Tier(tier, w, h); Follow(0, 0); for (var i = 0; i < 20; i++) { Draw(); yield return null; }
            List<float> game = new(4096), submit = new(4096), main = new(4096), frame = new(4096); var waited = GpuClock.Waited; var ids = new List<int>(4096); var start = Time.realtimeSinceStartupAsDouble; var last = start; var before = Cpu; var load = Load; var actors = 0; Drawn.Reset();
            while (last - start < seconds)
            {
                yield return null; var t0 = Cpu; if (ids.Count > 0) game.Add((float)(t0 - before)); if (ids.Count % 20 == 10) Drawn.Take(); actors = Mathf.Max(actors, Alive());
                Follow((float)(last - start), (float)(last - start) / seconds); t0 = Cpu; ids.Add(Draw()); before = Cpu; submit.Add((float)(before - t0)); var now = Time.realtimeSinceStartupAsDouble; if (ids.Count > 1) { frame.Add((float)(now - last) * 1000); main.Add((float)(now - last - GpuClock.Waited + waited) * 1000); } waited = GpuClock.Waited; last = now;
            }
            GpuClock.Begin(); t.Expect(GpuClock.Wait(ids[^1]), "the GPU finished every picture"); var gpu = ids.Select(n => GpuClock.Read(n).gpu).ToList(); var render = ids.Select(n => GpuClock.Read(n).render).ToList();
            string S(List<float> v) => $"{Q(v, .5f):0.0} (99% {Q(v, .99f):0.0})"; var name = QualitySettings.names[tier] + (note == null ? "" : " " + note); var on = ScreenMsaa.Seen;
            t.Log($"perf {name} {W}x{H}: game {S(game)}, submit {S(submit)}, main {S(main)}, render thread {S(render)}, gpu {S(gpu)}, frame {S(frame)} ms; drawn at {on.width}x{on.height} with {on.msaaSamples}x MSAA in {on.format}; {Drawn}; {actors} actors besides the player, {ids.Count} frames, {GpuClock.Read(ids[^1]).buffers} command buffers, load average {load:0}, heat {GpuClock.Thermal}"); Picture(t, $"match_{name}_{W}");
        }

        /// <summary>What the last frames drew, the largest number seen. One picture per frame only.</summary>
        protected class Counts
        {
            readonly ProfilerRecorder[] _r = new[] { "Draw Calls Count", "SetPass Calls Count", "Triangles Count", "Shadow Casters Count" }.Select(x => ProfilerRecorder.StartNew(ProfilerCategory.Render, x)).ToArray(); public readonly long[] Most = new long[4];
            public void Reset() => Array.Clear(Most, 0, 4);
            public void Take() { for (var i = 0; i < 4; i++) Most[i] = Math.Max(Most[i], _r[i].LastValue); }
            public override string ToString() => $"up to {Most[0]} draws, {Most[1]} set-pass, {Most[2] / 1000}k triangles, {Most[3]} shadow casters";
        }
        protected static int Alive() { var n = 0; foreach (var a in Actor.All) if (a.IsAlive && !a.IsLocalPlayer) n++; return n; }
        protected static float Q(List<float> v, float q) { if (v.Count == 0) return 0; var s = v.OrderBy(x => x).ToList(); return s[(int)((s.Count - 1) * q)]; }
        /// <summary>
        /// Overlay canvases need a screen, which a windowless app does not have. Here a camera of their own draws them, straight into the finished picture and at full size. URP makes such a camera wipe the picture first, and the camera itself takes main thread time that the real game
        /// does not spend, so it stays out of the numbers of the match; CostCheck measures it apart, with and without content. Laying out and batching the canvases is in "game" and "submit" either way.
        /// </summary>
        void Hud()
        {
            Ui = new GameObject("PerfUi").AddComponent<Camera>(); Ui.enabled = false; Ui.cullingMask = 1 << Layers.Viewmodel; Ui.orthographic = true; Ui.nearClipPlane = 0.1f; Ui.farClipPlane = 10; Ui.clearFlags = CameraClearFlags.Nothing; Ui.allowMSAA = false; Ui.allowHDR = false; Ui.useOcclusionCulling = false; Ui.transform.position = new Vector3(0, -5000, 0);
            var d = Ui.GetUniversalAdditionalCameraData(); d.SetRenderer(1); d.renderShadows = false; d.renderPostProcessing = false; d.requiresColorOption = d.requiresDepthOption = CameraOverrideOption.Off;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { foreach (var x in c.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = Layers.Viewmodel; c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = Ui; c.planeDistance = 1; }
        }
    }
}
