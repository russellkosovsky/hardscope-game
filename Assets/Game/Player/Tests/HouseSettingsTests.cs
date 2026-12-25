using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What a new player starts with: Resources/HouseSettings.json, written by Tools/house_settings.py.</summary>
    public class HouseSettingsTests
    {
        /// <summary>One finger, one Mac, one player: never in the file.</summary>
        static readonly string[] Personal = { "trackpadFireForce", "trackpadReleaseForce", "trackpadAimForce", "trackpadAimReleaseForce", "trackpadRestForce", "trackpadPressForce", "quality", "autoQuality", "autoStepped", "renderScale", "pointer", "trackpadIntroDone", "selectedClass", "zmBestRound", "zmBestScore", "zmRecords", "zmSecrets", "totalKills", "totalQuickscopes", "totalHeadshots", "xp", "gunHeadshots", "playerName" };
        bool _was; string _keys;
        [SetUp] public void SetUp() { _was = GameSettings.HouseRules; _keys = GameSettings.Data.bindings; GameSettings.HouseRules = true; }
        [TearDown] public void TearDown() { GameSettings.HouseRules = _was; GameSettings.Data.bindings = _keys; }

        static string File => Resources.Load<TextAsset>("HouseSettings").text;
        static string[] Names => Regex.Matches(File, "^ \"(\\w+)\":", RegexOptions.Multiline).Select(m => m.Groups[1].Value).ToArray();
        static string Text(SettingsData d) => JsonUtility.ToJson(d);

        [Test] public void AFirstLaunchTakesThem()
        {
            var d = GameSettings.From(""); var file = JsonUtility.FromJson<SettingsData>(File); Assert.IsNotEmpty(Names);
            foreach (var n in Names) { var f = typeof(SettingsData).GetField(n); Assert.IsNotNull(f, n + " is no setting of this game any more: run Tools/house_settings.py again"); if (n != "classes") Assert.AreEqual(f.GetValue(file), f.GetValue(d), n); }
            CollectionAssert.AreEqual(file.classes.Select(c => JsonUtility.ToJson(c)), d.classes.Select(c => JsonUtility.ToJson(c)));
        }
        [Test] public void NothingPersonalIsInThem()
        {
            CollectionAssert.IsEmpty(Names.Intersect(Personal)); foreach (var n in Personal) Assert.IsNotNull(typeof(SettingsData).GetField(n), n); var d = GameSettings.From(""); var plain = new SettingsData();
            Assert.That(d.trackpadFirmness, Is.InRange(0, 3)); Assert.That(d.trackpadAimFirmness, Is.InRange(0, 3)); Assert.AreEqual((plain.quality, -1, false, 0), (d.quality, d.autoQuality, d.trackpadIntroDone, d.xp));
        }
        [Test] public void ASavedGameStaysAsItWas() { var mine = new SettingsData { fov = 95, xp = 1200, trackpadFlick = 0, music = 0, trackpadFirmness = 4, trackpadFireForce = 51, quality = 0, trackpadIntroDone = true }; Assert.AreEqual(Text(mine), Text(GameSettings.From(Text(mine)))); }
        [TestCase("{nonsense")] [TestCase(null)] public void WhatCannotBeReadStartsAfresh(string saved) => Assert.AreEqual(Text(GameSettings.Fresh()), Text(GameSettings.From(saved)));
        [Test] public void ScriptedRunsDoNotDependOnThem() { GameSettings.HouseRules = false; Assert.AreEqual(Text(new SettingsData()), Text(GameSettings.Fresh())); }

        /// <summary>A key that was taken away from an action and given to another one leaves the first without: nobody else could use it.</summary>
        [Test] public void EveryActionHasAKeyOfItsOwn()
        {
            GameSettings.Data.bindings = GameSettings.Fresh().bindings; var c = (IInputBindings)Activator.CreateInstance(typeof(Controls), true);
            try
            {
                var of = new Dictionary<string, string>(); foreach (var a in c.Actions) { var k = c.KeyName(a.Id, false); Assert.IsFalse(string.IsNullOrEmpty(k), a.Label + " has no key"); Assert.IsFalse(of.TryGetValue(k, out var other), $"{k} is {other} and {a.Label}"); of[k] = a.Label; }
                if (GameSettings.Persist) return; GameSettings.Data.bindings = ""; c.ResetAll(); Assert.AreEqual(GameSettings.Fresh().bindings, GameSettings.Data.bindings, "back to defaults goes back to the keys of a new player");
            }
            finally { typeof(Controls).GetMethod("Dispose", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(c, null); }
        }
    }
}
