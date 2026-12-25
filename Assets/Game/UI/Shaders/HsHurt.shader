// Full-screen injury: blood creeping in from the edges, a dark closing vignette and a brief flush on every hit. Thin film is bright and see-through, thick film nearly black.
Shader "Hardscope/UI/Hurt"
{
    Properties { _MainTex ("Blood", 2D) = "black" {} _Level ("Level", Range(0,1)) = 0 _Dark ("Vignette", Range(0,1)) = 0 _Hit ("Hit flush", Range(0,1)) = 0 _Gore ("Blood shown", Range(0,1)) = 1 _Tint ("Down", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "HsUi.cginc"
            sampler2D _MainTex; float _Level, _Dark, _Hit, _Gore, _Tint;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base i) { v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.uv = i.texcoord.xy; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float3 b = tex2D(_MainTex, i.uv).rgb; float2 p = i.uv * 2 - 1; float r = pow(pow(abs(p.x), 2.6) + pow(abs(p.y), 2.6), 1 / 2.6);
                float t = saturate((b.r - (1 - _Level) * 0.98) * 1.8) * _Gore; float a = 0.94 * (1 - exp(-9 * t)); float3 col = float3(0.150, 0.0035, 0.0025) * pow(1 - t, 2.2) + float3(0.016, 0.001, 0.001); col += 0.05 * saturate(b.g - 0.62) * float3(1, 0.5, 0.45) * t;
                float v = smoothstep(0.45, 1.25, r) * _Dark; float3 vc = lerp(float3(0.006, 0.004, 0.004), float3(0.09, 0.002, 0.002), _Tint);
                float h = smoothstep(0.55, 1.2, r) * _Hit * 0.42; float3 hc = lerp(float3(0.05, 0.05, 0.05), float3(0.22, 0.006, 0.004), _Gore);
                float4 c = float4(vc, 1) * v; c = float4(hc, 1) * h + c * (1 - h); c = float4(col, 1) * a + c * (1 - a); return c;
            }
            ENDCG
        }
    }
}
