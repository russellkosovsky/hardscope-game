using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>Plays several bots-only matches one after another in a single run, and checks each one. -hsGames "Domination,GunGame on MP_Outpost" plays only those, -hsRepeat 3 each of them three times, -hsLimit 40 to a lower score (a full match is four to eight minutes of game).</summary>
    public abstract class MatchSuite : Scenario
    {
        protected struct Game { public GameMode Mode; public string Map; public BotDifficulty Level; public int Limit; public float Minutes; public BotSkill Hands; public string Name; }
        protected abstract IEnumerable<Game> Games();

        public override IEnumerator Run(ScenarioRunner t)
        {
            int spawns = 0, bad = 0, alone = 0, faced = 0;
            var only = ScenarioRunner.Arg("-hsGames", "").Split(','); var repeat = int.Parse(ScenarioRunner.Arg("-hsRepeat", "1"));
            foreach (var game in Games().SelectMany(g => Enumerable.Repeat(g, repeat)))
            {
                var g = game; if (int.TryParse(ScenarioRunner.Arg("-hsLimit", ""), out var limit)) g.Limit = limit;
                if (!only.Any(o => $"{g.Mode} on {g.Map}".Contains(o))) continue;
                GameSession.Config = new MatchConfig { mode = g.Mode, scene = g.Map, friendlyBots = 6, enemyBots = 6, difficulty = g.Level, scoreLimit = g.Limit, timeLimit = g.Minutes * 60f, spectate = true }; yield return SceneManager.LoadSceneAsync(g.Map); yield return null;
                if (Match.Current == null) { t.Fail("no match on " + g.Map); continue; }
                if (g.Hands != null) foreach (var b in BotWorld.Instance.Bots) if (b.Team == Team.Alpha) b.Skill = g.Hands;
                var w = new GameObject("Watch").AddComponent<MatchWatch>(); var stop = Time.time + g.Minutes * 60f + 40f; Length = 0f; while (Match.Current.Phase != MatchPhase.Ended && Time.time < stop) { if (Match.Current.Phase == MatchPhase.Playing) Length = g.Minutes - Match.Current.TimeLeft / 60f; yield return null; }
                Done(t, g, w); var (wrong, n) = w.Faced; if (((MultiplayerMatch)Match.Current).Rules.Teams) { spawns += n; bad += wrong; } else { alone += n; faced += wrong; }
            }
            t.Expect(spawns + alone > 0, "matches were played"); if (spawns > 0) t.Expect(bad <= 1 + spawns / 100, $"over all matches with sides at most one spawn in a hundred in view or within 12 m ({bad} of {spawns})");
            if (alone > 0) t.Expect(faced * 100 <= alone * 3, $"over all matches without sides under three in a hundred in a clear line within 30 m or nearer than 8 m ({faced} of {alone})");
        }
        /// <summary>Minutes from the start of play to the deciding moment, without the final replay.</summary>
        protected float Length { get; private set; }
        protected virtual void Done(ScenarioRunner t, Game g, MatchWatch w)
        {
            t.Log($"----- {g.Mode} on {g.Map}, {g.Level}, over after {Length:0.0} of {g.Minutes:0} minutes"); w.Report(t, false); t.Expect(Match.Current.Phase == MatchPhase.Ended && Match.Current.ResultTitle.Length > 0, "reached its end"); t.Expect(w.Stuck == 0, "nobody stuck"); t.Expect(w.QuickKills == 0, "no kill sooner after first sight than the level promises"); t.Expect(w.FirstHits < 0.5f, $"the first two bullets of a burst miss more often than they hit ({w.FirstHits:P0} hit)");
            t.Expect(w.FairSpawns, $"nobody comes back in an enemy's face ({w.Faced.Bad} of {w.Faced.All} did)");
            if (!((MultiplayerMatch)Match.Current).Rules.Teams) return; string Guns(Team side) => string.Join(", ", BotWorld.Instance.Bots.Where(b => b.Team == side && b.Loadout != null).Select(b => $"{b.Loadout.primary} {b.Loadout.primaryGear.sight} {b.Loadout.primaryGear.muzzle} {b.Loadout.primaryGear.magazine}".Trim())); t.Expect(Guns(Team.Alpha) == Guns(Team.Bravo), $"both sides carry the same guns ({Guns(Team.Alpha)} against {Guns(Team.Bravo)})");
        }
    }

    /// <summary>Every mode on two maps, and the two without sides on the third, where people stand on three floors.</summary>
    public class AllModes : MatchSuite
    {
        protected override IEnumerable<Game> Games()
        {
            foreach (var map in new[] { "MP_Drydock", "MP_Outpost" })
            {
                yield return new Game { Mode = GameMode.TeamDeathmatch, Map = map, Level = BotDifficulty.Regular, Limit = 75, Minutes = 10 }; yield return new Game { Mode = GameMode.FreeForAll, Map = map, Level = BotDifficulty.Regular, Limit = 30, Minutes = 10 }; yield return new Game { Mode = GameMode.Domination, Map = map, Level = BotDifficulty.Hardened, Limit = 200, Minutes = 10 };
                yield return new Game { Mode = GameMode.SnipersOnly, Map = map, Level = BotDifficulty.Regular, Limit = 50, Minutes = 10 }; yield return new Game { Mode = GameMode.GunGame, Map = map, Level = BotDifficulty.Veteran, Limit = 0, Minutes = 12 };
            }
            yield return new Game { Mode = GameMode.FreeForAll, Map = "MP_Highline", Level = BotDifficulty.Regular, Limit = 30, Minutes = 10 }; yield return new Game { Mode = GameMode.GunGame, Map = "MP_Highline", Level = BotDifficulty.Veteran, Limit = 0, Minutes = 12 };
        }
        protected override void Done(ScenarioRunner t, Game g, MatchWatch w) { base.Done(t, g, w); if (g.Mode != GameMode.Domination) return; var m = (MultiplayerMatch)Match.Current; var even = 2f * g.Limit * Length / Mathf.Max(1, m.ScoreOf(Team.Alpha) + m.ScoreOf(Team.Bravo)); t.Expect(m.Rules.Decided && even < g.Minutes, $"flags decide it before the menu's ten minutes are up, and would if both sides were dead even ({Length:0.0} min, even {even:0.0})"); }
    }

    /// <summary>
    /// How hard each difficulty feels over whole matches to somebody on a trackpad. One team gets stand-in hands: bots whose numbers were fitted until they win as many duels as the scripted fingers
    /// of PadDuel do with sniper and rifle (-hsHands bots:average:Regular there). An even fight is a score near 1. It is a model of a model: PadDuel decides, this shows that nothing else about a match upsets it.
    /// </summary>
    public class TrackpadBalance : MatchSuite
    {
        static readonly BotSkill New = new() { reaction = 0.45f, firstDamage = 0.35f, sightRange = 85, fieldOfView = 80, hearing = 0.6f, memory = 5, latency = 0.2f, aimFrequency = 1.2f, aimDamping = 0.8f, maxTurnRate = 220, aimError = 1.2f, trackingError = 0.045f, recoilControl = 0.2f, headshots = 0.04f, burstPause = new(0.9f, 1.6f), sniperPause = new(0.25f, 0.7f), quickscope = 0.6f, aggression = 0.45f, strafe = 0.4f, strafeSpeed = 0.8f, strafeTime = new(0.8f, 1.6f), jumpShot = 0.02f, dropShot = 0, slide = 0.1f, grenadeEvery = 22 };
        static readonly BotSkill Average = new() { reaction = 0.33f, firstDamage = 0.3f, sightRange = 90, fieldOfView = 80, hearing = 0.7f, memory = 6, latency = 0.17f, aimFrequency = 1.45f, aimDamping = 0.8f, maxTurnRate = 300, aimError = 0.7f, trackingError = 0.03f, recoilControl = 0.25f, headshots = 0.1f, burstPause = new(0.6f, 1.1f), sniperPause = new(0.1f, 0.35f), quickscope = 0.75f, aggression = 0.5f, strafe = 0.5f, strafeSpeed = 0.9f, strafeTime = new(0.6f, 1.2f), jumpShot = 0.05f, dropShot = 0, slide = 0.2f, grenadeEvery = 18 };
        static readonly BotSkill Expert = new() { reaction = 0.25f, firstDamage = 0.25f, sightRange = 100, fieldOfView = 90, hearing = 0.9f, memory = 8, latency = 0.13f, aimFrequency = 2.7f, aimDamping = 0.75f, maxTurnRate = 460, aimError = 0.4f, trackingError = 0.018f, recoilControl = 0.75f, headshots = 0.25f, burstPause = new(0.16f, 0.36f), sniperPause = new(0.0f, 0.15f), quickscope = 0.95f, aggression = 0.65f, strafe = 0.8f, strafeSpeed = 1f, strafeTime = new(0.4f, 1f), jumpShot = 0.15f, dropShot = 0.03f, slide = 0.4f, grenadeEvery = 15 };
        public static BotSkill Hands(string name) => name switch { "new" => New, "expert" => Expert, _ => Average };
        protected override IEnumerable<Game> Games()
        {
            var only = ScenarioRunner.Arg("-hsHands", "new:Recruit,average:Recruit,average:Regular,average:Hardened,expert:Regular,expert:Hardened,expert:Veteran").Split(',');
            foreach (var map in ScenarioRunner.Arg("-hsMaps", "MP_Drydock,MP_Outpost").Split(','))
                foreach (var o in only) { var x = o.Split(':'); yield return new Game { Map = map, Mode = GameMode.TeamDeathmatch, Level = System.Enum.Parse<BotDifficulty>(x[1]), Limit = 150, Minutes = 30, Hands = Hands(x[0]), Name = x[0] }; }
        }
        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return base.Run(t);
            foreach (var (k, v) in _score)
            {
                var r = v.a / Mathf.Max(1f, v.b); t.Log($"BALANCE {k}: {v.a:0} to {v.b:0} = {r:0.00}");
                if (k == "new:Recruit") t.Expect(r > 1.6f, "a first-timer clearly beats Recruit"); else if (k is "average:Regular" or "expert:Hardened") t.Expect(r is > 0.7f and < 1.45f, k + " is about even, as in the duels"); else if (k == "expert:Veteran") t.Expect(r < 0.8f, "Veteran is better than expert hands");   // two matches scatter by a fifth
            }
        }
        readonly Dictionary<string, (float a, float b)> _score = new();
        protected override void Done(ScenarioRunner t, Game g, MatchWatch w)
        {
            float a = Match.Current.ScoreOf(Team.Alpha), b = Match.Current.ScoreOf(Team.Bravo); var k = $"{g.Name}:{g.Level}"; _score.TryGetValue(k, out var v); _score[k] = (v.a + a, v.b + b);
            t.Log($"{k} on {g.Map}: {a:0}-{b:0} = {a / Mathf.Max(1f, b):0.00}; first two bullets of a burst hit {w.FirstHits:P0}, the rest {w.LaterHits:P0}; shortest sight to kill {w.ShortestSight * 1000:0} ms");
        }
    }
}
