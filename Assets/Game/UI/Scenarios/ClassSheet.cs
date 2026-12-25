using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Pictures of the class page: every gun it offers, as it comes, with each of its parts, and in some camos. The line of numbers under the name goes to the report beside each picture.
    ///   python3 -I Tools/app.py play ClassSheet .swarm/sheet --seconds 900 -- [-ids ak,p9] [-wear dot,holo,3x,suppressor,brake,extended,tiger,winter,gold] [-hsShotScale 2]
    /// </summary>
    public class ClassSheet : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        public override IEnumerator Run(ScenarioRunner t)
        {
            InputHints.Forced = Device.Trackpad; MenuStage.Shape = 1728f / 1117; var h = MenuHost.I; h.Page<MainMenu>().Begin(); yield return MenuGallery.Wait(0.4f); if (h.Showing<IntroOffer>()) h.Back(); JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new SettingsData()), GameSettings.Data); GameSettings.Data.selectedClass = 1; var l = Classes.Get(1);
            var ids = ScenarioRunner.Arg("-ids")?.Split(',') ?? WeaponCatalog.Instance.weapons.Where(w => w && w.inMultiplayer && w.weaponClass != WeaponClass.Melee).Select(w => w.id).ToArray(); var wear = ScenarioRunner.Arg("-wear", ",dot,holo,3x,suppressor,brake,extended,suppressor+extended,tiger,winter,gold").Split(',');
            foreach (var id in ids) GameSettings.Data.gunHeadshots.Add(new GunCount { gun = id, count = 50 });
            foreach (var id in ids)
            {
                var gun = WeaponCatalog.Get(id); var second = gun.isSecondary; var row = second ? 1 : 0; var set = new GunSetup(); if (second) { l.secondary = id; l.secondaryGear = set; } else { l.primary = id; l.primaryGear = set; }
                foreach (var w in wear)
                {
                    foreach (GearSlot s in System.Enum.GetValues(typeof(GearSlot))) set[s] = ""; set.camo = ""; var parts = w.Split('+').Select(Gear.Part).Where(p => p != null).ToList(); var camo = Gear.Camo(w); if (parts.Any(p => !Gear.For(gun, p.Slot).Contains(p))) continue; foreach (var p in parts) set[p.Slot] = p.Id; if (camo != null) { set.camo = w; if (Gear.For(gun, GearSlot.Magazine).Any()) set.magazine = "extended"; }
                    h.Open<ClassEditor>(); yield return null; var at = camo != null ? "Camo" : parts.Count > 0 ? new[] { "Sight", "Muzzle", "Magazine" }[(int)parts[0].Slot] : null; Press(at != null ? at + row : second ? "Secondary1" : "Primary0"); yield return MenuGallery.Wait(3.2f);
                    t.Shot($"{id}_{(w == "" ? "bare" : w)}"); string Say(string n) => MenuGallery.Find(h.Top, n)?.GetComponent<TextMeshProUGUI>()?.text; t.Log($"line {id} {w}: {Say("Weapon")} | {Say("Kind")} | {Say("Hand")}"); h.Back(); yield return null;
                }
            }
        }
        static void Press(string name) => MenuHost.I.Top.Root.GetComponentsInChildren<MenuEntry>().LastOrDefault(e => e.name == name)?.Click();
    }
}
