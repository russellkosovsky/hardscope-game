using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    [Serializable]
    public class Loadout
    {
        public string name = "Custom";
        public string primary = "carbine", secondary = "p9";
        public LethalType lethal = LethalType.Frag;
        public TacticalType tactical = TacticalType.Flash;
        public List<string> perks = new();
        /// <summary>Attachments and camo of the two guns, see Gear. Classes saved before there were any come back with none.</summary>
        public GunSetup primaryGear = new(), secondaryGear = new();
        public Loadout Clone() => JsonUtility.FromJson<Loadout>(JsonUtility.ToJson(this));
    }

    [Serializable]
    public class MatchConfig
    {
        public GameMode mode = GameMode.TeamDeathmatch;
        public string scene = "MP_Drydock";
        public int friendlyBots = 5, enemyBots = 6;
        public BotDifficulty difficulty = BotDifficulty.Regular;
        public int scoreLimit = 75;
        public float timeLimit = 600;
        public Team playerTeam = Team.Alpha;
        /// <summary>No human: the camera spectates bots. Used by the attract mode and the test harness.</summary>
        public bool spectate;
        /// <summary>Not 0: the same names, seats and classes every time, to compare one match with another.</summary>
        [NonSerialized] public int seed;
    }

    /// <summary>What to play next. Menus write it, modes read it.</summary>
    public static class GameSession
    {
        public static MatchConfig Config = new();
        public static Loadout Loadout = new();
        public const string MenuScene = "MainMenu";
        /// <summary>Set by the interface: shows a loading picture and brings the scene in behind it. Null: the scene is loaded on the spot, with the picture standing still.</summary>
        public static Action<string> Loader;
        /// <summary>Set by the rendering: the share of the GPU programs of a scene that is ready, 1 = all. The loading card waits for it (ShaderWarmup). Null: nothing to wait for.</summary>
        public static Func<string, float> Preparing;
        public static void Start(MatchConfig c) { Config = c; Load(c.scene); }
        public static void ToMenu() => Load(MenuScene);
        static void Load(string scene) { Time.timeScale = 1f; if (Loader != null) Loader(scene); else UnityEngine.SceneManagement.SceneManager.LoadScene(scene); }
        public static void Restart() => Start(Config);
    }

    [Serializable]
    public class SettingsData
    {
        public float sensitivity = 5f, adsSensitivity = 1f, scopeSensitivity = 1f, gamepadSensitivity = 1f;
        public bool invertY, toggleAds, toggleCrouch = true, autoSprint = true, aimAssist = true, killCams = true;
        public float fov = 80f;
        [Header("Trackpad (primary device)")]
        public int pointer = 0;                 // 0 automatic, 1 trackpad, 2 mouse
        public TrackpadScheme trackpadScheme = TrackpadScheme.TwoFinger;
        public float trackpadSpeed = 1f, trackpadPrecision = 1f;   // overall speed; how much slow movements are refined
        public bool trackpadEdgeGlide = true;   // keep turning while the finger rests at the edge of the pad
        public bool trackpadCoast = true;       // a thrown swipe keeps turning after the finger lifts; touch to stop
        public int trackpadFlick = 1;           // how hard it has to be thrown: 0 Easy, 1 Normal, 2 Hard
        public bool trackpadSteadyPress = true; // cancel the little jolt that pressing causes
        public bool trackpadTapToFire = false;
        public bool trackpadBlockGestures = false; // keep Mission Control and Spaces swipes from interrupting a match
        public float trackpadHaptics = 1f;      // 0 off
        public int trackpadFirmness = 2;        // how hard you press to fire: 0 Feather, 1 Light, 2 Medium, 3 Firm, 4 Custom (from calibration)
        public float trackpadFireForce = 0f, trackpadReleaseForce = 0f; // the calibrated points used by Custom, in the trackpad module's own force unit; 0 = never calibrated
        public int trackpadAimFirmness = 1;     // Squeeze only: how hard you press to raise the sights, same scale as trackpadFirmness
        public float trackpadAimForce = 0f, trackpadAimReleaseForce = 0f, trackpadRestForce = 0f, trackpadPressForce = 0f; // Custom points of that stage, the finger's usual resting force, and the lightest press of the calibration (no gun asks for more); written by the calibration
        public int trackpadClick = 2;           // the click felt when the trigger breaks: 0 Off, 1 Soft, 2 Medium, 3 Strong
        public bool trackpadWeaponTriggers = true; // each gun has its own trigger weight on top of the firmness
        public bool trackpadSilenceClick = true; // silence the Mac's own click while playing, so that only the game is felt; needs our own trigger. It always comes back: docs/CLICKGUARD.md. (Was trackpadOwnClick, which older builds saved as off.)
        public float trackpadRumble = 1f;       // hits taken, explosions and other shakes; 0 off. trackpadHaptics scales everything, this only the shakes
        public int trackpadAssist = 2;          // 0 off, 1 light, 2 standard
        public int trackpadRecoil = 1;          // automatic guns climb less and settle while they fire, because the finger that aims also presses: 0 Off, 1 Normal, 2 Strong
        public float quickscopeBuffer = 0.12f;  // a shot pressed this many seconds early goes off the moment the scope is accurate
        public bool trackpadIntroDone;
        public float master = 0.9f, sfx = 1f, music = 0.6f, voice = 1f;
        public int quality = 2;                 // 0 Performance, 1 Balanced, 2 High, 3 Ultra
        public int autoQuality = -1; public bool autoStepped;  // tier the game chose for this Mac (-1 = first launch), and whether it already stepped down once
        public float renderScale = 1f; public bool vsync = true; public int fpsCap = 0; public bool fullscreen = true;
        public bool motionBlur, filmGrain = true, showFps, bloodAndGore = true, streamerCrosshair = true;
        public string playerName = "";          // what others read when we play together; empty = "Player". Only ever typed by the player, never taken from the Mac
        public float hudScale = 1f, brightness = 0f;
        public string bindings = "";
        public List<Loadout> classes = new();
        public int selectedClass;
        public int zmBestRound, zmBestScore;    // Blackridge's record, from when it was the only Zombies map; ask Record() instead
        public List<ZmRecord> zmRecords = new(); // those of the other Zombies maps
        /// <summary>The best nights with friends, one for each map.</summary>
        public List<ZmRecord> zmTogether = new();
        /// <summary>Zombies maps (scene names) whose secret has been solved to the end, for the golden lantern on their card.</summary>
        public List<string> zmSecrets = new();
        public long totalKills, totalQuickscopes, totalHeadshots; public int xp;
        /// <summary>Headshots with each gun in finished matches, for camos that are earned.</summary>
        public List<GunCount> gunHeadshots = new();

        /// <summary>The best night on this Zombies map, zeros when there was none.</summary>
        public ZmRecord Record(string map, bool together = false)
        {
            if (together) return zmTogether.Find(r => r.map == map) ?? new ZmRecord { map = map };
            if (IsFirst(map)) return new ZmRecord { map = map, round = zmBestRound, score = zmBestScore };
            return zmRecords.Find(r => r.map == map) ?? new ZmRecord { map = map };
        }
        /// <summary>Keeps what is better than before. Does not save.</summary>
        public void KeepRecord(string map, int round, int score, bool together = false)
        {
            if (!together && IsFirst(map)) { zmBestRound = Mathf.Max(zmBestRound, round); zmBestScore = Mathf.Max(zmBestScore, score); return; }
            var all = together ? zmTogether : zmRecords; var r = all.Find(x => x.map == map); if (r == null) all.Add(r = new ZmRecord { map = map }); r.round = Mathf.Max(r.round, round); r.score = Mathf.Max(r.score, score);
        }
        /// <summary>Blackridge keeps its two old fields, so that a record made before there was a second map stays, and an older build still finds it.</summary>
        static bool IsFirst(string map) => string.IsNullOrEmpty(map) || map == "ZM_Blackridge" || map == "Dev_Zombies";
    }

    /// <summary>The best night on one Zombies map.</summary>
    [Serializable] public class ZmRecord { public string map; public int round, score; }

    [Serializable] public class GunCount { public string gun; public int count; /// <summary>A camo has been earned with it and nobody has looked at it yet.</summary>
        public bool news; }

    /// <summary>Player settings and progress. Call Save() after changing anything; listeners get Changed.</summary>
    public static class GameSettings
    {
        const string Key = "hardscope.settings.v1", LaterKey = "hardscope.settings.later";
        static SettingsData _data;
        public static event Action Changed;
        public static SettingsData Data => _data ??= Load();
        static SettingsData Load() => Persist ? Later(From(PlayerPrefs.GetString(Key, "")), PlayerPrefs.GetString(LaterKey, "")) : Fresh();
        /// <summary>
        /// Builds up to beta 1 do not know these fields, and leave them out of whatever they save. They stand once more under a key of their own, so that an evening with an old build costs nobody the record or the lantern of a later map.
        /// Whatever is saved by us has both, so nothing comes back that was thrown away on purpose.
        /// </summary>
        [Serializable] class New { public List<ZmRecord> zmRecords = new(), zmTogether = new(); public List<string> zmSecrets = new(); public string playerName = ""; }
        /// <summary>For the second key: what Later puts back.</summary>
        public static string Later(SettingsData d) => JsonUtility.ToJson(new New { zmRecords = d.zmRecords, zmTogether = d.zmTogether, zmSecrets = d.zmSecrets, playerName = d.playerName });
        /// <summary>Puts back what an older build has forgotten.</summary>
        public static SettingsData Later(SettingsData d, string kept)
        {
            if (string.IsNullOrEmpty(kept)) return d; New k; try { k = JsonUtility.FromJson<New>(kept); } catch (Exception e) { Debug.LogWarning("Settings: " + e.Message); return d; } if (k == null) return d;
            foreach (var r in k.zmRecords) d.KeepRecord(r.map, r.round, r.score); foreach (var r in k.zmTogether) d.KeepRecord(r.map, r.round, r.score, true); foreach (var m in k.zmSecrets) if (!d.zmSecrets.Contains(m)) d.zmSecrets.Add(m); if (string.IsNullOrEmpty(d.playerName)) d.playerName = k.playerName; return d;
        }
        /// <summary>What was saved; on a first launch, or when it cannot be read, a fresh start.</summary>
        public static SettingsData From(string saved)
        {
            if (!string.IsNullOrEmpty(saved)) try { if (JsonUtility.FromJson<SettingsData>(saved) is { } s) return s; } catch (Exception e) { Debug.LogWarning("Settings reset: " + e.Message); }
            return Fresh();
        }
        /// <summary>The settings of a new player, and what "back to defaults" goes back to: the plain values of SettingsData with the house settings over them (Resources/HouseSettings.json, which Tools/house_settings.py writes from the settings saved on a Mac).</summary>
        public static SettingsData Fresh() { var d = new SettingsData(); if (HouseRules && Resources.Load<TextAsset>("HouseSettings") is { } house) JsonUtility.FromJsonOverwrite(house.text, d); return d; }
        static bool Has(string arg) => Array.Exists(Environment.GetCommandLineArgs(), a => a.Equals(arg, StringComparison.OrdinalIgnoreCase));
        /// <summary>False in scripted and batch runs (scenarios, tests). They never read or change the player's saved settings and records.</summary>
        public static readonly bool Persist = !Has("-scenario") && !Has("-batchmode");
        /// <summary>Off in scripted runs: they start from the plain values, so that no test depends on anybody's taste. With -firstlaunch they start like a new player.</summary>
        public static bool HouseRules = Persist || Has("-firstlaunch");
        public static void Save() { Write(); Changed?.Invoke(); }
        /// <summary>To disk only, for what no listener has to hear about: a class while it is being put together.</summary>
        public static void Write() { if (Persist) { PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data)); PlayerPrefs.SetString(LaterKey, Later(Data)); PlayerPrefs.Save(); } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { _data = null; Changed = null; }
    }

    [Serializable] public class MapEntry { public string scene, displayName, description; public bool zombies; public Sprite preview; public int suggestedBots = 6; }
}
