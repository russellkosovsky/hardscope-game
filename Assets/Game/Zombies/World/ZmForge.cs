using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The Forge: takes the gun in your hands and gives it back better. Where the map asks for it (ZmShop.forgeAgainFrom) a second time as well: then it draws one of four effects, and draws another whenever it is paid to.</summary>
    public class ZmForge : ZmUsable
    {
        const int Cost = 5000; public const float WorkSeconds = 4f, WaitSeconds = 45f, DrawSeconds = 2f;
        enum Stage { Idle, Working, Ready }
        Stage _stage; WeaponDef _gun; ZmMachine _machine; Transform _shown; float _until, _rests; int _cost; string _buy, _again, _draw, _cold, _take; IAudioLoop _hum; Temper _temper;
        public bool Ready => _stage == Stage.Ready;
        /// <summary>The gun that lies in it.</summary>
        public WeaponDef Inside => _stage == Stage.Idle ? null : _gun;
        /// <summary>Whose gun it is; nobody else can take it.</summary>
        public ZmPerson Owner { get; private set; }

        public static ZmForge Create(MapMarker m) { var f = MakeAtWall<ZmForge>(m, "Forge"); f._cost = m.cost > 0 ? m.cost : Cost; f.Build(); return f; }

        void Build()
        {
            var shop = Mode.Numbers.shop; _buy = Priced("Forge this weapon", _cost); _again = Priced("Forge it again", shop.forgeAgain); _draw = Priced("Draw another effect", shop.drawAgain); _cold = $"The fire is not hot enough before round {shop.forgeAgainFrom}";
            UseArea(new Vector3(0, 1f, 1.4f), new Vector3(2.4f, 2f, 1.4f)); Solid(transform, new Vector3(0, 1f, 0.55f), new Vector3(2.2f, 2f, 1.05f));
            var body = ZmArt.Spawn("Forge", transform, new Vector3(2.2f, 1.1f, 1.05f), new Color(0.25f, 0.2f, 0.18f)); _machine = body.GetComponent<ZmMachine>(); if (!_machine) { body.transform.localPosition = new Vector3(0, 0, 0.55f); _machine = body.AddComponent<ZmMachine>(); }
            _machine.SetPowered(Mode.PowerOn, true); Mode.PowerChanged += OnPower; _shown = new GameObject("Gun").transform; _shown.SetParent(transform, false);
        }
        void OnDestroy() { if (Mode) Mode.PowerChanged -= OnPower; }
        void OnPower() => StartCoroutine(After(Current(transform.TransformPoint(0, 1.8f, 1.2f)), _machine.Catch));

        Vector3 Slot => _machine.slot ? _machine.slot.position : transform.TransformPoint(0, 1.25f, 0.6f);
        /// <summary>How often the gun in hand has been in here.</summary>
        static int StepIn(IPlayer hands) => !hands.CurrentUpgraded ? 0 : hands.CurrentWeapon.temper == Temper.None ? 1 : 2;
        bool Twice => Mode.Numbers.shop.forgeAgainFrom > 0;
        /// <summary>What it asks for the gun in hand now, 0: it will not take it.</summary>
        public int Price => PriceFor(Mode.Player);
        int PriceFor(IPlayer hands) { var w = hands.CurrentWeapon; var shop = Mode.Numbers.shop; return !w || w.weaponClass == WeaponClass.Melee ? 0 : StepIn(hands) switch { 0 => _cost, 1 => Twice && Mode.Round >= shop.forgeAgainFrom ? shop.forgeAgain : 0, _ => shop.drawAgain }; }

        public override string Prompt(Actor user)
        {
            if (_stage == Stage.Working || Time.time < _rests) return null;
            var who = Mode.Who(user); if (_stage == Stage.Ready) return who == Owner ? _take : null;
            if (!Mode.PowerOn) return Mode.NeedsPower;
            var hands = who.Player; var w = hands?.CurrentWeapon; if (!w || w.weaponClass == WeaponClass.Melee) return null;
            return StepIn(hands) switch { 0 => _buy, 1 => !Twice ? "This one cannot get any better" : PriceFor(hands) > 0 ? _again : _cold, _ => _draw };
        }

        public override void Interact(Actor user)
        {
            var who = Mode.Who(user); var hands = who.Player; if (hands == null) return; if (_stage == Stage.Ready) { if (who != Owner) return; Take(); _rests = Time.time + 0.7f; return; }
            // The key pressed twice must not put in, and pay for, the gun that is just leaving the hand.
            if (Time.time < _rests) return; var price = PriceFor(hands); if (_stage == Stage.Working || !Mode.PowerOn || price == 0) { who.Deny(); return; }
            var step = StepIn(hands); var w = hands.CurrentWeapon; if (!Mode.Pay(who, price, "Forge")) return; Owner = who;
            _temper = step == 0 ? Temper.None : ZmTempers.Draw(w.temper); _gun = Tempering.Forge(w, _temper); _take = "Take the " + Named; hands.RemoveCurrentWeapon(); Mode.Wire?.Thing(this, ZmStep.Working, who, _gun.id, step * 16 + (int)_temper); _step = step; StartCoroutine(Work(step));
        }
        int _step;
        internal override string Stands => _stage == Stage.Idle || !_gun ? "empty" : $"{_gun.id} of {Owner?.Id}";
        internal override void Retell(IZmWire w) { if (_stage != Stage.Idle && _gun) w.Thing(this, ZmStep.Working, Owner, _gun.id, _step * 16 + (int)_temper); }
        internal override void Heard(ZmStep step, ZmPerson who, string detail, int number)
        {
            StopAllCoroutines(); _hum?.Stop(0.2f); if (step != ZmStep.Working) { if (_stage != Stage.Idle) Clear(); _rests = Time.time + 0.7f; return; }
            var gun = WeaponCatalog.Get(detail); if (!gun || who == null) return; Owner = who; _temper = (Temper)(number % 16); _gun = Tempering.Forge(gun, _temper); _take = "Take the " + Named; StartCoroutine(Work(number / 16));
        }
        string Named => string.IsNullOrEmpty(_gun.forgeName) ? _gun.displayName : _gun.forgeName;

        IEnumerator Work(int step)
        {
            _stage = Stage.Working; Show(step > 0, step > 1 ? Before : Temper.None); var start = Slot + transform.forward * 0.55f; if (step < 2) Services.Audio.PlayAt(step == 0 ? Cues.ZmForge : WhCues.ForgeAgain, Slot); _hum = Services.Audio.PlayLoop(Cues.ZmPowerHum, Slot);
            // In: the gun is drawn onto the bed. The press comes down on it three times. Out: it lifts, still glowing.
            for (var t = 0f; t < 0.6f; t += Time.deltaTime) { _shown.position = Vector3.Lerp(start, Slot, Mathf.SmoothStep(0, 1, t / 0.6f)); yield return null; }
            _shown.position = Slot; if (step < 2) yield return Press(); if (step > 0) yield return Draw();
            _stage = Stage.Ready; _until = Time.time + Mode.Numbers.shop.forgeWaits; _hum?.Stop(0.5f); Services.Audio.PlayAt(Cues.ZmForgeReady, Slot); GameEvents.RaiseMoment(WorldMoment.ForgeReady, Slot);
            while (_stage == Stage.Ready && Time.time < _until) { var left = _until - Time.time; _shown.position = Slot + Vector3.up * (0.16f + Mathf.Sin(Time.time * 1.8f) * 0.02f - 0.25f * Mathf.Clamp01(1f - left / 6f)); yield return null; }
            if (_stage == Stage.Ready) Clear(); // left too long: the Forge keeps it
        }

        IEnumerator Press()
        {
            Services.Vfx.Play("zm/forge", Slot + transform.forward * 0.35f, transform.rotation); var beats = new[] { 1.3f, 2.2f, 3.1f }; var beat = 0; var home = _machine.mover ? _machine.mover.localPosition : Vector3.zero;
            for (var t = 0.6f; t < WorkSeconds; t += Time.deltaTime)
            {
                if (beat < 3 && t >= beats[beat]) { beat++; Services.Vfx.Shake(Slot, 0.35f, 9f); Services.Vfx.Dust(SurfaceType.Metal, Slot, Vector3.up, 1.6f); if (beat == 3) Show(true); }
                if (_machine.mover) { var down = 0f; foreach (var b in beats) down = Mathf.Max(down, 1f - Mathf.Clamp01(Mathf.Abs(t - b) / (t < b ? 0.14f : 0.45f))); _machine.mover.localPosition = home + Vector3.down * (0.32f * down * down); }
                yield return null;
            }
            if (_machine.mover) _machine.mover.localPosition = home;
        }

        /// <summary>The four colours run over the steel, slower and slower, and one stays.</summary>
        IEnumerator Draw()
        {
            Services.Audio.PlayAt(WhCues.ForgeDraw, Slot); const int beats = 10; var from = Time.time;
            for (var i = 0; i < beats; i++)
            {
                var left = beats - 1 - i; Show(true, (Temper)(1 + ((int)_temper - 1 + left * 3) % 4)); if (left == 0) { Services.Vfx.Play("zm/arc_hit", Slot, Quaternion.identity); break; }
                var at = from + DrawSeconds * 0.95f * Mathf.Pow((i + 1f) / (beats - 1), 1.7f); while (Time.time < at) yield return null;
            }
            while (Time.time < from + DrawSeconds) yield return null;
        }

        void Take()
        {
            var g = _gun; var t = _temper; var name = Named; var who = Owner; Clear(); who.Forged.Add(g.id); if (t != Temper.None) who.Tempered[g.id] = t; else who.Tempered.Remove(g.id); who.Player?.GiveWeapon(g, true); who.Tell(name.ToUpperInvariant(), t == Temper.None ? "Forged" : Tempering.Line(t), AnnounceKind.Good);
        }
        Temper Before => Owner.Tempered.TryGetValue(_gun.id, out var t) ? t : Temper.None;
        void Clear() { if (_stage != Stage.Idle) Mode.Wire?.Thing(this, ZmStep.Shut, null); _stage = Stage.Idle; _gun = null; foreach (Transform c in _shown) Destroy(c.gameObject); }
        void Show(bool forged, Temper temper = Temper.None) { foreach (Transform c in _shown) Destroy(c.gameObject); ZmGun.Show(_gun, _shown, forged, temper); }
    }
}
