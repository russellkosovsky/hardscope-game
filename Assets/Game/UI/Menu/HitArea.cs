using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>An invisible surface that catches the pointer, so targets can be larger than what is drawn.</summary>
    public class HitArea : Graphic { public override void SetMaterialDirty() { } public override void SetVerticesDirty() { } protected override void OnPopulateMesh(VertexHelper vh) => vh.Clear(); }
}
