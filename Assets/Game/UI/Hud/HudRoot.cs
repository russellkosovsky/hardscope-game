using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>One part of the HUD. Tick runs once per frame; Track runs just before the canvas renders, after every camera has moved.</summary>
    public abstract class HudPart
    {
        public abstract void Tick(float dt);
        public virtual void Track(Camera cam, Vector2 screen) { }
        public virtual void Listen() { }
        public virtual void Unlisten() { }
        /// <summary>New life, new match: drop anything still on screen.</summary>
        public virtual void Clear() { }
    }

    /// <summary>The heads-up display. Creates itself, shows whenever HudState.Visible, reads HudState, Match and GameEvents, never writes them.</summary>
    public class HudRoot : MonoBehaviour
    {
        public static HudRoot I { get; private set; }
        readonly List<HudPart> _parts = new(); readonly List<CanvasRenderer> _grounds = new(); float _dark = 1; Canvas _canvas; RectTransform _scoped, _mine, _always; CanvasGroup _scopedFade, _mineFade; bool _shown; IMatch _match; float _aspect;
        public Canvas Canvas => _canvas;

        void Awake() { I = this; Build(); }
        void OnDestroy() { if (I == this) I = null; }

        void Build()
        {
            _canvas = Ui.Root("Hud", 10, true, false); _canvas.transform.SetParent(transform, false); var root = _canvas.transform;
            Add(new HurtOverlay(Ui.Group(root, "Overlay")));
            _always = Ui.Fill(Ui.Rect(root, "Always")); _scoped = Ui.Fill(Ui.Rect(root, "HiddenWhileScoped")); _scopedFade = _scoped.Fader(); _scopedFade.blocksRaycasts = false;
            // Hidden while looking through a scope.
            Add(new Minimap(Ui.Group(_scoped, "Map"))); var quiet = Ui.Group(_scoped, "Status"); Add(new ScoreBar(quiet)); Add(new StanceBlock(quiet)); Add(new StreakScale(quiet)); Add(new ObjectiveMarkers(Ui.Group(_scoped, "Objectives")));
            var zm = Ui.Group(_scoped, "Zombies"); Add(new RoundTally(zm)); var boss = Ui.Group(_scoped, "Boss"); Add(new BossPlate(boss, 0)); Add(new BossPlate(boss, 1)); Add(new PointsBlock(Ui.Group(_scoped, "Points"))); Add(new PerkRow(zm)); Add(new PowerUpRow(Ui.Group(_scoped, "PowerUps"))); Add(new MatesPart(Ui.Group(_scoped, "Mates"), Ui.Group(_scoped, "Mate marks")));
            // Hidden while looking through somebody else's eyes.
            _mine = Ui.Fill(Ui.Rect(root, "Mine")); _mineFade = _mine.Fader(); _mineFade.blocksRaycasts = false; _mine.SetSiblingIndex(_always.GetSiblingIndex()); Add(new AmmoBlock(Ui.Group(_mine, "Ammo"))); Add(new EmberPart(Ui.Group(_mine, "Ember"))); Add(new AimPart(Ui.Group(_mine, "Aim")));
            // Always there.
            Add(new KillFeed(Ui.Group(_always, "Feed"))); Add(new ScorePops(Ui.Group(_always, "Rewards"))); var msg = Ui.Group(_always, "Messages"); Add(new PromptPart(msg)); Add(new ScopeHints(msg)); Add(new Banner(msg)); Add(new CountdownPart(msg)); Add(new DeathPanel(msg)); Add(new DownedPanel(msg)); Add(new FpsCounter(Ui.Group(_always, "Fps")));
            _always.SetAsLastSibling(); _canvas.enabled = false; // nobody's shade falls on the words of another
            foreach (var s in _canvas.GetComponentsInChildren<Shape>(true)) if (s.name == "Ground") _grounds.Add(s.canvasRenderer);
        }
        void Add(HudPart p) => _parts.Add(p);
        public T Part<T>() where T : HudPart { foreach (var p in _parts) if (p is T t) return t; return null; }

        void OnEnable() { foreach (var p in _parts) p.Listen(); Canvas.preWillRenderCanvases += Track; }
        void OnDisable() { foreach (var p in _parts) p.Unlisten(); Canvas.preWillRenderCanvases -= Track; }

        /// <summary>The kill cam and the final replay show another man's view: crosshair, ammunition and map would be about the wrong one.</summary>
        static bool Elsewhere => Local.Player != null && Local.Player.Camera && Local.View && Local.View != Local.Player.Camera;

        static readonly Unity.Profiling.ProfilerMarker TickMark = new("Hud.Tick"), TrackMark = new("Hud.Track");
        void Update()
        {
            var show = HudState.Visible && UiTheme.I && !UiState.MenuOpen && !(Match.Current is { Phase: MatchPhase.Ended });
            var on = show && !(UiRoot.I && UiRoot.I.Board.Open); if (_canvas.enabled != on) _canvas.enabled = on; if (show != _shown) { _shown = show; if (!UiState.MenuOpen) foreach (var p in _parts) p.Clear(); }
            if (Match.Current != _match) { _match = Match.Current; foreach (var p in _parts) p.Clear(); } // also in the menu: whoever still knew the old match would keep its soldiers in memory
            if (!show) return;
            using (TickMark.Auto())
            {
                var dt = Time.deltaTime; var away = Elsewhere; var hide = HudState.ScopeOverlay || away; _scopedFade.Alpha(Mathf.MoveTowards(_scopedFade.alpha, hide ? 0 : 1, dt / (hide ? 0.06f : 0.14f))); _mineFade.Alpha(Mathf.MoveTowards(_mineFade.alpha, away || HudState.Out ? 0 : 1, dt / 0.08f));
                foreach (var p in _parts) p.Tick(dt);
                // Blinded, there is nothing the words must stand out from: their shades would be smudges on the white.
                var dark = 1 - Ease.InOut(Ease.Ramp(HudState.FlashAmount, 0.1f, 0.6f)); if (dark != _dark) { _dark = dark; foreach (var g in _grounds) g.SetAlpha(dark); }
            }
        }

        void Track()
        {
            if (!_shown) return; var r = ((RectTransform)_canvas.transform).rect; if (r.height < 1) return;
            using (TrackMark.Auto())
            {
                // On very wide screens the corners stay within reach of the eye.
                var aspect = r.width / r.height; if (Mathf.Abs(aspect - _aspect) > 0.001f) { _aspect = aspect; var pad = Mathf.Max(0, (r.width - r.height * 2f) * 0.5f); _scoped.Fill(pad, 0, pad); _mine.Fill(pad, 0, pad); _always.Fill(pad, 0, pad); }
                var cam = Local.View ? Local.View : Camera.main; if (cam) foreach (var p in _parts) p.Track(cam, r.size);
            }
        }
    }
}
