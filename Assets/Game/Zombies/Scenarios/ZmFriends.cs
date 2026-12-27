using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// Two to four people in one night on this Mac, without any network (-hsPeople 4, -hsRounds 5): own purses, guns and tonics, shared doors; the dead spread over everybody; down, helped up, out, back in the next round, one goes home, all down.
    /// </summary>
    public class ZmFriends : Scenario
    {
        public override MatchConfig Config => ZmKit.Match(ScenarioRunner.Arg("-hsMap", "ZM_Blackridge"));
        ScenarioRunner _t; ZombiesMode _m;
        static DamageInfo Blow(Actor who, float amount) => new() { Amount = amount, Type = DamageType.Melee, Zone = HitZone.Chest, Point = who.BodyCenter, Direction = Vector3.forward, Normal = Vector3.back };
        void Is(bool ok, string what) => _t.Expect(ok, what);
        ZmTestHero Body(ZmPerson p) => (ZmTestHero)p.Actor;
        void Money(ZmPerson p, int points) => _m.Refund(p, points - p.Points);

        public override IEnumerator Run(ScenarioRunner t)
        {
            _t = t; yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Hero, 30, "the night begins"); _m = ZombiesMode.Current; if (!_m) yield break;
            var people = Mathf.Clamp(int.Parse(ScenarioRunner.Arg("-hsPeople", "4")), 2, 4); var last = int.Parse(ScenarioRunner.Arg("-hsRounds", "5")); Is(!_m.Together && _m.People.Count == 1 && _m.Me.Points == ZmRules.StartPoints, "alone at first");
            for (var i = 1; i < people; i++) { var f = ZmTestHero.Create(false, "Friend " + i); f.Spawn(_m.Hero.transform.position + Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 0.9f, 0f, new Loadout { primary = "", secondary = "p9" }); _m.Join(f, f); }
            var friend = _m.People[1]; Is(_m.Together && _m.People.All(p => p.Points == ZmRules.StartPoints && p.Actor.MaxHealth == ZmRules.PlayerHealth && p.Has("p9")), $"{people} people, each with 500 points, 150 health and a pistol"); foreach (var p in _m.People) p.Actor.Invulnerable = true;
            yield return Things(friend); yield return Rounds(last, people); yield return Life(friend); yield return Wired(friend); if (people > 2) yield return Home(_m.People[^1]); yield return End();
        }

        IEnumerator Things(ZmPerson f)
        {
            var me = _m.Me; var body = Body(f); T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude);
            var wall = All<ZmWallBuy>().First(w => w.Gun && !me.Has(w.Gun.id)); Money(f, wall.Cost - 1); wall.Interact(body); Is(!f.Has(wall.Gun.id) && f.Points == wall.Cost - 1, "a friend without the money gets no gun, though somebody else is there");
            Money(f, wall.Cost + 50); var mine = me.Points; wall.Interact(body); Is(f.Has(wall.Gun.id) && !me.Has(wall.Gun.id) && f.Points == 50 && me.Points == mine && HudState.Points == mine, "a friend buys a gun: their purse, their hands, nothing of mine");
            var gate = _m.Gates.First(g => g.Key == ZmGate.Lock.Money && !g.IsOpen); Money(f, gate.Cost); gate.Interact(body); Is(gate.IsOpen && f.Points == 0 && me.Points == mine, "a friend pays for a door, it is open for all"); _m.TurnPowerOn(); yield return new WaitForSeconds(6f);
            var tonic = All<ZmPerkMachine>().First(p => p.Perk.Id == ZmPerks.Ironhide); Money(f, 2500); tonic.Interact(body); yield return new WaitForSeconds(Drink.Length + 1f); Is(f.Perks.Has(ZmPerks.Ironhide) && !me.Perks.Has(ZmPerks.Ironhide) && HudState.Perks.Count == 0 && f.Actor.MaxHealth == _m.Numbers.ironhide && me.Actor.MaxHealth == ZmRules.PlayerHealth, "a friend's tonic is a friend's");
            Is(tonic.Prompt(body) == null && !string.IsNullOrEmpty(tonic.Prompt(me.Actor)), "the machine still sells to me");
            var crate = _m.Crates.Active; Money(f, 950); crate.Interact(body); yield return _t.Until(() => crate.Offer || !crate.Busy, 12, "the crate has something"); if (crate.Offer) { var gun = crate.Offer; Is(crate.Prompt(me.Actor) == null && crate.Prompt(body) != null, "only the buyer may take it"); crate.Interact(me.Actor); Is(crate.Offer == gun && !me.Has(gun.id), "and I cannot"); crate.Interact(body); Is(f.Has(gun.id), "the buyer has it"); }
            var forge = _m.Forges.FirstOrDefault(); if (!forge) yield break; Money(f, 5000); var held = f.Player.CurrentWeapon; forge.Interact(body); yield return _t.Until(() => forge.Ready, 12, "the Forge is done"); forge.Interact(me.Actor); Is(forge.Ready && me.StepOf(held.id) == 0, "nobody takes a friend's gun out of the Forge"); yield return new WaitForSeconds(0.8f); forge.Interact(body); Is(f.StepOf(held.id) == 1 && f.Player.CurrentUpgraded && me.Forged.Count == 0, "the owner does");
        }

        /// <summary>Everybody wanders and shoots. Who is hunted how much, who is struck, how many come.</summary>
        IEnumerator Rounds(int last, int people)
        {
            var hunted = new Dictionary<ZmPerson, float>(); var struck = new Dictionary<ZmPerson, int>(); foreach (var p in _m.People) { hunted[p] = 0f; struck[p] = 0; var who = p; p.Actor.Invulnerable = false; p.Actor.DamageFilter = (_, d) => { struck[who]++; return 0f; }; Body(p).Fight = true; }
            foreach (var g in _m.Gates.Where(g => g.Key == ZmGate.Lock.Money)) g.Open(_m.Hero.transform.position); var next = 0f; var from = Mathf.Max(3, _m.Round + 1); _m.SkipTo(from);
            for (var r = from; r < from + last; r++)
            {
                yield return _t.Until(() => _m.Round == r, 30, $"round {r} began"); if (_m.Round != r) yield break; var owed = 0; var peak = 0; var hounds = _m.HoundRound; var start = Time.time; foreach (var p in _m.People) Body(p).Power = Mathf.Max(1f, _m.Numbers.Health(r) / 150f);
                while (_m.Round == r && _m.Phase == MatchPhase.Playing)
                {
                    if (owed == 0 && _m.Undead.Pending > 0) owed = _m.Undead.Pending + _m.Undead.Alive.Count; peak = Mathf.Max(peak, _m.Undead.Alive.Count); foreach (var z in _m.Undead.Alive) if (hunted.ContainsKey(z.Prey)) hunted[z.Prey] += Time.deltaTime; else Is(false, "after somebody who is not in the night");
                    foreach (var p in _m.People) Body(p).Fight = Time.time - start > (r % 2 == 1 ? 45f : 15f);
                    if (Time.time > next) { next = Time.time + 6f; foreach (var p in _m.People) if (NavMesh.SamplePosition(_m.Hero.transform.position + new Vector3(Random.Range(-14f, 14f), 0f, Random.Range(-14f, 14f)), out var h, 2f, NavMesh.AllAreas)) Body(p).WalkTo(h.position); }
                    if (Time.time - start > 240f) { _t.Fail($"round {r} does not end: {_m.Undead.Pending} to come, {_m.Undead.Alive.Count} here"); _m.Undead.ClearAll(); _m.Undead.Pending = 0; }
                    yield return null;
                }
                var one = hounds ? 0 : _m.Numbers.Count(r); _t.Log($"round {r}{(hounds ? " hounds" : "")}: {owed} came (alone {one}), {peak} at once, {Time.time - start:0} s, hunted {string.Join(" / ", hunted.Values.Select(v => v.ToString("0")))} s, struck {string.Join(" / ", struck.Values)}, points {string.Join(" / ", _m.People.Select(p => p.Points))}");
                if (!hounds) Is(owed == Mathf.RoundToInt(one * ZmRules.More(people)), $"round {r}: {owed} for {people} people"); Is(peak <= ZmRules.MostAlive + 4, "never more than the house can hold");
            }
            var sum = hunted.Values.Sum(); foreach (var p in _m.People) { Is(hunted[p] > sum / people * 0.4f, $"{p.Actor.DisplayName} has their share of the dead ({hunted[p] / sum * 100f:0} %)"); Is(p.Score > 0, $"{p.Actor.DisplayName} earns"); }
        }

        IEnumerator Life(ZmPerson f)
        {
            var walked = _m.People.Count(p => Body(p).Walking); _t.Log($"{walked} were still on their way from the last round, {(Body(f).Walking ? "the friend too" : "not the friend")}: everybody stands still from here"); foreach (var p in _m.People) { Body(p).Fight = false; Body(p).Teleport(p.Actor.transform.position, 0f); p.Actor.Invulnerable = p != f; } _m.Undead.ClearAll(); _m.Undead.Hold = true; foreach (var p in _m.People) _m.Judge(p);
            var round = _m.Round; f.Actor.Invulnerable = false; f.Actor.ApplyDamage(Blow(f.Actor, 9999f)); Is(f.Down && !f.Up && f.Actor.IsAlive && Body(f).Downed && _m.Phase == MatchPhase.Playing, "a friend is down, not dead, and the night goes on"); Is(!f.Actor.IsAlive || HudState.DownedLeft <= 0f, "and I am not");
            yield return null; yield return null; var lift = Object.FindObjectsByType<ZmLift>(FindObjectsInactive.Exclude).First(l => l.Who == f); Is(!string.IsNullOrEmpty(lift.Prompt(_m.Me.Actor)) && lift.Prompt(f.Actor) == null, "others can help, they themselves cannot"); var score = _m.Me.Points; Body(_m.Me).Teleport(f.Actor.transform.position + Vector3.right * 0.9f, 0f); _m.Lift(f, _m.Me, true); yield return new WaitForSeconds(1.5f);
            Is(f.Lifter == _m.Me && f.Lifted > 0.4f && f.Lifted < 0.6f && f.Down, $"half way up after half the time ({f.Lifted:0.00})"); var left = f.OutAt - Time.time; _m.Lift(f, _m.Me, false); yield return new WaitForSeconds(0.2f); Is(f.Lifted == 0f && f.Lifter == null && f.Down && left > ZmRules.BleedSeconds - 0.5f, $"let go: from the beginning, and those seconds did not count ({left:0.0} s left)");
            _m.Lift(f, _m.Me, true); yield return new WaitForSeconds(0.5f); Body(_m.Me).Teleport(f.Actor.transform.position + Vector3.right * 6f, 0f); yield return new WaitForSeconds(0.2f); Is(f.Lifter == null, "whoever walks away has let go"); Body(_m.Me).Teleport(f.Actor.transform.position + Vector3.right * 0.9f, 0f);
            _m.Lift(f, _m.Me, true); yield return new WaitForSeconds(ZmRules.LiftSeconds + 1.2f);
            Is(f.Up && f.Perks.Has(ZmPerks.Ironhide) && f.Actor.Health == _m.Numbers.ironhide && !Body(f).Downed, "helped up: on their feet, with their tonics"); Is(_m.Me.Points > score, "and it pays"); 
            f.Actor.ApplyDamage(Blow(f.Actor, 9999f)); yield return new WaitForSeconds(ZmRules.BleedSeconds + 0.5f); Is(f.Out && !f.Up && !f.Down && _m.Phase == MatchPhase.Playing, "nobody came: out"); Is(_m.Nearest(f.Actor.transform.position) != f, "the dead no longer look for them");
            _m.Undead.Hold = false; _m.SkipTo(_m.Round + 1); yield return _t.Until(() => _m.Round > round, 30, "the next round"); yield return new WaitForSeconds(0.5f); Is(f.Up && f.Has("p9") && Body(f).Slots.Count == 1 && f.Perks.Count == 0 && f.Forged.Count == 0 && f.Actor.Health == ZmRules.PlayerHealth, "back in the next round with a pistol and nothing else");
        }

        /// <summary>Stands in for the friends' Macs and only writes down what it is told.</summary>
        public class Ear : System.Reflection.DispatchProxy
        {
            public readonly List<string> Said = new();
            protected override object Invoke(System.Reflection.MethodInfo m, object[] args) { Said.Add(m.Name); return m.ReturnType.IsValueType && m.ReturnType != typeof(void) ? System.Activator.CreateInstance(m.ReturnType) : null; }
        }

        /// <summary>The friend's life as it goes when they sit at another Mac: here the host's side, then what a guest is told about itself.</summary>
        IEnumerator Wired(ZmPerson f)
        {
            _m.Undead.Hold = true; _m.Undead.ClearAll(); var wire = System.Reflection.DispatchProxy.Create<IZmWire, Ear>(); var said = ((Ear)(object)wire).Said; _m.Wire = wire; foreach (var p in _m.People) _m.Judge(p); Is(!f.Here && _m.Me.Here, "a friend's blows are judged on their own Mac");
            var health = f.Actor.Health; _m.Struck(null, f, Blow(f.Actor, 45f)); Is(f.Actor.Health == health && said.Contains("Strikes"), "a blow at them is only told"); said.Clear();
            _m.Fell(f); Is(f.Down && !f.Wind && said.Contains("Life"), "their Mac says they fell: down, and everybody hears it"); said.Clear(); _m.Fell(f); Is(said.SequenceEqual(new[] { "Life" }), "said twice: only told again"); said.Clear();
            Body(_m.Me).Teleport(f.Actor.transform.position + Vector3.right * 0.9f, 0f); _m.Lift(f, _m.Me, true); Is(said.Contains("Life"), "who helps is told"); yield return new WaitForSeconds(ZmRules.LiftSeconds + 1.2f); Is(f.Up && f.Lifter == null, "helped up"); said.Clear();
            if (ZmPerks.TryFind(ZmPerks.SecondWind, out var wind)) { f.Perks.Grant(wind); _m.Fell(f); Is(f.Down && f.Wind, "Second Wind: down, nobody has to help"); _m.Lift(f, _m.Me, true); Is(f.Lifter == null, "and nobody can"); yield return new WaitForSeconds(ZmRules.DownSeconds + 1.2f); Is(f.Up && !f.Wind && !f.Perks.Has(ZmPerks.SecondWind), "up again alone, and it is used up"); }
            // What a guest hears about itself.
            var me = _m.Me; var body = Body(me); _m.Told(me, true, false, false, 40f); Is(me.Down && body.Downed && !me.Up, "told: down"); _m.Told(me, true, false, false, 38f, f); Is(me.Lifter == f, "told: somebody helps"); _m.Told(me, false, false, false, 0f); Is(me.Up && !body.Downed && !body.Invulnerable, "told: on my feet");
            _m.Told(me, true, false, false, 40f); _m.Told(me, false, false, true, 0f); Is(me.Out && !me.Up && !body.Downed, "told: out"); yield return null; Is(_m.GetComponent<ZmWatch>() is { } w && w.Friend is { } seen && seen != me, "my eyes are with a friend"); _m.Told(me, false, false, false, 0f); Is(me.Up && me.Has("p9") && body.Slots.Count == 1 && body.GetComponent<Collider>().enabled, "told: back, with a pistol");
            _m.Told(me, false, false, false, 0f); Is(me.Up, "told what I am already: nothing"); _m.Wire = null; foreach (var p in _m.People) _m.Judge(p); _m.Undead.Hold = false;
        }

        IEnumerator Home(ZmPerson who)
        {
            yield return _t.Until(() => _m.Undead.Alive.Count > 2, 40, "some of the dead are here"); foreach (var z in _m.Undead.Alive) z.Turn(who); var n = _m.People.Count; _m.Part(who); Object.Destroy(who.Actor.gameObject); yield return new WaitForSeconds(2f);
            Is(_m.People.Count == n - 1 && _m.Undead.Alive.All(z => z.Prey != who) && _m.Phase == MatchPhase.Playing, "somebody goes home and nobody hunts them any more");
        }

        IEnumerator End()
        {
            foreach (var p in _m.People) p.Actor.Invulnerable = false; for (var i = 1; i < _m.People.Count; i++) _m.People[i].Actor.ApplyDamage(Blow(_m.People[i].Actor, 9999f)); yield return new WaitForSeconds(0.5f); Is(_m.Phase == MatchPhase.Playing && _m.Me.Up, "I am the last one standing");
            _m.Hero.ApplyDamage(Blow(_m.Hero, 9999f)); yield return new WaitForSeconds(0.5f); Is(_m.Phase == MatchPhase.Ended, "all down: the night is over");
        }
    }
}
