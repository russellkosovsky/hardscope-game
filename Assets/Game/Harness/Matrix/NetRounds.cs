using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// Everything around a match with several Macs, in the real game: lobby, launch, next map, back to the lobby, a guest who leaves and comes again, the host who goes. One process for each Mac:
    /// -hsNetRole host (waits for -hsPeople and leads through it), guest, or leaver (walks out in the second match and joins again). Or crash, a host that dies in the first match, with stranded and stuck, a guest whose Mac stands still for 12 seconds while the map loads. -hsNetPort the same for all.
    /// </summary>
    public class NetRounds : Scenario
    {
        ScenarioRunner _t; static IOnline O => Online.Current; static string Here => SceneManager.GetActiveScene().name;
        IEnumerator For(System.Func<bool> what, float seconds, string say)
        {
            var from = Time.realtimeSinceStartup; while (!what() && Time.realtimeSinceStartup - from < seconds) yield return null; _t.Expect(what(), $"{say} ({Time.realtimeSinceStartup - from:0.0} s) [{O.State}, {O.Seats.Count} seats, {Here}{(O.Trouble == "" ? "" : ", " + O.Trouble)}]");
        }
        static MatchConfig Plan(string scene) => new() { scene = scene, mode = GameMode.TeamDeathmatch, friendlyBots = 3, enemyBots = 3, scoreLimit = 75, timeLimit = 300 };

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; LoadingCard.Install(); QualitySettings.vSyncCount = 0; Application.targetFrameRate = int.Parse(ScenarioRunner.Arg("-hsFps", "60")); var role = ScenarioRunner.Arg("-hsNetRole", "host"); var people = int.Parse(ScenarioRunner.Arg("-hsPeople", "3")); var port = ScenarioRunner.Arg("-hsNetPort", "43870"); t.Expect(O != null && O.State == OnlineState.Off && !Online.Active && NetBus.Current == null, "nothing is open at first");
            if (role is "host" or "crash")
            {
                if (Here != GameSession.MenuScene) { GameSession.ToMenu(); yield return For(() => Here == GameSession.MenuScene && !LoadingCard.Up, 60, "the menu"); }
                t.Expect(O.Host(Plan("MP_Drydock")), "hosting at " + O.Address); yield return For(() => O.Seats.Count == people, 90, "everybody is in"); yield return new WaitForSecondsRealtime(3); O.Launch(); yield return Match("MP_Drydock", people); yield return new WaitForSecondsRealtime(4);
                if (role == "crash") { t.Log("gone without a word"); System.Diagnostics.Process.GetCurrentProcess().Kill(); }
                O.SetConfig(Plan("MP_Outpost")); O.Launch(); yield return Match("MP_Outpost", people); yield return For(() => NetBus.Current.People.Count == people - 1, 30, "somebody leaves"); yield return For(() => O.Seats.Count == people, 60, "and is back"); yield return new WaitForSecondsRealtime(2);
                O.ToLobby(); yield return For(() => Here == GameSession.MenuScene && !LoadingCard.Up, 60, "back in the lobby"); t.Expect(O.State == OnlineState.Lobby && O.Seats.Count == people, "with everybody"); yield return new WaitForSecondsRealtime(8);
                O.SetConfig(Plan("MP_Outpost")); O.Launch(); yield return Match("MP_Outpost", people); yield return new WaitForSecondsRealtime(3); O.Leave(); Out(""); yield return For(() => Here == GameSession.MenuScene && !LoadingCard.Up, 60, "the menu after leaving"); yield break;
            }
            for (var i = 0; i < 60 && !Online.Active; i++) { O.Join("127.0.0.1:" + port); while (O.State == OnlineState.Connecting) yield return null; if (!Online.Active) yield return new WaitForSecondsRealtime(1); }
            t.Expect(O.State == OnlineState.Lobby, "in the lobby as " + O.Me?.Name + ", seat " + O.Me?.Id); var seat = O.Me?.Id ?? 0; if (role == "stuck") { yield return For(() => O.State == OnlineState.Loading, 90, "a launch"); System.Threading.Thread.Sleep(12000); }
            yield return Match("MP_Drydock", people); if (role is "stranded" or "stuck") { yield return For(() => !Online.Active, 60, "the host is lost"); Out("lost"); yield return For(() => Here == GameSession.MenuScene && !LoadingCard.Up, 60, "the menu after that"); yield break; }
            yield return Match("MP_Outpost", people);
            if (role == "leaver")
            {
                yield return new WaitForSecondsRealtime(3); O.Leave(); Out(""); yield return For(() => Here == GameSession.MenuScene && !LoadingCard.Up, 60, "the menu after leaving"); O.Join("127.0.0.1:" + port); yield return For(() => O.State == OnlineState.Lobby, 6, "in again"); t.Expect(O.Me != null && O.Me.Waiting && O.Me.Id != seat && O.Trouble != "", "waiting for the next match: " + O.Trouble);
                yield return For(() => !O.Me.Waiting, 60, "the match is over");
            }
            else { yield return For(() => O.State == OnlineState.Lobby && Here == GameSession.MenuScene && !LoadingCard.Up, 60, "back in the lobby"); t.Expect(O.Me != null && O.Me.Id == seat, "with the same number"); }
            t.Expect(Online.Active && NetBus.Current != null, "still together"); yield return Match("MP_Outpost", people); yield return For(() => !Online.Active, 60, "the host has gone"); Out("host"); yield return For(() => Here == GameSession.MenuScene && !LoadingCard.Up, 60, "the menu after the end");
        }
        void Out(string trouble) => _t.Expect(O.State == OnlineState.Off && O.Role == NetRole.Solo && NetBus.Current == null && Actor.Gate == null && O.Seats.Count == 0 && (trouble == "" ? O.Trouble == "" : O.Trouble.Contains(trouble)), "everything is put back: " + O.Trouble);
        IEnumerator Match(string scene, int people)
        {
            yield return For(() => O.State == OnlineState.Loading, 90, "a launch"); yield return For(() => O.State != OnlineState.Loading, 90, "all maps are in"); var bus = NetBus.Current; _t.Expect(O.State == OnlineState.Playing && Here == scene && bus != null && bus.People.Count == people && bus.Ready && O.Me.Loaded, $"{scene} with {people}");
            // The same moment on the wall for all of these processes: the clocks must differ from it by the same amount. A look comes a little after the frame began, so the earliest of many counts.
            var ahead = double.MinValue; for (var end = Time.realtimeSinceStartup + 2; Time.realtimeSinceStartup < end && bus != null;) { ahead = System.Math.Max(ahead, bus.Clock - System.DateTime.UtcNow.TimeOfDay.TotalSeconds); yield return null; }
            _t.Log($"match {MultiplayerMatch.Current?.Phase}, own team {GameSession.Config.playerTeam} is the seat's {O.Me?.Team}; CLOCK {ahead * 1000:0.0} ms");
        }
    }
}
