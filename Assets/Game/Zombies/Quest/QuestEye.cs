using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>One living eye in a painting. It follows whoever walks by, blinks, and looks away as soon as he aims at it. One shot puts it out.</summary>
    public class QuestEye : MonoBehaviour, IDamageable
    {
        const float Sees = 13f, Broad = 0.86f, High = 0.4f, Deep = 0.28f, Iris = 0.42f;      // as shares of the socket's width: the iris fills the slit between the lids, as with a living eye, or it stares like a doll's
        Transform _ball, _iris; Renderer _white; float _wide, _blink, _lid = 1f, _shy; Vector2 _look; Action _gone; bool _heard;
        public bool IsAlive { get; private set; } = true; public bool Shy => _shy > 0.5f; public Vector2 Looks => _look;

        /// <summary>at: the middle of the socket, turned like the picture (+Z out of the wall).</summary>
        public static QuestEye Make(Transform at, float wide, Action gone)
        {
            var s = at.lossyScale; var g = new GameObject("Eye") { layer = Layers.Default }; g.transform.SetParent(at, false); g.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
            var e = g.AddComponent<QuestEye>(); e._wide = wide; e._gone = gone; e._blink = Time.time + UnityEngine.Random.Range(1f, 6f); g.AddComponent<SphereCollider>().radius = Mathf.Max(0.1f, wide * 0.8f);      // larger than it looks: from the hip a pistol spreads that far at four metres
            e._ball = QuestArt.Block(g.transform, "Ball", PrimitiveType.Sphere, Vector3.zero, new Vector3(wide * Broad, wide * High, wide * Deep), new Color(0.5f, 0.44f, 0.34f)); e._white = e._ball.GetComponent<Renderer>();
            e._iris = QuestArt.Block(g.transform, "Iris", PrimitiveType.Sphere, new Vector3(0, 0, wide * 0.12f), new Vector3(wide * Iris, wide * High * 0.94f, wide * 0.09f), new Color(0.15f, 0.06f, 0.02f)); QuestArt.Block(e._iris, "Pupil", PrimitiveType.Sphere, new Vector3(0, 0, 0.35f), new Vector3(0.48f, 0.52f, 0.6f), Color.black);
            QuestArt.Glow(QuestArt.Block(e._iris, "Glint", PrimitiveType.Sphere, new Vector3(-0.16f, 0.2f, 0.62f), new Vector3(0.12f, 0.13f, 0.12f), new Color(0.5f, 0.46f, 0.4f)).GetComponent<Renderer>(), new Color(0.35f, 0.32f, 0.27f)); return e;
        }

        void Update()
        {
            var mode = ZombiesMode.Current; var dt = Time.deltaTime; if (!IsAlive || !mode || !mode.Hero || dt <= 0f) return;
            var hero = mode.Hero; var to = hero.EyePosition - transform.position; var far = to.magnitude; if (far > Sees) return; var now = Time.time;
            var aimed = Vector3.Angle(hero.AimDirection, -to) < (hero.Aimed > 0.4f ? 9f : 3.5f); _shy = Mathf.MoveTowards(_shy, aimed ? 1f : 0f, dt * (aimed ? 9f : 1.4f));
            if (Shy != _heard) { _heard = Shy; if (_heard) Services.Audio.PlayAt("quest/eye_move", transform.position); }
            var way = transform.InverseTransformDirection(to / far); var want = Vector2.ClampMagnitude(new Vector2(way.x, way.y) * 1.5f, 1f); if (_shy > 0.05f) want = Vector2.Lerp(want, new Vector2(want.x > 0f ? -1f : 1f, -0.35f), _shy);
            _look = Vector2.Lerp(want, _look, Mathf.Pow(0.5f, dt / 0.045f)); _iris.localPosition = new Vector3(_look.x * _wide * 0.2f, _look.y * _wide * 0.035f, _wide * (0.12f - 0.045f * _look.sqrMagnitude));
            if (now > _blink) { _lid = 0.06f; if (now > _blink + 0.11f) { _lid = 1f; _blink = now + UnityEngine.Random.Range(1.5f, 7f); } }
            _ball.localScale = new Vector3(_wide * Broad, _wide * High * _lid, _wide * Deep); _iris.localScale = new Vector3(_wide * Iris, _wide * High * 0.94f * _lid, _wide * 0.09f);
        }

        public void ApplyDamage(in DamageInfo d)
        {
            if (!IsAlive || !d.Attacker || !d.Attacker.IsLocalPlayer || d.Type is not (DamageType.Bullet or DamageType.Melee)) return;
            IsAlive = false; GetComponent<Collider>().enabled = false; Services.Audio.PlayAt("quest/eye_burst", transform.position); Services.Vfx.Blood(transform.position + transform.forward * 0.03f, transform.forward, -transform.forward, HitZone.Head, false);
            _iris.gameObject.SetActive(false); _ball.localScale = new Vector3(_wide, _wide * 0.7f, _wide * 0.1f); QuestArt.Glow(_white, Color.black, new Color(0.03f, 0.006f, 0.004f));
            // What runs down the paint.
            for (var i = 0; i < 2; i++) { var run = _wide * UnityEngine.Random.Range(1.2f, 3f); QuestArt.Block(transform, "Tear", PrimitiveType.Cube, new Vector3((i - 0.5f) * _wide * 0.4f, -run * 0.5f, 0.002f), new Vector3(_wide * 0.09f, run, 0.002f), new Color(0.16f, 0.01f, 0.008f)); }
            _gone();
        }
    }
}
