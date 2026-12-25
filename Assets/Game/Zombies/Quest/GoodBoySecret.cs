using UnityEngine;

namespace Hardscope
{
    /// <summary>Good Boy. A collar in the nursery, a bowl in the pantry, a kennel in the Rose Garden in which somebody whines. Bring him both, and the pale dog of the house comes out and stays for five rounds. Then he goes home to sleep; two rounds later he can be called again.</summary>
    public sealed class GoodBoySecret : SmallSecret
    {
        public const int Stays = 5, Sleeps = 2; public override string[] Needs => new[] { "collar", "bowl", "kennel" };
        public bool Collar { get; private set; } public bool Bowl { get; private set; } public GoodBoy Boy { get; private set; } public QuestMark Kennel { get; private set; }
        public QuestSpot CollarSpot { get; private set; } public QuestSpot BowlSpot { get; private set; } public QuestSpot KennelSpot { get; private set; }
        bool _hung, _set; Transform _bowlHere, _collarHere; int _leaves, _again; Light _eyes; float _whine;

        public override void Build()
        {
            var c = S.Put(S.Mark("collar"), "collar"); if (!QuestArt.Model("Collar", c)) DrawCollar(c); S.Rest(S.Mark("collar"), c);
            CollarSpot = QuestSpot.On(c, "Collar", new Vector3(0, 0.05f, 0.05f), Vector3.one * 0.7f, () => Collar ? null : "Take the collar", () => { Collar = true; Gone(c); Play("collar", c.position); S.Say("A DOG'S COLLAR", "On its tag: \"He sleeps in the Rose Garden\""); });
            S.Free(S.Mark("bowl"), new Vector3(0.3f, 0.12f, 0.3f)); var b = S.Put(S.Mark("bowl"), "bowl"); if (!QuestArt.Model("Bowl", b)) DrawBowl(b); S.Rest(S.Mark("bowl"), b, 0.6f, 1.1f);
            BowlSpot = QuestSpot.On(b, "Bowl", new Vector3(0, 0.1f, 0.1f), Vector3.one * 0.8f, () => Bowl ? null : "Take the bowl", () => { Bowl = true; Gone(b); Play("bowl_down", b.position, 0.6f, 1.2f); S.Say("A DOG'S BOWL", "Licked clean. In the enamel: GOOD BOY"); });

            Kennel = S.Mark("kennel"); var home = S.Put(Kennel, "kennel");
            if (!QuestArt.Model("Kennel", home))
            {
                QuestArt.Block(home, "Back", PrimitiveType.Cube, new Vector3(0, 0.4f, 0.05f), new Vector3(1f, 0.8f, 0.06f), QuestArt.Wood); foreach (var x in new[] { -0.47f, 0.47f }) QuestArt.Block(home, "Side", PrimitiveType.Cube, new Vector3(x, 0.4f, 0.6f), new Vector3(0.06f, 0.8f, 1.15f), QuestArt.Wood);
                foreach (var x in new[] { -1f, 1f }) QuestArt.Block(home, "Roof", PrimitiveType.Cube, new Vector3(x * 0.3f, 0.98f, 0.6f), new Vector3(0.75f, 0.05f, 1.35f), QuestArt.Wood * 0.7f, new Vector3(0, 0, x * -35f));
            }
            QuestArt.Words(home, "GOOD BOY", new Vector3(0, 0.775f, 1.131f), 0.052f, 0.33f, new Color(0.12f, 0.07f, 0.04f));
            QuestArt.Solid(home, new Vector3(0, 0.55f, 0.6f), new Vector3(1f, 1.1f, 1.2f)); _eyes = QuestArt.Lamp(home, new Vector3(0, 0.4f, 0.95f), new Color(0.75f, 0.85f, 1f), 0f, 1.8f); _eyes.enabled = false;
            _bowlHere = QuestArt.Pivot(home, "Bowl here", new Vector3(0.5f, 0, 1.45f)); if (!QuestArt.Model("Bowl", _bowlHere)) DrawBowl(_bowlHere); _bowlHere.gameObject.SetActive(false);
            _collarHere = QuestArt.Pivot(home, "Collar here", new Vector3(-0.38f, 0.75f, 1.24f)); if (!QuestArt.Model("Collar", _collarHere)) DrawCollar(_collarHere); _collarHere.gameObject.SetActive(false);
            KennelSpot = QuestSpot.On(home, "Kennel", new Vector3(0, 0.6f, 1.45f), new Vector3(1.5f, 1.3f, 1f), Says, Use);
        }
        /// <summary>Only the thing goes into the pocket; what it lay on stays.</summary>
        static void Gone(Transform t) { foreach (Transform c in t) if (c.name is not ("Board" or "Rail" or "Leg" or "Solid")) c.gameObject.SetActive(false); }
        static void DrawCollar(Transform t) { QuestArt.Block(t, "Ring", PrimitiveType.Cylinder, new Vector3(0, 0.02f, 0.08f), new Vector3(0.15f, 0.018f, 0.15f), new Color(0.35f, 0.07f, 0.05f)); QuestArt.Block(t, "Tag", PrimitiveType.Cylinder, new Vector3(0, 0.02f, 0.165f), new Vector3(0.035f, 0.003f, 0.035f), QuestArt.Brass, new Vector3(80, 0, 0)); }
        static void DrawBowl(Transform t) => QuestArt.Block(t, "Bowl", PrimitiveType.Cylinder, new Vector3(0, 0.04f, 0.13f), new Vector3(0.26f, 0.04f, 0.26f), new Color(0.7f, 0.72f, 0.7f));

        string Says() => Boy ? null : Found ? Mode.Round >= _again ? "Call him" : "He is asleep" : Bowl && !_set ? "Set the bowl down" : Collar && !_hung ? "Hang up the collar" : _set || _hung ? "Something of his is still missing" : "He will not come out";
        void Use()
        {
            if (Found) { if (Mode.Round >= _again) Come(); else Services.Audio.Play2D(Cues.UiDeny); return; }
            if (Bowl && !_set) { _set = true; _bowlHere.gameObject.SetActive(true); Play("bowl_down", _bowlHere.position); } else if (Collar && !_hung) { _hung = true; _collarHere.gameObject.SetActive(true); Play("collar", _collarHere.position); }
            if (_set && _hung) { Found = true; Pay(); Come(); return; }
            // What he misses can be seen there: a nail and a ring in the snow.
            Play("boy_whine", Kennel.Point(0, 0.4f, 0.8f)); if (!_set && !_hung) S.Say("HE WILL NOT COME OUT", "A nail without a collar, a ring in the snow without a bowl"); else if (_set && !Collar) S.Say("HE SNIFFS AT HIS BOWL", "The nail for his collar is still empty"); else if (_hung && !Bowl) S.Say("HE SNIFFS AT HIS COLLAR", "His bowl is still missing");
        }
        void Come() { _leaves = Mode.Round + Stays; S.Say("GOOD BOY", "He runs with you for five rounds", 0f, AnnounceKind.Good); Play("boy_come", Kennel.Point(0, 0.4f, 0.8f)); Boy = GoodBoy.Make(Mode, Kennel.Point(0, 0, 1.8f), Kennel.Turn, () => { Boy = null; _again = Mode.Round + Sleeps; Play("boy_sleep", Kennel.Point(0, 0.4f, 0.8f)); }); }

        public override void NewRound() { if (!Boy) return; if (Mode.Round < _leaves) Boy.NewRound(); else if (!Boy.Leaving) { Boy.GoHome(); S.Say("GOOD BOY IS TIRED", "He trots home to his kennel"); } }
        public override void Tick(float dt, float now)
        {
            // Somebody is in there: two pale eyes, and he whines when one passes.
            var near = !Boy && (!Found || Mode.Round >= _again) && FromHero(Kennel.At) < 9f; if (_eyes.enabled != near) _eyes.enabled = near; if (!near) return;
            _eyes.intensity = 0.35f + 0.25f * Mathf.PerlinNoise(now, 5f); if (now < _whine) return; _whine = now + Random.Range(7f, 14f); Play("boy_whine", Kennel.Point(0, 0.4f, 0.8f), 0.7f);
        }
        public override void Solve() { Collar = Bowl = true; for (var i = 0; i < 3 && !Found; i++) Use(); }
    }
}
