using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The reward: the lantern as a weapon. On the tactical key (free in Zombies) it throws a wave of fire ahead that burns the ordinary dead to ash; then it gathers heat for a minute.</summary>
    public class QuestEmber : MonoBehaviour
    {
        public const float Rests = 60f, Reach = 13f, Half = 65f, Share = 0.22f; float _ready; bool _said; public bool Has { get; private set; } public bool Ready => Has && Time.time >= _ready; public int Burnt { get; private set; }

        public void Give() { if (Has) return; Has = true; _ready = Time.time; _said = true; GameEvents.Announce("THE EMBER", Bindings.Hint("tactical", "Q") + " sets it free", AnnounceKind.Good); Services.Audio.Play2D("quest/ember_ready"); }
        void OnEnable() => Local.SpareKey += Use; void OnDisable() { Local.SpareKey -= Use; HudState.Ember = -1f; }

        public void Use()
        {
            var m = ZombiesMode.Current; if (!Has || !m || !m.HeroUp) return; if (!Ready) { Services.Audio.Play2D(Cues.UiDeny, 0.6f); return; }
            _ready = Time.time + Rests; _said = false; Services.Audio.Play2D("quest/ember"); Services.Vfx.Shake(m.Hero.transform.position, 0.7f, 12f); StartCoroutine(Wave(m));
        }
        /// <summary>It runs out from the feet at 22 m/s; whoever it reaches burns at that moment.</summary>
        IEnumerator Wave(ZombiesMode m)
        {
            var from = m.Hero.transform.position + Vector3.up; var way = Vector3.ProjectOnPlane(m.Hero.AimDirection, Vector3.up).normalized; var fires = new System.Collections.Generic.List<QuestFire>(); var had = new System.Collections.Generic.HashSet<Actor>(); var r = 0f; var row = 1.5f;
            while (r < Reach)
            {
                r += 22f * Time.deltaTime; Burnt += QuestDead.Burn(from, r, Share, m.Hero, way, Half, had); while (row < r && row < Reach) { var n = Mathf.Min(6, 2 + (int)(row * 0.5f)); for (var i = 0; i < n; i++) { var d = Quaternion.Euler(0, Mathf.Lerp(-Half, Half, (i + 0.5f) / n) + Random.Range(-6f, 6f), 0) * way; if (Physics.Raycast(from, d, row, Layers.SightMask, QueryTriggerInteraction.Ignore)) continue; var at = from + d * row; if (!Physics.Raycast(at, Vector3.down, out var h, 2.5f, 1 << Layers.Default, QueryTriggerInteraction.Ignore)) continue; var f = QuestFire.Make(transform, Vector3.zero, Random.Range(1.1f, 1.9f), 4, 0.4f, QuestArt.Ember, i % 3 == 0 ? 5f : 0f, 7f); f.transform.position = h.point; f.Set(1f); fires.Add(f); } row += 2.3f; } yield return null;
            }
            yield return new WaitForSeconds(0.5f); foreach (var f in fires) f.Size = 0f; yield return new WaitForSeconds(1.2f); foreach (var f in fires) if (f) Destroy(f.gameObject);
        }
        void Update() { if (!Has) return; HudState.Ember = Mathf.Clamp01(1f - (_ready - Time.time) / Rests); if (Ready && !_said) { _said = true; Services.Audio.Play2D("quest/ember_ready"); } }
    }
}
