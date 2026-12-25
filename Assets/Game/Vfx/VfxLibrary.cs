using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Everything the effects service needs, written by FxBuilder to Resources/VfxLibrary.</summary>
    public class VfxLibrary : ScriptableObject
    {
        [Serializable] public struct ShellKind { public string id; public Mesh mesh; public Material material; public bool shotgun; }
        [Serializable] public struct SurfaceFx { public SurfaceType surface; public string burst; public Color tint; [Tooltip("Set in the impact atlas, -1 = no mark")] public int marks; public Vector2 size; public bool upright; }
        /// <summary>How one class of gun flashes. FlashBatch draws it.</summary>
        [Serializable] public struct FlashKind
        {
            public string id; [Tooltip("First star in T_FxFlash, counted along the rows, and how many there are to choose from")] public int cell, cells; [Tooltip("Width of the star in metres")] public float star; [Tooltip("Degrees a star may be turned either way")] public float roll;
            [Tooltip("Flames along the barrel")] public int tongues; [Tooltip("Their length in metres")] public float tongue; [Tooltip("Degrees off the barrel")] public float spread; [Tooltip("Brightness of the white core")] public float heat; [Tooltip("Light it throws, 1 = rifle")] public float light; public Color color; [Tooltip("Raises dust when fired close to the ground")] public bool dust;
        }
        [Tooltip("Pooled copies")] public FxEffect[] effects = Array.Empty<FxEffect>();
        [Tooltip("One shared copy each")] public FxEffect[] bursts = Array.Empty<FxEffect>();
        public SurfaceFx[] surfaces = Array.Empty<SurfaceFx>();
        public ShellKind[] shells = Array.Empty<ShellKind>();
        [Tooltip("RainWeather, for maps and tests")] public GameObject rain;
        public FlashKind[] flashes = Array.Empty<FlashKind>();
        public Material flash, tracer, trail, impactMarks, splatMarks, glassMarks;
    }
}
