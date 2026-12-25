using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// 3. With the power the telephone in the Oval Office rings. In the receiver: static, then four bells, again and again. The switchboard in the East Wing has twelve sockets, each with a small picture and its own bell; the four lines go in in the order heard.
    /// In the situation room the same four pictures light up one after the other on the wall map, for whoever cannot tell bells apart.
    /// </summary>
    public sealed class CallPart : SecretPart
    {
        public override SecretStep Step => SecretStep.Call;
        /// <summary>Seconds between two bells on the line, the pause before they come again, how often one hears them; what a wrong line costs.</summary>
        public const float Beat = 1.15f, Pause = 1.9f; const int Rounds = 3; const float Shock = 12f, Dead = 2.2f, HangsUp = 4f;
        QuestMark _phone, _board, _map; Transform _phoneAt, _handset; Vector3 _handsetHome; Quaternion _handsetTurn; QuestSpot _pick; Renderer[] _mapLamps; Light _mapLight; IAudioLoop _ring, _static; float _ringAt, _ringEnd, _lineAt, _deadUntil; int _lineBeat = -1; Light _ringLight;
        public sealed class Socket { public Transform Hole, Plug; public Renderer Lamp, Plate; public Light Glow; public QuestSpot Spot; public bool In; }
        public readonly Socket[] Sockets = new Socket[SecretPlan.Sockets]; public int Right { get; private set; } public bool Heard { get; private set; } public bool Listening => _lineBeat >= 0; public bool Ringing => _ring != null; public QuestSpot PhoneSpot => _pick; public QuestMark Board => _board; public QuestMark Map => _map; public QuestMark Phone => _phone;
        public QuestPaper Card { get; private set; }

        public override void Build() { Telephone(); Switchboard(); WallMap(); }

        void Telephone()
        {
            _phone = S.Mark("phone", "desk", 3f); _phoneAt = S.Put(_phone, "phone"); var high = 0f; if (!_phone.Real) { high = 0.8f; QuestArt.Block(_phoneAt, "Table", PrimitiveType.Cube, new Vector3(0, 0.39f, 0.2f), new Vector3(0.7f, 0.78f, 0.5f), QuestArt.Wood); }
            var hold = QuestArt.Pivot(_phoneAt, "Hold", new Vector3(0, high, 0)); var m = QuestArt.Model("Phone", hold); _handset = QuestArt.Part(m, "Handset");
            if (!_handset) { QuestArt.Block(hold, "Body", PrimitiveType.Cube, new Vector3(0, 0.05f, 0.12f), new Vector3(0.17f, 0.1f, 0.16f), new Color(0.03f, 0.03f, 0.03f)); QuestArt.Block(hold, "Dial", PrimitiveType.Cylinder, new Vector3(0, 0.08f, 0.2f), new Vector3(0.09f, 0.01f, 0.09f), QuestArt.Brass, new Vector3(60, 0, 0)); _handset = QuestArt.Block(hold, "Handset", PrimitiveType.Capsule, new Vector3(0, 0.135f, 0.1f), new Vector3(0.05f, 0.11f, 0.05f), new Color(0.03f, 0.03f, 0.03f), new Vector3(0, 0, 90)); }
            _handsetHome = _handset.localPosition; _handsetTurn = _handset.localRotation; _ringLight = QuestArt.Lamp(hold, new Vector3(0, 0.3f, 0.3f), QuestArt.Gold, 0f, 2.5f); _ringLight.enabled = false;
            _pick = QuestSpot.On(_phoneAt, "Pick up", new Vector3(0, high + 0.12f, 0.12f), new Vector3(0.7f, 0.6f, 0.6f), () => Listening || !Begun || Done ? null : "Pick up", PickUp);
            // A printed card beside it, as in every office of the time: that is how one knows where lines are put through.
            Card = QuestPaper.Make("Card", "card", _phoneAt, _phone.Point(-0.27f, high + 0.008f, 0.14f), _phone.Turn * Quaternion.Euler(-88f, 0, 0), new Vector2(0.15f, 0.1f), t => { QuestArt.Words(t, "HOUSE EXCHANGE", new Vector3(0, 0.03f, 0.002f), 0.0135f, 0.14f, QuestArt.Ink); QuestArt.Words(t, "East Wing\nAn open line is made of four.\nThe operator goes by the bells.", new Vector3(0, -0.012f, 0.002f), 0.0088f, 0.14f, QuestArt.Ink); }, null, null, 0.24f);
        }

        void Switchboard()
        {
            _board = S.Mark("switchboard", "phone", 5f); var t = S.Put(_board, "switchboard"); var m = QuestArt.Model("Switchboard", t);
            if (!m) { QuestArt.Block(t, "Cabinet", PrimitiveType.Cube, new Vector3(0, 1f, 0.12f), new Vector3(1.5f, 2f, 0.24f), QuestArt.Wood); QuestArt.Block(t, "Shelf", PrimitiveType.Cube, new Vector3(0, 0.78f, 0.36f), new Vector3(1.5f, 0.05f, 0.28f), QuestArt.Wood); }
            for (var i = 0; i < Sockets.Length; i++)
            {
                var s = Sockets[i] = new Socket { Hole = QuestArt.Part(m, "Socket" + i) }; var at = new Vector3(0.45f - 0.3f * (i % 4), 1.65f - 0.3f * (i / 4), 0.245f); var made = !s.Hole; if (made) { s.Hole = QuestArt.Pivot(t, "Socket" + i, at + Vector3.down * 0.06f); QuestArt.Block(s.Hole, "Ring", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.045f, 0.006f, 0.045f), QuestArt.Brass, new Vector3(90, 0, 0)); }
                var hole = t.InverseTransformPoint(s.Hole.position); var plate = QuestArt.Part(m, "Plate" + i); var look = ZmArt.Material("QuestPlates"); if (plate) s.Plate = plate.GetComponent<Renderer>(); else s.Plate = QuestArt.Flat(t, "Plate" + i, hole + new Vector3(0, 0.105f, 0.004f), new Vector2(0.13f, 0.13f), look ? look : QuestArt.Paint(QuestArt.Paper));
                Picture(s.Plate, i, look, t, hole);
                var lamp = QuestArt.Part(m, "Lamp" + i); s.Lamp = lamp ? lamp.GetComponent<Renderer>() : QuestArt.Block(t, "Lamp" + i, PrimitiveType.Sphere, hole + new Vector3(-0.09f, 0.02f, 0.012f), Vector3.one * 0.022f, new Color(0.3f, 0.2f, 0.1f)).GetComponent<Renderer>();
                s.Plug = QuestArt.Pivot(s.Hole, "Plug", Vector3.zero); if (!QuestArt.Model("Cord", s.Plug)) { QuestArt.Block(s.Plug, "Pin", PrimitiveType.Cylinder, new Vector3(0, 0, 0.035f), new Vector3(0.026f, 0.035f, 0.026f), new Color(0.35f, 0.05f, 0.04f), new Vector3(90, 0, 0)); QuestArt.Block(s.Plug, "Cord", PrimitiveType.Cylinder, new Vector3(0, -0.11f, 0.085f), new Vector3(0.012f, 0.12f, 0.012f), new Color(0.12f, 0.04f, 0.03f), new Vector3(18, 0, 0)); } s.Plug.gameObject.SetActive(false);
                s.Glow = QuestArt.Lamp(t, hole + new Vector3(0, 0.05f, 0.25f), QuestArt.Gold, 0f, 0.8f); s.Glow.enabled = false; var k = i;
                s.Spot = QuestSpot.On(t, "Socket" + i, hole + new Vector3(0, 0.05f, 0.03f), new Vector3(0.24f, 0.26f, 0.1f), () => Mode.PowerOn && !s.In && Right < SecretPlan.Lines && Time.time > _deadUntil ? "Plug the line in" : null, () => Touch(k));
            }
            QuestArt.Solid(t, new Vector3(0, 1f, 0.12f), new Vector3(1.5f, 2f, 0.24f));
            // The operator's headset beside it: whoever has heard the call once hears it here again and need not carry four bells through the whole house.
            if (!m) QuestArt.Block(t, "Headset", PrimitiveType.Sphere, new Vector3(-0.838f, 1.4f, 0.2f), new Vector3(0.05f, 0.14f, 0.16f), new Color(0.04f, 0.04f, 0.04f));
            Headset = QuestSpot.On(t, "Headset", new Vector3(-0.88f, 1.4f, 0.22f), new Vector3(0.3f, 0.36f, 0.34f), () => Heard && !Listening && !Done ? "Listen" : null, () => Listen(_board.Point(-0.838f, 1.4f, 0.25f)));
        }
        /// <summary>The twelve pictures lie on one sheet, four in a row, the first above on the left.</summary>
        public static void Picture(Renderer r, int i, Material look, Transform on, Vector3 at)
        {
            if (look) { r.sharedMaterial = look; var b = new MaterialPropertyBlock(); b.SetVector("_BaseMap_ST", new Vector4(0.25f, 1f / 3f, 0.25f * (i % 4), 1f - (i / 4 + 1) / 3f)); r.SetPropertyBlock(b); return; }
            QuestArt.Words(on, Names[i], at + new Vector3(0, 0.105f, 0.012f), 0.03f, 0.14f, QuestArt.Ink);
        }
        /// <summary>Also the names of their pictures while there are none.</summary>
        public static readonly string[] Names = { "church", "ship", "sleigh", "bicycle", "cow", "shop", "school", "clock", "fire", "hotel", "ring", "chimes" };

        void WallMap()
        {
            _map = S.Mark("wallmap", "phone", 7f); var t = S.Put(_map, "wallmap"); var mid = _map.Real ? 0f : 1.5f; if (!_map.Real) QuestArt.Block(t, "Map", PrimitiveType.Cube, new Vector3(0, mid, 0f), new Vector3(2.2f, 1.2f, 0.05f), new Color(0.05f, 0.08f, 0.09f)); var look = ZmArt.Material("QuestMapPictures"); _mapLamps = new Renderer[4];
            var span = _map.Real ? Mathf.Clamp(_map.Size.x, 1.2f, 3.6f) : 2.2f; for (var i = 0; i < 4; i++) { var at = new Vector3(span * (0.36f - 0.24f * i), mid + (i % 2 == 0 ? 0.14f : -0.12f), 0.04f); _mapLamps[i] = QuestArt.Flat(t, "Picture" + i, at, Vector2.one * span * 0.17f, look ? look : QuestArt.Paint(QuestArt.Paper)); Picture(_mapLamps[i], Plan.Call[i], look, _mapLamps[i].transform, new Vector3(0, -0.105f, 0)); _mapLamps[i].gameObject.SetActive(false); }
            _mapLight = QuestArt.Lamp(t, new Vector3(0, mid, 0.6f), QuestArt.Gold, 0f, 3f); _mapLight.enabled = false;
        }

        public override void Begin() { _ringAt = Time.time + 6f; S.StartCoroutine(After(9f, () => { if (!Heard && Mode.Phase == MatchPhase.Playing && FromHero(_phone.At) > 14f) S.Say("A TELEPHONE RINGS", "Somewhere in the West Wing"); })); }

        public QuestSpot Headset { get; private set; } Vector3 _ear;
        void Listen(Vector3 ear) { _ear = ear; Silence(); Play("phone_pick", ear); _static = Services.Audio.PlayLoop("quest/phone_static", ear); _lineBeat = 0; _lineAt = Time.time + 1.4f; }
        void PickUp()
        {
            if (!Heard) S.State.Progress(); Heard = true; S.Once("FOUR BELLS, OVER AND OVER", "The call comes through the switchboard in the East Wing", 5.5f); Listen(_phone.At + Vector3.up * 0.35f); _handset.localPosition = _handsetHome + _handset.parent.InverseTransformVector(_phone.Turn * new Vector3(0.05f, 0.3f, 0.12f)); _handset.localRotation = _handsetTurn * Quaternion.Euler(0, 0, 35f);
        }
        void HangUp() { _lineBeat = -1; _static?.Stop(0.1f); _static = null; Play("phone_down", _ear); _handset.localPosition = _handsetHome; _handset.localRotation = _handsetTurn; _ringAt = Time.time + 35f; }
        void Silence() { _ring?.Stop(0.05f); _ring = null; _ringLight.enabled = false; _handset.localRotation = _handsetTurn; }

        void Touch(int i)
        {
            var s = Sockets[i]; var at = s.Hole.position; Play("plug_in", at); Play("bell_" + i, at); s.Plug.gameObject.SetActive(true); Lamp(s, 1f, QuestArt.Gold);
            // Before anybody has heard the call the board is only a board: every line rings and falls out again.
            if (Heard && i == Plan.Call[Right]) { s.In = true; Right++; if (Right < SecretPlan.Lines) { S.State.Progress(); S.Say("THE LINE HOLDS", Right == 1 ? "One of four" : Right == 2 ? "Two of four" : "Three of four", 0.7f); S.StartCoroutine(After(0.7f, () => Play("right", at, 0.8f))); } else S.StartCoroutine(After(0.9f, Through)); return; }
            _deadUntil = Time.time + (Heard ? Dead : 1.1f); S.StartCoroutine(After(1f, () =>
            {
                s.Plug.gameObject.SetActive(false); Lamp(s, 0f, Color.black); Play("plug_out", at); if (!Heard) { S.Once("THE LINE FALLS OUT", "Nobody has called yet"); return; } S.Once("THE LINE FALLS OUT AGAIN", "It was not the bell that comes next");
                S.Wrong(at); Services.Vfx.Play("zm/arc_hit", at, _board.Turn, null, 0.4f); if (Mode.HeroUp && FromHero(at) < 3.2f) Hero.ApplyDamage(new DamageInfo { Amount = Mathf.Min(Shock, Hero.Health - 1f), Type = DamageType.Electric, Zone = HitZone.Arm, Point = at, Direction = _board.Out, Normal = -_board.Out });
            }));
        }
        static IEnumerator After(float seconds, System.Action then) { yield return new WaitForSeconds(seconds); then(); }
        void Lamp(Socket s, float on, Color c) { QuestArt.Glow(s.Lamp, c * (3f * on), on > 0f ? c : null); s.Glow.enabled = on > 0f; s.Glow.intensity = 0.7f * on; }

        void Through() { if (Done) return; Play("line_open", _board.Point(0, 1.3f, 0.4f)); Silence(); if (Listening) HangUp(); S.Finish(Step); S.Say("THE LINE IS OPEN", "Three pairs of stone eyes open in the house", 1.2f); }

        public override void Tick(float dt, float now)
        {
            if (Done) { if (_mapLight.enabled) { _mapLight.enabled = false; foreach (var r in _mapLamps) r.gameObject.SetActive(true); } return; }
            // It rings four times, waits, and rings again. Once somebody has listened it is more patient.
            if (_ring == null && !Listening && now >= _ringAt) { _ring = Services.Audio.PlayLoop("quest/phone_ring", _phone.At + Vector3.up * 0.2f); _ringEnd = now + 7.5f; _ringLight.enabled = true; }
            if (_ring != null) { var shake = Mathf.Sin(now * 90f) * (Mathf.Repeat(_ringEnd - now, 3f) > 1f ? 1f : 0f); _handset.localRotation = _handsetTurn * Quaternion.Euler(shake * 1.6f, 0, 0); _ringLight.intensity = shake != 0f ? 1.6f : 0.2f; if (now > _ringEnd) { Silence(); _ringAt = now + (Heard ? 30f : 8f); } }
            if (Listening)
            {
                if (FromHero(_ear) > HangsUp || HudState.DownedLeft > 0f) HangUp();
                else if (now >= _lineAt) { var n = _lineBeat % 5; if (n < 4) { Play("line_" + Plan.Call[n], _ear); _lineAt = now + Beat; } else _lineAt = now + Pause - Beat; if (++_lineBeat >= Rounds * 5) HangUp(); }
            }
            // The map goes on showing them by itself, one after the other, then a dark moment, so that the first is known.
            var t = Mathf.Repeat(now, 5f * 0.9f + 0.9f) / 0.9f; for (var i = 0; i < 4; i++) { var on = t >= i && t < i + 0.85f; if (_mapLamps[i].gameObject.activeSelf == on) continue; _mapLamps[i].gameObject.SetActive(on); if (on && FromHero(_map.At) < 9f) Play("map_lamp", _mapLamps[i].transform.position, 0.6f); }
            _mapLight.enabled = t < 3.85f; _mapLight.intensity = 0.9f;
        }
        public override void Close() { _ring?.Stop(0.05f); _static?.Stop(0.05f); }
        public override QuestMark Next() => Heard ? _board : _phone;
        public override void Nearby(System.Collections.Generic.List<QuestMark> to) { to.Add(Next()); if (Heard) to.Add(_map); }
        public override void Solve() { Heard = true; foreach (var i in Plan.Call) { var s = Sockets[i]; s.In = true; s.Plug.gameObject.SetActive(true); Lamp(s, 1f, QuestArt.Gold); } Right = 4; Through(); }
    }
}
