using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A passage wired to the mains. Pull the switch and nothing dead gets through for a while; the living should wait too.
    /// A marker with the id "chandelier" is the other kind: the great lamp over the floor lets go, buries who stands below, burns for a while and is winched up again.
    /// </summary>
    public class ZmTrap : ZmUsable
    {
        const int Price = 1000; public const float RunSeconds = 25f, RestSeconds = 30f;
        enum Stage { Ready, Running, Resting }
        Stage _stage; Vector3 _size, _centre; Quaternion _turn; Matrix4x4 _toLocal; int _cost; string _buy; ZmMachine _switch; GameObject _fx; IAudioLoop _crackle; float _nextBite; Transform _lamp, _rope, _light; float _high, _low, _ceiling, _middle; MaterialPropertyBlock _out;
        public bool Running => _stage == Stage.Running;
        public GameObject Lightning => _fx;
        /// <summary>Middle of the floor it guards.</summary>
        public Vector3 Centre => _centre;

        public static ZmTrap Create(MapMarker m)
        {
            var at = m.transform.Find("Switch"); var t = Make<ZmTrap>(m, "Trap " + m.id); t._size = m.size; t._centre = m.transform.position; t._turn = m.transform.rotation; t._toLocal = Matrix4x4.TRS(t._centre, t._turn, Vector3.one).inverse; t._cost = m.cost > 0 ? m.cost : Price;
            if (at) t.transform.SetPositionAndRotation(at.position, at.rotation); else t.transform.SetPositionAndRotation(m.transform.TransformPoint(m.size.x / 2f + 0.1f, 1.3f, m.size.z / 2f + 0.8f), m.transform.rotation); t.Build(); return t;
        }

        void Build()
        {
            _buy = Priced("Wake the trap", _cost); UseArea(new Vector3(0, 0, 0.5f), new Vector3(1.2f, 1.6f, 1.2f)); var box = ZmArt.Spawn("TrapSwitch", transform, new Vector3(0.35f, 0.5f, 0.18f), new Color(0.35f, 0.3f, 0.12f)); _switch = box.GetComponent<ZmMachine>(); if (!_switch) _switch = box.AddComponent<ZmMachine>();
            _switch.SetPowered(Mode.PowerOn, true); Mode.PowerChanged += OnPower;
            if (name.EndsWith("chandelier") && ZmArt.Find("TrapChandelier")) { Hang(); return; }
            for (var s = -1; s <= 1; s += 2) { var e = ZmArt.Spawn("TrapPole", transform, new Vector3(0.18f, 2.2f, 0.18f), new Color(0.3f, 0.3f, 0.33f)); e.transform.SetPositionAndRotation(_centre + _turn * new Vector3(s * (_size.x / 2f - 0.02f), 0, 0), _turn * Quaternion.Euler(0, s * -90f, 0)); }
        }
        Vector3 Middle => _centre + Vector3.up * _size.y * 0.5f;
        /// <summary>The effect belongs to the effects service and outlives the scene, so it has to be switched off here.</summary>
        void OnDestroy() { if (Running) GameEvents.RaiseMoment(WorldMoment.TrapEnd, Middle); if (_fx) _fx.SetActive(false); if (Mode) Mode.PowerChanged -= OnPower; }
        void OnPower() { StartCoroutine(After(Current(transform.TransformPoint(0, 0, 0.5f)), _switch.Catch)); if (_lamp) StartCoroutine(After(Current(_light ? _light.position : Middle), () => Burn(true))); }

        public override string Prompt(Actor user) => _stage != Stage.Ready ? null : Mode.PowerOn ? _buy : Mode.NeedsPower;
        public override void Interact(Actor user)
        {
            if (_stage != Stage.Ready) return;
            var who = Mode.Who(user); if (!Mode.PowerOn) { who.Deny(); return; }
            if (Mode.Pay(who, _cost, "Trap")) { Mode.Wire?.Thing(this, ZmStep.Running, who); StartCoroutine(Run()); }
        }
        internal override void Heard(ZmStep step, ZmPerson who, string detail, int number) { StopAllCoroutines(); if (_fx) _fx.SetActive(false); _crackle?.Stop(0.1f); _switch.SetPowered(true); StartCoroutine(Run()); }

        // ---- the chandelier
        void Hang()
        {
            _ceiling = Physics.Raycast(_centre + Vector3.up * 1.5f, Vector3.up, out var roof, 12f, Layers.SolidMask, QueryTriggerInteraction.Ignore) ? roof.point.y : _centre.y + 4.8f; _lamp = ZmArt.Spawn("TrapChandelier", transform, Vector3.one).transform; _lamp.SetPositionAndRotation(_centre, _turn);
            // Wherever its origin is: it hangs a hand below the ceiling and comes to lie on the floor.
            var b = new Bounds(_centre, Vector3.zero); foreach (var r in _lamp.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); foreach (var c in _lamp.GetComponentsInChildren<Collider>()) c.enabled = false; _high = _ceiling - 0.45f - (b.max.y - _centre.y); _low = _centre.y + (_centre.y - b.min.y) - 0.12f;
            _rope = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform; Destroy(_rope.GetComponent<Collider>()); _rope.SetParent(transform, false); _rope.GetComponent<Renderer>().sharedMaterial = ZmArt.Tinted(new Color(0.09f, 0.08f, 0.07f)); Lift(_high, b.max.y - _centre.y); _top = b.max.y - _centre.y;
            // The map's own lamp over this floor is its light: dark until there is current, it comes down with it, goes out on the floor and burns again when it hangs. That light stands between the arms, and the shadow of every crystal was a hard black diamond as tall as a man on walls and windows; the eighteen bulbs of a real one leave none. So nothing on it throws a shadow, the room still does.
            foreach (var r in _lamp.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var m in MapMarker.Find(MarkerType.ZmPowerLight)) { var d = m.transform.position - _centre; if (d.y > 1f && d.y < 8f && d.x * d.x + d.z * d.z < 0.5f && m.GetComponentInChildren<Light>(true) is { } l) { _light = l.transform; _middle = _light.position.y - _high; } }
            if (_light) foreach (var l in _lamp.GetComponentsInChildren<Light>(true)) l.enabled = false; Burn(Mode.PowerOn);
        }
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        /// <summary>Its bulbs, and the light of the map that belongs to them. Until the power comes that one is held at nothing by the power grid and must stay awake for it.</summary>
        void Burn(bool on)
        {
            if (_out == null) { _out = new MaterialPropertyBlock(); _out.SetColor(Emission, Color.black); }
            foreach (var r in _lamp.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(on ? null : _out); if (_light) _light.gameObject.SetActive(on || !Mode.PowerOn);
        }
        float _top;
        void Lift(float y, float top) { var p = _centre; p.y = y; _lamp.position = p; if (_light) _light.position = new Vector3(p.x, y + _middle, p.z); var from = y + top; _rope.position = new Vector3(p.x, (from + _ceiling) / 2f, p.z); _rope.localScale = new Vector3(0.035f, Mathf.Max(0.01f, (_ceiling - from) / 2f), 0.035f); }
        /// <summary>Creaks, lets go, and hits the floor as the sound does.</summary>
        IEnumerator Drop()
        {
            Services.Audio.PlayAt(WhCues.ChandelierFall, Middle); var t0 = Time.time; const float hold = WhCues.ChandelierDrop - 0.62f;
            while (Time.time < t0 + WhCues.ChandelierDrop) { var t = Time.time - t0; Lift(t < hold ? _high - 0.06f * Mathf.Abs(Mathf.Sin(t * 40f)) : Mathf.Lerp(_high, _low, Mathf.Pow((t - hold) / 0.62f, 2f)), _top); yield return null; }
            Lift(_low, _top); _lamp.rotation = _turn * Quaternion.Euler(4f, 0f, -5f); Burn(false); Services.Vfx.Dust(SurfaceType.Wood, _centre, Vector3.up, 6f); Services.Vfx.Shake(_centre, 1f, 18f); GameEvents.RaiseNoise(new NoiseEvent { Position = _centre, Radius = 40f }); var list = Mode.Undead.Alive;
            for (var i = list.Count - 1; i >= 0; i--) if (i < list.Count && Inside(list[i].transform.position)) { var z = list[i]; z.ApplyDamage(new DamageInfo { Amount = z.Kind == UndeadKind.Brute ? z.MaxHealth * 0.3f : 1e6f, Type = DamageType.Explosion, Zone = HitZone.Chest, Point = z.BodyCenter, Direction = Vector3.down, Normal = Vector3.up, Force = 120f }); }
            for (var i = ZmBosses.Everybody.Count - 1; i >= 0; i--) if (ZmBosses.Everybody[i] is var b && Inside(b.transform.position)) b.ApplyDamage(new DamageInfo { Amount = b.MaxHealth, Type = DamageType.Explosion, Zone = HitZone.Chest, Point = b.BodyCenter, Direction = Vector3.down, Normal = Vector3.up });      // as much as anything takes from him at once
            foreach (var p in Mode.People) if (p.Here && p.Up && Inside(p.Actor.transform.position)) Mode.Harm(p, new DamageInfo { Amount = 80f, Type = DamageType.Explosion, Zone = HitZone.Chest, Point = p.Actor.BodyCenter, Direction = Vector3.down, Normal = Vector3.up }, ZmHarm.Chandelier);
        }
        IEnumerator Winch()
        {
            var chain = Services.Audio.PlayLoop(WhCues.ChandelierWinch, new Vector3(_centre.x, _ceiling, _centre.z)); var from = _lamp.rotation; for (var u = 0f; u < 1f; u += Time.deltaTime / 9f) { _lamp.rotation = Quaternion.Slerp(from, _turn, u * 4f); Lift(Mathf.Lerp(_low, _high, Mathf.SmoothStep(0f, 1f, u)), _top); yield return null; } Lift(_high, _top); chain?.Stop(0.3f);
            var on = false; foreach (var s in new[] { 0.07f, 0.12f, 0.05f, 0.3f }) { on = !on; Burn(on); yield return new WaitForSeconds(s); } Burn(true); // the current finds its way back
        }

        IEnumerator Run()
        {
            _stage = Stage.Running; var middle = Middle; if (_lamp) yield return Drop(); _fx = Services.Vfx.Play(_lamp ? "fire/large" : "zm/trap", _centre, _turn, null, _lamp ? 1.1f : _size.x / 2.2f); _crackle = Services.Audio.PlayLoop(_lamp ? Cues.FireLoop : Cues.ZmTrap, middle); GameEvents.RaiseMoment(WorldMoment.TrapStart, middle);
            var end = Time.time + RunSeconds; while (Time.time < end && Mode.Phase == MatchPhase.Playing) { Bite(Time.time); yield return null; }
            _stage = Stage.Resting; GameEvents.RaiseMoment(WorldMoment.TrapEnd, middle); if (_fx) _fx.SetActive(false); _crackle?.Stop(0.2f); _switch.SetPowered(false); if (_lamp) yield return Winch(); yield return new WaitForSeconds(_lamp ? RestSeconds - 9f : RestSeconds); _stage = Stage.Ready; _switch.SetPowered(true);
        }

        bool Inside(Vector3 p) { var l = _toLocal.MultiplyPoint3x4(p); return Mathf.Abs(l.x) < _size.x / 2f && l.y > -0.5f && l.y < _size.y && Mathf.Abs(l.z) < Mathf.Max(0.35f, _size.z / 2f); }

        void Bite(float now)
        {
            if (now < _nextBite) return;
            _nextBite = now + 0.25f; var list = Mode.Undead.Alive;
            for (var i = list.Count - 1; i >= 0; i--)
            {
                if (i >= list.Count) continue; var z = list[i]; if (!Inside(z.transform.position)) continue;
                z.ApplyDamage(new DamageInfo { Amount = Mathf.Max(60f, z.MaxHealth * (z.Kind == UndeadKind.Brute ? 0.06f : 0.45f)), Type = _lamp ? DamageType.Fire : DamageType.Electric, Zone = HitZone.Chest, Point = z.BodyCenter, Direction = -z.transform.forward, Normal = z.transform.forward, Force = 90f });
                if (!_lamp) Services.Vfx.Play("zm/arc_hit", z.BodyCenter, Quaternion.identity);
            }
            for (var i = ZmBosses.Everybody.Count - 1; i >= 0; i--) if (ZmBosses.Everybody[i] is var b && Inside(b.transform.position)) { b.ApplyDamage(new DamageInfo { Amount = 60f, Type = DamageType.Electric, Zone = HitZone.Chest, Point = b.BodyCenter, Direction = -b.transform.forward, Normal = b.transform.forward }); Services.Vfx.Play("zm/arc_hit", b.BodyCenter, Quaternion.identity); }
            foreach (var p in Mode.People) if (p.Here && p.Up && Inside(p.Actor.transform.position)) Mode.Harm(p, new DamageInfo { Amount = 22f, Type = DamageType.Electric, Zone = HitZone.Chest, Point = p.Actor.BodyCenter, Direction = Vector3.up, Normal = Vector3.up }, _lamp ? ZmHarm.Chandelier : ZmHarm.Current);
        }
    }
}
