using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hardscope
{
    public class HapticsTests
    {
        float _haptics, _rumble; int _click; readonly List<WeaponDef> _made = new();
        [SetUp] public void Before() { var d = GameSettings.Data; (_haptics, _rumble, _click) = (d.trackpadHaptics, d.trackpadRumble, d.trackpadClick); d.trackpadHaptics = d.trackpadRumble = 1f; d.trackpadClick = 2; }
        [TearDown] public void After() { var d = GameSettings.Data; (d.trackpadHaptics, d.trackpadRumble, d.trackpadClick) = (_haptics, _rumble, _click); foreach (var g in _made) UnityEngine.Object.DestroyImmediate(g); _made.Clear(); }
        WeaponDef Gun(WeaponClass c, float rpm, float kick, float tail, FireMode mode = FireMode.Auto) { var g = ScriptableObject.CreateInstance<WeaponDef>(); _made.Add(g); g.weaponClass = c; g.rpm = rpm; g.hapticKick = kick; g.hapticTail = tail; g.fireMode = mode; return g; }

        [Test] public void RhythmDoesNotDependOnTheFrameRate()
        {
            var gun = Gun(WeaponClass.Sniper, 60, 0.8f, 0.3f, FireMode.Bolt); List<PadPulse> first = null;
            foreach (var fps in new[] { 30f, 60f, 144f }) { using var f = new Felt(fps); f.Fire(gun, 1); var at = f.Pulses.Select(p => p.At - f.Pulses[0].At).ToList(); if (first == null) { first = f.Pulses; continue; } Assert.AreEqual(first.Count, at.Count); for (var i = 0; i < at.Count; i++) Assert.AreEqual(first[i].At - first[0].At, at[i], 0.0005); }
        }
        [Test] public void AShotIsSubmittedInItsFrameAndPlayedAtOnce() { using var f = new Felt(); f.Engine.Play(HapticKind.Shot, 0.8f, Gun(WeaponClass.AssaultRifle, 700, 0.4f, 0.05f)); var t = f.Now; f.Run(0.05f); Assert.Less(f.Pulses[0].At - t, 0.001); }

        [Test] public void GunsDiffer()
        {
            float E(WeaponDef g) { using var f = new Felt(); f.Fire(g, 1); return f.Energy; }
            var pistol = E(Gun(WeaponClass.Pistol, 450, 0.3f, 0.03f, FireMode.Semi)); var rifle = E(Gun(WeaponClass.AssaultRifle, 700, 0.4f, 0.05f)); var lmg = E(Gun(WeaponClass.Lmg, 600, 0.55f, 0.1f)); var shotgun = E(Gun(WeaponClass.Shotgun, 85, 0.9f, 0.2f, FireMode.Pump)); var fifty = E(Gun(WeaponClass.Sniper, 165, 1f, 0.45f, FireMode.Semi));
            Assert.Less(pistol, rifle); Assert.Less(rifle, lmg); Assert.Less(lmg, shotgun); Assert.Less(shotgun, fifty); Assert.Greater(fifty, pistol * 5);
        }
        [Test] public void AutomaticFireKeepsTheBeat([Values(600f, 780f, 950f)] float rpm)
        {
            using var f = new Felt(); var gun = Gun(WeaponClass.AssaultRifle, rpm, 0.4f, 0.1f); f.Fire(gun, 20); var b = f.Blows.ToList(); Assert.AreEqual(20, b.Count, "every round is felt");
            for (var i = 1; i < b.Count; i++) Assert.AreEqual(gun.ShotInterval, b[i].At - b[i - 1].At, 0.009, "within a frame of the gun's own rhythm");
            for (var i = 0; i < f.Pulses.Count - 1; i++) Assert.GreaterOrEqual(f.Pulses[i + 1].At, Felt.End(f.Pulses[i]) - 1e-4, "nothing runs into the next");
        }
        [Test] public void VeryFastFireAlternates() { using var f = new Felt(); f.Fire(Gun(WeaponClass.Smg, 950, 0.3f, 0.03f), 12); var b = f.Blows.ToList(); for (var i = 3; i < b.Count; i += 2) Assert.Less(b[i].Strength, b[i - 1].Strength * 0.8f); }
        [Test] public void ABurstBuildsUp() { using var f = new Felt(); f.Fire(Gun(WeaponClass.Lmg, 600, 0.6f, 0.1f), 25); var b = f.Blows.ToList(); Assert.Greater(b[0].Strength, b[1].Strength); Assert.Greater(b[20].Strength, b[1].Strength * 1.1f); }
        [Test] public void TheNextShotEndsTheRing() { using var f = new Felt(); f.Fire(Gun(WeaponClass.Pistol, 450, 0.8f, 0.5f, FireMode.Semi), 3, 1f, every: 0.15f); var b = f.Blows.ToList(); Assert.AreEqual(3, b.Count); foreach (var s in b) Assert.IsFalse(f.Pulses.Any(p => p.Rank == 2 && p.At > s.At && p.At < Felt.End(s) + 0.005)); }

        [Test] public void ShotsStayReadableDuringDamageAndBlasts()
        {
            using var f = new Felt(); f.Fire(Gun(WeaponClass.AssaultRifle, 780, 0.4f, 0.05f), 15, each: t => { if (Mathf.Abs(t - 0.3f) < 0.004f) { f.Engine.Play(HapticKind.HurtHeavy, 1f); f.Engine.Shake(RumbleLane.Damage, 1f, 0.6f); } if (Mathf.Abs(t - 0.6f) < 0.004f) { f.Engine.Play(HapticKind.Explosion, 1f); f.Engine.Shake(RumbleLane.Blast, 1f, 0.8f); } });
            var blows = f.Pulses.Where(p => p.Rank == 5 && p.Lane == (byte)RumbleLane.Weapon).ToList(); Assert.GreaterOrEqual(blows.Count, 13);
            foreach (var s in blows) foreach (var p in f.Pulses) if (p.Rank == 1) Assert.IsFalse(p.At >= s.At && p.At < Felt.End(s) + 0.019, "texture on top of a shot");
            Assert.IsTrue(f.Pulses.Any(p => p.Lane == (byte)RumbleLane.Damage && p.Rank >= 4)); Assert.IsTrue(f.Pulses.Any(p => p.Lane == (byte)RumbleLane.Blast && p.Rank == 6));
        }
        [Test] public void AKillIsFeltJustAfterItsShot() { using var f = new Felt(); f.Engine.Play(HapticKind.ShotHeavy, 0.8f, Gun(WeaponClass.Sniper, 60, 0.8f, 0.3f, FireMode.Bolt)); f.Engine.Play(HapticKind.Kill); f.Run(0.5f); var shot = f.Pulses.First(p => p.Rank == 5); var kill = f.Pulses.First(p => p.Rank == 4); Assert.Greater(kill.At, Felt.End(shot)); Assert.Less(kill.At - shot.At, 0.06); }
        [Test] public void EightPelletsAreOneHit() { using var f = new Felt(); for (var i = 0; i < 8; i++) f.Engine.Play(HapticKind.Hit); f.Run(0.3f); Assert.AreEqual(1, f.Pulses.Count); }

        [Test] public void AShakeDiesAwayAndSlowsDown()
        {
            using var f = new Felt(); f.Engine.Shake(RumbleLane.Blast, 1f, 1f); f.Run(1.5f); var p = f.Pulses; Assert.Greater(p.Count, 12); Assert.Less(p[^1].At - p[0].At, 1.05); Assert.Greater(p[0].Strength, p[^1].Strength * 2f); Assert.Less(p[1].At - p[0].At, p[^1].At - p[^2].At);
        }
        [Test] public void AStrongerShakeReplacesAWeakerOne() { using var f = new Felt(); f.Engine.Shake(RumbleLane.Damage, 0.8f, 1f); f.Run(0.05f); f.Engine.Shake(RumbleLane.Damage, 0.2f, 3f); f.Run(3f); Assert.Less(f.Pulses[^1].At, 1.3); }
        [Test] public void AHoldEndsWhenNobodyRepeatsIt() { using var f = new Felt(); f.Run(0.5f, _ => f.Engine.Hold(RumbleLane.Body, 0.5f)); var end = f.Now; Assert.Greater(f.Pulses.Count, 12); f.Run(1f); Assert.Less(f.Pulses[^1].At, end + 0.22); }
        [Test] public void AHangIsSilent() { using var f = new Felt(); f.Engine.Shake(RumbleLane.Blast, 1f, 3f); f.Run(0.2f); var t = f.Now; f.Tape.Advance(t + 2); f.Run(0.01f); Assert.IsFalse(f.Pulses.Any(p => p.At > t + 0.16 && p.At < t + 1.99)); }
        [Test] public void StopAllStopsAtOnce() { using var f = new Felt(); f.Engine.Play(HapticKind.Explosion); f.Engine.Shake(RumbleLane.Blast, 1f, 2f); f.Run(0.1f); f.Engine.StopAll(); var n = f.Pulses.Count; f.Run(1f); Assert.AreEqual(n, f.Pulses.Count); }
        [Test] public void NeverMoreThanTheMotorShouldTake() { using var f = new Felt(); var worst = 0f; var gun = Gun(WeaponClass.Lmg, 600, 1f, 0.4f); f.Fire(gun, 60, each: t => { f.Engine.Shake(RumbleLane.Blast, 1f, 1f); f.Engine.Hold(RumbleLane.World, 1f); f.Engine.Play(HapticKind.Hurt); worst = Mathf.Max(worst, f.Tape.Load); }); Assert.Less(worst, 0.46f); Assert.AreEqual(60, f.Pulses.Count(p => p.Rank == 5 && p.Lane == 0)); }

        [Test] public void SettingsScale()
        {
            float E() { using var f = new Felt(); f.Engine.Play(HapticKind.HurtHeavy); f.Run(0.5f); return f.Energy; } float S() { using var f = new Felt(); f.Engine.Shake(RumbleLane.Damage, 1f, 0.5f); f.Run(1f); return f.Energy; } float C() { using var f = new Felt(); f.Engine.Play(HapticKind.TriggerBreak); f.Run(0.1f); return f.Energy; }
            var d = GameSettings.Data; float e = E(), s = S(), c = C(); d.trackpadRumble = 0; Assert.AreEqual(0, S()); Assert.AreEqual(e, E(), 1e-4); d.trackpadRumble = 1; d.trackpadHaptics = 0.5f; Assert.Less(E(), e * 0.6f); Assert.Less(S(), s * 0.7f); d.trackpadHaptics = 0; Assert.AreEqual(0, E()); Assert.AreEqual(0, S()); Assert.AreEqual(0, C()); d.trackpadHaptics = 1;
            d.trackpadClick = 0; Assert.AreEqual(0, C()); d.trackpadClick = 1; Assert.Less(C(), c); d.trackpadClick = 3; Assert.Greater(C(), c); Assert.AreEqual(e, E(), 1e-4);
        }
        [Test] public void EveryKindDoesSomethingAndEnds([Values] HapticKind kind) { using var f = new Felt(); f.Engine.Play(kind); f.Run(1f); Assert.Greater(f.Pulses.Count, 0); Assert.Less(f.Pulses[^1].At, 0.7); foreach (var p in f.Pulses) Assert.That(p.Strength, Is.InRange(0.02f, 1.5f)); }
        [Test] public void NothingIsInItsOwnWay([Values] HapticKind kind) { using var f = new Felt(); f.Engine.Play(kind); f.Run(1f); Assert.AreEqual(0, f.Tape.Dropped); }
        [Test] public void NoGunIsInItsOwnWay([Values] WeaponClass type) { using var f = new Felt(); f.Fire(Gun(type, 90, 1f, 0.4f, FireMode.Semi), 1); Assert.AreEqual(0, f.Tape.Dropped); Assert.Greater(f.Pulses.Count, 5); }
        [Test] public void KnowsWhenTheMotorMoves() { using var f = new Felt(); f.Engine.Play(HapticKind.Tick); f.Run(0.3f); var t = f.Pulses[0].At; Assert.IsTrue(f.Engine.Shaking(t + 0.004)); Assert.IsFalse(f.Engine.Shaking(t + 0.05)); Assert.IsFalse(f.Engine.Shaking(t - 0.01)); Assert.Greater(f.Engine.SincePulse, 0.2f); }
        [Test] public void NoGarbage()
        {
            using var f = new Felt(); var gun = Gun(WeaponClass.Lmg, 600, 0.6f, 0.2f); void Frame() { f.Engine.Play(HapticKind.Shot, 0.8f, gun); f.Engine.Shake(RumbleLane.Blast, 0.9f, 0.4f); f.Engine.Hold(RumbleLane.World, 0.4f); f.Engine.Tick(true); _ = f.Engine.SincePulse; _ = f.Engine.Shaking(1); }
            var least = long.MaxValue; for (var run = 0; run < 4; run++) { var before = GC.GetAllocatedBytesForCurrentThread(); for (var i = 0; i < 300; i++) Frame(); least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before); } Assert.AreEqual(0, least);
        }

        /// <summary>The armoury as it is, plain and out of the Forge: every round is felt, nothing runs into the next one, and a Forge gun is never the weaker one.</summary>
        [Test] public void EveryRealGunKeepsItsRhythm()
        {
            var was = HudState.Upgraded; try
            {
                foreach (var g in Weapons.Where(g => g.hapticKick > 0 && g.weaponClass != WeaponClass.Melee && g.fireMode != FireMode.Stream))
                {
                    var energy = 0f; foreach (var forged in new[] { false, true })
                    {
                        HudState.Upgraded = forged; using var f = new Felt(); f.Fire(g, 10); var name = g.id + (forged ? " forged" : ""); Assert.AreEqual(10, f.Blows.Count(), name); Assert.Less(f.Tape.Load, 0.45f, name);
                        for (var i = 0; i < f.Pulses.Count - 1; i++) if (f.Pulses[i + 1].Rank < 5 || g.fireMode == FireMode.Auto) Assert.GreaterOrEqual(f.Pulses[i + 1].At, Felt.End(f.Pulses[i]) - 1e-4, name); // only the next pull of a single-shot trigger may cut into a ring
                        Assert.GreaterOrEqual(f.Energy, energy, name); energy = f.Energy;
                    }
                }
            }
            finally { HudState.Upgraded = was; }
        }

        /// <summary>The same moment with every gun of the armoury, first plain, then out of the Forge. Grenades share the folder but have no kick.</summary>
        static void PlainAndForged(Action<HapticsEngine, WeaponDef> play, Action<WeaponDef, Felt, Felt> compare)
        {
            var was = HudState.Upgraded; Felt On(WeaponDef g, bool forged) { HudState.Upgraded = forged; var f = new Felt(); play(f.Engine, g); return f.Run(0.2f); }
            try { foreach (var g in Weapons.Where(g => g.hapticKick > 0 && g.weaponClass != WeaponClass.Melee && g.fireMode != FireMode.Stream)) { using var plain = On(g, false); using var forged = On(g, true); compare(g, plain, forged); } } finally { HudState.Upgraded = was; }
        }
        /// <summary>The player module asks for 0.8 with any gun (KickTests over there). What a Forge gun adds is in gun.Feel(true) and comes from here, once.</summary>
        [Test] public void AForgeGunKicksHarderExactlyOnce() => PlainAndForged((e, g) => e.Play(HapticKind.Shot, 0.8f, g), (g, plain, forged) =>
        {
            float a = plain.Blows.First().Strength, b = forged.Blows.First().Strength, more = Mathf.Lerp(0.55f, 1.05f, g.Feel(true).Kick) / Mathf.Lerp(0.55f, 1.05f, g.Feel().Kick);
            TestContext.Out.WriteLine($"{g.id,-8} kick {g.Feel().Kick:0.00} to {g.Feel(true).Kick:0.00}: blow {a:0.000} to {b:0.000}, {(b / a - 1) * 100:0.0} % harder"); Assert.AreEqual(more, b / a, 0.002f, g.id); if (g.hapticKick < 1f) Assert.Greater(b, a, g.id); else Assert.AreEqual(a, b, 1e-4f, g.id);
        });
        [Test] public void TheTriggerBreaksAsHeavilyAsTheGunPulls() => PlainAndForged((e, g) => e.Play(HapticKind.TriggerBreak, 1f, g), (g, plain, forged) =>
        {
            foreach (var (f, weight, name) in new[] { (plain, g.Feel().Weight, g.id), (forged, g.Feel(true).Weight, g.id + " forged") })
            {
                TestContext.Out.WriteLine($"{name,-15} weight {weight:0.00}: {string.Join(" + ", f.Pulses.Select(p => $"{p.Shape} {p.Strength:0.00}"))}"); Assert.AreEqual(weight < 0.9f ? PadShape.Tick : weight < 1.2f ? PadShape.Click : PadShape.Latch, f.Pulses[0].Shape, name); Assert.AreEqual(weight < 1.2f ? 1 : 2, f.Pulses.Count, name); Assert.AreEqual(0.9f * (0.7f + 0.3f * weight), f.Pulses[0].Strength, 0.001f, name);
            }
            if (g.Feel(true).Weight > g.Feel().Weight) Assert.Greater(forged.Pulses[0].Strength, plain.Pulses[0].Strength, g.id);
        });

        // ------------------------------------------------------------------ tapes: every weapon and moment on its own
        static void Row(TextWriter o, string group, string name, string title, Felt f, double from) { if (f.Pulses.Count == 0) o.WriteLine($"{group},{name},{title},0,Tick,0,0,0,0,0"); foreach (var p in f.Pulses) o.WriteLine(TapeMotor.Row(group, name, title, p, from)); }
        static void Tape(TextWriter o, WeaponDef g)
        {
            var auto = g.fireMode is FireMode.Auto or FireMode.Stream; using var f = new Felt(); var t = f.Now + 1 / 120.0; if (g.fireMode == FireMode.Stream) f.Run(0.8f, _ => f.Engine.Hold(RumbleLane.Weapon, 0.45f)); else f.Fire(g, auto ? 8 : g.rpm > 250 ? 2 : 1, 0.7f);
            Row(o, "gun", g.id, FormattableString.Invariant($"{g.displayName}  kick {g.hapticKick:0.00} tail {g.hapticTail:0.00}{(auto ? $" {g.rpm:0} rpm" : "")}"), f, t);
        }
        static void Tape(TextWriter o, HapticKind k) { using var f = new Felt(); f.Engine.Play(k); var t = f.Now; f.Run(0.8f); Row(o, "moment", k.ToString(), k.ToString(), f, t); }
        static void Tape(TextWriter o, RumbleLane l) { using var f = new Felt(); f.Engine.Shake(l, 1f, 0.8f); var t = f.Now; f.Run(0.9f); Row(o, "shake", l.ToString(), l + " shake", f, t); }
        static IEnumerable<WeaponDef> Weapons => AssetDatabase.FindAssets("t:WeaponDef", new[] { "Assets/Game/Weapons" }).Select(g => AssetDatabase.LoadAssetAtPath<WeaponDef>(AssetDatabase.GUIDToAssetPath(g)));

        /// <summary>For Tools/native/haptics/draw.py.</summary>
        [Test] public void WriteTapes()
        {
            Directory.CreateDirectory(".swarm/haptics"); using var o = new StreamWriter(".swarm/haptics/tapes.csv"); o.WriteLine(TapeMotor.Header);
            foreach (var g in Weapons.Where(g => g.hapticKick > 0 && g.weaponClass != WeaponClass.Melee).OrderBy(g => g.weaponClass)) Tape(o, g);
            foreach (HapticKind k in Enum.GetValues(typeof(HapticKind))) if (k is not (HapticKind.Shot or HapticKind.ShotHeavy)) Tape(o, k);
            foreach (RumbleLane l in Enum.GetValues(typeof(RumbleLane))) Tape(o, l);
        }

        // ------------------------------------------------------------------ approved by the owner on the real pad, 23 December 2026: "that was awesome! its perfect! for now at least"
        // If one of these fails, something they liked has changed. Do not copy the new tape over the old one because a test is red: only when they have felt and approved the new one.
        const string Approved = "Assets/Game/Haptics/Tests/Approved/";
        static readonly (string id, WeaponClass type, FireMode mode, float rpm, float kick, float tail)[] ApprovedGuns =
        {
            ("p9", WeaponClass.Pistol, FireMode.Semi, 450, 0.42f, 0.05f), ("smg9", WeaponClass.Smg, FireMode.Auto, 950, 0.26f, 0.03f), ("ak", WeaponClass.AssaultRifle, FireMode.Auto, 640, 0.50f, 0.07f), ("lmg", WeaponClass.Lmg, FireMode.Auto, 600, 0.60f, 0.09f),
            ("r357", WeaponClass.Pistol, FireMode.Semi, 170, 0.76f, 0.16f), ("longbow", WeaponClass.Sniper, FireMode.Bolt, 62, 0.84f, 0.30f), ("sawnoff", WeaponClass.Shotgun, FireMode.Semi, 300, 1f, 0.26f)
        };
        [Test] public void ApprovedPatternsAreUnchanged([Values("p9", "smg9", "ak", "lmg", "r357", "longbow", "sawnoff", "Hurt", "Heartbeat", "Explosion", "Blast")] string name)
        {
            var o = new StringWriter(); var a = ApprovedGuns.FirstOrDefault(g => g.id == name); if (a.id != null) { var g = Gun(a.type, a.rpm, a.kick, a.tail, a.mode); g.id = name; Tape(o, g); } else if (Enum.TryParse(name, out HapticKind k)) Tape(o, k); else Tape(o, (RumbleLane)Enum.Parse(typeof(RumbleLane), name));
            var now = o.ToString().Split('\n').Select(l => l.Trim().Split(',')).Where(l => l.Length > 1).ToList(); var then = File.ReadAllLines(Approved + "tapes.csv").Select(l => l.Trim().Split(',')).Where(l => l.Length > 1 && l[1] == name).ToList(); Assert.Greater(then.Count, 0); Assert.AreEqual(then.Count, now.Count, "number of pulses");
            float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
            for (var i = 0; i < now.Count; i++) { Assert.AreEqual(then[i][4], now[i][4], $"piece {i}"); foreach (var (c, slack) in new[] { (3, 0.0006f), (5, 0.006f), (6, 0f), (7, 0f), (8, 0.001f), (9, 0.0002f) }) Assert.AreEqual(F(then[i][c]), F(now[i][c]), slack, $"pulse {i}, column {c}"); }
        }
        [Test] public void ApprovedPiecesAreUnchanged()
        {
            var now = File.ReadAllLines("Assets/Game/Haptics/Engine/PadShape.cs").Select(l => l.Trim()).Where(l => l.StartsWith("/* ") && l.Contains("*/ new(")).Select(l => (l.Contains("//") ? l.Substring(0, l.IndexOf("//", StringComparison.Ordinal)) : l).Trim()).ToArray();
            CollectionAssert.AreEqual(File.ReadAllLines(Approved + "shapes.txt"), now);
        }
        [Test] public void ApprovedGunsKeepTheirNumbers()
        {
            foreach (var a in ApprovedGuns) { var g = Weapons.FirstOrDefault(w => w.id == a.id); Assert.IsNotNull(g, a.id); Assert.AreEqual((a.type, a.mode), (g.weaponClass, g.fireMode), a.id); Assert.AreEqual(a.rpm, g.rpm, 0.5f, a.id); Assert.AreEqual(a.kick, g.hapticKick, 0.001f, a.id); Assert.AreEqual(a.tail, g.hapticTail, 0.001f, a.id); }
        }
    }
}
