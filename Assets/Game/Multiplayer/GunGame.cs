using System.Collections.Generic;

namespace Hardscope
{
    /// <summary>Every kill moves you on to the next gun. The last one is the knife. Being knifed costs a step.</summary>
    public class GunGame : FreeForAll
    {
        static readonly string[] Ladder = { "p9", "r357", "sawnoff", "spx", "smg45", "smg9", "carbine", "ak", "lmg", "warden", "longbow", "reaper", "knife" };
        readonly Dictionary<Actor, int> _step = new(); readonly List<string> _ladder = new();
        public override string Name => "GUN GAME";
        public override int StreaksAllowed => 0;
        public override string Brief => "Every kill is a new gun. Finish with the knife";
        protected override int ScoreFor(Actor a) => a && _step.TryGetValue(a, out var s) ? s : 0;
        public override int Limit => _ladder.Count;
        public override bool Decided { get { foreach (var s in _step.Values) if (s >= _ladder.Count) return true; return false; } }

        public override void Begin()
        {
            foreach (var id in Ladder) if (!WeaponCatalog.Instance || WeaponCatalog.Get(id)) _ladder.Add(id);
            var want = M.Config.scoreLimit; if (want > 1 && want < _ladder.Count) _ladder.RemoveRange(want - 1, _ladder.Count - want); // a shorter ladder still ends on the knife
        }
        string GunFor(Actor a) => _ladder[System.Math.Min(ScoreFor(a), _ladder.Count - 1)];
        public override Loadout Fit(Actor a, Loadout wanted) => new() { name = Name, primary = GunFor(a), secondary = "", lethal = LethalType.None, tactical = TacticalType.None };

        public override void OnKill(in KillInfo k)
        {
            var melee = k.Final.Type == DamageType.Melee; if (!k.Killer || k.Killer == k.Victim) return;
            if (melee && ScoreFor(k.Victim) > 0) { _step[k.Victim] = ScoreFor(k.Victim) - 1; if (k.Victim.IsLocalPlayer) GameEvents.Announce("SET BACK", "Knifed. One gun lost", AnnounceKind.Bad); }
            if (ScoreFor(k.Killer) == _ladder.Count - 1 && _ladder[^1] == "knife" && !melee) return; // only the knife finishes it
            _step[k.Killer] = ScoreFor(k.Killer) + 1; if (Decided) return;
            M.Rearm(k.Killer, GunFor(k.Killer)); if (k.Killer.IsLocalPlayer) GameEvents.Announce(Arsenal.Get(GunFor(k.Killer)).displayName, $"{ScoreFor(k.Killer) + 1} of {_ladder.Count}", AnnounceKind.Good);
        }
    }
}
