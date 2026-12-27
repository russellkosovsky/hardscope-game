using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>A way that is shut: a door that comes off its hinges, or debris that gets blown aside. Blocks feet and paths until then and opens the zones behind it. MapMarker.param says who may open it: see ZmDoor in MapMarker.</summary>
    public class ZmGate : ZmUsable
    {
        public enum Lock { Money, Power, Inside }
        public bool IsOpen { get; private set; }
        public string Zones { get; private set; }
        public int Cost { get; private set; }
        public Lock Key { get; private set; }
        /// <summary>Costs its price from the front, and nothing for somebody who stands behind it (+Z): the way home from a place one can fall into.</summary>
        public bool FreeBehind { get; private set; }
        string _front, _behind, _free; bool _door; Vector3 _size; readonly List<Transform> _pieces = new(); GameObject _block;

        /// <summary>Null when the marker only joins two zones and there is nothing to open.</summary>
        public static ZmGate Create(MapMarker m)
        {
            var how = (m.param ?? "").Trim().ToLowerInvariant(); if (how is "open" or "drop") { ZombiesMode.Current.Zones.Join(m.zone, how == "drop"); return null; }
            var g = Make<ZmGate>(m, "Gate " + m.id); g.Zones = m.zone; g.Key = how == "power" ? Lock.Power : how == "inside" ? Lock.Inside : Lock.Money; g.FreeBehind = how == "back"; g.Cost = g.Key != Lock.Money ? 0 : ZombiesMode.Current.Numbers.shop.PriceOf(m.zone, m.cost > 0 ? m.cost : 750);
            g._size = new Vector3(Mathf.Max(1f, m.size.x), Mathf.Max(2f, m.size.y), Mathf.Max(0.2f, m.size.z)); foreach (Transform c in m.transform) g._pieces.Add(c); g.Build(m); return g;
        }

        void Build(MapMarker m)
        {
            _door = _pieces.Count <= 3 && (m.name + (_pieces.Count > 0 ? _pieces[0].name : "")).ToLowerInvariant().Contains("door"); var what = _door || Key != Lock.Money ? "Open the door" : "Clear the debris"; _front = Key != Lock.Money ? what + Leads(1f) : Priced(what + Leads(1f), Cost); _behind = Key != Lock.Money ? what + Leads(-1f) : Priced(what + Leads(-1f), Cost); _free = "Open the door" + Leads(-1f);
            UseArea(new Vector3(0, _size.y / 2f, 0), new Vector3(_size.x + 0.3f, _size.y, _size.z + 2.2f));
            _block = new GameObject("Block") { layer = Layers.PlayerClip }; _block.transform.SetParent(transform, false); var c = new Vector3(0, _size.y / 2f, 0); var b = _block.AddComponent<BoxCollider>(); b.center = c; b.size = _size;
            var o = _block.AddComponent<NavMeshObstacle>(); o.shape = NavMeshObstacleShape.Box; o.center = c; o.size = new Vector3(_size.x + 0.5f, _size.y, Mathf.Max(0.5f, _size.z)); o.carving = true;
            if (Key == Lock.Power) Mode.PowerChanged += OnPower;
        }
        void OnDestroy() { if (NavMesh.IsLinkValid(_link)) NavMesh.RemoveLink(_link); if (Key == Lock.Power && Mode) Mode.PowerChanged -= OnPower; }
        /// <summary>When there is current on both sides its lock buzzes, spits and lets go.</summary>
        void OnPower()
        {
            var at = transform.position + Vector3.up * 1.6f; StartCoroutine(After(Mathf.Max(Current(at + transform.forward * 1.2f), Current(at - transform.forward * 1.2f)), () =>
            {
                var top = transform.position + Vector3.up * _size.y; Services.Audio.PlayAt(Cues.ZmNeon, top); Services.Vfx.Play("zm/arc_hit", top, transform.rotation, null, 0.5f); StartCoroutine(After(0.45f, () => Open(transform.position - transform.forward)));
            }));
        }

        bool WrongSide(Actor user) => Vector3.Dot(user.transform.position - transform.position, transform.forward) < 0f;
        public override string Prompt(Actor user) => IsOpen ? null : Key switch { Lock.Power => Mode.NeedsPower, Lock.Inside when WrongSide(user) => "Barred from the other side", _ when WrongSide(user) => _front, _ => FreeBehind ? _free : _behind };
        /// <summary>Where one gets through it, if the map has a name for that part: a newcomer pays for a place, not for a door.</summary>
        string Leads(float side) { var to = Mode.Numbers.Named(Mode.Numbers.ZoneAt(transform.position + transform.forward * (side * (_size.z / 2f + 1f)) + Vector3.up * 0.1f, "")); return string.IsNullOrEmpty(to?.name) ? "" : " to " + to.name; }
        public override void Interact(Actor user)
        {
            if (IsOpen) return;
            if (Key == Lock.Power || Key == Lock.Inside && WrongSide(user)) { Mode.Who(user).Deny(); return; }
            if (Cost == 0 || FreeBehind && !WrongSide(user) || Mode.Pay(Mode.Who(user), Cost, _door ? "Door" : "Debris")) Open(user.transform.position);
        }

        internal override string Stands => IsOpen ? "open" : "shut";
        Vector3 _openedFrom; internal override void Retell(IZmWire w) { if (IsOpen) w.Opened(this, _openedFrom); }
        public void Open(Vector3 from)
        {
            if (IsOpen) return;
            IsOpen = true; _openedFrom = from; Mode.Wire?.Opened(this, from); Mode.Zones.Open(Zones); _block.SetActive(false); GetComponent<Collider>().enabled = false;
            var push = Vector3.Dot(transform.position - from, transform.forward) >= 0 ? transform.forward : -transform.forward; Services.Audio.PlayAt(_door ? Cues.ZmDoor : Cues.ZmDebris, transform.position + Vector3.up);
            GameEvents.RaiseNoise(new NoiseEvent { Position = transform.position, Radius = 40f }); Services.Vfx.Shake(transform.position, 0.45f, 12f);
            foreach (var p in _pieces) foreach (var c in p.GetComponentsInChildren<Collider>()) c.enabled = false;
            if (_door) for (var i = 0; i < _pieces.Count; i++) StartCoroutine(Topple(_pieces[i], push, i * 0.12f)); else StartCoroutine(Blow(push));
            BridgeIfNeeded();
        }

        static Bounds BoundsOf(Transform t) { var r = t.GetComponentsInChildren<Renderer>(); if (r.Length == 0) return new Bounds(t.position, Vector3.zero); var b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds); return b; }

        /// <summary>The leaf falls away from whoever paid, hits the floor, bounces once and stays there.</summary>
        IEnumerator Topple(Transform leaf, Vector3 push, float delay)
        {
            yield return new WaitForSeconds(delay); var b = BoundsOf(leaf); var pivot = new Vector3(b.center.x, b.min.y, b.center.z) + Vector3.Scale(push, b.extents); var axis = Vector3.Cross(Vector3.up, push); var angle = 0f; var speed = 25f; var landed = 0;
            while (landed < 2)
            {
                speed += 330f * Mathf.Sin(Mathf.Max(8f, angle) * Mathf.Deg2Rad) * Time.deltaTime; var step = speed * Time.deltaTime; if (angle + step > 88.5f) { step = 88.5f - angle; landed++; speed = -speed * 0.16f; Slam(pivot + push * b.size.y * 0.5f, landed == 1 ? 1f : 0.3f); }
                angle += step; leaf.RotateAround(pivot, axis, step); yield return null;
            }
        }
        static void Slam(Vector3 at, float strength) { Services.Vfx.Dust(SurfaceType.Concrete, at, Vector3.up, 3f * strength); Services.Vfx.Shake(at, 0.4f * strength, 10f); Services.Audio.PlayAt(Cues.ZmDebris, at, strength, 0.8f); }

        /// <summary>Every piece is thrown aside, settles, then sinks out of sight under its own dust.</summary>
        IEnumerator Blow(Vector3 push)
        {
            var bodies = new List<Rigidbody>();
            foreach (var p in _pieces)
            {
                foreach (var t in p.GetComponentsInChildren<Transform>()) t.gameObject.layer = Layers.Debris;
                var b = BoundsOf(p); if (b.size.sqrMagnitude < 0.001f) continue;
                var turn = p.rotation; p.rotation = Quaternion.identity; var local = BoundsOf(p); p.rotation = turn; var s = p.lossyScale; var inv = new Vector3(1f / Mathf.Abs(s.x), 1f / Mathf.Abs(s.y), 1f / Mathf.Abs(s.z));
                var box = p.gameObject.AddComponent<BoxCollider>(); box.center = Vector3.Scale(local.center - p.position, inv); box.size = Vector3.Scale(local.size * 0.9f, inv);
                var rb = p.gameObject.AddComponent<Rigidbody>(); rb.mass = Mathf.Clamp(b.size.x * b.size.y * b.size.z * 200f, 5f, 120f); var side = Mathf.Sign(transform.InverseTransformPoint(b.center).x + 0.01f);
                rb.linearVelocity = push * Random.Range(1.5f, 4f) + transform.right * side * Random.Range(1f, 3f) + Vector3.up * Random.Range(1f, 3.4f); rb.angularVelocity = Random.insideUnitSphere * 3f; bodies.Add(rb);
                Services.Vfx.Dust(SurfaceType.Plaster, b.center, Vector3.up, 2.5f);
            }
            yield return new WaitForSeconds(1.7f); foreach (var rb in bodies) rb.isKinematic = true;
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.9f) { foreach (var rb in bodies) rb.transform.position += Vector3.down * (Time.deltaTime * (0.5f + 3f * t)); yield return null; }
            foreach (var p in _pieces) p.gameObject.SetActive(false);
        }

        /// <summary>If the map was baked with the door shut there is a gap in the NavMesh: join both sides with a link wide enough for a crowd.</summary>
        void BridgeIfNeeded()
        {
            var reach = _size.z / 2f + 0.9f;
            if (NavMesh.SamplePosition(transform.position - transform.forward * reach, out var a, 1f, NavMesh.AllAreas) && NavMesh.SamplePosition(transform.position + transform.forward * reach, out var b, 1f, NavMesh.AllAreas)) StartCoroutine(Bridge(a.position, b.position));
        }
        NavMeshLinkInstance _link; // stays in the engine until it is taken away, also when the scene is gone
        IEnumerator Bridge(Vector3 a, Vector3 b)
        {
            yield return new WaitForSeconds(0.3f); // the carved hole closes a few frames after the obstacle goes
            var path = new NavMeshPath(); if (NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete && Length(path) < Vector3.Distance(a, b) * 2f) yield break;
            Debug.LogWarning($"[Zombies] {name}: the NavMesh has a hole under this door (bake it with Ignore From Build on the marker). Using a link instead.");
            _link = NavMesh.AddLink(new NavMeshLinkData { startPosition = a, endPosition = b, width = Mathf.Max(0.5f, _size.x - 0.6f), bidirectional = true, costModifier = -1, area = 0, agentTypeID = 0 });
        }
        static float Length(NavMeshPath p) { var c = p.corners; var l = 0f; for (var i = 1; i < c.Length; i++) l += Vector3.Distance(c[i - 1], c[i]); return l; }
    }
}
