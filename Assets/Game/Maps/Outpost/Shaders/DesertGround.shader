// Desert floor: four scanned grounds mapped in world metres and blended by height, so sand settles between stones. The mesh paints where each one goes:
//   vertex colour R = road (packed dirt), G = stones, B = the fourth ground (burnt soil, or rock on the hills), A = loose sand drifted over everything.
Shader "Hardscope/Outpost/DesertGround"
{
    Properties
    {
        [NoScaleOffset] _Sand("Sand", 2D) = "white" {} [NoScaleOffset] _SandN("Sand normal", 2D) = "bump" {} [NoScaleOffset] _SandM("Sand MAS", 2D) = "white" {}
        [NoScaleOffset] _Road("Road", 2D) = "white" {} [NoScaleOffset] _RoadN("Road normal", 2D) = "bump" {} [NoScaleOffset] _RoadM("Road MAS", 2D) = "white" {}
        [NoScaleOffset] _Stone("Stones", 2D) = "white" {} [NoScaleOffset] _StoneN("Stones normal", 2D) = "bump" {} [NoScaleOffset] _StoneM("Stones MAS", 2D) = "white" {}
        [NoScaleOffset] _Burn("Fourth", 2D) = "white" {} [NoScaleOffset] _BurnN("Fourth normal", 2D) = "bump" {} [NoScaleOffset] _BurnM("Fourth MAS", 2D) = "white" {}
        _Metres("Metres per tile: sand, road, stones, fourth", Vector) = (2, 5, 2.5, 2.2)
        _Bump("Normal strength: sand, road, stones, fourth", Vector) = (1, 1, 1.2, 1)
        _Tint("Tint", Color) = (1,1,1,1) _TintFourth("Tint fourth", Color) = (1,1,1,1)
        _Macro("Large-scale variation", Range(0,1)) = 0.35
        [NoScaleOffset] _WorldNoise("World noise", 2D) = "grey" {}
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
    float4 _Metres, _Bump; half4 _Tint, _TintFourth; half _Macro; float _Grain, _GrainTile; half _GrainStrength;
    CBUFFER_END
    TEXTURE2D(_Sand); TEXTURE2D(_SandN); TEXTURE2D(_SandM); TEXTURE2D(_Road); TEXTURE2D(_RoadN); TEXTURE2D(_RoadM); TEXTURE2D(_Stone); TEXTURE2D(_StoneN); TEXTURE2D(_StoneM); TEXTURE2D(_Burn); TEXTURE2D(_BurnN); TEXTURE2D(_BurnM); TEXTURE2D(_WorldNoise);
    SAMPLER(hs_linear_repeat_sampler); SAMPLER(hs_trilinear_repeat_aniso8_sampler);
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
            #include_with_pragmas "Assets/Game/Rendering/Shaders/HsKeywords.hlsl"
            #define HS_PASS_FORWARD
            #include "Assets/Game/Rendering/Shaders/HsLit.hlsl"
            #include "DesertGroundSurface.hlsl"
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
            #include "DesertGroundSurface.hlsl"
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
            #include "DesertGroundSurface.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
