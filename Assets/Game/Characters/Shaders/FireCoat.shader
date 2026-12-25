// Flames that cling to a body: its own mesh once more, a little fatter, licking upward. Added to what is behind it.
Shader "Hardscope/FireCoat"
{
    Properties
    {
        [NoScaleOffset] _GrimeMap("Noise", 2D) = "black" {}
        [HDR] _Hot("Hot", Color) = (3.4, 1.05, 0.16, 1)
        [HDR] _Cool("Cool", Color) = (1.1, 0.13, 0.01, 1)
        _Strength("Strength", Range(0, 1)) = 1
        _Seed("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "Flames"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Hot, _Cool; float _Strength, _Seed;
            CBUFFER_END
            TEXTURE2D(_GrimeMap); SAMPLER(sampler_GrimeMap);
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; half3 n : TEXCOORD1; };
            V Vert(A i)
            {
                V o; float3 w = TransformObjectToWorld(i.p.xyz); float3 n = TransformObjectToWorldNormal(i.n); float t = _Time.y + _Seed * 17;
                float lick = 0.5 + 0.5 * sin(w.y * 9 - t * 9 + w.x * 7) * sin(w.x * 11 + w.z * 13 + t * 5);
                w += (n * (0.010 + 0.034 * lick) + float3(0, 0.13 * lick * lick * saturate(n.y + 0.7), 0)) * _Strength; o.w = w; o.n = n; o.p = TransformWorldToHClip(w); return o;
            }
            half4 Frag(V i) : SV_Target
            {
                clip(_Strength - 0.01); float t = _Time.y + _Seed * 17; float3 n = normalize(i.n); float3 a = abs(n); float2 uv = a.x > a.z ? i.w.zy : i.w.xy;
                half big = SAMPLE_TEXTURE2D(_GrimeMap, sampler_GrimeMap, uv * float2(0.62, 0.30) - float2(0.03 * sin(t), t * 0.42)).b, fine = SAMPLE_TEXTURE2D(_GrimeMap, sampler_GrimeMap, uv * float2(1.5, 0.70) - float2(0, t * 0.85)).b;
                half edge = 1 - saturate(dot(n, GetWorldSpaceNormalizeViewDir(i.w))); half f = big * 0.62 + fine * 0.38 + edge * 0.16 - 0.30; f = saturate((f - (1 - _Strength) * 0.6 - 0.20) * 2.9);
                half3 c = lerp(_Cool.rgb, _Hot.rgb, f * f) * f; half thin = 1 - smoothstep(0.72, 1.0, edge); return half4(c * (0.40 + 0.60 * edge) * (0.25 + 0.75 * thin), 0);      // no hard rim: flames fade out toward the outline
            }
            ENDHLSL
        }
    }
}
