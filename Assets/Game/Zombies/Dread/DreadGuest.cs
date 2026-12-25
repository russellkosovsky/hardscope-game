using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>Somebody who is there for a moment only: a body of the undead without a life of its own. Nobody can hit it, it hits nobody, it blocks no way and counts for nothing.</summary>
    public sealed class DreadGuest
    {
        readonly GameObject _root; readonly UndeadVisual _body; NavMeshPath _path; readonly Vector3[] _corners = new Vector3[24]; int _corner, _count; float _speed;
        public bool Here => _root && _root.activeSelf; public Transform At => _root.transform; public UndeadVisual Body => _body; public Vector3 Chest => _root.transform.position + Vector3.up * 1.3f; public Vector3 Head => _body.Head ? _body.Head.position : Chest;

        public DreadGuest(Transform parent)
        {
            _root = new GameObject("DreadGuest"); _root.transform.SetParent(parent, false); var prefab = Resources.Load<GameObject>("Undead_Walker"); if (!prefab) { _root.SetActive(false); return; }
            _body = Object.Instantiate(prefab, _root.transform, false).GetComponent<UndeadVisual>(); foreach (var c in _root.GetComponentsInChildren<Collider>(true)) c.enabled = false; _body.Randomize(3, "gala"); _root.SetActive(false);
        }
        public bool Ready => _body;

        public void Show(Vector3 at, Quaternion turn, string clothes, int seed) { _count = 0; _root.transform.SetPositionAndRotation(at, turn); _root.SetActive(true); _body.Revive(); _body.Randomize(seed, clothes); foreach (var c in _root.GetComponentsInChildren<Collider>(true)) c.enabled = false; _body.SetGait(UndeadGait.Walk, 0f); }
        public void Hide() { if (!Here) return; _body.StopActions(); _root.SetActive(false); }

        /// <summary>Goes straight there, or along the floor the dead walk on.</summary>
        public void Go(Vector3 to, UndeadGait gait, float pace = 1f, bool straight = false)
        {
            _corner = 1; if (straight) { _corners[1] = to; _count = 2; } else { _path ??= new NavMeshPath(); _count = NavMesh.CalculatePath(_root.transform.position, to, NavMesh.AllAreas, _path) ? _path.GetCornersNonAlloc(_corners) : 0; }
            _speed = _body.GaitSpeed(gait) * pace; _body.SetGait(gait, pace); if (_count > 1) Face(_corners[1] - _root.transform.position, 1f);
        }
        public bool Going => _corner < _count;
        public void Step(float dt)
        {
            if (!Going) return; var t = _root.transform; var to = _corners[_corner] - t.position; var step = _speed * dt; if (to.magnitude <= step) { t.position = _corners[_corner++]; return; } t.position += to.normalized * step; Face(to, 1f - Mathf.Exp(-9f * dt));
        }
        public void Face(Vector3 way, float share) { way.y = 0f; if (way.sqrMagnitude > 1e-4f) _root.transform.rotation = Quaternion.Slerp(_root.transform.rotation, Quaternion.LookRotation(way), share); }
    }
}
