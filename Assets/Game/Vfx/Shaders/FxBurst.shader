// Explosions and their smoke: pictures of simulated gas (Tools/vfx/make_blasts.py), lit from six sides by the sun and the place, one picture flowing into the next, eaten away from the thin parts.
// _Light: light from the right, left, top, bottom. _Body: light from the eye's side, share of soot, heat, density. _Move: how far each point moves until the next picture.
// Vertex streams (Pb.Gas): Position, Color, UV, UV2, AnimBlend, AgePercent, StableRandomX, SizeX, Center. Colour alpha = how much gas is left.
Shader "Hardscope/Fx/Burst"
{
    Properties
    {
        [NoScaleOffset] _Light("Light from four sides", 2D) = "grey" {} [NoScaleOffset] _Body("Front, soot, heat, density", 2D) = "black" {} [NoScaleOffset] _Move("Movement", 2D) = "grey" {} [NoScaleOffset] _Grain("Noise", 2D) = "grey" {}
        _Grid("Columns, rows, largest movement (share of a picture), wide / tall", Vector) = (8,8,0.1,1)
        [HDR] _Tint("Dust", Color) = (1,1,1,1) [HDR] _Soot("Soot", Color) = (0.1,0.1,0.1,1)
        [HDR] _Hot("Hottest", Color) = (1,0.82,0.5,1) [HDR] _Warm("Middle", Color) = (1,0.42,0.09,1) [HDR] _Cool("Coolest", Color) = (0.7,0.09,0.01,1) _Heat("Heat brightness", Float) = 0
        _Dense("Density", Float) = 1 _Eat("Eaten away at the end", Range(0,2)) = 0.6 _Rough("Grain in the density", Range(0,2)) = 0.6 _Fine("Grains per metre", Float) = 0.5
        _Sun("Sun", Float) = 1.2 _Sky("Sky and lamps", Float) = 1 _Through("Sun glows through", Range(0,3)) = 1 _Soft("Soft distance (m)", Float) = 0.6 _Round("Reaches forward over the floor (share of its width)", Range(0,0.5)) = 0.3 _Near("Fade near camera (m)", Float) = 0.8
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "PreviewType"="Plane" }
        Blend One OneMinusSrcAlpha, Zero OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off // the depth of things is looked at below
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_vertex _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_vertex _ PROBE_VOLUMES_L1
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_Light); TEXTURE2D(_Body); TEXTURE2D(_Move); TEXTURE2D(_Grain); SAMPLER(sampler_Light); SAMPLER(sampler_Grain);
            CBUFFER_START(UnityPerMaterial)
            float4 _Grid; half4 _Tint, _Soot, _Hot, _Warm, _Cool; half _Heat, _Dense, _Eat, _Rough, _Sun, _Sky, _Through; float _Fine, _Soft, _Round, _Near;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; float4 d : TEXCOORD1; float3 mid : TEXCOORD2; };
            struct V { float4 cs : SV_POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; float4 d : TEXCOORD1; float4 ws : TEXCOORD2; half3 sun : TEXCOORD3; half3 up : TEXCOORD4; half3 down : TEXCOORD5; };

            half3 Place(float3 p, float3 n, float3 v, inout half seen)
            {
                float3 gi;
                #if defined(PROBE_VOLUMES_L1)
                float4 occ = 1; if (_EnableProbeVolumes) { EvaluateAdaptiveProbeVolume(p, n, v, 0xFFFFFFFFu, gi, occ); seen *= lerp(1, occ.x, saturate(length(p - _WorldSpaceCameraPos) / 60)); } else gi = EvaluateAmbientProbe(n);
                #else
                gi = EvaluateAmbientProbe(n);
                #endif
                return max(gi, 0);
            }
            V Vert(A i)
            {
                V o; o.ws = float4(TransformObjectToWorld(i.p.xyz), TransformObjectToWorld(i.mid).y); o.cs = TransformWorldToHClip(o.ws.xyz); o.c = i.c; o.uv = i.uv; o.d = i.d;
                // The place is asked once for the whole cloud, off the ground it stands on: its four corners lie in walls and shadows.
                float3 mid = TransformObjectToWorld(i.mid) + float3(0, i.d.w * 0.2, 0), side = UNITY_MATRIX_V[0].xyz * i.d.w * 0.2, v = GetWorldSpaceNormalizeViewDir(mid); half one = 1, seen = 1;
                Light l = GetMainLight(TransformWorldToShadowCoord(mid, false), true, false); half lit = l.shadowAttenuation; lit += GetMainLight(TransformWorldToShadowCoord(mid + side, false), true, false).shadowAttenuation + GetMainLight(TransformWorldToShadowCoord(mid - side, false), true, false).shadowAttenuation + GetMainLight(TransformWorldToShadowCoord(mid + float3(0, i.d.w * 0.2, 0), false), true, false).shadowAttenuation;
                o.up = Place(mid, float3(0, 1, 0), v, seen); o.down = Place(mid, float3(0, -1, 0), v, one); o.sun = l.color * lit * 0.25 * seen;
                #if USE_CLUSTER_LIGHT_LOOP
                InputData inputData = (InputData)0; inputData.positionWS = mid; float4 cs = TransformWorldToHClip(mid); float2 s = cs.xy / max(cs.w, 1e-3) * 0.5 + 0.5; half3 lamps = 0;
                #if UNITY_UV_STARTS_AT_TOP
                s.y = 1 - s.y;
                #endif
                inputData.normalizedScreenSpaceUV = saturate(s);
                LIGHT_LOOP_BEGIN(0)
                    Light a = GetAdditionalPerObjectLight(lightIndex, mid); lamps += a.color * min(a.distanceAttenuation, 1) * 0.35;
                LIGHT_LOOP_END
                lamps /= 1 + max(lamps.r, max(lamps.g, lamps.b)) * 0.25; o.up += lamps; o.down += lamps; // its own flash must not bleach it
                #endif
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                float eye = i.cs.w; half near = saturate((eye - _Near * 0.3) / _Near); clip(near - 0.01);
                float2 cell = _Grid.xy, far = _Grid.z / cell; float t = i.d.x; half2 go = SAMPLE_TEXTURE2D(_Move, sampler_Light, i.uv.xy).rg * 2 - 1;
                float2 a = i.uv.xy - go * far * t, b = i.uv.zw + go * far * (1 - t); half4 body = lerp(SAMPLE_TEXTURE2D(_Body, sampler_Light, a), SAMPLE_TEXTURE2D(_Body, sampler_Light, b), t); clip(body.a - 0.006); // two thirds of a card are empty air: out before the work begins
                // Back from cover to depth: thinning the gas opens its thin parts first, and the grain tears them.
                float2 in_ = frac(i.uv.xy * cell); float2 g = (in_ - go * _Grid.z * t - float2(0.5, 0.1)) * float2(_Grid.w, 1) * i.d.w / _Grid.w * _Fine / (0.45 + 0.55 * saturate(i.d.y * 3)) + i.d.z * 7.3; half2 n = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, g).ra * 2 - 1;
                half left = i.c.a * _Tint.a, deep = -log(1.004 - body.a) * _Dense * left; deep = max(0, deep * (1 + _Rough * (n.x + 0.6 * n.y)) - _Eat * (1 - left)); half thick = 1 - exp(-deep), cover = thick; float3 toEye = _WorldSpaceCameraPos - i.ws.xyz;
                // The cloud is as deep as it is wide: the floor in front of its foot is covered too. Walls and crates only touch the middle of it, or it would come through them.
                float there = LinearEyeDepth(LoadSceneDepth(uint2(i.cs.xy)), _ZBufferParams); float3 p = _WorldSpaceCameraPos - toEye * (there / eye); half floor_ = saturate(1.4 - (p.y - i.ws.w) * 3);
                cover *= saturate((there - eye + i.d.w * _Round * floor_) / _Soft) * near; clip(cover - 0.003);
                half4 four = lerp(SAMPLE_TEXTURE2D(_Light, sampler_Light, a), SAMPLE_TEXTURE2D(_Light, sampler_Light, b), t);
                // the picture's own right and up in the world, whichever way it is turned or mirrored
                float3 v = normalize(toEye), dx = ddx(i.ws.xyz), dy = ddy(i.ws.xyz); float2 ux = ddx(i.uv.xy), uy = ddy(i.uv.xy); float det = ux.x * uy.y - uy.x * ux.y;
                float3 T = normalize((dx * uy.y - dy * ux.y) * sign(det) + 1e-7), B = cross(v, T); if (dot(B, dy * ux.x - dx * uy.x) * det < 0) B = -B;
                float3 L = _MainLightPosition.xyz; half3 l = half3(dot(L, T), dot(L, B), dot(L, v)), w = l * l; half own = (l.x > 0 ? four.r : four.g) * w.x + (l.y > 0 ? four.b : four.a) * w.y + (l.z > 0 ? body.r : 1 - thick) * w.z;
                half3 sun = i.sun * _Sun * (own + _Through * pow(saturate(-l.z), 6) * (1 - thick)), place = (i.up * four.b + i.down * four.a + (i.up + i.down) * 0.18 * body.r) * _Sky, c = lerp(i.c.rgb * _Tint.rgb, _Soot.rgb, body.g) * (sun + place);
                half h = body.b; c += (h < 0.45 ? lerp(0, _Cool.rgb, h / 0.45) : h < 0.8 ? lerp(_Cool.rgb, _Warm.rgb, (h - 0.45) / 0.35) : lerp(_Warm.rgb, _Hot.rgb, (h - 0.8) / 0.2)) * h * h * _Heat;
                return half4(MixVolumetricFog(c * cover, cover, 1, true, i.cs), cover);
            }
            ENDHLSL
        }
    }
}
