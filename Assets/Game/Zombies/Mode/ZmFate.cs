using System.Collections.Generic;

namespace Hardscope
{
    /// <summary>What can hurt the hero, as the last line of a night tells it. Walker to Wailer are the dead themselves and are counted.</summary>
    public enum ZmHarm { None, Walker, Runner, Crawler, Hound, Brute, Vest, Wailer, Hand, Slam, Tray, Shears, Roots, Sabre, Embers, Burst, Gas, Current, Chandelier, Fall, Grenade, Held, Launcher }

    /// <summary>
    /// Remembers who hurt the hero in the last five seconds and says in one short line what brought them down: at the end of the night, and small while Second Wind gets them up.
    /// Only what is true, dry, never mocking. The third boss belongs to the secret of his map: his lines name neither him nor his time.
    /// </summary>
    public sealed class ZmFate
    {
        public const float Window = 5f; /// <summary>Letters that fit under the title and in the panel of somebody who is down.</summary>
        public const int Longest = 48;
        public struct Blow { public ZmHarm By; public int Who; public float At, Took; }
        readonly List<Blow> _blows = new(16);

        public void Add(ZmHarm by, int who, float took, float now) { while (_blows.Count > 0 && _blows[0].At < now - Window) _blows.RemoveAt(0); _blows.Add(new Blow { By = by, Who = who, At = now, Took = took }); }
        public void Clear() => _blows.Clear();
        public string Line(bool reloading, int about, bool room) => Line(_blows, reloading, about, room);

        /// <summary>What a blow was, where nobody has said it (ZombiesMode.Harm): the dead by their kind, falls, and the hero's own blasts.</summary>
        public static ZmHarm Of(in DamageInfo d, Actor hero)
        {
            if (d.Type == DamageType.Fall) return ZmHarm.Fall;
            if (d.Attacker == hero) return d.Type != DamageType.Explosion ? ZmHarm.None : d.Weapon && d.Weapon.weaponClass == WeaponClass.Launcher ? ZmHarm.Launcher : d.Amount > hero.MaxHealth * 2f ? ZmHarm.Held : ZmHarm.Grenade;
            if (d.Attacker is not ZombieActor z) return ZmHarm.None;
            return z.Kind switch { UndeadKind.Hound => ZmHarm.Hound, UndeadKind.Brute => ZmHarm.Brute, UndeadKind.Detail => ZmHarm.Vest, UndeadKind.Wailer => ZmHarm.Wailer, _ => z.Crawling ? ZmHarm.Crawler : z.Gait is UndeadGait.Jog or UndeadGait.Sprint ? ZmHarm.Runner : ZmHarm.Walker };
        }

        // ---- The line ----

        enum Side { Nobody, Dead, Butler, Gardener, Third, Swollen, Trap, Lamp, Fall, Own }
        static Side Of(ZmHarm h) => h switch
        {
            ZmHarm.None => Side.Nobody, <= ZmHarm.Wailer => Side.Dead, <= ZmHarm.Tray => Side.Butler, <= ZmHarm.Roots => Side.Gardener, <= ZmHarm.Embers => Side.Third, <= ZmHarm.Gas => Side.Swollen,
            ZmHarm.Current => Side.Trap, ZmHarm.Chandelier => Side.Lamp, ZmHarm.Fall => Side.Fall, _ => Side.Own
        };

        /// <summary>The last of the blows is the deadly one. reloading: the hero's magazine was being changed at that moment, with so many of the dead about; room: under a roof. Null: nobody knows.</summary>
        public static string Line(IReadOnlyList<Blow> blows, bool reloading = false, int about = 0, bool room = true)
        {
            var last = blows.Count > 0 ? blows[^1].By : ZmHarm.None; var side = Of(last); if (side == Side.Nobody) return null;
            var took = new float[(int)Side.Own + 1]; foreach (var b in blows) took[(int)Of(b.By)] += b.Took;
            var first = Side.Nobody; for (var s = Side.Dead; s <= Side.Own; s++) if (s != side && took[(int)s] > took[(int)side] && (first == Side.Nobody || took[(int)s] > took[(int)first])) first = s;
            if (reloading && side == Side.Dead && about > 1) return $"Reloading with {(about > 12 ? "a crowd" : Word(about))} of them {(room ? "in the room" : "around you")}.";
            if (reloading && (side == Side.Dead || last is ZmHarm.Hand or ZmHarm.Slam or ZmHarm.Shears or ZmHarm.Sabre)) return $"Reloading in reach of {One(last)}.";
            if (first == Side.Nobody) return side == Side.Dead ? Crowd(blows) : Alone(side == Side.Swollen ? Most(blows, side) : last);
            var began = first == Side.Dead ? Began(blows) : One(Most(blows, first)); var line = $"{Big(One(last))} finished what {began} began."; return line.Length <= Longest ? line : $"{Big(began)} first, then {One(last)}.";
        }

        /// <summary>One cause and nothing else worth telling.</summary>
        static string Alone(ZmHarm h) => h switch
        {
            ZmHarm.Crawler => "A crawler. They still have hands.", ZmHarm.Brute => "The Brute. It never needs many blows.", ZmHarm.Vest => "The man in the vest. He wears no helmet.", ZmHarm.Wailer => "She had stopped screaming.",
            ZmHarm.Hand => "The Butler's other hand.", ZmHarm.Slam => "The Butler put down his tray. Hard.", ZmHarm.Tray => "The Butler's silver tray.",
            ZmHarm.Shears => "The Gardener's shears. They reach that far.", ZmHarm.Roots => "Roots. The Gardener knew where you stood.",
            ZmHarm.Sabre => "A sabre, from before your time.", ZmHarm.Embers => "An old fire found you.",
            ZmHarm.Burst => "The swollen one went off beside you.", ZmHarm.Gas => "You stayed in the gas.",
            ZmHarm.Current => "You paid for the trap. It worked.", ZmHarm.Chandelier => "The chandelier came down. So did you.", ZmHarm.Fall => "It was not the fall. It was the floor.",
            ZmHarm.Grenade => "Your own grenade.", ZmHarm.Held => "You held the grenade too long.", ZmHarm.Launcher => "Your own shot, too close.",
            _ => $"One {Name(h)}. One was enough."
        };

        /// <summary>In the middle of a sentence.</summary>
        static string One(ZmHarm h) => h switch
        {
            ZmHarm.Vest => "a man in a vest", ZmHarm.Wailer => "the screaming woman", ZmHarm.Hand or ZmHarm.Slam or ZmHarm.Tray => "the Butler", ZmHarm.Shears or ZmHarm.Roots => "the Gardener", ZmHarm.Sabre => "a sabre", ZmHarm.Embers => "an old fire", ZmHarm.Burst => "the swollen one",
            ZmHarm.Gas => "the gas", ZmHarm.Current => "the trap", ZmHarm.Chandelier => "the chandelier", ZmHarm.Fall => "the fall", ZmHarm.Grenade or ZmHarm.Held => "your grenade", ZmHarm.Launcher => "your own shot", _ => "a " + Name(h)
        };
        static string Name(ZmHarm h) => h == ZmHarm.Brute ? "Brute" : h.ToString().ToLowerInvariant();
        static string Some(ZmHarm h, int n) => n == 1 ? One(h) : $"{Word(n)} {h switch { ZmHarm.Vest => "men in vests", ZmHarm.Wailer => "screamers", _ => Name(h) + "s" }}";

        /// <summary>Who of the dead it was, each of them once and as they were last: the most first.</summary>
        static List<(ZmHarm kind, int n)> Count(IReadOnlyList<Blow> blows, out int all)
        {
            var seen = new HashSet<int>(); var by = new int[(int)ZmHarm.Wailer + 1]; for (var i = blows.Count - 1; i >= 0; i--) if (Of(blows[i].By) == Side.Dead && seen.Add(blows[i].Who)) by[(int)blows[i].By]++;
            var l = new List<(ZmHarm kind, int n)>(); for (var k = 1; k < by.Length; k++) if (by[k] > 0) l.Add(((ZmHarm)k, by[k])); l.Sort((a, b) => a.n != b.n ? b.n.CompareTo(a.n) : a.kind.CompareTo(b.kind)); all = seen.Count; return l;
        }
        static string Crowd(IReadOnlyList<Blow> blows)
        {
            var l = Count(blows, out var all); if (all == 1) return Alone(l[0].kind);
            var who = Some(l[0].kind, l[0].n); for (var i = 1; i < l.Count; i++) who += (i == l.Count - 1 ? " and " : ", ") + Some(l[i].kind, l[i].n);
            var rest = all - l[0].n; return Down(who) ?? Down($"{Some(l[0].kind, l[0].n)} and {(rest == 1 ? "one other" : Word(rest) + " others")}");
        }
        static string Down(string who) => who.Length + 14 <= Longest ? $"Torn down by {who}." : who.Length < Longest ? Big(who) + "." : null;
        static string Began(IReadOnlyList<Blow> blows) { var l = Count(blows, out var all); return l.Count == 1 ? Some(l[0].kind, all) : Word(all) + " of them"; }

        /// <summary>What took most from the hero on this side, the later one if two took the same.</summary>
        static ZmHarm Most(IReadOnlyList<Blow> blows, Side side)
        {
            var took = new float[(int)ZmHarm.Launcher + 1]; var best = ZmHarm.None; foreach (var b in blows) if (Of(b.By) == side) took[(int)b.By] += b.Took; foreach (var b in blows) if (Of(b.By) == side && (best == ZmHarm.None || took[(int)b.By] >= took[(int)best])) best = b.By; return best;
        }

        static readonly string[] Words = { "no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve" };
        static string Word(int n) => n < Words.Length ? Words[n] : "many";
        static string Big(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
