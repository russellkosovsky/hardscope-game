// Falling rain and its splashes, placed entirely on the GPU around the camera. _HsRoof is a height picture of the map from above, so nothing falls indoors and splashes sit on what they hit.
Shader "Hardscope/Fx/Rain"
{
    Properties { [Toggle(_SPLASH)] _Splash("Splashes instead of drops", Float) = 0 _Color("Colour", Color) = (0.72,0.78,0.84,0.85) [NoScaleOffset] _Shapes("Shapes", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" }
        Blend One OneMinusSrcAlpha, Zero OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _SPLASH
            #pragma multi_compile_vertex _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            CBUFFER_END
            TEXTURE2D(_Shapes); SAMPLER(sampler_Shapes); TEXTURE2D(_HsRoof); float4 _HsRoofRect, _HsRoofHeight, _HsRainWind; // rect = min xz, 1/size xz; height = top, range; wind xz, amount, seconds
            struct A { float3 p : POSITION; float2 uv : TEXCOORD0; };  // p = random cell position 0..1, uv = corner
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            float Roof(float2 xz) { float2 u = (xz - _HsRoofRect.xy) * _HsRoofRect.zw; if (any(u < 0) || any(u > 1)) return -1000; uint w, h; _HsRoof.GetDimensions(w, h); return _HsRoofHeight.x - LOAD_TEXTURE2D_LOD(_HsRoof, uint2(u * float2(w - 1, h - 1)), 0).r * _HsRoofHeight.y; }
            V Vert(A i)
            {
                V o; float3 cam = _WorldSpaceCameraPos; float t = _HsRainWind.w, seed = frac(dot(i.p, float3(17.3, 31.7, 7.9))); float2 e = float2(i.uv.x * 2 - 1, i.uv.y); float3 ws, base; float a = 1; bool on = seed < _HsRainWind.z;
                #ifdef _SPLASH
                float R = 11, rate = 4.5 + seed * 3, k = floor(t * rate + seed * 9), age = frac(t * rate + seed * 9); float2 r = frac(i.p.xz + frac(sin(k * float2(12.9, 78.2) + seed * 40) * 437.5)); float2 xz = cam.xz + (frac(r - cam.xz / (2 * R)) - 0.5) * 2 * R; xz = cam.xz + (frac((r * 2 * R - cam.xz) / (2 * R)) - 0.5) * 2 * R;
                float y = Roof(xz); base = float3(xz.x, y, xz.y); float3 v = normalize(cam - base), side = normalize(cross(float3(0, 1, 0), v)); float s = (0.010 + 0.013 * seed) * (0.6 + 1.1 * sqrt(age)); ws = base + side * e.x * s + float3(0, 1, 0) * (e.y * s * (1.9 - 1.1 * age) - s * 0.25); a = (1 - age) * (1 - age) * 2.2 * smoothstep(R, R * 0.6, distance(xz, cam.xz)); on = on && y > cam.y - 9 && y < cam.y + 6; o.uv = float2(0.25 + i.uv.x * 0.25, i.uv.y * 0.25);
                #else
                float3 box = float3(20, 13, 20); float speed = 11 + 4 * seed; float3 q = i.p * box; q.y -= t * speed; q.xz += _HsRainWind.xy * t; float3 rel = frac((q - cam) / box) - 0.5; base = cam + rel * box; float3 fall = normalize(float3(_HsRainWind.x, -speed, _HsRainWind.y)); float3 v = normalize(cam - base), side = normalize(cross(fall, v)); float dist = length(rel * box);
                float w = max(0.0026, dist * 0.0011), len = 0.38 + 0.26 * seed; ws = base + side * e.x * w - fall * e.y * len; a = smoothstep(0.6, 2.0, dist) * smoothstep(10, 6, length(rel.xz * box.xz)) * 0.0026 / w * 2.4; on = on && base.y > Roof(base.xz); o.uv = float2(i.uv.x * 0.25, 0.5 + i.uv.y * 0.25);
                #endif
                float3 L = EvaluateAmbientProbe(float3(0, 1, 0)) * 2.4 + _MainLightColor.rgb * 0.35; o.cs = on ? TransformWorldToHClip(ws) : float4(2, 2, 2, 1);
                #if USE_CLUSTER_LIGHT_LOOP
                if (on) { InputData inputData = (InputData)0; inputData.positionWS = base; float2 s2 = o.cs.xy / max(o.cs.w, 1e-3) * 0.5 + 0.5;
                #if UNITY_UV_STARTS_AT_TOP
                s2.y = 1 - s2.y;
                #endif
                inputData.normalizedScreenSpaceUV = saturate(s2);
                LIGHT_LOOP_BEGIN(0)
                    Light l = GetAdditionalPerObjectLight(lightIndex, base); L += l.color * min(l.distanceAttenuation, 2) * (0.25 + 1.6 * pow(saturate(dot(-v, l.direction)), 8));
                LIGHT_LOOP_END }
                #endif
                o.c = half4(_Color.rgb * L, _Color.a * a); return o;
            }
            half4 Frag(V i) : SV_Target { half m = SAMPLE_TEXTURE2D(_Shapes, sampler_Shapes, i.uv).a; m *= m; half a = m * i.c.a; return half4(i.c.rgb * a, a * 0.6); }
            ENDHLSL
        }
    }
}
