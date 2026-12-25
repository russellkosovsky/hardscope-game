using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A burning standard that the General has driven into the lawn. As long as it stands it calls the dead; two hands pull it out.</summary>
    public class QuestStandard : MonoBehaviour
    {
        const float Pull = 1.1f, Every = 9f; Action _gone; QuestFire _fire; IAudioLoop _loop; float _next, _born; string _zone; bool _out; Light _far;
        /// <summary>pulled: a hand has done it (not when it goes out by itself).</summary>
        public static QuestStandard Plant(ZmSecret s, Vector3 at, string zone, Action gone, Action<Vector3> pulled = null)
        {
            var g = new GameObject("Quest standard"); g.transform.SetParent(s.Mode.WorldRoot, false); g.transform.SetPositionAndRotation(at, Quaternion.Euler(4f, UnityEngine.Random.Range(0f, 360f), 3f)); var q = g.AddComponent<QuestStandard>(); q._gone = gone; q._zone = zone; var t = g.transform;
            if (!QuestArt.Model("Standard", t)) { QuestArt.Block(t, "Pole", PrimitiveType.Cylinder, new Vector3(0, 1.3f, 0), new Vector3(0.06f, 1.3f, 0.06f), QuestArt.Wood); QuestArt.Block(t, "Cloth", PrimitiveType.Cube, new Vector3(0.42f, 2.1f, 0), new Vector3(0.8f, 0.9f, 0.02f), new Color(0.35f, 0.04f, 0.03f)); }
            q._fire = QuestFire.Make(t, new Vector3(0.35f, 2f, 0), 1f, 5, 0.35f, QuestArt.Ember, 5f, 10f); q._fire.Set(1f); Services.Audio.PlayAt("quest/standard_plant", at + Vector3.up); q._loop = Services.Audio.PlayLoop("quest/standard_loop", at + Vector3.up * 2f); Services.Vfx.Dust(SurfaceType.Dirt, at, Vector3.up, 3f); q._born = Time.time; q._next = q._born + 3f;
            QuestSpot.On(t, "Pull", new Vector3(0, 1.1f, 0), new Vector3(1.4f, 2f, 1.4f), () => q._out ? null : "Pull it out", () => { pulled?.Invoke(q.transform.position); q.Out(); }, Pull); return q;
        }
        void Update()
        {
            if (_out) return; var up = Mathf.Clamp01((Time.time - _born) / 0.3f); transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, up);
            if (Time.time < _next || ZombiesMode.Current.Phase != MatchPhase.Playing) return; _next = Time.time + Every; if (ZombiesMode.Current.Undead.Alive.Count < 7) QuestDead.Call(1, _zone);
        }
        public void Out() { if (_out) return; _out = true; Services.Audio.PlayAt("quest/standard_pull", transform.position + Vector3.up); Services.Vfx.Dust(SurfaceType.Dirt, transform.position, Vector3.up, 3f); _loop?.Stop(0.2f); _loop = null; _gone(); Destroy(gameObject); }
        void OnDestroy() => _loop?.Stop(0.1f);
    }
}
