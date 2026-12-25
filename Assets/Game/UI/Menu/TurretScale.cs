using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>The elevation drum beside the main menu: one long mark per entry, short ones between, and an amber post that clicks from entry to entry.</summary>
    public class TurretScale : MaskableGraphic
    {
        public int Entries = 5; public float Spacing = 74; const int Sub = 6; public float At; float _drawn = -1;
        public override Material defaultMaterial => UiTheme.I ? UiTheme.I.shape : base.defaultMaterial;
        public override Texture mainTexture => Texture2D.whiteTexture;
        public void Step(float target, float dt) { At = Smooth.Damp(At, target, 0.028f, dt); if (Mathf.Abs(At - _drawn) > 0.002f) { _drawn = At; SetVerticesDirty(); } }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var r = rectTransform.rect; var px = canvas ? canvas.scaleFactor : 1; var minor = Mathf.Round(Spacing / Sub * px) / px; var top = r.yMax;
            for (var i = -Sub; i <= (Entries - 1) * Sub + Sub; i++) { var major = i >= 0 && i <= (Entries - 1) * Sub && i % Sub == 0; var d = Mathf.Abs(i / (float)Sub - At); var a = Mathf.Lerp(0.75f, 0.2f, Mathf.Clamp01(d / 2.2f)); var w = major ? 30f : i % 3 == 0 ? 17f : 11f; Shape.Snapped(vh, new Vector2(r.xMin + w * 0.5f, top - i / (float)Sub * Spacing), new Vector2(w, major ? 2.4f : 1.4f), Style.Paper.A(a)); }
            var y = top - At * Spacing; Shape.Snapped(vh, new Vector2(r.xMin - 10, y), new Vector2(76, 7), Style.Amber); Shape.Snapped(vh, new Vector2(r.xMin + 42, y), new Vector2(28, 1.6f), Style.Amber);
        }
    }
}
