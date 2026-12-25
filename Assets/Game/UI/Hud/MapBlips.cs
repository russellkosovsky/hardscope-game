using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>Everything that moves on the minimap, in one mesh: teammates, enemies, you, and the bearing ring.</summary>
    public class MapBlips : MaskableGraphic
    {
        public struct Blip { public Vector2 Pos; public float Angle, Size; public Color C; public bool Arrow; }
        public readonly List<Blip> Blips = new(32); public float Yaw, Radius = 100;
        public override Material defaultMaterial => UiTheme.I ? UiTheme.I.shape : base.defaultMaterial;
        public override Texture mainTexture => Texture2D.whiteTexture;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Shape.Arc(vh, Vector2.zero, Radius, 1.6f, Style.Paper.A(0.55f));
            for (var i = 0; i < 36; i++) // every ten degrees, longer every thirty: bearings, fixed to the world
            {
                var a = i * Mathf.PI / 18 - Yaw; var major = i % 3 == 0; if (i == 0) continue; var d = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); var l = major ? 8f : 4.5f; Shape.Box(vh, d * (Radius - 1 - l * 0.5f), new Vector2(l, 1.5f), Style.Paper.A(major ? 0.6f : 0.32f), axis: d);
            }
            foreach (var b in Blips) if (b.Arrow) Arrow(vh, b); else { Shape.Box(vh, b.Pos, Vector2.one * (b.Size + 3), new Color(0, 0, 0, 0.6f * b.C.a), (b.Size + 3) * 0.5f); Shape.Box(vh, b.Pos, Vector2.one * b.Size, b.C, b.Size * 0.5f); }
        }
        static void Arrow(VertexHelper vh, in Blip b)
        {
            // A chevron from two slim boxes, with a dark edge.
            var f = new Vector2(Mathf.Sin(b.Angle), Mathf.Cos(b.Angle)); var r = new Vector2(f.y, -f.x); var s = b.Size;
            for (var pass = 0; pass < 2; pass++)
                for (var k = -1; k <= 1; k += 2) { var tip = b.Pos + f * s * 0.62f; var tail = b.Pos - f * s * 0.5f + r * (k * s * 0.46f); var d = tail - tip; var l = d.magnitude; Shape.Box(vh, (tip + tail) * 0.5f, new Vector2(l + (pass == 0 ? 3 : 0), s * 0.34f + (pass == 0 ? 3 : 0)), pass == 0 ? new Color(0, 0, 0, 0.55f * b.C.a) : b.C, 1, axis: d / l); }
        }
    }
}
