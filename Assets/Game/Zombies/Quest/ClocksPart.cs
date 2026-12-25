using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// 1. Four tall clocks stand still, each at another time. A charred watch under glass and a half burnt letter tell of the moment the house stopped. Whoever turns the hands and lets go hears at once whether the clock takes it: it ticks, or it sighs.
    /// All four strike together, the portrait burns, and behind it stands the lantern.
    /// </summary>
    public sealed class ClocksPart : SecretPart
    {
        public override SecretStep Step => SecretStep.Clocks;
        /// <summary>One turn of the hand, seconds; and how long nobody touches them until the clock answers.</summary>
        public const float Turn = 0.16f, Answers = 0.8f; const int Price = 10;
        public sealed class Clock { public QuestMark At; public Transform Body, Hour, Minute, Pendulum; public int Shows; public float Hand, Touched = -9f, Swing; public bool Right, Asked, Met; public IAudioLoop Tick; public QuestSpot Spot; public Light Glow; }
        public readonly Clock[] All = new Clock[4]; static readonly string[] Ids = { "clock_hall", "clock_blue", "clock_dining", "clock_east" };
        QuestMark _watch; Light _ember; float _glint, _flare; int _going; public QuestPaper Letter { get; private set; }

        public override void Build()
        {
            for (var i = 0; i < 4; i++) { var c = All[i] = new Clock { At = S.Mark(Ids[i], i == 0 ? null : Ids[0], 4f), Shows = Plan.Stopped[i] }; c.Hand = c.Shows; Make(c); }
            _watch = S.Mark("watch", Ids[0]); var w = S.Put(_watch, "watch"); var m = QuestArt.Model("Watch", w); var hour = QuestArt.Part(m, "Hour"); var minute = QuestArt.Part(m, "Minute");
            if (!hour)
            {
                QuestArt.Block(w, "Pillar", PrimitiveType.Cylinder, new Vector3(0, 0.55f, 0.2f), new Vector3(0.3f, 0.55f, 0.3f), QuestArt.Stone); var dial = QuestArt.Pivot(w, "Dial", new Vector3(0, 1.2f, 0.22f)); dial.localRotation = Quaternion.Euler(-50f, 0, 0); QuestArt.Block(dial, "Case", PrimitiveType.Cylinder, Vector3.back * 0.012f, new Vector3(0.19f, 0.01f, 0.19f), QuestArt.Brass, new Vector3(90, 0, 0)); QuestArt.Block(dial, "Face", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.165f, 0.004f, 0.165f), new Color(0.6f, 0.54f, 0.42f), new Vector3(90, 0, 0)); Face(dial, 0.083f, out hour, out minute);
            }
            Set(hour, minute, Plan.Moment); QuestArt.Solid(w, new Vector3(0, 0.6f, 0.2f), new Vector3(0.34f, 1.2f, 0.34f)); _ember = QuestArt.Lamp(w, new Vector3(0, 1.45f, 0.5f), QuestArt.Ember, 0.3f, 1.8f);
            QuestArt.Plate(w, "Found in the ashes, 1814", new Vector3(0, 0.98f, 0.375f), 0.024f, new Vector2(0.27f, 0.045f));
            var l = S.Mark("letter", Ids[1]); var on = S.Put(l, "letter"); var high = l.Real ? 0f : 0.85f; if (!l.Real) QuestArt.Block(on, "Table", PrimitiveType.Cube, new Vector3(0, 0.42f, 0.15f), new Vector3(0.6f, 0.84f, 0.4f), QuestArt.Wood);
            S.Rest(l, on);
            Letter = QuestPaper.Make("Letter", "letter", on, l.Point(0, high + 0.012f, 0.15f), l.Turn * Quaternion.Euler(-88f, 0, 0), new Vector2(0.21f, 0.28f), Write, Pencil);
        }

        /// <summary>Burnt along its right and lower edge. It gives the hour, and says that every clock in the house had one.</summary>
        void Write(Transform sheet)
        {
            QuestArt.Words(sheet, "The 24th of August, 1814", new Vector3(0.0f, 0.112f, 0.002f), 0.0125f, 0.17f, QuestArt.Ink, TextAlignmentOptions.Right).Written();
            QuestArt.Words(sheet, $"Dearest Anne,\nthey are in the house. I have stopped the great clocks one by one, that they should not strike for such guests. But I was not quick enough. When the fire reached the stairs they struck, all four together, and then no more.\n     It was {SecretPlan.Spoken(Plan.Moment)}.\nIf ever they go again, I pray it is from that", new Vector3(0, -0.005f, 0.002f), 0.0135f, 0.17f, QuestArt.Ink, TextAlignmentOptions.TopLeft).Written().Boxed(0.172f, 0.2f);
        }
        /// <summary>In pencil, three weeks old: somebody who was here on the last evening.</summary>
        static void Pencil(Transform sheet) => QuestArt.Words(sheet, "This lay behind the wall that they opened for the guests.\n\nIn that same minute every clock in the house stopped, and all at the hour of this letter.\n\nSomebody has been turning the hands since. It is none of us.", new Vector3(0.004f, 0.006f, 0.002f), 0.0148f, 0.165f, new Color(0.16f, 0.15f, 0.16f), TextAlignmentOptions.TopLeft).Boxed(0.165f, 0.215f);

        void Make(Clock c)
        {
            c.Body = S.Put(c.At, c.At.Id); var m = QuestArt.Model("Clock", c.Body); c.Hour = QuestArt.Part(m, "Hour"); c.Minute = QuestArt.Part(m, "Minute"); c.Pendulum = QuestArt.Part(m, "Pendulum");
            if (!c.Hour)
            {
                QuestArt.Block(c.Body, "Foot", PrimitiveType.Cube, new Vector3(0, 0.25f, 0.18f), new Vector3(0.52f, 0.5f, 0.34f), QuestArt.Wood); QuestArt.Block(c.Body, "Trunk", PrimitiveType.Cube, new Vector3(0, 0.95f, 0.16f), new Vector3(0.38f, 0.95f, 0.26f), QuestArt.Wood); QuestArt.Block(c.Body, "Hood", PrimitiveType.Cube, new Vector3(0, 1.75f, 0.18f), new Vector3(0.54f, 0.66f, 0.32f), QuestArt.Wood); QuestArt.Block(c.Body, "Top", PrimitiveType.Cube, new Vector3(0, 2.12f, 0.18f), new Vector3(0.6f, 0.08f, 0.36f), QuestArt.Brass);
                var dial = QuestArt.Pivot(c.Body, "Dial", new Vector3(0, 1.75f, 0.345f)); QuestArt.Block(dial, "Face", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.44f, 0.005f, 0.44f), new Color(0.72f, 0.66f, 0.52f), new Vector3(90, 0, 0)); Face(dial, 0.22f, out c.Hour, out c.Minute);
                c.Pendulum = QuestArt.Pivot(c.Body, "Pendulum", new Vector3(0, 1.35f, 0.31f)); QuestArt.Block(c.Pendulum, "Rod", PrimitiveType.Cube, new Vector3(0, -0.3f, 0), new Vector3(0.012f, 0.6f, 0.01f), QuestArt.Brass); QuestArt.Block(c.Pendulum, "Bob", PrimitiveType.Cylinder, new Vector3(0, -0.6f, 0), new Vector3(0.15f, 0.01f, 0.15f), QuestArt.Brass, new Vector3(90, 0, 0));
            }
            QuestArt.Solid(c.Body, new Vector3(0, 1.1f, 0.18f), new Vector3(0.56f, 2.2f, 0.36f)); c.Glow = QuestArt.Lamp(c.Body, new Vector3(0, 1.8f, 0.75f), QuestArt.Gold, 0f, 3f); c.Glow.enabled = false; Set(c.Hour, c.Minute, c.Shows);
            c.Spot = QuestSpot.On(c.Body, "Hands", new Vector3(0, 1.45f, 0.35f), new Vector3(0.8f, 1.3f, 0.7f), () => c.Right || Done ? null : "Turn the hands", () => { c.Shows = SecretPlan.Wrap(c.Shows + 1); c.Touched = Time.time; c.Asked = true; Play("clock_turn", c.At.Point(0, 1.75f, 0.3f), 1f, 0.96f + 0.02f * (c.Shows % 5)); }, Turn, true);
        }
        /// <summary>Twelve strokes and two hands on a round face that looks along +Z.</summary>
        static void Face(Transform dial, float r, out Transform hour, out Transform minute)
        {
            for (var i = 0; i < 12; i++) { var a = i * 30f; var p = Quaternion.Euler(0, 0, a) * new Vector3(0, r * 0.84f, 0); QuestArt.Block(dial, "Stroke", PrimitiveType.Cube, new Vector3(p.x, p.y, 0.006f), new Vector3(r * (i % 3 == 0 ? 0.075f : 0.03f), r * (i % 3 == 0 ? 0.2f : 0.13f), 0.002f), QuestArt.Ink, new Vector3(0, 0, a)); }
            hour = QuestArt.Pivot(dial, "Hour", new Vector3(0, 0, 0.012f)); QuestArt.Block(hour, "Hand", PrimitiveType.Cube, new Vector3(0, r * 0.24f, 0), new Vector3(r * 0.09f, r * 0.55f, 0.003f), QuestArt.Ink); minute = QuestArt.Pivot(dial, "Minute", new Vector3(0, 0, 0.017f)); QuestArt.Block(minute, "Hand", PrimitiveType.Cube, new Vector3(0, r * 0.38f, 0), new Vector3(r * 0.045f, r * 0.84f, 0.003f), QuestArt.Ink);
        }
        /// <summary>Seen from +Z a hand that turns clockwise turns about +Z by a positive angle: Unity's Z looks away from him.</summary>
        static void Set(Transform hour, Transform minute, float quarter) { if (hour) hour.localRotation = Quaternion.Euler(0, 0, Clockwise * SecretPlan.HourHand(quarter)); if (minute) minute.localRotation = Quaternion.Euler(0, 0, Clockwise * SecretPlan.MinuteHand(quarter)); }
        const float Clockwise = 1f;

        public override void Tick(float dt, float now)
        {
            _glint = Mathf.PerlinNoise(now * 1.7f, 3f); _flare = Mathf.Max(0f, _flare - dt / 3f); _ember.intensity = Done ? 0.1f : (0.15f + 0.45f * _glint * _glint) * (Mode.Round < 3 ? 0.4f : 1f) + 2.6f * _flare; /* in the first two rounds it only glimmers: it is not the first thing one shall see */ var all = true;
            foreach (var c in All)
            {
                // Whoever comes near for the first time is greeted: one dull stroke, the pendulum stirs, the dial gets a little light. Then he knows that it is not only furniture.
                if (!c.Met && !Done && FromHero(c.At.At) < 5.5f) { c.Met = true; c.Swing = 1f; Play("clock_strike", c.At.Point(0, 1.8f, 0.3f), 0.7f, 0.8f); c.Glow.enabled = true; } if (c.Met && !c.Right) c.Glow.intensity = 0.35f + 0.5f * c.Swing;
                // The hands follow the finger, forwards only.
                var way = SecretPlan.Wrap(c.Shows - Mathf.FloorToInt(c.Hand)) - (c.Hand - Mathf.Floor(c.Hand)); if (way > 0.001f && way < 40f) { c.Hand += Mathf.Min(way, dt / Turn * Mathf.Max(1f, way)); if (c.Hand >= SecretPlan.Quarters) c.Hand -= SecretPlan.Quarters; Set(c.Hour, c.Minute, c.Hand); }
                if (c.Asked && now - c.Touched > Answers) { c.Asked = false; Answer(c); }
                if (c.Right || c.Swing > 0f) { if (!c.Right) c.Swing = Mathf.Max(0f, c.Swing - dt * 0.7f); else c.Swing = Mathf.MoveTowards(c.Swing, 1f, dt); if (c.Pendulum) c.Pendulum.localRotation = Quaternion.Euler(0, 0, 6f * c.Swing * Mathf.Sin(now * Mathf.PI)); }
                all &= c.Right;
            }
            if (all && !Done) Together();
        }

        void Answer(Clock c)
        {
            var dial = c.At.Point(0, 1.75f, 0.4f); if (c.Shows == Plan.Moment) { Take(c); S.Right(dial); _going++; if (_going < 4) S.Say("THE CLOCK GOES AGAIN", _going == 3 ? "One still stands" : (_going == 1 ? "Three" : "Two") + " still stand"); return; }
            // One dull swing, a breath of cold, ten points: no more.
            // Until the first is right the watch answers with it: it flares up and strikes, very small, so that one looks round for it.
            if (_going == 0) { _flare = 1f; S.StartCoroutine(Reply()); S.Once("THE CLOCK SIGHS", "In the Entrance Hall a burnt watch answers", 0.9f); }
            c.Swing = 0.7f; S.Wrong(dial); if (Mode.Points >= Price) Mode.Pay(Price, "Secret");
        }
        System.Collections.IEnumerator Reply() { yield return new WaitForSeconds(0.7f); Play("clock_strike", _watch.Point(0, 1.2f, 0.2f), 0.55f, 1.7f); }
        void Take(Clock c) { c.Right = true; c.Shows = Plan.Moment; c.Tick = Services.Audio.PlayLoop("quest/clock_tick", c.At.Point(0, 1.4f, 0.3f)); c.Glow.enabled = true; c.Glow.intensity = 1.6f; }

        void Together()
        {
            S.Finish(Step); S.Say("ALL FOUR STRIKE", "Something burns in the Cross Hall", 1.5f); Play2D("clocks_together"); foreach (var c in All) Play("clock_strike", c.At.Point(0, 1.8f, 0.3f)); S.Portrait.Burn();
        }
        public override void Close() { foreach (var c in All) c?.Tick?.Stop(0.1f); }
        /// <summary>First where the hour stands, then where it belongs, by turns.</summary>
        public override QuestMark Next() => _going == 0 && S.State.Stuck % 2 == 0 ? _watch : Nearest();
        public override void Nearby(System.Collections.Generic.List<QuestMark> to) { if (_going == 0) to.Add(_watch); foreach (var c in All) if (!c.Right) to.Add(c.At); }
        QuestMark Nearest() { QuestMark best = null; var d = 1e9f; foreach (var c in All) if (!c.Right && FromHero(c.At.At) < d) { d = FromHero(c.At.At); best = c.At; } return best; }
        public override void Solve() { foreach (var c in All) if (!c.Right) Take(c); }
    }
}
