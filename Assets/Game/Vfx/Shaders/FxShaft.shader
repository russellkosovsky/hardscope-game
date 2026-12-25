// Soft light shaft for an open cone or a slab: bright inside, no hard edge, drifting dust. For windows, lamps in fog, the weapon crate.
Shader "Hardscope/Fx/Shaft"
{
    Properties { [HDR] _Color("Colour", Color) = (1,0.8,0.5,1) [NoScaleOffset] _Noise("Noise", 2D) = "grey" {} _Soft("Soft distance (m)", Float) = 0.6 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" }
        Blend One One ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color; float _Soft;
            CBUFFER_END
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; };
            V Vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.uv = i.uv; o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 Frag(V i) : SV_Target
            {
                float3 v = _WorldSpaceCameraPos - i.ws; float d = length(v); half rim = abs(dot(normalize(i.n), v / d)); half n = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(dot(i.ws.xz, float2(0.7, 0.4)), i.ws.y) * 0.17 + _Time.y * float2(0.013, -0.02)).r;
                half a = rim * rim * rim * pow(saturate(1 - i.uv.y), 1.5) * (0.6 + 0.8 * n) * saturate((LinearEyeDepth(LoadSceneDepth(uint2(i.cs.xy)), _ZBufferParams) - i.cs.w) / _Soft) * saturate(d * 0.8 - 0.3); return half4(_Color.rgb * a, 0);
            }
            ENDHLSL
        }
    }
}
