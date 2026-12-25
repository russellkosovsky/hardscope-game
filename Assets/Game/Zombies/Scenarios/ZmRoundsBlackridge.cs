using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>ZmRounds on a real map (Blackridge, or -hsMap): the first doors open in round 3, everything in round 5, and the hero roams wherever it can. -hsRounds 25 for a long night.</summary>
    public class ZmRoundsBlackridge : ZmRounds
    {
        protected override string Map => ZmKit.Map; protected override int Last => int.Parse(ScenarioRunner.Arg("-hsRounds", "8"));
        protected override void Open(ZombiesMode mode, int round)
        {
            if (round >= 5) ZmKit.OpenEverything(mode); else if (round >= 3) foreach (var g in ZmKit.FirstDoors(mode)) g.Open(mode.Hero.transform.position);
        }
        protected override Vector3 Somewhere(ZombiesMode mode) { var open = mode.SpawnPoints.Where(p => mode.Zones.IsOpen(p.Zone)).ToArray(); var p = open[Random.Range(0, open.Length)]; return p.Window ? p.Window.transform.position + p.Window.transform.forward * 1.5f : p.Position; }
    }
}
