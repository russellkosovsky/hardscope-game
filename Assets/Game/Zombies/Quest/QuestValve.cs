using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>One of three old valves at the fountain. The one that has pressure gurgles, shakes and drips; a bullet (or a hand) bursts it and the basin shoots up. The other two only clank.</summary>
    public class QuestValve : MonoBehaviour, IDamageable
    {
        public bool IsAlive => true; public bool Works { get; private set; } public QuestMark At { get; private set; } Transform _wheel; Quaternion _home; Action<QuestValve> _burst; IAudioLoop _gurgle; Light _wet; float _clank; QuestFire _drip; int _shot;

        public static QuestValve Make(ZmSecret s, QuestMark m, Action<QuestValve> burst)
        {
            var t = s.Put(m, m.Id); var v = t.gameObject.AddComponent<QuestValve>(); v.At = m; v._burst = burst; var model = QuestArt.Model("Valve", t); v._wheel = QuestArt.Part(model, "Wheel"); var spout = QuestArt.Part(model, "Spout");
            if (!v._wheel) { QuestArt.Block(t, "Pipe", PrimitiveType.Cylinder, new Vector3(0, 0.45f, 0), new Vector3(0.2f, 0.45f, 0.2f), QuestArt.Iron); QuestArt.Block(t, "Arm", PrimitiveType.Cylinder, new Vector3(0, 0.75f, 0.12f), new Vector3(0.12f, 0.14f, 0.12f), QuestArt.Iron, new Vector3(90, 0, 0)); v._wheel = QuestArt.Pivot(t, "Wheel", new Vector3(0, 0.95f, 0)); QuestArt.Block(v._wheel, "Rim", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.42f, 0.025f, 0.42f), new Color(0.55f, 0.08f, 0.05f)); }
            v._home = v._wheel.localRotation; var solid = QuestArt.Solid(t, new Vector3(0, 0.55f, 0), new Vector3(0.45f, 1.1f, 0.45f)); solid.name = "Valve"; v._wet = QuestArt.Lamp(t, new Vector3(0, 1.1f, 0.3f), new Color(0.45f, 0.75f, 1f), 0f, 3.5f); v._wet.enabled = false; v._drip = QuestFire.Make(t, spout ? t.InverseTransformPoint(spout.position) : new Vector3(0, 1f, 0), 0.5f, 3, 0.08f, new Color(0.5f, 0.75f, 1f), 0f, 1f);
            QuestSpot.On(t, "Turn", new Vector3(0, 0.8f, 0), new Vector3(1.2f, 1.4f, 1.2f), () => v.Works ? "Turn the wheel" : null, () => v.Hit(), 0.6f); return v;
        }
        public void Set(bool works)
        {
            if (Works == works) return; Works = works; _wet.enabled = works; _drip.Size = works ? 0.7f : 0f; if (works) _gurgle = Services.Audio.PlayLoop("quest/valve_gurgle", transform.position + Vector3.up); else { _gurgle?.Stop(0.2f); _gurgle = null; }
        }
        public void ApplyDamage(in DamageInfo d) { if (d.Attacker && d.Attacker.IsUndead || d.ShotId != 0 && d.ShotId == _shot) return; _shot = d.ShotId; Hit(); }
        void Hit()
        {
            if (Works) { Set(false); Services.Audio.PlayAt("quest/valve_burst", transform.position + Vector3.up); Services.Vfx.Shake(transform.position, 0.5f, 12f); _burst(this); return; }
            if (Time.time < _clank) return; _clank = Time.time + 0.4f; Services.Audio.PlayImpact(SurfaceType.Metal, transform.position + Vector3.up);
        }
        void Update() { if (!Works) return; var t = Time.time; _wheel.localRotation = _home * Quaternion.Euler(2.5f * Mathf.Sin(t * 47f), 14f * Mathf.Sin(t * 5f), 2.5f * Mathf.Cos(t * 41f)); _wet.intensity = 1.4f + 0.7f * Mathf.Sin(t * 6f); }
        void OnDestroy() => _gurgle?.Stop(0.1f);
    }
}
