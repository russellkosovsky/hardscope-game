// A frosted pane with weak light behind it. _Pass: where somebody stands behind it (0 = left out of sight, 1 = right out of sight), _Close: how near to the glass (0 a haze, 1 the hands on it), _Glow: the light. T_DreadShadow: eight steps of a walk, white = body.
Shader "Hardscope/Dread/Pane"
{
    Properties { [NoScaleOffset] _Shadow("Walk, 8 x 1", 2D) = "black" {} [NoScaleOffset] _Noise("Noise", 2D) = "grey" {} [HDR] _Light("Light behind", Color) = (0.36,0.42,0.34,1) _Pass("Pass", Float) = -1 _Close("Close", Range(0,1)) = 0.5 _Glow("Glow", Range(0,2)) = 1 _Way("Way", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _Light; float _Pass, _Close, _Glow, _Way;
        CBUFFER_END
        struct A { float3 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; };
        V Vert(A i) { V o; o.ws = TransformObjectToWorld(i.p); o.cs = TransformWorldToHClip(o.ws); o.uv = i.uv; o.n = TransformObjectToWorldNormal(i.n); return o; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Shadow); SAMPLER(sampler_Shadow); TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            half Body(float2 uv, float f, float lod) { if (uv.x < 0.01 || uv.x > 0.99 || uv.y > 0.995) return 0; uv.y = max(uv.y, 0.01); return SAMPLE_TEXTURE2D_LOD(_Shadow, sampler_Shadow, float2((fmod(f, 8) + uv.x) / 8, uv.y), lod).r; }
            half4 Frag(V i) : SV_Target
            {
                half frost = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.uv * float2(3.1, 5.3)).r, fine = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.uv * float2(17, 31)).r; float2 uv = i.uv + (fine - 0.5) * 0.03 * (1.4 - _Close); half dark = 0;
                if (_Pass > -0.5 && _Pass < 1.5) { float mid = lerp(-0.9, 1.9, _Pass); float2 b = float2((uv.x - mid) * 0.5 * _Way + 0.5, uv.y * 1.28); float f = _Pass * 14, r = lerp(0.030, 0.006, _Close), lod = lerp(4.2, 1.4, _Close); [unroll] for (int k = 0; k < 8; k++) { float w = k * 0.7854; float2 q = b + float2(cos(w), sin(w) * 0.5) * r * (0.5 + 0.5 * (k & 1)); dark += lerp(Body(q, floor(f), lod), Body(q, floor(f) + 1, lod), frac(f)); } dark = saturate(dark / 8) ; dark = saturate(dark * 1.25) * lerp(0.86, 0.985, _Close); }
                half grime = saturate(1.2 - 0.9 * frost) * smoothstep(0, 0.22, i.uv.y + 0.1 * frost) * smoothstep(0, 0.08, min(i.uv.x, 1 - i.uv.x) + 0.02); half middle = exp(-dot((i.uv - float2(0.5, 0.62)) * float2(1.6, 1.3), (i.uv - float2(0.5, 0.62)) * float2(1.6, 1.3)) * 3.2);
                half3 c = _Light.rgb * _Glow * (0.05 + 1.15 * middle) * grime * (1 - dark) * (0.82 + 0.36 * fine); float3 n = normalize(i.n);
                #if USE_CLUSTER_LIGHT_LOOP
                InputData inputData = (InputData)0; inputData.positionWS = i.ws; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                LIGHT_LOOP_BEGIN(0) Light l = GetAdditionalPerObjectLight(lightIndex, i.ws); c += 0.018 * (1 - 0.8 * dark) * l.color * min(l.distanceAttenuation, 1) * saturate(dot(n, l.direction)) * (0.6 + 0.4 * frost);
                LIGHT_LOOP_END
                #endif
                c += 0.012 * (1 - 0.8 * dark) * max(0, EvaluateAmbientProbe(n)); return half4(c, 1); // no fog here: its picture is not ready while solid things are drawn (it would be plain white), and they get theirs afterwards
            }
            ENDHLSL
        }
        Pass { Tags { "LightMode"="DepthOnly" } ColorMask R HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            half4 Depth(V i) : SV_Target { return i.cs.z; }
            ENDHLSL }
        Pass { Tags { "LightMode"="DepthNormals" } HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Normals
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
            half4 Normals(V i) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.n)), 0.3); }
            ENDHLSL }
    }
}
