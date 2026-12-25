using System.Collections;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>-hsParts gear: soldiers with attachments and camos on their guns at 3, 8 and 20 m as the game shows them, then close up at 3 m in each level of detail, side by side: nothing may jump, vanish or change colour from one to the next.</summary>
    public partial class BodiesInMap
    {
        static readonly (string gun, GunSetup on)[] Worn =
        {
            ("ak", new GunSetup { sight = "3x", muzzle = "suppressor", magazine = "extended", camo = "tiger" }), ("longbow", new GunSetup { muzzle = "brake", magazine = "extended", camo = "winter" }), ("smg45", new GunSetup { sight = "holo", muzzle = "suppressor", camo = "gold" }),
            ("lmg", new GunSetup { sight = "dot", muzzle = "brake", magazine = "extended", camo = "woodland" }), ("carbine", new GunSetup { sight = "holo", muzzle = "suppressor", magazine = "extended", camo = "urban" }), ("p9", new GunSetup { muzzle = "suppressor", magazine = "extended", camo = "rust" }),
        };
        IEnumerator Gear()
        {
            DummyActor Armed(int i, float side, float ahead, float yaw) { var a = Put("Soldier", side, ahead, yaw, i, i % 2 == 0 ? Team.Alpha : Team.Bravo); a.Soldier.SetWeapon(Hardscope.Gear.Fit(WeaponCatalog.Get(Worn[i].gun), Worn[i].on)); return a; }
            foreach (var d in new[] { 3f, 8f, 20f })
            {
                if (d > _clear) continue; var few = d < 4; for (var i = 0; i < Worn.Length; i++) Armed(i, (i - 2.5f) * (few ? 0.8f : 1.1f), d + (few ? 0.5f * (i % 2) : 0), i < 3 ? 55 : -55); yield return new WaitForSeconds(1.2f); Eye(0, 1.6f, 0, 0, 1.15f, d, few ? 62 : d < 10 ? 34 : 15); _t.Shot($"gear_{_map}_{d:0}m", _cam, 1728, few ? 900 : 620); Clear(); yield return null;
            }
            // The same man three times, each in one level of detail. The far one is seen from 3 m here, in play from beyond 15.
            for (var i = 0; i < Worn.Length; i++)
            {
                for (var level = 0; level < 3; level++) { var a = Armed(i, (level - 1) * 0.95f, 2.6f, 60); yield return null; foreach (var g in a.GetComponentsInChildren<WorldWeapon>().Select(w => w.GetComponent<LODGroup>()).Where(g => g)) g.ForceLOD(level); }
                yield return new WaitForSeconds(1); Eye(0, 1.45f, 0, 0, 1.15f, 2.6f, 48); _t.Shot($"levels_{_map}_{Worn[i].gun}", _cam, 1728, 760); Clear(); yield return null;
            }
        }
    }
}
