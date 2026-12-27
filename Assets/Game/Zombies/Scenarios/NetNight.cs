using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Two or more games on this Mac in one night against the undead, with NightHands on each: how it is to fight undead that think on another Mac. Arguments as for NetPlay: -hsNetRole host | guest, -hsNetNumber, -hsNetPeople, -hsNetAddress, -hsNetTime (seconds), -hsNetPictures n; -hsFrom round; -hsNetSlow s: this guest's map is in so many seconds late (after 60 the others begin without it), and with -hsHouse the host walks round the house; -hsFalls 1: two people fall, help each other up, one is out and comes back, and at last both lie there (FALLS); -hsMortal 1: nobody gets health back or is spared, people really fall; -hsNetLeave s: goes home after so many seconds by the menu; -hsHouse 1: the guest is rich and goes from thing to thing, and at the end both Macs write down how the house stands (HOUSE); -hsFull 1: the host calls hounds and Brutes besides and hardly shoots, so that the house gets full.
    /// The guest keeps its distance for twenty seconds and lets them come close for twenty, so that there are shots and blows. Nobody dies: health comes back. What was measured stands in the report behind NIGHT.
    /// </summary>
    public sealed class NetNight : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        static string Arg(string k, string d) => ScenarioRunner.Arg(k, d);
        static float Num(string k, float d) => float.Parse(Arg(k, d.ToString(System.Globalization.CultureInfo.InvariantCulture)), System.Globalization.CultureInfo.InvariantCulture);
        ScenarioRunner _t; static IOnline Net => Online.Current;
        void Say(string s) { File.AppendAllText(Path.Combine(_t.OutDir, "status.txt"), $"{Time.realtimeSinceStartup:0.0} {s}\n"); _t.Log("NET " + s); }
        static IEnumerator Real(float s) { var end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
        IEnumerator Until(Func<bool> ok, float seconds, string what) { var end = Time.realtimeSinceStartup + seconds; while (!ok() && Time.realtimeSinceStartup < end) yield return null; if (!ok()) _t.Fail($"{what} ({seconds:0} s waited; state {Net?.State}, trouble \"{Net?.Trouble}\")"); }
        static string Spread(List<float> l, float times, string unit) { if (l.Count == 0) return "none"; var s = l.OrderBy(x => x).ToList(); string At(float k) => (s[Mathf.Min(s.Count - 1, (int)(k * s.Count))] * times).ToString("0.00"); return $"{s.Count}: median {At(0.5f)}, nine of ten under {At(0.9f)}, most {At(1f)} {unit}"; }

        static string How(ZmPerson p) => $"{p.Id} {(p.Down ? "down" : p.Out ? "out" : "up")}, health {p.Actor.Health:0} of {p.Actor.MaxHealth:0}{(p.Actor.Invulnerable ? ", safe" : "")}{(p.Lifter != null ? $", lifted by {p.Lifter.Id}" : "")}";
        /// <summary>Nobody of the dead about; what one Mac does the other waits to see.</summary>
        IEnumerator Falls(ScenarioRunner t, ZombiesMode m, PlayerActor me, bool host)
        {
            var other = m.People.First(p => !p.Mine); var my = m.Me; void Now(string what) => t.Log($"FALLS {what}: {How(my)} | {How(other)}"); IEnumerator See(Func<bool> ok, float s, string what) { var end = Time.time + s; while (m && !ok() && Time.time < end) yield return null; if (m) { t.Expect(ok(), what); Now(what); } }
            void Hit() => me.ApplyDamage(new DamageInfo { Amount = 5000f, Type = DamageType.Explosion, Zone = HitZone.Chest, Point = me.BodyCenter, Direction = Vector3.down, Normal = Vector3.up }); void Beside() => Local.Player.Teleport(other.Actor.transform.position + Vector3.right * 0.8f, 0f);
            if (host) m.Undead.Hold = true; yield return new WaitForSeconds(5f); if (host) { m.Undead.ClearAll(); m.Undead.Pending = 1; }
            if (host)
            {
                yield return See(() => other.Down, 20f, "the guest lies here too"); yield return new WaitForSeconds(2f); Beside(); yield return new WaitForSeconds(0.5f); m.Lift(other, my, true); yield return See(() => other.Up && !other.Actor.Invulnerable, 6f, "helped up"); yield return new WaitForSeconds(1f); Now("a second later");
                yield return new WaitForSeconds(3f); Hit(); yield return See(() => my.Down, 1f, "the host falls"); yield return See(() => my.Lifter != null, 8f, "the guest kneels down"); yield return See(() => my.Up, 6f, "the host is up again");
                yield return See(() => other.Down, 15f, "the guest falls again"); yield return See(() => other.Out, 60f, "and is out"); m.Undead.Pending = 0; m.Undead.ClearAll(); yield return See(() => other.Up, 30f, "back with the next round"); m.Undead.Hold = true; m.Undead.ClearAll(); m.Undead.Pending = 1; yield return See(() => other.Down, 20f, "the guest falls a third time"); yield return new WaitForSeconds(1f); Hit();
            }
            else
            {
                yield return new WaitForSeconds(3f); Hit(); yield return See(() => my.Down, 1f, "the guest falls"); yield return See(() => my.Lifter != null, 8f, "somebody kneels down"); yield return See(() => my.Up, 6f, "up again"); yield return new WaitForSeconds(1f); Now("a second later");
                yield return See(() => other.Down, 10f, "the host lies here too"); yield return new WaitForSeconds(1.5f); Beside(); yield return new WaitForSeconds(0.6f); m.Wire.Lift(other, true); yield return See(() => other.Up, 8f, "the host is up here too");
                yield return new WaitForSeconds(4f); Hit(); yield return See(() => my.Out, 60f, "out"); yield return See(() => my.Up, 40f, "back in the night"); yield return new WaitForSeconds(1f); t.Expect(Local.Player.HasWeapon("p9") && !Local.Player.HasWeapon("carbine"), "with a pistol only"); yield return new WaitForSeconds(3f); Hit();
            }
            yield return See(() => m.Phase == MatchPhase.Ended, 10f, "both lie there: the night is over");
        }

        /// <summary>The test hands are too good to fall by themselves: every half minute each of them is struck down, one after the other.</summary>
        IEnumerator Stumbles(ScenarioRunner t, ZombiesMode m, PlayerActor me, int number)
        {
            yield return new WaitForSeconds(12f + number * 9f); while (m && m.Phase == MatchPhase.Playing) { if (m.Me.Up && m.People.Count(p => p.Up) > 1) { t.Log("HELP I fall"); me.ApplyDamage(new DamageInfo { Amount = 5000f, Type = DamageType.Explosion, Zone = HitZone.Chest, Point = me.BodyCenter, Direction = Vector3.down, Normal = Vector3.up }); } yield return new WaitForSeconds(37f); }
        }

        /// <summary>In a mortal night: whoever is up and first in the row goes to a friend who lies there and holds the key; every third is left lying, so that somebody is out as well.</summary>
        IEnumerator Helps(ScenarioRunner t, ZombiesMode m, bool host)
        {
            var nth = 0; while (m && m.Phase == MatchPhase.Playing)
            {
                yield return new WaitForSeconds(0.5f); if (!m) yield break; var lies = m.People.FirstOrDefault(p => !p.Mine && p.Down && !p.Wind && p.Lifter == null); if (lies == null || !m.Me.Up || m.People.Any(p => !p.Mine && p.Up && p.Id < m.Me.Id)) continue;
                if (++nth % 3 == 0) { while (m && lies.Down) yield return null; t.Log($"HELP {lies.Id} was left to lie, {(lies.Out ? "is out" : "and helped by somebody else")}"); continue; }
                yield return new WaitForSeconds(1.5f); if (!m || !m.Me.Up || !lies.Down) continue; Local.Player.Teleport(lies.Actor.transform.position + Vector3.right * 0.7f, 0f); yield return new WaitForSeconds(0.4f); if (!m) yield break; if (host) m.Lift(lies, m.Me, true); else m.Wire.Lift(lies, true);
                var until = Time.time + 5f; while (m && lies.Down && m.Me.Up && Time.time < until) yield return null; if (!m) yield break; t.Log($"HELP {lies.Id}: {(lies.Up ? "up again" : lies.Down ? "still lies there" : "out")}, I am {(m.Me.Up ? "up" : "down")}"); if (lies.Down) { if (host) m.Lift(lies, m.Me, false); else m.Wire.Lift(lies, false); }
            }
        }

        /// <summary>The host lets fall every kind of power-up, one at its own feet and one at a guest's, and tells what each has done here. The other Macs' notes (NightWatch) are laid beside it.</summary>
        IEnumerator Drops(ScenarioRunner t, ZombiesMode m)
        {
            yield return new WaitForSeconds(8f); for (var i = 0; i < 14 && m && m.Phase == MatchPhase.Playing; i++)
            {
                var kind = (ZmPowerUp)(i / 2 % 6); var who = i % 2 == 0 ? m.Me : m.People[1 + i / 2 % (m.People.Count - 1)];
                var up = m.PowerUps.Collected; var alive = m.Undead.Alive.Count; m.PowerUps.Drop(kind, who.Actor.transform.position); var until = Time.time + 6f; while (m && m.PowerUps.Collected == up && Time.time < until) yield return null;
                if (!m) yield break; t.Expect(m.PowerUps.Collected > up, $"{kind} picked up by {who.Id}"); yield return new WaitForSeconds(5f); if (m) t.Log($"DROP {kind} for {who.Id}: {alive} alive before, {m.Undead.Alive.Count} after, windows broken {m.BrokenWindows}");
            }
            t.Log("DROP all done");
        }

        /// <summary>A guest's walk through the house: everything there is, used once, as the key does it.</summary>
        IEnumerator Errands(ScenarioRunner t, ZombiesMode m, PlayerActor me, float length)
        {
            yield return Real(5f); var began = Time.time; var things = UnityEngine.Object.FindObjectsByType<ZmUsable>(FindObjectsInactive.Exclude).Where(x => x is not ZmLift && x is not ZmBarrier).OrderBy(x => x is ZmGate ? 0 : x is ZmPowerSwitch ? 1 : x is ZmPerkMachine ? 2 : x is ZmWallBuy ? 3 : x is ZmForge ? 5 : 4).ToList();
            // A window in between, as often as there is one with a gap.
            foreach (var thing in things)
            {
                for (var again = 0; again < (thing is ZmCrate or ZmForge ? 2 : 1); again++)
                {
                    if (!me || !m || Time.time - began > length) yield break; if (thing is ZmCrate c && !c.Here) break; var c0 = thing.GetComponent<Collider>().bounds.center; if (UnityEngine.AI.NavMesh.SamplePosition(c0, out var floor, 2.5f, UnityEngine.AI.NavMesh.AllAreas)) Local.Player.Teleport(floor.position + Vector3.up * 0.05f, Quaternion.LookRotation(Vector3.ProjectOnPlane(thing.transform.position - floor.position, Vector3.up) + Vector3.forward * 0.001f).eulerAngles.y);
                    yield return new WaitForSeconds(0.6f); if (!thing || !me) yield break; var said = thing.Prompt(me); var had = m.Points; ((IInteractable)thing).Interact(me); yield return new WaitForSeconds(thing is ZmCrate ? 3.8f : thing is ZmForge ? 7f : thing is ZmPerkMachine ? 3.4f : thing is ZmPowerSwitch ? 6f : 0.8f); if (!thing || !m) yield break; t.Log($"ERRAND {thing.name}: \"{said}\", {had} to {m.Points}");
                }
                if (m.Barriers.Where(b => b && b.PlanksLeft < ZmRules.Planks).OrderBy(b => (b.transform.position - me.transform.position).sqrMagnitude).FirstOrDefault() is { } w && UnityEngine.AI.NavMesh.SamplePosition(w.JustInside, out var by, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) { Local.Player.Teleport(by.position + Vector3.up * 0.05f, 0f); yield return new WaitForSeconds(0.5f); for (var i = 0; i < 3; i++) { ((IInteractable)w).Interact(me); yield return new WaitForSeconds(0.4f); } }
            }
            t.Log("ERRAND all done");
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; var host = Arg("-hsNetRole", "host") == "host"; var number = (int)Num("-hsNetNumber", 0); var people = (int)Num("-hsNetPeople", 2); var length = Num("-hsNetTime", 120); Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None); Time.captureDeltaTime = 0; ZombiesMode.HeroFactory = null;
            LoadingCard.Install(); GameSettings.Data.vsync = false; GameSettings.Data.fpsCap = (int)Num("-hsNetFps", 60); GameSettings.Save(); GameSettings.Data.trackpadIntroDone = true; Application.targetFrameRate = GameSettings.Data.fpsCap; UnityEngine.Random.InitState(1000 + number * 77); yield return Real(1.5f); Net.SetName(host ? "Host" : "Guest " + number); var address = Arg("-hsNetAddress", "127.0.0.1");
            var night = new MatchConfig { mode = GameMode.Zombies, scene = ZmKit.Map }; if (host) { t.Expect(Net.Host(night), "the game opens"); Say("open"); yield return Until(() => Net.Seats.Count >= people, 60, $"{people} people in the lobby"); yield return Real(1f); Net.SetConfig(night); yield return null; Net.Launch(); }
            else { if (Num("-hsNetSlow", 0) is > 0 and var slow) { var from = 0f; NetDriver.Session.Slow = () => { if (from <= 0f) from = Time.realtimeSinceStartup; return Time.realtimeSinceStartup - from < slow; }; } for (var i = 0; i < 8 && Net.State != OnlineState.Lobby; i++) { Net.Join(address); var end = Time.realtimeSinceStartup + 6f; while (Net.State is not (OnlineState.Lobby or OnlineState.Loading or OnlineState.Playing) && Time.realtimeSinceStartup < end) yield return null; } Say("lobby"); }
            yield return Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Wire != null, 150, "the night begins"); var m = ZombiesMode.Current; if (!m || m.Wire is not NetZombies net) yield break; yield return Until(() => !LoadingCard.Up, 90, "the loading card goes away"); var me = m.Hero as PlayerActor; if (!me) { t.Fail("no real player"); yield break; }
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null) Capture.Glimpse(); if (host && Num("-hsFrom", 1) > 1) m.SkipTo((int)Num("-hsFrom", 1)); yield return Until(() => NetBus.Current == null || NetBus.Current.Ready && Net.Me.Loaded, 150, "everybody is in"); Say("playing");
            var hands = new NightHands(); me.Source = hands; var keep = hands.Keep; var nerve = hands.Nerve; var real = me.DamageFilter; var taken = 0; var falls = Num("-hsFalls", 0) > 0; var mortal = falls || Num("-hsMortal", 0) > 0; if (!mortal) me.DamageFilter = (a, d) => { taken++; return Mathf.Min(real != null ? real(a, d) : d.Amount, a.Health - 1f); };
            var reserve = 0; if (Num("-hsGentle", 0) > 0) me.Source = null; var gun = WeaponCatalog.Get("carbine"); if (gun) Local.Player.GiveWeapon(gun); var played = 0f; var next = 6f; var burst = 0; var shots = 0; var pictures = (int)Num("-hsNetPictures", 0); var refill = 0f; var bytes = (NetStats.BytesIn, NetStats.BytesOut); var seen = 0; var most = 0; var spin = 0.0; var frames = 0; var slowest = 0f; var kills = 0; Action<KillInfo> killed = k => { if (k.Killer == me) kills++; }; GameEvents.ActorKilled += killed; var fight = NetGame.Current.Combat; var house1 = Num("-hsHouse", 0) > 0; if (house1) { if (host) { foreach (var p in m.People) m.Earn(p, 60000, "Test"); } if (host == Num("-hsNetWalker", 1) < 1) t.StartCoroutine(Errands(t, m, me, length - 25f)); } var leave = Num("-hsNetLeave", 0); if (!host && Num("-hsNetSlow", 0) is > 60 and var behind) length -= behind - 60f; if (falls) t.StartCoroutine(Falls(t, m, me, host)); if (mortal && !falls) { t.StartCoroutine(Helps(t, m, host)); if (Num("-hsClumsy", 0) > 0) t.StartCoroutine(Stumbles(t, m, me, number)); } if (Num("-hsDrops", 0) > 0) { refill = 1e9f; if (host) t.StartCoroutine(Drops(t, m)); } var full = Num("-hsFull", 0) > 0; var call = 2f; var house = new List<float>(); var kinds = new int[(int)UndeadKind.Wailer + 1]; Action<KillInfo> fell = k => { if (k.Victim is ZombieActor z) kinds[(int)z.Kind]++; }; GameEvents.ActorKilled += fell;
            // Counted in frames, not by the clock: a Mac that rests while its owner plays has not played.
            while (m && m.Phase == MatchPhase.Playing && Net.Role != NetRole.Solo && played < length)
            {
                played += Mathf.Min(Time.unscaledDeltaTime, 0.25f); var now = played; if (leave > 0 && now > leave) { Say("leaving"); Net.Leave(); break; } if (!mortal && me.Health < me.MaxHealth * 0.5f) me.Heal(1000f); if (now > refill) { refill = now + 8f; Local.Player.RefillAmmo(true); }
                var close = !host && now % 40f > 20f; hands.Keep = close ? 0.6f : keep; hands.Nerve = close ? 30f : nerve; hands.Knife = !close; hands.Clicks = close ? 1.5f : 5f;
                if (full && host && now > call) { call = now + 12f; m.Undead.Call(UndeadKind.Hound, 4); if (m.Undead.Alive.Count(z => z.Kind == UndeadKind.Brute) < 2) m.Undead.Call(UndeadKind.Brute, 1); } if (full) { hands.Clicks = 0.7f; hands.Knife = false; } var alive = m.Undead.Alive.Count; if (alive >= 20) house.Add(Time.unscaledDeltaTime * 1000f);
                if (HudState.Reserve > reserve + 15) t.Log($"AMMO {reserve} to {HudState.Reserve} at {now:0} s"); reserve = HudState.Reserve;
                frames++; spin += Time.unscaledDeltaTime; slowest = Mathf.Max(slowest, Time.unscaledDeltaTime); most = Mathf.Max(most, m.Undead.Alive.Count); seen += m.Undead.Alive.Count;
                if (shots < pictures && now > next && m.Undead.Alive.Any(z => z.IsAlive && (z.Inside || burst % 4 != 0) && NightHands.Sees(me, z) && (z.transform.position - me.transform.position).sqrMagnitude < 200f && Vector3.Angle(me.AimDirection, z.BodyCenter - me.EyePosition) < 25f)) { t.Shot($"g{shots++:00}", null, 960, 620); next = now + (++burst % 4 == 0 ? 9f : 0.25f); }
                yield return null;
            }
            if (house1 && m && Net.Role != NetRole.Solo) { yield return Real(host ? 1f : 0.2f); if (host) { m.Undead.Hold = true; m.Undead.Pending = 0; m.Undead.ClearAll(); } yield return Real(4f); foreach (var l in net.Picture()) t.Log("HOUSE " + l); foreach (var g in WeaponCatalog.Instance.weapons) if (g && (host ? m.People.Count > 1 && m.People[1].Has(g.id) : Local.Player.HasWeapon(g.id))) t.Log($"HOUSE guest holds {g.id} step {(host ? m.People[1] : m.Me).StepOf(g.id)}"); yield return Real(3f); }
            GameEvents.ActorKilled -= killed; GameEvents.ActorKilled -= fell; var s = played; if (m)
            {
                var c = net.Count; t.Log($"NIGHT {(host ? "host" : "guest")} round {m.Round}, {s:0} s, {c.Born} born, {(float)seen / Mathf.Max(1, frames):0.0} alive on average, {most} at most, {kills} killed by me, {frames / spin:0} frames a second, slowest {slowest * 1000:0} ms");
                t.Log($"NIGHT wire in {(NetStats.BytesIn - bytes.BytesIn) / 1024.0 / s:0.0} KB/s, out {(NetStats.BytesOut - bytes.BytesOut) / 1024.0 / s:0.0} KB/s, undead poses {c.Bytes / 1024.0 / s:0.0} KB/s, shown {net.Delay * 1000:0} ms late"); t.Log("NIGHT " + fight.Report()); t.Log($"NIGHT fallen: {kinds[0]} walkers, {kinds[1]} hounds, {kinds[2]} Brutes; the wire takes {c.Work / Mathf.Max(1, frames):0.000} ms a picture; pictures with 20 or more alive {Spread(house, 1f, "ms")}");
                if (!host) { t.Log($"NIGHT fell at once {c.Foreseen}, rose again {c.Rose}"); t.Log($"NIGHT from hit to fall {Spread(c.Fall, 1000f, "ms")}"); t.Log($"NIGHT blows judged here {c.Blows}, landed {c.Landed}; the host said {c.HostLanded}"); t.Log($"NIGHT past its reach when a blow landed here, {Spread(c.Over, 1f, "m")}"); t.Log($"NIGHT past its reach when the host said so, {Spread(c.HostOver, 1f, "m")}"); }
                t.Log($"NIGHT hits taken {taken}"); if (!host && !falls && played >= length) t.Expect(c.Born > 5 && (kills > 3 || Num("-hsClumsy", 0) > 0), "undead came and fell"); // whoever lies there most of the time kills few
            }
            if (m) t.Log($"NIGHT people at the end: {string.Join(", ", m.People.Select(p => $"{p.Id} {p.Actor.DisplayName} {(p.Down ? "down" : p.Out ? "out" : "up")}"))}; phase {m.Phase}"); else t.Log($"NIGHT the night went away: \"{Net.Trouble}\", scene {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
            Say("done"); if (host) yield return Until(() => Net.Seats.Count <= 1, 25, "the guests say goodbye"); Net.Leave(); yield return Until(() => NetGame.Current == null, 20, "the night is gone"); t.Expect(!Online.Active && Actor.Gate == null && NetGame.Current == null, "nothing of the others left");
        }
    }
}
