// The world beyond the walls, seen from 60 to 500 m: a dead city, bare trees, pillars of smoke, the plain they stand on. Not lit by lamps: moonlight by the normal, the rest is haze. One material each for the night, 1814 and the morning.
Shader "Hardscope/WhiteHouse/Far"
{
    Properties
    {
        [KeywordEnum(City, Trees, Smoke, Ground)] _Kind("What", Float) = 0
        _Wall("Walls, wood, smoke", Color) = (0.10,0.115,0.15,1) _Snow("Snow", Color) = (0.42,0.50,0.64,1) [HDR] _Moon("Moonlight", Color) = (0.55,0.68,0.95,1) _Ambient("Light from the sky", Color) = (0.30,0.36,0.48,1)
        [HDR] _Fire("Fire in the windows, under the smoke", Color) = (3.2,1.0,0.22,1) _Burning("Share of rooms on fire", Range(0,1)) = 0.05
        _Haze("Haze", Color) = (0.055,0.070,0.10,1) _Reach("Metres until the haze has swallowed two thirds", Float) = 260
        [NoScaleOffset] _Tex("Trees", 2D) = "white" {} [NoScaleOffset] _Noise("Noise", 2D) = "grey" {}
        [HideInInspector] _Src("", Float) = 1 [HideInInspector] _Dst("", Float) = 0 [HideInInspector] _Z("", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend [_Src] [_Dst], Zero OneMinusSrcAlpha ZWrite [_Z] Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _KIND_CITY _KIND_TREES _KIND_SMOKE _KIND_GROUND
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Wall, _Snow, _Moon, _Ambient, _Fire, _Haze; float _Burning, _Reach, _Kind, _Src, _Dst, _Z;
            CBUFFER_END
            float _HsStorm; // the storm of a round (HouseWeather). Smoke and trees are drawn after the fog and would stand dark in its white: they thin out as it closes in
            float Seen(float3 ws) { return exp(-max(0, _HsStorm - 0.2) * 0.31 * distance(ws, _WorldSpaceCameraPos)); }
            TEXTURE2D(_Tex); TEXTURE2D(_Noise); SAMPLER(far_trilinear_repeat_sampler); SAMPLER(far_trilinear_clamp_sampler);
            struct A { float3 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; };  // uv = metres on a wall; colour r = which house, g = how ruined, b = has windows
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; half4 c : COLOR; };
            V Vert(A i) { V o; o.ws = TransformObjectToWorld(i.p); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.c = i.c; return o; }
            float Hash(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }
            float3 Hazed(float3 c, float3 ws, float more) { float d = distance(ws, _WorldSpaceCameraPos), low = exp(-max(ws.y, 0) / 45); return lerp(c, _Haze.rgb, 1 - exp(-d / _Reach * lerp(0.55, 1.15, low) * more)); }
            half4 Frag(V i) : SV_Target
            {
                float3 n = normalize(i.n), c; Light sun = GetMainLight(); float3 light = _Ambient.rgb * (0.6 + 0.4 * n.y) + _Moon.rgb * saturate(dot(n, sun.direction));
                #if defined(_KIND_TREES)
                half4 t = SAMPLE_TEXTURE2D(_Tex, far_trilinear_clamp_sampler, i.uv); c = lerp(_Wall.rgb * 0.5, _Snow.rgb * 0.8, t.r) * (_Ambient.rgb + _Moon.rgb * 0.45); return half4(Hazed(c, i.ws, 1), t.a * Seen(i.ws));
                #elif defined(_KIND_SMOKE)
                float t = _Time.y, id = i.c.r * 17, y = i.uv.y, x = i.uv.x - 0.5; // rolling: three sizes of noise that rise and push the edges about
                float a = SAMPLE_TEXTURE2D(_Noise, far_trilinear_repeat_sampler, float2(x * 0.16 + id, y * 0.45 - t * 0.0045)).r, b = SAMPLE_TEXTURE2D(_Noise, far_trilinear_repeat_sampler, float2(x * 0.42 + id * 1.7 + a * 0.12, y * 1.15 - t * 0.009)).r, d = SAMPLE_TEXTURE2D(_Noise, far_trilinear_repeat_sampler, float2(x * 1.1 + id * 2.3 + b * 0.10, y * 3.1 - t * 0.016)).g;
                float body = a * 0.45 + b * 0.35 + d * 0.20, off = abs(x) * 2, m = saturate((body - 0.18 - off * off * 0.62 - y * 0.16) * 4.2) * smoothstep(0, 0.02, y) * smoothstep(1, 0.5, y); float under = saturate(1 - y * 10) * (0.7 + 0.3 * sin(t * 2.3 + id) * sin(t * 1.3));
                c = Hazed(_Wall.rgb * (_Ambient.rgb * 1.6 + _Moon.rgb * 0.55 * saturate(body * 2 - 0.5 + x)), i.ws, 0.5) + _Fire.rgb * under * under * b * 0.5; return half4(c, m * lerp(0.72, 0.45, y) * Seen(i.ws));
                #elif defined(_KIND_GROUND)
                float2 w = i.ws.xz; float v = SAMPLE_TEXTURE2D(_Noise, far_trilinear_repeat_sampler, w / 90).r * 0.6 + SAMPLE_TEXTURE2D(_Noise, far_trilinear_repeat_sampler, w / 23).g * 0.4; return half4(Hazed(lerp(_Snow.rgb, _Wall.rgb, saturate(v * 2.4 - 1.05) * 0.7) * light, i.ws, 1), 1);
                #else
                c = _Wall.rgb * (0.75 + 0.5 * Hash(float3(i.c.r * 255, 3, 7))) * light; float snow = smoothstep(0.55, 0.8, n.y);
                float2 g = i.uv / float2(3.3, 3.7), cell = floor(g), aa = max(fwidth(g), 1e-4), f = frac(g), hole = smoothstep(0.28 + aa, 0.28 - aa, abs(f - 0.5)); float pane = hole.x * hole.y * step(1, cell.y) * (1 - snow) * step(0.5, i.c.b) * saturate(1.6 - max(aa.x, aa.y) * 2);
                float share = 1 - _Burning * i.c.g * 2, r = Hash(float3(cell, i.c.r * 255)), fire = step(share, r) * (0.6 + 0.4 * sin(_Time.y * (3 + r * 5) + r * 90) * sin(_Time.y * 1.7 + cell.y)), soot = step(share, Hash(float3(cell - float2(0, 1), i.c.r * 255))) * (1 - f.y);
                c *= 1 - 0.75 * soot * (1 - pane); c = lerp(c, _Wall.rgb * 0.10 + _Haze.rgb * 0.12, pane); c = lerp(c, _Snow.rgb * light, snow); return half4(Hazed(c, i.ws, 1) + _Fire.rgb * pane * fire, 1);
                #endif
            }
            ENDHLSL
        }
    }
}
