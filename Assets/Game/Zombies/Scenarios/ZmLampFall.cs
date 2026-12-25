using System.Collections;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The chandelier that can fall, and its light: dark without power, no shadow of its own, light with the power, out on the floor, and it burns again when it hangs. Pictures of every step. About a minute.
    ///   python3 -I Tools/app.py play ZmLampFall .swarm/lamp --seconds 200 -- -hsMap ZM_WhiteHouse
    /// </summary>
    public class ZmLampFall : Scenario
    {
        public override MatchConfig Config => ZmKit.Real();

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Hero, 60, "a night begins"); var m = ZombiesMode.Current; var me = (PlayerActor)m.Hero; me.Invulnerable = true; ZmBosses.Quiet = true; m.StopAllCoroutines(); m.Undead.ClearAll(); m.Undead.Pending = 0; m.Refund(5000);
            var trap = Object.FindObjectsByType<ZmTrap>(FindObjectsInactive.Exclude).FirstOrDefault(x => x.name.EndsWith("chandelier")); if (!trap) { t.Log("no lamp to fall on this map"); yield break; }
            var body = trap.GetComponentsInChildren<Renderer>(true).Where(r => r.name.Contains("Chandelier")).ToArray(); t.Expect(body.Length > 0 && body.All(r => r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off), "nothing on it throws a shadow");
            var light = MapMarker.Find(MarkerType.ZmPowerLight).Where(x => { var d = x.transform.position - trap.Centre; d.y = 0; return d.magnitude < 0.7f; }).Select(x => x.GetComponentInChildren<Light>(true)).FirstOrDefault(l => l); t.Expect(light, "the map has a lamp over the trap"); if (!light) yield break;
            t.Expect(!MapMarker.Find(MarkerType.ZmPowerLight).Any(x => (x.transform.position - light.transform.position).sqrMagnitude < 4 && x.GetComponentsInChildren<Renderer>(true).Any(r => r.name.Contains("Chandelier"))), "only one chandelier hangs there");
            var block = new MaterialPropertyBlock(); bool Bulbs() { body[0].GetPropertyBlock(block); return block.isEmpty; } var home = light.transform.position; float Level() => light.isActiveAndEnabled ? light.intensity : 0;
            void See(Vector3 from, Vector3 to) { me.Teleport(from, 0); var d = Quaternion.LookRotation(to - (from + Vector3.up * 1.62f)).eulerAngles; me.View.SetAim(d.y, -Mathf.DeltaAngle(0, d.x)); } var away = trap.Centre + new Vector3(-1.2f, 0.03f, 10.2f);
            See(away, home); yield return new WaitForSeconds(1.5f); t.Shot("1_no_power"); t.Expect(!Bulbs() && Level() <= 0f, $"without power it is dark ({Level():0.0})");
            m.TurnPowerOn(); yield return new WaitForSeconds(10); t.Shot("2_power"); t.Expect(Bulbs() && Level() > 5f, $"with the power it burns ({Level():0.0})");
            trap.Interact(me); yield return new WaitForSeconds(WhCues.ChandelierDrop - 0.3f); t.Log($"on its way down: {light.transform.position.y - home.y:0.00} m"); yield return new WaitForSeconds(0.7f); t.Shot("3_down"); t.Expect(!Bulbs() && Level() <= 0f, "on the floor it is out"); t.Expect(home.y - light.transform.position.y > 1.5f, $"its light has come down with it ({home.y - light.transform.position.y:0.0} m)");
            yield return new WaitForSeconds(8); t.Shot("4_burning"); yield return t.Until(() => Bulbs() && Level() > 5f && Vector3.Distance(light.transform.position, home) < 0.02f, 40, "it hangs again and burns"); yield return new WaitForSeconds(1); t.Shot("5_up_again"); t.Expect(Bulbs() && Level() > 5f, "and goes on burning");
        }
    }
}
