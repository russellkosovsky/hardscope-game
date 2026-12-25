using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>What one renderer of a weapon wears before and after The Forge.</summary>
    [Serializable]
    public struct ForgeSkin
    {
        public Renderer renderer;
        public Material[] standard, forged;

        public static void Apply(ForgeSkin[] skins, bool upgraded)
        {
            if (skins == null) return;
            foreach (var s in skins) if (s.renderer) s.renderer.sharedMaterials = upgraded ? s.forged : s.standard;
        }
    }
}
