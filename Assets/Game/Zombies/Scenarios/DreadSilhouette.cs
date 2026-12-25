using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>Takes the eight steps of a walk from the side, before green, for T_DreadShadow (Tools/maps/whitehouse/dread.py shadow [dir]). app.py play DreadSilhouette [dir]</summary>
    public class DreadSilhouette : Scenario
    {
        public override MatchConfig Config => ZmKit.Match(ZmKit.Map);
        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => ZmKit.Mode && ZmKit.Mode.Phase == MatchPhase.Playing, 20, "mode running"); ZmKit.Hero.Invulnerable = true; var c = new GameObject("Film").AddComponent<Camera>(); c.enabled = false; c.orthographic = true; c.orthographicSize = 1.05f; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.green; c.nearClipPlane = 0.1f; c.farClipPlane = 8f; c.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.position = new Vector3(0, 299.5f, 0); floor.transform.localScale = new Vector3(60, 1, 6); floor.GetComponent<Renderer>().enabled = false; var g = new DreadGuest(null); g.Show(new Vector3(-20, 300, 0), Quaternion.LookRotation(Vector3.right), "gala", 11); g.Go(new Vector3(28, 300, 0), UndeadGait.Walk, 1f, true); var shot = 0; var next = 2f;
            for (var s = 0f; shot < 8; s += Time.deltaTime) { g.Step(Time.deltaTime); if (s >= next) { next += 0.155f; c.transform.SetPositionAndRotation(g.At.position + new Vector3(0, 0.98f, -4), Quaternion.identity); t.Shot("walk_" + shot++, c, 512, 512); } yield return null; }
        }
    }
}
