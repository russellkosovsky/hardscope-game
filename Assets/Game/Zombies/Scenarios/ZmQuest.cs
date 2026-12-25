using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The whole secret of the White House from the first clock to the morning after, by the real player with scripted hands, and how long each step took. -hsWalk 1: every way on foot and with the horde about. -hsShots 1: a picture of every clue from where he stands.</summary>
    public class ZmQuest : SecretRun
    {
        bool _shots; float _t0; readonly List<string> _times = new();
        void Mark(string step) { _times.Add($"{step} {Time.time - _t0:0} s (round {M.Round})"); T.Log($"STEP\t{step}\t{Time.time - _t0:0}\tround {M.Round}\tpoints {M.Points}\tfalls {Falls}"); _t0 = Time.time; }
        IEnumerator Shot(string name, Vector3 at) { if (_shots) yield return Look(name, at); }
        /// <summary>Bosses and special ones: how they fight is the business of others.</summary>
        void Wound(float share) { if (Walks) share = 0.006f;      // about 40 s of fire, four times a second
            foreach (var a in Actor.All.ToArray()) if (a && a.IsUndead && a.IsAlive && !(a is ZombieActor { Kind: UndeadKind.Walker })) Kill(a, a.MaxHealth * share); }

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return Begin(t); if (!Me) yield break; _shots = ScenarioRunner.Arg("-hsShots", "0") == "1"; _t0 = Time.time; t.Log($"tonight: {SecretPlan.Spoken(S.Plan.Moment)}, hearths {string.Join(",", S.Plan.Hearths)}, call {string.Join(",", S.Plan.Call.Select(c => CallPart.Names[c]))}"); foreach (var g in M.Gates.ToList()) if (g.Key == ZmGate.Lock.Money) g.Open(Me.transform.position); yield return Wait(0.5f);
            yield return Clocks(); yield return Hearths(); yield return Call(); yield return Eagles(); yield return Desk(); yield return Oath(); yield return General(); t.Log("TIMES " + string.Join("; ", _times));
        }

        IEnumerator Clocks()
        {
            var p = S.Part<ClocksPart>(); T.Expect(p.Begun, "the clocks can be turned from the start"); T.Expect(S.Lantern.At == QuestLantern.Place.Hidden, "no lantern yet"); var before = M.Points; if (_shots) yield return Look("1_watch", S.Mark("watch").Point(0, 0, 0.95f), S.Mark("watch").Point(0, 1.2f, 0.25f));
            var letter = Anywhere("Read letter"); yield return Use(letter, "the letter comes up to the eye", () => p.Letter.Side == 1, says: "Look at the letter"); yield return Shot("1_letter", p.Letter.transform.position); yield return Use(letter, "somebody has written on its back", () => p.Letter.Side == 2, says: "Turn it over"); yield return Shot("1_letter_back", p.Letter.transform.position); yield return Use(letter, "and goes back", () => p.Letter.Side == 0, says: "Put it back");
            if (_shots) yield return Look("1_clock", p.All[0].At.Point(0.2f, 0, 1.9f), p.All[0].At.Point(0, 1.6f, 0.3f));
            foreach (var c in p.All) { yield return Use(c.Spot, c.At.Id + " set to the moment", () => c.Right, 20f, false, () => c.Shows == S.Plan.Moment, "Turn the hands"); T.Expect(string.IsNullOrEmpty(c.Spot.Prompt(Me)), c.At.Id + " leaves the hand alone once it is right"); }
            yield return Until(() => S.State.Done(SecretStep.Clocks), 2f, "all four strike together"); T.Expect(M.Points >= before + SecretState.PointsAStep, $"it pays ({before} to {M.Points})"); if (_shots) { var q = S.Portrait.Place; yield return Look("1_portrait_burns", q.Point(0.6f, 0, 3.2f), q.Point(0, 1.9f, 0)); } yield return Until(() => S.Lantern.At == QuestLantern.Place.Niche, 8f, "behind the portrait stands the lantern"); Mark("Clocks");
        }

        IEnumerator Hearths()
        {
            var p = S.Part<HearthsPart>(); yield return Wait(2.5f); if (_shots) { var q = S.Portrait.Place; yield return Look("2_niche", q.Point(0.4f, 0, 2.2f), q.Point(0, 1.3f, 0)); } yield return Use(Spot(S.Lantern, "Take"), "the lantern is in the hand", () => S.Lantern.At == QuestLantern.Place.Hand, says: "Take the lantern"); yield return Wait(1f); T.Expect(Me.CurrentWeapon && Me.CurrentWeapon.weaponClass == WeaponClass.Pistol, "with a pistol in the other");
            for (var i = 0; i < 4; i++)
            {
                var room = S.Plan.Hearths[i]; var h = p.All[room]; if (S.Lantern.At != QuestLantern.Place.Hand) yield return Use(Spot(S.Lantern, "Take"), "fetches the lantern again", () => S.Lantern.At == QuestLantern.Place.Hand); T.Expect(S.Lantern.Colour == QuestArt.Rooms[room], "the flame has the colour of the room it wants: " + h.At.Id); if (_shots && i < 2) yield return Look("2_lantern_" + room, h.At.Point(0.8f, 0, 3.4f), h.At.At + Vector3.up);
                if (!Walks) yield return Use(h.Spot, h.At.Id + " burns", () => h.Lit, says: "Hold the flame to the wood");
                else
                {
                    // On foot it can burn down before he is there: back to the portrait, and once more.
                    var tries = 0; while (!h.Lit && tries++ < 8) { if (S.Lantern.At != QuestLantern.Place.Hand) { yield return Until(() => S.Lantern.At is QuestLantern.Place.Niche or QuestLantern.Place.Floor, 9f, "the lantern waits"); yield return Use(Spot(S.Lantern, "Take"), null, () => S.Lantern.At == QuestLantern.Place.Hand); } yield return Use(h.Spot, null, () => h.Lit || S.Lantern.At != QuestLantern.Place.Hand); }
                    T.Expect(h.Lit, $"{h.At.Id} burns (at the {tries}. try, flame {S.Lantern.Fuel:0.00})");
                }
                yield return Shot("2_hearth_" + room, h.At.Point(0, 0.6f, 0));
            }
            T.Expect(S.Lantern.At == QuestLantern.Place.Belt, "after the fourth the lantern hangs at the belt"); if (!Walks) Quiet(false); var end = Time.time + 90f; while (!p.Key && Time.time < end) { Wound(0.12f); yield return Wait(0.25f); } T.Expect(p.Key, "the Butler has come and fallen and left something"); if (!Walks) Quiet(true); if (!p.Key) yield break;
            if (_shots) yield return Look("2_key", p.Key.transform.position + S.Portrait.Place.Out * 2f, p.Key.transform.position + Vector3.up * 0.7f); yield return Use(Spot(p.Key, "Take"), "the silver key", () => S.Key, says: "Take the silver key"); T.Expect(S.State.Done(SecretStep.Hearths), "hearths done"); Mark("Hearths");
        }

        IEnumerator Call()
        {
            var p = S.Part<CallPart>(); if (!M.PowerOn) { T.Expect(!p.Begun, "no telephone without power"); M.TurnPowerOn(); } yield return Until(() => p.Begun, 2f, "the line is open"); yield return Until(() => p.Ringing || p.Heard, 45f, "the telephone rings"); if (_shots) yield return Look("3_phone", p.Phone.Point(0.3f, 0, 1.5f), p.Phone.At + Vector3.up * (p.Phone.Real ? 0.1f : 0.85f));
            if (_shots) { var card = Anywhere("Read card"); yield return Use(card, "the card", () => p.Card.Side == 1); yield return Look("3_card", p.Card.transform.position); yield return Use(card, "goes back", () => p.Card.Side == 0); }
            yield return Use(p.PhoneSpot, "he listens", () => p.Listening, says: "Pick up"); yield return Wait(6f); if (_shots) { for (var k = 0; k < 2; k++) { yield return Look("3_wallmap_" + k, p.Map.Point(0.3f, p.Map.Real ? -1.4f : 0, 3f), p.Map.Point(0, p.Map.Real ? 0f : 1.5f, 0)); yield return Wait(0.5f); } yield return Look("3_wallmap", p.Map.Point(0.3f, p.Map.Real ? -1.4f : 0, 2.2f), p.Map.Point(0, p.Map.Real ? 0f : 1.5f, 0)); yield return Look("3_switchboard", p.Board.Point(0, 0, 1.5f), p.Board.Point(0, 1.35f, 0.2f)); }
            yield return Until(() => !p.Listening, 30f, "the receiver is down again"); yield return Use(p.Headset, "the headset at the switchboard brings the call again", () => p.Listening, says: "Listen");
            foreach (var n in S.Plan.Call) { var s = p.Sockets[n]; yield return Use(s.Spot, "line to the " + CallPart.Names[n], () => s.In, says: "Plug the line in"); } yield return Until(() => S.State.Done(SecretStep.Call), 3f, "the line stands"); if (_shots) yield return Look("3_connected", p.Board.Point(0, 0, 1.5f), p.Board.Point(0, 1.35f, 0.2f)); Mark("Call");
        }

        IEnumerator Eagles()
        {
            var p = S.Part<EaglesPart>(); yield return Until(() => p.Begun && p.Photo, 2f, "the eagles wake, a photograph lies on the board"); yield return Wait(0.5f);
            if (_shots) { var ph = Anywhere("Read photograph"); yield return Use(ph, "the photograph", () => p.Photo.Side == 1); yield return Look("4_photo", p.Photo.transform.position); yield return Use(ph, "its back", () => p.Photo.Side == 2, says: "Turn it over"); yield return Look("4_photo_back", p.Photo.transform.position); }
            foreach (var e in p.All)
            {
                if (_shots) yield return Look("4_" + e.At.Id, e.At.Point(1f, 0, 3.4f), e.At.Point(0, 1.3f, 0.4f)); var at = Stand(e.Spot) ?? e.At.Point(0, 0, 1.5f); if (Walks) { Hands.Errand = at; Hands.LookAt = e.At.Point(0, 1.3f, 0.4f); var end = Time.time + 400f; M.Undead.Hold = false; Hands.Guard = e.At.At; Hands.Within = 10f; var fell = new List<float>(); var away = 0f; void Down(KillInfo k) { if (k.Victim is ZombieActor) fell.Add(Vector3.Distance(k.Victim.transform.position, e.At.At)); } GameEvents.ActorKilled += Down; while (!e.Full && Time.time < end) { var way = e.At.At - Me.transform.position; Hands.Errand = way.magnitude > 6f ? at : null; if (way.magnitude > 6f) away += Time.deltaTime; yield return null; } GameEvents.ActorKilled -= Down; Hands.Guard = null; T.Log($"{e.At.Id} took {Time.time - end + 400f:0} s, fed {e.Fed}; {fell.Count} fell, {fell.Count(d => d < EaglesPart.Reach)} of them near it, the others {string.Join(" ", fell.Where(d => d >= EaglesPart.Reach).Take(12).Select(d => d.ToString("0")))} m off; the hero was further than six metres for {away:0} s"); } else Me.Teleport(at, 0f); for (var i = 0; i < EaglesPart.Fill * 2 && !e.Full; i++) { var z = Dead(e.At.Point(Random.Range(-2f, 2f), 0, Random.Range(1.5f, 4f))); if (!z) { yield return Wait(0.3f); continue; } yield return Wait(0.15f); Kill(z); yield return Wait(0.2f); if (i == 7) yield return Shot("4_half_" + e.At.Id, e.At.Point(0, 1.3f, 0.4f)); } yield return Until(() => e.Full, 3f, e.At.Id + " is full"); yield return Wait(1f); yield return Shot("4_full_" + e.At.Id, e.At.Point(0, 1.3f, 0.4f));
                yield return Use(e.Spot, "a feather from " + e.At.Id, () => e.Taken, says: "Take the feather");
            }
            T.Expect(S.State.Done(SecretStep.Eagles) && S.Feathers == 3, $"three feathers ({S.Feathers})"); Mark("Eagles");
        }

        IEnumerator Desk()
        {
            var p = S.Part<DeskPart>(); if (S.Vault) { foreach (var l in S.Vault.Levers) { yield return Use(l, l.name, () => l.Thrown, says: "Throw the lever"); yield return Wait(0.8f); T.Expect(l.Prompt(Me) == null, "and stays down"); } yield return Until(() => S.Vault.IsOpen, 3f, "two levers open the blast door"); }
            if (_shots) yield return Look("5_desk", p.At.Point(0.5f, 0, 2.4f), p.At.Point(0, 0.5f, 0.8f)); yield return Use(p.Spot, "the desk is open", () => p.Opened, says: "Turn the key"); yield return Wait(1f); yield return Shot("5_house", p.At.Point(0, 0.35f, 0.6f)); T.Expect(p.Tracks && p.Tracks.Prints > 3, $"foot prints of ash lead away ({(p.Tracks ? p.Tracks.Prints : 0)}, whole {p.Tracks && p.Tracks.Whole})"); if (_shots && p.Tracks && p.Tracks.Steps.Count > 8) yield return Look("5_tracks", p.Tracks.Steps[2], p.Tracks.Steps[7]);
            if (p.Tracks) foreach (var at in p.Tracks.Steps.Take(9)) { var over = ""; foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude)) if (r.enabled && r.bounds.Contains(at + Vector3.up * 0.03f) && r.bounds.size.y < 0.6f) over += $" {r.name} to {r.bounds.max.y - at.y:0.00}"; T.Log($"print {at:0.00}{over}"); }
            if (_shots) { var w = S.Mark("ashdoor"); yield return Look("5_wall", w.Point(0.4f, 0, 2.6f), w.Point(0, 1.5f, 0)); } yield return Use(p.Spot, "three feathers in", () => p.In == 3, says: "Lay a feather in"); yield return Until(() => p.Wall.IsOpen, 4f, "the wall sinks"); T.Expect(S.State.Done(SecretStep.Desk), "desk done"); yield return Wait(6.5f); Mark("Desk");
        }

        IEnumerator Oath()
        {
            var p = S.Part<OathPart>(); if (_shots) { yield return Look("6_room", p.Stone.Point(0, 0, 3.6f), p.Stone.Point(0, 0.8f, 0)); var news = Anywhere("Read newspaper"); yield return Use(news, "the newspaper", () => p.News.Side == 1); yield return Look("6_newspaper", p.News.transform.position); yield return Use(news, "goes back", () => p.News.Side == 0); }
            if (_shots) S.StartCoroutine(Later(35f, "6_oath", p.Stone.Point(0, 1.1f, 0))); Hands.React = 0.25f; Hands.Heads = 0.7f; yield return Swear(p, Walks ? 4 : 1, () => Wound(0.04f)); if (!Walks) Quiet(true); T.Expect(S.Lantern.At == QuestLantern.Place.Belt, "the lantern is back at the belt"); Mark("Oath");
        }
        IEnumerator Later(float seconds, string name, Vector3 at) { yield return new WaitForSeconds(seconds); T.AtFrameEnd(() => T.Shot(name)); }

        IEnumerator General()
        {
            var p = S.Part<GeneralPart>(); yield return Wait(7f); T.Expect(ZmEra.At == ZmEra.Era.Then, "it is 1814 outside"); if (!Walks) Quiet(false); Arm("ak+,carbine+", ZmPerks.SecondWind, ZmPerks.Ironhide, ZmPerks.Quickhands, ZmPerks.HairTrigger);
            if (_shots) yield return Look("7_lawn", p.Fountain.Point(0, 0, -(p.Fountain.Radius + 7f)), p.Fountain.Point(0, 1.5f, 0)); else yield return Go(p.Fountain.Point(0, 0, p.Fountain.Radius + 3f), p.Fountain.At + Vector3.up); yield return Until(() => p.General != null, Walks ? 60f : 12f, "the General comes");
            // Hands that know nothing: they learn from what the house says and shows (Duel).
            yield return Duel(p, false, 480f); var f = Last; T.Log($"FINALE\t{f.Seconds:0} s\tfirst water {f.FirstWater:0} s\tbursts {f.Bursts}, wet {f.Soaked}\tstandards {f.Pulled}/{f.Planted}\t{f.Parts}"); T.Expect(S.State.AllDone, $"the General has fallen, the secret is solved ({f.Seconds:0} s)"); if (!S.State.AllDone) yield break;
            Mark("General"); yield return Reward(); if (_shots) yield return Look("7_morning", p.Fountain.Point(0, 1.5f, 0));
        }
    }
}
