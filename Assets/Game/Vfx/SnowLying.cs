using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// What lies on the ground, on hedges and roofs is ash in the night of 1814 and snow again afterwards (HouseMood). One in the scene. The materials themselves are changed, not copies of them: thousands of things share them. They get their colour back when the map goes.
    /// </summary>
    public class SnowLying : MonoBehaviour
    {
        [Tooltip("Materials that are snow, or have snow as their second layer")] public Material[] snow = Array.Empty<Material>();
        public Color ash = new(0.34f, 0.31f, 0.29f);
        static readonly int First = Shader.PropertyToID("_BaseColor"), Second = Shader.PropertyToID("_BaseColor2"); Color[] _was; int[] _slot; bool _burnt;

        void Awake() { _slot = Array.ConvertAll(snow, m => m && m.HasProperty(Second) && m.IsKeywordEnabled("_LAYER2") && !m.name.EndsWith("Lawn") ? Second : First); _was = new Color[snow.Length]; for (var i = 0; i < snow.Length; i++) _was[i] = snow[i] ? snow[i].GetColor(_slot[i]) : Color.white; }
        void Update() { var burnt = HouseMood.Now == HouseMood.Kind.Fire1814; if (burnt != _burnt) Turn(burnt); }
        void OnDisable() { if (_burnt) Turn(false); }
        void Turn(bool burnt) { _burnt = burnt; for (var i = 0; i < snow.Length; i++) if (snow[i]) snow[i].SetColor(_slot[i], burnt ? _was[i] * ash : _was[i]); }
    }
}
