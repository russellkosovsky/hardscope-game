using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// Films and stills for the owner's visual review, see docs/REVIEW_REEL.md.
    ///   yield return t.Film("G01", "P9: raise, aim, fire, reload", 8);     films 8 seconds and waits for them
    ///   t.Film("G02", "Carbine: the same", 8);                              films 8 seconds while the script goes on
    ///   var film = t.Film("G03", "Longbow: quickscope"); ... film.Cut();    films until you say so
    ///   yield return t.Still("G04", "Every gun on the bench");              one picture
    /// Without a camera it shows what the player sees, whatever camera that is at the moment. hud: with the HUD on top; a sniper's scope is part of the HUD.
    /// </summary>
    public static class Reel
    {
        /// <summary>The owner's screen is 3456 x 2234. Stills are drawn exactly like that, films in the same shape at 60 pictures a second of game time.</summary>
        public const int Width = 1600, Height = 1034, Rate = 60, StillWidth = 3456, StillHeight = 2234;
        static readonly string Only = ScenarioRunner.Arg("-hsReelOnly");

        /// <summary>False when somebody shoots only a few numbers (--only G03,G07) and this is none of them: skip its preparations.</summary>
        public static bool Wants(this ScenarioRunner t, string number) => Only == null || Only.Split(',').Contains(number);
        public static FilmClip Film(this ScenarioRunner t, string number, string title, float seconds = 0, Camera cam = null, bool hud = false, string look = "") => new(t, new Info(t, "clip", number, title, look, hud), cam, Mathf.RoundToInt(seconds * Rate));
        public static FilmClip Still(this ScenarioRunner t, string number, string title, Camera cam = null, bool hud = false, string look = "") => new(t, new Info(t, "still", number, title, look, hud), cam, 2);
        /// <summary>A camera of its own for a film or still, and from now on the eyes of the game (fog, effects and sound follow Local.View). Move it with Aim.</summary>
        public static Camera Eye(Vector3 from, Vector3 at, float fov = 50) { var c = new GameObject("ReelEye").AddComponent<Camera>(); c.enabled = false; c.nearClipPlane = 0.05f; c.farClipPlane = 1500; c.GetUniversalAdditionalCameraData().renderPostProcessing = true; c.Aim(from, at, fov); return Local.View = c; }
        public static void Aim(this Camera c, Vector3 from, Vector3 at, float fov = 0) { c.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from)); if (fov > 0) c.fieldOfView = fov; }
        /// <summary>Where the pictures go: --reel sends them to the owner's page, otherwise they stay with the report.</summary>
        public static string Folder(ScenarioRunner t) { var d = Path.GetFullPath(ScenarioRunner.Arg("-hsReel", t.OutDir)); Directory.CreateDirectory(d); return d; }

        /// <summary>What the page and the agents know about a picture. Lies beside it as number.json.</summary>
        [Serializable] public class Info
        {
            public string number, title, look, kind, file, small, poster, reel, commit, build, scenario, scene, tier, shot; public float seconds; public int pictures, width, height; public bool hud;
            public Info(ScenarioRunner t, string kind, string number, string title, string look, bool hud)
            {
                var clip = kind == "clip"; this.kind = kind; this.number = number; this.title = title; this.look = look ?? ""; this.hud = hud; (width, height) = clip ? (Width, Height) : (StillWidth, StillHeight); file = number + (clip ? ".mp4" : ".jpg"); small = number + (clip ? "_small.mp4" : "_small.jpg"); poster = clip ? number + ".jpg" : small;
                reel = Path.GetFileName(Folder(t)); commit = ScenarioRunner.Arg("-hsCommit", ""); build = ScenarioRunner.Arg("-hsBuild", ""); scenario = ScenarioRunner.Arg("-scenario", ""); scene = SceneManager.GetActiveScene().name; tier = QualitySettings.names[QualitySettings.GetQualityLevel()]; shot = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
            }
        }
    }

    /// <summary>A film or a still that is being taken. `yield return` it to wait for its end, Cut() ends a film now.</summary>
    public sealed class FilmClip : IEnumerator
    {
        /// <summary>Reflections and fog build up over several pictures of the same camera. In the game they always have, here the first picture has to wait for them.</summary>
        public static int Settle = 16;
        const int Most = 60 * Reel.Rate; static readonly List<FilmClip> Rolling = new(); static float _step;
        readonly ScenarioRunner _t; readonly Reel.Info _info; readonly Camera _cam; readonly int _want; readonly string _to; readonly bool _still; readonly Process _tool; readonly RenderTexture _light, _shown; readonly Capture.Overlays _hud;
        readonly Queue<Coming> _coming = new(); readonly Stack<Coming> _free = new(); Camera _on; RenderTexture _old; Matrix4x4 _from; int _n; string _broken;
        /// <summary>A picture on its way back from the GPU. The request itself forgets how it went one frame after it is done, so that is noted here.</summary>
        sealed class Coming { public NativeArray<byte> Data = new(Reel.Width * Reel.Height * 4, Allocator.Persistent, NativeArrayOptions.UninitializedMemory); public AsyncGPUReadbackRequest Request; public bool Back, Bad; }
        public bool Done { get; private set; }
        /// <summary>A cut inside a film: while true no pictures are taken. Change the gun, the place or the camera meanwhile. The seconds of a film are those that are seen.</summary>
        public bool Hold { get => _hold; set { _hold = value; if (value) _fresh = true; } } bool _hold, _fresh = true;
        bool IEnumerator.MoveNext() => !Done; object IEnumerator.Current => null; void IEnumerator.Reset() { }

        internal FilmClip(ScenarioRunner t, Reel.Info info, Camera cam, int want)
        {
            _t = t; _info = info; _cam = cam; _want = want; _still = info.kind == "still"; if (!t.Wants(info.number)) { Done = true; return; }
            _to = Reel.Folder(t); File.Delete(Path.Combine(_to, info.number + ".json")); _light = Capture.Target(info.width, info.height); _shown = Capture.Shown(info.width, info.height); if (info.hud) _hud = new Capture.Overlays(info.width, info.height);
            if (!_still) _tool = Process.Start(new ProcessStartInfo(ScenarioRunner.Arg("-hsFilm", Path.GetFullPath(Application.dataPath + "/../Tools/review/film")), $"encode \"{Path.Combine(_to, info.file)}\" {info.width} {info.height} {Reel.Rate}") { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardError = true });
            if (Rolling.Count == 0) { _step = Time.captureDeltaTime; Time.captureDeltaTime = 1f / Reel.Rate; } Rolling.Add(this); Look(); if (_on) _from = _on.transform.localToWorldMatrix;
        }

        /// <summary>The camera draws into our picture from now on, so that scripts that ask it where something is on the screen get the right answer too. Without a window it would think the screen is 640 x 480.</summary>
        void Look()
        {
            var cam = _cam ? _cam : Local.View ? Local.View : Camera.main; if (cam == _on) return; Leave(); _on = cam; if (!cam) return;
            _old = cam.targetTexture; cam.targetTexture = _light; foreach (var c in Stack(cam)) c.aspect = _light.width / (float)_light.height;
        }
        void Leave() { if (_on) { _on.targetTexture = _old; foreach (var c in Stack(_on)) c.ResetAspect(); } _on = null; }
        static IEnumerable<Camera> Stack(Camera cam) => cam.GetUniversalAdditionalCameraData() is { renderType: CameraRenderType.Base } d && d.cameraStack is { } s ? s.Where(c => c) : Enumerable.Empty<Camera>();

        /// <summary>The pictures are taken where the engine itself would draw: after every script, animation and particle of the frame. ScenarioRunner calls this once, a frame before anything can be filmed.</summary>
        internal static void Hook()
        {
            var loop = PlayerLoop.GetCurrentPlayerLoop(); var i = Array.FindIndex(loop.subSystemList, s => s.type == typeof(PostLateUpdate)); var list = loop.subSystemList[i].subSystemList.ToList();
            list.Insert(list.FindIndex(s => s.type == typeof(PostLateUpdate.FinishFrameRendering)) + 1, new PlayerLoopSystem { type = typeof(FilmClip), updateDelegate = () => { foreach (var c in Rolling.ToArray()) c.Picture(); } }); loop.subSystemList[i].subSystemList = list.ToArray(); PlayerLoop.SetPlayerLoop(loop);
        }

        void Picture()
        {
            if (_hold) return; Look(); if (!_on) { _broken ??= "no camera"; Cut(); return; } if (Mathf.Abs(Time.captureDeltaTime * Reel.Rate - 1f) > 0.001f) _broken ??= "somebody changed Time.captureDeltaTime";
            if (_still && _n == 0 && _from != _on.transform.localToWorldMatrix && Rolling.Count(c => c._still && c._on == _on) > 1) _broken ??= "the camera went on before the picture was taken, write `yield return t.Still(...)`";
            // As many pixels as the game draws on the owner's screen, however wide the picture is: a still is as soft as it is there.
            var urp = UniversalRenderPipeline.asset; var scale = urp.renderScale; var on = _on.enabled; urp.renderScale = Mathf.Min(1f, Pixels() / _info.width); var other = _on.targetTexture; _on.targetTexture = _light;
            if (_still ? _n == _want - 1 : _fresh) for (var i = 1; i < Settle; i++) Capture.Draw(_on); _fresh = false; Capture.Draw(_on); _on.targetTexture = other; _on.enabled = on; urp.renderScale = scale; Capture.Finish(_light, _shown, _hud); _n++;
            if (_still) { if (_n == _want) Cut(); return; }
            var c = _free.Count > 0 ? _free.Pop() : new Coming(); c.Back = c.Bad = false; c.Request = AsyncGPUReadback.RequestIntoNativeArray(ref c.Data, _shown, 0, TextureFormat.BGRA32, r => { c.Back = true; c.Bad = r.hasError; }); _coming.Enqueue(c);
            while (_coming.Count > 3) Send(); if (_n == _want) Cut(); else if (_n == Most) { _broken ??= "nobody ended it after a minute"; Cut(); }
        }
        /// <summary>Width of what the game draws before it is enlarged to the owner's screen.</summary>
        static float Pixels() => Reel.StillWidth * GraphicsApplier.Scale(QualitySettings.GetQualityLevel(), Reel.StillWidth, Reel.StillHeight, GameSettings.Data.renderScale);

        void Send()
        {
            var c = _coming.Dequeue(); if (!c.Back) c.Request.WaitForCompletion(); _free.Push(c); if (c.Bad || !c.Back) _broken ??= "a picture did not come back from the GPU"; if (_broken != null) return;
            try { _tool.StandardInput.BaseStream.Write(c.Data.AsReadOnlySpan()); } catch (IOException) { _broken = "the film tool stopped"; }
        }

        public void Cut()
        {
            if (Done) return; Done = true; Rolling.Remove(this); if (Rolling.Count == 0) Time.captureDeltaTime = _step; Leave(); _hud?.Dispose(); var said = "";
            if (_still) { if (_broken == null) Develop(); }
            else
            {
                while (_coming.Count > 0) Send(); while (_free.Count > 0) _free.Pop().Data.Dispose(); _info.pictures = _n; _info.seconds = _n / (float)Reel.Rate;
                try { _tool.StandardInput.Close(); } catch (IOException) { } said = _tool.StandardError.ReadToEnd(); _tool.WaitForExit(); if (_tool.ExitCode != 0) _broken ??= "the film tool"; _tool.Dispose();
            }
            foreach (var rt in new[] { _light, _shown }) { rt.Release(); Object.DestroyImmediate(rt); }
            if (_broken != null) { _t.Fail($"{_info.kind} {_info.number}: {_broken} {said}"); return; }
            File.WriteAllText(Path.Combine(_to, _info.number + ".json"), JsonUtility.ToJson(_info, true) + "\n"); _t.Log($"{_info.kind} {_info.number} {_info.title}" + (_still ? "" : $", {_info.seconds:0.0} s"));
        }
        void Develop()
        {
            var tex = Capture.Read(_shown, true); tex.filterMode = FilterMode.Trilinear; File.WriteAllBytes(Path.Combine(_to, _info.file), tex.EncodeToJPG(95)); var rt = Capture.Shown(1024, 1024 * _info.height / _info.width); Graphics.Blit(tex, rt); var small = Capture.Read(rt, false); File.WriteAllBytes(Path.Combine(_to, _info.small), small.EncodeToJPG(88));
            Object.DestroyImmediate(tex); Object.DestroyImmediate(small); rt.Release(); Object.DestroyImmediate(rt);
        }
        /// <summary>Ends every film that is still running.</summary>
        public static void CutAll() { foreach (var c in Rolling.ToArray()) c.Cut(); }
    }
}
