// Dry-brush strokes that draw themselves on. uv1.x = how much of the stroke is there, uv1.y = freshness (bright and wet just after it is made).
Shader "Hardscope/UI/Tally"
{
    Properties { _MainTex ("Strokes", 2D) = "black" {} _StencilComp ("", Float) = 8 _Stencil ("", Float) = 0 _StencilOp ("", Float) = 0 _StencilWriteMask ("", Float) = 255 _StencilReadMask ("", Float) = 255 _ColorMask ("", Float) = 15 }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile __ UNITY_UI_CLIP_RECT
            #include "HsUi.cginc"
            sampler2D _MainTex;
            struct appdata { float4 v : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 c : COLOR; float4 uv : TEXCOORD0; float2 w : TEXCOORD1; };
            v2f vert(appdata i) { v2f o; o.pos = UnityObjectToClipPos(i.v); o.c = HsColor(i.c); o.uv = float4(i.uv, i.uv1); o.w = i.v.xy; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float3 t = tex2D(_MainTex, i.uv.xy).rgb; float shown = i.uv.z >= 1 ? 1 : saturate((i.uv.z * 1.08 - t.g) * 14); float a = t.r * shown;
                float sh = tex2Dlod(_MainTex, float4(i.uv.xy, 0, 3.2)).r * (i.uv.z >= 1 ? 1 : shown); float3 col = i.c.rgb * lerp(0.62 + 0.55 * t.b, 1.5, i.uv.w * 0.8) + i.uv.w * float3(0.30, 0.05, 0.03);
                float4 c = float4(col, 1) * a; c.a += 0.55 * sh * (1 - a); return c * i.c.a * HsClip(i.w);
            }
            ENDCG
        }
    }
}
