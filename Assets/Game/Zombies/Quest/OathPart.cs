using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// 6. In the walled-in room it is still the night of the fire. The lantern goes on the stone; the four fires round it must burn while the dead try to put them out. The twelve marks on the stone light up one after the other: that is the clock. It runs as fast as fires burn.
    /// At half time the Gardener breaks in. All four out, the hero down or gone: it can be tried again next round.
    /// </summary>
    public sealed class OathPart : SecretPart
    {
        public override SecretStep Step => SecretStep.Oath;
        public const float Seconds = 90f; const int Marks = 12, Lured = 3; const float Leave = 15f, LeaveFor = 14f, Warns = 4f;
        QuestMark _stone; Transform _body; Vector3 _rest; public readonly QuestBrazier[] Fires = new QuestBrazier[4]; readonly Renderer[] _marks = new Renderer[Marks]; Light _glow; public QuestSpot Spot { get; private set; } public QuestMark Stone => _stone; public QuestPaper News { get; private set; }
        public bool Running { get; private set; } public float Sworn { get; private set; } public int Tries { get; private set; } int _shown, _notBefore, _turn; bool _gardened; float _away, _callAt; QuestBoss _gardener; IAudioLoop _burn; QuestDoor _exit;
        string Zone => string.IsNullOrEmpty(_stone.Zone) ? "vault" : _stone.Zone;

        public override void Build()
        {
            _stone = S.Mark("oathstone", "ashdoor", 5f); _body = S.Put(_stone, "oathstone"); var m = QuestArt.Model("Oathstone", _body); var rest = QuestArt.Part(m, "Rest"); if (!m) { QuestArt.Block(_body, "Step", PrimitiveType.Cylinder, new Vector3(0, 0.08f, 0), new Vector3(1.9f, 0.08f, 1.9f), QuestArt.Stone * 0.7f); QuestArt.Block(_body, "Stone", PrimitiveType.Cylinder, new Vector3(0, 0.55f, 0), new Vector3(1.05f, 0.45f, 1.05f), QuestArt.Stone); }
            _rest = rest ? _body.InverseTransformPoint(rest.position) : new Vector3(0, 1f, 0); var ring = QuestArt.Part(m, "Ring"); var high = ring ? _body.InverseTransformPoint(ring.position).y : _rest.y + 0.012f; var r = ring && ring.localScale.x > 0.1f && ring.localScale.x < 0.9f ? ring.localScale.x : 0.42f;
            for (var i = 0; i < Marks; i++) { var a = i * 30f; var p = Quaternion.Euler(0, a, 0) * new Vector3(0, 0, r); _marks[i] = QuestArt.Block(_body, "Mark" + i, PrimitiveType.Cube, new Vector3(p.x, high, p.z), new Vector3(0.045f, 0.012f, 0.1f), new Color(0.1f, 0.08f, 0.07f), new Vector3(0, a, 0)).GetComponent<Renderer>(); }
            // On all four sides: nobody has to find the right one.
            for (var i = 0; i < 4; i++) { var side = QuestArt.Pivot(_body, "Side", Vector3.zero); side.localRotation = Quaternion.Euler(0, i * 90f, 0); QuestArt.Words(side, "WHILE FOUR\nFIRES BURN\nTHIS HOUSE\nIS KEPT", new Vector3(0, 0.545f, 0.522f), 0.072f, 0.6f, new Color(0.85f, 0.6f, 0.3f)); }
            QuestArt.Solid(_body, new Vector3(0, 0.5f, 0), new Vector3(1f, 1f, 1f)); _glow = QuestArt.Lamp(_body, _rest + Vector3.up * 0.5f, QuestArt.Ember, 0f, 6f); _glow.enabled = false;
            for (var i = 0; i < 4; i++) { var k = "brazier_" + (i + 1); Fires[i] = QuestBrazier.Make(S, S.Has(k) ? S.Mark(k) : Round(i, k), () => S.State.Progress()); }
            Spot = QuestSpot.On(_body, "Stone", new Vector3(0, 0.9f, 0), new Vector3(1.9f, 1.5f, 1.9f), () => !Begun || Done || Running || S.Lantern.At != QuestLantern.Place.Belt ? null : Mode.Round < _notBefore ? "The stone is cold" : "Set the lantern down", Swear);
            var n = S.Mark("newspaper", "oathstone", 3f); var on = S.Put(n, "newspaper"); var top = 0f; if (!n.Real) { top = 0.7f; QuestArt.Block(on, "Box", PrimitiveType.Cube, new Vector3(0, 0.35f, 0.15f), new Vector3(0.6f, 0.7f, 0.45f), QuestArt.Wood); } News = QuestPaper.Make("Newspaper", "newspaper", on, n.Point(0, top + 0.012f, 0.17f), n.Turn * Quaternion.Euler(-88f, 0, 0), new Vector2(0.3f, 0.4f), Print, null);
            S.Rest(n, on, 0f); Mode.Undead.LureStruck += Blow; if (S.Has("oathexit")) _exit = S.Stair;
        }
        QuestMark Round(int i, string id) { var at = _stone.At + Quaternion.Euler(0, 45f + 90f * i, 0) * _stone.Out * 4f; if (NavMesh.Raycast(_stone.Point(0, 0, 1.2f), at, out var h, NavMesh.AllAreas) && h.hit) at = Vector3.Lerp(_stone.At, h.position, 0.85f); if (NavMesh.SamplePosition(at, out var f, 1.5f, NavMesh.AllAreas)) at = f.position; return new QuestMark { Id = id, At = at, Turn = _stone.Turn, Size = Vector3.one, Zone = _stone.Zone }; }

        /// <summary>What fire fears stands in the last column.</summary>
        static void Print(Transform t)
        {
            var ink = QuestArt.Ink; void Line(string words, float y, float size) => QuestArt.Words(t, words, new Vector3(0, y, 0.002f), size, 0.4f, ink); Line("THE EVENING LANTERN", 0.168f, 0.0215f); Line("Friday, August 26, 1814", 0.147f, 0.0105f); Line("THE GREAT HOUSE BURNT", 0.121f, 0.0205f); Line("The General lost in his own fire", 0.099f, 0.0125f);
            void Column(string words, float x) => QuestArt.Words(t, words, new Vector3(x, -0.05f, 0.002f), 0.0142f, 0.13f, ink, TMPro.TextAlignmentOptions.TopLeft).Boxed(0.134f, 0.27f);
            Column("He that gave the word to burn it was seen to go back in, and did not come out. Those who followed him swear that he walks there yet, in a coat of flame, and that no ball will bite on him.", 0.0725f);
            Column("At evening came a storm such as none here remember. The rain put out in one hour what a thousand men could not.\n   An old gardener says: the fire hissed at the fountain, and drew back from it like a dog.", -0.0725f);
        }

        public override void Begin() { _glow.enabled = true; _glow.intensity = 0.8f; }

        void Swear()
        {
            if (Running || Mode.Round < _notBefore) { Services.Audio.Play2D(Cues.UiDeny); return; }
            Tries++; Running = true; QuestBoss.Quiet = Mode.Events.Hold = true; Sworn = 0f; _shown = 0; _away = 0f; _gardened = false; _callAt = Time.time + 3f; S.State.Progress(); S.Lantern.OnStone(_body.TransformPoint(_rest), _stone.Turn); Play("oath_begin", _stone.Point(0, 1.2f, 0)); S.Say("FOUR FIRES BURN", "The dead come to put them out", 1f); _burn = Services.Audio.PlayLoop("quest/brazier_burn", _stone.Point(0, 1f, 0)); foreach (var f in Fires) f.Light(); Shine();
        }
        void Blow(ZombieActor z, Transform at) { if (Running) foreach (var f in Fires) if (f.transform == at) f.Struck(); }

        void Shine() { for (var i = 0; i < Marks; i++) { var on = i < _shown; QuestArt.Glow(_marks[i], on ? QuestArt.Ember * 5f : Color.black, on ? QuestArt.Ember : null); } }

        public override void Tick(float dt, float now)
        {
            if (Done || !Running) { _glow.intensity = Done ? 1.2f : 0.7f + 0.3f * Mathf.Sin(now * 1.5f); return; }
            var burning = 0; foreach (var f in Fires) if (f.Burns) burning++;
            if (burning == 0) { Fail("All four fires are out."); return; } var gone = _away; _away = FromHero(_stone.At) > Leave ? _away + dt : 0f; if (gone < Warns && _away >= Warns) S.Say("THE FOUR FIRES SINK", "Nobody stands by the stone", 0f, AnnounceKind.Bad); if (_away > LeaveFor) { Fail("Nobody stood by the stone."); return; }
            if (burning < 4) S.Once("A FIRE HAS GONE OUT", "The marks on the stone light up more slowly");
            Sworn += dt * burning / 4f; var n = Mathf.Min(Marks, (int)(Sworn / Seconds * Marks)); if (n != _shown) { _shown = n; Shine(); Play("clock_strike", _stone.Point(0, 1.1f, 0), 0.6f, 0.9f + 0.03f * n); } _glow.intensity = 1f + 2.5f * Sworn / Seconds;
            if (!_gardened && Sworn > Seconds * 0.5f) { _gardened = true; BreakIn(); }
            if (now >= _callAt) Send(now); if (Sworn >= Seconds) Kept();
        }
        /// <summary>He comes through the wall that is no longer there. Whoever has killed him once does not have to do it again at the next try.</summary>
        void BreakIn()
        {
            if (_gardener is { Slain: true } or { Gone: false } || QuestBoss.Busy) return; Services.Vfx.Shake(_stone.At, 0.7f, 20f); var door = S.Mark("ashdoor"); var at = door.Real ? door.Point(0, 0, -1.8f) : _stone.Point(0, 0, 6f); at = NavMesh.SamplePosition(at, out var h, 2f, NavMesh.AllAreas) ? h.position : _stone.Point(0, 0, 4f); var to = _stone.At - at; to.y = 0f; _gardener = QuestBoss.Call("gardener", at, Quaternion.LookRotation(to));
        }

        /// <summary>Two for the fires, then one for the hero, never more than three at the fires at once.</summary>
        void Send(float now)
        {
            _callAt = now + (_gardener is { Gone: false } ? 7f : 4.2f); var at = 0; foreach (var z in Mode.Undead.Alive) if (z.Lure) at++;
            var want = at < Lured ? Target() : null; if (_turn++ % 3 == 2) want = null; if (Mode.Undead.Alive.Count < 14) { QuestDead.Call(1, Zone, want); return; }
            if (want) foreach (var z in Mode.Undead.Alive) if (z.Kind == UndeadKind.Walker && !z.Lure && Vector3.Distance(z.transform.position, want.position) < 14f) { z.Lure = want; return; }
        }
        /// <summary>Rather not the fire he stands at.</summary>
        Transform Target() { QuestBrazier best = null; var far = 0f; foreach (var f in Fires) { if (!f.Burns) continue; var d = FromHero(f.At.At) * Random.Range(0.6f, 1f); if (d > far) { far = d; best = f; } } return best ? best.transform : null; }

        void End() { Running = false; QuestBoss.Quiet = Mode.Events.Hold = false; _burn?.Stop(1f); _burn = null; Mode.Undead.Unlure(); }
        /// <summary>Why it was broken off the last time.</summary>
        public string Why { get; private set; }
        void Fail(string why)
        {
            Why = why; End(); foreach (var f in Fires) f.Rest(false); S.Lantern.ToBelt(); _shown = 0; Shine(); _notBefore = Mode.Round + 1; Play("oath_failed", _stone.Point(0, 1f, 0)); Play2D("sigh"); S.Say("THE OATH IS BROKEN", why + " The stone is cold until the next round", 0.6f, AnnounceKind.Bad); Mode.Gloom.Sink(0f, 0.8f, 0.4f, 0.6f, 2f);
        }
        /// <summary>The Gardener goes up with the others: outside somebody else is waiting.</summary>
        void Kept()
        {
            End(); _shown = Marks; Shine(); foreach (var f in Fires) f.Rest(true); QuestDead.Burn(_stone.Point(0, 1.2f, 0), 14f, 0.25f, null); _gardener?.Withdraw(); Play("oath_done", _stone.Point(0, 1f, 0)); if (_exit) _exit.Open(3f); S.Lantern.ToBelt(); S.Finish(Step); S.Say("THE OATH IS KEPT", _exit ? "A stair has opened. It smells of smoke" : "It smells of smoke", 1f, AnnounceKind.Good);
        }
        public override void HeroDown() { if (Running) Fail("Its keeper fell."); }
        public override void Close() { Running = false; _burn?.Stop(0.1f); if (Mode && Mode.Undead != null) Mode.Undead.LureStruck -= Blow; _gardener?.Forget(); }
        /// <summary>The stone; before that whatever still shuts the way to it.</summary>
        public override QuestMark Next() { if (S.Vault && !S.Vault.IsOpen) foreach (var l in S.Vault.Levers) if (l && !l.Thrown) return S.Mark(l.name[6..]); return _stone; }
        public override void Solve() { if (!Running) { S.Lantern.OnStone(_body.TransformPoint(_rest), _stone.Turn); foreach (var f in Fires) f.Light(); } Kept(); }
    }
}
