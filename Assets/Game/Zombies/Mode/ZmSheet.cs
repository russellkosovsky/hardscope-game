using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The numbers that belong to one map: Resources/Zm/Rules_(scene).json. A map without such a file plays by the numbers written here, which are those of ZmRules.
    /// Who comes is decided by where the player is: every part of the map has its boxes, its clothes and the kind it is known for.
    /// </summary>
    [Serializable]
    public sealed class ZmSheet
    {
        /// <summary>After this round the first of them sprint, in that round all do.</summary>
        public float runFrom = ZmRules.RunFrom, runAll = ZmRules.RunAll;
        /// <summary>The same for those who jog instead of walking.</summary>
        public float jogFrom = ZmRules.JogFrom, jogAll = ZmRules.JogAll;
        public int maxAlive = ZmRules.MaxAlive;
        /// <summary>So many at once in the beginning, one more every round until maxAlive.</summary>
        public int aliveEarly = ZmRules.MaxAlive;
        /// <summary>First round with a Brute, 0 = never.</summary>
        public int firstBrute = ZmRules.FirstBruteRound;
        /// <summary>Price of the first Second Wind, -1 = as every other.</summary>
        public int firstSecondWind = -1;
        /// <summary>So many other tonics are gone after a Second Wind, the newest first. 99: all, as on Blackridge.</summary>
        public int windTakes = 99;
        /// <summary>So many special ones at a time (a pair of hounds is one), from round laterFrom on so many; seconds between two of them; how many others may be about when a kind shows itself for the first time.</summary>
        public int specials = 2, specialsLater = 3, laterFrom = 13; public float specialGap = 9f; public int companyAtFirst = 4;
        /// <summary>How many come in round 1, 2, 3 ... and how many more in every round after the list. Empty: ZmRules.Count.</summary>
        public int[] count = Array.Empty<int>(); public float countStep = 2.5f;
        /// <summary>The gap between two of them against the usual one; health: so much more a round until round healthTurn, from then on times healthGrows; what of it a hound has, and the most.</summary>
        public float pace = 1f, healthStep = 100f, healthGrows = 1.1f, houndShare = 0.6f, houndMost = 1600f; public int healthTurn = 9;
        /// <summary>From this round on health grows by the second factor: steep in the middle of the night, flatter later. 0: never.</summary>
        public int healthLater = 0; public float healthGrowsLater = 1.1f;
        /// <summary>Hounds in the first hound round and so many more in each one after it; so many at once in the first, one more each time, and the most. 0: as ZmRules has it, 6 9 12 ... with 3 to 6 at once.</summary>
        public int hounds = 0, houndsMore = 3, pack = 3, packMost = 6;
        /// <summary>What a hound's bite costs; seconds between two blows, however many stand around the player, and what Ironhide gives: how long somebody in the middle of them has to get out.</summary>
        public float houndBite = ZmRules.HoundDamage, strikeGap = ZmRules.StrikeGap, ironhide = ZmRules.IronhideHealth;
        /// <summary>Their blows are so much harder from that round on.</summary>
        public Step[] hurt = Array.Empty<Step>();
        [Serializable] public sealed class Step { public int from; public float by = 1f; }
        /// <summary>First round with a boss and how many rounds later the next; the rounds between have their place in the rhythm, see SlotOf. 0: no rhythm, hounds come by chance.</summary>
        public int bossFrom = 0, rhythm = 5;
        /// <summary>The first boss of the night comes so many seconds later in his round than the others (15 to 21): first the horde, time to buy, then he.</summary>
        public float firstBossLater = 0f;
        /// <summary>The round after a boss, to breathe and to spend: this share of its number. A boss round brings only this share of the others. A meaner round: shorter gaps, their pace of so many rounds later (at most: none in round 5, one from 10 on, two from 15 on, the first time is no ambush), one more special kind at a time.</summary>
        public float afterBoss = 1f, bossOthers = 0.6f, meanerGap = 0.75f; public int meanerPace = 2;
        /// <summary>Guns, crate, Forge, ammunition.</summary>
        public ZmShop shop = new();
        /// <summary>The breaker: where it is, and what one sees and hears when it is thrown.</summary>
        public Mains power = new();
        [Serializable] public sealed class Mains
        {
            /// <summary>Whatever needs power says this too, and it is told once after the first round: "The generator is in the bunker". Empty: only that it needs power. news: the line under POWER RESTORED.</summary>
            public string where = "", news = "The machines are awake";
            /// <summary>Right after the throw: seconds of darkness, how much light is left in it, how far around the breaker, seconds in which it lifts; when the first relay clacks, and when the player is told.</summary>
            public float dark = 0.4f, left = 0.36f, reach = 10f, lifts = 0.3f, first = 0.45f, tells = 1.5f;
            /// <summary>No mains, a generator: it has to be started first (ZmGenerator).</summary>
            public bool engine;
        }
        /// <summary>How many times its own damage this gun does to the dead here.</summary>
        public float Against(WeaponDef w) => !w || w.zombiesDamageMul <= 0f ? 1f : shop.force.Length == 0 ? w.zombiesDamageMul : w.zombiesDamageMul * shop.Mul(w.id);
        /// <summary>The bad hours: in these rounds the special ones are so many times as frequent and so much sooner after each other. from 0: none.</summary>
        public Hours bad = new(); [Serializable] public sealed class Hours { public int from, to; public float share = 1f, gap = 1f; public bool Has(int round) => from > 0 && round >= from && round <= to; }
        /// <summary>A kind that leaves its part of the map in these rounds (to 0: for good): so many of a hundred spawns wherever the player is, one of them at a time, beside the others.</summary>
        public Roaming roams = new(); [Serializable] public sealed class Roaming { public string kind = ""; public int from, to; public float share; [NonSerialized] public Special Is; }
        /// <summary>How many jog and how many run, round by round, instead of the lines from jogFrom to jogAll and runFrom to runAll: from the first of these rounds to the last, straight between two of them. jog: of those who do not run.</summary>
        public Pace[] paces = Array.Empty<Pace>(); [Serializable] public sealed class Pace { public int round; public float jog, run; }
        public Special[] kinds = Array.Empty<Special>();
        public Area[] areas = Array.Empty<Area>();

        /// <summary>A kind that comes with its part of the map. health: of an ordinary one of that round. group: so many together.</summary>
        [Serializable] public sealed class Special { public string kind; public int from = 1, group = 1; public float health = 1f; [NonSerialized] public UndeadKind Is; }
        /// <summary>A part of the map. clothes: what its walkers wear. who, share: the special kind that lives there and how many of a hundred spawns it is. boxes: "x0 x1 z0 z1 y0 y1" in metres, where the feet are.</summary>
        /// <summary>name: what a door that leads there says, "the East Room". Without one it only says "Open the door".</summary>
        [Serializable] public sealed class Area { public string zone, name, clothes, who; public float share; public string[] boxes = Array.Empty<string>(); [NonSerialized] public Bounds[] Rooms; [NonSerialized] public Special Kind; }

        public static ZmSheet For(string scene)
        {
            var args = Environment.GetCommandLineArgs(); var i = Array.IndexOf(args, "-hsRules"); if (i >= 0 && i + 1 < args.Length) return Read(System.IO.File.ReadAllText(args[i + 1]));      // tests, and trying numbers without a build
            var file = Resources.Load<TextAsset>("Zm/Rules_" + scene); return Read(file ? file.text : null);
        }

        public static ZmSheet Read(string json)
        {
            var s = string.IsNullOrEmpty(json) ? new ZmSheet() : JsonUtility.FromJson<ZmSheet>(json); foreach (var k in s.kinds) k.Is = (UndeadKind)Enum.Parse(typeof(UndeadKind), k.kind); if (s.roams.kind != "") s.roams.Is = Array.Find(s.kinds, k => k.kind == s.roams.kind) ?? throw new FormatException($"no numbers for a {s.roams.kind}");
            foreach (var a in s.areas) { a.Rooms = Array.ConvertAll(a.boxes, Box); a.Kind = string.IsNullOrEmpty(a.who) ? null : Array.Find(s.kinds, k => k.kind == a.who) ?? throw new FormatException($"zone {a.zone}: no numbers for a {a.who}"); }
            return s;
        }
        static Bounds Box(string text)
        {
            var n = Array.ConvertAll(text.Split(' ', StringSplitOptions.RemoveEmptyEntries), x => float.Parse(x, CultureInfo.InvariantCulture)); var b = new Bounds(); b.SetMinMax(new Vector3(n[0], n[4], n[2]), new Vector3(n[1], n[5], n[3])); return b;
        }

        public UndeadGait Gait(int round, float roll)
        {
            round += SlotOf(round) == ZmSlot.Meaner ? Mathf.Min(meanerPace, round / 5 - 1) : 0; if (paces.Length < 2 || round < paces[0].round || round > paces[^1].round) return ZmRules.Gait(round, roll, runFrom, runAll, jogFrom, jogAll);
            var i = 1; while (paces[i].round < round) i++; var t = Mathf.InverseLerp(paces[i - 1].round, paces[i].round, round); var run = Mathf.Lerp(paces[i - 1].run, paces[i].run, t);
            return roll < run ? UndeadGait.Sprint : (roll - run) / Mathf.Max(0.001f, 1f - run) < Mathf.Lerp(paces[i - 1].jog, paces[i].jog, t) ? UndeadGait.Jog : UndeadGait.Walk;
        }
        public int Count(int round) => count.Length == 0 ? ZmRules.Count(round) : round <= count.Length ? count[Mathf.Max(0, round - 1)] : count[^1] + Mathf.RoundToInt(countStep * (round - count.Length));
        public float Health(int round)
        {
            if (round <= healthTurn) return 50f + healthStep * round; var late = healthLater > 0 ? Mathf.Max(0, round - healthLater) : 0;
            return (50f + healthStep * healthTurn) * Mathf.Pow(healthGrows, round - healthTurn - late) * Mathf.Pow(healthGrowsLater, late);
        }
        public float HoundHealth(int round) => Mathf.Min(Health(round) * houndShare, houndMost);
        /// <summary>The how manieth hound round this is: by the round where there is a rhythm, also when an event took the place of one; else so many as there have been.</summary>
        public int HoundNth(int round, int been) => HasRhythm ? Mathf.Max(1, (round - bossFrom + 1) / rhythm + 1) : been;
        public int HoundCount(int nth) => hounds <= 0 ? ZmRules.HoundCount(nth) : hounds + houndsMore * (nth - 1);
        public int HoundsAlive(int nth) => hounds <= 0 ? ZmRules.HoundsAlive(nth) : Mathf.Min(pack + nth - 1, packMost);
        public int AtOnce(int round) => Mathf.Min(maxAlive, aliveEarly + round);
        /// <summary>What the rhythm leaves of a round's number.</summary>
        public float Share(int round) => SlotOf(round) == ZmSlot.Boss ? bossOthers : HasRhythm && round > 1 && SlotOf(round - 1) == ZmSlot.Boss ? afterBoss : 1f;
        public float Gap(int round) => ZmRules.SpawnDelay(round) * pace * (SlotOf(round) == ZmSlot.Meaner ? meanerGap : 1f);
        public float Hurt(int round) { var by = 1f; foreach (var h in hurt) if (round >= h.from) by = h.by; return by; }
        public bool HasRhythm => bossFrom > 0;
        /// <summary>Five steps: ordinary, something new, meaner, hounds, boss. The first two rounds are always ordinary.</summary>
        public ZmSlot SlotOf(int round)
        {
            if (!HasRhythm || round < 3) return ZmSlot.Ordinary; var k = ((round - bossFrom) % rhythm + rhythm) % rhythm; if (k == 0) return round < bossFrom ? ZmSlot.Ordinary : ZmSlot.Boss;
            return k == rhythm - 1 ? ZmSlot.Hounds : k == rhythm - 2 ? ZmSlot.Meaner : k == rhythm - 3 ? ZmSlot.New : ZmSlot.Ordinary;
        }
        public int SpecialsAtOnce(int round) => (round >= laterFrom ? specialsLater : specials) + (SlotOf(round) == ZmSlot.Meaner ? 1 : 0);
        public Special Of(UndeadKind kind) { foreach (var k in kinds) if (k.Is == kind) return k; return null; }
        public Area Named(string zone) { foreach (var a in areas) if (a.zone == zone) return a; return null; }
        public string Clothes(string zone) => Named(zone)?.clothes;

        /// <summary>The part of the map these feet are in, the first in the list that has them; between two parts the last one stays.</summary>
        public string ZoneAt(Vector3 feet, string last)
        {
            foreach (var a in areas) if (Inside(a, feet)) return a.zone;
            return last;
        }
        static bool Inside(Area a, Vector3 p) { foreach (var b in a.Rooms) if (b.Contains(p)) return true; return false; }

        /// <summary>Who comes next to a player in this zone: the kind it is known for, the one that roams, or null for an ordinary one. alive: special ones about; roll 0 to 1.</summary>
        public Special Pick(int round, string zone, int alive, float roll)
        {
            var a = Named(zone); var own = a?.Kind == null || round < a.Kind.from ? 0f : a.share * (bad.Has(round) ? bad.share : 1f); if (roll < own) return alive < SpecialsAtOnce(round) ? a.Kind : null;
            return roams.Is != null && round >= roams.from && (roams.to == 0 || round <= roams.to) && a?.Kind != roams.Is && roll < own + roams.share ? roams.Is : null;
        }

        /// <summary>Does this kind come on this map at all? Its bodies are made while the map loads.</summary>
        public bool Has(UndeadKind kind) { foreach (var a in areas) if (a.Kind != null && a.Kind.Is == kind) return true; return false; }
    }
}
