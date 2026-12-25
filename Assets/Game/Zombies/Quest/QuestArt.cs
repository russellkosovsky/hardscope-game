using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Hardscope
{
    /// <summary>
    /// How the things of the secret look: models from Resources/Zm/Quest_(name), with named parts that turn; where one is missing, plain shapes of the right size with the same parts, so that every step can be played on a grey map.
    /// Words are TextMesh Pro in the world, with a type of 1814 (Resources/Zm/Fell).
    /// </summary>
    public static class QuestArt
    {
        public static readonly Color Red = new(1f, 0.16f, 0.07f), Green = new(0.16f, 1f, 0.3f), Blue = new(0.2f, 0.42f, 1f), Gold = new(1f, 0.68f, 0.18f), Ember = new(1f, 0.42f, 0.1f), Iron = new(0.13f, 0.12f, 0.11f), Wood = new(0.2f, 0.11f, 0.06f), Stone = new(0.42f, 0.4f, 0.37f), Brass = new(0.55f, 0.4f, 0.16f), Paper = new(0.78f, 0.68f, 0.5f), Ink = new(0.05f, 0.035f, 0.02f);
        /// <summary>The colours of the four rooms, in the order of SecretPlan.Hearths.</summary>
        public static readonly Color[] Rooms = { Red, Green, Blue, Gold };

        /// <summary>The model, or null: then the caller builds shapes with Block.</summary>
        public static Transform Model(string name, Transform parent)
        {
            var prefab = ZmArt.Find("Quest_" + name); if (!prefab) return null; var g = Object.Instantiate(prefab, parent, false); g.name = name; g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; return g.transform;
        }
        public static Transform Part(Transform of, string name) { if (!of) return null; foreach (var t in of.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t; return null; }

        static readonly Dictionary<Color, Material> Plain = new();
        public static Material Paint(Color c) { if (!Plain.TryGetValue(c, out var m) || !m) Plain[c] = m = ZmArt.Tinted(c); return m; }

        public static Transform Block(Transform parent, string name, PrimitiveType shape, Vector3 at, Vector3 size, Color c, Vector3 euler = default)
        {
            var g = GameObject.CreatePrimitive(shape); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(parent, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(euler); g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = Paint(c); return g.transform;
        }
        public static Transform Pivot(Transform parent, string name, Vector3 at) { var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = at; return t; }

        static Mesh _sheet;
        /// <summary>One square metre standing up, its picture seen from +Z.</summary>
        public static Mesh Sheet()
        {
            if (_sheet) return _sheet; _sheet = new Mesh { name = "Sheet", vertices = new[] { new Vector3(0.5f, -0.5f), new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) }, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
            _sheet.triangles = new[] { 0, 1, 2, 0, 2, 3 }; _sheet.RecalculateNormals(); if (_sheet.normals[0].z < 0f) { _sheet.triangles = new[] { 0, 2, 1, 0, 3, 2 }; _sheet.RecalculateNormals(); } _sheet.RecalculateTangents(); _sheet.RecalculateBounds(); return _sheet;
        }
        public static MeshRenderer Flat(Transform parent, string name, Vector3 at, Vector2 size, Material m)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = at; g.transform.localScale = new Vector3(size.x, size.y, 1f); g.AddComponent<MeshFilter>().sharedMesh = Sheet(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; return r;
        }

        /// <summary>Nobody walks through it, the dead go round it, bullets know what it is made of.</summary>
        public static GameObject Solid(Transform parent, Vector3 centre, Vector3 size)
        {
            var g = new GameObject("Solid") { layer = Layers.Default }; g.transform.SetParent(parent, false); var b = g.AddComponent<BoxCollider>(); b.center = centre; b.size = size; var o = g.AddComponent<NavMeshObstacle>(); o.shape = NavMeshObstacleShape.Box; o.center = centre; o.size = size; o.carving = true; o.carveOnlyStationary = true; return g;
        }

        public static Light Lamp(Transform parent, Vector3 at, Color c, float intensity, float range)
        {
            var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(parent, false); l.transform.localPosition = at; l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None; return l;
        }

        static TMP_FontAsset _type, _hand;
        /// <summary>As somebody wrote it: the slanted letters.</summary>
        public static TextMeshPro Written(this TextMeshPro t) { if (!_hand) _hand = Resources.Load<TMP_FontAsset>("Zm/FellItalic"); if (_hand) t.font = _hand; return t; }
        /// <summary>A box as wide and high as this, for text of several lines that begins at its top.</summary>
        public static TextMeshPro Boxed(this TextMeshPro t, float wide, float high) { t.rectTransform.sizeDelta = new Vector2(wide, high); return t; }
        static TMP_FontAsset Type() { if (_type) return _type; _type = Resources.Load<TMP_FontAsset>("Zm/Fell"); if (!_type) foreach (var f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>()) if (!_type || f.name.Contains("Text")) _type = f; return _type; }

        /// <summary>Everything written in the world. The shader of letters knows no fog, so in the storm HouseWeather takes them back with the distance.</summary>
        public static readonly List<TextMeshPro> Said = new();
        /// <summary>Words that can be read from +Z. size: height of a line in metres; width: where it breaks.</summary>
        public static TextMeshPro Words(Transform parent, string text, Vector3 at, float size, float width, Color c, TextAlignmentOptions how = TextAlignmentOptions.Center)
        {
            var g = new GameObject("Words"); g.transform.SetParent(parent, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); var t = g.AddComponent<TextMeshPro>(); if (Type()) t.font = Type();
            // One point of a font is a tenth of a unit in the world.
            t.fontSize = size * 10f; t.color = c; t.alignment = how; t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Overflow; t.rectTransform.sizeDelta = new Vector2(width, size * 1.5f); t.text = text; t.renderer.shadowCastingMode = ShadowCastingMode.Off; Said.RemoveAll(x => !x); Said.Add(t); return t;
        }

        /// <summary>A little brass plate with engraved words.</summary>
        public static void Plate(Transform parent, string text, Vector3 at, float size, Vector2 plate) { Block(parent, "Plate", PrimitiveType.Cube, at, new Vector3(plate.x, plate.y, 0.014f), new Color(0.62f, 0.47f, 0.2f)); Words(parent, text, at + Vector3.forward * 0.0085f, size, plate.x, new Color(0.07f, 0.045f, 0.02f)); }

        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), Base = Shader.PropertyToID("_BaseColor"); static MaterialPropertyBlock _block;
        /// <summary>Makes a part shine in this colour, without a material of its own.</summary>
        public static void Glow(Renderer r, Color c, Color? body = null) { if (!r) return; _block ??= new MaterialPropertyBlock(); _block.Clear(); _block.SetColor(Emission, c); if (body.HasValue) _block.SetColor(Base, body.Value); r.SetPropertyBlock(_block); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Plain.Clear(); Said.Clear(); _sheet = null; _type = _hand = null; _block = null; }
    }
}
