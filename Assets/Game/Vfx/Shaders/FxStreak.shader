// Tracers and sniper vapour lines. The mesh never changes after a shot: the vertex shader moves the streak from the shot's own clock (_HsFxTime).
Shader "Hardscope/Fx/Streak"
{
    Properties { [Toggle(_TRAIL)] _Trail("Vapour line instead of tracer", Float) = 0 [NoScaleOffset] _Noise("Noise", 2D) = "grey" {} }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" }
        Blend One OneMinusSrcAlpha, Zero OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _TRAIL
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise); float _HsFxTime;
            struct A { float3 corner : POSITION; float4 from : TEXCOORD0; float4 to : TEXCOORD1; float4 p : TEXCOORD2; float4 c : COLOR; };  // from.w speed, to.w length, p = birth, width, seed, life
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; float3 k : TEXCOORD1; float3 ws : TEXCOORD2; };
            V Vert(A i)
            {
                V o; float age = _HsFxTime - i.p.x; float3 d = i.to.xyz - i.from.xyz; float len = max(length(d), 0.01); d /= len; float head, tail, fade = 1;
                #ifdef _TRAIL
                head = min(len, age * i.from.w); tail = 0; fade = saturate(1 - age / i.p.w); float w = i.p.y * (1 + age * 5);
                #else
                head = age * i.from.w; tail = head - i.to.w; fade = tail < len ? 1 : 0; head = min(head, len); tail = clamp(tail, 0, len); float w = i.p.y;
                #endif
                float at = lerp(tail, head, i.corner.y); float3 ws = i.from.xyz + d * at, eye = _WorldSpaceCameraPos - ws; float dist = length(eye), px = dist * 2.0 / (UNITY_MATRIX_P._m11 == 0 ? 1 : abs(UNITY_MATRIX_P._m11)) / _ScreenParams.y;
                float real = w; w = max(w, px * 1.1); o.c = i.c; o.c *= fade * lerp(real / w, 1, 0.35) * smoothstep(0.6, 5.0, dist); float3 side = cross(d, eye / dist); side /= max(length(side), 0.02); ws += side * i.corner.x * w * (age >= 0 && age < i.p.w && fade > 0 ? 1 : 0);
                o.ws = ws; o.cs = TransformWorldToHClip(ws); o.uv = float2(i.corner.x, i.corner.y); o.k = float3(at, age, i.p.z); return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float across = 1 - i.uv.x * i.uv.x, eye = i.cs.w; half soft = saturate((LinearEyeDepth(LoadSceneDepth(uint2(i.cs.xy)), _ZBufferParams) - eye) * 8);
                #ifdef _TRAIL
                float n = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(i.k.x * 0.11 + i.k.z, i.uv.x * 0.06 + i.k.y * 0.12)).r; half a = across * across * saturate(n * 2.2 - 0.45 - i.k.y * 0.8) * i.c.a * soft * saturate(eye * 0.6 - 0.3);
                half3 l = EvaluateAmbientProbe(float3(0, 1, 0)) + _MainLightColor.rgb * 0.35; half3 c = i.c.rgb * l * a; return half4(MixVolumetricFog(c, a, 1, true, i.cs), a);
                #else
                half core = pow(across, 6), halo = across * across * 0.22, along = smoothstep(0, 0.55, i.uv.y) * smoothstep(1.0, 0.97, i.uv.y); half3 c = (i.c.rgb * halo + lerp(i.c.rgb, i.c.g * half3(1.5, 1.2, 0.8), 0.25) * core) * along * i.c.a * soft; return half4(MixVolumetricFog(c, 0, 2, false, i.cs), 0);
                #endif
            }
            ENDHLSL
        }
    }
}
