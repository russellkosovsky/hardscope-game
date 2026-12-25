using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>A medal or emblem that can glint.</summary>
    public class Medal : MaskableGraphic
    {
        Sprite _sprite; float _glint, _flash;
        public Sprite Sprite { get => _sprite; set { if (_sprite == value) return; _sprite = value; SetMaterialDirty(); SetVerticesDirty(); } }
        /// <summary>0..1 sweeps a highlight across. 0 and 1 are dark.</summary>
        public float Glint { get => _glint; set { if (Mathf.Approximately(_glint, value)) return; _glint = value; SetVerticesDirty(); } }
        public float Flash { get => _flash; set { if (Mathf.Approximately(_flash, value)) return; _flash = value; SetVerticesDirty(); } }
        public override Material defaultMaterial => UiTheme.I ? UiTheme.I.medal : base.defaultMaterial;
        public override Texture mainTexture => _sprite ? _sprite.texture : Texture2D.whiteTexture;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (!_sprite) return; var r = GetPixelAdjustedRect(); var s = Mathf.Min(r.width, r.height); r = new Rect(r.center - Vector2.one * s * 0.5f, Vector2.one * s); var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(_sprite);
            for (var i = 0; i < 4; i++)
            {
                var x = i > 1 ? 1f : 0f; var y = i == 1 || i == 2 ? 1f : 0f; var v = UIVertex.simpleVert; v.color = color; v.position = new Vector2(r.x + r.width * x, r.y + r.height * y);
                v.uv0 = new Vector2(Mathf.Lerp(uv.x, uv.z, x), Mathf.Lerp(uv.y, uv.w, y)); v.uv1 = new Vector4(x, y, _glint, _flash); vh.AddVert(v);
            }
            vh.AddTriangle(0, 1, 2); vh.AddTriangle(2, 3, 0);
        }
    }
}
