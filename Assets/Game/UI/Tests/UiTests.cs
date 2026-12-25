using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    public class UiTests
    {
        [TestCase("TEAM DEATHMATCH", "Team deathmatch")] [TestCase("YOU SURVIVED 9 ROUNDS", "You survived 9 rounds")] [TestCase("KR-74", "KR-74")] [TestCase("VK-4 Carbine", "VK-4 Carbine")] [TestCase("360", "360")] [TestCase("WE HAVE B", "We have B")] [TestCase("", "")]
        public void Voice(string said, string shown) => Assert.AreEqual(shown, Ui.Voice(said));

        [TestCase("Anna", "Anna")] [TestCase("Long Name Here", "Long Name Here")] [TestCase("<size=300>Anna</size>", "size=300Anna/size")] [TestCase("Ben\\nBen", "BennBen")] [TestCase("a\nb\u200b\u202e", "ab")] [TestCase("   ", "Player")] [TestCase("", "Player")] [TestCase(null, "Player")] [TestCase("0123456789012345678901234", "01234567890123456789")] [TestCase("\ud83d\ude00", "Player")]
        public void NamesFromOtherMacsAreHarmless(string sent, string shown) { Assert.AreEqual(shown, Together.Name(sent)); Assert.AreEqual(shown, Together.Name(Together.Name(sent)), "cleaning twice changes nothing"); }
        [Test] public void AGoodNameIsNotCopied() { var n = new string("Anna".ToCharArray()); Assert.AreSame(n, Together.Name(n)); }
        [Test] public void WhatIsHostedCanBePlayedTogether() { Assert.AreEqual(3, Together.Modes.Length); foreach (var m in Together.Modes) { Assert.IsNotNull(m.limits, m.name); Assert.GreaterOrEqual(m.limits.Length, 2); } }

        /// <summary>However long a load takes, the line goes on, and it never says "done" by itself.</summary>
        [Test] public void TheLoadingLineNeverStandsAndNeverArrives()
        {
            var last = -1f; for (var share = 0f; share < 20f; share += 0.05f) { var at = LoadingCard.Line(share); Assert.Greater(at, last, $"at {share:0.00} of the usual time"); Assert.Less(at, 1f); Assert.Less(at - last, last < 0 ? 2f : 0.051f, "without a jump"); last = at; }
            Assert.AreEqual(0.5f, LoadingCard.Line(0.5f), 1e-4f); Assert.That(LoadingCard.Line(1f), Is.InRange(0.8f, 0.92f), "a load that takes as long as last time ends with a short run home");
        }
        [Test] public void AMapIsNewUntilItWasPlayedOnThisMac()
        {
            const string map = "ZM_WhiteHouse"; if (GameSettings.Persist) Assert.Ignore("would look at what this editor has played"); var was = Play.LoadedIn(map); try
            {
                Play.KeepLoad(map, 0); Assert.IsTrue(Play.IsNew(map)); Play.KeepLoad(map, 4.2f); Assert.IsFalse(Play.IsNew(map)); Assert.AreEqual(4.2f, Play.LoadedIn(map));
                foreach (var old in new[] { "MP_Drydock", "MP_Outpost", "MP_Highline", "ZM_Blackridge" }) Assert.IsFalse(Play.IsNew(old), old + " was there before anybody noted what was played");
            }
            finally { Play.KeepLoad(map, was); }
        }

        [Test] public void LevelsRiseAndNeverSkip() { var last = 1; for (var xp = 0; xp < 200000; xp += 50) { var (l, p, _, _) = Rank.Of(xp); Assert.That(l, Is.InRange(last, last + 1)); Assert.That(p, Is.InRange(0f, 1f)); last = l; } Assert.Greater(last, 20); }

        [Test] public void EveryContractIdHasArt()
        {
            var medals = "headshot quickscope noscope spin360 collateral longshot pointblank wallbang airborne slidekill revenge buzzkill firstblood capture defend melee explosive streak5 streak10 streak15 streak20 streak25".Split(' ').Concat(Enumerable.Range(2, 7).Select(n => "multi" + n)); foreach (var m in medals) Assert.IsNotNull(IconSet.Get("medal_" + m), m);
            foreach (var p in "ironhide quickhands hairtrigger secondwind fleetfoot deadeye".Split(' ')) Assert.IsNotNull(IconSet.Get("perk_" + p), p); foreach (var p in "resupply deathblow doublepay nuke barricade cratesale".Split(' ')) Assert.IsNotNull(IconSet.Get("power_" + p), p); foreach (var i in "recon mortar gunship nuke pad_look pad_aim pad_press pad_deep pad_tap2 pad_spread".Split(' ').Concat(Classes.Perks.Select(p => p.id))) Assert.IsNotNull(IconSet.Get(i), i); Assert.IsNull(IconSet.Get("nonsense"));
        }
        /// <summary>A new player has earned nothing yet, and a part that does not fit would be silently missing.</summary>
        [Test] public void HouseClassesFitANewPlayer()
        {
            var was = GameSettings.HouseRules; GameSettings.HouseRules = true; try
            {
                var all = GameSettings.Fresh().classes; Assert.LessOrEqual(all.Count, Classes.Defaults); foreach (var l in all)
                {
                    Assert.That(l.name.Length, Is.InRange(1, Classes.LongestName)); Assert.AreEqual(3, l.perks.Distinct().Count(p => Classes.Perks.Any(x => x.id == p)), l.name);
                    foreach (var (id, gear, second) in new[] { (l.primary, l.primaryGear, false), (l.secondary, l.secondaryGear, true) })
                    {
                        var gun = WeaponCatalog.Get(id); Assert.IsNotNull(gun, id); Assert.IsTrue(gun.inMultiplayer && gun.isSecondary == second, id); foreach (GearSlot s in System.Enum.GetValues(typeof(GearSlot))) Assert.AreEqual(gear[s] ?? "", Gear.On(gun, gear, s)?.Id ?? "", $"{l.name}: {s} of {id}");
                        Assert.IsTrue(string.IsNullOrEmpty(gear.camo) || Gear.Camo(gear.camo) is { Headshots: 0 }, $"{l.name}: camo {gear.camo}");
                    }
                }
            }
            finally { GameSettings.HouseRules = was; }
        }
        [Test] public void CustomClassesComeAndGo()
        {
            var d = GameSettings.Data; var was = JsonUtility.ToJson(d); try
            {
                if (GameSettings.Persist) Assert.Ignore("would change the settings of this editor"); d.classes.Clear(); d.selectedClass = 1; Assert.AreEqual(5, Classes.Count); Assert.IsFalse(Classes.Changed(1)); Classes.Get(1).primaryGear.muzzle = "brake"; Assert.IsTrue(Classes.Changed(1)); Assert.IsFalse(Classes.Changed(0));
                Assert.IsTrue(Classes.Add()); Assert.AreEqual((6, 5, "Custom 1", "carbine", "brake"), (Classes.Count, Classes.Chosen, Classes.Current.name, Classes.Current.primary, Classes.Current.primaryGear.muzzle)); Classes.Current.primary = "ak"; Assert.AreEqual("carbine", Classes.Get(1).primary, "a copy, not the same one"); var saved = JsonUtility.FromJson<SettingsData>(JsonUtility.ToJson(d)); Assert.AreEqual((6, 5, "ak"), (saved.classes.Count, saved.selectedClass, saved.classes[5].primary), "and it is saved");
                Classes.Rename(5, "  Night shift "); Assert.AreEqual("Night shift", Classes.Get(5).name); Classes.Rename(5, "   "); Assert.AreEqual("Night shift", Classes.Get(5).name); Classes.Rename(1, "Mine"); Assert.AreEqual("Assault", Classes.Get(1).name, "a default class keeps its name");
                Classes.Reset(1); Assert.IsFalse(Classes.Changed(1)); while (Classes.Add()) { } Assert.AreEqual(Classes.Most, Classes.Count); Assert.AreEqual(Classes.Most, Classes.All.Select(c => c.name).Distinct().Count()); Assert.AreEqual(0, Classes.Number(9));
                Classes.Remove(0); Assert.AreEqual(Classes.Most, Classes.Count, "a default class stays"); Classes.Remove(7); Assert.AreEqual((9, 7), (Classes.Count, Classes.Chosen)); while (Classes.Count > 5) Classes.Remove(Classes.Count - 1); Assert.AreEqual(0, Classes.Chosen); Assert.AreEqual("Quickscope", GameSession.Loadout.name);
            }
            finally { JsonUtility.FromJsonOverwrite(was, d); }
        }
        [Test] public void DefaultClassesUseRealWeapons() { for (var i = 0; i < Classes.Defaults; i++) { var l = Classes.Get(i); Assert.IsNotNull(WeaponCatalog.Get(l.primary), l.primary); Assert.IsFalse(WeaponCatalog.Get(l.primary).isSecondary, l.primary); Assert.IsTrue(WeaponCatalog.Get(l.secondary).isSecondary, l.secondary); Assert.AreEqual(3, l.perks.Distinct().Count()); } }
        [Test] public void CreditsNameEveryAuthor() { var baked = Resources.Load<TextAsset>("Credits").text; foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText("Tools/assets/credits.json"), "\"author\": \"([^\"\\\\]+)\"")) StringAssert.Contains(m.Groups[1].Value, baked); }
        [Test] public void CcByWorksSayTheyWereChanged()
        {
            var by = false; var author = false; var works = 0; foreach (var line in Resources.Load<TextAsset>("Credits").text.Split('\n')) { if (line.StartsWith("# ")) { by = line.StartsWith("# CC BY"); author = false; } else if (line.StartsWith("@ ")) author = true; else if (by && author && line.Length > 0) { works++; StringAssert.Contains("(", line); StringAssert.Contains("http", line); } }
            Assert.Greater(works, 50);
        }
        [Test] public void WeaponScalesStayOnTheScale() { foreach (var w in WeaponCatalog.Instance.weapons) for (var i = 0; i < 5; i++) Assert.That(GunBars.Share(w, i), Is.InRange(0f, 1f), w.id); }
    }
}
