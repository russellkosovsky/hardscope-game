// The mushroom cloud (and, with _Halo, the glow in the air around its fire): one card 900 m away. Every picture of the sheets brings light from four sides, heat, fire light, share of dust and motion;
// between two pictures both are pushed along their motion, so forty of them last ten seconds.
Shader "Hardscope/Fx/Nuke"
{
    Properties
    {
        [NoScaleOffset] _LightMap("Light from right, left, above (roots); cover", 2D) = "black" {} [NoScaleOffset] _HeatMap("Light from the front (root), heat, fire light, share of dust", 2D) = "black" {} [NoScaleOffset] _MoveMap("Motion", 2D) = "grey" {}
        _Smoke("Smoke", Color) = (0.36, 0.32, 0.29, 1) _Dust("Dust", Color) = (0.55, 0.48, 0.40, 1) _Halo("Halo instead of cloud", Float) = 0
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
            #include "Nuke.hlsl"
            TEXTURE2D(_LightMap); TEXTURE2D(_HeatMap); TEXTURE2D(_MoveMap);
            CBUFFER_START(UnityPerMaterial)
            half4 _Smoke, _Dust; float4 _Foot, _Right, _Away, _Size, _Grid, _CellA, _CellB, _Step, _Fire, _HaloAt; half4 _HaloTint; float4 _SunFrom; half4 _SunTint; float _Halo;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float2 at : TEXCOORD0; half3 up : TEXCOORD1; half3 down : TEXCOORD2; half3 haze : TEXCOORD3; };
            V Vert(float4 p : POSITION)
            {
                V o; o.at = p.xy * _Size.xy + (_Halo > 0.5 ? _HaloAt.xy - float2(0, _Size.y * 0.5) : 0); float3 ws = _Foot.xyz + (_Right.xyz * o.at.x + float3(0, o.at.y, 0)) * _Foot.w; o.cs = TransformWorldToHClip(ws);
                Around a = Surroundings(_Away.xyz); o.up = a.up; o.down = a.down; o.haze = a.haze; return o;
            }
            /// One picture: cell.xy = its lower left corner in the sheet, cell.zw = half its width and its height in metres
            float2 In(float2 at, float4 cell, out half inside) { float2 uv = float2(at.x / cell.z * 0.5 + 0.5, at.y / cell.w); inside = all(abs(uv - 0.5) < 0.5) ? smoothstep(0, 0.10, min(uv.x, 1 - uv.x)) * smoothstep(0, 0.03, 1 - uv.y) : 0; return cell.xy + clamp(uv, 0.003, 0.997) * _Grid.zw; }
            #define SHEET(map, uv) SAMPLE_TEXTURE2D_LOD(map, hs_linear_clamp_sampler, uv, 0)
            half4 Frag(V i) : SV_Target
            {
                if (_Halo > 0.5)
                {
                    float2 d = (i.at - _HaloAt.xy) / (_Size.xy * float2(1, 0.5)); float r = length(d); half g = saturate(1 - r); g *= g; g *= 0.10 + 0.90 * exp2(-r * 9) + 1.6 * exp2(-r * 30); clip(g - 0.0005);
                    return half4(MixVolumetricFog(_HaloTint.rgb * g, g, 2, false, i.cs), 0);
                }
                float2 a = i.at, b = i.at; half ia, ib; half2 ma = SHEET(_MoveMap, In(a, _CellA, ia)).rg - 0.5, mb = SHEET(_MoveMap, In(b, _CellB, ib)).rg - 0.5; a -= ma * _Step.y; b += mb * _Step.z;
                float2 ua = In(a, _CellA, ia), ub = In(b, _CellB, ib); half4 l1 = SHEET(_LightMap, ua), l2 = SHEET(_LightMap, ub), h1 = SHEET(_HeatMap, ua), h2 = SHEET(_HeatMap, ub); l1.a *= ia; l2.a *= ib;
                half w1 = l1.a * (1 - _Step.x), w2 = l2.a * _Step.x, cover = w1 + w2; clip(cover - 0.003); w1 /= cover; w2 /= cover; half3 l = l1.rgb * w1 + l2.rgb * w2; half4 h = h1 * w1 + h2 * w2; l *= l; h.r *= h.r;
                half3 body = lerp(_Smoke.rgb, _Dust.rgb, h.a), light = _SunTint.rgb * Arrives(l.r, l.g, l.b, h.r, cover, _SunFrom.xyz) + lerp(i.down * 0.55, i.up, l.b) * (0.25 + 0.75 * l.b);
                half3 c = body * (light + Burn(h.b * _Fire.y) * _Fire.z) + min(Burn(h.g * _Fire.y) * _Fire.x, 900);
                half far = _Fire.w * (0.45 + 0.55 * exp2(-i.at.y / 90)); c = lerp(c, i.haze + _HaloTint.rgb * 0.02, far); cover *= _Step.w;
                return half4(MixVolumetricFog(c * cover, cover, 1, true, i.cs), cover);
            }
            ENDHLSL
        }
    }
}
