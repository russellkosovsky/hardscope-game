using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A tonic dispenser. Dark until the power is on (Second Wind keeps its own battery), then one bottle per customer.</summary>
    public class ZmPerkMachine : ZmUsable
    {
        public ZmPerks.Info Perk { get; private set; }
        public int Cost => CostFor(Mode.Me);
        int CostFor(ZmPerson who) => First(who) ? Mode.Numbers.firstSecondWind : _cost;
        /// <summary>Some maps give the first Second Wind for less.</summary>
        bool First(ZmPerson who) => Perk.Id == ZmPerks.SecondWind && who.Perks.SecondWindsSold == 0 && Mode.Numbers.firstSecondWind >= 0;
        int _cost; string _buy, _buyFirst; ZmMachine _machine; IAudioLoop _hum; float _nextJingle, _woke = -9f; bool _busy;
        bool Runs => Mode.PowerOn || Perk.Id == ZmPerks.SecondWind;
        bool SoldTo(ZmPerson who) => Perk.Id == ZmPerks.SecondWind && who.Perks.SecondWindsSold >= ZmPerks.SecondWindLimit;
        /// <summary>Nobody can buy here any more: its light goes out.</summary>
        bool SoldOut { get { foreach (var p in Mode.People) if (!SoldTo(p)) return false; return Mode.People.Count > 0; } }

        public static ZmPerkMachine Create(MapMarker m)
        {
            if (!ZmPerks.TryFind(string.IsNullOrEmpty(m.param) ? m.id : m.param, out var perk)) { Debug.LogWarning("[Zombies] unknown perk on marker " + m.name + ": " + m.param); return null; }
            var p = MakeAtWall<ZmPerkMachine>(m, "Perk " + perk.Id); p.Perk = perk; p._cost = ZombiesMode.Current.Numbers.shop.PriceOf(perk.Id, m.cost > 0 ? m.cost : perk.Cost); p.Build(); return p;
        }

        void Build()
        {
            _buy = Priced(Perk.Name, _cost) + ". " + Perk.Line; var first = Mode.Numbers.firstSecondWind; _buyFirst = (first == 0 ? Perk.Name + ", free" : Priced(Perk.Name, first)) + ". " + Perk.Line; UseArea(new Vector3(0, 1f, 0.95f), new Vector3(1.3f, 2f, 1.2f)); Solid(transform, new Vector3(0, 1.05f, 0.42f), new Vector3(0.95f, 2.1f, 0.78f));
            var body = ZmArt.Spawn("Perk_" + Perk.Id, transform, new Vector3(0.95f, 2.05f, 0.8f), Perk.Light * 0.5f); _machine = body.GetComponent<ZmMachine>(); if (!_machine) { body.transform.localPosition = new Vector3(0, 0, 0.42f); _machine = body.AddComponent<ZmMachine>(); }
            _machine.SetPowered(Runs, true); Mode.PowerChanged += OnPower; _nextJingle = Time.time + Random.Range(8f, 25f);
        }
        void OnDestroy() { if (Mode) Mode.PowerChanged -= OnPower; if (_machine) Bright(); }
        /// <summary>A moment after the lamps of its room the sign buzzes and catches, then the motor runs up. Second Wind has its own battery and never slept.</summary>
        void OnPower() { if (!_machine.Powered) StartCoroutine(After(Current(transform.TransformPoint(0, 1.9f, 1f)) + 0.5f, Wake)); }
        void Wake() { if (SoldOut) return; _woke = Time.time; _nextJingle = _woke + 2.4f; _machine.Catch(); var sign = transform.TransformPoint(0, 1.85f, 0.7f); Services.Audio.PlayAt(Cues.ZmNeon, sign); Services.Vfx.Play("zm/arc_hit", sign, transform.rotation, null, 0.35f); }

        public override string Prompt(Actor user) { var who = Mode.Who(user); return _busy || SoldTo(who) || who.Perks.Has(Perk.Id) ? null : Runs ? First(who) ? _buyFirst : _buy : Mode.NeedsPower; }
        public override void Interact(Actor user)
        {
            var who = Mode.Who(user); if (_busy || SoldTo(who) || who.Perks.Has(Perk.Id)) return;
            if (!Runs) { who.Deny(); return; }
            if (Mode.Pay(who, CostFor(who), Perk.Name)) { Mode.Wire?.Thing(this, ZmStep.Served, who); StartCoroutine(Serve(who)); }
        }
        internal override void Heard(ZmStep step, ZmPerson who, string detail, int number) { if (who != null && !_busy) StartCoroutine(Serve(who)); }

        // The model (Tools/zombies/build_art.py): bottles stand in a row on the upper shelf, 0.59 m from the wall, the shelf ends at 0.655. The one given out is the first to the right of the middle, seen from the front.
        const float ShelfHeight = 1.131f, Row = 0.59f, Edge = 0.052f, Drops = 0.27f;
        float Across() { var wide = Perk.Id switch { ZmPerks.Ironhide => 0.92f, ZmPerks.Quickhands => 0.86f, ZmPerks.HairTrigger => 0.94f, ZmPerks.SecondWind => 0.8f, ZmPerks.Fleetfoot => 0.88f, _ => 0.829f } - 0.34f; var n = Mathf.Max(2, (int)(wide / 0.098f + 0.01f)); var at = 0f; for (var i = 0; i < n; i++) { at = -wide / 2f + (i + 0.5f) * wide / n; if (at > 0.03f) break; } return -at; }
        /// <summary>Close enough to reach into the window, and looking at the machine.</summary>
        static bool InReach(Actor user, Vector3 neck) { var to = neck - user.EyePosition; return to.magnitude < 1.7f && Vector3.Dot(to.normalized, user.AimDirection) > 0.68f; }

        IEnumerator Serve(ZmPerson who)
        {
            _busy = true; var user = who.Actor; var body = _machine.transform; var shelf = new Vector3(Across(), ShelfHeight, Row); var from = body.TransformPoint(shelf + Vector3.up * 0.13f);
            var bottle = ZmBottle.Make(Perk, _machine.gameObject, user && InReach(user, from) ? shelf : null); bottle.Stand(Row); Services.Vfx.Play("zm/perk_buy", _machine.slot ? _machine.slot.position : from, transform.rotation); if (who.Player != null) who.Player.PlayDrink(bottle); else Destroy(bottle.gameObject);
            var t0 = Time.time; yield return new WaitForSeconds(Drink.Given); Services.Audio.PlayAt(Cues.ZmBottleOut, from); if (who.Mine) Haptics.Play(HapticKind.Land, 0.49f); StartCoroutine(Give(bottle)); yield return new WaitForSeconds(Drink.Empty - (Time.time - t0));
            while (!who.Up && !who.Out && Mode.People.Contains(who) && Mode.Phase == MatchPhase.Playing) yield return null; // knocked down mid-swallow: it works once they are back up, instead of being lost with the rest
            if (who.Up && !Online.Guest) who.Perks.Grant(Perk);
            _busy = false; if (SoldOut) _machine.SetPowered(false);
        }

        /// <summary>The window drops into the front, one bottle is pushed to the edge of the shelf and knocks against it; when it is gone the window comes up again.</summary>
        IEnumerator Give(ZmBottle bottle)
        {
            var dim = false; Transform pane = null; foreach (var r in _machine.GetComponentsInChildren<MeshRenderer>()) if (r.name == "Glass") pane = r.transform; var shut = pane ? pane.position : default; var t = 0f;
            while (t < 1.2f) { t += Time.deltaTime; if (!dim && t > 0.11f) { dim = true; foreach (var l in _machine.lamps) GunPicture.Dim[l] = 0.12f; } if (pane) pane.position = shut + Vector3.down * (Drops * Mathf.Clamp01(t / 0.07f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.85f) / 0.3f))); if (bottle && t < 0.6f) bottle.Push(t < 0.14f ? Mathf.Pow(t / 0.14f, 1.5f) : 1f - Mathf.Exp(-(t - 0.14f) * 16f) * Mathf.Abs(Mathf.Sin((t - 0.14f) * 32f)) * 0.22f, Edge); yield return null; }
            if (pane) pane.position = shut; yield return new WaitForSeconds(Drink.Length - t); Bright();
        }
        void Bright() { foreach (var l in _machine.lamps) if (l) GunPicture.Dim.Remove(l); }

        void Update()
        {
            var view = Local.View; var near = view && _machine.Powered && (view.transform.position - transform.position).sqrMagnitude < 144f;
            if (near && _hum == null) _hum = Services.Audio.PlayLoop(Cues.ZmPowerHum, transform.position + Vector3.up, null, 0.5f); else if (!near && _hum != null) { _hum.Stop(0.6f); _hum = null; }
            if (_hum != null && Time.time - _woke < 2.2f) { var up = Mathf.Clamp01((Time.time - _woke - 0.4f) / 1.6f); _hum.Set(Mathf.Lerp(0.3f, 1f, up) + Mathf.Sin(up * Mathf.PI), Mathf.Lerp(0.35f, 1f, up * (2f - up))); }
            if (!near || Time.time < _nextJingle) return;
            _nextJingle = Time.time + Random.Range(35f, 70f); Services.Audio.PlayAt(Cues.ZmPerkJingle, transform.position + Vector3.up * 1.6f, 0.8f);
        }
    }
}
