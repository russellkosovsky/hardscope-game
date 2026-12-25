using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Fonts, materials and textures of the interface. Built by Hardscope/UI/Build Assets.</summary>
    public class UiTheme : ScriptableObject
    {
        [Header("Archivo: condensed for display, wider for reading, tabular numerals")]
        public TMP_FontAsset display, text, numerals;
        [Header("With a soft shadow, for text directly over the world")]
        public Material displayWorld, textWorld, numeralsWorld;
        [Header("Chipped, for Zombies")]
        public Material displayWorn, numeralsWorn;
        [Header("Shapes and pictures")]
        public Material shape, medal, tally, hurt, map;
        public Texture2D strokes, blood;
        [Tooltip("Picture of the firing range for the loading card. The maps' own are in the MapCatalog")] public Sprite range;
        static UiTheme _i;
        public static UiTheme I => _i ? _i : _i = Resources.Load<UiTheme>("UiTheme");
    }
}
