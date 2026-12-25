using System;
using System.Collections.Generic;

namespace Hardscope
{
    /// <summary>
    /// Every check of the mode on the White House, and the short ones of what lives only there: special undead, who comes where, the levers. About ten minutes.
    /// What takes long is run by itself, and is named at the end of the report so that nobody takes it for checked: bosses, events, guns, the large secret and the small ones.
    /// </summary>
    public class ZmSuiteWhiteHouse : ZmSuite
    {
        static readonly string[] Own = { "ZmSpecials", "ZmLevers", "ZmWhoComes" }; const string Long = "ZmPlaces, ZmBossFights, ZmEventRounds, ZmArms, ZmSmallSecrets, ZmQuestSuite, ZmBreakSuite, ZmOdds";
        protected override string Map => ZmKit.WhiteHouse;
        protected override List<Scenario> All(ScenarioRunner t)
        {
            // Without the bites of the hounds and the reviewer's old finds: both are about the mode, not the map, and measured on Blackridge.
            var all = new List<Scenario> { new ZmEdges(), new ZmEconomyBlackridge(), new ZmRoundsBlackridge(), new ZmPerf(), new ZmRealPlayer() };
            foreach (var name in Own) if (Find(name) is { } s) all.Add(s); else t.Fail($"there is no scenario {name} any more"); t.Log("NOT CHECKED here, each has a run of its own: " + Long); return all;
        }
        static Scenario Find(string name) { foreach (var a in AppDomain.CurrentDomain.GetAssemblies()) if (a.GetType("Hardscope." + name) is { } s) return (Scenario)Activator.CreateInstance(s); return null; }
    }
}
