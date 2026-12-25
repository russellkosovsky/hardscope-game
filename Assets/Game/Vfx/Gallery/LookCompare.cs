using System.Collections;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>Pictures of -hsScene at fixed views, at full scale, on the tiers of -hsTiers (0,2 = Performance and High) or on the player's own. Run it in the editor and in a built app: the two must look the same, or ShaderStripper threw away a variant that is needed.</summary>
    public class LookCompare : Scenario
    {
        public override string Scene => "Dev_Shaders";
        public override IEnumerator Run(ScenarioRunner t)
        {
            var cam = new GameObject("CompareCam").AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; Local.View = cam;
            foreach (var tier in ScenarioRunner.Arg("-hsTiers", "-1").Split(',').Select(int.Parse))
            {
            GraphicsApplier.Preview(tier); yield return null; UniversalRenderPipeline.asset.renderScale = 1f; Random.InitState(1);
            foreach (var v in ScenarioRunner.Arg("-hsViews", "wide:-3,1.7,-12,0,4,65;wet:0,1.5,-3,8,14,60;water:3,1.6,-8,65,8,60;wall:-8,1.7,4,20,2,55").Split(';'))
            {
                var p = v.Split(':'); var f = p[1].Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); cam.transform.SetPositionAndRotation(new Vector3(f[0], f[1], f[2]), Quaternion.Euler(f[4], f[3], 0)); cam.fieldOfView = f[5];
                for (var i = 0; i < 20; i++) yield return null; t.Shot(tier < 0 ? p[0] : $"{p[0]}_{QualitySettings.names[tier]}", cam, 1280, 720);
            }
            }
            GraphicsApplier.Preview(-1);
        }
    }
}
