// Thin things cut out of a texture: chain-link, razor wire, netting, grass, leaves. Alpha-to-coverage keeps edges smooth with MSAA and at a distance.
//   _Wind sways by vertex colour R (1 = still, 0 = tip moves). _Translucency lets the sun glow through leaves and cloth.
Shader "Hardscope/Cutout"
{
    Properties
    {
        [MainTexture] _BaseMap("Base colour, alpha", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [NoScaleOffset][Normal] _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Range(0,2)) = 1
        [NoScaleOffset] _MetallicGlossMap("MAS", 2D) = "white" {}
        _Metallic("Metallic x", Range(0,1)) = 0
        _Smoothness("Smoothness x", Range(0,1)) = 0.3
        _Cutoff("Alpha cutoff", Range(0,1)) = 0.5
        _Translucency("Light through", Range(0,1)) = 0
        _Wind("Wind sway (m)", Range(0,0.5)) = 0
    }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma exclude_renderers gles3 glcore
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST, _BaseMap_TexelSize; half4 _BaseColor; half _BumpScale, _Metallic, _Smoothness, _Cutoff, _Translucency, _Wind;
    CBUFFER_END
    TEXTURE2D(_BaseMap); SAMPLER(hs_trilinear_repeat_aniso8_sampler); TEXTURE2D(_BumpMap); TEXTURE2D(_MetallicGlossMap);
    float3 HsMove(float3 p, half4 c) { float t = _Time.y; float g = sin(t * 1.3 + p.x * 0.35 + p.z * 0.27) + 0.5 * sin(t * 3.1 + p.x * 1.1 - p.z * 0.9); p.xz += float2(0.8, 0.6) * g * _Wind * (1 - c.r); return p; }
    // 0.5 at the edge. Alpha is widened with distance because mip-mapping thins it out.
    half HsAlpha(float2 uv) { uv = uv * _BaseMap_ST.xy + _BaseMap_ST.zw; half a = SAMPLE_TEXTURE2D(_BaseMap, hs_trilinear_repeat_aniso8_sampler, uv).a * _BaseColor.a; float2 d = uv * _BaseMap_TexelSize.zw; float mip = max(0, 0.5 * log2(max(dot(ddx(d), ddx(d)), dot(ddy(d), ddy(d))))); a *= 1 + mip * 0.25; return (a - _Cutoff) / max(fwidth(a), 1e-3) + 0.5; }
    #define HS_MOVE
    #define HS_CUTOUT
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Cull Off
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } AlphaToMask On
            HLSLPROGRAM
            #pragma vertex HsVertex
            #pragma fragment HsForward
            #include_with_pragmas "HsKeywords.hlsl"
            #define HS_PASS_FORWARD
            #include "HsLit.hlsl"
            #include "CutoutSurface.hlsl"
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
            #define HS_PASS_NORMALS
            #include "HsLit.hlsl"
            #include "CutoutSurface.hlsl"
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
            #include "CutoutSurface.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
