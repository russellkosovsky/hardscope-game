// Smoke over the crash. Each puff brings its own light from six sides (Tools/maps/outpost/smoke.py); the column as a whole shades its far side, so it reads as one body and not as single balls.
// No particle system: the mesh is a string of squares, and where each puff is, how big and how dark, follows from the clock. So the column never has a hole, whatever a frame costs.
// Mesh, made by OutpostDressing, oldest puff first: position = corner -0.5..0.5 and place in the string 0-1, UV in the sheet, colour = four random numbers.
Shader "Hardscope/Outpost/Smoke"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Puffs", 2D) = "white" {} [NoScaleOffset] _WorldNoise("World noise", 2D) = "grey" {}
        _Foot("Foot of the column", Vector) = (0,0,0,0) _Lean("Lean: x and z per metre, x and z per square metre", Vector) = (0,0,0,0) _Wide("Radius at the foot, growth per metre", Vector) = (1,0.14,0,0)
        _Life("Seconds from foot to top", Float) = 15 _Tall("Height (m)", Float) = 46 _Size("Puff at the top (m), share of it at the foot", Vector) = (14,0.145,0,0) _Low("Body at the foot, density", Color) = (0.04,0.04,0.04,1) _High("Body at the top", Color) = (0.4,0.4,0.4,1)
        [HDR] _Glow("Fire from below", Color) = (0,0,0,1) _Soft("Soft distance (m)", Float) = 1.2 _Erode("Torn apart with age", Range(0,1)) = 0.5 _Rise("Fades in from here to here (m over the foot)", Vector) = (-1000,-999,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "PreviewType"="Plane" }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_WorldNoise); SAMPLER(sampler_WorldNoise);
            CBUFFER_START(UnityPerMaterial)
            float4 _Foot, _Lean, _Wide, _Size, _Rise; half4 _Glow, _Low, _High; float _Soft, _Life, _Tall; half _Erode;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; float3 ws : TEXCOORD1; half3 up : TEXCOORD2; half3 down : TEXCOORD3; };
            V Vert(A i)
            {
                V o; float t = _Time.y / _Life + i.p.z, age = frac(t), born = (floor(t) - i.p.z) * _Life; float4 d = frac(sin((i.c + frac(floor(t) * float4(0.37, 0.61, 0.83, 0.29))) * float4(12.9898, 78.233, 37.719, 53.11)) * 43758.5453); // new dice for every life
                float h = _Tall * (age - 0.042 * (1 - exp(-age / 0.06))), size = _Size.x * lerp(_Size.y, 1, pow(age, 0.72)) * (0.9 + 0.2 * d.z);
                float2 sway = (sin(born * float2(0.83, 0.61) + float2(0, 2.1)) + 0.5 * sin(born * float2(1.9, 1.6) + 1)) * _Size.x * (0.015 + 0.10 * age); // neighbours sway together
                float a = 6.2832 * d.w + (d.z - 0.5) * 0.32 * age * _Life, sa, ca; sincos(a, sa, ca); float2 q = float2(i.p.x * ca - i.p.y * sa, i.p.x * sa + i.p.y * ca) * size;
                o.ws = _Foot.xyz + float3(0, h, 0); o.ws.xz += _Lean.xy * h + _Lean.zw * h * h + sway + (d.xy - 0.5) * size * 0.42; o.ws += UNITY_MATRIX_V[0].xyz * q.x + UNITY_MATRIX_V[1].xyz * q.y; o.cs = TransformWorldToHClip(o.ws);
                float ripe = saturate(age * 1.5), thin = saturate((age - 0.3) / 0.7); o.c = half4(lerp(_Low.rgb, _High.rgb, ripe * ripe * 0.35 + ripe * 0.65) * (0.94 + 0.06 * d.x), _Low.a * smoothstep(0, 0.035, age) * (1 - pow(thin, 1.6)));
                o.uv = float4(i.uv, age, d.y); o.up = max(EvaluateAmbientProbe(float3(0, 1, 0)), 0); o.down = max(EvaluateAmbientProbe(float3(0, -1, 0)), 0); return o;
            }

            half4 Frag(V i) : SV_Target
            {
                float age = i.uv.z, eye = i.cs.w; float2 rim = frac(i.uv.xy * 2); rim = min(rim, 1 - rim); // the churn stops at the edge of a puff's own square, or its neighbour in the sheet shows
                float2 churn = SAMPLE_TEXTURE2D(_WorldNoise, sampler_WorldNoise, i.uv.xy * 0.55 + i.uv.w * 7 + _Time.y * float2(0.007, -0.011)).rg - 0.5, uv = i.uv.xy + churn * 0.05 * saturate(min(rim.x, rim.y) * 6);
                half4 q = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, float2(uv.x * 0.5 + 0.5, uv.y)); half e = age * _Erode, a = saturate((q.a - e) / (1.001 - e)), cover = a * i.c.a;
                cover *= saturate((LinearEyeDepth(LoadSceneDepth(uint2(i.cs.xy)), _ZBufferParams) - eye) / _Soft) * saturate((eye - 0.5) / 2.5) * smoothstep(_Rise.x, _Rise.y, i.ws.y - _Foot.y + churn.x * 1.5); clip(cover - 0.004); // no edge at the ground: smoke starts where the flames end
                half4 p = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, float2(uv.x * 0.5, uv.y));
                // the puff's own right and up in the world, whichever way it has turned
                float3 toEye = _WorldSpaceCameraPos - i.ws, v = normalize(toEye), dx = ddx(i.ws), dy = ddy(i.ws); float2 ux = ddx(i.uv.xy), uy = ddy(i.uv.xy); float det = ux.x * uy.y - uy.x * ux.y;
                float3 T = normalize((dx * uy.y - dy * ux.y) * sign(det) + 1e-7), B = cross(v, T); if (dot(B, dy * ux.x - dx * uy.x) * det < 0) B = -B;
                float3 L = _MainLightPosition.xyz; half3 l = half3(dot(L, T), dot(L, B), dot(L, v)), w = l * l; half own = (l.x > 0 ? p.r : p.g) * w.x + (l.y > 0 ? p.b : p.a) * w.y + (l.z > 0 ? q.r : q.g) * w.z;
                float h = max(i.ws.y - _Foot.y, 0); float2 off = (i.ws.xz - _Foot.xz - _Lean.xy * h - _Lean.zw * h * h) / (_Wide.x + _Wide.y * h); half side = smoothstep(-0.6, 0.75, dot(off, normalize(L.xz)));
                half3 ray = _MainLightColor.rgb, sun = lerp(dot(ray, half3(0.3, 0.6, 0.1)), ray, 0.6) * 1.35 * (own * lerp(0.05, 1, side) + pow(saturate(dot(-v, L)), 6) * (1 - a) * 0.5);
                half3 c = i.c.rgb * (sun + i.up * p.b * 0.9 + i.down * p.a * 0.7) + _Glow.rgb * exp2(-h * 2.2) * q.r * q.r;
                return half4(MixVolumetricFog(c * cover, cover, 1, true, i.cs), cover);
            }
            ENDHLSL
        }
    }
}
