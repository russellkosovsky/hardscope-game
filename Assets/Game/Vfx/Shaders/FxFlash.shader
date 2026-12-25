// Muzzle flashes. One channel of heat per texel becomes a white-hot core, a body of burning gas and nothing at the edge; with age the thin parts go first and the core cools.
// The mesh never changes after a shot (see FlashBatch): the shader ages it by the shot's own clock (_HsFxTime), so the first picture after a shot shows the flash at its hottest, at any frame rate.
Shader "Hardscope/Fx/Flash"
{
    Properties
    {
        [NoScaleOffset] _Heat("Heat, 4 x 4 cells", 2D) = "black" {}
        [HDR] _Core("White-hot gas", Color) = (12,9.6,6,1) // far above 1: the tone curve turns only that white
        [HDR] _Gas("Burning gas", Color) = (1.0,0.215,0.016,1) // not above 1: brighter means paler
        _Cover("Hides what is behind it", Range(0,1)) = 0.8
        _Cool("Core gone by this power of age", Range(1,8)) = 4
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Blend One OneMinusSrcAlpha, Zero OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Heat); SAMPLER(sampler_Heat); float _HsFxTime;
            CBUFFER_START(UnityPerMaterial)
            half4 _Core, _Gas; half _Cover, _Cool;
            CBUFFER_END
            // at: where the gas leaves the gun. quad: corner -1 to 1, cell (column -1 - x: mirrored). way: for a tongue the barrel, for a star which side is up; w = length of a tongue, 0 = star. time: birth, life, half width, roll. All in the space of the muzzle.
            struct A { float3 at : POSITION; half4 c : COLOR; float4 quad : TEXCOORD0; float4 way : TEXCOORD1; float4 time : TEXCOORD2; };
            struct V { float4 cs : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; half age : TEXCOORD1; };

            V Vert(A i)
            {
                V o; float age = (_HsFxTime - i.time.x) / i.time.y; float3 at = TransformObjectToWorld(i.at), way = normalize(mul((float3x3)UNITY_MATRIX_M, i.way.xyz)), eye = normalize(_WorldSpaceCameraPos - at);
                float grow = 1 + 0.28 * saturate(age); float3 side = cross(way, eye); side /= max(length(side), 1e-3);
                if (i.way.w > 0) at += way * ((i.quad.y * 0.5 + 0.5) * i.way.w * grow) + side * (i.quad.x * i.time.z);
                else { float s, c; sincos(i.time.w, s, c); float2 q = float2(i.quad.x * c - i.quad.y * s, i.quad.x * s + i.quad.y * c); at += (side * q.x + cross(eye, side) * q.y) * (i.time.z * grow); }
                o.cs = age >= 0 && age < 1 ? TransformWorldToHClip(at) : float4(2, 2, 2, 1); o.c = i.c; float left = i.quad.z < 0 ? -1 : 1; o.uv = (float2(left < 0 ? -1 - i.quad.z : i.quad.z, i.quad.w) + 0.5 + 0.5 * i.quad.xy * float2(left, -1)) * 0.25; o.uv.y = 1 - o.uv.y; o.age = age; return o;
            }

            half4 Frag(V i) : SV_Target
            {
                half s = SAMPLE_TEXTURE2D(_Heat, sampler_Heat, i.uv).r, gone = 0.95 * i.age, h = saturate((s * s - gone) / (1 - gone)), left = 1 - i.age * i.age * i.age;
                half hot = pow(saturate((h - 0.42) / 0.58), 2.2) * pow(1 - i.age, _Cool) * i.c.a, a = _Cover * smoothstep(0.03, 0.36, h) * left; clip(h - 0.01);
                half3 c = (_Gas.rgb * half3(1, 0.85 + 0.9 * h, 0.7 + h) * (smoothstep(0.02, 0.42, h) * left) + _Core.rgb * hot) * i.c.rgb; return half4(MixVolumetricFog(c, a, 1, true, i.cs), a);
            }
            ENDHLSL
        }
    }
}
