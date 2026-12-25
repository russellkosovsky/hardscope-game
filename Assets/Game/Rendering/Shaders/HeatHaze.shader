// Shimmer above hot ground, exhausts and fires. Put it on a quad or particle; it bends what is behind it. Needs the opaque texture; the Performance tier has none, so nothing is drawn there.
Shader "Hardscope/HeatHaze"
{
    Properties { [NoScaleOffset] _WorldNoise("Noise", 2D) = "grey" {} _Strength("Strength", Range(0,0.05)) = 0.008 _Scale("Noise size (m)", Float) = 1.2 _Speed("Rise (m/s)", Float) = 0.7 _Fade("Soft edge (m)", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Strength, _Scale, _Speed, _Fade;
            CBUFFER_END
            TEXTURE2D(_WorldNoise); SAMPLER(sampler_WorldNoise);
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; half a : TEXCOORD2; };
            float Wave(float2 p) { return SAMPLE_TEXTURE2D_LOD(_WorldNoise, sampler_WorldNoise, p * 0.35, 3).r; }  // blurred on purpose: sharp noise tears edges apart
            float _HsNoOpaque;
            V Vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.uv = i.uv; o.a = i.c.a; return o; }
            half4 Frag(V i) : SV_Target
            {
                float2 s = GetNormalizedScreenSpaceUV(i.cs); float eye = i.cs.w, behind = LinearEyeDepth(SampleSceneDepth(s), _ZBufferParams); float2 w = float2(dot(i.ws, UNITY_MATRIX_V[0].xyz), i.ws.y) / _Scale; float t = _Time.y * _Speed / _Scale;
                float2 n = float2(Wave(w - float2(0, t)) + Wave(w * 1.9 - float2(0.37, t * 1.6)), Wave(w + float2(0.51, 0.23 - t * 1.1)) + Wave(w * 2.1 + float2(0.11, 0.71 - t * 1.5))) - 1;
                float2 e = saturate((0.5 - abs(i.uv - 0.5)) * 5); half a = e.x * e.y * saturate((behind - eye) / _Fade) * i.a; clip(0.5 - _HsNoOpaque); float2 uv = s + n * _Strength * a;
                if (LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams) < eye) uv = s;  // do not smear things in front
                return half4(SampleSceneColor(uv), saturate(a * 4));
            }
            ENDHLSL
        }
    }
}
