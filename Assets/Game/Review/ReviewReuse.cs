using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Second review: what is used a second time or cut short. Bodies whose kill cam ended in the middle of the fall, a nuke against the clock, a settings file from before the attachments, painted guns after a match, headshots of a match that is quit.</summary>
    public class ReviewReuse : Scenario
    {
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        static MatchConfig Duel => new() { mode = GameMode.TeamDeathmatch, scene = "MP_Drydock", friendlyBots = 0, enemyBots = 2, scoreLimit = 0, timeLimit = 600 };
        public override MatchConfig Config => Duel;
        static WaitForSeconds W(float s) => new(s);

        static IEnumerator Begin(ScenarioRunner t, string what, Loadout kit = null)
        {
            yield return t.Until(() => MultiplayerMatch.Current, 10f, what + " exists"); yield return W(0.3f); Match.Current.RequestSpawn(kit ?? new Loadout()); yield return t.Until(() => Match.Current.Phase == MatchPhase.Playing && Local.Player != null, 15f, what + " is on");
            var p = (PlayerActor)Local.Player; p.Source = new ScriptedInput(); p.Command = default; foreach (var b in BotWorld.Instance.Bots) b.Frozen = true;
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return Begin(t, "match"); OldFile(t); Ghost(t); yield return Again(t); yield return Limbs(t); yield return Clock(t); yield return Painted(t); yield return Quit(t);
        }

        /// <summary>A file written before there were attachments, camos and the flick setting.</summary>
        static void OldFile(ScenarioRunner t)
        {
            var d = JsonUtility.FromJson<SettingsData>("{\"fov\":80,\"trackpadCoast\":true,\"selectedClass\":1,\"classes\":[{\"name\":\"A\",\"primary\":\"carbine\",\"secondary\":\"p9\",\"lethal\":1,\"tactical\":1,\"perks\":[\"swift\"]},{\"name\":\"B\",\"primary\":\"longbow\",\"secondary\":\"p9\",\"perks\":[]}]}");
            t.Expect(d.classes.Count == 2 && d.classes.TrueForAll(c => c.primaryGear is { Bare: true } && c.secondaryGear is { Bare: true } && Gear.Fit(WeaponCatalog.Get(c.primary), c.primaryGear) == WeaponCatalog.Get(c.primary)), "classes from an older file come back with bare guns");
            t.Expect(d.gunHeadshots != null && d.trackpadFlick == 1, "an older file gets the normal flick and an empty list of headshots");
        }

        /// <summary>A class picked while alive is for the next life: until then the enemy's Recon goes by the perks this life began with.</summary>
        static void Ghost(ScenarioRunner t)
        {
            var off = typeof(BotWorld).GetMethod("OffRadar", Hidden); bool Off() => (bool)off.Invoke(null, new object[] { Local.Player.Actor }); var kit = GameSession.Loadout; var before = Off(); GameSession.Loadout = new Loadout { perks = { "ghost" } };
            t.Expect(!before && !Off(), $"a class with Ghost, picked while alive, does not hide this life from Recon (hidden before: {before}, after: {Off()})"); GameSession.Loadout = kit;
        }

        /// <summary>"Play again" from the thick of it: nothing the new match starts with may come from the old one.</summary>
        static IEnumerator Again(ScenarioRunner t)
        {
            yield return W(1f); var clean = Statics(); var m = MultiplayerMatch.Current; var me = Local.Player.Actor; me.Invulnerable = false; var at = me.EyePosition + me.AimDirection;
            foreach (var b in BotWorld.Instance.Bots.ToArray()) { b.Invulnerable = false; b.ApplyDamage(new DamageInfo { Amount = 1e6f, Type = DamageType.Bullet, Zone = HitZone.Head, Attacker = me, Weapon = WeaponCatalog.Get("ak"), Point = b.BodyCenter, Direction = Vector3.forward, Distance = 5f }); }
            me.ApplyDamage(new DamageInfo { Amount = 75f, Type = DamageType.Bullet, Attacker = BotWorld.Instance.Bots[0], Weapon = WeaponCatalog.Get("ak"), Point = me.BodyCenter, Direction = Vector3.back, Distance = 5f }); Local.Player.Flash(1f, 5f); Throwables.Current.Throw(me, TacticalType.Smoke, at, me.AimDirection * 4f);
            m.Streaks.Grant(me, 0); m.Streaks.Use(me, 0, null); m.Streaks.Grant(me, 1); m.Streaks.Use(me, 1, me.transform.position + me.transform.forward * 25f); m.Streaks.Grant(me, 2); m.Streaks.Grant(me, 3); m.Streaks.Use(me, 3, null); yield return W(0.6f); var kills = HudState.StreakKills;
            yield return ReviewAll.Load(GameSession.Restart); yield return Begin(t, "the match started again"); t.Expect(HudState.StreakKills == 0, $"the streak begins at nothing in a match started again ({HudState.StreakKills}, it was {kills})"); yield return W(1f);
            var now = Statics(); t.Log("not as at the first start: " + string.Join("; ", now.Where(x => clean.TryGetValue(x.Key, out var was) && was != x.Value).Select(x => $"{x.Key} {clean[x.Key]} > {x.Value}")));
        }
        /// <summary>Every number, word and list length the game keeps outside its objects.</summary>
        static Dictionary<string, string> Statics()
        {
            var all = new Dictionary<string, string>();
            foreach (var type in AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name.StartsWith("Hardscope.")).SelectMany(a => a.GetTypes()).Where(x => !x.ContainsGenericParameters && !x.Name.Contains("<") && !typeof(Scenario).IsAssignableFrom(x)))
                foreach (var f in type.GetFields(Hidden | BindingFlags.Public | BindingFlags.DeclaredOnly).Where(f => f.IsStatic && !f.IsLiteral))
                {
                    object v; try { v = f.GetValue(null); } catch (Exception) { continue; }
                    if (v is ICollection c) all[type.Name + "." + f.Name] = "[" + c.Count + "]"; else if (v is string || v != null && (v.GetType().IsPrimitive || v.GetType().IsEnum)) all[type.Name + "." + f.Name] = v is float x ? x.ToString("0.##") : v.ToString();
                }
            return all;
        }

        /// <summary>A kill cam puts its puppets away a third of a second after the death, in the middle of the fall. The next time their limbs must be where the skeleton has them.</summary>
        static IEnumerator Limbs(ScenarioRunner t)
        {
            static Vector3[] Bones(Component b) => b.GetComponentsInChildren<ConfigurableJoint>(true).Select(j => j.transform.localPosition).ToArray();
            var me = Local.Player.Actor; var root = new GameObject("Puppets").transform; root.position = me.transform.position + me.transform.forward * 2f; var fresh = UnityEngine.Object.Instantiate(Resources.Load<SoldierVisual>("Soldier")); fresh.SetSkin(Team.Bravo, 0); var right = Bones(fresh); UnityEngine.Object.Destroy(fresh.gameObject);
            var off = new List<float>(); var ak = WeaponCatalog.Get("ak");
            for (var n = 0; n <= 12; n++)
            {
                var b = BodyPool.Puppet(root, Team.Bravo, 0); var now = Bones(b); off.Add(now.Select((p, i) => Vector3.Distance(p, right[i])).Max()); b.SetWeapon(ak); yield return W(0.2f);
                b.Die(new KillInfo { Killer = me, Time = Time.time, Final = new DamageInfo { Amount = 100, Type = DamageType.Bullet, Zone = n % 2 == 0 ? HitZone.Chest : HitZone.Leg, Weapon = ak, Attacker = me, Point = b.transform.position + Vector3.up * (n % 2 == 0 ? 1.3f : 0.5f), Direction = Quaternion.Euler(0, n * 77f, 0) * Vector3.forward, Distance = 12f, ShotId = n } }); yield return W(0.35f); BodyPool.Return(b); yield return null;
            }
            t.Expect(off[^1] < 0.003f, "limbs of a body used in twelve kill cams stand where they belong, most out of place in mm: " + string.Join(" ", off.Select(x => (x * 1000f).ToString("0"))));
        }

        /// <summary>Behind, seven seconds left, and the nuke is called: it decides the match, not the clock.</summary>
        static IEnumerator Clock(ScenarioRunner t)
        {
            var m = MultiplayerMatch.Current; var me = Local.Player.Actor; var score = (int[])typeof(MatchRules).GetField("Score", Hidden).GetValue(m.Rules); score[me.Team == Team.Alpha ? 2 : 1] = 5; typeof(MultiplayerMatch).GetField("_timer", Hidden).SetValue(m, 7f);
            me.Invulnerable = true; m.Streaks.Grant(me, 3); m.Streaks.Use(me, 3, null); var from = Time.time; yield return t.Until(() => m.Phase == MatchPhase.Ended, 40f, "the match ends"); t.Expect(m.ResultTitle == "VICTORY", $"a nuke called with seven seconds left wins the match ({m.ResultTitle} after {Time.time - from:0.0} s)");
        }

        /// <summary>Three matches with painted guns, back at the menu after each one. What the third leaves behind and the second did not is a leak.</summary>
        static IEnumerator Painted(ScenarioRunner t)
        {
            var kit = new Loadout { primary = "carbine", secondary = "p9", primaryGear = new GunSetup { sight = "holo", muzzle = "suppressor", camo = "tiger" }, secondaryGear = new GunSetup { camo = "desert" } }; var all = new List<Dictionary<string, int>>();
            for (var n = 0; n < 3; n++)
            {
                yield return ReviewAll.Load(() => GameSession.Start(Duel)); yield return Begin(t, "painted match " + (n + 1), kit); var worn = Local.Player.CurrentWeapon; t.Expect(worn && worn.parts is { camo: "tiger" }, "the class's gun wears its parts"); yield return W(1f);
                yield return ReviewAll.Load(GameSession.ToMenu); yield return W(1f); yield return Resources.UnloadUnusedAssets(); GC.Collect(); yield return Resources.UnloadUnusedAssets(); all.Add(Census(out var kb)); t.Log($"at the menu after match {n + 1}: {all[^1].Values.Sum()} objects, painted meshes {Count(all[^1], "_painted")} ({kb} KB)");
            }
            t.Log("more of these after the third than after the second: " + string.Join(", ", all[2].Where(x => x.Value > (all[1].TryGetValue(x.Key, out var was) ? was : 0)).OrderByDescending(x => x.Value).Take(14).Select(x => $"{x.Key} +{x.Value - (all[1].TryGetValue(x.Key, out var w) ? w : 0)}")));
            t.Expect(Count(all[2], "_painted") <= Count(all[1], "_painted"), $"painted guns do not pile up from match to match ({string.Join(", ", all.Select(x => Count(x, "_painted")))})");
        }
        static int Count(Dictionary<string, int> all, string part) => all.Where(x => x.Key.Contains(part)).Sum(x => x.Value);
        static Dictionary<string, int> Census(out long kb)
        {
            var n = new Dictionary<string, int>(); void Add<T>() where T : UnityEngine.Object { foreach (var o in Resources.FindObjectsOfTypeAll<T>()) { var k = typeof(T).Name + " " + o.name; n[k] = n.TryGetValue(k, out var c) ? c + 1 : 1; } }
            Add<Mesh>(); Add<Material>(); Add<Texture>(); Add<ScriptableObject>(); Add<AudioClip>(); Add<GameObject>(); kb = Resources.FindObjectsOfTypeAll<Mesh>().Where(m => m.name.Contains("_painted")).Sum(m => (long)m.vertexCount * Enumerable.Range(0, m.vertexBufferCount).Sum(m.GetVertexBufferStride)) / 1024; return n;
        }

        /// <summary>A headshot, then Cmd+Q. Last of all: the game's own clean-up runs too.</summary>
        static IEnumerator Quit(ScenarioRunner t)
        {
            yield return ReviewAll.Load(() => GameSession.Start(Duel)); yield return Begin(t, "last match"); var me = Local.Player.Actor; var bot = BotWorld.Instance.Bots.First(b => b.IsAlive); var had = Earned.Headshots("ak"); bot.Invulnerable = false;
            bot.ApplyDamage(new DamageInfo { Amount = 1e6f, Type = DamageType.Bullet, Zone = HitZone.Head, Attacker = me, Weapon = WeaponCatalog.Get("ak"), Point = bot.BodyCenter, Direction = Vector3.forward, Distance = 5f }); yield return null; yield return null; t.Expect(!bot.IsAlive, "headshot");
            typeof(Application).GetMethod("Internal_ApplicationQuit", Hidden).Invoke(null, null); t.Expect(Earned.Headshots("ak") == had + 1, "a headshot counts for the camo when the game is quit in the middle of the match");
        }
    }
}
