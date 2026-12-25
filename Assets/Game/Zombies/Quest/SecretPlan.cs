using System.Collections.Generic;

namespace Hardscope
{
    /// <summary>The seven steps of THE HOUSE REMEMBERS (docs/WHITEHOUSE.md), in the order in which the story goes.</summary>
    public enum SecretStep { Clocks, Hearths, Call, Eagles, Desk, Oath, General }

    /// <summary>What is drawn anew every night: when the clocks stopped, which fire wants to burn first, whom the telephone asks for. Pure numbers from a seed, so that a test can play the same night twice.</summary>
    public sealed class SecretPlan
    {
        public const int Quarters = 48, Clocks = 4, Rooms = 4, Sockets = 12, Lines = 4;
        /// <summary>Quarters of an hour after twelve, 0 to 47: the moment the house stopped.</summary>
        public int Moment;
        /// <summary>What the four clocks show at first, each some way before that moment.</summary>
        public readonly int[] Stopped = new int[Clocks];
        /// <summary>The order of the hearths: 0 red, 1 green, 2 blue, 3 gold.</summary>
        public int[] Hearths;
        /// <summary>The four lines in the order in which they are heard; numbers of sockets, pictures and bells.</summary>
        public int[] Call;
        /// <summary>Which valve of the fountain works first.</summary>
        public int Valve;

        /// <summary>Bells that sound a little like each other. A call never has two out of one group: nobody has to tell a ship's bell from a boxing ring.</summary>
        static readonly int[][] Alike = { new[] { 0, 7 }, new[] { 1, 10, 8 }, new[] { 5, 6, 9 }, new[] { 2, 3, 4, 11 } };

        public static SecretPlan Draw(int seed)
        {
            var r = new System.Random(seed); var p = new SecretPlan();
            // Never on a full hour: "nine o'clock" would be found by trying all the round ones first.
            do p.Moment = r.Next(Quarters); while (p.Moment % 4 == 0);
            var steps = new List<int>(); while (steps.Count < Clocks) { var n = r.Next(3, 15); if (!steps.Contains(n)) steps.Add(n); }
            for (var i = 0; i < Clocks; i++) p.Stopped[i] = Wrap(p.Moment - steps[i]);
            p.Hearths = Shuffled(r, new[] { 0, 1, 2, 3 });
            p.Call = Shuffled(r, System.Array.ConvertAll(Alike, g => g[r.Next(g.Length)])); p.Valve = r.Next(3); return p;
        }

        static int[] Shuffled(System.Random r, int[] a) { for (var i = a.Length - 1; i > 0; i--) { var j = r.Next(i + 1); (a[i], a[j]) = (a[j], a[i]); } return a; }
        public static int Wrap(int quarter) => (quarter % Quarters + Quarters) % Quarters;

        static readonly string[] Hours = { "twelve", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven" };
        /// <summary>"a quarter past nine", as somebody wrote it in 1814.</summary>
        public static string Spoken(int quarter)
        {
            quarter = Wrap(quarter); var h = quarter / 4; return (quarter % 4) switch { 0 => Hours[h] + " o'clock", 1 => "a quarter past " + Hours[h], 2 => "half past " + Hours[h], _ => "a quarter to " + Hours[(h + 1) % 12] };
        }
        /// <summary>Degrees of the hands clockwise from twelve.</summary>
        public static float HourHand(float quarter) => quarter * 7.5f;
        public static float MinuteHand(float quarter) => quarter * 90f;
    }

    /// <summary>
    /// How far the night has come. Two threads that can be followed in any order: the clocks and hearths (from the first round), and the telephone and eagles (from the power on). They meet at the desk.
    /// So nobody waits for the switch, and nobody has done something "too early". A step that is done stays done.
    /// </summary>
    public sealed class SecretState
    {
        public const int Count = 7, PointsAStep = 500;
        /// <summary>Rounds without progress until lamps flicker near the next thing, and until the portrait shows the place.</summary>
        public const int LampsAfter = 1, PortraitAfter = 2;

        readonly bool[] _done = new bool[Count]; public bool Power; public int Round { get; private set; } = 1;
        int _since = 1;

        public bool Done(SecretStep s) => _done[(int)s];
        public bool AllDone { get { foreach (var d in _done) if (!d) return false; return true; } }
        public int DoneCount { get { var n = 0; foreach (var d in _done) if (d) n++; return n; } }

        public bool Open(SecretStep s) => !Done(s) && s switch
        {
            SecretStep.Clocks => true, SecretStep.Hearths => Done(SecretStep.Clocks), SecretStep.Call => Power, SecretStep.Eagles => Done(SecretStep.Call),
            SecretStep.Desk => Done(SecretStep.Hearths), SecretStep.Oath => Done(SecretStep.Desk), _ => Done(SecretStep.Oath)
        };

        /// <summary>False when it was not open: then nothing changes.</summary>
        public bool Finish(SecretStep s) { if (!Open(s)) return false; _done[(int)s] = true; Progress(); return true; }
        /// <summary>Something inside a step has been got right: the house has no reason to help.</summary>
        public void Progress() => _since = Round;
        public void NewRound(int round) { if (round > Round) Round = round; }
        /// <summary>Whole rounds in which nothing went forward.</summary>
        public int Stuck => Round - _since;
        public bool Lamps => Stuck >= LampsAfter; public bool Portrait => Stuck >= PortraitAfter;
    }
}
