using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Rebuilds the armoury from what Tools/weapons made: import settings, materials, prefabs, icons, data, catalog. Safe to run again.
    ///   python3 -I Tools/u.py method Hardscope.EditorTools.Armoury.Build -- -ids carbine,p9      (no -ids: everything)
    /// </summary>
    public static class Armoury
    {
        static string[] Ids() => ScenarioRunner.Arg("-ids")?.Split(',') ?? WeaponTuning.Ids.Append("throw").ToArray();

        [MenuItem("Hardscope/Weapons/Build Armoury")]
        public static void Build()
        {
            var ids = Ids(); WeaponImport.Apply(ids.Concat(new[] { "Shared", "arms", "grenades" })); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (var id in ids)
            {
                var vm = WeaponPrefabs.Viewmodel(id); if (id == "throw") continue; var w = WeaponPrefabs.World(id); WeaponIcons.Draw(id, w.gameObject);
                Debug.Log($"[HS] {id}: {vm.clips.Length} clips, ads {vm.adsPosition:F4} {vm.adsEuler:F2}, bounds {w.GetComponent<LODGroup>().size:F2} m");
            }
            foreach (var id in WeaponTuning.Grenades) WeaponIcons.Draw(id, WeaponPrefabs.Grenade(id));
            WeaponTuning.Write();
        }
    }
}
