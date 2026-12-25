using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    // How the UI module reads the game. Ids below are matched without case or punctuation; unknown ids still show, with a generic badge.
    //
    //  Class select   While Match.Current.Phase is Loading or Warmup and the player is not alive, the UI shows the class picker (not in Gun Game or Zombies)
    //                 and calls Match.Current.RequestSpawn(loadout). GameSession.Loadout always holds the selected class, for a mode that times out first.
    //  Countdown      IMatch.TimeLeft is the seconds left in the current phase: the start countdown during Warmup, the match clock during Playing.
    //  Death          Killer panel and respawn timer come from HudState.LastDeath and HudState.RespawnIn. RequestSpawn is called again if the class changes there.
    //  End            On MatchPhase.Ended the UI shows ResultTitle, the scoreboard, medals and the XP gained (change in GameSettings.Data.xp since the match began).
    //                 Rematch, next map, restart and quit are UI buttons that go through GameSession.
    //  Sounds         The UI plays Cues.HitMarker, HitMarkerHead, HitMarkerKill and Medal from GameEvents. Streak, announcer and round sounds belong to the modes.
    //  Screen         HudState.FlashAmount is drawn by the UI as the white-out. The scope overlay canvas belongs at sortingOrder 0; the HUD starts at 10.
    //  Medals         headshot quickscope noscope spin360 collateral longshot pointblank wallbang airborne slidekill revenge buzzkill firstblood multi2..multi8
    //                 streak5 streak10 streak15 streak20 streak25 capture defend melee explosive
    //  Streaks        recon mortar gunship nuke
    //  Zombies        Perks: ironhide quickhands hairtrigger secondwind fleetfoot deadeye.  Power-ups: resupply deathblow doublepay nuke barricade cratesale.
    //                 The round tally animates when HudState.Round changes; every ScoreAwarded for the player flies off the points total.

    /// <summary>Set by the UI while a menu covers the game (pause, class select, end screen). The player ignores all input while true. The UI also owns Cursor.lockState and the pause key.</summary>
    public static class UiState
    {
        public static bool MenuOpen;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => MenuOpen = false;
    }

    /// <summary>Screens that belong to another module but open from a menu. Null means it is not there, and its button is hidden.</summary>
    public static class MenuHooks
    {
        /// <summary>The trackpad module's diagnostics view, drawn on its own canvas above sortingOrder 60. Call the argument when it closes.</summary>
        public static Action<Action> TrackpadCheck;
        /// <summary>The trackpad module's trigger calibration, drawn like the check. It saves the points, sets trackpadFirmness to 4 (Custom), then calls the argument. Null while the pad cannot measure force: the settings page then hides everything about firmness.</summary>
        public static Action<Action> TrackpadCalibrate;
        /// <summary>Optional and cheap: x = how hard the pad is pressed now, y = where the trigger fires at the current firmness, both 0..1 of the scale. The settings page draws a live bar from it every frame.</summary>
        public static Func<Vector2> TrackpadForce;
        /// <summary>"Firing range" in the main menu starts this scene through GameSession with no bots. The introduction should play there while GameSettings.Data.trackpadIntroDone is false; "Replay introduction" clears that flag first.</summary>
        public const string PracticeScene = "Practice_Range";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { TrackpadCheck = null; TrackpadCalibrate = null; TrackpadForce = null; }
    }

    /// <summary>Key bindings as the settings menu and the HUD hints see them. The player module implements it and installs it in Bindings.Current before the first scene loads, so the main menu has it too.</summary>
    public interface IInputBindings
    {
        /// <summary>Everything that can be rebound, in display order.</summary>
        IReadOnlyList<BindableAction> Actions { get; }
        /// <summary>Short name of the bound control for on-screen hints: "F", "Shift", "Mouse 4", "RT". Null when unbound or unknown.</summary>
        string KeyName(string actionId, bool gamepad);
        /// <summary>Binds the next key, button or wheel step that is pressed on that device, saves it, then calls done(true). Escape cancels with done(false).</summary>
        void StartRebind(string actionId, bool gamepad, Action<bool> done);
        void CancelRebind();
        /// <summary>Back to the defaults, saved.</summary>
        void ResetAll();
        /// <summary>Went down this frame / is down now, on whatever it is bound to. For streaks, scoreboard and the like, so rebinding works everywhere.</summary>
        bool Down(string actionId) => false;
        bool Held(string actionId) => false;
    }

    /// <summary>Ids the HUD asks for: "use", "reload", "melee", "streak1".."streak4", "scoreboard". Group is a settings heading such as "Movement" or "Combat".</summary>
    [Serializable] public struct BindableAction { public string Id, Label, Group; }

    public static class Bindings
    {
        public static IInputBindings Current;
        /// <summary>Key name for a hint, with a default for when the player module is absent.</summary>
        public static string Key(string actionId, string fallback, bool gamepad = false) { var k = Current?.KeyName(actionId, gamepad); return string.IsNullOrEmpty(k) ? fallback : k; }
        /// <summary>The player's hands are on a gamepad right now. Kept up to date by the interface.</summary>
        public static bool OnGamepad;
        /// <summary>Key name for a sentence ("Ready. Press 3"), on whatever the player is holding.</summary>
        public static string Hint(string actionId, string fallback) => Key(actionId, fallback, OnGamepad);
        public static bool Down(string actionId) => Current != null && Current.Down(actionId);
        public static bool Held(string actionId) => Current != null && Current.Held(actionId);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Current = null; OnGamepad = false; }
    }
}
