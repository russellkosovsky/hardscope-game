using UnityEngine;

namespace Hardscope
{
    /// <summary>A handful of the General's fire: flies in an arc to where the hero stood, splashes, and burns there for four seconds.</summary>
    public class ZmBrand : MonoBehaviour
    {
        const int N = 3; const float Flight = 0.95f, Wide = 1.5f, Burns = 4f, Every = 0.5f;
        struct One { public Vector3 From, To; public float Lands, Next; public bool On, Down; public GameObject Fx; public IAudioLoop Crackle; public Transform Ball; }
        readonly One[] _all = new One[N]; ZmGeneral _by; ZombiesMode _mode; int _next;

        public static ZmBrand Create(ZmGeneral by, ZombiesMode mode) { var b = new GameObject("Brands").AddComponent<ZmBrand>(); b.transform.SetParent(mode.WorldRoot, false); b._by = by; b._mode = mode; for (var i = 0; i < N; i++) { b._all[i].Ball = new GameObject("Brand").transform; b._all[i].Ball.SetParent(b.transform, false); } return b; }

        public void Throw(Vector3 from, Vector3 to)
        {
            if (Physics.Raycast(to + Vector3.up * 0.6f, Vector3.down, out var h, 5f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) to = h.point; ref var o = ref _all[_next]; _next = (_next + 1) % N; Out(ref o);
            o.From = from; o.To = to; o.Lands = Time.time + Flight; o.On = true; o.Down = false; o.Ball.position = from; o.Fx = Services.Vfx.Play("boss/brand", from, Quaternion.identity, o.Ball); Services.Vfx.Play("boss/brand_mark", to + Vector3.up * 0.03f, Quaternion.identity);
        }

        public void Tick(float now)
        {
            for (var i = 0; i < N; i++)
            {
                ref var o = ref _all[i]; if (!o.On) continue;
                if (!o.Down)
                {
                    var t = 1f - (o.Lands - now) / Flight; if (t < 1f) { var p = Vector3.Lerp(o.From, o.To, t); p.y += 2.6f * 4f * t * (1f - t) * 0.5f; o.Ball.position = p; continue; }
                    o.Down = true; o.Next = now + Every; Quench(ref o); o.Ball.position = o.To; o.Fx = Services.Vfx.Play("boss/brand_ground", o.To, Quaternion.identity); o.Crackle = Services.Audio.PlayLoop(Cues.FireLoop, o.To); Services.Audio.PlayAt(WhCues.BrandLands, o.To); Services.Vfx.Shake(o.To, 0.4f, 12f); if (In(o, _mode.Hero.transform.position, 0.2f)) _by.Hurt(BossRules.Grasp, o.To + Vector3.up * 0.3f, 40f, DamageType.Fire); continue;
                }
                if (now >= o.Lands + Burns) { Out(ref o); continue; }
                if (now >= o.Next) { o.Next = now + Every; if (In(o, _mode.Hero.transform.position, 0f)) _by.Hurt(BossRules.Ember, o.To, 0f, DamageType.Fire, ZmHarm.Embers); }
            }
        }
        static bool In(in One o, Vector3 p, float more) { var d = p - o.To; var up = Mathf.Abs(d.y); d.y = 0f; return up < 1.3f && d.magnitude < Wide + more; }
        public bool Threatens(Vector3 p) { for (var i = 0; i < N; i++) if (_all[i].On && In(_all[i], p, 0.35f)) return true; return false; }
        static void Quench(ref One o) { if (o.Fx) { o.Fx.transform.SetParent(null); o.Fx.SetActive(false); } o.Fx = null; o.Crackle?.Stop(0.4f); o.Crackle = null; }
        static void Out(ref One o) { Quench(ref o); o.On = false; }
        public void Clear() { for (var i = 0; i < N; i++) Out(ref _all[i]); }
        void OnDestroy() => Clear();
    }
}
