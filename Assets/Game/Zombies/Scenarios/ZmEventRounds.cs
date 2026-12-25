using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The four events, each as a whole round of the White House (without it, on -hsMap ZM_Blackridge, by the same numbers), with a hero who shoots and cannot die: do they begin with a word, do what they say, end, and leave nothing behind. Then a night of 13 rounds: does the rhythm hold.
    /// -hsEvents "siege,whiteout" picks, -hsNight 0 leaves the night out.
    /// </summary>
    public class ZmEventRounds : Scenario
    {
        public override MatchConfig Config { get { if (ScenarioRunner.Arg("-hsMap", ZmKit.WhiteHouse) != ZmKit.WhiteHouse) { var s = ZmSpecials.Sheet("Detail"); s.bossFrom = 7; ZombiesMode.TestNumbers = s; } return ZmKit.Match(ScenarioRunner.Arg("-hsMap", ZmKit.WhiteHouse)); } }

        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => ZmKit.Mode && ZmKit.Mode.Phase == MatchPhase.Playing, 20, "mode running"); var m = ZmKit.Mode; var h = ZmKit.Hero; h.Invulnerable = true; h.Fight = true; var grid = m.GetComponent<ZmPowerGrid>(); ZmBosses.Quiet = true; ZmKit.OpenEverything(m); yield return new WaitForSeconds(3f); yield return t.Until(() => !grid.enabled, 15, "every lamp has settled"); yield return new WaitForSeconds(1f);
            var told = new List<string>(); var waves = 0; void Heard(string id, bool on) => told.Add((on ? "+" : "-") + id); void Wave(int n) => waves = Mathf.Max(waves, n); HouseEvent.Changed += Heard; HouseEvent.Wave += Wave; var words = ""; void Said(AnnounceEvent a) { if (a.Kind == AnnounceKind.Round) words = a.Title; } GameEvents.Announced += Said;
            var lamps = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l.type != LightType.Directional && l.enabled && l.gameObject.scene == m.gameObject.scene && !l.GetComponentsInParent<MonoBehaviour>().Any(x => x.GetType().Name is "LampFlicker" or "ZmMachine" or "Actor") && !l.GetComponentInParent<Actor>() && !l.transform.IsChildOf(m.transform)).ToDictionary(l => l, l => l.intensity); var from = 9;
            foreach (var id in ScenarioRunner.Arg("-hsEvents", "dinnerbell,siege,blackout,whiteout").Split(','))
            {
                told.Clear(); waves = 0; words = ""; h.Power = 6f; var window = m.Barriers.Where(b => m.Barriers.Count(o => Mathf.Abs(o.JustInside.y - b.JustInside.y) < 2f && (o.JustInside - b.JustInside).magnitude < 15f) >= Siege.Least).Skip(1).First(); h.Teleport(window.JustInside + window.transform.forward * 2f, 0); m.Events.Next = id; m.SkipTo(from); var want = Mathf.RoundToInt(m.Numbers.Count(from) * m.Events.Find(id).Count);
                yield return t.Until(() => m.Round == from && m.Events.Now != null, 40, $"{id} begins"); var ev = m.Events.Now; if (ev == null) continue; var began = Time.time; var first = 0f; var seen = new HashSet<(ZombieActor, float)>(); var gaits = new Dictionary<UndeadGait, int>(); var at = 0; var other = 0; var dark = 0; var off = 0; var points = m.Points; var shot = false; t.Expect(words == ev.Title && HouseEvent.Now == id, $"it says {ev.Title}"); var gaps = new List<float>(); var last = 0f; var fell = 0; void Fell(KillInfo k) { if (k.Victim is ZombieActor) fell++; } GameEvents.ActorKilled += Fell;
                while (m.Round == from && m.Events.Now == ev && Time.time < began + 260f)
                {
                    foreach (var z in m.Undead.Alive) if (seen.Add((z, z.BornAt))) { if (first == 0f) first = Time.time - began; if (last > 0f && Time.time - last > 4f) gaps.Add(Time.time - last); last = Time.time; gaits[z.Gait] = gaits.GetValueOrDefault(z.Gait) + 1; if (ev is Siege s) { if (z.Window && s.Windows.Contains(z.Window)) at++; else other++; } }
                    if (Time.time > began + 8f) { dark = grid.Dark ? 1 : 0; if (off == 0) off = lamps.Count(l => l.Key && !l.Key.enabled); } if (!shot && m.Undead.Alive.Count(z => z.Inside) > 3) { shot = true; ZmKit.Watch(t, "event_" + id, h.transform.position); }
                    yield return null;
                }
                GameEvents.ActorKilled -= Fell; t.Expect(m.Events.Now == null, $"{id} ends"); yield return new WaitForSeconds(3f); t.Log($"{id}: {fell} came in {last - began:0} s, the first after {first:0.0} s; {string.Join(", ", gaits.Select(g => $"{g.Value} {g.Key}"))}; {m.Points - points} points; pauses of {string.Join(", ", gaps.Select(g => g.ToString("0")))} s"); t.Expect(fell == want, $"{want} of them, no more and no less ({fell})"); t.Expect(first is > 3.5f and < 9f, "a breath between word and first dead");
                t.Expect(told.Count == 2 && told[0] == "+" + id && told[1] == "-" + id && HouseEvent.Now == null && HouseMood.Happening == HouseMood.Event.None, "told when it begins and when it ends"); t.Expect(m.Undead.Way == null && m.Undead.Loud == 1f, "nothing of it is left");
                switch (id)
                {
                    case "dinnerbell": t.Expect(gaits.Keys.All(g => g == UndeadGait.Sprint), "all run"); break;
                    case "siege": t.Expect(other == 0 && at > 0, $"all {at} at the windows of this room"); break;
                    case "blackout": t.Expect(off > lamps.Count / 2, $"{off} of {lamps.Count} lamps are out"); t.Expect(waves == Blackout.Waves, $"{waves} waves"); yield return t.Until(() => !grid.Dark, 6, "the lamps are back"); var wrong = lamps.Where(l => l.Key && (!l.Key.enabled || Mathf.Abs(l.Key.intensity - l.Value) > 0.01f)).Select(l => $"{l.Key.transform.parent?.parent?.name}/{l.Key.transform.parent?.name}/{l.Key.name} {l.Value:0.00} now {(l.Key.enabled ? l.Key.intensity : -1f):0.00}, {string.Join("+", l.Key.GetComponentsInParent<MonoBehaviour>().Select(x => x.GetType().Name).Distinct())}").ToList(); t.Expect(wrong.Count == 0, "all of them as before " + string.Join("; ", wrong.Take(5))); break;
                }
                do from++; while (m.Numbers.SlotOf(from) == ZmSlot.Boss);
            }
            if (ScenarioRunner.Arg("-hsNight", "1") == "1")
            {
                h.Power = 30f; told.Clear(); m.SkipTo(1); for (var r = 1; r <= 13; r++)
                {
                    yield return t.Until(() => m.Round == r, 45, $"round {r}"); if (m.Round != r) break; yield return new WaitForSeconds(4.5f); var slot = m.Numbers.SlotOf(r); var ev = m.Events.Now?.Id; t.Expect(m.Slot == slot, $"round {r} is {slot}{(ev != null ? ", " + ev : "")}{(m.HoundRound ? ", hounds" : "")}, {m.Undead.Pending + m.Undead.Alive.Count} come"); if (slot == ZmSlot.New) t.Expect(ev != null, "something new"); if (slot == ZmSlot.Hounds) t.Expect(m.HoundRound || ev != null, "hounds or an event"); if (slot is ZmSlot.Ordinary or ZmSlot.Meaner or ZmSlot.Boss) t.Expect(ev == null && !m.HoundRound, "nothing else"); if (r == 4) t.Expect(ev == "dinnerbell", "the first event is the kind one");
                    var start = Time.time; while (m.Round == r && Time.time < start + 200f) { if (m.Undead.Alive.Count > 0 && !h.Walking && Random.value < 0.02f) { var z = m.Undead.Alive[0]; if (z.Inside) h.WalkTo(z.transform.position); } yield return null; } if (m.Round == r) { t.Fail($"round {r} does not end: {m.Undead.Pending} to come, {string.Join(", ", m.Undead.Alive.Select(z => $"{z.Kind} {z.State} {z.transform.position:0}"))}"); m.Undead.ClearAll(); m.Undead.Pending = 0; }
                }
            }
            // Skipped in the lead-in, a round would still bring its horde.
            yield return t.Until(() => m.Undead.Alive.Count > 0, 45, "the next round runs"); m.Events.Next = "whiteout"; m.SkipTo(5); yield return t.Until(() => m.Events.Now != null, 40, "one more"); m.StopAllCoroutines(); Object.Destroy(m.gameObject); yield return null; yield return null; t.Expect(HouseEvent.Now == null, "who leaves in the middle leaves no storm behind"); HouseEvent.Changed -= Heard; HouseEvent.Wave -= Wave; GameEvents.Announced -= Said;
        }
    }
}
