using UnityEngine;

namespace Hardscope
{
    /// <summary>The skeleton and renderers of one body. Any BodyAsset can be put on it.</summary>
    public class BodyRig : MonoBehaviour
    {
        public Transform[] bones;
        public SkinnedMeshRenderer[] lods;
        public LODGroup lodGroup;
        public BodyAsset Body { get; private set; }
        /// <summary>This body's own copy, so blood, burns and missing limbs stay personal.</summary>
        public Material Material { get; private set; }

        public Transform this[Bone b] => bones[(int)b];
        public Transform Root => transform;

        /// <summary>Puts a body on the skeleton. size multiplies its natural height.</summary>
        public void Wear(BodyAsset body, float size = 1f)
        {
            if (Body != body)
            {
                Body = body; var j = body.joints;
                for (var i = 1; i < bones.Length; i++) bones[i].localPosition = j[i] - j[ParentOf(i)];
                for (var i = 0; i < lods.Length; i++) lods[i].sharedMesh = body.lods[Mathf.Min(i, body.lods.Length - 1)];
                if (Material) Destroy(Material);
                Material = new Material(body.material); foreach (var r in lods) r.sharedMaterial = Material;
            }
            transform.localScale = Vector3.one * (body.scale * size);
        }

        public void ReferencePose() { for (var i = 0; i < bones.Length; i++) bones[i].localRotation = Quaternion.identity; bones[0].localPosition = Body.joints[0]; }
        /// <summary>What it carries or wears loose: seen and gone with the body.</summary>
        public readonly System.Collections.Generic.List<Renderer> Extra = new(); static MaterialPropertyBlock _faded;
        public void Show(bool on) { foreach (var r in lods) r.enabled = on; foreach (var r in Extra) if (r) { r.enabled = on; r.SetPropertyBlock(null); } }
        /// <summary>The body dissolves with the alpha of this colour.</summary>
        public void Fade(Color c) { Material.SetColor("_BaseColor", c); if (Extra.Count == 0) return; (_faded ??= new MaterialPropertyBlock()).SetColor("_BaseColor", c); foreach (var r in Extra) if (r) r.SetPropertyBlock(_faded); }
        public bool IsVisible { get { foreach (var r in lods) if (r.isVisible) return true; return false; } }

        int ParentOf(int i) { var p = bones[i].parent; for (var k = i - 1; k >= 0; k--) if (bones[k] == p) return k; return 0; }
        void OnDestroy() { if (Material) Destroy(Material); }
    }
}
