using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>Photographs the flags of Domination on every map: free, held by us and by them, half taken, from both sides, and from 40 metres.</summary>
    public class FlagLook : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        static void Set(CaptureFlag f, Team owner, Team taking = Team.None, float progress = 0f) { foreach (var (n, v) in new (string, object)[] { ("Owner", owner), ("Capturing", taking), ("Progress", progress) }) typeof(CaptureFlag).GetProperty(n).SetValue(f, v); }

        public override IEnumerator Run(ScenarioRunner t)
        {
            foreach (var map in ScenarioRunner.Arg("-hsMaps", "MP_Drydock,MP_Outpost,MP_Highline").Split(','))
            {
                GameSession.Config = new MatchConfig { scene = map, mode = GameMode.Domination, friendlyBots = 0, enemyBots = 0, spectate = true }; yield return SceneManager.LoadSceneAsync(map); yield return new WaitForSeconds(0.5f); ((MonoBehaviour)Match.Current).enabled = false;
                var cam = Reel.Eye(Vector3.up * 3, Vector3.forward, 60); var flags = Match.Current.Objectives.Cast<CaptureFlag>().OrderBy(f => f.Label).ToArray(); var short_ = map[3..];
                IEnumerator Take(string name, CaptureFlag f, float yaw, float far, float fov, Team owner, Team taking = Team.None, float progress = 0f)
                {
                    Set(f, owner, taking, progress); yield return new WaitForSeconds(1.6f); var cloth = f.transform.Find("Cloth"); var at = cloth.TransformPoint(new Vector3(0.75f, 0.45f, 0)); var from = at; for (var i = 0; i < 24; i++) { from = at + Quaternion.Euler(0, cloth.eulerAngles.y + yaw + (i + 1) / 2 * (i % 2 == 0 ? 6f : -6f), 0) * Vector3.back * far; from.y = Mathf.Max(f.Position.y + 1.7f, far > 10f ? at.y : 0f); if (!Physics.Linecast(at, from, Layers.SightMask, QueryTriggerInteraction.Ignore)) break; }
                    if (Physics.Linecast(at, from, out var h, Layers.SightMask, QueryTriggerInteraction.Ignore)) from = Vector3.Lerp(at, h.point, 0.93f); cam.Aim(from, at, fov); yield return null; yield return null; t.Shot($"{short_}_{name}", cam, 720, 480); yield return null;
                }
                yield return Take("1_free", flags[1], 20, 4, 40, Team.None); yield return Take("2_ours", flags[1], 15, 4, 40, Team.Alpha); yield return Take("3_ours_back", flags[1], 195, 4, 40, Team.Alpha); yield return Take("4_theirs", flags[2], 10, 4, 40, Team.Bravo);
                yield return Take("5_theirs_falling", flags[2], 15, 4, 40, Team.Bravo, Team.Alpha, 0.5f); yield return Take("6_ours_rising", flags[0], 165, 4, 40, Team.None, Team.Alpha, 0.6f); yield return Take("7_far", flags[1], 0, 40, 12, Team.Alpha); yield return Take("8_near", flags[2], 0, 1.3f, 40, Team.Bravo);
                foreach (var f in flags) t.Log($"{map} flag {f.Label} at {f.Position:0.0}, cloth flies towards {f.transform.Find("Cloth").eulerAngles.y + 90:0}");
            }
        }
    }
}
