// Everything flat that tells something: letters, photographs, enamel plates, the big portrait. Lit like the room it is in, but never darker than _Floor, because whoever holds it must be able to read it.
//   _PlaceMap/_Blend: a second picture that comes through slowly. _Burn: 0 whole, 1 gone, eaten from the middle with a glowing edge. _Sepia: an old photograph.
Shader "Hardscope/Zombies/QuestPaper"
{
    Properties
    {
        [MainTexture] _BaseMap("Picture, alpha cuts", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [NoScaleOffset] _PlaceMap("Second picture", 2D) = "black" {}
        _Blend("How much of the second", Range(0,1)) = 0
        _Burn("Burnt away", Range(0,1)) = 0
        _Sepia("Sepia", Range(0,1)) = 0
        _Floor("Light it always has", Range(0,1)) = 0.12
        _Shine("Shines by itself", Range(0,4)) = 0
        _Smoothness("Smoothness", Range(0,1)) = 0.15
        _Cutoff("Alpha cutoff", Range(0,1)) = 0.5
    }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma exclude_renderers gles3 glcore
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST; half4 _BaseColor; half _Blend, _Burn, _Sepia, _Floor, _Shine, _Smoothness, _Cutoff;
    CBUFFER_END
    TEXTURE2D(_BaseMap); TEXTURE2D(_PlaceMap); SAMPLER(hs_trilinear_clamp_aniso8_sampler);
    float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
    float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
    // Above 0 there is still canvas; how far from the edge of the hole.
    float Whole(float2 uv) { float2 d = (uv - float2(0.5, 0.52)) * float2(0.8, 1); float n = Noise(uv * 7) * 0.22 + Noise(uv * 23) * 0.08; return length(d) + n - 0.15 - _Burn * 1.05 + 0.15 * step(_Burn, 0.0001); }
    half4 Picture(float2 uv) { return SAMPLE_TEXTURE2D(_BaseMap, hs_trilinear_clamp_aniso8_sampler, uv * _BaseMap_ST.xy + _BaseMap_ST.zw); }
    half HsAlpha(float2 uv) { half a = Picture(uv).a - _Cutoff; if (_Burn > 0.0001) a = min(a, Whole(uv) * 8); return saturate(a * 4 + 0.5); }
    #define HS_CUTOUT
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Cull Back
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } AlphaToMask On
            HLSLPROGRAM
            #pragma vertex HsVertex
            #pragma fragment HsForward
            #include_with_pragmas "Assets/Game/Rendering/Shaders/HsKeywords.hlsl"
            #define HS_PASS_FORWARD
            #include "Assets/Game/Rendering/Shaders/HsLit.hlsl"
            #include "QuestPaperSurface.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex HsDepthVertex
            #pragma fragment HsDepthFragment
            #define HS_PASS_DEPTH
            #include "Assets/Game/Rendering/Shaders/HsLit.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex HsVertex
            #pragma fragment HsNormals
            #define HS_PASS_NORMALS
            #include "Assets/Game/Rendering/Shaders/HsLit.hlsl"
            #include "QuestPaperSurface.hlsl"
            ENDHLSL
        }
    }
    FallBack Off
}
