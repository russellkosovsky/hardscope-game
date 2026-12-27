using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>A boarded window. The undead queue outside, tear six planks off and climb in; the player nails them back.</summary>
    public class ZmBarrier : ZmUsable
    {
        const string RepairPrompt = "Hold to rebuild the barricade";
        public string Zone { get; private set; }
        public int PlanksLeft { get; private set; } = ZmRules.Planks;
        public int Waiting => _line.Count;
        public float SillY => transform.position.y;
        /// <summary>Just outside, on the ground.</summary>
        public Vector3 Approach => transform.TransformPoint(0, 0, -(_size.z / 2f + 0.5f));

        readonly List<ZombieActor> _line = new(); readonly List<Transform> _spawns = new(); readonly ZmPlank[] _planks = new ZmPlank[ZmRules.Planks];
        Vector3 _size; float _floorIn, _nextClimb; int _front, _lastSpawn;

        public static ZmBarrier Create(MapMarker m)
        {
            var b = Make<ZmBarrier>(m, "Barrier " + m.id); b.Zone = m.zone; b._size = m.size; if (b._size.z < 0.05f || b._size.z > 1f) b._size.z = 0.3f; b.Build(m); return b;
        }

        void Build(MapMarker m)
        {
            foreach (Transform c in m.transform) if (!c.GetComponentInChildren<Renderer>()) _spawns.Add(c);
            _front = _size.x >= 1.15f ? 2 : 1; _floorIn = Floor(transform.TransformPoint(0, 0.3f, _size.z / 2f + 0.65f), SillY - 0.8f);
            var drop = _floorIn - SillY; UseArea(new Vector3(0, (drop + 2.2f) / 2f, _size.z / 2f + 0.75f), new Vector3(_size.x + 0.7f, 2.2f - drop, 1.5f));
            var clip = new GameObject("Clip") { layer = Layers.PlayerClip }; clip.transform.SetParent(transform, false); var box = clip.AddComponent<BoxCollider>(); box.center = new Vector3(0, _size.y / 2f, 0); box.size = new Vector3(_size.x, _size.y, Mathf.Max(0.2f, _size.z));
            // A doorway-style barrier has walkable floor in it: only the climb may pass, never a path.
            if (NavMesh.SamplePosition(transform.position, out var hit, 0.4f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - SillY) < 0.3f)
            { var o = clip.AddComponent<NavMeshObstacle>(); o.shape = NavMeshObstacleShape.Box; o.center = box.center; o.size = new Vector3(_size.x + 0.4f, _size.y, _size.z + 0.3f); o.carving = true; }
            var rng = new System.Random((m.id ?? m.name).GetHashCode()); for (var i = 0; i < _planks.Length; i++) _planks[i] = ZmPlank.Create(this, i, _size, _floorIn - SillY, rng);
        }

        static float Floor(Vector3 from, float fallback) => Physics.Raycast(from, Vector3.down, out var h, 4f, Layers.SolidMask, QueryTriggerInteraction.Ignore) ? h.point.y : fallback;

        // ---- For the undead ----

        public Vector3 TakeSpawn()
        {
            Vector3 p; _lastSpawn++;
            if (_spawns.Count > 0) p = _spawns[_lastSpawn % _spawns.Count].position; else p = transform.TransformPoint(((_lastSpawn & 1) == 0 ? -1f : 1f) * Random.Range(0.2f, 1.6f), 0, -6f);
            p.y = Floor(p + Vector3.up * 1.2f, p.y); return p;
        }
        public void Join(ZombieActor z) { if (!_line.Contains(z)) _line.Add(z); }
        public void Leave(ZombieActor z) => _line.Remove(z);
        public bool IsFront(ZombieActor z) { var i = _line.IndexOf(z); return i >= 0 && i < _front; }
        float Lane(int i) => _front == 1 ? 0f : (i & 1) == 0 ? -0.33f : 0.33f;
        public Vector3 PlaceOf(ZombieActor z)
        {
            var i = Mathf.Max(0, _line.IndexOf(z)); var row = _front == 1 ? i : i / 2; var stagger = row > 0 ? ((row & 1) == 0 ? 0.2f : -0.2f) : 0f;
            return transform.TransformPoint(Lane(i) * (row > 0 ? 1.5f : 1f) + stagger, 0, -(_size.z / 2f + 0.4f + row * 0.9f));
        }
        /// <summary>One body through the hole at a time.</summary>
        public bool TakeTurn(float now) { if (PlanksLeft > 0 || now < _nextClimb) return false; _nextClimb = now + 0.7f; foreach (var p in _planks) p.Sweep(); return true; }
        /// <summary>The floor just inside.</summary>
        public Vector3 JustInside { get { var p = transform.TransformPoint(0, 0, _size.z / 2f + 0.7f); p.y = _floorIn; return p; } }
        public Vector3 Landing(ZombieActor z) { var p = transform.TransformPoint(Lane(Mathf.Max(0, _line.IndexOf(z))) * 0.6f, 0, _size.z / 2f + 0.7f); p.y = _floorIn; return p; }
        /// <summary>Close enough to the hole for an arm to reach them.</summary>
        public bool InReach(Actor hero) { var p = transform.InverseTransformPoint(hero.transform.position); return p.z > -0.2f && p.z < _size.z / 2f + 0.95f && Mathf.Abs(p.x) < _size.x / 2f + 0.25f && Mathf.Abs(p.y) < 2f; }

        /// <summary>The next board for these hands: the last one nailed that nobody else is pulling at.</summary>
        public ZmPlank Claim(ZombieActor z) { for (var i = _planks.Length - 1; i >= 0; i--) if (_planks[i].Nailed && (!_planks[i].By || _planks[i].By == z)) { _planks[i].By = z; return _planks[i]; } return null; }
        /// <summary>Where he stands along the window; the middle of the sill he climbs over; how thick the wall is and how high the ground inside.</summary>
        public float Along(ZombieActor z) => Lane(Mathf.Max(0, _line.IndexOf(z)));
        public Vector3 SillFor(ZombieActor z) => transform.TransformPoint(Along(z) * 0.7f, 0, 0);
        public float Thick => _size.z;
        public float FloorInside => _floorIn;

        public void Tear(ZombieActor by)
        {
            var mine = System.Array.FindIndex(_planks, p => p.Nailed && p.By && p.By == by);
            for (var i = mine >= 0 ? mine : _planks.Length - 1; i >= 0; i--)
            {
                if (!_planks[i].Nailed) continue;
                PlanksLeft--; _planks[i].TearOff(); Mode.Wire?.Board(this, i, false); var at = _planks[i].transform.position; Services.Audio.PlayAt(Cues.ZmBoardBreak, at, 1f, Random.Range(0.9f, 1.1f)); Services.Vfx.Play("zm/board", at, transform.rotation); return;
            }
        }

        // ---- For the player ----

        public override string Prompt(Actor user) => PlanksLeft < ZmRules.Planks ? RepairPrompt : null;
        public override float HoldSeconds => 0.55f;
        public override bool RepeatWhileHeld => true;
        public override void Interact(Actor user) { if (Nail()) Mode.PayForRepair(Mode.Who(user)); }

        /// <summary>Puts one plank back. False when the window is whole.</summary>
        public bool Nail()
        {
            for (var i = 0; i < _planks.Length; i++)
            {
                var p = _planks[i]; if (p.Nailed) continue;
                PlanksLeft++; p.NailUp(); Mode.Wire?.Board(this, i, true); return true;
            }
            return false;
        }
        /// <summary>Barricade: all of it, quickly, one plank after another.</summary>
        public void NailAll() { var n = 0; for (var i = 0; i < _planks.Length; i++) if (!_planks[i].Nailed) { Mode.Wire?.Board(this, i, true, 0.09f * n); _planks[i].NailUp(0.09f * n++); PlanksLeft++; } }
        internal void HearBoard(int i, bool nailed, float delay)
        {
            if (i >= _planks.Length || _planks[i].Nailed == nailed) return; PlanksLeft += nailed ? 1 : -1; if (nailed) { _planks[i].NailUp(delay); return; }
            _planks[i].TearOff(); var at = _planks[i].transform.position; Services.Audio.PlayAt(Cues.ZmBoardBreak, at, 1f, Random.Range(0.9f, 1.1f)); Services.Vfx.Play("zm/board", at, transform.rotation);
        }
        internal override string Stands { get { var s = ""; foreach (var p in _planks) s += p.Nailed ? "#" : "."; return s; } }
        internal override void Retell(IZmWire w) { for (var i = 0; i < _planks.Length; i++) if (!_planks[i].Nailed) w.Board(this, i, false); }
    }
}
