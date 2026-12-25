using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The trackpad as the game sees it. Installed before the first scene loads. Touches are read once per frame, at the first question anyone asks,
    /// so look, aim and fire always belong to the same instant and the newest touch.
    /// </summary>
    public sealed class TrackpadService : ITrackpad
    {
        public static TrackpadService Instance { get; private set; }
        public readonly AimEngine Aim = new(); public readonly AimHelp Help = new(); public readonly PadStats Stats = new();
        public PadReader Reader { get; private set; }
        public ITouchSource Source { get; private set; }

        int _frame = -1; bool _available, _menu, _blocking, _consumed; double _nextScan; TrackpadScheme _scheme = (TrackpadScheme)(-1); LookContext _context; double _clickDue = -1; bool _heldBefore; int _deep = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            Instance = new TrackpadService(); Hardscope.Trackpad.Current = Instance;
            // Unattended runs must not listen to whoever happens to use the pad.
            if (!Application.isBatchMode) Instance.Connect(NativePad.Open());
            var go = new GameObject("Trackpad"); UnityEngine.Object.DontDestroyOnLoad(go); go.AddComponent<TrackpadDriver>();
        }

        TrackpadService()
        {
            GameSettings.Changed += Apply; Apply(); Aim.Trigger.Finished += Stats.OnPress; Aim.Trigger.SystemClicked += Stats.OnSystemClick; Aim.Jitter += Stats.OnJitter; Aim.Left += Stats.OnLeft; Stats.Clear(Aim);
            GameEvents.PhaseChanged += p => { if (p == MatchPhase.Ended) Summary(); else if (p == MatchPhase.Playing) Stats.Clear(Aim); }; UnityEngine.SceneManagement.SceneManager.sceneUnloaded += _ => Summary();
            GameEvents.ShotFired += e => { if (Mine(e.Shooter)) _clickDue = -1; };
            // What we do to others is felt from here; our own shots come from the player module, what is done to us from the impact module.
            GameEvents.ActorDamaged += e => { if (Mine(e.Info.Attacker) && !Mine(e.Victim) && !e.Killed) Hardscope.Haptics.Play(e.Info.Zone == HitZone.Head ? HapticKind.HitHead : HapticKind.Hit, 1f, e.Info.Weapon); };
            GameEvents.ActorKilled += e => { if (Mine(e.Killer) && !Mine(e.Victim)) Hardscope.Haptics.Play(HapticKind.Kill, 1f, e.Final.Weapon); if (Mine(e.Victim)) Aim.CancelToggle(); };
            Aim.Shaking = t => Engine != null && Engine.Shaking(Source is NativePad ? t : Time.realtimeSinceStartupAsDouble - (Source.Now - t));
        }
        static IHaptics Engine => Hardscope.Haptics.Current;
        static bool Mine(Actor a) => a && a == Local.Actor;

        /// <summary>Reads fingers from here from now on. Tests and the range's demo hand pass their own source.</summary>
        public void Connect(ITouchSource source)
        {
            (Source as NativePad)?.Close(); Source = source; Reader = null; _available = false; _frame = -1; _scheme = (TrackpadScheme)(-1); if (source == null) return;
            Aim.Reset(); Reader = new PadReader(source, Aim); if (source is NativePad pad) { Reader.Log = m => { PadLog.Write(m); Debug.Log("Trackpad: " + m); }; Describe(pad); Aim.Trigger.ClickForce = PlayerPrefs.GetFloat("pad.click", ForceTrigger.DefaultClick); Aim.Trigger.UsualRest = PlayerPrefs.GetFloat("pad.rest", ForceTrigger.DefaultRest); Reader.SetScale(PlayerPrefs.GetFloat("pad.mmPerCount"), PlayerPrefs.GetFloat("pad.mmPerPoint"), PlayerPrefs.GetFloat("pad.mmPerScroll")); }
            Scan(); Apply();
        }
        static void Describe(NativePad pad)
        {
            var i = pad.Status; PadLog.Write($"--- {Application.productName} {Application.version}, {SystemInfo.operatingSystem}, {SystemInfo.deviceModel}, {SystemInfo.processorType}");
            PadLog.Write($"framework {i.FrameworkLoaded}, pads {i.Devices}, built-in open {i.BuiltInOpen}, running {i.Running}, layout {i.StructVerified}, force {i.Force}, surface {i.Width:0.0} x {i.Height:0.0} mm, mouse {i.MouseAttached}");
        }
        void Scan() { if (Source == null) return; var had = _available; _available = Source.Present; var mm = Source.SizeMm; Aim.Width = mm.x; Aim.Height = mm.y; if (Aim.ForcePad != Source.Force) { Aim.ForcePad = Source.Force; Configure(Aim, GameSettings.Data, Source.Force); } if (this == Instance) { MenuHooks.TrackpadCalibrate = Available && Source.Force ? PadCalibrate.Open : null; MenuHooks.TrackpadForce = MenuHooks.TrackpadCalibrate == null ? null : ForceBar; } if (had != _available && Source is NativePad) PadLog.Write(_available ? "pad present" : "no pad"); }

        void Apply()
        {
            Configure(Aim, GameSettings.Data, Source is not { Force: false }); if (Source != null && _scheme != GameSettings.Data.trackpadScheme) { _scheme = GameSettings.Data.trackpadScheme; Reader.Restart(); }
        }
        /// <summary>Everything the settings page can change about the hand. force: the pad measures it.</summary>
        public static void Configure(AimEngine aim, SettingsData s, bool force)
        {
            // One click stage cannot both aim and fire, so a pad without force plays Two Finger.
            aim.Scheme = s.trackpadScheme == TrackpadScheme.Squeeze && !force ? TrackpadScheme.TwoFinger : s.trackpadScheme;
            aim.Speed = Mathf.Clamp(s.trackpadSpeed, 0.2f, 4f); aim.Precision = Mathf.Clamp(s.trackpadPrecision, 0f, 3f);
            aim.EdgeGlide = s.trackpadEdgeGlide; aim.Coast = s.trackpadCoast; aim.Flick = s.trackpadFlick; aim.SteadyPress = s.trackpadSteadyPress; aim.TapToFire = s.trackpadTapToFire;
            var k = aim.Trigger; k.Firmness = s.trackpadFirmness; k.CustomFire = s.trackpadFireForce; k.CustomRelease = s.trackpadReleaseForce; k.HandGives = s.trackpadPressForce;
            k.AimFirmness = s.trackpadAimFirmness; k.CustomAim = s.trackpadAimForce; k.CustomAimRelease = s.trackpadAimReleaseForce;
        }

        /// <summary>The trigger of the gun in hand; out of the Forge it pulls a little heavier. No gun: the player's own point.</summary>
        public static void Fit(ForceTrigger trigger, WeaponDef gun, bool upgraded) { var f = gun ? gun.Feel(upgraded) : new HandFeel(1f, 0f, 0f, 0f); trigger.GunWeight = Mathf.Clamp(f.Weight, 0.5f, 2f); trigger.GunReset = f.Reset; }

        public bool Available => _available && GameSettings.Data.pointer != 2;
        public bool Active { get { Sample(); return Available && Reader.PadInUse; } }
        public TrackpadScheme Scheme => Aim.Scheme;
        public WeaponDef Weapon => _context.Weapon;
        public ulong DeviceId => (Source as NativePad)?.DeviceId ?? 0;
        /// <summary>The Mac's own click is off because we asked for it.</summary>
        public bool ClickSilenced => Hardscope.Haptics.SystemClick is { Silenced: true };
        public bool AimHeld { get { Sample(); return Active && !_menu && Aim.AimHeld; } }
        public bool FireHeld { get { Sample(); return Active && !_menu && (Aim.FireHeld || Aim.FirePressed); } }
        public bool FirePressed { get { Sample(); return Active && !_menu && Aim.FirePressed; } }
        public bool ZoomToggled { get { Sample(); return Active && !_menu && Aim.ZoomToggled; } }

        void Sample()
        {
            if (_frame == Time.frameCount || Reader == null) return; _frame = Time.frameCount;
            if (!_consumed) Aim.Discard(); _consumed = false;
            if (_menu != UiState.MenuOpen) { _menu = UiState.MenuOpen; Reader.Restart(); }
            // The gun and its Forge flag change together in HudState. The context is a frame behind: with the new flag, the old gun would change its weight for that frame.
            Fit(Aim.Trigger, GameSettings.Data.trackpadWeaponTriggers && !_menu && _context.Weapon ? HudState.Weapon : null, HudState.Upgraded); Aim.Trigger.Silenced = ClickSilenced;
            var now = Source.Now; if (PadInHand()) Reader.StandDown(now);
            Aim.Scoped = _context.Scoped; Aim.Ads = _context.Ads; Aim.Begin(now); Reader.Read(now, GameSettings.Data.pointer);
            if (_menu) { _clickDue = -1; return; } // the engine keeps reading for the settings page, but nothing reaches the game
            // Our trigger breaks: the shot itself is what the finger feels. When no shot follows at once (waiting for the scope, empty, reloading) the press still clicks. Letting go ticks too, except in automatic fire.
            var held = Aim.Stage > 0; if (_clickDue >= 0 && Aim.Trigger.Healthy && !ShotIsNear()) Click(HapticKind.TriggerBreak); _clickDue = Aim.FirePressed && Active && !WillClickEmpty() ? now : -1;
            if (_heldBefore && !held && Aim.Trigger.Healthy && Active && !(_context.Weapon && _context.Weapon.fireMode is FireMode.Auto or FireMode.Stream)) Click(HapticKind.TriggerReset); _heldBefore = held;
        }
        /// <summary>Somebody picked up a gamepad: the trackpad steps back until a finger moves on it again. Sticks count from nearly half way, far beyond any drift.</summary>
        static bool PadInHand() { const float stick = 0.45f * 0.45f, pull = 0.4f; var g = UnityEngine.InputSystem.Gamepad.current; return g != null && (g.leftStick.value.sqrMagnitude > stick || g.rightStick.value.sqrMagnitude > stick || g.rightTrigger.value > pull || g.leftTrigger.value > pull || g.buttonSouth.isPressed || g.buttonEast.isPressed || g.buttonWest.isPressed || g.buttonNorth.isPressed); }
        /// <summary>The scope is a blink away from accurate and the buffered shot goes off then: one kick, not a click and a kick.</summary>
        bool ShotIsNear() { var w = _context.Weapon; return w && _context.CanFire && Aim.AimHeld && _context.Ads < w.accurateAt && (w.accurateAt - _context.Ads) * w.adsInTime < 0.06f; }
        /// <summary>The player module plays the dry fire of an empty gun; a trigger click on top would be one too many. Asked at the press itself: a frame later the gun is already reloading.</summary>
        static bool WillClickEmpty() => HudState.Weapon && HudState.MagSize > 0 && HudState.Mag <= 0 && !HudState.Reloading;
        void Click(HapticKind kind)
        {
            Hardscope.Haptics.Play(kind, 1f, HudState.Weapon);
        }
        /// <summary>For the settings page's live bar: force now and the point where the trigger breaks, as shares of the same scale.</summary>
        Vector2 ForceBar() { Sample(); var t = Aim.Trigger; if (Reader == null || !t.Healthy || !Aim.Touched) return Vector2.zero; var full = Mathf.Max(t.ClickForce * 1.6f, t.FirePoint * 1.3f); return new Vector2(Mathf.Clamp01(t.Over / full), t.FirePoint / full); }
        /// <summary>One line per match, on this Mac only.</summary>
        void Summary() { var line = Stats.Line(Aim, GameSettings.Data); if (line != null) { if (Source is NativePad) PadLog.Write(line); LastSummary = line; } Stats.Clear(Aim); }
        public string LastSummary { get; private set; }

        public Vector2 ConsumeLook(in LookContext c)
        {
            Sample(); _context = c; if (!Active || _consumed || _menu) return Vector2.zero; _consumed = true;
            var s = GameSettings.Data; var look = Aim.End(c.DeltaTime); if (s.invertY) look.y = -look.y;
            look *= Mathf.Lerp(1f, c.Scoped || c.Weapon && c.Weapon.scopeOverlay ? s.scopeSensitivity : s.adsSensitivity, c.Ads) / Mathf.Max(1f, c.Zoom);
            look = Help.Apply(c, look, Aim, s.trackpadAssist); Stats.Frame(Aim, look, Source.Now, c.DeltaTime, Reader.TouchAge); return look;
        }

        public Vector2 TurnInMenu(float dt, out bool down) { Sample(); down = false; if (!Active || _consumed || !_menu) return Vector2.zero; _consumed = true; return Aim.Turn(dt, out down); }

        /// <summary>Core only calls this when there is no haptics engine, and then there is nothing to play with.</summary>
        public void Haptic(HapticKind kind) { }

        /// <summary>Once per frame from the driver.</summary>
        public void Tick()
        {
            Silence(); if (Reader == null) return; Sample();
            var block = GameSettings.Data.trackpadBlockGestures && Active && !_menu && Local.Player != null && Application.isFocused && Cursor.lockState == CursorLockMode.Locked;
            if (block != _blocking) { _blocking = block; Source.BlockGestures(block); }
            if (Time.realtimeSinceStartupAsDouble < _nextScan) return; _nextScan = Time.realtimeSinceStartupAsDouble + 4;
            if (Source is NativePad pad) { if (!Active || _menu || Local.Player == null || Reader.Backend == TouchBackend.Pointer) pad.Rescan(); if (Reader.Learned(out var k)) { PlayerPrefs.SetFloat("pad.mmPerCount", k.x); PlayerPrefs.SetFloat("pad.mmPerPoint", k.y); PlayerPrefs.SetFloat("pad.mmPerScroll", k.z); } }
            var deep = Aim.Scheme == TrackpadScheme.Squeeze && !Aim.Trigger.Healthy ? 1 : 0; if (deep != _deep) { _deep = deep; Source.SetDeepClick(deep == 1); } // the second click stage is only wanted when force cannot be read
            if (Source is NativePad && Aim.Trigger.Learned > 0) { PlayerPrefs.SetFloat("pad.click", Aim.Trigger.ClickForce); PlayerPrefs.SetFloat("pad.rest", Aim.Trigger.UsualRest); }
            Scan();
        }
        /// <summary>The Mac's click is only off while our own trigger works and somebody is playing with it. Asked for every frame: the guard gives it back as soon as we stop asking.</summary>
        void Silence()
        {
            var click = Hardscope.Haptics.SystemClick; if (click == null) return;
            click.Want(GameSettings.Data.trackpadSilenceClick && GameSettings.Data.trackpadHaptics > 0.01f && Reader != null && Source is NativePad && Aim.Trigger.Healthy && Active && !_menu && !PadCalibrate.IsOpen && Match.Current is not { Phase: MatchPhase.Loading or MatchPhase.Ended } && Local.Player is { Actor: { IsAlive: true } } && Time.timeScale > 0f && Application.isFocused && Engine is { Available: true });
        }
        /// <summary>Another app came to the front, or the game paused.</summary>
        public void Suspend() { Hardscope.Haptics.SystemClick?.Want(false); if (Reader == null) return; Reader.Restart(); if (_blocking) { _blocking = false; Source.BlockGestures(false); } }
        public void Close() { if (Source == null) return; Summary(); if (Source is NativePad) PadLog.Write($"closed, backend {Reader?.Backend}"); GameSettings.Changed -= Apply; (Source as NativePad)?.Close(); Source = null; Reader = null; _available = false; }
    }
}
