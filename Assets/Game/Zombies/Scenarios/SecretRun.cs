using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Hardscope
{
    /// <summary>
    /// What every run through the secret needs: the real player, a pair of hands that goes to a thing, looks at it and presses the key only when the prompt is there, and ways to put the dead where they are wanted. A map without the secret (Dev_Zombies, Blackridge) gets one marker and the engine finds places for the rest.
    /// -hsMap, -hsSeed, -hsWalk 1 (walks every way and fights its way through; else it is set down before each thing and nobody disturbs it), -hsBlind 1 (nothing is drawn: several times faster, no pictures).
    /// </summary>
    public abstract class SecretRun : Scenario
    {
        protected ScenarioRunner T; protected ZombiesMode M; protected ZmSecret S; protected PlayerActor Me; protected NightHands Hands; protected bool Walks; protected int Seed;
        public override MatchConfig Config { get { Seed = int.Parse(ScenarioRunner.Arg("-hsSeed", "1814")); ZmSecret.Seed = Seed; ZmSecret.Asleep = false; SceneManager.sceneLoaded -= Furnish; SceneManager.sceneLoaded += Furnish; return ZmKit.Real(); } }
        /// <summary>One marker is enough to wake the engine.</summary>
        static void Furnish(Scene s, LoadSceneMode how) { if (MapInfo.Current && s.name == ZmKit.WhiteHouse) Small(); if (!MapInfo.Current || MapMarker.Find(MarkerType.ZmQuest).Count > 0) return; var from = MapMarker.Find(MarkerType.ZmPlayerSpawn); if (from.Count == 0) return; var m = new GameObject("Quest clock_hall").AddComponent<MapMarker>(); m.type = MarkerType.ZmQuest; m.id = "clock_hall"; m.size = new Vector3(0.6f, 2.4f, 0.4f); m.zone = from[0].zone; m.transform.SetPositionAndRotation(from[0].transform.TransformPoint(0, 0, 3.5f), from[0].transform.rotation * Quaternion.Euler(0, 180, 0)); }

        /// <summary>A base build from before the markers of the small secrets: they stand where BuildWhiteHouse.Gameplay.cs puts them.</summary>
        static void Small()
        {
            foreach (var m in MapMarker.Find(MarkerType.ZmQuest)) if (m.id == "kennel") return;
            void Q(string id, string zone, float x, float y, float z, float yaw, Vector3 size) { var m = new GameObject("Quest " + id).AddComponent<MapMarker>(); m.type = MarkerType.ZmQuest; m.id = id; m.size = size; m.zone = zone; m.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0)); }
            var eyes = new Vector3(0.9f, 1.2f, 0.1f); var box = new Vector3(0.22f, 0.15f, 0.15f); Q("eyes_1", "hall", -6.35f, 0, -1.35f, 0, eyes); Q("eyes_2", "dining", -16.1f, 0, 0.85f, 180, eyes); Q("eyes_3", "east_room", 14.15f, 0, 6, 90, eyes); Q("eyes_4", "west_wing", -45, -1.2f, -0.15f, 180, eyes); Q("eyes_5", "upstairs", 6.85f, 5.4f, -1.35f, 0, eyes); Q("eyes_prize", "hall", -8.3f, 0, 2.35f, 180, new Vector3(0.5f, 0.7f, 0.25f));
            Q("musicbox_1", "east_room", 23.94f, 0.815f, -5.4f, 270, box); Q("musicbox_2", "upstairs", 17.45f, 6.16f, -10.55f, 0, box); Q("musicbox_3", "east_wing", 28.35f, -0.15f, 9.28f, 90, box); Q("collar", "upstairs", -6.35f, 6.02f, -4.1f, 270, new Vector3(0.2f, 0.1f, 0.15f)); Q("bowl", "dining", -15, 0, 10.4f, 180, new Vector3(0.3f, 0.1f, 0.3f)); Q("kennel", "rose", -24.26f, -1.2f, -5, 270, new Vector3(1.1f, 1.1f, 1.4f));
        }

        protected IEnumerator Begin(ScenarioRunner t)
        {
            T = t; Voice = t; Said.Clear(); GameEvents.Announced -= Hear; GameEvents.Announced += Hear; Random.InitState(Seed); Walks = OnFoot || ScenarioRunner.Arg("-hsWalk", "0") == "1"; yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Hero && ZmSecret.Current && ZmSecret.Current.Parts.Count == 7, 20, "the night begins with a secret in the house");
            M = ZombiesMode.Current; S = ZmSecret.Current; Me = M ? M.Hero as PlayerActor : null; if (!S || !Me) { t.Fail("no secret or no real player"); yield break; } if (ScenarioRunner.Arg("-hsBlind", "0") == "1") S.StartCoroutine(Dark()); Hands = new NightHands(); Me.Source = Hands; yield return null; yield return null;
            if (!Walks) { Me.Invulnerable = true; M.Refund(20000); Quiet(true); yield break; }
            // On foot: a player as he is about round 7, with hands like an average person's. A blow that would end the night is counted and healed, as in ZmNight.
            M.Player.GiveWeapon(WeaponCatalog.Get("carbine")); foreach (var p in new[] { ZmPerks.Ironhide, ZmPerks.HairTrigger }) if (ZmPerks.TryFind(p, out var perk)) M.Perks.Grant(perk); M.SkipTo(int.Parse(ScenarioRunner.Arg("-hsFrom", "7"))); var real = Me.DamageFilter; Me.DamageFilter = (a, d) => { var take = real(a, d); if (take < a.Health) return take; Falls++; a.Heal(999f); return 0f; };
        }
        /// <summary>Every line the house has said tonight, as the player reads it; also in the report (SAID).</summary>
        protected static readonly List<string> Said = new(); static ScenarioRunner Voice;
        static void Hear(AnnounceEvent e) { Said.Add(e.Title); if (Voice) Voice.Log($"SAID\t{Time.time:0}\t{e.Title}\t{e.Subtitle}\t{e.Seconds:0.0} s"); }
        static IEnumerator Dark() { while (true) { foreach (var cam in Camera.allCameras) cam.enabled = false; yield return new WaitForSeconds(1f); } }
        /// <summary>Always on foot, whatever -hsWalk says.</summary>
        protected virtual bool OnFoot => false;
        /// <summary>The guns and tonics somebody has who has come that far. "ak+": forged.</summary>
        protected void Arm(string guns, params string[] tonics) { foreach (var id in tonics) if (ZmPerks.TryFind(id, out var perk) && !M.Perks.Has(id)) M.Perks.Grant(perk); while (Me.Weapons.Current != null) Me.RemoveCurrentWeapon(); foreach (var g in guns.Split(',').Reverse()) M.Player.GiveWeapon(WeaponCatalog.Get(g.TrimEnd('+')), g.EndsWith("+")); Hands.Hold = guns.Split(',')[0].TrimEnd('+'); Me.Heal(999f); }
        /// <summary>How often both guns were empty and were filled up: a person would have gone to the cabinet.</summary>
        protected int Refills;
        protected void Fill() { if (Me.Weapons.Current is { } gun && gun.Mag + gun.Reserve < 6 && (Me.Weapons.Other == null || Me.Weapons.Other.Mag + Me.Weapons.Other.Reserve < 6)) { Me.RefillAmmo(true); Refills++; } }

        /// <summary>What whoever has beaten the General gets, and that the night goes on.</summary>
        protected IEnumerator Reward()
        {
            var points = M.Points; var medal = false; void Medal(MedalEvent e) => medal |= e.Id == "keeper"; GameEvents.MedalEarned += Medal; yield return Until(() => ZmEra.At == ZmEra.Era.Dawn, 8f, "it is morning"); yield return Until(() => S.Ember.Has, 14f, "the Ember is his"); GameEvents.MedalEarned -= Medal; T.Expect(medal, "a medal"); T.Expect(M.Points >= points + 2500, $"it pays ({points} to {M.Points})");
            T.Expect(M.Perks.Count == 6, $"six tonics ({M.Perks.Count})"); T.Expect(GameSettings.Data.zmSecrets.Contains(GameSession.Config.scene), "the menu will show the lantern"); var f = S.Part<GeneralPart>().Fountain; Hands.Calm = true; Me.Teleport(QuestBoss.Reachable(M, f.Point(-2f, 0, -(f.Radius + 7f))), 180f); Hands.Errand = Me.transform.position; Hands.LookAt = Me.EyePosition + Vector3.back * 6f; yield return Wait(0.8f); var burnt = S.Ember.Burnt; var had = M.Undead.Alive.Count; for (var i = 0; i < 6; i++) Dead(Me.transform.position + Quaternion.Euler(0, -40f + 16f * i, 0) * Me.transform.forward * (2f + 0.6f * i)); yield return null; had = M.Undead.Alive.Count - had; Local.RaiseSpareKey(); yield return Wait(1.4f); T.Expect(S.Ember.Burnt >= burnt + Mathf.Max(3, had - 1) && !S.Ember.Ready, $"the Ember burns those ahead ({S.Ember.Burnt - burnt} of {had}) and rests"); Hands.Errand = null; Hands.Calm = false;
            Me.Invulnerable = false; Me.ApplyDamage(new DamageInfo { Amount = 9999, Type = DamageType.Melee }); yield return Wait(6.5f); T.Expect(Me.IsAlive && M.Perks.Count == 5 && Me.MaxHealth == M.Numbers.ironhide, $"after a fall the tonics are still there, only Second Wind is used up ({M.Perks.Count}, {Me.MaxHealth})");
            // The night goes on: the round ends when its dead are dead, and the next one comes.
            Me.Invulnerable = true; Quiet(false); M.Undead.Hold = false; var round = M.Round; var end = Time.time + 90f; while (M.Round == round && Time.time < end) { if (ZmBosses.Here) ZmBosses.Here.Withdraw(); foreach (var z in M.Undead.Alive.ToArray()) if (z && z.IsAlive) Kill(z); yield return new WaitForSeconds(0.4f); } T.Expect(M.Round == round + 1, $"the night goes on (round {M.Round})"); yield return Until(() => M.Undead.Alive.Count > 0, 25f, "and the dead come again"); T.Expect(ZmEra.At == ZmEra.Era.Dawn, "in the morning light");
        }
        /// <summary>Blows that would have ended the night.</summary>
        protected int Falls;
        /// <summary>Nobody comes: the round waits.</summary>
        protected void Quiet(bool on) { if (on) { M.Undead.ClearAll(); M.Undead.Pending = Mathf.Max(M.Undead.Pending, 1); } _quiet = on; }
        bool _quiet;
        /// <summary>Called while waiting: in a quiet run whoever the round sends is taken out again.</summary>
        protected void Sweep() { if (!_quiet) return; for (var i = M.Undead.Alive.Count - 1; i >= 0; i--) { var z = M.Undead.Alive[i]; if (!Wanted.Contains(z)) M.Undead.Requeue(z); } }
        protected readonly HashSet<ZombieActor> Wanted = new();

        /// <summary>Not in the lead-in: there a round would still bring its whole horde.</summary>
        protected IEnumerator To(int round) { Quiet(false); var end = Time.time + 15f; while (M.Undead.Alive.Count == 0 && Time.time < end) yield return null; M.SkipTo(round); yield return Until(() => { if (M.Round < round && ZmBosses.Here) ZmBosses.Here.Withdraw(); return M.Round >= round; }, 30f, "round " + round); Quiet(true); yield return null; }

        protected IEnumerator Wait(float seconds) { var end = Time.time + seconds; while (Time.time < end) { Sweep(); yield return null; } }
        protected IEnumerator Until(Func<bool> done, float seconds, string what) { var end = Time.time + seconds; while (!done() && Time.time < end) { Sweep(); yield return null; } T.Expect(done(), what); }

        /// <summary>Where a person would stand to use it: on the side it looks at, a step away, with a free line to it.</summary>
        static Vector3 Middle(ZmUsable s) => s.transform.TransformPoint(s.GetComponent<BoxCollider>().center);
        protected Vector3? Stand(ZmUsable s)
        {
            var of = s is QuestSpot ? s.transform.parent : s.transform; var mid = Middle(s); var front = of.forward; Vector3? best = null; var worst = 1e9f; if (!NavMesh.SamplePosition(M.HeroGround, out var me, 2f, NavMesh.AllAreas)) return null; var path = new NavMeshPath();
            for (var i = 0; i < 24; i++) foreach (var far in new[] { 0.85f, 1.15f, 1.5f })
            {
                var a = i * 15f; var p = mid + Quaternion.Euler(0, a, 0) * front * far; p.y = of.position.y; if (!NavMesh.SamplePosition(p, out var h, 1.8f, NavMesh.AllAreas) || new Vector2(h.position.x - p.x, h.position.z - p.z).magnitude > 0.25f) continue; var cost = Mathf.Min(a, 360f - a) + Mathf.Abs(far - 1.15f) * 20f; if (cost >= worst) continue;
                if (Physics.CheckCapsule(h.position + Vector3.up * 0.5f, h.position + Vector3.up * 1.5f, 0.28f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) continue; var eye = h.position + Vector3.up * 1.62f; if (Physics.Linecast(eye, Vector3.MoveTowards(mid, eye, 0.35f), Layers.SightMask, QueryTriggerInteraction.Ignore)) continue; if (Walks && (!NavMesh.CalculatePath(me.position, h.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)) continue; worst = cost; best = h.position;
            }
            return best;
        }

        /// <summary>On foot: people leave the last ones of a round alive and then look for secrets. So nobody new comes while he has something to do, and he first shoots who is near.</summary>
        protected IEnumerator Breathe() { if (!Walks) yield break; M.Undead.Hold = true; Hands.Errand = null; var end = Time.time + 60f; while (Time.time < end && (M.Undead.Alive.Count > 2 || Hands.Near < 8f)) yield return null; }

        /// <summary>Goes there, looks at it, and works the key until it is done. tap: presses again and again; else holds it. stop: hold only as long as this is false. rush: there is no time to clear the room first.</summary>
        protected IEnumerator Use(ZmUsable s, string what, Func<bool> done, float seconds = 12f, bool tap = true, Func<bool> stop = null, string says = null, bool rush = false)
        {
            if (!s) { T.Fail(what + ": there is nothing to use"); yield break; } if (!rush) yield return Breathe(); if (!s) { T.Fail(what + ": it is gone"); yield break; } var at = Stand(s); for (var tries = 0; at == null && Walks && tries < 40; tries++) { yield return Wait(0.5f); at = Stand(s); }      // doors that open with the power take a moment
            if (at == null) { T.Fail($"{what}: nobody can stand before {s.name} at {Middle(s):0.0}"); yield break; }
            if (!Walks) { var to = Middle(s) - at.Value; Me.Teleport(at.Value + Vector3.up * 0.02f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg); } Hands.Calm = !Walks; Hands.LookAt = Middle(s); Hands.Errand = at; Hands.Press = false; var end = Time.time + (Walks ? 90f : seconds); var seen = false; var near = 0f;
            while (Time.time < end && !done())
            {
                // Somebody came too near and the hands gave it up for a moment: they come back to it.
                if (Hands.Errand == null && Time.time >= Hands.Busy) Hands.Errand = at;
                Sweep(); if (Hands.There && !string.IsNullOrEmpty(HudState.Prompt)) { if (what != null && !seen && HudState.Prompt == s.Prompt(Me)) { seen = true; T.Expect(says == null || HudState.Prompt == says, $"{what}: the prompt says \"{HudState.Prompt}\""); } }
                if (tap) { Hands.Press = !Hands.Press; for (var i = 0; i < 4 && !done(); i++) yield return null; } else { Hands.Press = stop == null || !stop(); yield return null; } if (Hands.There && (near += Time.deltaTime) > 30f) break;
            }
            if (what != null && !done() && s) T.Log($"   he stands at {Me.transform.position:0.0}, was to stand at {at.Value:0.0} for {s.name} at {Middle(s):0.0}, there {Hands.There}, {near:0.0} s before it, reads \"{HudState.Prompt}\", nearest {Hands.Near:0.0}, crowd {Hands.Crowd}, running {Hands.Running}, alive {M.Undead.Alive.Count}; caught {string.Join("; ", Hands.Caught)}; round him: {Round()}");
            Hands.Press = false; yield return null; yield return null; if (what != null) T.Expect(done(), what); Hands.Errand = null; Hands.Calm = false;
        }

        /// <summary>What a body of his size touches where he is.</summary>
        protected string Round() { var p = Me.transform.position; var names = new List<string>(); foreach (var c in Physics.OverlapCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.5f, 0.6f, Layers.MoveMask, QueryTriggerInteraction.Ignore)) if (!c.GetComponentInParent<Actor>()) names.Add($"{c.name} of {(c.transform.parent ? c.transform.parent.name : "nothing")} ({c.bounds.center:0.0}, {c.bounds.size:0.0})"); return string.Join(", ", names.Take(8)); }
        /// <summary>To a place: on foot when he walks, else set down there. false: he did not arrive in time.</summary>
        protected IEnumerator Go(Vector3 to, Vector3 look, float seconds = 90f)
        {
            to = QuestBoss.Reachable(M, to); if (!Walks) { var way = look - to; Me.Teleport(to, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg); yield return null; yield break; }
            Hands.Errand = to; Hands.LookAt = look; var end = Time.time + seconds; while (Time.time < end && Vector3.Distance(Me.transform.position, to) > 1.2f) { Hands.Errand = to; yield return null; } T.Expect(Vector3.Distance(Me.transform.position, to) < 3f, $"on foot to {to:0.0} ({seconds - (end - Time.time):0} s)"); Hands.Errand = null;
        }

        // ---- The oath as a person keeps it ----

        /// <summary>One try: he stays near the stone, shoots who comes, and lights again what has gone out. each: every fifth of a second.</summary>
        protected IEnumerator Keep(OathPart p, Action each = null)
        {
            yield return Use(p.Spot, "the lantern stands on the stone", () => p.Running, says: "Set the lantern down"); if (!Walks) Quiet(false); M.Undead.Hold = false; var end = Time.time + 240f; var relit = 0; var began = Time.time; var least = 999f; Hands.Guard = p.Stone.At; Hands.Within = 7f;
            while (!S.State.Done(SecretStep.Oath) && p.Running && Time.time < end)
            {
                each?.Invoke(); Fill(); least = Mathf.Min(least, Me.Health); var o = p.Fires.Where(f => !f.Burns).OrderBy(f => Vector3.Distance(f.At.At, Me.transform.position)).FirstOrDefault(); if (o) { var by = Time.time + 7f; yield return Use(Spot(o, "Light"), null, () => o.Burns || !p.Running || Time.time > by, 8f, false, rush: true); if (o.Burns) relit++; continue; }
                Stay(p.Stone.At, 5f); yield return Wait(0.2f);
            }
            T.Log($"OATH\ttry {p.Tries}\t{(S.State.Done(SecretStep.Oath) ? "kept" : $"broken: {p.Why}")}\tsworn {p.Sworn:0} s in {Time.time - began:0} s\trelit {relit}\tround {M.Round}\tleast health {least:0}\tfalls {Falls}\tGardener {(ZmBosses.Here ? $"at {100f * ZmBosses.Here.Health / ZmBosses.Here.MaxHealth:0} %" : "gone")}"); Hands.Errand = null; Hands.Press = false; Hands.Guard = null;
        }
        /// <summary>On foot he may fail and try again next round, as anybody may.</summary>
        protected IEnumerator Swear(OathPart p, int most, Action each = null)
        {
            for (var n = 0; n < most && !S.State.Done(SecretStep.Oath); n++) { if (n > 0) { M.Undead.Hold = false; yield return Until(() => p.Spot.Prompt(Me) == "Set the lantern down", 400f, "the stone is warm again"); } yield return Keep(p, each); }
            T.Expect(S.State.Done(SecretStep.Oath), $"the oath is kept (tries {p.Tries}, sworn {p.Sworn:0})");
        }

        // ---- The finale as a person fights it ----

        protected struct Fight { public float Seconds, FirstWater; public int Bursts, Soaked, Pulled, Planted, Blows; public float Least; public string Parts; public bool Won; }
        protected Fight Last;
        /// <summary>
        /// knows: he has read the newspaper and stands so that the General comes past the fountain. Else he shoots into the fire until the house says something, then tries the wheel that shakes, wherever the General is, and learns from what the water does.
        /// The hands do all of it: they shoot the valve or turn it, pull out the standards, run from the crowd, and fire at him when he is out.
        /// </summary>
        protected IEnumerator Duel(GeneralPart p, bool knows, float most)
        {
            var f = new Fight { Parts = "", FirstWater = -1f, Least = 999f }; var start = Time.time; var part = 0; var up = false; var water = p.Fountain.At; var rim = Mathf.Clamp(p.Fountain.Radius, 1.5f, 6f); var old = 0; bool Hinted() => Said.Contains("HIS FIRE TAKES EVERY BULLET"); T.Log($"the General is here at {start:0}"); Hands.Calm = false; Hands.For = null;
            while (!S.State.Done(SecretStep.General) && Time.time - start < most && M.Phase == MatchPhase.Playing)
            {
                yield return null; Fill(); if (Me.IsAlive && HudState.DownedLeft <= 0f) f.Least = Mathf.Min(f.Least, Me.Health); if (ZmBosses.Here is ZmGeneral him) f.Blows = him.BlowsLanded; var now = Time.time; Hands.Mark = null; Hands.Press = false; if (p.WaterUp && !up) f.Bursts++; up = p.WaterUp; if (p.Soaked > 0 && f.FirstWater < 0f) f.FirstWater = now - start; f.Soaked = p.Soaked; if (p.Standards > old) f.Planted++; old = p.Standards;
                var g = p.General; if (g == null || g.Gone) { Hands.Errand = QuestBoss.Reachable(M, water + Vector3.back * (rim + 3f)); Hands.LookAt = water + Vector3.up; continue; } if (g.Part != part) { part = g.Part; f.Parts += $"{(part > 1 ? ", " : "")}part {part} at {now - start:0}"; }
                if (!g.CoatOn) { Hands.Errand = null; continue; }
                var at = Me.transform.position; var off = g.At - water; off.y = 0f; var valve = p.Valves.FirstOrDefault(x => x.Works); var wise = knows || f.Bursts > 0;
                if (!wise && !Hinted()) { Hands.Errand = null; if (Hands.Near > 5f && !Physics.Linecast(Me.EyePosition, g.At + Vector3.up * 1.6f, Layers.SightMask, QueryTriggerInteraction.Ignore)) Hands.Mark = g.At + Vector3.up * 1.4f; continue; }
                if (valve && (!wise || off.magnitude < rim + GeneralPart.Splash))
                {
                    var top = valve.transform.position + Vector3.up * 0.75f; var by = QuestBoss.Reachable(M, valve.transform.position + valve.transform.forward * 0.95f); var step = Vector3.Distance(by, at);
                    if (step < 2.5f || !wise) { Hands.Errand = by; Hands.LookAt = top; Hands.Press = true; continue; }
                    if (Hands.Near > 2.2f && !Physics.Linecast(Me.EyePosition, Vector3.MoveTowards(top, Me.EyePosition, 0.45f), Layers.SightMask, QueryTriggerInteraction.Ignore)) { Hands.Errand = null; Hands.Mark = top; continue; }
                }
                var flag = p.Up.Where(s => s).OrderBy(s => Vector3.Distance(s.transform.position, at)).FirstOrDefault(); if (flag && Hands.Near > 4f && Vector3.Distance(g.At, flag.transform.position) > 4.5f && Vector3.Distance(at, flag.transform.position) < 16f) { Hands.Errand = QuestBoss.Reachable(M, flag.transform.position); Hands.LookAt = flag.transform.position + Vector3.up; Hands.Press = Hands.There; continue; }
                // Across the fountain from him: he comes past the water by himself.
                Hands.Errand = QuestBoss.Reachable(M, water - (off.sqrMagnitude > 0.1f ? off.normalized : Vector3.forward) * (rim + 2.2f)); Hands.LookAt = g.At + Vector3.up;
            }
            Hands.Mark = null; Hands.Press = false; Hands.Errand = null; f.Pulled = f.Planted - p.Standards; f.Seconds = Time.time - start; f.Won = S.State.Done(SecretStep.General); Last = f;
        }

        /// <summary>The hands run from a crowd; a person who guards something comes back.</summary>
        protected void Stay(Vector3 by, float within) { var d = Vector3.Distance(Me.transform.position, by); if (d > within + 3f && !Walks) { if (NavMesh.SamplePosition(by + (Me.transform.position - by).normalized * 2.2f, out var h, 2f, NavMesh.AllAreas)) Me.Teleport(h.position + Vector3.up * 0.02f, Me.transform.eulerAngles.y); } else if (d > within) { var from = Me.transform.position - by; from.y = 0f; Hands.Errand = QuestBoss.Reachable(M, by + from.normalized * 2.2f); Hands.LookAt = by + Vector3.up; } else Hands.Errand = null; }

        /// <summary>One of the dead, up and hunting, at a place.</summary>
        protected ZombieActor Dead(Vector3 at, float health = 100f) { var z = M.Undead.Spawn(UndeadKind.Walker, health, UndeadGait.Walk); if (!z) return null; Wanted.Add(z); z.HuntFrom(NavMesh.SamplePosition(at, out var h, 2f, NavMesh.AllAreas) ? h.position : at); return z; }
        protected void Kill(Actor z, float amount = 1e6f) => z.ApplyDamage(new DamageInfo { Amount = amount, Type = DamageType.Bullet, Zone = HitZone.Chest, Point = z.BodyCenter, Direction = Me.AimDirection, Normal = -Me.AimDirection, Attacker = Me, Weapon = Me.CurrentWeapon, Distance = 5f, ShotId = Ballistics.NextShotId() });
        protected static QuestSpot Spot(Component under, string name) { if (under) foreach (var s in under.GetComponentsInChildren<QuestSpot>(true)) if (s.name == name) return s; return null; }
        protected static QuestSpot Anywhere(string name) { foreach (var s in Object.FindObjectsByType<QuestSpot>(FindObjectsInactive.Exclude)) if (s.name == name) return s; return null; }

        /// <summary>A picture of what he sees, looking at a place, after everything has moved.</summary>
        protected IEnumerator Look(string name, Vector3 at) { Hands.LookAt = at; Hands.Errand = Me.transform.position; yield return Wait(0.9f); T.AtFrameEnd(() => T.Shot(name)); yield return null; yield return null; Hands.Errand = null; }
        /// <summary>From here, looking there.</summary>
        protected IEnumerator Look(string name, Vector3 from, Vector3 at) { if (NavMesh.SamplePosition(from, out var h, 2f, NavMesh.AllAreas)) from = h.position; var to = at - from; Me.Teleport(from + Vector3.up * 0.02f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg); yield return null; yield return Look(name, at); }
    }
}
