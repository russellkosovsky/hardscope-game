using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>
    /// The big portrait in the Cross Hall. When the clocks strike together it burns from the middle and gives free the niche with the lantern. Later, when somebody gets nowhere for long, the canvas is whole again and slowly shows another picture: the place where the next thing waits.
    /// </summary>
    public class QuestPortrait
    {
        static readonly int Burn_ = Shader.PropertyToID("_Burn"), Blend_ = Shader.PropertyToID("_Blend"), Place_ = Shader.PropertyToID("_PlaceMap");
        ZmSecret _s; MeshRenderer _canvas; Material _look; Transform _root; Light _glow; IAudioLoop _crackle; RenderTexture _picture; float _burn, _burnTo, _blend, _blendTo; string _shows; bool _own;
        public QuestMark Place { get; private set; } public bool Burnt => _burn > 0.95f; public bool Shows => _blendTo > 0f && _burnTo <= 0f; public string Showing => Shows ? _shows : null; public Renderer Canvas => _canvas;
        const float Wide = 1.8f, High = 2.4f, Low = 0.9f;

        public static QuestPortrait Create(ZmSecret s, QuestMark at) { var p = new QuestPortrait { _s = s, Place = at }; p.Build(); return p; }

        void Build()
        {
            _root = _s.Put(Place, "portrait"); var m = QuestArt.Model("Portrait", _root); var canvas = QuestArt.Part(m, "Canvas"); _canvas = canvas ? canvas.GetComponent<MeshRenderer>() : null;
            if (!m)
            {
                var mid = Low + High / 2f; foreach (var y in new[] { -1f, 1f }) QuestArt.Block(_root, "Frame", PrimitiveType.Cube, new Vector3(0, mid + y * (High / 2f + 0.06f), 0.05f), new Vector3(Wide + 0.24f, 0.12f, 0.09f), QuestArt.Brass); foreach (var x in new[] { -1f, 1f }) QuestArt.Block(_root, "Frame", PrimitiveType.Cube, new Vector3(x * (Wide / 2f + 0.06f), mid, 0.05f), new Vector3(0.12f, High, 0.09f), QuestArt.Brass);
                if (!Place.Real) QuestArt.Block(_root, "Back", PrimitiveType.Cube, new Vector3(0, mid, -0.2f), new Vector3(Wide, High, 0.02f), new Color(0.015f, 0.012f, 0.01f));
            }
            // The canvas burns and changes, so its material is its own.
            var look = ZmArt.Material("QuestCanvas"); if (!_canvas) _canvas = QuestArt.Flat(_root, "Canvas", new Vector3(0, Low + High / 2f, 0.035f), new Vector2(Wide, High), look ? look : QuestArt.Paint(new Color(0.16f, 0.11f, 0.08f)));
            if (look) { var had = _canvas.sharedMaterial; _look = new Material(look); if (had && had != look && had.HasProperty("_BaseMap") && had.GetTexture("_BaseMap")) _look.SetTexture("_BaseMap", had.GetTexture("_BaseMap")); _canvas.sharedMaterial = _look; _own = true; }
            _glow = QuestArt.Lamp(_root, new Vector3(0, Low + High / 2f, 0.7f), QuestArt.Ember, 0f, 9f); _glow.enabled = false; _s.Lantern.Hide(Place.Point(0f, 1.02f, Place.Real ? -0.2f : 0.12f), Place.Turn); QuestArt.Plate(_root, "The Keeper of the Fires\n<size=75%>1814</size>", new Vector3(0, 0.68f, 0.012f), 0.052f, new Vector2(0.66f, 0.15f));
        }

        /// <summary>From the middle outwards, in five seconds; the lantern stands behind it.</summary>
        public void Burn()
        {
            if (_burnTo > 0f) return; _burnTo = 1f; _blendTo = 0f; _shows = null; _glow.enabled = true; _crackle = Services.Audio.PlayLoop("quest/canvas_burn", _glow.transform.position);
        }
        /// <summary>The canvas is whole again and, so slowly that nobody sees it move, becomes a picture of this place.</summary>
        public void Reveal(QuestMark next)
        {
            if (_shows == next.Id) return; _shows = next.Id; Paint(next); _burnTo = 0f; _blendTo = 1f; if (_blend > 0.5f) _blend = 0.4f; Services.Audio.PlayAt("quest/hint_portrait", _glow.transform.position);
        }
        /// <summary>The lantern is in there: the way to it must be free.</summary>
        public void Clear() { if (_burnTo < 1f) Burn(); }

        /// <summary>One picture taken from where a person would stand before the thing.</summary>
        void Paint(QuestMark at)
        {
            if (!_picture) _picture = new RenderTexture(540, 720, 24, RenderTextureFormat.ARGBHalf) { name = "Portrait of a place" };
            var g = new GameObject("Painter"); var cam = g.AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 58f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 60f; cam.cullingMask = ~(1 << Layers.Viewmodel | 1 << Layers.Actor | 1 << Layers.Ragdoll | 1 << Layers.Player | 1 << 5); cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            // Small things from close by, the fountain from beyond its rim, a map that hangs on the wall straight on.
            var from = 0.4f; var small = at.Real && at.Size.x < 0.5f; var high = at.Id == "wallmap" ? 0f : at.Id == "watch" ? 1.22f : at.Size.y < 0.7f ? at.Size.y * 0.5f : 1.1f; var thing = at.At + Vector3.up * high; var way = at.Out * (small ? 0.9f : at.Radius > 2f && at.Real && at.Id == "fountain" ? at.Radius + 4f : 3f) + Quaternion.Euler(0, 90, 0) * at.Out * (small ? 0.12f : 0.7f) + Vector3.up * (small ? 0.4f : 0.55f); var far = Physics.SphereCast(thing + at.Out * from, small ? 0.05f : 0.2f, way.normalized, out var hit, way.magnitude, Layers.SightMask, QueryTriggerInteraction.Ignore) ? hit.distance : way.magnitude; g.transform.position = thing + at.Out * from + way.normalized * far; g.transform.LookAt(thing);
            var lamp = QuestArt.Lamp(g.transform, Vector3.zero, new Color(1f, 0.86f, 0.62f), 3f, 9f); cam.targetTexture = _picture; cam.Render(); cam.targetTexture = null; Object.Destroy(lamp.gameObject); Object.Destroy(g); if (_own) _look.SetTexture(Place_, _picture); else _canvas.sharedMaterial.mainTexture = _picture;
        }

        public void Tick(float dt)
        {
            if (_burn != _burnTo)
            {
                _burn = Mathf.MoveTowards(_burn, _burnTo, dt / (_burnTo > _burn ? 5f : 9f)); if (_own) _look.SetFloat(Burn_, _burn); _canvas.enabled = _burn < 0.98f && (_own || _burn < 0.5f); var hot = _burnTo > 0f ? Mathf.Sin(_burn * Mathf.PI) : 0f; _glow.intensity = 5f * hot * (0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 6f, 1f)); _glow.enabled = hot > 0.001f;
                if (_burn == _burnTo) { _crackle?.Stop(1.5f); _crackle = null; }
                // Free as soon as the hole is large enough for a hand.
            }
            if (_blend != _blendTo) { _blend = Mathf.MoveTowards(_blend, _blendTo, dt / 25f); if (_own) _look.SetFloat(Blend_, _blend); }
        }
        public void Close() { _crackle?.Stop(0.1f); if (_picture) { _picture.Release(); Object.Destroy(_picture); } if (_look) Object.Destroy(_look); }
    }
}
