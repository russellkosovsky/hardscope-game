// Earth-filled wall units (Tools/maps/outpost/hesco.py). Every cell picks its panel from the sheet, mirrored or not, and its own tint from where it stands; stains run on across the wall.
//   Vertex colour R = cell / 8, G = kind (0 panel, 0.5 torn panel, 1 fill), A = how open to the sky.
Shader "Hardscope/Outpost/Hesco"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Base colour, 2 x 2 panels", 2D) = "white" {} [NoScaleOffset] _BumpMap("Normal", 2D) = "bump" {} [NoScaleOffset] _MetallicGlossMap("Metal, occlusion, -, smoothness", 2D) = "white" {} [NoScaleOffset] _Detail("Fibres: slope, tone", 2D) = "grey" {} [NoScaleOffset] _WorldNoise("World noise", 2D) = "grey" {}
        _BumpScale("Normal strength", Range(0,3)) = 1 _BaseColor("Tint", Color) = (1,1,1,1) _Stain("Water stains", Color) = (0.62,0.57,0.50,1) _Dust("Dust", Color) = (0.76,0.65,0.49,1)
    }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma exclude_renderers gles3 glcore
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor, _Stain, _Dust; half _BumpScale;
    CBUFFER_END
    TEXTURE2D(_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_MetallicGlossMap); TEXTURE2D(_Detail); TEXTURE2D(_WorldNoise); SAMPLER(hs_linear_repeat_sampler); SAMPLER(hs_trilinear_repeat_aniso8_sampler);
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "Queue"="Geometry" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex HescoVertex
            #pragma fragment HsForward
            #include_with_pragmas "Assets/Game/Rendering/Shaders/HsKeywords.hlsl"
            #define HS_PASS_FORWARD
            #include "Assets/Game/Rendering/Shaders/HsLit.hlsl"
            #include "HescoSurface.hlsl"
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
            #pragma vertex HescoVertex
            #pragma fragment HsNormals
            #define HS_PASS_NORMALS
            #include "Assets/Game/Rendering/Shaders/HsLit.hlsl"
            #include "HescoSurface.hlsl"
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
            #include "HescoSurface.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
