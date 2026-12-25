using UnityEngine;

namespace Hardscope
{
    /// <summary>The Butler's silver tray: before his chest, thrown like a disc to where the hero stood, as far as the wall, and back into his hand. Flies at the height of the chest: step aside or duck.</summary>
    public class ZmTray : MonoBehaviour
    {
        const float Reach = 0.72f, Beyond = 5f; ZmButler _by; Transform _held; bool _own, _up, _back, _second; Vector3 _from, _way; float _speed, _far, _gone, _spin, _shake, _hurtAt; IAudioLoop _hum; Transform _disc; Vector3 _hangs; Quaternion _turned;
        /// <summary>In the air.</summary>
        public bool Out { get; private set; }

        /// <summary>held: the tray on the body, which hides while this copy of it flies. Without one this is all there is. second: the one from behind his back, seen only in the air.</summary>
        public static ZmTray Create(ZmButler by, Transform held, Transform root, bool second = false)
        {
            var t = new GameObject("Tray").AddComponent<ZmTray>(); t._by = by; t._held = held; if (held) held.GetLocalPositionAndRotation(out t._hangs, out t._turned); t._own = !held && !second; t._second = second; t.transform.SetParent(root, false); t._disc = new GameObject("Turn").transform; t._disc.SetParent(t.transform, false); GameObject disc;
            if (held) { disc = Instantiate(held.gameObject, t._disc, false); foreach (var c in disc.GetComponentsInChildren<Collider>(true)) Destroy(c); disc.transform.localPosition = Vector3.zero; disc.transform.localRotation = Quaternion.identity; disc.transform.localScale = held.lossyScale; disc.SetActive(true); }
            else { disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder); DestroyImmediate(disc.GetComponent<Collider>()); disc.GetComponent<Renderer>().sharedMaterial = ZmArt.Tinted(new Color(0.75f, 0.76f, 0.78f)); disc.transform.SetParent(t._disc, false); disc.transform.localScale = new Vector3(0.8f, 0.012f, 0.8f); disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); }
            return t;
        }

        /// <summary>In his hand, wherever it was.</summary>
        public void Home() { if (_held && !_second) _held.SetLocalPositionAndRotation(_hangs, _turned); Rest(); gameObject.SetActive(_own); if (_own) { transform.position = Hand; Place(1f); } }
        public void Rest() { Out = false; Hush(); _shake = 0f; if (_held && !_second) _held.gameObject.SetActive(true); gameObject.SetActive(false); }
        /// <summary>He dies while it flies: it falls from where it is, not out of his hand.</summary>
        public void LetFall() { if (Out && _held && !_second) _held.SetPositionAndRotation(transform.position, _disc.rotation); }
        public void Raise(bool up) => _up = up;
        public void Rattle() => _shake = 1f;
        public void Knocked() => _shake = 2.5f;
        public void Glint() => Services.Vfx.Play("boss/glint", Hand, Quaternion.identity);
        Vector3 Hand => _held ? _held.position : _by.transform.TransformPoint(_up ? new Vector3(0f, 1.45f, 0.72f) : new Vector3(-0.75f, 1.05f, 0.35f));
        void Hush() { _hum?.Stop(); _hum = null; }

        public void Fly(Vector3 to, float speed)
        {
            _from = Hand; var aim = to - _from; aim.y = Mathf.Clamp(aim.y, -aim.magnitude * 0.4f, aim.magnitude * 0.4f); _way = aim.normalized; _far = Mathf.Min(24f, aim.magnitude + Beyond); if (Physics.SphereCast(_from - _way * 0.2f, 0.2f, _way, out var h, _far, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) _far = Mathf.Max(0.5f, h.distance - 0.2f);
            _speed = speed; _gone = 0f; _back = false; _hurtAt = 0f; Out = true; transform.position = _from; gameObject.SetActive(true); if (_held && !_second) _held.gameObject.SetActive(false); _hum = Services.Audio.PlayLoop(WhCues.TrayFly, _from, transform);
        }

        public void Tick(float dt, float now)
        {
            if (!Out) { _shake = Mathf.MoveTowards(_shake, 0f, dt * 3f); if (_own) Place(1f - Mathf.Exp(-22f * dt)); return; }
            var step = _speed * dt; var was = transform.position; var at = was;
            if (!_back)
            {
                _gone += step; at = _from + _way * Mathf.Min(_gone, _far); if (_gone >= _far) { _back = true; _hurtAt = 0f; if (Physics.Raycast(at - _way * 0.1f, _way, out var h, 0.9f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) { Services.Vfx.Impact(Surface.Of(h.collider), h.point, h.normal, _way, 1.4f); Services.Audio.PlayAt(WhCues.TrayBlock, at, 1f, 0.8f); } }
            }
            else
            {
                var home = Hand - at; if (home.magnitude <= step + 0.3f) { Out = false; Hush(); if (_held && !_second) _held.gameObject.SetActive(true); gameObject.SetActive(_own); _by.Caught(); return; } at += home.normalized * step;
            }
            transform.position = at; _spin += dt * 1300f; transform.rotation = Quaternion.LookRotation(_way) * Quaternion.Euler(-90f, 0f, 0f); _disc.localRotation = Quaternion.Euler(0f, 0f, _spin);
            var hero = ZombiesMode.Current.Hero; if (now < _hurtAt || !hero) return; var feet = hero.transform.position; var top = hero.EyePosition.y + 0.12f - feet.y; var high = at.y - feet.y;
            if (high > -0.1f && high < top && Nearest(was, at, new Vector3(feet.x, at.y, feet.z)) < Reach && _by.Hurt(BossRules.Blow, was, 110f, by: ZmHarm.Tray)) { _hurtAt = float.MaxValue; Services.Audio.PlayAt(WhCues.ButlerBlow, at, 1f, 1.2f); }
        }
        static float Nearest(Vector3 a, Vector3 b, Vector3 p) { var d = b - a; var t = d.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude) : 0f; return Vector3.Distance(p, a + d * t); }

        /// <summary>On its way to somebody who stands here?</summary>
        public bool Threatens(Vector3 p) { if (!Out) return false; var way = _back ? Hand - transform.position : _way * (_far - _gone); way.y = 0f; var to = p - transform.position; to.y = 0f; var long_ = way.magnitude; if (long_ < 0.01f) return false; way /= long_; var along = Vector3.Dot(to, way); return along > -0.5f && along < long_ + 0.5f && (to - way * along).magnitude < Reach + 0.35f; }

        void Place(float share) { var r = _by.transform.rotation; var k = _shake > 0f ? Mathf.Sin(Time.time * 70f) * 7f * _shake : 0f; transform.SetPositionAndRotation(Vector3.Lerp(transform.position, Hand, share), _up ? r * Quaternion.Euler(-8f + k, 0f, k) : r * Quaternion.Euler(20f, 80f, 0f)); _disc.localRotation = Quaternion.identity; }
        void OnDisable() => Hush();
    }
}
