using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>The view through a sniper scope: a full-screen canvas whose shader draws tube, glass, reticle and the eye-box shadow that lags behind a moving rifle.</summary>
    public class ScopeOverlay : MonoBehaviour, IScope
    {
        public Canvas Canvas; public RawImage Image; public Material Look;
        static readonly int Open = Shader.PropertyToID("_Open"), Eye = Shader.PropertyToID("_Eye"), Style = Shader.PropertyToID("_Style"), Fine = Shader.PropertyToID("_Fine");
        Material _own; Spring3 _eye; float _open;

        void Awake() { _own = new Material(Look); Image.material = _own; Canvas.enabled = false; }
        void OnDestroy() { if (_own) Destroy(_own); }

        public void Tick(WeaponDef def, float ads, float zoom, Vector2 turning, float dt)
        {
            var on = def && def.scopeOverlay ? Mathf.InverseLerp(def.scopeInAt - 0.045f, def.scopeInAt, ads) : 0f;
            if (on <= 0f) { if (Canvas.enabled) { Canvas.enabled = false; _eye = default; } return; }
            Canvas.enabled = true;
            // The eye never sits dead centre while the rifle swings; the dark crescent follows and settles.
            var to = Vector2.ClampMagnitude(turning * (zoom * 0.0011f), 0.13f); _eye.Step(new Vector3(-to.x, -to.y, 0f), 3.2f, 0.75f, dt);
            _own.SetFloat(Open, Mathf.Lerp(0.3f, 1f, Curve.OutQuad(Mathf.InverseLerp(def.scopeInAt - 0.045f, 0.95f, ads)))   /* a dark blink as the eye finds the glass */); Image.color = new Color(1f, 1f, 1f, on);
            _own.SetVector(Eye, _eye.Value); _own.SetFloat(Fine, zoom > 7f ? 1f : 0f); _own.SetFloat(Style, def.id switch { "warden" => 1f, "reaper" => 2f, _ => 0f });
        }
    }
}
