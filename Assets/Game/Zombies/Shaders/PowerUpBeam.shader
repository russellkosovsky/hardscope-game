// What leads the eye to a power-up: a thin beam that stands over it higher than any head, a glow round its shape and sparks that rise. On a quad that turns to the viewer about the upright axis. Light only, so nothing behind it goes pale.
// Whoever stands close in front of it does not hide it: through bodies it stays to be seen, weaker. A wall further away does hide it.
Shader "Hardscope/Zombies/PowerUpBeam"
{
    Properties { [HDR] _Own("Its own colour", Color) = (1,0.5,0.1,1) _Beam("Beam", Float) = 0.8 _Aura("Glow round the shape", Float) = 1 _Sparks("Sparks", Float) = 1 _Through("Seen through bodies", Range(0,1)) = 0.4 _Top("Height (m)", Float) = 3.4 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" }
        Blend One One, Zero One ZWrite Off ZTest Always Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma exclude_renderers gles3 glcore
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Own; float _Beam, _Aura, _Sparks, _Through, _Top;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float2 m : TEXCOORD0; nointerpolation float far : TEXCOORD1; };
            // An upright sheet in metres, a hand's breadth behind the power-up so that nothing lies over its face; the ground is 0.95 m below.
            V Vert(float4 p : POSITION)
            {
                float3 o = TransformObjectToWorld(float3(0, 0, 0)), to = _WorldSpaceCameraPos - o; to.y = 0; float3 side = normalize(cross(float3(0, 1, 0), to + float3(0, 0, 1e-4))); V v; v.m = p.xy; v.far = length(to); v.cs = TransformWorldToHClip(o - to / max(v.far, 0.01) * 0.24 + side * p.x + float3(0, p.y, 0)); return v;
            }
            float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1130)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float Noise(float x) { float i = floor(x), f = x - i; return lerp(Hash(float2(i, 7)), Hash(float2(i + 1, 7)), f * f * (3 - 2 * f)); }
            half4 Frag(V i) : SV_Target
            {
                float x = i.m.x, y = i.m.y, t = _Time.y; float rise = saturate((y + 0.95) / _Top * 0.8);
                float wide = max(lerp(0.075, 0.04, rise), i.far * 0.0042), up = saturate((y + 0.95) * 3) * pow(saturate(1 - (y + 0.95) / (_Top + 0.95)), 1.4), beam = exp(-x * x / (wide * wide)) * up * (0.62 + 0.55 * Noise(y * 1.7 - t * 1.9)) * (0.8 + 0.4 * Noise(x * 34 + 50 + t * 0.7));
                float r = length(float2(x, y * 0.92)), aura = 0.34 * exp(-r * r * 13) + 0.09 * exp(-r * 4);
                float sparks = 0; for (int k = 0; k < 3; k++) { float2 g = float2(x * (5 + k), y * 2.2 - t * (0.35 + 0.17 * k) + k * 3.7), id = floor(g), f = g - id; float h = Hash(id + k * 17.3); float2 c = float2(0.2 + 0.6 * h, 0.2 + 0.6 * frac(h * 37.1)); sparks += step(h, 0.26) * exp(-dot((f - c) / float2(5 + k, 2.2), (f - c) / float2(5 + k, 2.2)) * 42000) * saturate(1.6 - abs(x) * 4) * saturate(1.6 - y); }
                float scene = LinearEyeDepth(LoadSceneDepth(uint2(i.cs.xy)), _ZBufferParams), before = i.cs.w - scene; float seen = max(saturate(1 - before / 0.06), _Through * smoothstep(0.3, 0.55, before) * saturate(1 - (before - 1.2) / 2.5));
                float a = (beam * _Beam * lerp(0.25, 1.9, saturate((i.far - 3) / 10)) + aura * _Aura + sparks * _Sparks * 3) * seen * saturate((i.cs.w - 0.35) / 0.8);
                return half4(ClampExposed((_Own.rgb * a + a * a * 0.08) * GetPreExposureMultiplier()), 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
