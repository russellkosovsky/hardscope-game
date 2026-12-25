using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>The two levers and the blast door before the Forge, with the real player's hands and the secret asleep: dead without power, free in any order, the way is shut before and open after, for feet and for the dead. In the test house the door hangs between hall and yard; with -hsMap on that map's own markers.</summary>
    public class ZmLevers : Scenario
    {
        static bool Own => ScenarioRunner.Arg("-hsMap") == null && ZmKit.Map == ZmKit.Blackridge; // inside a suite of another map: that map
        public override MatchConfig Config { get { ZombiesMode.HeroFactory = null; if (Own) { SceneManager.sceneLoaded -= Furnish; SceneManager.sceneLoaded += Furnish; } return new MatchConfig { mode = GameMode.Zombies, scene = Own ? "Dev_Zombies" : ZmKit.Map }; } }
        static void Furnish(Scene s, LoadSceneMode how)
        {
            if (!MapInfo.Current || MapMarker.Find(MarkerType.ZmQuest).Count > 0) return; foreach (var m in MapMarker.Find(MarkerType.ZmDoor)) if (m.name == "Join_hall_yard") m.gameObject.SetActive(false); foreach (var m in MapMarker.Find(MarkerType.ZmTrap)) m.gameObject.SetActive(false);
            Mark("blastdoor", new Vector3(18, 0, 6.15f), 180, new Vector3(2.2f, 2.5f, 0.3f), "hall,yard"); Mark("lever_bunker", new Vector3(12, 1.2f, -6f), 0, Vector3.one, "hall"); Mark("lever_situation", new Vector3(24f, 1.2f, 3.5f), -90, Vector3.one, "hall");
        }
        static void Mark(string id, Vector3 at, float yaw, Vector3 size, string zone) { var m = new GameObject("Quest_" + id).AddComponent<MapMarker>(); m.type = MarkerType.ZmQuest; m.id = id; m.size = size; m.zone = zone; m.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); }

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Hero, 20, "the night begins"); var m = ZombiesMode.Current; var me = m.Hero as PlayerActor; me.Invulnerable = true; yield return new WaitForSeconds(0.6f); var d = ZmBlastDoor.Current; t.Expect(d && d.Door && d.Levers[0] && d.Levers[1], "two levers and a door"); if (!d) yield break; if (ZmSecret.Asleep) t.Expect(ZmSecret.Current.Parts.Count == 0 && Object.FindObjectsByType<QuestSpot>(FindObjectsInactive.Exclude).Length == 1, "nothing else of the secret is there");
            var door = d.Door.transform; Vector3 a = door.TransformPoint(0, 0, 2f), b = door.TransformPoint(0, 0, -2f); bool Way() { var p = new NavMeshPath(); return NavMesh.SamplePosition(a, out var x, 1.2f, NavMesh.AllAreas) && NavMesh.SamplePosition(b, out var y, 1.2f, NavMesh.AllAreas) && NavMesh.CalculatePath(x.position, y.position, NavMesh.AllAreas, p) && p.status == NavMeshPathStatus.PathComplete && Vector3.Distance(p.corners[^1], y.position) < 0.5f && p.corners.Length < 6; }
            bool Free() => !Physics.CheckCapsule(door.position + Vector3.up * 0.6f, door.position + Vector3.up * 1.5f, 0.3f, Layers.MoveMask, QueryTriggerInteraction.Ignore);
            t.Expect(!Way() && !Free(), "shut for the dead and for feet"); IEnumerator Go(Component c) { var p = c.transform.position + c.transform.forward * 1.1f; if (Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var h, 4f, 1 << Layers.Default)) p = h.point; me.Teleport(p + Vector3.up * 0.02f, Quaternion.LookRotation(-c.transform.forward).eulerAngles.y); yield return new WaitForSeconds(0.4f); }
            yield return Go(d.Door); t.Expect(HudState.Prompt == "Two bolts hold it", $"the door says \"{HudState.Prompt}\""); t.Shot("door_shut"); yield return Go(d.Levers[1]); t.Expect(HudState.Prompt == ZombiesMode.Current.NeedsPower, $"a lever without power says \"{HudState.Prompt}\""); d.Levers[1].Interact(me); yield return new WaitForSeconds(0.5f); t.Expect(!d.Levers[1].Thrown, "and does not move");
            m.TurnPowerOn(); yield return new WaitForSeconds(4f); yield return Go(d.Levers[1]); t.Expect(HudState.Prompt == "Throw the lever", $"with power it says \"{HudState.Prompt}\""); t.Shot("lever"); var points = m.Points; d.Levers[1].Interact(me); yield return new WaitForSeconds(0.8f); t.Expect(d.Levers[1].Thrown && d.Levers[1].Prompt(me) == null && !d.IsOpen, "one is down, the door still shut"); yield return Go(d.Door); t.Expect(HudState.Prompt == "One bolt still holds it", $"the door says \"{HudState.Prompt}\"");
            d.Levers[0].Interact(me); yield return new WaitForSeconds(0.8f); t.Expect(d.IsOpen, "both down, in the other order: open"); t.Expect(m.Points == points + 200, "each pays a hundred"); yield return new WaitForSeconds(4.5f); t.Expect(Way() && Free(), "open for the dead and for feet"); t.Expect(m.Zones.IsOpen(ZmZones.Split(d.Door.At.Zone)[1]), "the zone behind belongs to the house"); yield return Go(d.Door); t.Expect(string.IsNullOrEmpty(HudState.Prompt), $"no prompt is left ({HudState.Prompt})"); t.Shot("door_open");
        }
    }
}
