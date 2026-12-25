// Snow round the eye, placed by the GPU alone. HouseWeather moves it (_HsSnowOff) and gives the picture of the roofs. In a storm it also blows through the rooms. _Veil: size of the space, and how much larger the flakes are.
Shader "Hardscope/Dread/Snow"
{
    Properties { _Color("Colour", Color) = (0.93,0.95,1,1) [NoScaleOffset] _Shapes("Shapes", 2D) = "white" {} _Veil("Space, size", Vector) = (15,9,15,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+14" }
        Blend One OneMinusSrcAlpha, Zero OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color; float4 _Veil;
            CBUFFER_END
            TEXTURE2D(_Shapes); SAMPLER(sampler_Shapes); TEXTURE2D(_HsSnowRoof); float4 _HsSnowRect, _HsSnowHeight, _HsSnowOff, _HsSnowMix, _HsSnowWind; // mix: how many, storm, 1814, seconds
            struct A { float3 p : POSITION; float2 uv : TEXCOORD0; float2 d : TEXCOORD1; }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; half glow : TEXCOORD1; };
            float Roof(float2 xz) { float2 u = (xz - _HsSnowRect.xy) * _HsSnowRect.zw; if (any(u < 0) || any(u >= 1)) return -1000; return _HsSnowHeight.x - LOAD_TEXTURE2D_LOD(_HsSnowRoof, uint2(u * _HsSnowHeight.y), 0).r; }
            V Vert(A i)
            {
                V o; float3 cam = _WorldSpaceCameraPos, box = _Veil.xyz; float s = i.d.x, t = _HsSnowMix.w, storm = _HsSnowMix.y; float3 q = i.p * box + _HsSnowOff.xyz * (0.75 + 0.5 * s); q += (1 - 0.6 * storm) * 0.35 * float3(sin(t * 0.9 + i.p.x * 50), 0.3 * sin(t * 1.3 + i.p.y * 50), cos(t * 0.8 + i.p.z * 50)); float3 rel = frac((q - cam) / box) - 0.5, at = cam + rel * box; float dist = length(rel * box);
                bool open = at.y > Roof(at.xz) - 0.05, on = i.d.y < _HsSnowMix.x && (open || i.d.y < 0.85 * storm); float size = (0.011 + 0.016 * i.p.x * i.p.x) * _Veil.w * (1 + 0.7 * storm); size = max(size, dist * 0.0019); float a = smoothstep(0.35, 1.3, dist) * smoothstep(0.5, 0.36, length(rel.xz)) * (_Veil.w > 2 ? smoothstep(5, 9, dist) * 0.8 : 1);
                float3 look = normalize(cam - at), v = _HsSnowWind.xyz, along = normalize(v - look * dot(v, look) + 1e-4), side = cross(along, look); float2 e = i.uv - 0.5; float3 ws = at + side * e.x * size + along * e.y * size * (1 + storm * 5); o.cs = on && a > 0.01 ? TransformWorldToHClip(ws) : float4(2, 2, 2, 1);
                float3 L = open ? EvaluateAmbientProbe(float3(0, 1, 0)) * 2.2 + _MainLightColor.rgb * 0.55 : float3(0.17, 0.185, 0.205) * storm + max(0, EvaluateAmbientProbe(float3(0, 1, 0))) * 0.6;
                #if USE_CLUSTER_LIGHT_LOOP
                if (on) { InputData inputData = (InputData)0; inputData.positionWS = at; float2 sc = o.cs.xy / max(o.cs.w, 1e-3) * 0.5 + 0.5;
                #if UNITY_UV_STARTS_AT_TOP
                sc.y = 1 - sc.y;
                #endif
                inputData.normalizedScreenSpaceUV = saturate(sc);
                LIGHT_LOOP_BEGIN(0)
                    Light l = GetAdditionalPerObjectLight(lightIndex, at); L += l.color * min(l.distanceAttenuation, 2) * 0.5;
                LIGHT_LOOP_END }
                #endif
                bool ember = _HsSnowMix.z > 0.5 && frac(s * 37.7) < 0.07; o.c = half4(_Color.rgb * L * (_HsSnowMix.z > 0.5 ? 0.35 : 1), _Color.a * a); o.glow = ember ? 5 * (0.6 + 0.4 * sin(t * 7 + s * 90)) : 0; o.uv = i.uv * 0.25 + float2(0, 0.75); return o;
            }
            half4 Frag(V i) : SV_Target { half a = SAMPLE_TEXTURE2D(_Shapes, sampler_Shapes, i.uv).a; a = saturate(a * a * 1.6) * i.c.a; clip(a - 0.004); half3 c = (i.c.rgb + i.glow * half3(1, 0.3, 0.05)) * a; return half4(MixVolumetricFog(c, a, 1, true, i.cs), a); }
            ENDHLSL
        }
    }
}
