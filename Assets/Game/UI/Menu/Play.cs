using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Starting things, and remembering how they were last set up.</summary>
    public static class Play
    {
        const string Key = "hardscope.lastmatch.v1"; static MatchConfig _last;
        public static MatchConfig Last
        {
            get
            {
                if (_last != null) return _last; try { var s = GameSettings.Persist ? PlayerPrefs.GetString(Key, "") : ""; if (s.Length > 0) _last = JsonUtility.FromJson<MatchConfig>(s); } catch { } _last ??= new MatchConfig(); _last.spectate = false;
                var maps = Maps(false); if (maps.Count > 0 && maps.All(m => m.scene != _last.scene)) _last.scene = maps[0].scene; return _last;
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { _last = null; _night = null; Took.Clear(); }
        public static void Remember() { if (!GameSettings.Persist) return; PlayerPrefs.SetString(Key, JsonUtility.ToJson(Last)); PlayerPrefs.Save(); }
        public static bool CanLoad(string scene) => Application.CanStreamedLevelBeLoaded(scene);
        public static MapEntry Entry(string scene) => MapCatalog.Instance ? MapCatalog.Instance.maps.FirstOrDefault(m => m.scene == scene) : null;
        /// <summary>What to call the map we are on.</summary>
        public static string MapName { get { var e = Entry(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name); return e != null ? e.displayName : MapInfo.Current ? Ui.Voice(MapInfo.Current.displayName) : ""; } }
        /// <summary>Maps that are in this build and finished: one that has not been photographed yet stays out of the menus.</summary>
        public static List<MapEntry> Maps(bool zombies) => MapCatalog.Instance ? MapCatalog.Instance.maps.Where(m => m.zombies == zombies && m.preview && CanLoad(m.scene)).ToList() : new List<MapEntry>();

        /// <summary>Width over height of a map's picture. It is photographed 16:9 and stored 2:1: Unity compresses a picture with all its smaller steps only when both sides are powers of two (3 MB instead of 11).</summary>
        public static float Shape(Sprite art) => art.rect.width == art.rect.height * 2 ? 16 / 9f : art.rect.width / art.rect.height;

        const string TookKey = "hardscope.load."; static readonly Dictionary<string, float> Took = new();
        /// <summary>Seconds the loading card stood the last time this scene was loaded on this Mac, 0 = it never was.</summary>
        public static float LoadedIn(string scene) { if (!Took.TryGetValue(scene, out var s)) Took[scene] = s = GameSettings.Persist ? PlayerPrefs.GetFloat(TookKey + scene, 0) : 0; return s; }
        public static void KeepLoad(string scene, float seconds) { Took[scene] = seconds; if (GameSettings.Persist) PlayerPrefs.SetFloat(TookKey + scene, seconds); }
        /// <summary>The maps from before the game noted this: nobody can say whether they have been played here, so they are never called new.</summary>
        static readonly string[] Before = { "MP_Drydock", "MP_Outpost", "MP_Highline", "ZM_Blackridge" };
        /// <summary>It has never been played on this Mac. Its card says so, and its page opens on it.</summary>
        public static bool IsNew(string scene) => LoadedIn(scene) <= 0 && scene != LastNight && GameSettings.Data.Record(scene).round == 0 && !Before.Contains(scene);
        /// <summary>The latest map of this kind that has never been played, null when all have.</summary>
        public static string Newest(bool zombies) => Maps(zombies).LastOrDefault(m => IsNew(m.scene))?.scene;

        public static readonly (GameMode mode, string name, string help, int[] limits)[] Modes =
        {
            (GameMode.TeamDeathmatch, "Team Deathmatch", "Two sides. Most kills wins.", new[] { 25, 50, 75, 100 }), (GameMode.Domination, "Domination", "Hold three flags. They score for you.", new[] { 100, 150, 200, 300 }), (GameMode.SnipersOnly, "Snipers Only", "Scopes and knives, nothing else.", new[] { 25, 50, 75, 100 }),
            (GameMode.FreeForAll, "Free-for-All", "No friends. First to the limit.", new[] { 15, 20, 30, 50 }), (GameMode.GunGame, "Gun Game", "Every kill is a new gun. Finish with the knife.", null)
        };
        public static string ModeName(GameMode m) { foreach (var x in Modes) if (x.mode == m) return x.name; return m.ToString(); }

        public static void Match() { Remember(); GameSession.Start(Copy(Last)); }
        /// <summary>The Zombies map played last, for the page to begin with.</summary>
        public static string LastNight { get => _night ??= GameSettings.Persist ? PlayerPrefs.GetString(NightKey, "") : ""; private set { _night = value; if (GameSettings.Persist) PlayerPrefs.SetString(NightKey, value); } }
        const string NightKey = "hardscope.lastnight"; static string _night;
        public static void Zombies(string scene) { LastNight = scene; GameSession.Start(new MatchConfig { mode = GameMode.Zombies, scene = scene, friendlyBots = 0, enemyBots = 0, scoreLimit = 0, timeLimit = 0 }); }
        public static void Range() => GameSession.Start(new MatchConfig { scene = MenuHooks.PracticeScene, friendlyBots = 0, enemyBots = 0, scoreLimit = 0, timeLimit = 0 });
        public static void Introduction() { GameSettings.Data.trackpadIntroDone = false; GameSettings.Save(); Range(); }
        /// <summary>The map after this one, same rules.</summary>
        public static MapEntry Next { get { var list = Maps(GameSession.Config.mode == GameMode.Zombies); if (list.Count < 2) return null; var i = list.FindIndex(m => m.scene == GameSession.Config.scene); return list[(i + 1) % list.Count]; } }
        public static void NextMap() { var n = Next; if (n == null) return; var c = Copy(GameSession.Config); c.scene = n.scene; if (c.mode == GameMode.Zombies) LastNight = n.scene; else { Last.scene = n.scene; Remember(); } GameSession.Start(c); }
        static MatchConfig Copy(MatchConfig c) => JsonUtility.FromJson<MatchConfig>(JsonUtility.ToJson(c));
    }
}
