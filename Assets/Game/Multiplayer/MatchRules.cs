using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What makes one mode different from another: scoring, loadouts, objectives and when it is over. MultiplayerMatch runs everything else.</summary>
    public abstract class MatchRules
    {
        protected MultiplayerMatch M { get; private set; }
        protected readonly int[] Score = new int[3];
        public abstract string Name { get; }
        /// <summary>One line telling the player what to do.</summary>
        public abstract string Brief { get; }
        public virtual bool Teams => true;
        /// <summary>Score that wins. 0 = play to the clock.</summary>
        public virtual int Limit => M.Config.scoreLimit;
        public virtual IReadOnlyList<IObjective> Objectives => Array.Empty<IObjective>();

        public void Bind(MultiplayerMatch m) => M = m;
        public virtual void Begin() { }
        public virtual void Tick(float dt) { }
        public virtual void OnKill(in KillInfo kill) { }
        /// <summary>How much this mode wants somebody of that side to come back here, from -1 to 1.</summary>
        public virtual float Favour(Team side, Vector3 at) => 0f;
        /// <summary>The class an actor really gets in this mode.</summary>
        public virtual Loadout Fit(Actor a, Loadout wanted) => wanted;
        public virtual int ScoreOf(Team team) => (int)team is 1 or 2 ? Score[(int)team] : 0;
        /// <summary>A guest's copy of what the host has counted.</summary>
        public void Mirror(int alpha, int bravo) { Score[1] = alpha; Score[2] = bravo; }
        public virtual bool Decided => M.ScoreLimit > 0 && (Score[1] >= M.ScoreLimit || Score[2] >= M.ScoreLimit);
        /// <summary>Winning team, or None for a draw. Free-for-all modes name an actor instead.</summary>
        public virtual Team Winner => Score[1] == Score[2] ? Team.None : Score[1] > Score[2] ? Team.Alpha : Team.Bravo;
        public virtual Actor WinningActor => null;
        /// <summary>How many of the four killstreaks this mode allows, cheapest first.</summary>
        public virtual int StreaksAllowed => 4;

        public static MatchRules For(GameMode mode) => mode switch { GameMode.FreeForAll => new FreeForAll(), GameMode.Domination => new Domination(), GameMode.SnipersOnly => new SnipersOnly(), GameMode.GunGame => new GunGame(), _ => new TeamDeathmatch() };
    }

    public class TeamDeathmatch : MatchRules
    {
        public override string Name => "TEAM DEATHMATCH";
        public override string Brief => M.ScoreLimit > 0 ? $"First team to {M.ScoreLimit} kills" : "Most kills wins";
        public override void OnKill(in KillInfo k) { if (k.Killer && k.Killer.Team != k.Victim.Team && (int)k.Killer.Team is 1 or 2) Score[(int)k.Killer.Team]++; }
    }

    /// <summary>Team Deathmatch with bolt guns, scopes and knives.</summary>
    public class SnipersOnly : TeamDeathmatch
    {
        static readonly string[] Rifles = { "longbow", "warden", "longbow", "reaper" };
        public override string Name => "SNIPERS ONLY";
        public override int StreaksAllowed => 1;
        public override string Brief => $"Scopes and knives. First team to {M.ScoreLimit}";
        public override Loadout Fit(Actor a, Loadout wanted)
        {
            var l = wanted.Clone(); var own = l.primaryGear; l.secondaryGear = new GunSetup(); l.primaryGear = Arsenal.IsSniper(l.primary) ? new GunSetup { muzzle = own.muzzle, magazine = own.magazine, camo = own.camo } : new GunSetup();   // scopes stay on
            if (!Arsenal.IsSniper(l.primary)) l.primary = a.IsPerson ? "longbow" : Rifles[a.Id % 6 % Rifles.Length];   // six to a side: both get the same rifles
            l.secondary = ""; l.lethal = LethalType.None; return l;
        }
    }

    /// <summary>Everyone for themselves. The HUD's two scores are the player's own and the best of the rest.</summary>
    public class FreeForAll : MatchRules
    {
        public override string Name => "FREE-FOR-ALL";
        public override string Brief => $"Trust nobody. First to {M.ScoreLimit} kills";
        public override bool Teams => false;
        protected virtual int ScoreFor(Actor a) => a.Stats.Kills;
        public override Actor WinningActor { get { Actor best = null; foreach (var a in M.Everyone) if (!best || ScoreFor(a) > ScoreFor(best) || ScoreFor(a) == ScoreFor(best) && a.Stats.Deaths < best.Stats.Deaths) best = a; return best; } }
        public override Team Winner => Team.None;
        public override bool Decided { get { if (M.ScoreLimit <= 0) return false; foreach (var a in M.Everyone) if (ScoreFor(a) >= M.ScoreLimit) return true; return false; } }
        public override int ScoreOf(Team team)
        {
            var me = Local.Actor; var rest = 0; foreach (var a in M.Everyone) if (a != me) rest = Math.Max(rest, ScoreFor(a));
            return me && team is Team.None or Team.Alpha && me ? ScoreFor(me) : rest;
        }
    }
}
