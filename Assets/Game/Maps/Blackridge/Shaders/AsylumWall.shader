// Institutional walls and ceilings that have been left to rot. Everything is placed in world metres, so nothing repeats and nothing needs UVs.
//   Two coats of paint (gloss dado below _DadoTop, flat above, a painted line between) over a bare layer that shows where the paint has flaked. Damp climbs from the floor, water runs from the top.
//   _TILES: square glazed tiles below _TileTop instead of the dado, each one set a little out of true, some of them gone.
//   _FloorY is the floor level of the storey the wall stands on.
Shader "Hardscope/Blackridge/AsylumWall"
{
    Properties
    {
        [NoScaleOffset] _SubMap("Bare layer colour", 2D) = "grey" {}
        [NoScaleOffset][Normal] _SubBump("Bare layer normal", 2D) = "bump" {}
        [NoScaleOffset] _SubMas("Bare layer MAS", 2D) = "white" {}
        _SubMeters("Bare layer metres per tile", Float) = 1.6
        _SubTint("Bare layer tint", Color) = (1,1,1,1)
        [NoScaleOffset] _PaintMap("Paint colour detail", 2D) = "grey" {}
        [NoScaleOffset][Normal] _PaintBump("Paint normal", 2D) = "bump" {}
        _PaintMeters("Paint metres per tile", Float) = 1.4
        [NoScaleOffset] _Masks("Masks (flakes, cracks, streaks, blotches)", 2D) = "grey" {}
        _Upper("Upper paint", Color) = (0.72,0.70,0.60,1)
        _Lower("Dado paint", Color) = (0.20,0.29,0.25,1)
        _Line("Line", Color) = (0.10,0.10,0.09,1)
        _FloorY("Floor level", Float) = 0
        _DadoTop("Dado height (0 = none)", Float) = 1.35
        _Height("Storey height", Float) = 3.7
        _Peel("Paint lost", Range(0,1)) = 0.35
        _Rise("Extra loss near the floor", Range(0,1)) = 0.35
        _Leaks("Water stains", Range(0,1)) = 0.5
        _Grime("Grime", Range(0,1)) = 0.5
        [Toggle(_TILES)] _Tiles("Tiles", Float) = 0
        _TileTop("Tile height", Float) = 2.1
        _TileSize("Tile size (m)", Float) = 0.152
        _TileColor("Tile colour", Color) = (0.80,0.82,0.78,1)
        _TileLost("Tiles lost", Range(0,1)) = 0.12
        _Seed("Offset", Float) = 0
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
    half4 _SubTint, _Upper, _Lower, _Line, _TileColor;
    float _SubMeters, _PaintMeters, _FloorY, _DadoTop, _Height, _TileTop, _TileSize, _Seed;
    half _Peel, _Rise, _Leaks, _Grime, _TileLost; float _Grain, _GrainTile; half _GrainStrength;
    CBUFFER_END
    TEXTURE2D(_SubMap); TEXTURE2D(_SubBump); TEXTURE2D(_SubMas); TEXTURE2D(_PaintMap); TEXTURE2D(_PaintBump); TEXTURE2D(_Masks);
    SAMPLER(asylum_trilinear_repeat_aniso8_sampler); SAMPLER(hs_trilinear_repeat_aniso8_sampler);
    #define ASMP asylum_trilinear_repeat_aniso8_sampler
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "Queue"="Geometry" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex HsVertex
            #pragma fragment HsForward
            #pragma shader_feature_local_fragment _TILES
            #include_with_pragmas "Assets/Game/Rendering/Shaders/HsKeywords.hlsl"
            #define HS_PASS_FORWARD
            #include "Assets/Game/Rendering/Shaders/HsLit.hlsl"
            #include "AsylumWallSurface.hlsl"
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
            #pragma shader_feature_local_fragment _TILES
            #define HS_PASS_NORMALS
            #include "Assets/Game/Rendering/Shaders/HsLit.hlsl"
            #include "AsylumWallSurface.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "Meta" Tags { "LightMode"="Meta" } Cull Off
            HLSLPROGRAM
            #pragma vertex HsMetaVertex
            #pragma fragment HsMetaFragment
            #pragma shader_feature EDITOR_VISUALIZATION
            #pragma shader_feature_local_fragment _TILES
            #define HS_PASS_META
            #include "Assets/Game/Rendering/Shaders/HsLit.hlsl"
            #include "AsylumWallSurface.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
