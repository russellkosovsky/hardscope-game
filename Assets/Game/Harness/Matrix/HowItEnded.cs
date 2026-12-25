using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// What the game says about a death, brought about by its real cause: the dead, a boss's own move, the trap that was paid for, the grenade that was held too long. Four of them to the end (the line on the end screen), the others caught by Second Wind (the line in the panel, at the owner's HUD size). At last the longest lines on screens of every shape.
    /// Who struck is counted here a second time, from the damage itself.
    ///   python3 -I Tools/app.py play HowItEnded .swarm/how --seconds 600 -- [-hsMap ZM_WhiteHouse] [-hsWays crowd,trap]
    /// </summary>
    public class HowItEnded : ReelStage
    {
        static string Map => ScenarioRunner.Arg("-hsMap", Blackridge);
        public override MatchConfig Config => On(Map);
        static ZombiesMode M => ZombiesMode.Current; readonly List<(int who, float at)> _struck = new(); int _about;
        static T[] All<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude);
        bool Fell => HudState.DownedLeft > 0f || !Me.IsAlive;

        public override IEnumerator Run(ScenarioRunner t)
        {
            T = t; GameSettings.Data.hudScale = 0.8f; ZmBosses.Quiet = true; ZmDread.Asleep = true; yield return Night();
            if (Map == Blackridge)
            {
                yield return Way("hound", false, "One hound. One was enough.", () => Dead(100, (UndeadKind.Hound, 6, 0)));
                yield return Way("brute", false, "The Brute. It never needs many blows.", () => Dead(90, (UndeadKind.Brute, 4, 0)));
                yield return Way("fall", false, "It was not the fall. It was the floor.", Drop);
                yield return Way("feet", false, "Your own grenade.", Feet);
                yield return Way("yard", false, null, Reload);
                yield return Way("crowd", true, null, () => Dead(150, (UndeadKind.Walker, 4.5f, -1.2f), (UndeadKind.Walker, 4.2f, 0), (UndeadKind.Walker, 4.6f, 1.2f), (UndeadKind.Hound, 6.5f, 2)));
                yield return Way("reload", true, null, Reload);
                yield return Way("held", true, "You held the grenade too long.", () => Hold(m => m.Lethal = true));
                yield return Way("trap", true, "You paid for the trap. It worked.", Trap);
            }
            else
            {
                yield return Way("hand", false, "The Butler's other hand.", () => Boss("butler", 2.4f, 60));
                yield return Way("roots", false, "Roots. The Gardener knew where you stood.", () => Boss("gardener", 9, 45));
                yield return Way("gas", false, "You stayed in the gas.", () => Dead(62, (UndeadKind.Burster, 3, 0)));
                yield return Way("vest", false, "The man in the vest. He wears no helmet.", () => Dead(55, (UndeadKind.Detail, 3, 0)));
                yield return Way("wailer", false, "She had stopped screaming.", () => Dead(25, (UndeadKind.Wailer, 4, 0)));
                yield return Way("third", false, "A sabre, from before your time.", () => Boss("general", 2.6f, 60));
                yield return Way("tray", true, "The Butler's silver tray.", () => Boss("butler", 9, 45));
                yield return Way("burst", true, "The swollen one went off beside you.", () => Dead(18, (UndeadKind.Burster, 3, 0)));
                yield return Way("shears", true, "The Gardener's shears. They reach that far.", () => Boss("gardener", 3, 60));
                yield return Way("chandelier", true, "The chandelier came down. So did you.", Trap);
            }
        }

        IEnumerator Night()
        {
            yield return Enter(Map); M.Undead.Hold = true; HudState.Round = 7; typeof(ZombiesMode).GetProperty("Round").SetValue(M, 7); Me.Damaged += (_, d) => { if (d.Attacker is ZombieActor z) _struck.Add((z.Id, Time.time)); }; T.Expect(HudState.Fate == null, "a new night knows nothing of the last one");
            // The middle of the longest free lane about this place: the ward or the hall.
            var at = Map == Blackridge ? MapMarker.Find(MarkerType.ZmPlayerSpawn)[0].transform.position : new Vector3(0, 0.05f, 9.5f); Lane(at); foreach (var g in M.Gates.ToList()) if (g.Key != ZmGate.Lock.Power) g.Open(at); yield return W(0.5f);
        }
        void Lane(Vector3 at)
        {
            NavMesh.SamplePosition(at, out var here, 2, NavMesh.AllAreas); var free = 0f; var yaw = 0; for (var a = 0; a < 360; a += 10) { NavMesh.Raycast(here.position, here.position + Quaternion.Euler(0, a, 0) * Vector3.forward * 14, out var end, NavMesh.AllAreas); if (end.distance > free) { free = end.distance; yaw = a; } } Stage(here.position.x, here.position.y, here.position.z, yaw); T.Log($"a lane of {free:0.0} m at {here.position:0.0}");
        }

        /// <summary>want null: what the line must say is counted here.</summary>
        IEnumerator Way(string name, bool end, string want, Func<IEnumerator> cause)
        {
            if (ScenarioRunner.Arg("-hsWays") is { } only && Array.IndexOf(only.Split(','), name) < 0) yield break;
            if (Map == Blackridge && name is "fall" or "yard" or "feet") Lane(new Vector3(4.4f, 0, 7.6f)); else if (Map == Blackridge) Lane(MapMarker.Find(MarkerType.ZmPlayerSpawn)[0].transform.position);
            Clear(); yield return Stand(Spot, G(5, 0, 1.2f)); if (!end && ZmPerks.TryFind(ZmPerks.SecondWind, out var wind)) M.Perks.Grant(wind); _struck.Clear(); var run = M.StartCoroutine(cause()); for (var until = Time.time + 80; !Fell && Time.time < until;) yield return null; M.StopCoroutine(run); Hands.Rest(); var said = HudState.Fate;
            if (!Fell) { T.Fail(name + ": nothing brings the player down"); yield break; } var hidden = name == "third"; if (!hidden) T.Log($"LINE {name}: {said}"); T.Expect(want == null ? True(said) : said == want, $"{name}: the line is {(hidden ? "right" : want ?? "true")}");
            if (!end)
            {
                foreach (var z in M.Undead.Alive) z.Stun(3); yield return W(1.2f); if (!hidden) T.Shot("down_" + name); T.Expect(Written("Why") == said, name + ": and the panel says it"); if (name is "hound" or "hand") yield return Longest("Why"); Clear(); yield return T.Until(() => M.HeroUp, 9, name + ": up again"); T.Expect(HudState.Fate == null, "and it is forgotten"); yield break;
            }
            yield return T.Until(() => MenuHost.I.Showing<EndScreen>(), 8, "end screen"); yield return W(2.6f); T.Shot("over_" + name); T.Expect(Written("Fate") == said, name + ": and the end screen says it");
            if (name is "trap" or "chandelier") yield return Longest("Fate"); MenuHost.I.CloseAll(); yield return null; yield return Night();
        }
        void Clear() { foreach (var b in ZmBosses.Everybody.ToArray()) b.Withdraw(); M.Undead.ClearAll(); M.Undead.Pending = 0; M.Gas.Clear(); Me.Invulnerable = true; Hands.Rest(); }
        static TextMeshProUGUI Text(string name) => All<TextMeshProUGUI>().FirstOrDefault(x => x.name == name);
        static string Written(string name) => Text(name) is { } x ? x.text : null;

        /// <summary>Every number in the line, against what was counted here.</summary>
        bool True(string said)
        {
            if (said == null) return false; var words = new[] { "", "one", "two", "three", "four", "five", "six" }; int Number(string w) => w is "a" ? 1 : Mathf.Max(0, Array.IndexOf(words, w)); var named = said.ToLowerInvariant().Trim('.').Split(' ').Sum(Number);
            var all = _struck.Where(s => s.at >= Time.time - ZmFate.Window - 0.1f).Select(s => s.who).Distinct().Count(); T.Log($"counted: {all} have struck in the last five seconds, {_about} stood about");
            return said.StartsWith("Reloading") ? named == _about && said.Contains(Physics.Raycast(Me.transform.position + Vector3.up, Vector3.up, 9, 1 << Layers.Default) ? "in the room" : "around you") : all == 1 ? said.EndsWith("One was enough.") : named == all && said.StartsWith("Torn down by");
        }

        // ---- the ways

        IEnumerator Dead(float health, params (UndeadKind kind, float ahead, float right)[] who)
        {
            foreach (var (kind, ahead, right) in who) Bring(kind, ahead, right); Me.ResetHealth(health); Me.Invulnerable = false; while (true) yield return null;
        }
        ZombieActor Bring(UndeadKind kind, float ahead, float right)
        {
            var z = M.Undead.Spawn(kind, 1e5f, kind == UndeadKind.Walker || kind == UndeadKind.Hound ? UndeadGait.Sprint : UndeadGait.Walk); if (!z) { T.Fail("no " + kind + " came"); return null; } NavMesh.SamplePosition(G(ahead, right), out var h, 2, NavMesh.AllAreas); z.HuntFrom(h.position); z.transform.rotation = Quaternion.LookRotation(-Ahead); return z;
        }
        /// <summary>Four of them, and only while the magazine is out can the player be hurt.</summary>
        IEnumerator Reload()
        {
            for (var i = 0; i < 4; i++) Bring(UndeadKind.Walker, 3, (i - 1.5f) * 0.9f); yield return W(1.5f); Me.ResetHealth(40);
            while (true)
            {
                _about = M.Undead.Alive.Count(z => Vector3.Distance(z.transform.position, Me.transform.position) < 8); Me.Invulnerable = !HudState.Reloading; if (HudState.Reloading) { yield return null; continue; }
                Hands.Fire = true; yield return null; yield return null; Hands.Fire = false; yield return W(0.3f); Hands.Reload = true; yield return null; yield return null; Hands.Reload = false; yield return null; yield return null;
            }
        }
        IEnumerator Hold(Action<ScriptedInput> press) { Me.ResetHealth(150); Me.Invulnerable = false; press(Hands); while (true) yield return null; }
        IEnumerator Feet() { Me.ResetHealth(35); Look(Spot + Ahead * 0.35f); Hands.Lethal = true; yield return W(3.1f); Hands.Lethal = false; Me.Invulnerable = false; while (true) yield return null; }
        IEnumerator Drop() { Me.ResetHealth(150); T.Expect(!Physics.Raycast(Spot + Vector3.up, Vector3.up, 16, 1 << Layers.Default), "nothing but sky above"); Me.Teleport(Spot + Vector3.up * 13, 0); Me.Invulnerable = false; while (true) yield return null; }
        IEnumerator Boss(string who, float ahead, float health)
        {
            var b = ZmBosses.Summon(who, G(ahead), Quaternion.LookRotation(-Ahead)); if (!b) { T.Fail(who + " did not come"); yield break; } Me.ResetHealth(health); var tray = who == "butler" && ahead > 5 ? b as ZmButler : null; var side = 0;
            // His waiters stay out of it: one who strikes first is named first. For the tray he has to throw it: whoever he walks up to steps back, and only what is in the air hurts.
            while (true) { M.Undead.ClearAll(); Me.Invulnerable = tray && !(tray.Tray && tray.Tray.Out); if (tray && Me.Invulnerable && tray.Doing == 0 && Vector3.Distance(tray.transform.position, Me.transform.position) < 5) { side++; Me.Teleport(side % 2 == 1 ? G(11) : Spot, 0); } Look(b.transform.position + Vector3.up * 1.5f); yield return null; }
        }
        IEnumerator Trap()
        {
            var trap = All<ZmTrap>().OrderBy(x => x.name).First(x => Map == Blackridge || x.name.EndsWith("chandelier")); M.TurnPowerOn(); M.Refund(5000); yield return Stand(trap.Centre + Vector3.up * 0.05f, trap.Centre + Quaternion.Euler(0, 40, 0) * Vector3.forward * 4 + Vector3.up); while (trap.Prompt(Me) is not { } p || p.Contains("Needs")) yield return null; yield return W(1);
            Me.ResetHealth(Map == Blackridge ? 150 : 75); Me.Invulnerable = false; trap.Interact(Me); while (true) yield return null;
        }

        // ---- does it fit?

        static readonly (string name, int w, int h)[] Screens = { ("4x3", 1440, 1080), ("5x4", 1280, 1024), ("small", 1024, 640), ("21x9", 2560, 1080), ("tall", 1080, 1920) };
        static readonly string[] Long = { "The swollen one first, then the screaming woman.", "Torn down by two walkers, a runner and a hound.", "The Gardener's shears. They reach that far.", "Reloading with a crowd of them in the room.", "Roots. The Gardener knew where you stood." };
        IEnumerator Longest(string where)
        {
            var x = Text(where); if (!x) { T.Fail("no line in " + where); yield break; } var was = x.text; var room = x.rectTransform.rect.width; var most = 0f; foreach (var s in Long) { T.Expect(s.Length <= ZmFate.Longest, "a line of the game: " + s); x.text = s; most = Mathf.Max(most, x.GetPreferredValues().x); }
            T.Expect(most < room, $"the longest line takes {most:0} of {room:0} units in {where}"); x.text = Long[0]; foreach (var size in where == "Why" ? new[] { 0.8f, 1.4f } : new[] { 0.8f }) { GameSettings.Data.hudScale = size; yield return null; yield return null; foreach (var (name, w, h) in Screens) T.Shot($"fits_{where}_{size * 10:0}_{name}", Local.View, w, h); }
            GameSettings.Data.hudScale = 0.8f; x.text = was; yield return null;
        }
    }
}
