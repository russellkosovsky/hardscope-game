using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>Follows the best fight on the map, cutting between a shoulder camera and longer shots from fixed vantage points. Drifts over the map before anyone has spawned.</summary>
    [DefaultExecutionOrder(200)]
    public class SpectatorCamera : MonoBehaviour
    {
        enum Shot { Shoulder, Vantage }
        public Camera Camera { get; private set; } public BotActor Subject { get; private set; }
        readonly List<Vector3> _vantages = new(); List<MapMarker> _intro; Shot _shot; float _cut, _born, _hidden, _side = 1f; Vector3 _spot, _look; bool _fresh = true; float _fov = 60f;

        public static SpectatorCamera Create()
        {
            var g = new GameObject("SpectatorCamera"); var s = g.AddComponent<SpectatorCamera>(); s.Camera = g.AddComponent<Camera>(); s.Camera.nearClipPlane = 0.08f; s.Camera.farClipPlane = 1500f; s.Camera.cullingMask = ~(1 << Layers.Viewmodel); s.Camera.GetUniversalAdditionalCameraData().renderPostProcessing = true; Local.View = s.Camera; return s;
        }
        void Start()
        {
            _born = Time.time; _intro = MapMarker.Find(MarkerType.IntroCamera); foreach (var m in _intro) _vantages.Add(m.transform.position); var w = BotWorld.Instance; foreach (var p in w.Perches) _vantages.Add(p.Position + Vector3.up * 2.1f);
            foreach (var l in w.Lanes) { var at = l.Position + Vector3.up * 3.2f; if (!Physics.CheckSphere(at, 0.4f, Layers.MoveMask)) _vantages.Add(at); }
        }

        void LateUpdate()
        {
            var now = Time.time; if (!Subject || !Subject.IsAlive && now > _cut) Choose(now); else if (now > _cut) Choose(now);
            if (!Subject) { Drift(now); return; }
            // A subject that walks behind something is not worth watching for long.
            if (Subject.IsAlive && _shot == Shot.Vantage) { if (BotSenses.Clear(transform.position, Subject.EyePosition)) _hidden = now; else if (now - _hidden > 0.6f) { Choose(now); if (!Subject) return; } }
            var dt = Time.unscaledDeltaTime > 0 ? Mathf.Max(Time.deltaTime, 0.0001f) : 0.016f; if (_shot == Shot.Shoulder && Subject.IsAlive) Shoulder(dt); else Vantage(dt); _fresh = false; Camera.fieldOfView = _fov;
        }
        void Drift(float now)
        {
            if (_intro.Count > 0) { var t = (now - _born) / 7f; var m = _intro[(int)t % _intro.Count].transform; transform.SetPositionAndRotation(m.position + m.right * ((t % 1f - 0.5f) * 1.2f), m.rotation); Camera.fieldOfView = 55f; return; }
            var a = MapInfo.Current.playArea; var c = a.center; c.y = 1.5f; var q = Quaternion.Euler(22f, now * 4f, 0); transform.SetPositionAndRotation(c - q * Vector3.forward * (a.extents.magnitude * 0.55f), q); Camera.fieldOfView = 55f;
        }

        void Choose(float now)
        {
            BotActor best = null; var top = -1f;
            foreach (var b in BotWorld.Instance.Bots)
            {
                if (!b.IsAlive) continue; var s = Random.value * 1.5f + (b.Brain.Goal == Goal.Fight ? 3f : 0f) + (now - b.Gun.LastShot < 1.5f ? 2f : 0f) + b.Stats.Streak * 0.4f + (b.Gun.Def && b.Gun.Def.IsSniper ? 0.8f : 0f) - (b == Subject ? 1.2f : 0f); if (s > top) { top = s; best = b; }
            }
            if (!best) { _cut = now + 0.5f; return; }
            Subject = best; _side = Random.value < 0.75f ? 1f : -1f; _shot = Random.value < 0.65f || !FindVantage() ? Shot.Shoulder : Shot.Vantage; _cut = now + Random.Range(5f, 9f); _hidden = now; _fresh = true;
        }
        bool FindVantage()
        {
            var head = Subject.EyePosition; var best = float.MaxValue; foreach (var v in _vantages) { var d = Vector3.Distance(v, head); if (d is < 5f or > 32f) continue; d += Random.Range(0f, 14f); if (d < best && BotSenses.Clear(v, head)) { best = d; _spot = v; } }
            return best < float.MaxValue;
        }
        void Shoulder(float dt)
        {
            var aim = Subject.Aim.Direction; var flat = Quaternion.LookRotation(new Vector3(aim.x, aim.y * 0.6f, aim.z)); var head = Subject.transform.position + Vector3.up * (Subject.Motor.EyeHeight + 0.12f); var want = head + flat * new Vector3(0.6f * _side, 0.12f, -2.1f); var way = want - head;
            if (Physics.SphereCast(head, 0.18f, way.normalized, out var h, way.magnitude, Layers.MoveMask, QueryTriggerInteraction.Ignore)) want = head + way.normalized * Mathf.Max(0.3f, h.distance - 0.05f);
            var look = Quaternion.LookRotation(head + flat * Vector3.forward * 18f - want); transform.position = _fresh ? want : Smooth.Damp(transform.position, want, 0.05f, dt); transform.rotation = _fresh ? look : Smooth.Damp(transform.rotation, look, 0.06f, dt); _fov = Mathf.Lerp(62f, 48f, Subject.Gun.Ads);
        }
        void Vantage(float dt)
        {
            var at = (Subject.IsAlive ? Subject.EyePosition : Subject.transform.position) + Subject.Velocity * 0.15f; _look = _fresh || (_look - at).sqrMagnitude > 100f && !Subject.IsAlive ? at : Smooth.Damp(_look, at, 0.12f, dt); if (_shot == Shot.Shoulder) _spot = transform.position;
            transform.position = _spot; var d = _look - _spot; if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d); _fov = _shot == Shot.Vantage ? Mathf.Clamp(2f * Mathf.Atan(2.6f / Mathf.Max(1f, d.magnitude)) * Mathf.Rad2Deg, 18f, 55f) : 55f;
        }
    }
}
