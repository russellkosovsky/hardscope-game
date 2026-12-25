using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>The few canvas helpers this module needs. Text uses the project's default font asset, which is the interface's reading face.</summary>
    static class PadUi
    {
        public static Canvas Canvas(string name, int order, Transform under = null)
        {
            var go = new GameObject(name) { layer = 5 }; if (under) go.transform.SetParent(under, false); var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order; c.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
            var s = go.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1600, 1080); s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; return c;
        }
        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)) { layer = 5 }.transform; r.SetParent(parent, false); r.anchorMin = r.anchorMax = anchor; r.pivot = pivot ?? anchor; r.anchoredPosition = pos; r.sizeDelta = size; return r;
        }
        public static RectTransform Fill(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 0.5f); r.offsetMin = r.offsetMax = Vector2.zero; return r; }
        public static PadArt Art(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, System.Action<PadPen, Vector2> draw) { var a = Rect(parent, name, anchor, pos, size).gameObject.AddComponent<PadArt>(); a.raycastTarget = false; a.Draw = draw; return a; }
        public static TextMeshProUGUI Text(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, float points, Color c, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, FontStyles style = FontStyles.Normal, string text = "")
        {
            var t = Rect(parent, name, anchor, pos, size).gameObject.AddComponent<TextMeshProUGUI>(); t.fontSize = points; t.color = c; t.alignment = align; t.fontStyle = style; t.raycastTarget = false; t.text = text; t.lineSpacing = -6; t.textWrappingMode = TextWrappingModes.Normal; t.richText = false; return t;
        }
        /// <summary>Sets a heading in the interface's display face. It belongs to another module, so it is taken from what is loaded already; without it the reading face stays, in bold.</summary>
        public static void Heading(TMP_Text t, float points)
        {
            if (!_display) foreach (var f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>()) if (f.name == "HS-Display") _display = f;
            if (!_display || t.font == _display) return; t.font = _display; t.fontStyle = FontStyles.Normal; t.fontSize = points;
        }
        static TMP_FontAsset _display;
        /// <summary>Runs while the game is paused, and in step with scripted runs.</summary>
        public static float Delta => Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        public static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        /// <summary>0 before a, 1 after b, smooth between.</summary>
        public static float Ramp(float t, float a, float b) => Ease((t - a) / Mathf.Max(0.0001f, b - a));
        /// <summary>1 between a and b with soft shoulders.</summary>
        public static float Hold(float t, float a, float b, float soft = 0.1f) => Ramp(t, a, a + soft) * (1 - Ramp(t, b, b + soft));
    }
}
