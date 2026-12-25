// All particles. Premultiplied, so one material can hold soot and fire at once: _Glow colours come from the heat channel, body colour from tint x light.
// Vertex streams (set by FxBuilder): Position, Color, UV, UV2, AnimBlend, AgePercent, StableRandomX, SizeX.
Shader "Hardscope/Fx/Particle"
{
    Properties
    {
        _BaseMap("Sheet", 2D) = "white" {}
        [KeywordEnum(Mask, Heat, Normal)] _Pack("Sheet channels", Float) = 0
        [HDR] _Tint("Tint", Color) = (1,1,1,1)
        [HDR] _Hot("Hottest", Color) = (1,0.82,0.5,1)
        [HDR] _Warm("Middle", Color) = (1,0.42,0.09,1)
        [HDR] _Cool("Coolest", Color) = (0.7,0.09,0.01,1)
        _Heat("Heat brightness", Float) = 0
        _HeatFade("Heat gone by age", Range(0.05,2)) = 2
        _Additive("Additive", Range(0,1)) = 0
        _Lit("Lit", Range(0,1)) = 1
        _Bump("Relief", Range(0,2)) = 1
        _Through("Sun glows through", Range(0,2)) = 0.5
        _Gloss("Wet shine", Range(0,2)) = 0
        _Erode("Dissolve with age", Range(0,1)) = 0
        _Thin("Thin out edges", Range(1,3)) = 1
        [Toggle(_SOFT)] _SoftOn("Soft against walls", Float) = 1
        _Soft("Soft distance (m)", Float) = 0.4
        _Near("Fade near camera (m)", Float) = 0.3
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("ZTest", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "PreviewType"="Plane" }
        Blend One OneMinusSrcAlpha, Zero OneMinusSrcAlpha ZWrite Off Cull Off ZTest [_ZTest]
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _PACK_MASK _PACK_HEAT _PACK_NORMAL
            #pragma shader_feature_local_fragment _SOFT
            #pragma multi_compile_vertex _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_vertex _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_vertex _ PROBE_VOLUMES_L1
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _Tint, _Hot, _Warm, _Cool; float _Soft, _Near; half _Heat, _HeatFade, _Additive, _Lit, _Bump, _Through, _Gloss, _Erode, _Thin;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; float4 d : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; float4 d : TEXCOORD1; float3 ws : TEXCOORD2; half3 sun : TEXCOORD3; half3 sky : TEXCOORD4; };

            V Vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.c = i.c; o.uv = i.uv; o.d = i.d; o.sun = 0; o.sky = 1;
                if (_Lit > 0)
                {
                    float3 v = GetWorldSpaceNormalizeViewDir(o.ws); Light l = GetMainLight(TransformWorldToShadowCoord(o.ws, false), true, false); o.sun = l.color * l.shadowAttenuation;
                    float3 n = normalize(v + float3(0, 0.8, 0)), gi;
                    #if defined(PROBE_VOLUMES_L1)
                    float4 occ = 1; if (_EnableProbeVolumes) { EvaluateAdaptiveProbeVolume(o.ws, n, v, 0xFFFFFFFFu, gi, occ); o.sun *= lerp(1, occ.x, saturate(length(o.ws - _WorldSpaceCameraPos) / 60)); } else gi = EvaluateAmbientProbe(n);
                    #else
                    gi = EvaluateAmbientProbe(n);
                    #endif
                    o.sky = max(gi, 0);
                    #if USE_CLUSTER_LIGHT_LOOP
                    InputData inputData = (InputData)0; inputData.positionWS = o.ws; float2 s = o.cs.xy / max(o.cs.w, 1e-3) * 0.5 + 0.5;
                    #if UNITY_UV_STARTS_AT_TOP
                    s.y = 1 - s.y;
                    #endif
                    inputData.normalizedScreenSpaceUV = saturate(s);
                    LIGHT_LOOP_BEGIN(0)
                        Light a = GetAdditionalPerObjectLight(lightIndex, o.ws); o.sky += a.color * min(a.distanceAttenuation, 4) * 0.35;
                    LIGHT_LOOP_END
                    #endif
                }
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                half4 t = lerp(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy), SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.zw), i.d.x);
                half a = t.a, light = 1, heat = 0; half3 n = half3(0, 0, 1);
                #if defined(_PACK_MASK)
                a *= a;
                #elif defined(_PACK_HEAT)
                light = t.r; heat = t.g;
                #elif defined(_PACK_NORMAL)
                light = t.r; n.xy = (t.gb * 2 - 1) * _Bump; n.z = sqrt(saturate(1 - dot(n.xy, n.xy)) + 0.05);
                #endif
                a = saturate((a - i.d.y * _Erode) / max(1 - i.d.y * _Erode, 0.05)); a = pow(a, _Thin); half cover = a * i.c.a * _Tint.a; float3 toEye = _WorldSpaceCameraPos - i.ws; float dist = length(toEye), eye = i.cs.w;
                #ifdef _SOFT
                cover *= saturate((LinearEyeDepth(LoadSceneDepth(uint2(i.cs.xy)), _ZBufferParams) - eye) / _Soft);
                #endif
                cover *= saturate((eye - _Near * 0.3) / max(_Near, 0.001)); clip(cover - 0.002);
                half3 body = i.c.rgb * _Tint.rgb;
                if (_Lit > 0)
                {
                    float3 v = toEye / dist, dx = ddx(i.ws), dy = ddy(i.ws); float2 ux = ddx(i.uv.xy), uy = ddy(i.uv.xy); float3 T = normalize((dx * uy.y - dy * ux.y) * sign(ux.x * uy.y - uy.x * ux.y) + 1e-7), B = cross(v, T);
                    if (dot(B, dy * ux.x - dx * uy.x) * (ux.x * uy.y - uy.x * ux.y) < 0) B = -B;
                    float3 N = normalize(T * n.x + B * n.y + v * n.z); half3 L = _MainLightPosition.xyz; half wrap = saturate(dot(N, L) * 0.6 + 0.4); half glow = _Through * pow(saturate(dot(-v, L)), 6) * (1 - 0.7 * a);
                    half3 lit = i.sun * (wrap * wrap * 0.75 + glow) + i.sky * (0.72 + 0.28 * N.y); half3 h = normalize(v + L); half3 shine = _Gloss * (pow(saturate(dot(N, h)), 60) * i.sun * 2 + pow(1 - saturate(dot(N, v)), 3) * i.sky);
                    body = lerp(body, body * lit * lerp(0.35, 1, light) + shine, _Lit);
                }
                half3 fire = 0;
                if (_Heat > 0) { half h = heat * saturate(1 - i.d.y / _HeatFade); fire = (h < 0.45 ? lerp(0, _Cool.rgb, h / 0.45) : h < 0.8 ? lerp(_Cool.rgb, _Warm.rgb, (h - 0.45) / 0.35) : lerp(_Warm.rgb, _Hot.rgb, (h - 0.8) / 0.2)) * h * h * _Heat; body *= 1 - saturate(h * 1.2); }
                half3 c = (body + fire) * cover; cover *= 1 - _Additive;
                return half4(MixVolumetricFog(c, cover, _Additive > 0.5 ? 2 : 1, _Additive <= 0.5, i.cs), cover);
            }
            ENDHLSL
        }
    }
}
