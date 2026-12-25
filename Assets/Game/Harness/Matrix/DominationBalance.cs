using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>
    /// Is a map fair? Plays matches of bots in a row and writes each one down; Tools/balance.py adds them up. Domination, or with -hsMode TeamDeathmatch or SnipersOnly those.
    /// -hsMap MP_Outpost,MP_Drydock (in turn), -hsMatches 10 (on each), -hsSkill Hardened, -hsPlayer Bravo (the scripted player with its perfect aim joins that side),
    /// -hsFlags "C:26/-9" (try a flag somewhere else without building the map again).
    /// Who wins, the place or the team? -hsSwap 1: the teams change ends. -hsFirst Bravo: that team is listed, and moves, first. -hsPairs 1: every two matches have the same names and classes, the second with changed ends,
    /// so a lucky draw of guns helps each end once and what remains is the map.
    /// </summary>
    public class DominationBalance : Scenario
    {
        public override IEnumerator Run(ScenarioRunner t)
        {
            var level = Enum.Parse<BotDifficulty>(ScenarioRunner.Arg("-hsSkill", "Hardened")); var maps = ScenarioRunner.Arg("-hsMap", "MP_Outpost").Split(','); var matches = int.Parse(ScenarioRunner.Arg("-hsMatches", "10")); var side = ScenarioRunner.Arg("-hsPlayer") is { } p ? Enum.Parse<Team>(p) : Team.None;
            var mode = Enum.Parse<GameMode>(ScenarioRunner.Arg("-hsMode", "Domination")); var first = Enum.Parse<Team>(ScenarioRunner.Arg("-hsFirst", "Alpha")); var pairs = ScenarioRunner.Arg("-hsPairs") != null; var seed = int.Parse(ScenarioRunner.Arg("-hsSeed", "101"));
            MatchBootstrap.Off = true;
            for (var i = 0; i < matches * maps.Length; i++)
            {
                var map = maps[i % maps.Length]; var n = i / maps.Length; yield return SceneManager.LoadSceneAsync(map); yield return null; Move(ScenarioRunner.Arg("-hsFlags", "")); var changed = pairs ? n % 2 == 1 : ScenarioRunner.Arg("-hsSwap") != null; if (changed) Swap();
                GameSession.Config = new MatchConfig { mode = mode, scene = map, friendlyBots = side == Team.None ? 6 : 5, enemyBots = 6, difficulty = level, scoreLimit = mode switch { GameMode.Domination => 200, GameMode.SnipersOnly => 50, _ => 75 }, timeLimit = 600, spectate = side == Team.None, playerTeam = side == Team.None ? first : side, seed = pairs ? seed + n / 2 : 0 };
                var m = new GameObject("Match").AddComponent<MultiplayerMatch>(); yield return null; if (side != Team.None) m.RequestSpawn(new Loadout { primary = "carbine", secondary = "p9", perks = { "swift", "sleight", "steady" } });
                var w = FlagWatch.Create($"{t.OutDir}/{map}_{n:00}.csv", changed); AutoHands hands = null; var up = false;
                while (m.Phase != MatchPhase.Ended)
                {
                    if (side != Team.None && m.Phase == MatchPhase.Playing && Local.Actor is PlayerActor me) { if (hands == null) { me.Source = hands = new AutoHands { Goal = () => Next(m, me) }; } if (me.IsAlive && !up) hands.Forget(); up = me.IsAlive; }
                    yield return null;
                }
                t.Log($"{map} {n}{(changed ? ", ends changed" : "")}: {m.ScoreOf(Team.Alpha)}-{m.ScoreOf(Team.Bravo)}, lead changed {w.LeadChanges} times{(mode == GameMode.Domination ? $", flags turned {w.Turns} times" : "")}" + (side == Team.None ? "" : $"; the player on {side}: {Local.Actor.Stats.Kills} kills, {Local.Actor.Stats.Deaths} deaths, {Local.Actor.Stats.Captures} flags"));
            }
            MatchBootstrap.Off = false;
        }
        /// <summary>The nearest flag that is not ours.</summary>
        static Vector3? Next(MultiplayerMatch m, Actor me) { Vector3? best = null; var d = 1e9f; foreach (var f in m.Objectives) if (f.Owner != me.Team) { var s = (f.Position - me.transform.position).sqrMagnitude; if (s < d) { d = s; best = f.Position; } } return best; }
        static void Swap() { var a = MapMarker.Find(MarkerType.SpawnAlpha); var b = MapMarker.Find(MarkerType.SpawnBravo); foreach (var m in a) m.type = MarkerType.SpawnBravo; foreach (var m in b) m.type = MarkerType.SpawnAlpha; }
        static void Move(string flags)
        {
            foreach (var one in flags.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var v = one.Split(':', '/'); var at = new Vector3(float.Parse(v[1], CultureInfo.InvariantCulture), 0, float.Parse(v[2], CultureInfo.InvariantCulture)); foreach (var f in MapMarker.Find(MarkerType.Flag)) if (f.id == v[0]) { if (NavMesh.SamplePosition(at + Vector3.up * f.transform.position.y, out var h, 3f, NavMesh.AllAreas)) at = h.position; f.transform.position = at; }
            }
        }
    }
}
