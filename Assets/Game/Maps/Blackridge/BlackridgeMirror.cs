using System.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Hardscope
{
    /// <summary>
    /// Wet cobbles and puddles mirror a picture of the yard that was taken in the dark. When the house has light, the game takes that picture again, once: one side of the cube per frame, without the living, the dead and the rain.
    /// Put it into the space whose probe is meant. Nothing runs before or after.
    /// </summary>
    public class BlackridgeMirror : MonoBehaviour
    {
        [Tooltip("Seconds after a relay has closed. Every further relay starts them again")] public float after = 3.2f;
        float _due = -1f; RenderTexture _seen;

        void OnEnable() => GameEvents.MomentHappened += Heard;
        void OnDisable() => GameEvents.MomentHappened -= Heard;
        void OnDestroy() { if (_seen) { _seen.Release(); Destroy(_seen); } }
        void Heard(MomentEvent e) { if (e.Kind == WorldMoment.PowerBank) _due = Time.time + after; }
        void Update() { if (_due < 0f || Time.time < _due) return; _due = -1f; StartCoroutine(Look()); }

        IEnumerator Look()
        {
            ReflectionProbe mine = null; var least = float.MaxValue; foreach (var p in FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Exclude)) { var s = p.bounds.size; if (p.bounds.Contains(transform.position) && s.x * s.y * s.z < least) { least = s.x * s.y * s.z; mine = p; } }
            if (!mine || _seen) yield break;
            _seen = new RenderTexture(mine.resolution, mine.resolution, GraphicsFormat.B10G11R11_UFloatPack32, GraphicsFormat.None) { name = "YardWithLight", dimension = TextureDimension.Cube, useMipMap = true, autoGenerateMips = false };
            // A second probe looks, the first one shows: so nothing is black in between.
            var eye = new GameObject("Mirror").AddComponent<ReflectionProbe>(); eye.transform.position = mine.transform.position; eye.size = Vector3.zero; eye.importance = 0; eye.mode = ReflectionProbeMode.Realtime; eye.refreshMode = ReflectionProbeRefreshMode.ViaScripting; eye.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            eye.resolution = mine.resolution; eye.hdr = true; eye.farClipPlane = mine.farClipPlane; eye.nearClipPlane = mine.nearClipPlane; eye.cullingMask = 1 << Layers.Default; eye.shadowDistance = 0f; eye.realtimeTexture = _seen;
            var id = eye.RenderProbe(_seen); while (eye && !eye.IsFinishedRendering(id)) yield return null;
            if (mine) { mine.customBakedTexture = _seen; mine.mode = ReflectionProbeMode.Custom; } if (eye) Destroy(eye.gameObject);
        }
    }
}
