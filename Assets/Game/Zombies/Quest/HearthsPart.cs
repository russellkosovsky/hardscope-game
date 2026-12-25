using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// 2. The flame of the lantern has the colour of the room it wants: the red, the green, the blue or the gold one. Where it is held to the right hearth, the fire answers and the flame takes the next colour. A wrong hearth drinks a third of it.
    /// Out of the last hearth steps the Butler, and where he falls lies the silver key. From then on the lantern hangs at the belt.
    /// </summary>
    public sealed class HearthsPart : SecretPart
    {
        public override SecretStep Step => SecretStep.Hearths;
        const float WrongCosts = 0.34f; static readonly string[] Ids = { "hearth_red", "hearth_green", "hearth_blue", "hearth_gold" };
        public sealed class Hearth { public QuestMark At; public QuestFire Fire; public bool Lit; public QuestSpot Spot; }
        public readonly Hearth[] All = new Hearth[4]; int _n; float _burnt; bool _placed, _told; QuestBoss _butler; float _callAt; int _calls; public QuestPickup Key { get; private set; }
        /// <summary>The room the flame asks for, 0 to 3, or -1.</summary>
        public int Wanted => _n < 4 ? Plan.Hearths[_n] : -1; public int LitCount => _n;

        public override void Build()
        {
            for (var i = 0; i < 4; i++)
            {
                var h = All[i] = new Hearth { At = S.Mark(Ids[i], i == 0 ? "portrait" : Ids[0], 5f) }; var t = S.Put(h.At, Ids[i]); var wide = h.At.Real ? Mathf.Clamp(h.At.Size.x, 0.5f, 1.6f) : 1f;
                // param "open": the map has a real fireplace here. Without one (a grey map) it brings a plain one along.
                var open = h.At.Param == "open"; if (!open) { QuestArt.Block(t, "Lintel", PrimitiveType.Cube, new Vector3(0, 1.05f, 0.05f), new Vector3(1.6f, 0.2f, 0.4f), QuestArt.Stone); foreach (var x in new[] { -0.65f, 0.65f }) QuestArt.Block(t, "Jamb", PrimitiveType.Cube, new Vector3(x, 0.48f, 0.05f), new Vector3(0.28f, 0.96f, 0.4f), QuestArt.Rooms[i] * 0.5f); }
                h.Fire = QuestFire.Make(t, new Vector3(0, 0.12f, open ? -0.22f : 0.06f), 0.8f, 11, wide * 0.34f, QuestArt.Rooms[i], 2.4f, 8f); h.Fire.Light.transform.localPosition = new Vector3(0, 0.55f, 0.6f); var k = i;
                // A brass plate over the fire, as in every state room: nobody can see by its walls that the dining room is the gold one.
                QuestArt.Block(t, "Plate", PrimitiveType.Cube, new Vector3(0, 1.114f, 0.029f), new Vector3(0.5f, 0.125f, 0.034f), new Color(0.62f, 0.47f, 0.2f)); QuestArt.Words(t, Plates[i], new Vector3(0, 1.114f, 0.048f), 0.062f, 0.48f, new Color(0.07f, 0.045f, 0.02f));
                h.Spot = QuestSpot.On(t, "Hearth", new Vector3(0, 0.75f, 0.25f), new Vector3(wide + 0.5f, 1.5f, 1.1f), () => Begun && !h.Lit && S.Lantern.At == QuestLantern.Place.Hand ? "Hold the flame to the wood" : null, () => Touch(k));
            }
        }

        public override void Begin() { S.Lantern.Hungry = true; S.Lantern.Colour = QuestArt.Rooms[Wanted]; _burnt = Time.time + 3f; }

        void Touch(int room)
        {
            var h = All[room]; var at = h.At.Point(0, 0.5f, 0f);
            if (room != Wanted) { S.Wrong(at); Services.Vfx.Dust(SurfaceType.Dirt, at, h.At.Out, 2f); S.Say("THE WOOD STAYS COLD", $"The flame is {Names[Wanted]}, this room is {Names[room]}"); S.Lantern.Lose(WrongCosts); return; }
            Light(h); S.Right(at); Play("hearth_light", at); if (_n >= 4) { _callAt = Time.time + 2.2f; Services.Vfx.Shake(at, 0.5f, 14f); S.Say("THE LAST FIRE BURNS", "Somebody steps out of it", 0.4f, AnnounceKind.Bad); return; }
            S.Lantern.Refresh(); S.Lantern.Colour = QuestArt.Rooms[Wanted]; S.Say("THE " + Names[room].ToUpperInvariant() + " FIRE BURNS", "The flame turns " + Names[Wanted]);
        }
        static readonly string[] Names = { "red", "green", "blue", "gold" }, Plates = { "The Red Room", "The Green Room", "The Blue Room", "The Gold Room" };
        /// <summary>The first time it is in his hand.</summary>
        void Told() { if (_told || S.Lantern.At != QuestLantern.Place.Hand) return; _told = true; S.Say("A LIVE EMBER", "Its flame is " + Names[Wanted] + ". It shrinks as you walk, and the dead feed it"); }
        void Light(Hearth h) { h.Lit = true; h.Fire.Set(1f); _n++; if (_n < 4) return; S.Lantern.ToBelt(); S.Lantern.Colour = QuestArt.Ember; }

        public override void Tick(float dt, float now)
        {
            if (!_placed && now > _burnt) { _placed = true; S.Lantern.IntoNiche(); }
            if (Done) return; if (_n < 4) Told();
            // The hearth that is meant answers before one has thought of trying it: its embers wake as soon as the flame is in the room.
            if (_n < 4) { for (var i = 0; i < 4; i++) { var h = All[i]; if (h.Lit) continue; var near = i == Wanted && S.Lantern.At == QuestLantern.Place.Hand ? Mathf.InverseLerp(9.5f, 2f, Vector3.Distance(S.Lantern.Flame, h.At.At)) : 0f; h.Fire.Size = near * 0.25f; } return; }
            if (Key || _callAt <= 0f || now < _callAt) return;
            if (_butler == null)
            {
                // Whoever has just lit it still stands on the very spot. He gets four seconds to step back and see him come out of the fire; after that he steps out beside him (ZmBosses.Apart).
                var last = All[Plan.Hearths[3]].At; if (now < _callAt + 4f && FromHero(last.Point(0, 0, 1.4f)) < 2.8f) return; _butler = QuestBoss.Call("butler", last.Point(0, 0, 1.4f), last.Turn); _callAt = now + 1f; if (_butler != null || QuestBoss.Busy || ++_calls < 20) return;
                Drop(last.Point(0, 0, 1.2f)); return;      // nobody comes: the key does not wait for him
            }
            if (_butler.Gone) { Drop(_butler.Fell); S.Say("THE BUTLER LEFT SOMETHING", "It shines where he fell", 1.6f); }
        }
        void Drop(Vector3 at)
        {
            // Beside the body, not in it.
            var aside = Vector3.ProjectOnPlane(Hero.transform.position - at, Vector3.up); at = QuestBoss.Reachable(Mode, at + (aside.sqrMagnitude > 0.5f ? aside.normalized : Vector3.forward) * 1.3f); Key = QuestPickup.Make("Key", Mode.WorldRoot, at, new Color(0.75f, 0.86f, 1f), "Take the silver key", t => { QuestArt.Block(t, "Bow", PrimitiveType.Cylinder, new Vector3(0, 0.09f, 0), new Vector3(0.09f, 0.008f, 0.09f), new Color(0.75f, 0.78f, 0.82f), new Vector3(90, 0, 0)); QuestArt.Block(t, "Stem", PrimitiveType.Cube, Vector3.zero, new Vector3(0.016f, 0.16f, 0.016f), new Color(0.75f, 0.78f, 0.82f)); QuestArt.Block(t, "Bit", PrimitiveType.Cube, new Vector3(0.025f, -0.06f, 0), new Vector3(0.045f, 0.04f, 0.01f), new Color(0.75f, 0.78f, 0.82f)); },
                () => { S.Key = true; Play("key", at); S.Say("A SILVER KEY", "A paper tag hangs from it: \"His desk, Oval Office\""); S.Finish(Step); });
        }

        public override QuestMark Next() => _n >= 4 ? Key ? new QuestMark { Id = "key", At = Key.transform.position, Turn = Quaternion.identity, Size = Vector3.one } : All[Plan.Hearths[3]].At : S.Lantern.At is QuestLantern.Place.Niche or QuestLantern.Place.Hidden ? S.Portrait.Place : All[Wanted].At;
        public override void Close() => _butler?.Forget();
        public override void Solve() { foreach (var i in Plan.Hearths) if (!All[i].Lit) Light(All[i]); _placed = true; S.Lantern.ToBelt(); S.Lantern.Colour = QuestArt.Ember; S.Key = true; S.Finish(Step); }
    }
}
