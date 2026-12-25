// Tent cloth and flags of light through it: two-sided, tiled in metres by the mesh's UVs, and the side facing away from the sun glows with what the weave lets through.
//   Vertex colour R = how dirty (1 = clean), G = how much sun reaches the outside here (1 = all). _Through is the share of light that passes, in linear numbers: as a Color, Unity would square it and turn a sand tone into orange.
Shader "Hardscope/Outpost/Canvas"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Base colour", 2D) = "white" {} _BaseColor("Tint", Color) = (1,1,1,1) [NoScaleOffset] _BumpMap("Normal", 2D) = "bump" {} _BumpScale("Normal strength", Range(0,3)) = 1
        _Metres("Metres per tile", Float) = 0.6 _Through("Share of light that passes (linear)", Vector) = (0.05,0.044,0.034,0) _Lights("The same for the bake: what it gives to the room", Vector) = (0.29,0.262,0.221,0) _Around("Sky and ground light outside (linear)", Vector) = (0.95,1,1.05,0) _SunDir("Towards the sun, for the bake", Vector) = (0,1,0,0) _SunLight("Sun light, for the bake (linear)", Vector) = (0,0,0,0) _Dirt("Dirt colour", Color) = (0.30,0.23,0.16,1) [NoScaleOffset] _WorldNoise("World noise", 2D) = "grey" {}
        [Enum(None,0,Metal,1,Stone,2,Wood along U,3,Cloth,4,Wood along V,5)] _Grain("Close-up grain", Float) = 0
        _GrainTile("Grain: repeats per UV unit, below 0 per metre", Float) = -3
        _GrainStrength("Grain strength", Range(0,2)) = 1
        [NoScaleOffset] _GrainMap("Grain map", 2DArray) = "" {}
    }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma exclude_renderers gles3 glcore
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #define HS_GRAIN // close up, see HsGrain.hlsl
    CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor, _Through, _Lights, _Around, _SunDir, _SunLight, _Dirt; float _Metres; half _BumpScale; float _Grain, _GrainTile; half _GrainStrength;
    CBUFFER_END
    TEXTURE2D(_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_WorldNoise); SAMPLER(hs_linear_repeat_sampler); SAMPLER(hs_trilinear_repeat_aniso8_sampler);
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "Queue"="Geometry" } Cull Off
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex HsVertex
            #pragma fragment HsForward
            #include_with_pragmas "Assets/Game/Rendering/Shaders/HsKeywords.hlsl"
            #define HS_PASS_FORWARD
            #include "Assets/Game/Rendering/Shaders/HsLit.hlsl"
            #include "CanvasSurface.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex HsDepthVertex
            #pragma fragment HsDepthFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #define HS_PASS_DEPTH
            #define HS_PASS_SHADOW
            #include "Assets/Game/Rendering/Shaders/HsLit.hlsl"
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
            #include "CanvasSurface.hlsl"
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
            #include "Assets/Game/Rendering/Shaders/HsLit.hlsl"
            #include "CanvasSurface.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
