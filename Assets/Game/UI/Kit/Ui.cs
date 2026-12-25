using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    public enum Face { Display, Text, Numerals }

    /// <summary>Builds interface parts in code. Positions are units (1/1080 of the height) from an anchor.</summary>
    public static class Ui
    {
        public static readonly Vector2 TopLeft = new(0, 1), Top = new(0.5f, 1), TopRight = new(1, 1), Left = new(0, 0.5f), Center = new(0.5f, 0.5f), Right = new(1, 0.5f), BottomLeft = Vector2.zero, Bottom = new(0.5f, 0), BottomRight = new(1, 0);

        public static Canvas Root(string name, int order, bool hudScale, bool input)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 }; var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order; Channels(c);
            var s = go.AddComponent<UiScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.useHudScale = hudScale; if (input) go.AddComponent<GraphicRaycaster>(); return c;
        }
        static void Channels(Canvas c) => c.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2 | AdditionalCanvasShaderChannels.TexCoord3;

        /// <summary>A nested canvas: things that change together rebuild together and leave the rest alone.</summary>
        public static RectTransform Group(Transform parent, string name) { var r = Fill(Rect(parent, name)); Channels(r.gameObject.AddComponent<Canvas>()); return r; }

        public static RectTransform Rect(Transform parent, string name) { var r = (RectTransform)new GameObject(name, typeof(RectTransform)) { layer = 5 }.transform; r.SetParent(parent, false); return r; }
        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null) => Rect(parent, name).Place(anchor, pos, size, pivot);
        public static RectTransform Place(this RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null) { r.anchorMin = r.anchorMax = anchor; r.pivot = pivot ?? anchor; r.anchoredPosition = pos; r.sizeDelta = size; return r; }
        public static RectTransform Fill(this RectTransform r, float l = 0, float b = 0, float rt = 0, float t = 0) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = Center; r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rt, -t); return r; }
        public static T Fill<T>(this T g, float l = 0, float b = 0, float rt = 0, float t = 0) where T : Graphic { g.rectTransform.Fill(l, b, rt, t); return g; }
        public static T Place<T>(this T g, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null) where T : Graphic { g.rectTransform.Place(anchor, pos, size, pivot); return g; }
        public static T Add<T>(Transform parent, string name, Color c) where T : Graphic { var go = Rect(parent, name).gameObject; go.AddComponent<CanvasRenderer>(); var g = go.AddComponent<T>(); g.color = c; g.raycastTarget = false; return g; }
        public static CanvasGroup Fader(this RectTransform r) => r.TryGetComponent<CanvasGroup>(out var g) ? g : r.gameObject.AddComponent<CanvasGroup>();

        public static Shape Box(Transform parent, string name, Color fill, float radius = 0, float border = 0, Color edge = default) { var s = Add<Shape>(parent, name, fill); s.Radius = radius; s.Border = border; s.Second = edge; return s; }
        /// <summary>Darkness with no edge to see: deepest in its middle, gone at its reach. Behind the HUD's own type, where the ground may be bright; most of it lies off the screen.</summary>
        public static Shape Shade(Transform parent, string name, float strength, Vector2 anchor, Vector2 middle, Vector2 reach) { var s = Add<Shape>(parent, name, Color.black.A(strength)); s.Cast(anchor, middle, reach); return s; }
        public static void Cast(this Shape s, Vector2 anchor, Vector2 middle, Vector2 reach) { s.Soft = s.Radius = reach.y; s.Place(anchor, middle, Vector2.one * (2 * reach.y), Center); s.rectTransform.localScale = new Vector3(reach.x / reach.y, 1, 1); } // a soft disc, stretched
        public static Shape Line(Transform parent, string name, Color c) { var s = Add<Shape>(parent, name, c); s.Type = Shape.Kind.Snapped; return s; }
        public static Shape Ring(Transform parent, string name, Color c, float thickness) { var s = Add<Shape>(parent, name, c); s.Type = Shape.Kind.Arc; s.Thickness = thickness; return s; }
        public static Shape Gradient(Transform parent, string name, Color from, Color to, bool vertical = false) { var s = Add<Shape>(parent, name, from); s.Type = Shape.Kind.Gradient; s.Second = to; s.Vertical = vertical; return s; }
        /// <summary>A small golden lozenge: here is something new.</summary>
        public static Shape Mark(Transform parent, Vector2 corner, Vector2 at) { var m = Box(parent, "New", new Color(0.98f, 0.76f, 0.28f), 1.5f, 2, Style.Ink); m.Place(corner, at, new Vector2(14, 14)); m.rectTransform.pivot = Center; m.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); return m; }
        public static Image Icon(Transform parent, string name, string icon, Color c) { var i = Add<Image>(parent, name, c); i.preserveAspect = true; i.SetIcon(icon); return i; }
        /// <summary>A dark edge around a pictogram that stands over the world without a plate. White on sand disappears otherwise.</summary>
        public static T Edge<T>(this T g, float strength = 0.55f, float width = 1.4f) where T : Graphic { var o = g.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, strength); o.effectDistance = new Vector2(width, -width); return g; }
        public static Shape Rimmed(this Shape s, float strength = 0.5f) { s.Rim = strength; return s; }
        public static void SetIcon(this Image i, string icon) => i.SetSprite(IconSet.Get(icon));
        public static void SetSprite(this Image i, Sprite s) { i.sprite = s; i.enabled = s; }

        /// <summary>The duplex rule, from the reticle of a hunting scope: a heavy post that thins to a hair. Marks headings and the current choice.</summary>
        public static RectTransform Duplex(Transform parent, string name, Color post, Color hair, float postLength = 44, float postHeight = 4)
        {
            var r = Rect(parent, name); var h = Line(r, "Hair", hair); h.Place(Left, new Vector2(postLength, 0), new Vector2(0, 1.2f), Left); h.rectTransform.anchorMax = Right; h.rectTransform.offsetMax = new Vector2(0, h.rectTransform.offsetMax.y);
            var p = Line(r, "Post", post); p.Place(Left, Vector2.zero, new Vector2(postLength, postHeight), Left); return r;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color c, Face face = Face.Text, TextAlignmentOptions align = TextAlignmentOptions.CaplineLeft, bool world = false, bool worn = false)
        {
            var t = Rect(parent, name).gameObject.AddComponent<TextMeshProUGUI>(); var th = UiTheme.I; t.font = face == Face.Display ? th.display : face == Face.Text ? th.text : th.numerals;
            var m = worn ? face == Face.Numerals ? th.numeralsWorn : face == Face.Display ? th.displayWorn : null : world ? face == Face.Display ? th.displayWorld : face == Face.Text ? th.textWorld : th.numeralsWorld : null; if (m) t.fontSharedMaterial = m;
            t.text = text; t.fontSize = size; t.color = c; t.alignment = align; t.raycastTarget = false; t.richText = false; t.parseCtrlCharacters = false; t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow; t.isTextObjectScaleStatic = false; return t;
        }
        static readonly int Spread = Shader.PropertyToID("_UnderlayDilate"), Blur = Shader.PropertyToID("_UnderlaySoftness"), Drop = Shader.PropertyToID("_UnderlayOffsetY"), Dark = Shader.PropertyToID("_UnderlayColor");
        /// <summary>A hard dark contour instead of the soft shadow, for the few words that stand in the middle of the picture on whatever is there: white sand, orange steel, sky.</summary>
        public static TextMeshProUGUI Contour(this TextMeshProUGUI t, float width = 0.62f) { var m = new Material(t.fontSharedMaterial); m.SetFloat(Spread, width); m.SetFloat(Blur, 0.12f); m.SetFloat(Drop, -0.08f); m.SetColor(Dark, new Color(0, 0, 0, 0.92f)); t.fontSharedMaterial = m; return t; }
        public static void Show(this Component c, bool on) { if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }
        public static void Alpha(this Graphic g, float a) { var c = g.color; if (Mathf.Abs(c.a - a) < 0.002f && a != 0 && a != 1 || c.a == a) return; c.a = a; g.color = c; }
        public static void Alpha(this CanvasGroup g, float a) { if (g.alpha != a) g.alpha = a; }
        /// <summary>The interface speaks in sentence case. Capitals are kept for names with figures in them (KR-74) and short codes.</summary>
        public static string Voice(string s)
        {
            if (string.IsNullOrEmpty(s) || s.Length < 4) return s; foreach (var w in s.Split(' ')) { bool letter = false, digit = false; foreach (var c in w) { if (char.IsLower(c)) return s; letter |= char.IsLetter(c); digit |= char.IsDigit(c); } if (letter && digit) return s; } s = char.ToUpperInvariant(s[0]) + s.Substring(1).ToLowerInvariant(); return s[^2] == ' ' ? s.Substring(0, s.Length - 1) + char.ToUpperInvariant(s[^1]) : s; // "We have B"
        }
        /// <summary>Silhouette for a weapon, or the pictogram of a killstreak that kills by itself.</summary>
        public static Sprite WeaponIcon(WeaponDef w) => !w ? null : w.icon ? w.icon : IconSet.Get(w.id);
        public static string Id(string s)
        {
            if (string.IsNullOrEmpty(s)) return ""; var b = new System.Text.StringBuilder(s.Length); foreach (var ch in s) if (char.IsLetterOrDigit(ch)) b.Append(char.ToLowerInvariant(ch)); return b.ToString();
        }
    }
}
