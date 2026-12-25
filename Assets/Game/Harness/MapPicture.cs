using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>The picture of a map for its card in the menus, taken in the finished game instead of the editor (there: MenuBuilder.Photograph): from the first IntroCamera marker, no HUD, nobody about.  python3 -I Tools/app.py play MapPicture .swarm/pic -- -hsMap ZM_WhiteHouse</summary>
    public class MapPicture : Scenario
    {
        static string Map => ScenarioRunner.Arg("-hsMap", "ZM_WhiteHouse");
        public override MatchConfig Config => new() { mode = Map.StartsWith("ZM_") ? GameMode.Zombies : GameMode.TeamDeathmatch, scene = Map, friendlyBots = 0, enemyBots = 0 };
        public override IEnumerator Run(ScenarioRunner t)
        {
            var all = MapMarker.Find(MarkerType.IntroCamera); t.Expect(all.Count > 0, $"{Map} has {all.Count} IntroCamera markers"); yield return new WaitForSeconds(1.5f); foreach (var a in Object.FindObjectsByType<Actor>(FindObjectsInactive.Exclude)) if (a != Local.Actor) a.gameObject.SetActive(false);
            var cam = new GameObject("Picture").AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 50; cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500; cam.cullingMask = ~(1 << 5 | 1 << Layers.Viewmodel); cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; Local.View = cam;
            for (var k = 0; k < all.Count; k++) { cam.transform.SetPositionAndRotation(all[k].transform.position, all[k].transform.rotation); for (var i = 0; i < 12; i++) { Capture.Render(cam, 640, 360, false); yield return null; } File.WriteAllBytes(Path.Combine(t.OutDir, k == 0 ? Map + ".png" : $"{Map}_{k + 1}.png"), Capture.Render(cam, 1920, 1080, false)); }
        }
    }
}
