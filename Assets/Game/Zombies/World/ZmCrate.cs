using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>One spot for the mystery crate. When the crate is here: pay, the lid flies up, guns flicker past, one stays on offer for ten seconds.</summary>
    public class ZmCrate : ZmUsable
    {
        const float SpinSeconds = 2.6f, OfferSeconds = 10f;
        enum Stage { Shut, Spinning, Offering, Leaving }
        ZmCrates _system; Stage _stage; ZmMachine _crate; Transform _body, _shown; GameObject _pallet, _beam, _solid; WeaponDef _offer; ZmPerson _buyer; string _full, _sale, _take; float _lid; Quaternion _lidHome; readonly Dictionary<WeaponDef, GameObject> _guns = new(); GameObject _current;
        /// <summary>The crate itself is standing here, ready for business.</summary>
        public bool Here { get; private set; }
        public WeaponDef Offer => _stage == Stage.Offering ? _offer : null;
        public bool Busy => _stage != Stage.Shut;

        public static ZmCrate Create(MapMarker m, ZmCrates system) { var c = Make<ZmCrate>(m, "Crate " + m.id); c._system = system; c.Build(); return c; }

        void Build()
        {
            _full = Priced("Open the crate", ZmCrates.Price); _sale = Priced("Open the crate", ZmCrates.SalePrice); UseArea(new Vector3(0, 0.8f, 0.85f), new Vector3(1.9f, 1.6f, 1.3f)); _pallet = ZmArt.Spawn("CrateSpot", transform, new Vector3(1.5f, 0.1f, 0.8f), new Color(0.25f, 0.2f, 0.14f));
            _body = new GameObject("Body").transform; _body.SetParent(transform, false); var box = ZmArt.Spawn("Crate", _body, new Vector3(1.4f, 0.55f, 0.65f), new Color(0.32f, 0.33f, 0.2f)); _crate = box.GetComponent<ZmMachine>(); if (!_crate) _crate = box.AddComponent<ZmMachine>();
            if (_crate.mover) _lidHome = _crate.mover.localRotation; _solid = Solid(_body, new Vector3(0, 0.4f, 0), new Vector3(1.4f, 0.8f, 0.7f)); _shown = new GameObject("Guns").transform; _shown.SetParent(transform, false); _body.gameObject.SetActive(false); _crate.SetPowered(false, true);
        }

        /// <summary>The crate comes to this spot.</summary>
        public void Arrive(bool atOnce)
        {
            Here = true; Mode?.Wire?.Thing(this, ZmStep.Arrives, null, null, atOnce ? 1 : 0); StartCoroutine(Appear(atOnce));
        }
        IEnumerator Appear(bool atOnce)
        {
            Stand(true); _beam = Services.Vfx.Play(Mode.Numbers.shop.crateLight, transform.position + transform.forward * 0.3f, transform.rotation, transform);
            if (!atOnce) yield return Travel(3.2f, 0f, 0.55f, true);
            _body.localPosition = Vector3.zero;
        }

        /// <summary>Drops in or is hauled out on its chains.</summary>
        IEnumerator Travel(float from, float to, float seconds, bool land)
        {
            for (var t = 0f; t < 1f; t += Time.deltaTime / seconds) { _body.localPosition = Vector3.up * Mathf.Lerp(from, to, t * t); yield return null; }
            _body.localPosition = Vector3.up * to; if (!land) yield break;
            Services.Vfx.Dust(SurfaceType.Concrete, transform.position, Vector3.up, 3.5f); Services.Vfx.Shake(transform.position, 0.5f, 14f); Services.Audio.PlayAt(Cues.ZmDebris, transform.position);
        }

        public override string Prompt(Actor user)
        {
            if (_stage == Stage.Offering) return Mode.Who(user) == _buyer ? _take : null;
            if (_stage != Stage.Shut || !_system.Open(this)) return null;
            return Mode.PowerUps.CrateSale ? _sale : _full;
        }

        public override void Interact(Actor user)
        {
            var who = Mode.Who(user); if (_stage == Stage.Offering) { if (who != _buyer) return; var w = _offer; _stage = Stage.Leaving; if (who.Has(w.id)) who.Player?.AddAmmo(w.id, 9999); else who.GivePlain(w); return; }
            if (_stage != Stage.Shut || !_system.Open(this)) return;
            var roll = _system.Roll(who); var cost = _system.CostNow; if (!roll) { who.Deny(); return; }
            if (Mode.Pay(who, cost, "Crate")) { _buyer = who; Mode.Wire?.Thing(this, ZmStep.Opened, who); StartCoroutine(Run(roll, cost)); }
        }

        // ---- on the Mac of a friend
        ZmStep _said; WeaponDef _saidGun;
        internal override void Heard(ZmStep step, ZmPerson who, string detail, int number)
        {
            if (step == ZmStep.Arrives) { _system.HearAt(this, number != 0); return; } _said = step; _saidGun = WeaponCatalog.Get(detail); if (step == ZmStep.Opened) { _buyer = who; StopAllCoroutines(); _body.localPosition = Vector3.zero; StartCoroutine(Watch()); }
        }
        internal override string Stands => (Here ? "here" : "-") + (_stage == Stage.Offering && _offer ? $" offers {_offer.id} to {_buyer?.Id}" : _stage != Stage.Shut ? " busy" : "");
        internal override void Retell(IZmWire w) { if (Here && this == _system.Active) w.Thing(this, ZmStep.Arrives, null, null, 1); if (_stage is Stage.Spinning or Stage.Offering) w.Thing(this, ZmStep.Opened, _buyer); if (_stage == Stage.Offering && _offer) w.Thing(this, ZmStep.Offers, _buyer, _offer.id); }
        /// <summary>It stands somewhere else.</summary>
        internal void Vanish() { StopAllCoroutines(); Here = false; _stage = Stage.Shut; Display(null); SetLid(0f); if (_beam) { _beam.transform.SetParent(null); _beam.SetActive(false); _beam = null; } _body.gameObject.SetActive(false); }
        /// <summary>The same as Run; how it ends the host says.</summary>
        IEnumerator Watch()
        {
            _stage = Stage.Spinning; _crate.SetPowered(true); Services.Audio.PlayAt(Cues.ZmBoxOpen, transform.position); GameEvents.RaiseMoment(WorldMoment.CrateOpen, transform.position); yield return Lid(1f, 0.28f); Services.Audio.PlayAt(Cues.ZmBoxSpin, transform.position); _system.Roll(_buyer);
            var next = 0f; for (var t = 0f; _said == ZmStep.Opened && t < SpinSeconds + 8f; t += Time.deltaTime) { if (t >= next) { next = t + Mathf.Lerp(0.07f, 0.34f, t / SpinSeconds); Display(_system.Tease()); GameEvents.RaiseMoment(WorldMoment.CrateTick, transform.position); } Hover(Mathf.Clamp01(t / SpinSeconds)); yield return null; }
            if (_said == ZmStep.Leaves) { Display(null); yield return Pack(0); yield break; }
            if (_said == ZmStep.Offers && _saidGun)
            {
                Display(_saidGun); _offer = _saidGun; _take = "Take the " + _offer.displayName; _stage = Stage.Offering; Services.Audio.PlayAt(Cues.ZmBoxReady, transform.position); GameEvents.RaiseMoment(WorldMoment.CrateReady, transform.position); Services.Vfx.Play("zm/box_ready", _shown.position + transform.forward * 0.6f, transform.rotation);
                for (var t = 0f; t < OfferSeconds + 8f && _said == ZmStep.Offers; t += Time.deltaTime) { Hover(1f - Mathf.Clamp01((t - 5f) / 5f)); yield return null; }
            }
            _stage = Stage.Leaving; Display(null); _offer = null; yield return Lid(0f, 0.22f); _crate.SetPowered(false); yield return new WaitForSeconds(0.5f); _stage = Stage.Shut;
        }

        IEnumerator Run(WeaponDef roll, int paid)
        {
            _stage = Stage.Spinning; _crate.SetPowered(true); Services.Audio.PlayAt(Cues.ZmBoxOpen, transform.position); GameEvents.RaiseMoment(WorldMoment.CrateOpen, transform.position); yield return Lid(1f, 0.28f); Services.Audio.PlayAt(Cues.ZmBoxSpin, transform.position); var moving = Here && _system.WantsToMove();
            var next = 0f; for (var t = 0f; t < SpinSeconds; t += Time.deltaTime)
            {
                if (t >= next) { next = t + Mathf.Lerp(0.07f, 0.34f, t / SpinSeconds); Display(_system.Tease()); GameEvents.RaiseMoment(WorldMoment.CrateTick, transform.position); }
                Hover(Mathf.Clamp01(t / SpinSeconds)); yield return null;
            }
            if (moving) { Mode.Wire?.Thing(this, ZmStep.Leaves, _buyer); Display(null); yield return Pack(paid); yield break; } _system.Given(roll); Mode.Wire?.Thing(this, ZmStep.Offers, _buyer, roll.id);
            Display(roll); _offer = roll; _take = "Take the " + roll.displayName; _stage = Stage.Offering; Services.Audio.PlayAt(Cues.ZmBoxReady, transform.position); GameEvents.RaiseMoment(WorldMoment.CrateReady, transform.position); Services.Vfx.Play("zm/box_ready", _shown.position + transform.forward * 0.6f, transform.rotation);
            for (var t = 0f; t < OfferSeconds && _stage == Stage.Offering; t += Time.deltaTime) { Hover(1f - Mathf.Clamp01((t - 5f) / 5f)); yield return null; }
            Mode.Wire?.Thing(this, ZmStep.Shut, null); _stage = Stage.Leaving; Display(null); _offer = null; yield return Lid(0f, 0.22f); _crate.SetPowered(false); yield return new WaitForSeconds(0.5f); _stage = Stage.Shut;
        }

        /// <summary>The crate has had enough of this place: money back, lid down, up and away.</summary>
        IEnumerator Pack(int paid)
        {
            _stage = Stage.Leaving; Services.Audio.PlayAt(Cues.ZmBoxLeave, transform.position); GameEvents.RaiseMoment(WorldMoment.CrateLeave, transform.position); GameEvents.Announce("CRATE RECALLED", "It has gone somewhere else", AnnounceKind.Bad); if (!Online.Guest) Mode.Refund(_buyer, paid); yield return Lid(0f, 0.12f);
            for (var t = 0f; t < 0.9f; t += Time.deltaTime) { _body.localPosition = Random.insideUnitSphere * (0.018f * t); yield return null; }
            Here = false; if (_beam) { _beam.transform.SetParent(null); _beam.SetActive(false); _beam = null; }
            yield return Travel(0f, 4.5f, 0.8f, false); _body.gameObject.SetActive(false); _crate.SetPowered(false, true); yield return new WaitForSeconds(4f); _stage = Stage.Shut; if (!Online.Guest) _system.MoveOn();
        }

        IEnumerator Lid(float to, float seconds)
        {
            var from = _lid; for (var t = 0f; t < 1f; t += Time.deltaTime / seconds) { SetLid(Mathf.Lerp(from, to, 1f - (1f - t) * (1f - t))); yield return null; }
            SetLid(to); if (to <= 0f) Services.Audio.PlayAt(Cues.ZmDoor, transform.position, 0.6f, 1.3f);
        }
        void SetLid(float k) { _lid = k; if (_crate.mover) _crate.mover.localRotation = _lidHome * Quaternion.Euler(-112f * k, 0, 0); }

        void Hover(float k) => _shown.localPosition = new Vector3(0, Mathf.Lerp(0.55f, 1.15f, 1f - (1f - k) * (1f - k)), 0.05f);
        void Display(WeaponDef w)
        {
            if (_current) _current.SetActive(false); _current = null; if (!w) return;
            if (!_guns.TryGetValue(w, out var g) || !g) { _guns[w] = g = new GameObject(w.id); g.transform.SetParent(_shown, false); ZmGun.Show(w, g.transform, false); }
            g.SetActive(true); _current = g;
        }

        /// <summary>Shows or hides the crate. If the player happens to stand there it stays walk-through until they step off, so it can never close around them.</summary>
        void Stand(bool here) { _body.gameObject.SetActive(here); if (here) _solid.SetActive(!HeroOnSpot()); }
        bool HeroOnSpot() { foreach (var o in Mode.People) { if (!o.Actor) continue; var p = transform.InverseTransformPoint(o.Actor.transform.position); if (Mathf.Abs(p.x) < 1.1f && Mathf.Abs(p.z) < 0.75f && Mathf.Abs(p.y) < 2f) return true; } return false; }

        /// <summary>During a Crate Sale every spot has a crate; the extra ones leave when it ends.</summary>
        void Update()
        {
            if (_body.gameObject.activeSelf && !_solid.activeSelf && !HeroOnSpot()) _solid.SetActive(true);
            if (Here || _stage != Stage.Shut) return;
            var sale = Mode.PowerUps.CrateSale; if (sale != _body.gameObject.activeSelf) { _body.localPosition = Vector3.zero; Stand(sale); Services.Vfx.Dust(SurfaceType.Concrete, transform.position, Vector3.up, 2.5f); }
        }
    }
}
