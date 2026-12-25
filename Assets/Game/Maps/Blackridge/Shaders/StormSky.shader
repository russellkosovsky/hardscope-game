// Night sky for Blackridge: a full moon behind two layers of fast broken cloud. BlackridgeStorm drives _StormFlash (lightning, xyz = direction, w = strength).
Shader "Hardscope/Blackridge/StormSky"
{
    Properties
    {
        _MoonDir("Direction to the moon", Vector) = (0,0.6,0.8,0)
        [HDR] _MoonColor("Moon", Color) = (1,1.05,1.15,1)
        _MoonSize("Moon angular radius (degrees)", Float) = 0.85
        [HDR] _Zenith("Clear sky overhead", Color) = (0.012,0.017,0.026,1)
        [HDR] _Horizon("Haze at the horizon", Color) = (0.046,0.052,0.060,1)
        [HDR] _CloudDark("Cloud, unlit", Color) = (0.014,0.018,0.024,1)
        [HDR] _CloudLit("Cloud, moonlit", Color) = (0.34,0.38,0.42,1)
        _Cover("Cloud cover", Range(0,1)) = 0.58
        _Wind("Wind (xy, metres-ish)", Vector) = (0.020,0.007,0,0)
        [NoScaleOffset] _Noise("Noise", 2D) = "grey" {}
        [NoScaleOffset] _Masks("Blotches (A)", 2D) = "grey" {}
        _Exposure("Exposure", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _MoonDir, _MoonColor, _Zenith, _Horizon, _CloudDark, _CloudLit, _Wind; float _MoonSize, _Cover, _Exposure;
            CBUFFER_END
            float4 _StormFlash; TEXTURE2D(_Noise); TEXTURE2D(_Masks); SAMPLER(storm_trilinear_repeat_sampler);
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            V Vert(float4 v : POSITION) { V o; o.p = TransformObjectToHClip(v.xyz); o.d = v.xyz; return o; }
            float N(float2 p) { return SAMPLE_TEXTURE2D_LOD(_Noise, storm_trilinear_repeat_sampler, p, 0).r; }
            float B(float2 p) { return SAMPLE_TEXTURE2D_LOD(_Masks, storm_trilinear_repeat_sampler, p, 0).a; }
            float Cloud(float2 p, float2 w) { float a = B(p * 0.11 + w), b = N(p * 0.23 + w * 1.7 + a * 0.10), c = N(p * 0.71 + w * 2.9), e = N(p * 2.3 + w * 4.4); return a * 0.50 + b * 0.27 + c * 0.15 + e * 0.08; }
            float4 Frag(V i) : SV_Target
            {
                float3 d = normalize(i.d), m = normalize(_MoonDir.xyz); float up = max(d.y, 0), md = saturate(dot(d, m)); float2 p = d.xz / (up + 0.16), w = _Wind.xy * _Time.y;
                float n1 = Cloud(p, w), n2 = Cloud(p * 1.7 + 5.3, w * 1.9 + 0.4); float t = 1 - _Cover; float thick = smoothstep(t - 0.05, t + 0.30, n1), wisps = smoothstep(t + 0.02, t + 0.34, n2) * 0.55; float dens = saturate(thick + wisps * (1 - thick));
                float toward = Cloud(p + (m.xz / (m.y + 0.16) - p) * 0.06, w); float edge = saturate((n1 - toward) * 5 + 0.45);
                float halo = pow(md, 900) * 1.2 + pow(md, 60) * 0.55 + pow(md, 9) * 0.22; float disc = smoothstep(cos(radians(_MoonSize)), cos(radians(_MoonSize * 0.93)), md); float maria = 0.80 + 0.35 * B(d.xy * 9);
                float3 sky = lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(up * 1.6), 0.55)); sky += _CloudLit.rgb * halo * 0.35;
                sky += _MoonColor.rgb * disc * maria * 7;
                float3 cloud = lerp(_CloudDark.rgb, _CloudLit.rgb, saturate(edge * 0.35 + halo * (1.5 - dens) * 1.4) * (0.25 + 0.75 * pow(md, 1.5)));
                float fl = _StormFlash.w * (0.12 + pow(saturate(dot(d, normalize(_StormFlash.xyz + 1e-4))), 5) * 1.6); cloud += float3(0.62, 0.74, 1.0) * fl * (0.35 + 0.9 * n2 * dens); sky += float3(0.5, 0.62, 0.9) * fl * 0.25;
                float3 c = lerp(sky, cloud, dens * (1 - disc * 0.35 * (1 - dens))); c = lerp(_Horizon.rgb * (1 + fl * 6), c, smoothstep(-0.02, 0.16, d.y)); return float4(c * _Exposure, 1);
            }
            ENDHLSL
        }
    }
}
