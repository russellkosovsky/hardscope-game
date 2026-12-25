using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// Which part of a walking horde leaves garbage: seventeen of the dead go round, and one part after the other is switched off. Bytes a picture, read from the heap, because the finished game has no counter for it.
    ///   python3 -I Tools/app.py play HordeWaste .swarm/waste --seconds 240 -- -hsMap ZM_WhiteHouse
    /// </summary>
    public class HordeWaste : Scenario
    {
        public override MatchConfig Config => ZmKit.Real();
        class Nothing : IAudioService, IAudioLoop
        {
            public void PlayAt(string c, Vector3 p, float v, float pi, Transform f) { } public void Play2D(string c, float v, float p) { } public IAudioLoop PlayLoop(string c, Vector3 p, Transform f, float v) => this; public void PlayShot(WeaponDef w, Vector3 p, bool f, bool s, bool u) { } public void PlayFootstep(SurfaceType s, Vector3 p, float l, bool f) { } public void PlayImpact(SurfaceType s, Vector3 p) { } public void PlayMusic(string c, float f) { } public void SetMuffle(float m) { } public void Stop(float f) { } public void Set(float v, float p) { }
        }
        public override IEnumerator Run(ScenarioRunner t)
        {
            yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && ZombiesMode.Current.Hero, 60, "a night begins"); var m = ZombiesMode.Current; m.StopAllCoroutines(); ZmBosses.Quiet = true; m.Undead.ClearAll(); ((PlayerActor)m.Hero).Invulnerable = true; yield return new WaitForSeconds(3);
            float each = 0; IEnumerator Look(string what) { for (var k = 0; k < 3; k++) { GC.Collect(); yield return null; yield return null; var times = GC.CollectionCount(0); var from = GC.GetTotalMemory(false); var n = 0; for (var end = Time.time + 4; Time.time < end; n++) yield return null; if (GC.CollectionCount(0) != times) continue; each = (GC.GetTotalMemory(false) - from) / (float)n; break; } t.Log($"garbage, {what,-46}: {each,6:0} bytes a picture"); }
            yield return Look("nobody there"); var empty = each; while (m.Undead.Alive.Count < 17 && m.Undead.Spawn(UndeadKind.Walker, 1e6f, UndeadGait.Walk)) { } yield return new WaitForSeconds(4); yield return Look("seventeen walk"); var full = each;
            var bodies = m.Undead.Alive.SelectMany(z => z.GetComponentsInChildren<MonoBehaviour>()).Where(b => b.GetType().Name == "UndeadBody").ToArray(); var anims = m.Undead.Alive.Select(z => z.GetComponentInChildren<Animator>()).Where(a => a).ToArray(); var audio = Services.Audio; Services.Audio = new Nothing(); yield return Look("without any sound"); Services.Audio = audio;
            foreach (var b in bodies) b.enabled = false; yield return Look("bodies without Update and LateUpdate"); foreach (var b in bodies) b.enabled = true;
            foreach (var a in anims) a.enabled = false; yield return Look("animators off"); foreach (var a in anims) a.enabled = true;
            // What one call leaves behind, for whatever a voice does while it plays.
            var g = new GameObject("Call"); var src = g.AddComponent<AudioSource>(); var lpf = g.AddComponent<AudioLowPassFilter>(); var clip = Resources.FindObjectsOfTypeAll<AudioClip>().First(c => c.length > 0.1f); src.clip = clip; src.volume = 0; var sum = 0f;
            void Call(string what, Action<int> one) { one(0); GC.Collect(); var from = GC.GetTotalMemory(false); for (var k = 0; k < 4000; k++) one(k); t.Log($"garbage, one call of {what,-34}: {(GC.GetTotalMemory(false) - from) / 4000f:0.0} bytes"); }
            Call("nothing", k => { }); Call("isPlaying", k => sum += src.isPlaying ? 1 : 0); Call("spatialBlend, read", k => sum += src.spatialBlend); Call("spatialBlend, set", k => src.spatialBlend = k & 1); Call("spread, set", k => src.spread = k % 90); Call("volume, set", k => src.volume = (k & 1) * 0.001f); Call("pitch, read", k => sum += src.pitch); Call("cutoffFrequency, set", k => lpf.cutoffFrequency = 5000 + k); Call("panStereo, set", k => src.panStereo = k & 1); Call("reverbZoneMix, set", k => src.reverbZoneMix = k & 1); Call("priority, set", k => src.priority = k % 100); Call("ignoreListenerPause, set", k => src.ignoreListenerPause = (k & 1) == 0); Call("bypassReverbZones, set", k => src.bypassReverbZones = (k & 1) == 0); Call("loop, read", k => sum += src.loop ? 1 : 0); Call("clip, set", k => src.clip = clip); Call("Play and Stop", k => { src.Play(); src.Stop(); }); Call("PlayAt of a footstep", k => Services.Audio.PlayFootstep(SurfaceType.Wood, m.Hero.transform.position + Vector3.right * 3, 0.5f, false)); Object.Destroy(g);
            yield return Look("seventeen walk, again"); t.Expect(full - empty < 300, $"seventeen of the dead leave hardly any garbage ({full - empty:0} bytes a picture)");
        }
    }
}
