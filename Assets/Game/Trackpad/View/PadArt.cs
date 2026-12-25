using System;
using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>A canvas element whose content is drawn by code each time Redraw is called.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class PadArt : MaskableGraphic
    {
        /// <summary>Gets the pen and the size of the rect.</summary>
        public Action<PadPen, Vector2> Draw;
        public void Redraw() => SetVerticesDirty();
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear(); if (Draw == null) return; var r = rectTransform.rect; var scale = canvas ? canvas.scaleFactor : 1f; Draw(new PadPen(v, r.min, 1.1f / Mathf.Max(0.2f, scale), color.a), r.size);
        }
    }
}
