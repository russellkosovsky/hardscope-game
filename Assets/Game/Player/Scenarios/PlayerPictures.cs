using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What the player sees in every pose. Look at these.</summary>
    public class PlayerPictures : Scenario
    {
        public override string Scene => "Dev_Range";
        public override IEnumerator Run(ScenarioRunner t)
        {
            var p = ScriptedInput.Enter(out var h, new Vector3(0, 0, -4), 0, new Loadout { primary = "carbine", secondary = "longbow" }); WaitForSeconds W(float s) => new(s);
            yield return W(1f); t.Expect(Local.Player != null && Local.View, "player is in"); t.Shot("hip");
            h.Move = Vector2.up; yield return W(0.4f); t.Shot("sprint"); h.Crouch = true; yield return W(0.22f); t.Shot("slide"); h.Rest(); yield return W(0.8f);
            h.Ads = true; yield return W(0.5f); t.Shot("ads"); h.Fire = true; yield return W(0.12f); t.Shot("ads_fire"); yield return W(0.6f); t.Shot("ads_spray"); h.Rest(); yield return W(0.5f);
            h.Reload = true; yield return W(0.9f); t.Shot("reload"); h.Rest(); yield return W(1.8f);
            h.Slot = 2; yield return W(1.2f); t.Shot("sniper_hip"); h.Ads = true; yield return W(0.13f); t.Shot("scoping"); yield return W(0.5f); t.Shot("scoped"); h.Zoom = true; yield return W(0.3f); t.Shot("scoped_zoom2"); h.Zoom = false; h.Turn = new Vector2(160, 30); yield return W(0.12f); t.Shot("scoped_swing"); h.Rest(); yield return W(0.5f);
            p.Teleport(new Vector3(-18, 0, 5), 20); yield return W(0.4f); t.Shot("indoors"); h.Fire = true; yield return W(0.05f); t.Shot("sniper_fire"); h.Rest(); yield return W(0.4f); t.Shot("bolt"); yield return W(0.8f);
            h.Slot = 1; p.Teleport(new Vector3(0, 0, 0), 0); yield return W(1f); h.Lethal = true; yield return W(0.35f); t.Shot("cooking"); h.Lethal = false; yield return W(0.12f); t.Shot("throw"); yield return W(1f); h.Melee = true; yield return W(0.12f); t.Shot("melee"); h.Rest(); yield return W(1f);
            h.Prone = true; yield return W(0.6f); t.Shot("prone"); h.Rest(); yield return W(0.2f);
            p.Flash(1f, 2f); p.ApplyDamage(new DamageInfo { Amount = 1000, Direction = Vector3.back }); yield return W(0.3f); t.Shot("death1"); yield return W(1f); t.Shot("death2");
        }
    }
}
