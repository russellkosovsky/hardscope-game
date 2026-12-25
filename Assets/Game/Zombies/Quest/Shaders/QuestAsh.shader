// Bare foot prints of ash that only the lantern shows. _HsLantern: where its flame is and how far it reaches, set by QuestLantern; far from it nothing is drawn at all.
Shader "Hardscope/Zombies/QuestAsh"
{
    Properties { _Ash("Ash", Color) = (0.62,0.55,0.5,1) [HDR] _Glow("Glow", Color) = (1.6,0.5,0.12,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha ZWrite Off Cull Off Offset -1, -1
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
            half4 _Ash, _Glow;
            CBUFFER_END
            float4 _HsLantern;
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; };
            // Seen through whatever lies flat on the way, up to a hand's breadth: the leaf of a door that was blown in, a carpet, snow.
            V Vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.p.xyz); o.uv = i.uv; o.cs = float4(2, 2, 2, 1); if (_HsLantern.w <= 0 || distance(o.ws, _HsLantern.xyz) > _HsLantern.w + 0.3) return o;
                float3 to = GetCameraPositionWS() - o.ws; float slant = max(0.25, abs(normalize(to).y)); float4 near = TransformWorldToHClip(o.ws + normalize(to) * min(0.12 / slant, length(to) * 0.5)); o.cs = TransformWorldToHClip(o.ws); o.cs.z = near.z / near.w * o.cs.w; return o;
            }
            float Oval(float2 p, float2 at, float2 r) { p = (p - at) / r; return (1 - length(p)) * min(r.x, r.y); }
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
            // A right foot in a box 11 x 27 cm: heel, the outer edge, ball, five toes.
            float Foot(float2 uv)
            {
                float2 p = float2((uv.x - 0.5) * 11, uv.y * 27); float d = Oval(p, float2(0.1, 4.2), float2(2.7, 3.7)); d = max(d, Oval(p, float2(1.2, 11), float2(1.75, 6.5))); d = max(d, Oval(p, float2(0, 17.4), float2(4.1, 3.6)));
                d = max(d, Oval(p, float2(-2.9, 23.6), float2(1.35, 1.75))); d = max(d, Oval(p, float2(-0.7, 24.1), float2(0.95, 1.3))); d = max(d, Oval(p, float2(1.1, 23.4), float2(0.85, 1.15))); d = max(d, Oval(p, float2(2.6, 22.3), float2(0.8, 1.05))); return max(d, Oval(p, float2(3.9, 20.9), float2(0.75, 0.95)));
            }
            half4 Frag(V i) : SV_Target
            {
                float d = Foot(i.uv) + (Noise(i.ws.xz * 60) - 0.5) * 0.7; half a = saturate(d * 1.6); if (a <= 0.003) discard; half see = saturate((_HsLantern.w - distance(i.ws, _HsLantern.xyz)) / (_HsLantern.w * 0.4));
                half grain = 0.55 + 0.45 * Noise(i.ws.xz * 95), rim = saturate(1 - abs(d - 0.35) * 1.4), pulse = 0.75 + 0.25 * sin(_Time.y * 2.1 + i.ws.x * 1.7 + i.ws.z * 1.3); a *= see * grain;
                return half4(ClampExposed((_Ash.rgb * 0.1 + _Glow.rgb * (0.6 + rim) * pulse) * a * GetPreExposureMultiplier()), a * 0.85);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
