using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>Somebody who does everything wrong: a clock let go at the wrong time, the lantern run empty, left behind, dropped in a fall, held to the wrong hearth, a wrong line, a desk without a key, an oath that fails in three ways, and a real death in every step. Nothing may be lost for good, and nothing may throw.</summary>
    public class ZmQuestWrong : SecretRun
    {
        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return Begin(t); if (!Me) yield break; foreach (var g in M.Gates.ToList()) if (g.Key == ZmGate.Lock.Money) g.Open(Me.transform.position); yield return Wait(0.5f);
            yield return Stuck(); yield return Clock(); yield return Lantern(); yield return Line(); yield return Desk(); yield return Oath(); yield return Lawn(); yield return Deaths();
        }

        IEnumerator Fall() { Me.Invulnerable = false; ZmPerks.TryFind(ZmPerks.SecondWind, out var wind); if (!M.Perks.Has(wind.Id)) M.Perks.Grant(wind); Me.ApplyDamage(new DamageInfo { Amount = 9999, Type = DamageType.Melee }); yield return Wait(0.4f); T.Expect(HudState.DownedLeft > 0f && Me.IsAlive, "knocked down, not dead"); }
        IEnumerator Rise() { yield return Wait(6.4f); T.Expect(Me.IsAlive && HudState.DownedLeft <= 0f, "up again"); Me.Invulnerable = true; }

        /// <summary>Somebody who finds nothing: the lamps, then the portrait. And the lantern in the niche behind it stays within reach.</summary>
        IEnumerator Stuck()
        {
            var shots = ScenarioRunner.Arg("-hsShots", "0") == "1"; var c = S.Part<ClocksPart>().All[0]; var q = S.Portrait.Place; T.Expect(!S.State.Lamps, "no help at first"); yield return To(2); Me.Teleport(QuestBoss.Reachable(M, c.At.Point(0.5f, 0, 3f)), 0f); yield return Wait(3f); T.Expect(S.Help.Flickers > 0 && Vector3.Distance(S.Help.LastAt, c.At.At) < 4f, $"after a round the lamps near a clock flicker ({S.Help.Flickers})"); T.Expect(!S.Portrait.Shows, "the portrait is still itself");
            yield return To(3); yield return Until(() => S.Portrait.Showing != null, 3f, "after two the portrait changes: " + S.Portrait.Showing); yield return Wait(27f); T.Expect(S.Portrait.Showing == "watch", "into a picture of the watch"); T.Expect(Said.Contains("THE PORTRAIT HAS CHANGED"), "and he is told so wherever he is"); if (shots) yield return Look("help_portrait_watch", q.Point(0.3f, 0, 3f), q.Point(0, 1.9f, 0)); yield return To(4); yield return Until(() => S.Portrait.Showing != null && S.Portrait.Showing.StartsWith("clock"), 3f, "a round later into a clock: " + S.Portrait.Showing); yield return Wait(27f); if (shots) yield return Look("help_portrait_clock", q.Point(0.3f, 0, 3f), q.Point(0, 1.9f, 0));
            S.State.Progress(); T.Expect(!S.State.Lamps, "one thing right and the help is over");
        }
        IEnumerator StuckAgain()
        {
            var p = S.Part<HearthsPart>(); var q = S.Portrait.Place; var r = M.Round; yield return Until(() => S.Lantern.At is QuestLantern.Place.Niche or QuestLantern.Place.Floor, 9f, "the lantern waits"); yield return To(r + 3); yield return Wait(2f); if (S.Lantern.At == QuestLantern.Place.Niche) T.Expect(!S.Portrait.Shows, "the canvas does not close over the lantern"); yield return Use(Spot(S.Lantern, "Take"), "takes it", () => S.Lantern.At == QuestLantern.Place.Hand); T.Expect(S.State.Stuck >= 2, $"to take it again is no progress, the house goes on helping ({S.State.Stuck})"); yield return To(M.Round + 2);
            yield return Until(() => S.Portrait.Showing != null && S.Portrait.Showing.StartsWith("hearth"), 4f, "in the hand and stuck: the portrait shows " + S.Portrait.Showing); yield return Wait(4f); S.Lantern.Lose(2f); yield return Until(() => S.Lantern.At == QuestLantern.Place.Niche, 4f, "gone out"); yield return Until(() => S.Portrait.Burnt, 12f, "the canvas burns away again and frees it");
        }

        IEnumerator Clock()
        {
            var p = S.Part<ClocksPart>(); var c = p.All[0]; var before = M.Points; var from = c.Shows; yield return Use(c.Spot, "a clock is turned a little", () => c.Shows != from, 6f, false, () => c.Shows != from); yield return Wait(1.4f);
            T.Expect(!c.Right && M.Points == before - 10, $"let go at the wrong time it sighs and takes ten points ({before} to {M.Points})"); T.Expect(c.Spot.Prompt(Me) == "Turn the hands", "and can be turned on at once"); var passed = false;
            // Past the right moment without letting go: it must not catch.
            bool Past() { passed |= c.Shows == S.Plan.Moment; return passed && c.Shows != S.Plan.Moment; }
            yield return Use(c.Spot, "turned past the moment", Past, 20f, false, Past); yield return Wait(1.2f); T.Expect(!c.Right, "it does not catch on the way past"); yield return Use(c.Spot, "all the way round again", () => c.Right, 25f, false, () => c.Shows == S.Plan.Moment);
            M.Pay(M.Points, "test"); var d = p.All[1]; from = d.Shows; yield return Use(d.Spot, "wrong with empty pockets", () => d.Shows != from, 6f, false, () => d.Shows != from); yield return Wait(1.3f); T.Expect(M.Points == 0, $"costs nothing then ({M.Points})"); M.Refund(20000);
            yield return Fall(); yield return Rise(); p.Solve(); yield return Until(() => S.State.Done(SecretStep.Clocks), 1f, "clocks done"); yield return Until(() => S.Lantern.At == QuestLantern.Place.Niche, 8f, "the lantern stands in the niche");
        }

        IEnumerator Take(string what) { yield return Until(() => S.Lantern.At is QuestLantern.Place.Niche or QuestLantern.Place.Floor, 9f, what + ": it is there to be taken"); yield return Use(Spot(S.Lantern, "Take"), what, () => S.Lantern.At == QuestLantern.Place.Hand); }

        IEnumerator Lantern()
        {
            var p = S.Part<HearthsPart>(); yield return Wait(2f); M.Player.SetWeaponSlots(2); M.Player.GiveWeapon(WeaponCatalog.Get("carbine")); yield return Wait(0.8f); T.Expect(Me.CurrentWeapon.id == "carbine", "a rifle in both hands"); yield return Take("takes the lantern"); yield return Wait(1.2f); T.Expect(Me.CurrentWeapon.weaponClass == WeaponClass.Pistol, $"the rifle has made room for the pistol ({Me.CurrentWeapon.id})");
            M.Player.GiveWeapon(WeaponCatalog.Get("carbine")); yield return Until(() => S.Lantern.At == QuestLantern.Place.Floor, 1f, "reaching for the rifle puts it down"); yield return Wait(1f); T.Expect(Me.CurrentWeapon.id == "carbine", $"and the rifle is there ({Me.CurrentWeapon.id})"); yield return Take("takes it up again");
            var wrong = p.All[S.Plan.Hearths[1]]; var fuel = S.Lantern.Fuel; yield return Use(wrong.Spot, "a wrong hearth", () => S.Lantern.Fuel < fuel - 0.3f); yield return Wait(0.3f); T.Expect(!wrong.Lit && p.LitCount == 0, "does not burn"); var low = S.Lantern.Fuel; var z = Dead(Me.transform.position + Me.transform.forward * 3f); yield return Wait(0.2f); if (z) Kill(z); yield return Wait(1.4f); T.Expect(S.Lantern.Fuel > low + 0.15f, $"one of the dead who falls near feeds it ({low:0.00} to {S.Lantern.Fuel:0.00})");
            yield return Fall(); T.Expect(S.Lantern.At == QuestLantern.Place.Floor, "knocked down he drops it"); T.Expect(UnityEngine.AI.NavMesh.SamplePosition(S.Lantern.Standing.position, out _, 0.4f, UnityEngine.AI.NavMesh.AllAreas), "where feet can go"); yield return Rise(); yield return Take("and takes it again");
            S.Lantern.Lose(2f); T.Expect(S.Lantern.At == QuestLantern.Place.Hidden, "empty: it is out"); yield return Take("it is back behind the portrait"); T.Expect(S.Lantern.Fuel > 0.95f, "with a full flame");
            for (var i = 0; i < 200 && S.Lantern.At == QuestLantern.Place.Hand; i++) { Me.Teleport(QuestBoss.Reachable(M, S.Portrait.Place.Point(0, 0, 2.2f) + Quaternion.Euler(0, i * 40f, 0) * Vector3.forward), 0f); yield return null; yield return null; } T.Expect(S.Lantern.At != QuestLantern.Place.Hand, "walking alone uses it up"); yield return Take("again"); S.Lantern.PutDown(); T.Expect(S.Lantern.At == QuestLantern.Place.Floor, "put down"); yield return Wait(3f); T.Expect(S.Lantern.At == QuestLantern.Place.Floor && S.Lantern.Fuel > 0.7f, "standing it does not burn down");
            yield return StuckAgain();
            p.Solve(); T.Expect(S.Key && S.Lantern.At == QuestLantern.Place.Belt, "hearths solved from there"); yield return Wait(0.5f); T.Expect(Me.CurrentWeapon != null, "a gun is in the hand");
        }

        IEnumerator Line()
        {
            var p = S.Part<CallPart>(); M.TurnPowerOn(); yield return Wait(0.5f); var free = p.Sockets[S.Plan.Call[2]]; yield return Use(free.Spot, "a line before anybody has listened", () => free.Plug.gameObject.activeSelf); Me.Invulnerable = false; Me.Heal(999f); var health = Me.Health; yield return Wait(1.4f); T.Expect(!free.In && Me.Health >= health, "only rings"); Me.Invulnerable = true;
            yield return Until(() => p.Ringing, 45f, "it rings"); yield return Use(p.PhoneSpot, "he listens", () => p.Listening); Me.Teleport(QuestBoss.Reachable(M, S.Mark("desk").Point(0, 0, 6.5f)), 0f); yield return Wait(0.5f); T.Expect(!p.Listening, "walking off hangs up"); yield return Use(p.PhoneSpot, "and he can pick up again", () => p.Listening);
            var first = p.Sockets[S.Plan.Call[0]]; yield return Use(first.Spot, "the first is right", () => first.In); var bad = Enumerable.Range(0, 12).First(i => !S.Plan.Call.Contains(i)); var s = p.Sockets[bad]; Me.Invulnerable = false; Me.Heal(999f); health = Me.Health; yield return Use(s.Spot, "a wrong line", () => s.Plug.gameObject.activeSelf); Hands.Calm = true; Hands.Errand = Me.transform.position; Hands.LookAt = s.Hole.position; yield return Until(() => !s.Plug.gameObject.activeSelf, 2f, "falls out"); T.Expect(Me.Health < health && Me.Health > health - 20f, $"and bites a little ({health:0} to {Me.Health:0}, {Vector3.Distance(Me.transform.position, s.Hole.position):0.0} m away, up {M.HeroUp}, last hurt {Time.time - Me.LastDamageTime:0.00} s ago)"); T.Expect(first.In && p.Right == 1, "the right one stays"); Me.Invulnerable = true;
            p.Solve(); yield return Until(() => S.State.Done(SecretStep.Call), 1f, "the line stands");
        }

        IEnumerator Desk()
        {
            var p = S.Part<DeskPart>(); S.Key = false; T.Expect(p.Spot.Prompt(Me) == "Locked", "a desk without a key is locked"); p.Spot.Interact(Me); T.Expect(!p.Opened, "and stays shut"); S.Key = true; yield return Use(p.Spot, "with it it opens", () => p.Opened); T.Expect(string.IsNullOrEmpty(p.Spot.Prompt(Me)), "nothing to lay in yet"); var e = S.Part<EaglesPart>(); e.Solve(); T.Expect(S.Feathers == 3, "three feathers"); yield return Use(p.Spot, "one", () => p.In == 1); yield return Fall(); yield return Rise(); T.Expect(p.In == 1 && S.Feathers == 2, "a fall takes nothing out of the pocket"); p.Solve(); yield return Until(() => S.Wall.IsOpen, 3f, "the wall is open");
        }

        IEnumerator NextRound(OathPart p) { var r = M.Round; yield return Wait(1f); T.Expect(p.Spot.Prompt(Me) == "The stone is cold", "cold until the next round"); yield return To(r + 1); }

        IEnumerator Oath()
        {
            var p = S.Part<OathPart>(); yield return Wait(1f); yield return Use(p.Spot, "swears", () => p.Running); foreach (var f in p.Fires) while (f.Burns) f.Struck(); yield return Wait(0.3f); T.Expect(!p.Running && S.Lantern.At == QuestLantern.Place.Belt, "all four out: broken off, the lantern is his again"); yield return NextRound(p);
            yield return Use(p.Spot, "swears again", () => p.Running); for (var i = 0; i < 3; i++) p.Fires[2].Struck(); T.Expect(!p.Fires[2].Burns, "three blows put one out"); yield return Wait(0.2f); var at = p.Sworn; yield return Wait(2f); T.Expect(Mathf.Abs(p.Sworn - at - 1.5f) < 0.2f, $"with three fires the clock goes slower ({p.Sworn - at:0.00} in 2 s)"); yield return Use(Spot(p.Fires[2], "Light"), "a hand lights it again", () => p.Fires[2].Burns, 8f, false, says: "Light it again"); yield return Fall(); T.Expect(!p.Running, "knocked down: broken off"); yield return Rise(); yield return NextRound(p);
            yield return Use(p.Spot, "a third time", () => p.Running); var far = M.HeroGround; foreach (var c in MapMarker.Find(MarkerType.ZmBox)) if (Vector3.Distance(c.transform.position, p.Stone.At) > 15f) far = QuestBoss.Reachable(M, c.transform.position + c.transform.forward * 1.5f); Me.Teleport(far, 0f); Hands.Errand = far; Hands.LookAt = far + Vector3.up; yield return Wait(15.5f); Hands.Errand = null; T.Expect(!p.Running, $"left alone: broken off ({Vector3.Distance(far, p.Stone.At):0} m away)"); yield return NextRound(p); p.Solve(); T.Expect(S.State.Done(SecretStep.Oath), "and it can still be kept");
        }

        IEnumerator Lawn()
        {
            var p = S.Part<GeneralPart>(); yield return Wait(7f); Quiet(false); var on = QuestBoss.Reachable(M, p.Fountain.Point(0, 0, -(p.Fountain.Radius + 3f))); Me.Teleport(on, 0f); yield return Until(() => p.General != null, 12f, "the General comes"); if (p.General == null) yield break; yield return Wait(4f);
            yield return Until(() => p.Valves.Any(v => v.Works), 30f, "one valve has pressure"); var idle = p.Valves.First(v => !v.Works); idle.ApplyDamage(new DamageInfo { Amount = 5, Attacker = Me, ShotId = Ballistics.NextShotId() }); T.Expect(!p.WaterUp, "the others only clank"); p.Plant(on + Vector3.right * 2f); yield return Wait(0.5f); T.Expect(p.Standards >= 1, "a standard stands"); if (p.Standards > 0) { var st = p.Up[0]; yield return Use(Spot(st, "Pull"), "and is pulled out", () => !st, 10f, false, says: "Pull it out"); }
            p.Solve(); T.Expect(S.State.AllDone, "done"); yield return Wait(13f); T.Expect(S.Ember.Has && M.Perks.Count == 6, "the reward comes also after all that");
        }

        /// <summary>The night ends in the middle of each step, and a new one can begin.</summary>
        IEnumerator Deaths()
        {
            for (var step = 0; step < 7; step++)
            {
                ZmSecret.Seed = Seed + step; ZmSecret.Asleep = false; yield return SceneManager.LoadSceneAsync(GameSession.Config.scene); yield return null; yield return T.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZmSecret.Current && ZmSecret.Current.Parts.Count == 7 && ZmSecret.Current.Parts[0].Begun, 20, $"a new night ({step})"); M = ZombiesMode.Current; S = ZmSecret.Current; Me = (PlayerActor)M.Hero; Hands = new NightHands(); Me.Source = Hands; Me.Invulnerable = true; Wanted.Clear(); Quiet(true);
                T.Expect(ZmEra.At == ZmEra.Era.Now && !S.Ember.Has && HudState.Ember < 0f, "nothing is left of the night before"); foreach (var g in M.Gates.ToList()) if (g.Key == ZmGate.Lock.Money) g.Open(Me.transform.position); if (step >= 2) M.TurnPowerOn(); yield return Wait(0.6f); for (var i = 0; i < step; i++) { S.Parts[i].Solve(); yield return Wait(0.6f); } var p = S.Parts[step]; T.Expect(p.Begun && !p.Done, $"in the middle of {p.Step}"); if (p is OathPart o) { yield return Wait(7f); yield return Use(o.Spot, "sworn", () => o.Running); } if (p is CallPart c) yield return Use(c.PhoneSpot, "listening", () => c.Listening); if (p is HearthsPart) yield return Take("lantern in hand"); if (p is GeneralPart gp) { yield return Wait(6f); Quiet(false); Me.Teleport(QuestBoss.Reachable(M, gp.Fountain.Point(0, 0, -(gp.Fountain.Radius + 3f))), 0f); yield return Wait(4f); }
                Me.Invulnerable = false; M.Perks.LoseAll(); Me.ApplyDamage(new DamageInfo { Amount = 9999, Type = DamageType.Melee }); yield return Wait(1.5f); T.Expect(M.Phase == MatchPhase.Ended && !Me.IsAlive, $"dead in {p.Step}");
            }
        }
    }
}
