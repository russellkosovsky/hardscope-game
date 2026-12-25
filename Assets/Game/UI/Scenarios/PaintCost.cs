using System.Collections;
using System.Diagnostics;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What the first coat of paint costs: the time of GunPaint.Apply on a first-person gun that nobody has painted yet, each gun in another camo, then the same again. GunView does it at the spawn, not when the gun is first raised.
    ///   python3 -I Tools/app.py play PaintCost .swarm/cost --seconds 60</summary>
    public class PaintCost : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return MenuGallery.Wait(1); var i = 0; float most = 0;
            foreach (var w in WeaponCatalog.Instance.weapons)
            {
                if (!w || !w.inMultiplayer || !w.viewmodelPrefab || w.weaponClass == WeaponClass.Melee) continue; var gun = Gear.Fit(w, new GunSetup { camo = Gear.Camos[i++ % Gear.Camos.Length].Id, magazine = "extended" }); var watch = new Stopwatch(); double Ms(System.Action a) { watch.Restart(); a(); return watch.Elapsed.TotalMilliseconds; }
                ViewmodelRig rig = null; var made = Ms(() => rig = Object.Instantiate(w.viewmodelPrefab).GetComponent<ViewmodelRig>()); var dressed = Ms(() => GearModels.Dress(rig, gun)); var first = Ms(() => GunPaint.Apply(rig.gameObject, gun)); var again = Ms(() => GunPaint.Apply(rig.gameObject, gun)); most = Mathf.Max(most, (float)first);
                t.Log($"cost {w.id} {gun.parts?.camo}: model {made:0.0} ms, parts {dressed:0.0}, first coat {first:0.0}, again {again:0.00}"); Object.Destroy(rig.gameObject); yield return null; yield return null;
            }
            t.Log($"cost, the worst first coat: {most:0.0} ms");
        }
    }
}
