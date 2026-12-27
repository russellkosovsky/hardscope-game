using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What the menus know about playing with other people on the same network, on top of Online.Current: what may be played, whose turn it is to load, and which page belongs on the screen.</summary>
    public static class Together
    {
        public const int LongestName = 14, Side = 6, Room = 12; public const string Nobody = "Player";
        static readonly GameMode[] Fights = { GameMode.TeamDeathmatch, GameMode.FreeForAll, GameMode.SnipersOnly }, WithNight = { GameMode.TeamDeathmatch, GameMode.FreeForAll, GameMode.SnipersOnly, GameMode.Zombies }; static GameMode[] Allowed => Online.Nights ? WithNight : Fights;
        public static (GameMode mode, string name, string help, int[] limits)[] Modes => Allowed.Select(a => a == GameMode.Zombies ? (a, "Zombies", "Two to four of you against the undead.", null) : Play.Modes.First(m => m.mode == a)).ToArray();
        /// <summary>Where Zombies is played with friends.</summary>
        static readonly string[] Nights = { "ZM_Blackridge" };
        public static List<MapEntry> Maps(GameMode mode) => mode == GameMode.Zombies ? Play.Maps(true).FindAll(m => Array.IndexOf(Nights, m.scene) >= 0) : Play.Maps(false);
        static IOnline O => Online.Current;

        // ---------- names
        /// <summary>A name that came from another Mac, fit to be shown: no control characters, nothing that type could take for a tag or a code, no letters the game cannot draw, not longer than fits. A good one comes back as it is.</summary>
        public static string Name(string s, int most = 20)
        {
            if (string.IsNullOrEmpty(s)) return Nobody; var good = s.Length <= most && !char.IsWhiteSpace(s[0]) && !char.IsWhiteSpace(s[^1]); for (var i = 0; good && i < s.Length; i++) good = Fits(s[i]); if (good) return s;
            var b = new StringBuilder(); foreach (var c in s) if (Fits(c)) b.Append(c); var t = b.ToString().Trim(); if (t.Length > most) t = t.Substring(0, most).TrimEnd(); return t.Length == 0 ? Nobody : t;
        }
        public static bool Fits(char c) => c == ' ' || !(char.IsWhiteSpace(c) || c is '<' or '>' or '\\' || char.GetUnicodeCategory(c) is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.Surrogate or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned or UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark) && (!UiTheme.I || UiTheme.I.text.HasCharacter(c, true, true));
        public static string Mine { get => Name(GameSettings.Data.playerName, LongestName); set { GameSettings.Data.playerName = Name(value, LongestName) is var n && n == Nobody ? "" : n; GameSettings.Save(); O?.SetName(Mine); } }
        /// <summary>Somebody with hands, not a bot. Only told apart while other people are playing.</summary>
        public static bool IsPerson(Actor a) => Online.Active && a && a.NetId is > 0 and <= Room;
        public static LobbySeat Host { get { if (O != null) foreach (var s in O.Seats) if (s.Host) return s; return null; } }
        public static string HostName => Host is { } h ? Name(h.Name) : "the host";
        public static int Others => O == null ? 0 : O.Seats.Count(s => !s.Me);

        // ---------- what is played
        const string Key = "hardscope.lasttogether.v1"; static MatchConfig _last;
        /// <summary>What this Mac hosted last, always something that can be played with others.</summary>
        public static MatchConfig Last
        {
            get
            {
                if (_last != null) return _last; try { var s = GameSettings.Persist ? PlayerPrefs.GetString(Key, "") : ""; if (s.Length > 0) _last = JsonUtility.FromJson<MatchConfig>(s); } catch { } _last ??= new MatchConfig { friendlyBots = 4, enemyBots = 4, scoreLimit = 50 };
                _last.spectate = false; _last.playerTeam = Team.Alpha; if (Array.IndexOf(Allowed, _last.mode) < 0) _last.mode = GameMode.TeamDeathmatch; Fit(_last); return _last;
            }
        }
        /// <summary>A map on which this mode is played: the one that is set, or the one it was played on before, or the first.</summary>
        public static void Fit(MatchConfig c) { var maps = Maps(c.mode); if (maps.Count == 0) return; if (maps.All(m => m.scene != c.scene)) c.scene = (maps.Find(m => m.scene == _day) ?? maps[0]).scene; if (c.mode != GameMode.Zombies) _day = c.scene; } static string _day;
        /// <summary>More are here than Zombies has room for.</summary>
        public static int TooMany => O?.Config is { mode: GameMode.Zombies } ? Mathf.Max(0, O.Seats.Count - Online.NightPeople) : 0;
        public static void Remember() { if (!GameSettings.Persist) return; PlayerPrefs.SetString(Key, JsonUtility.ToJson(Last)); PlayerPrefs.Save(); }
        public static MatchConfig Copy(MatchConfig c) => JsonUtility.FromJson<MatchConfig>(JsonUtility.ToJson(c));
        public static string MapName(string scene) => Play.Entry(scene) is { } e ? e.displayName : "an unknown map";
        /// <summary>The map after the one that was just played.</summary>
        public static MapEntry Next { get { var maps = Maps(GameSession.Config.mode); if (maps.Count < 2) return null; var i = maps.FindIndex(m => m.scene == GameSession.Config.scene); return maps[(i + 1) % maps.Count]; } }
        /// <summary>Host: which map comes next, seen by everybody at once.</summary>
        public static void Choose(string scene) { if (O == null || O.Config is { } now && now.scene == scene) return; Last.scene = scene; var c = Copy(O.Config ?? Last); c.scene = scene; O.SetConfig(c); }

        /// <summary>Who is still loading: "Waiting for Anna and Ben". Empty when nobody is.</summary>
        public static string Late()
        {
            if (O == null || O.State != OnlineState.Loading) return ""; var late = O.Seats.Where(s => !s.Loaded && !s.Me && !s.Waiting).Select(s => Name(s.Name)).ToList(); return late.Count switch { 0 => "", 1 => $"Waiting for {late[0]}", 2 => $"Waiting for {late[0]} and {late[1]}", _ => $"Waiting for {late.Count} others" };
        }

        /// <summary>Host: who has come in while the match runs and is in only for the next one, "Anna waits in the lobby." Empty when nobody does.</summary>
        public static string AtTheDoor()
        {
            if (!Online.Host) return ""; var n = O.Seats.Where(s => s.Waiting).Select(s => Name(s.Name)).ToList(); return n.Count switch { 0 => "", 1 => $"{n[0]} waits in the lobby.", 2 => $"{n[0]} and {n[1]} wait in the lobby.", _ => $"{n.Count} people wait in the lobby." };
        }

        // ---------- which page belongs on the screen
        static bool _was, _left; static float _alone; /// <summary>Why a game with others ended without being asked to, for the page that comes up then. Whoever shows it empties it.</summary>
        public static string News = "";
        public static void Leave() { _left = true; O?.Leave(); }
        /// <summary>Every frame, and once when a scene has come in. The lobby is up as long as there is one; when it is gone, the way in says why.</summary>
        public static void Follow(MenuHost h, float dt)
        {
            var on = Online.Active; if (on) { _was = true; _left = false; if (h.InMenuScene && !h.Holds<LobbyScreen>()) h.Place(h.Page<MainMenu>(), h.Page<TogetherScreen>(), h.Page<LobbyScreen>()); _alone = 0; return; }
            if (_was) { _was = false; News = _left || O == null ? "" : O.Trouble.Length > 0 ? O.Trouble : "The connection to the game was lost."; _alone = h.InMenuScene ? 0 : 0.5f; } // half a second for the network's own way back to the menu
            if (_alone > 0 && !h.InMenuScene && !LoadingCard.Up && (_alone -= dt) <= 0) { _alone = 0; GameSession.ToMenu(); }
            if (h.InMenuScene) { _alone = 0; if (h.Holds<LobbyScreen>() || News != "" && !h.Showing<TogetherScreen>()) h.Place(h.Page<MainMenu>(), h.Page<TogetherScreen>()); }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { _last = null; _day = null; _was = _left = false; _alone = 0; News = ""; }
    }
}
