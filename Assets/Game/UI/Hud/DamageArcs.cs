using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>Arcs around the crosshair that point at whoever is hurting you, and keep pointing as you turn.</summary>
    public class DamageArcs : MaskableGraphic
    {
        /// <summary>By = who did it, only the id: the fighter itself, kept here, kept its guns and skins in memory through the menus.</summary>
        struct Hit { public Vector3 From; public float Born, Strength; public EntityId By; }
        readonly Hit[] _hits = new Hit[6]; readonly float[] _angles = new float[6]; bool _any; const float Life = 1.5f;
        public override Material defaultMaterial => UiTheme.I ? UiTheme.I.shape : base.defaultMaterial;
        public override Texture mainTexture => Texture2D.whiteTexture;

        public void Add(Actor by, Vector3 from, float damage)
        {
            var who = by ? by.GetEntityId() : default; var slot = 0; for (var i = 0; i < _hits.Length; i++) { if (by && _hits[i].By == who && Time.time - _hits[i].Born < Life) { slot = i; break; } if (_hits[i].Born < _hits[slot].Born) slot = i; }
            _hits[slot] = new Hit { By = who, From = from, Born = Time.time, Strength = Mathf.Clamp(damage / 45f, 0.45f, 1f) }; _any = true;
        }
        public void Wipe() { for (var i = 0; i < _hits.Length; i++) _hits[i].Born = -99; if (_any) SetVerticesDirty(); _any = false; }
        public void Track(Camera cam)
        {
            if (!_any) return; var live = false; var t = cam.transform; var f = t.forward; f.y = 0; if (f.sqrMagnitude < 1e-4f) f = t.up; var yaw = Mathf.Atan2(f.x, f.z);
            for (var i = 0; i < _hits.Length; i++) { if (Time.time - _hits[i].Born > Life) continue; live = true; var d = _hits[i].From - t.position; _angles[i] = Mathf.Atan2(d.x, d.z) - yaw; }
            _any = live; SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (var i = 0; i < _hits.Length; i++)
            {
                var age = Time.time - _hits[i].Born; if (age > Life) continue; var a = (1 - Ease.Ramp(age, 0.7f, Life)) * _hits[i].Strength; var pop = 1 - Ease.Out(age / 0.12f); var len = 0.62f; var r = 178f + 26f * pop; var s = _angles[i] - len * 0.5f;
                Shape.Arc(vh, Vector2.zero, r, 18, new Color(0, 0, 0, 0.4f * a), s - 0.02f, len + 0.04f, 0.85f); Shape.Arc(vh, Vector2.zero, r, 10 + 6 * pop, Style.Foe.A(a * 0.95f), s, len, 0.8f);
            }
        }
    }
}
