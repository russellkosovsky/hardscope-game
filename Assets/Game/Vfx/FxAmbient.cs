using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Place in a map to run a looping effect here: fire/small, fire/barrel, fire/large, env/steam, env/sparks, env/spray (6 m along X), env/dust (9 m box), env/groundfog.
    /// +Z is the way steam and sparks go; fire and spray stand upright. Sleeps when nobody is near.
    /// </summary>
    public class FxAmbient : MonoBehaviour
    {
        public string id = "env/steam"; public float scale = 1f; public float range = 55f;
        GameObject _live; float _next;
        void OnEnable() => _next = Time.time + Random.value * 0.5f;
        void OnDisable() { if (_live) _live.SetActive(false); _live = null; }
        void Update()
        {
            if (Time.time < _next) return; _next = Time.time + 0.5f; var v = Local.View; if (!v) return;
            var near = (v.transform.position - transform.position).sqrMagnitude < range * range * (_live ? 1.2f : 1f); if (near == (bool)_live) return;
            if (near) _live = Services.Vfx.Play(id, transform.position, transform.rotation, null, scale); else { _live.SetActive(false); _live = null; }
        }
        void OnDrawGizmos() { Gizmos.color = new Color(1, .5f, .1f); Gizmos.DrawWireSphere(transform.position, 0.3f * scale); Gizmos.DrawRay(transform.position, transform.forward); }
    }
}
