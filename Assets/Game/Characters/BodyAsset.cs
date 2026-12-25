using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>One body: meshes per LOD, where its joints sit, the pieces that can come off, and its material. Made by CharacterBuild.</summary>
    [PreferBinarySerialization]
    public class BodyAsset : ScriptableObject
    {
        public Mesh[] lods;
        [Tooltip("Reference-pose joint positions, by Bone")] public Vector3[] joints;
        [Tooltip("True size: bodies are stored with equal leg length so every clip fits, and scaled back by this")] public float scale = 1f;
        public Material material;
        public Severed[] severed = Array.Empty<Severed>();

        [Serializable] public struct Severed { public int part; public Mesh mesh; public Vector3 at; }

        public bool TryGetSevered(int part, out Severed s) { foreach (var x in severed) if (x.part == part) { s = x; return true; } s = default; return false; }
    }
}
