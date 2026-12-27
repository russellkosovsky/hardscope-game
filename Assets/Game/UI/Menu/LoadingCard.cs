using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>
    /// The picture between two scenes: where you are going, what you will play, one thing worth knowing on the device in your hands. The rule under the title is the progress line: it follows the clock, for as long as this map took last time on this Mac.
    /// It is up in the frame of the click, the scene then loads as fast as the Mac can, and nothing is ever waited for but the first slow frames of the new scene.
    /// </summary>
    public class LoadingCard : MonoBehaviour
    {
        static LoadingCard _i; Canvas _canvas; CanvasGroup _fade; Image _picture; AspectRatioFitter _cover; Shape _low; TextMeshProUGUI _name, _worn, _mark, _mode, _tip; RectTransform _rule, _post; KeyHint _key; bool _up; AsyncOperation _op; string _scene, _then; float _progress, _share, _expect = 1, _began, _seen; bool _all; const float M = 72, Post = 64;
        /// <summary>From the click until the new scene is in full view. No input reaches the menus or the player meanwhile.</summary>
        public static bool Up => _i && _i._up;
        /// <summary>Where the line is, for tests.</summary>
        public static float Progress => _i ? _i._progress : 0;
        /// <summary>
        /// Where the line belongs after this share of the usual time: even up to three quarters, then slower and slower. It never arrives by itself, so it still moves when a load takes many times as long.
        /// (What Unity calls progress is at nine tenths after a blink; the rest, programs for the GPU, bringing the scene up, sweeping out the last one, is what takes the time.)
        /// </summary>
        public static float Line(float share) => share <= 0.75f ? Mathf.Max(0, share) : 1 - 0.25f / (1 + (share - 0.75f) / 0.25f);
        /// <summary>Seconds for a scene that was never loaded on this Mac.</summary>
        static float Guess(string scene) => scene == GameSession.MenuScene ? 1 : scene == "ZM_WhiteHouse" ? 9 : 3;
        /// <summary>This much is certainly done: the line goes on from there. Never back.</summary>
        void Reached(float share) => _share = Mathf.Max(_share, share);
        void Update()
        {
            if (!_up) return; var now = Time.realtimeSinceStartup; _share += (now - _seen) / _expect; _seen = now; Set(Mathf.MoveTowards(_progress, _all ? 1 : Line(_share), UiTime.Delta * 2.5f)); // what it is behind it makes up quickly, but never in one jump
        }

        /// <summary>Sends every GameSession.Start, Restart and ToMenu through the card. Scripted runs that count on the next scene being there two frames later leave it out.</summary>
        public static void Install() => GameSession.Loader = Go;
        public static void Go(string scene)
        {
            if (!Play.CanLoad(scene)) { SceneManager.LoadScene(scene); return; } // says what is wrong in the log
            var c = Get(); if (c._op is { isDone: false }) { c._then = scene == c._scene ? null : scene; return; } // a second click must not start a second load; another destination has its turn afterwards
            c.StopAllCoroutines(); c.Begin(scene);
        }
        static LoadingCard Get() { if (_i) return _i; var go = new GameObject("Loading"); DontDestroyOnLoad(go); _i = go.AddComponent<LoadingCard>(); _i.Build(); return _i; }
        void OnEnable() => SceneManager.sceneLoaded += OnScene;
        void OnDisable() => SceneManager.sceneLoaded -= OnScene;
        void OnScene(Scene s, LoadSceneMode m) { if (_up && m == LoadSceneMode.Single) Time.timeScale = 1f; }

        void Build()
        {
            _canvas = Ui.Root("LoadingCard", 200, false, true); _canvas.transform.SetParent(transform, false); var r = Ui.Fill(Ui.Rect(_canvas.transform, "Root")); _fade = r.Fader(); var stop = Ui.Add<HitArea>(r, "Stop", Color.clear); stop.Fill(); stop.raycastTarget = true; Ui.Box(r, "Dark", new Color(0.018f, 0.022f, 0.024f)).Fill(-4, -4, -4, -4);
            _picture = Ui.Add<Image>(r, "Picture", new Color(0.86f, 0.86f, 0.86f)); _picture.Place(Ui.Center, Vector2.zero, Vector2.zero); _cover = _picture.gameObject.AddComponent<AspectRatioFitter>(); _cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; _low = Ui.Gradient(r, "Shade", Style.Ink.A(0.97f), Style.Ink.A(0), true); _low.Fill(-4, -4, -4); _low.rectTransform.anchorMax = new Vector2(1, 0.62f);
            _mark = Ui.Text(r, "Mark", "HARDSCOPE", 108, Style.Paper, Face.Display); _mark.characterSpacing = -1; _name = Ui.Text(r, "Name", "", 112, Style.Paper, Face.Display); _worn = Ui.Text(r, "WornName", "", 112, Style.Bone, Face.Display, TextAlignmentOptions.CaplineLeft, true, true); foreach (var t in new[] { _name, _worn }) t.Place(Ui.BottomLeft, new Vector2(M - 4, 226), new Vector2(1200, 110)); _mode = Ui.Text(r, "Mode", "", 30, Style.Paper); _mode.Place(Ui.BottomLeft, new Vector2(M, 178), new Vector2(1200, 34));
            _rule = Ui.Rect(r, "Rule"); var hair = Ui.Line(_rule, "Hair", Style.Paper.A(0.45f)); hair.rectTransform.anchorMin = Ui.Left; hair.rectTransform.anchorMax = Ui.Right; hair.rectTransform.sizeDelta = new Vector2(0, 1.4f); var post = Ui.Line(_rule, "Post", Style.Amber); _post = post.rectTransform; _post.pivot = Ui.Left; _post.anchorMin = Ui.Left; _post.sizeDelta = new Vector2(0, 7);
            _key = new KeyHint(r, 40); _key.Rect.Place(Ui.BottomLeft, new Vector2(M, 62), new Vector2(40, 40)); _tip = Ui.Text(r, "Tip", "", 25, Style.Paper); _canvas.enabled = false;
        }

        /// <summary>Puts the card up for this scene without loading anything. Pictures use it too.</summary>
        public static void Show(string scene) { var c = Get(); c.Dress(scene); c._fade.alpha = 1; c._canvas.enabled = true; }
        public static void Hide() { if (_i) _i._canvas.enabled = _i._up = false; }

        void Dress(string scene)
        {
            var menu = scene == GameSession.MenuScene; var range = scene == MenuHooks.PracticeScene; var c = GameSession.Config; var entry = Play.Entry(scene); var zombies = !menu && !range && c.mode == GameMode.Zombies; var art = menu ? null : range ? UiTheme.I.range : entry?.preview;
            _picture.sprite = art; _picture.enabled = art; if (art) _cover.aspectRatio = Play.Shape(art); _low.enabled = !menu; _mark.enabled = menu; _name.enabled = !menu && !zombies; _worn.enabled = zombies; _name.text = _worn.text = menu ? "" : range ? "Firing range" : entry != null ? entry.displayName : scene;
            _mode.text = menu ? "" : range ? "Targets, every gun, no pressure" : zombies ? GameSettings.Data.Record(scene, Online.Active).round is > 0 and var best ? $"Zombies, best round {(Online.Active ? "together " : "")}{best}" : "Zombies" : Play.ModeName(c.mode) + (c.scoreLimit > 0 ? $", first to {c.scoreLimit}" : ""); _mode.color = zombies ? Style.Bone : Style.Paper;
            // To the menu: the name and its rule stand exactly where the main menu will show them.
            if (menu) { _mark.Place(Ui.TopLeft, new Vector2(M - 4, -92), new Vector2(700, 100)); _rule.Place(Ui.TopLeft, new Vector2(0, -206), new Vector2(M + 560, 7)); }
            else { _rule.anchorMin = Vector2.zero; _rule.anchorMax = new Vector2(1, 0); _rule.pivot = Ui.Bottom; _rule.offsetMin = new Vector2(0, 130); _rule.offsetMax = new Vector2(-M, 137); }
            _post.GetComponent<Shape>().color = zombies ? Style.Blood : Style.Amber; var (action, text) = menu ? (null, "") : Tips.Next(range, zombies, c.mode); var keyed = action != null; _key.Rect.Show(keyed); if (keyed) { _key.Set(action); _key.Tint(zombies ? Style.Bone : Style.Paper); }
            _tip.text = text; _tip.color = zombies ? Style.Bone : Style.Paper; _tip.Place(Ui.BottomLeft, new Vector2(M + (keyed ? _key.Width + 20 : 0), 68), new Vector2(1300, 28)); Set(0);
        }
        void Set(float p) { _progress = p; var start = (_mark.enabled ? 110 : M + Post); var w = _rule.rect.width; if (w > start) _post.sizeDelta = new Vector2(Mathf.Lerp(start, w, p), 7); }

        void Begin(string scene)
        {
            _up = true; _scene = scene; _all = false; _share = 0; _expect = Play.LoadedIn(scene) is > 0.2f and var last ? last : Guess(scene); _began = _seen = Time.realtimeSinceStartup; Show(scene); if (!MenuHost.I.InMenuScene) Time.timeScale = 0f; // the match being left stands still and falls silent behind the card
            StartCoroutine(Load(scene));
        }
        IEnumerator Load(string scene)
        {
            yield return null; // the card is on screen before the work starts
            var usual = Application.backgroundLoadingPriority; Application.backgroundLoadingPriority = ThreadPriority.High; _op = SceneManager.LoadSceneAsync(scene); _op.allowSceneActivation = false; while (_op.progress < 0.9f) { Reached(_op.progress / 0.9f * 0.1f); yield return null; }
            yield return Prepare(scene); _op.allowSceneActivation = true;
            while (!_op.isDone) yield return null; // Unity switches scenes
            Application.backgroundLoadingPriority = usual; if (_then is { } next) { _then = null; Begin(next); yield break; } Reached(0.6f); for (var i = 0; i < 3; i++) yield return null; // the first frames of a map are slow: let them pass unseen
            yield return Resources.UnloadUnusedAssets(); // Unity's own sweep came during the switch, when the HUD still knew the old match: without this one its soldiers and guns stay in memory until the next load
            Play.KeepLoad(scene, Time.realtimeSinceStartup - _began); Reached(0.9f); yield return Others(scene); _all = true;
            for (var a = 1f; a > 0; a -= UiTime.Delta / 0.2f) { _fade.alpha = Ease.InOut(a); yield return null; } _canvas.enabled = _up = false;
        }
        /// <summary>With other people: the card stays until everybody has the map in, and says who has not. Never longer than half a minute; the class picker is behind it.</summary>
        IEnumerator Others(string scene)
        {
            for (var t = 0f; t < 30f && scene != GameSession.MenuScene && Online.Current is { State: OnlineState.Loading } && Online.Active; t += Time.unscaledDeltaTime)
            {
                if (Together.Late() is { Length: > 0 } late) Say(late); yield return null;
            }
        }
        /// <summary>A plain line where the tip was.</summary>
        void Say(string s) { if (_tip.text == s) return; _key.Rect.Show(false); _tip.text = s; _tip.Place(Ui.BottomLeft, new Vector2(M, 68), new Vector2(1300, 28)); }

        /// <summary>
        /// The Mac compiles GPU programs the first time it sees them; without waiting here the first match would stutter. Before the new scene comes up, because its first picture would ask for all of them at once. Takes seconds once, nothing afterwards, and the card says so when it lasts.
        /// Never longer than 25 seconds: what is missing then goes on being made while the match runs.
        /// </summary>
        IEnumerator Prepare(string scene)
        {
            var from = Time.realtimeSinceStartup; var said = scene == GameSession.MenuScene;
            while (GameSession.Preparing is { } share && share(scene) is var done and < 1f && Time.realtimeSinceStartup - from < 25f)
            {
                Reached(0.1f + 0.3f * done);
                if (!said && Time.realtimeSinceStartup - from > 0.35f) { said = true; Say("Preparing this map. Only the first time."); }
                yield return null;
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => _i = null;
    }

    /// <summary>One useful line per load, in the words of the device in use, and never the same twice in a row.</summary>
    public static class Tips
    {
        const string Key = "hardscope.tip";
        static readonly (string action, string text)[] Anywhere =
        {
            ("crouch", "Crouch while you sprint to slide. Jump out of the slide and you keep the speed."), ("swap", "Swap weapons right after a bolt-action shot. It skips the bolt."), ("sprint", "Hold it while scoped to steady your aim."), ("lethal", "Hold a frag to cook it. Let go to throw."), (null, "A scope is dead accurate the moment it opens. Fire then."), (null, "Bullets go through wood and thin metal, and through one man into the next.")
        };
        static readonly (string, string)[] Pad = { ("pad_flick", "A fast flick turns you right round. Touch the pad to stop."), ("pad_edge", "Rest a finger at the edge of the pad and you keep turning.") };
        static readonly (string, string)[] Match = { (null, "Three kills in a row earn Recon, five a mortar strike, seven a gunship.") };
        static readonly (string, string)[] Zombies =
        {
            (null, "A headshot kill pays 100 points, a knife kill 130."), ("use", "Hold it at a window to board it up again. Every plank pays."), (null, "Leave one of them alive at the end of a round and go shopping."), (null, "The machines need power. Find the switch."), (null, "Keep them behind you, all in one crowd. Never let them stand between you and the door.")
        };
        /// <summary>The scheme the player aims with, in one line.</summary>
        static (string, string) Aim() => InputHints.Device != Device.Trackpad ? ("aim", "Hold it to aim, let go to run.") : GameSettings.Data.trackpadScheme switch
        {
            TrackpadScheme.TwoFinger => ("aim", "Rest a second finger to aim, press to fire, lift it to lower the sights."), TrackpadScheme.Squeeze => ("fire", "Press to aim, press harder to fire. One squeeze is a quickscope."), TrackpadScheme.Toggle => ("aim", "Tap with two fingers to raise the sights, press to fire."), _ => ("aim", "Hold it to raise the sights, press the pad to fire.")
        };
        public static (string action, string text) Next(bool range, bool zombies, GameMode mode)
        {
            var all = new System.Collections.Generic.List<(string, string)>(); var pad = InputHints.Device == Device.Trackpad; if (zombies) all.AddRange(Zombies); all.Add(Aim()); if (!zombies || range) all.AddRange(Anywhere); if (pad) foreach (var p in Pad) if (p.Item1 == "pad_flick" ? GameSettings.Data.trackpadCoast : GameSettings.Data.trackpadEdgeGlide) all.Add(p);
            if (!zombies && !range) { if (mode is not (GameMode.GunGame or GameMode.SnipersOnly)) all.AddRange(Match); if (mode == GameMode.Domination) all.Insert(0, (null, "Flags score for as long as you hold them. Two are enough to win.")); if (mode == GameMode.GunGame) all.Insert(0, (null, "Every kill is a new gun. A knife takes one away from its victim.")); }
            var n = PlayerPrefs.GetInt(Key, 0); if (GameSettings.Persist) PlayerPrefs.SetInt(Key, n + 1); return all[n % all.Count];
        }
    }
}
