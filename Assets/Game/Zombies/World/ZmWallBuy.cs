using UnityEngine;

namespace Hardscope
{
    /// <summary>A gun drawn in chalk on the wall. Buying it hangs the real one there; after that it sells ammunition at half price. Behind bars (ZmShop) the gun hangs there from the start, and buying it opens them.</summary>
    public class ZmWallBuy : ZmUsable
    {
        const int FragCost = 250; const string FullPrompt = "Ammunition is full";
        WeaponDef _gun; bool _frag, _caged; int _cost; readonly int[] _ammoCost = new int[3]; readonly string[] _ammo = new string[3]; string _buy; Transform _hung, _bars; float _pop = 1f, _swing = -1f;
        public WeaponDef Gun => _gun;
        public int Cost => _cost;
        /// <summary>For the plain gun; and for the one the player has, as it is now.</summary>
        public int AmmoCost => _ammoCost[0];
        public int AmmoPrice => _gun ? _ammoCost[Mode.StepOf(_gun.id)] : _cost;

        /// <summary>Puts the map's list of wall guns (ZmShop.walls) on its markers. Without a list the markers stay as they are.</summary>
        public static void Place(ZmShop shop, Transform root)
        {
            if (shop.walls.Length == 0) return; var marks = MapMarker.Find(MarkerType.ZmWallBuy); foreach (var m in marks) m.gameObject.SetActive(false);
            foreach (var w in shop.walls)
            {
                var m = marks.Find(x => x.param == w.gun && x.zone == w.zone);
                if (!m) { var (at, yaw) = ZmShop.Place(w.at); var g = new GameObject("ZmWallBuy_" + w.gun); g.transform.SetParent(root, false); g.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); m = g.AddComponent<MapMarker>(); m.type = MarkerType.ZmWallBuy; m.zone = w.zone; m.size = new Vector3(1.3f, 0.6f, 0.1f); }
                m.id = m.param = w.gun; m.cost = w.cost; m.gameObject.SetActive(true);
            }
        }

        public static ZmWallBuy Create(MapMarker m)
        {
            var frag = m.param == "frag"; var gun = frag ? null : WeaponCatalog.Get(m.param); if (!frag && !gun) { Debug.LogWarning("[Zombies] wall-buy without a weapon: " + m.param); return null; }
            var w = Make<ZmWallBuy>(m, "WallBuy " + m.param); w._frag = frag; w._gun = gun; w._cost = m.cost > 0 ? m.cost : frag ? FragCost : gun.wallCost > 0 ? gun.wallCost : 1000; w.Build(); return w;
        }

        void Build()
        {
            var shop = Mode.Numbers.shop; var look = shop.Of(_frag ? "frag" : _gun.id)?.look ?? ""; UseArea(new Vector3(0, -0.3f, 0.6f), new Vector3(1.5f, 1.8f, 1.3f)); _buy = Priced(_frag ? "Frag grenades" : _gun.displayName, _cost);
            if (look == "stand") { var s = ZmArt.Spawn("GunStand", transform, new Vector3(1.5f, 0.7f, 0.06f), new Color(0.24f, 0.17f, 0.11f)); s.transform.localPosition = new Vector3(0, ZmArt.Find("GunStand") ? -1.4f : -0.35f, ZmArt.Find("GunStand") ? 0f : -0.04f); Solid(transform, new Vector3(0, -0.6f, -0.08f), new Vector3(1.5f, 1.7f, 0.14f)); }
            if (look == "cage" && !_frag) Cage(); else if (!shop.signs || !ZmSign.Draw(_frag ? "frag" : _gun.id, _cost, transform, look == "stand")) ZmArt.Spawn("Chalk_" + (_frag ? "frag" : _gun.id), transform, new Vector3(1f, 0.25f, 0.01f), Color.white).transform.localPosition = new Vector3(0, 0, 0.012f);
            if (_frag) return; var name = string.IsNullOrEmpty(_gun.forgeName) ? _gun.displayName : _gun.forgeName;
            for (var i = 0; i < 3; i++) { _ammoCost[i] = shop.Ammo(_gun, i, _cost); _ammo[i] = Priced((i == 0 ? _gun.displayName : i == 1 ? name : Tempering.Name(_gun)) + " ammo", _ammoCost[i]); }
        }

        /// <summary>The gun is there from the start, behind bars.</summary>
        void Cage()
        {
            _caged = true; Hang(); _pop = 1f; _hung.localPosition = new Vector3(0, 0, 0.055f); enabled = false; var cage = ZmArt.Find("GunCage"); GameObject g;
            if (cage) { g = Instantiate(cage, transform, false); _bars = g.transform.Find("Door"); }
            else
            {
                g = new GameObject("GunCage"); g.transform.SetParent(transform, false); _bars = new GameObject("Door").transform; _bars.SetParent(g.transform, false); _bars.localPosition = new Vector3(-0.72f, 0f, 0.33f); var iron = ZmArt.Tinted(new Color(0.10f, 0.10f, 0.11f));
                void Bar(float x0, float x1, float y0, float y1, float t) { var b = GameObject.CreatePrimitive(PrimitiveType.Cube); DestroyImmediate(b.GetComponent<Collider>()); b.transform.SetParent(_bars, false); b.transform.localPosition = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, 0f); b.transform.localScale = new Vector3(x1 - x0, y1 - y0, t); b.GetComponent<Renderer>().sharedMaterial = iron; }
                Bar(0f, 1.44f, -0.4f, -0.36f, 0.04f); Bar(0f, 1.44f, 0.36f, 0.4f, 0.04f); for (var i = 0; i <= 13; i++) Bar(i * 0.1092f, i * 0.1092f + 0.02f, -0.4f, 0.4f, 0.02f);
            }
        }

        public override string Prompt(Actor user)
        {
            var who = Mode.Who(user); if (_frag) return who.Frags < 4 ? _buy : null;
            if (!who.Has(_gun.id)) return _buy;
            return !who.Player.NeedsAmmo(_gun.id) ? FullPrompt : _ammo[who.StepOf(_gun.id)];
        }

        public override void Interact(Actor user)
        {
            var who = Mode.Who(user); if (_frag) { if (who.Frags < 4 && Mode.Pay(who, _cost, "Frags")) { who.Player?.SetGrenades(LethalType.Frag, 4, TacticalType.None, 0); Hang(); } return; }
            if (!who.Has(_gun.id)) { if (!Mode.Pay(who, _cost, _gun.displayName)) return; who.GivePlain(_gun); Hang(); }
            else if (!who.Player.NeedsAmmo(_gun.id)) who.Deny();
            else if (Mode.Pay(who, _ammoCost[who.StepOf(_gun.id)], "Ammo")) who.Player.AddAmmo(_gun.id, 9999);
        }

        internal override void Heard(ZmStep step, ZmPerson who, string detail, int number) => Hang();
        internal override string Stands => (_caged ? _swing >= 0f : _hung) ? "out" : "in";
        internal override void Retell(IZmWire w) { if (_caged ? _swing >= 0f : _hung) w.Thing(this, ZmStep.Taken, null); }
        void Hang()
        {
            if (_caged ? _swing < 0f : !_hung) Mode.Wire?.Thing(this, ZmStep.Taken, null);
            if (_caged && _hung) { if (_swing < 0f) { _swing = 0f; enabled = true; Services.Audio.PlayAt(Cues.ZmDoor, transform.position, 0.8f, 1.25f); } return; }
            if (_hung) return;
            _hung = new GameObject("Hung").transform; _hung.SetParent(transform, false); if (_frag) ZmArt.Spawn("Frags", _hung, new Vector3(0.4f, 0.2f, 0.12f)); else ZmGun.Show(_gun, _hung, false);
            if (_caged) return; _pop = 0f; enabled = true; Services.Vfx.Dust(SurfaceType.Plaster, transform.position + transform.forward * 0.05f, transform.forward, 1.2f);
        }

        void Awake() => enabled = false;
        void Update()
        {
            if (_swing >= 0f && _bars) { _swing = Mathf.Min(1f, _swing + Time.deltaTime / 0.7f); var s = 1f - (1f - _swing) * (1f - _swing); _bars.localRotation = Quaternion.Euler(0f, -105f * s, 0f); if (_swing >= 1f) enabled = false; return; }
            // Out of the wall with a little overshoot.
            _pop = Mathf.Min(1f, _pop + Time.deltaTime / 0.35f); var k = _pop - 1f; _hung.localPosition = new Vector3(0, 0, Mathf.LerpUnclamped(-0.12f, 0.055f, 1f + 2.7f * k * k * k + 1.7f * k * k)); if (_pop >= 1f) enabled = false;
        }
    }
}
