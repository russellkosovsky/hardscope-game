// The flag of Domination (CaptureFlag.cs): woven cloth that flies as it was simulated, two colours with a level between them, a letter and an emblem.
Shader "Hardscope/Flag"
{
    Properties
    {
        [NoScaleOffset] _Letters("Letters A B C", 2D) = "black" {} [NoScaleOffset] _Sides("Emblems Alpha Bravo, wear", 2D) = "grey" {} [NoScaleOffset] _Wind("Flight", 3D) = "" {}
        _Old("Colour now", Color) = (0.46,0.455,0.43,1) _New("Colour coming", Color) = (0.17,0.4,0.6,1) _Ink("Letter", Color) = (0.93,0.91,0.88,1) _Letter("Which letter", Vector) = (1,0,0,0) _SideOld("Emblem now", Vector) = (0,0,0,0) _SideNew("Emblem coming", Vector) = (0,0,0,0)
        _Fill("Taken", Range(0,1)) = 0 _Phase("Phase", Float) = 0 _Pace("Loops a second", Float) = 0.125 _Through("Light through", Range(0,2)) = 0.9
    }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma exclude_renderers gles3 glcore
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    half4 _Old, _New, _Ink, _Letter, _SideOld, _SideNew; float _Fill, _Phase, _Pace; half _Through;
    CBUFFER_END
    TEXTURE2D(_Letters); TEXTURE2D(_Sides); TEXTURE3D(_Wind); SAMPLER(sampler_Wind); SAMPLER(hs_trilinear_clamp_aniso8_sampler); SAMPLER(hs_linear_clamp_sampler);
    #define HS_MOVE
    float3 HsMove(float3 p, half4 c);
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" } Cull Off
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex HsVertex
            #pragma fragment HsForward
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include_with_pragmas "Assets/Game/Rendering/Shaders/HsKeywords.hlsl"
            #define HS_PASS_FORWARD
            #include "Assets/Game/Rendering/Shaders/HsLit.hlsl"
            #include "Flag.hlsl"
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
            #include "Flag.hlsl"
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
            #include "Flag.hlsl"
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
            #include "Flag.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
