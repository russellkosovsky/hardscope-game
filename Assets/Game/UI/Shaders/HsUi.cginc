// Shared by the interface shaders: clipping for scroll lists and the vertex colour convention of UGUI.
#include "UnityCG.cginc"
#include "UnityUI.cginc"
float4 _ClipRect; int _UIVertexColorAlwaysGammaSpace; float _UIMaskSoftnessX, _UIMaskSoftnessY;
float4 HsColor(float4 c) { if (_UIVertexColorAlwaysGammaSpace && !IsGammaSpace()) c.rgb = UIGammaToLinear(c.rgb); return c; }
float HsClip(float2 p)
{
#if UNITY_UI_CLIP_RECT
    float2 s = max(float2(_UIMaskSoftnessX, _UIMaskSoftnessY), 0.75); float2 m = saturate(min(p - _ClipRect.xy, _ClipRect.zw - p) / s); return m.x * m.y;
#else
    return 1;
#endif
}
