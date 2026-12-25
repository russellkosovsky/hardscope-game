using System.Collections;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The South Lawn while the game runs: walking leaves prints, the dead leave theirs, the snow is ash in 1814 and white again in the morning, lamps and city belong to the right night, and everybody gets from every way in to the fountain. With pictures.
    ///   u.py play GroundsNight .swarm/gn --seconds 200 -- -hsMap ZM_WhiteHouse
    /// </summary>
    public class GroundsNight : Scenario
    {
        public override MatchConfig Config { get { ZombiesMode.HeroFactory = null; return new MatchConfig { mode = GameMode.Zombies, scene = ZmKit.WhiteHouse }; } }

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Hero, 30, "mode running"); var m = ZombiesMode.Current; var me = m.Hero; me.DamageFilter = (_, _) => 0f; ZmSecret.Asleep = true;
            m.StopAllCoroutines(); m.Undead.ClearAll(); m.Undead.Pending = 0; foreach (var g in m.Gates.ToList()) g.Open(me.transform.position); yield return new WaitForSeconds(2f);
            var prints = Object.FindFirstObjectByType<SnowPrints>(); var lying = Object.FindFirstObjectByType<SnowLying>(); var old = !prints;
            if (old) // a finished game older than the grounds (Tools/app.py): the code is tried with things that are there, the look is not
            {
                t.Log("this scene has no grounds yet, only the code is tried"); var g = new GameObject("Snow"); g.SetActive(false); prints = g.AddComponent<SnowPrints>(); prints.prints = Resources.Load<VfxLibrary>("VfxLibrary").splatMarks; prints.snow = new[] { new Bounds(new Vector3(0f, 0.3f, -34f), new Vector3(52f, 3f, 33f)) }; lying = g.AddComponent<SnowLying>(); lying.snow = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).SelectMany(r => r.sharedMaterials).Where(x => x && x.name.Contains("Snow") && x.HasProperty("_BaseColor")).Distinct().Take(6).ToArray(); g.SetActive(true);
            } t.Expect(prints && prints.prints && prints.snow.Length > 0, "prints are set up"); t.Expect(lying && lying.snow.Length > (old ? 0 : 3) && lying.snow.All(x => x), $"snow knows its {(lying ? lying.snow.Length : 0)} materials"); if (!prints || !lying) yield break;

            // A step at a time over the open snow, looking back at the end
            m.Player.Teleport(new Vector3(-9f, -1.15f, -40f), 90f); yield return new WaitForSeconds(0.5f); var before = prints.Count; for (var i = 0; i < 150; i++) { var a = i / 150f * 9f; m.Player.Teleport(new Vector3(-9f + a, -1.15f, -44f + Mathf.Sin(a) * 0.6f), 90f); yield return null; }
            t.Expect(prints.Count - before is > 7 and < 20, $"9 m on foot leave {prints.Count - before} prints"); m.Player.Teleport(new Vector3(1.4f, -1.15f, -44f), 268f); yield return new WaitForSeconds(0.3f); t.Shot("prints_mine");
            before = prints.Count; for (var i = 0; i < 6; i++) { var z = m.Undead.Spawn(i == 5 ? UndeadKind.Hound : UndeadKind.Walker, 5000, UndeadGait.Walk); if (z) z.HuntFrom(new Vector3(-10f - i, -1.2f, -30f - i * 2)); } yield return new WaitForSeconds(7f); t.Expect(prints.Count - before > 20, $"six of the dead leave {prints.Count - before} in 7 s"); t.Shot("prints_theirs"); m.Undead.ClearAll();

            var snow = lying.snow[0]; var white = snow.GetColor("_BaseColor"); var lamps = GameObject.Find("Tree_Lights"); if (!old) t.Expect(lamps, "the tree shines tonight");
            foreach (var (era, name) in new[] { (ZmEra.Era.Then, "1814"), (ZmEra.Era.Dawn, "dawn"), (ZmEra.Era.Now, "tonight") })
            {
                ZmEra.Ensure().Go(era, 0f); yield return new WaitForSeconds(3f); var c = snow.GetColor("_BaseColor"); var grey = c.grayscale < white.grayscale * 0.6f; t.Expect(grey == (era == ZmEra.Era.Then), $"{name}: the snow is {(grey ? "ash" : "snow")}"); t.Expect(!lamps || lamps.activeInHierarchy == (era != ZmEra.Era.Then), $"{name}: the lamps of the tree are {(lamps && lamps.activeInHierarchy ? "lit" : "out")}");
                if (!old) t.Expect(Resources.FindObjectsOfTypeAll<Transform>().Count(x => x.name.StartsWith("Far_") && x.name is "Far_Now" or "Far_Then" or "Far_Dawn" && x.gameObject.activeInHierarchy) == 1, $"{name}: one horizon at a time"); m.Player.Teleport(new Vector3(1.5f, -1.15f, -46.5f), 0f); yield return new WaitForSeconds(0.5f); t.Shot(name + "_house"); m.Player.Teleport(new Vector3(3f, -1.15f, -24f), 187f); yield return new WaitForSeconds(0.5f); t.Shot(name + "_south");
            }
            var way = new UnityEngine.AI.NavMeshPath(); var bad = 0; foreach (var k in MapMarker.Find(MarkerType.ZmRiser).Concat(MapMarker.Find(MarkerType.ZmHoundSpawn)).Where(k => k.zone == "lawn")) if (!UnityEngine.AI.NavMesh.CalculatePath(k.transform.position, new Vector3(0f, -1.2f, -42f), UnityEngine.AI.NavMesh.AllAreas, way) || way.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) { bad++; t.Log("no way from " + k.transform.position); } t.Expect(bad == 0, "every way in on the lawn leads to the fountain");
        }
    }
}
