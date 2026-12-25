using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>Three flags. Every three seconds each one held is worth a point, so an even match reaches 200 in about eight minutes.</summary>
    public class Domination : MatchRules
    {
        const float PointEvery = 3f; readonly List<IObjective> _flags = new(3); float _clock;
        public override string Name => "DOMINATION";
        public override string Brief => $"Take and hold the flags. First to {M.ScoreLimit}";
        public override IReadOnlyList<IObjective> Objectives => _flags;

        public override void Begin() { foreach (var (label, at, radius) in Places()) _flags.Add(CaptureFlag.Create(label, at, radius, M)); Homes(); }
        public override void Tick(float dt)
        {
            if ((_clock += dt) < PointEvery) return; _clock -= PointEvery;
            foreach (var f in _flags) if ((int)f.Owner is 1 or 2) Score[(int)f.Owner]++;
        }
        /// <summary>Both sides can reach the limit in the same moment (it happened twice in ten matches): then the next point decides.</summary>
        public override bool Decided => base.Decided && Score[1] != Score[2];
        public override void OnKill(in KillInfo k)
        {
            if (!k.Killer || k.Killer == k.Victim) return;
            foreach (CaptureFlag f in _flags) if (f.Owner == k.Killer.Team && (f.Contains(k.Victim) || f.Contains(k.Killer))) { M.Medals.Award(k.Killer, "defend"); return; }
        }

        /// <summary>
        /// While a side holds its home flag, more of its people come back around that one: a home flag off the way from the spawns (Outpost's A) otherwise stands empty and falls to the first who walks by.
        /// Only the home flag: whoever came back beside the middle one would never lose it again.
        /// </summary>
        public override float Favour(Team side, Vector3 at)
        {
            var home = _home[(int)side]; return home != null && home.Owner == side ? Mathf.Clamp01(1f - Vector3.Distance(home.Position, at) / 25f) : 0f;
        }
        readonly IObjective[] _home = new IObjective[3];
        /// <summary>Home is the flag farthest from where the others start.</summary>
        void Homes()
        {
            for (var t = 1; t <= 2; t++) { var them = Middle(t == 1 ? MarkerType.SpawnBravo : MarkerType.SpawnAlpha); var far = 0f; foreach (var f in _flags) { var d = Vector3.Distance(f.Position, them); if (d > far) { far = d; _home[t] = f; } } }
        }

        /// <summary>The map's Flag markers, or three sensible spots between the two sides.</summary>
        static IEnumerable<(string, Vector3, float)> Places()
        {
            var marks = MapMarker.Find(MarkerType.Flag);
            if (marks.Count >= 3) { foreach (var m in marks) yield return (string.IsNullOrEmpty(m.id) ? m.name[^1..] : m.id, m.transform.position, Mathf.Max(2.5f, m.radius)); yield break; }
            var a = Middle(MarkerType.SpawnAlpha); var b = Middle(MarkerType.SpawnBravo); var names = new[] { "A", "B", "C" };
            for (var i = 0; i < 3; i++) { var p = Vector3.Lerp(a, b, 0.2f + 0.3f * i); if (NavMesh.SamplePosition(p, out var h, 8f, NavMesh.AllAreas)) p = h.position; yield return (names[i], p, 3.5f); }
        }
        static Vector3 Middle(MarkerType t) { var l = MapMarker.Find(t); if (l.Count == 0) return MapInfo.Current ? MapInfo.Current.playArea.center : Vector3.zero; var s = Vector3.zero; foreach (var m in l) s += m.transform.position; return s / l.Count; }
    }
}
