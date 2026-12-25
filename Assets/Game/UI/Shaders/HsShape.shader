// Every flat shape in the interface: rounded boxes with borders, arcs and rings, pixel-snapped ticks and hairlines, gradients. Parameters live in the vertices, so everything batches.
// uv0 = offset from the centre, half size.  uv1 = radius | thickness, border, type, softness.  uv2 = second colour (linear).  uv3 = arc start, arc length, end fade, fill opacity.
// The vertex colour's alpha is only the CanvasGroup fade, so borders and gradients fade with their panel.
Shader "Hardscope/UI/Shape"
{
    Properties
    {
        [PerRendererData] _MainTex ("", 2D) = "white" {}
        _StencilComp ("", Float) = 8 _Stencil ("", Float) = 0 _StencilOp ("", Float) = 0 _StencilWriteMask ("", Float) = 255 _StencilReadMask ("", Float) = 255 _ColorMask ("", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend One OneMinusSrcAlpha ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile __ UNITY_UI_CLIP_RECT
            #include "HsUi.cginc"
            struct appdata { float4 v : POSITION; float4 c : COLOR; float4 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1; float4 uv2 : TEXCOORD2; float4 uv3 : TEXCOORD3; };
            struct v2f { float4 pos : SV_POSITION; float4 c : COLOR; float4 a : TEXCOORD0; float4 b : TEXCOORD1; float4 c2 : TEXCOORD2; float4 d : TEXCOORD3; float2 w : TEXCOORD4; };
            v2f vert(appdata i)
            {
                v2f o; o.c = HsColor(i.c); o.a = i.uv0; o.b = i.uv1; o.c2 = i.uv2; o.d = i.uv3; o.w = i.v.xy; o.pos = UnityObjectToClipPos(i.v);
                if (i.uv1.z > 1.5 && i.uv1.z < 2.5) // land on whole pixels so thin lines never blur or change weight
                {
                    float2 mid = i.v.xy - i.uv0.xy; float4 c = UnityObjectToClipPos(float4(mid, i.v.z, 1)), e = UnityObjectToClipPos(float4(mid + i.uv0.zw, i.v.z, 1)); float2 px = _ScreenParams.xy * 0.5;
                    float2 cp = (c.xy / c.w + 1) * px, h = abs(e.xy / e.w - c.xy / c.w) * px, size = max(1, round(h * 2)); float2 lo = floor(cp - size * 0.5 + 0.5);
                    float2 flip = float2(e.x > c.x ? 1 : -1, e.y > c.y ? 1 : -1); float2 s = step(0, i.uv0.xy * flip); o.pos.xy = ((lo + size * s) / px - 1) * o.pos.w;
                }
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float4 fill = float4(i.c.rgb, i.c.a * i.d.w), second = float4(i.c2.rgb, i.c2.a * i.c.a), col = fill; float type = i.b.z, cover;
                if (type > 2.5) { float t = saturate(i.a.x / (2 * i.a.z) + 0.5); t = i.b.x > 0.5 ? saturate(i.a.y / (2 * i.a.w) + 0.5) : t; t = t * t * (3 - 2 * t); col = lerp(fill, second, t); cover = 1; }
                else if (type > 1.5) cover = 1;
                else if (type > 0.5)
                {
                    float r = i.a.z - i.b.x * 0.5, l = length(i.a.xy), d = abs(l - r) - i.b.x * 0.5; float aa = max(fwidth(l), i.b.w); cover = saturate(0.5 - d / aa);
                    if (i.d.y < 6.28)
                    {
                        float h = i.d.y * 0.5, a = atan2(i.a.x, i.a.y) - (i.d.x + h); a = abs(a - 6.2831853 * round(a / 6.2831853)); float da = (a - h) * max(l, 1);
                        cover *= saturate(0.5 - da / max(aa, 1e-4)); if (i.d.z > 0) { float f = saturate((h - a) / (h * i.d.z)); cover *= f * f * (3 - 2 * f); }
                    }
                }
                else
                {
                    float2 q = abs(i.a.xy) - i.a.zw + i.b.x; float d = length(max(q, 0)) + min(max(q.x, q.y), 0) - i.b.x; float aa = max(fwidth(i.a.x) + fwidth(i.a.y), 1e-4) * 0.5; aa = max(aa, i.b.w);
                    cover = i.b.w > 0 ? smoothstep(0, 1, saturate(-d / aa)) : saturate(0.5 - d / aa);
                    if (i.b.y > 0) { float in01 = saturate(0.5 - (d + i.b.y) / aa); col = lerp(second, fill, in01); }
                }
                col.a *= cover * HsClip(i.w); return float4(col.rgb * col.a, col.a);
            }
            ENDCG
        }
    }
}
