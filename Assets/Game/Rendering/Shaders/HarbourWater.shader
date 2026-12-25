// Murky harbour water for a flat, subdivided plane (about 1 m quads if you want the swell). Opaque on purpose: it reflects through SSR and probes and costs no more than a wall.
//   Vertex colour R: 1 = open water, 0 = foam and scum line (paint it along quays and hulls). _HsRain adds rain rings.
Shader "Hardscope/HarbourWater"
{
    Properties
    {
        _DeepColor("Deep colour", Color) = (0.012,0.026,0.026,1)
        _ShallowColor("Scatter colour", Color) = (0.035,0.070,0.060,1)
        [NoScaleOffset][Normal] _WaveMap("Wave normal", 2D) = "bump" {}
        _WaveMeters("Wave size (m)", Float) = 5
        _WaveStrength("Wave strength", Range(0,2)) = 0.32
        _WaveSpeed("Wave speed (m/s)", Float) = 0.35
        _Swell("Swell height (m)", Range(0,0.5)) = 0.05
        _Smoothness("Smoothness", Range(0,1)) = 0.94
        [NoScaleOffset] _WorldNoise("World noise", 2D) = "grey" {}
    }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma exclude_renderers gles3 glcore
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    half4 _DeepColor, _ShallowColor; float _WaveMeters, _WaveSpeed, _Swell; half _WaveStrength, _Smoothness;
    CBUFFER_END
    TEXTURE2D(_WaveMap); SAMPLER(sampler_WaveMap); TEXTURE2D(_WorldNoise); SAMPLER(sampler_WorldNoise);
    float HsSwell(float2 p) { float t = _Time.y; return _Swell * (0.5 * sin(p.x * 0.31 + p.y * 0.17 + t * 0.9) + 0.3 * sin(p.x * -0.23 + p.y * 0.47 + t * 1.25) + 0.2 * sin(p.x * 0.71 - p.y * 0.39 + t * 1.7)); }
    float3 HsMove(float3 p, half4 c) { p.y += HsSwell(p.xz); return p; }
    #define HS_MOVE
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+20" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex HsVertex
            #pragma fragment HsForward
            #include_with_pragmas "HsKeywords.hlsl"
            #define HS_PASS_FORWARD
            #include "HsLit.hlsl"
            #include "HarbourWaterSurface.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex HsDepthVertex
            #pragma fragment HsDepthFragment
            #define HS_PASS_DEPTH
            #include "HsLit.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex HsVertex
            #pragma fragment HsNormals
            #define HS_PASS_NORMALS
            #include "HsLit.hlsl"
            #include "HarbourWaterSurface.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "Meta" Tags { "LightMode"="Meta" } Cull Off
            HLSLPROGRAM
            #pragma vertex HsMetaVertex
            #pragma fragment HsMetaFragment
            #pragma shader_feature EDITOR_VISUALIZATION
            #define HS_PASS_META
            #include "HsLit.hlsl"
            #include "HarbourWaterSurface.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
