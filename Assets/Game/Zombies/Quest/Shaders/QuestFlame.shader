// Tongues of flame, each one card that turns to the eye about its foot. The mesh gives the foot (position), the corner (uv) and in uv2 width, height and a number of its own.
Shader "Hardscope/Zombies/QuestFlame"
{
    Properties { [HDR] _Colour("Colour", Color) = (1,0.42,0.1,1) _Size("Size", Range(0,1)) = 1 _Seed("Seed", Float) = 0 _Bright("Brightness", Range(0,8)) = 2 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "IgnoreProjector"="True" }
        Blend One One ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma exclude_renderers gles3 glcore
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Colour; float _Size, _Seed; half _Bright;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float4 at : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float own : TEXCOORD1; };
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
            V Vert(A i)
            {
                V o; float own = i.at.z + _Seed; float3 foot = TransformObjectToWorld(i.p.xyz); float scale = length(TransformObjectToWorldDir(float3(0, 1, 0), false));
                float3 right = UNITY_MATRIX_V[0].xyz; right.y = 0; right = normalize(right + 1e-5); float tall = i.at.y * scale * _Size * (0.82 + 0.36 * Noise(float2(_Time.y * 2.7, own))), wide = i.at.x * scale * (0.45 + 0.55 * _Size);
                float3 up = float3(0, 1, 0); foot += right * ((i.uv.x - 0.5) * wide) + up * ((i.uv.y - 0.06) * tall); o.cs = TransformWorldToHClip(foot); o.uv = i.uv; o.own = own; return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float t = _Time.y, y = i.uv.y; float x = (i.uv.x - 0.5) * 2; x += (Noise(float2(y * 2.6 - t * 2.3, i.own)) - 0.5) * 1.15 * y * y + (Noise(float2(y * 7 - t * 4.4, i.own + 3)) - 0.5) * 0.35 * y;
                float w = 0.62 * sqrt(saturate(y * 3.2)) * pow(saturate(1 - y), 0.75); float d = abs(x) / max(w, 0.001); float body = saturate(1 - d) * smoothstep(1, 0.82, y); body = body * body * (3 - 2 * body);
                float core = saturate(1 - d * 1.9) * saturate(1 - y * 1.7) * smoothstep(0, 0.12, y); half3 c = _Colour.rgb; half3 hot = lerp(c, half3(1, 0.96, 0.88), 0.42);
                half3 o = c * body * 1.15 + hot * core * 1.5; o *= 1 - 0.55 * saturate(1 - y * 9); return half4(ClampExposed(o * _Bright * GetPreExposureMultiplier()), 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
