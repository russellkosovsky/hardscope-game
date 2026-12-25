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
        int Step => !Mode.Player.CurrentUpgraded ? 0 : Mode.Player.CurrentWeapon.temper == Temper.None ? 1 : 2;
        bool Twice => Mode.Numbers.shop.forgeAgainFrom > 0;
        /// <summary>What it asks for the gun in hand now, 0: it will not take it.</summary>
        public int Price { get { var w = Mode.Player.CurrentWeapon; var shop = Mode.Numbers.shop; return !w || w.weaponClass == WeaponClass.Melee ? 0 : Step switch { 0 => _cost, 1 => Twice && Mode.Round >= shop.forgeAgainFrom ? shop.forgeAgain : 0, _ => shop.drawAgain }; } }

        public override string Prompt(Actor user)
        {
            if (_stage == Stage.Working || Time.time < _rests) return null;
            if (_stage == Stage.Ready) return _take;
            if (!Mode.PowerOn) return Mode.NeedsPower;
            var w = Mode.Player.CurrentWeapon; if (!w || w.weaponClass == WeaponClass.Melee) return null;
            return Step switch { 0 => _buy, 1 => !Twice ? "This one cannot get any better" : Price > 0 ? _again : _cold, _ => _draw };
        }

        public override void Interact(Actor user)
        {
            if (_stage == Stage.Ready) { Take(); _rests = Time.time + 0.7f; return; }
            // The key pressed twice must not put in, and pay for, the gun that is just leaving the hand.
            if (Time.time < _rests) return; var price = Price; if (_stage == Stage.Working || !Mode.PowerOn || price == 0) { Services.Audio.Play2D(Cues.UiDeny); return; }
            var step = Step; var w = Mode.Player.CurrentWeapon; if (!Mode.Pay(price, "Forge")) return;
            _temper = step == 0 ? Temper.None : ZmTempers.Draw(w.temper); _gun = Tempering.Forge(w, _temper); _take = "Take the " + Named; Mode.Player.RemoveCurrentWeapon(); StartCoroutine(Work(step));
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
            var g = _gun; var t = _temper; var name = Named; Clear(); Mode.Forged.Add(g.id); if (t != Temper.None) Mode.Tempered[g.id] = t; else Mode.Tempered.Remove(g.id); Mode.Player.GiveWeapon(g, true); GameEvents.Announce(name.ToUpperInvariant(), t == Temper.None ? "Forged" : Tempering.Line(t), AnnounceKind.Good);
        }
        Temper Before => Mode.Tempered.TryGetValue(_gun.id, out var t) ? t : Temper.None;
        void Clear() { _stage = Stage.Idle; _gun = null; foreach (Transform c in _shown) Destroy(c.gameObject); }
        void Show(bool forged, Temper temper = Temper.None) { foreach (Transform c in _shown) Destroy(c.gameObject); ZmGun.Show(_gun, _shown, forged, temper); }
    }
}
