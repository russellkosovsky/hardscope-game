// The surface shader for maps: URP/Lit's own property names plus world-scale mapping, a second blended material, wet ground with puddles, and edge wear.
//   Swap it onto a URP/Lit material and it looks the same. Then switch on what you need (the keywords are set by the toggles below):
//   _MAPPING     UV = the mesh's own UVs times _BaseMap tiling.  Planar = metres in the world, one sample.  Triplanar = the same, blended, for round or slanted shapes (3x cost).
//                _MetersPerTile is the real size one texture covers.
//   _LAYER2      a second material. Where: vertex colour R (1 = first, 0 = second) + _BlendUp on top-facing parts + _BlendNoise patches, shifted by _BlendBias. Blended by height so it settles into cracks.
//   _WETNESS     _Wetness darkens and polishes everything; _PuddleAmount (0-1 of the area) fills low spots on flat ground with still water. Vertex colour B paints extra puddles (1 = none).
//   _EDGEWEAR    vertex colour G (1 = none, 0 = worn) exposes _WearColor, broken up by noise.
//   _Grain       what it is made of, for the eye half a metre away. Set by the table in Editor/CloseGrain.cs, see HsGrain.hlsl.
//   Vertex colour A multiplies occlusion. Meshes without colours read white, so they look normal.
//   Script use: material.SetFloat("_Mapping", 1); material.EnableKeyword("_MAPPING_PLANAR"); or Hardscope.EditorTools.WorldMaterials.Make(...).
Shader "Hardscope/WorldLit"
{
    Properties
    {
        [MainTexture] _BaseMap("Base colour", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Range(0,3)) = 1
        _MetallicGlossMap("MAS (R metal, G occlusion, A smooth)", 2D) = "white" {}
        _Metallic("Metallic x", Range(0,1)) = 1
        _Smoothness("Smoothness x", Range(0,2)) = 1
        _OcclusionStrength("Occlusion", Range(0,1)) = 1
        [KeywordEnum(UV, Planar, Triplanar)] _Mapping("Mapping", Float) = 0
        _MetersPerTile("Metres per tile", Float) = 2
        _Macro("Large-scale variation", Range(0,1)) = 0.25
        [Toggle(_LAYER2)] _Layer2("Second material", Float) = 0
        [NoScaleOffset] _BaseMap2("Base colour 2", 2D) = "grey" {}
        _BaseColor2("Tint 2", Color) = (1,1,1,1)
        [NoScaleOffset][Normal] _BumpMap2("Normal 2", 2D) = "bump" {}
        [NoScaleOffset] _MetallicGlossMap2("MAS 2", 2D) = "white" {}
        _MetersPerTile2("Metres per tile 2 (or UV tiling)", Float) = 2
        _BlendUp("Blend on top faces", Range(0,1)) = 0
        _BlendNoise("Blend in patches", Range(0,2)) = 0
        _BlendNoiseMeters("Patch size (m)", Float) = 6
        _BlendBias("Blend bias", Range(-1,1)) = 0
        _BlendSharp("Blend sharpness", Range(1,20)) = 6
        [Toggle(_WETNESS)] _WetnessOn("Wetness", Float) = 0
        _Wetness("Wetness", Range(0,1)) = 0.6
        _PuddleAmount("Puddles", Range(0,1)) = 0.35
        _PuddleMeters("Puddle spacing (m)", Float) = 7
        _PuddleColor("Puddle tint (0.29 = clear)", Color) = (0.30,0.29,0.27,1)
        [Toggle(_EDGEWEAR)] _EdgeWear("Edge wear", Float) = 0
        _WearColor("Wear colour", Color) = (0.55,0.54,0.52,1)
        _WearMetallic("Wear metallic", Range(0,1)) = 1
        _WearSmoothness("Wear smoothness", Range(0,1)) = 0.55
        [Toggle(_EMISSION)] _Emission("Emission", Float) = 0
        [HDR] _EmissionColor("Emission colour", Color) = (0,0,0)
        [NoScaleOffset] _EmissionMap("Emission map", 2D) = "white" {}
        [NoScaleOffset] _WorldNoise("World noise", 2D) = "grey" {}
        [Enum(None,0,Metal,1,Stone,2,Wood along U,3,Cloth,4,Wood along V,5)] _Grain("Close-up grain", Float) = 0
        _GrainTile("Grain: repeats per UV unit, below 0 per metre", Float) = -3
        _GrainStrength("Grain strength", Range(0,2)) = 1
        _DetailTile("Fine normal: repeats per UV unit (0 = none)", Float) = 0
        [NoScaleOffset] _InkMap("Lettering: distance to its edge (R), share painted (G)", 2D) = "black" {}
        _InkRect("Lettering: corner in UV, one over its size (0 = none)", Vector) = (0,0,0,0)
        _InkColor("Lettering: colour", Color) = (1,1,1,1)
        [NoScaleOffset][Normal] _DetailNormalMap("Fine normal", 2D) = "bump" {}
        _DetailNormalMapScale("Fine normal strength", Range(0,2)) = 1
        [NoScaleOffset] _GrainMap("Grain map", 2DArray) = "" {}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma exclude_renderers gles3 glcore
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST; half4 _BaseColor, _BaseColor2, _PuddleColor, _WearColor, _EmissionColor;
    float _MetersPerTile, _MetersPerTile2, _BlendNoiseMeters, _PuddleMeters, _Grain, _GrainTile, _DetailTile; float4 _InkRect; half4 _InkColor;
    half _BumpScale, _Metallic, _Smoothness, _OcclusionStrength, _Macro, _BlendUp, _BlendNoise, _BlendBias, _BlendSharp, _Wetness, _PuddleAmount, _WearMetallic, _WearSmoothness, _GrainStrength, _DetailNormalMapScale;
    CBUFFER_END
    TEXTURE2D(_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_MetallicGlossMap); TEXTURE2D(_BaseMap2); TEXTURE2D(_BumpMap2); TEXTURE2D(_MetallicGlossMap2); TEXTURE2D(_EmissionMap); TEXTURE2D(_WorldNoise); TEXTURE2D(_DetailNormalMap); TEXTURE2D(_InkMap);
    #define HS_GRAIN // close up, see HsGrain.hlsl
    #ifdef _WETNESS
    #define HS_FLOOD // standing water, see HsLit.hlsl
    #endif
    SAMPLER(hs_linear_repeat_sampler); SAMPLER(hs_trilinear_repeat_aniso8_sampler);
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "Queue"="Geometry" }
        Cull [_Cull]
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex HsVertex
            #pragma fragment HsForward
            #pragma shader_feature_local_fragment _MAPPING_UV _MAPPING_PLANAR _MAPPING_TRIPLANAR
            #pragma shader_feature_local_fragment _LAYER2
            #pragma shader_feature_local_fragment _WETNESS
            #pragma shader_feature_local_fragment _EDGEWEAR
            #pragma shader_feature_local_fragment _EMISSION
            #include_with_pragmas "HsKeywords.hlsl"
            #define HS_PASS_FORWARD
            #include "HsLit.hlsl"
            #include "WorldLitSurface.hlsl"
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
            #include "HsLit.hlsl"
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
            #pragma shader_feature_local_fragment _MAPPING_UV _MAPPING_PLANAR _MAPPING_TRIPLANAR
            #pragma shader_feature_local_fragment _LAYER2
            #pragma shader_feature_local_fragment _WETNESS
            #define HS_PASS_NORMALS
            #include "HsLit.hlsl"
            #include "WorldLitSurface.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "Meta" Tags { "LightMode"="Meta" } Cull Off
            HLSLPROGRAM
            #pragma vertex HsMetaVertex
            #pragma fragment HsMetaFragment
            #pragma shader_feature EDITOR_VISUALIZATION
            #pragma shader_feature_local_fragment _MAPPING_UV _MAPPING_PLANAR _MAPPING_TRIPLANAR
            #pragma shader_feature_local_fragment _LAYER2
            #pragma shader_feature_local_fragment _EMISSION
            #define HS_PASS_META
            #include "HsLit.hlsl"
            #include "WorldLitSurface.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
