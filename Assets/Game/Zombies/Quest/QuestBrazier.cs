using UnityEngine;

namespace Hardscope
{
    /// <summary>One of the four fires round the stone. Three blows of the dead put it out, each takes a third of it; what is left grows back slowly. A hand lights it again.</summary>
    public class QuestBrazier : MonoBehaviour
    {
        const float Blow = 0.34f, Mends = 0.035f, HoldToLight = 0.7f;
        public float Left { get; private set; } public bool Burns => Left > 0f; public bool Guarded { get; private set; } public QuestMark At { get; private set; } QuestFire _fire; IAudioLoop _low; System.Action _lit;

        public static QuestBrazier Make(ZmSecret s, QuestMark m, System.Action lit)
        {
            var t = s.Put(m, m.Id); var b = t.gameObject.AddComponent<QuestBrazier>(); b.At = m; b._lit = lit; var model = QuestArt.Model("Brazier", t); var bowl = QuestArt.Part(model, "Bowl"); if (!model) { QuestArt.Block(t, "Foot", PrimitiveType.Cylinder, new Vector3(0, 0.4f, 0), new Vector3(0.12f, 0.4f, 0.12f), QuestArt.Iron); QuestArt.Block(t, "Bowl", PrimitiveType.Cylinder, new Vector3(0, 0.84f, 0), new Vector3(0.62f, 0.07f, 0.62f), QuestArt.Iron); }
            b._fire = QuestFire.Make(t, bowl ? t.InverseTransformPoint(bowl.position) : new Vector3(0, 0.88f, 0), 0.85f, 6, 0.2f, QuestArt.Ember, 4.5f, 8f); QuestArt.Solid(t, new Vector3(0, 0.45f, 0), new Vector3(0.55f, 0.9f, 0.55f));
            QuestSpot.On(t, "Light", new Vector3(0, 0.9f, 0), new Vector3(1.3f, 1.5f, 1.3f), () => b.Guarded && !b.Burns ? "Light it again" : null, () => { b.Light(); b._lit?.Invoke(); }, HoldToLight); return b;
        }
        public void Light() { Left = 1f; Guarded = true; _fire.Set(1f); Services.Audio.PlayAt("quest/brazier_light", transform.position + Vector3.up); Warn(false); }
        /// <summary>One of the dead has struck at it.</summary>
        public void Struck()
        {
            if (!Burns || !Guarded) return; Left -= Blow; Services.Vfx.Dust(SurfaceType.Dirt, transform.position + Vector3.up * 0.9f, Vector3.up, 2f); if (Left > 0.02f) { Warn(true); return; }
            Left = 0f; _fire.Set(0f); Warn(false); Services.Audio.PlayAt("quest/brazier_out", transform.position + Vector3.up); Services.Audio.PlayAt("quest/sigh", transform.position + Vector3.up, 0.8f);
        }
        void Warn(bool on) { if (on == (_low != null)) return; if (on) _low = Services.Audio.PlayLoop("quest/brazier_low", transform.position + Vector3.up); else { _low.Stop(0.3f); _low = null; } }
        public void Rest(bool burning) { Guarded = false; Warn(false); Left = burning ? 1f : 0f; _fire.Set(Left); }
        void Update() { if (!Burns || !Guarded) return; Left = Mathf.Min(1f, Left + Mends * Time.deltaTime); _fire.Size = 0.25f + 0.75f * Left; if (Left > 0.8f) Warn(false); }
        void OnDestroy() => _low?.Stop(0.1f);
    }
}
