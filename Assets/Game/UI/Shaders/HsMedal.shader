// Struck metal catching the light once as it lands. uv1.xy = place on the medal, uv1.z = glint 0..1, uv1.w = flash to white.
Shader "Hardscope/UI/Medal"
{
    Properties { _MainTex ("", 2D) = "white" {} _StencilComp ("", Float) = 8 _Stencil ("", Float) = 0 _StencilOp ("", Float) = 0 _StencilWriteMask ("", Float) = 255 _StencilReadMask ("", Float) = 255 _ColorMask ("", Float) = 15 }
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
            struct appdata { float4 v : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float4 g : TEXCOORD1; float2 w : TEXCOORD2; };
            v2f vert(appdata i) { v2f o; o.pos = UnityObjectToClipPos(i.v); o.c = HsColor(i.c); o.uv = i.uv; o.g = i.uv1; o.w = i.v.xy; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float4 t = tex2D(_MainTex, i.uv); float s = i.g.x + i.g.y * 0.55, x = s - lerp(-0.45, 2.0, i.g.z); float lum = dot(t.rgb, float3(0.3, 0.6, 0.1));
                t.rgb *= i.c.rgb; t.rgb += (exp(-x * x * 55) * (0.10 + 1.5 * lum) + i.g.w * 0.9) * step(0.001, i.g.z + i.g.w); float a = t.a * i.c.a * HsClip(i.w); return float4(t.rgb * a, a);
            }
            ENDCG
        }
    }
}
