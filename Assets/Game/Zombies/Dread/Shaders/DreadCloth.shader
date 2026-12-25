// Torn cloth in the wind: curtains at broken windows, plastic in a doorway. Hangs by its upper edge, blows along the object's +Z with DreadGust. Vertex colour: r = how loose (0 at the rail, 1 at the hem), g = a number of its own.
// _Push: somebody or something goes through it (xyz world, w = how much), set by DreadPiece.
Shader "Hardscope/Dread/Cloth"
{
    Properties
    {
        [MainTexture] _BaseMap("Base colour, alpha", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Smoothness("Smoothness", Range(0,1)) = 0.2
        _Cutoff("Alpha cutoff", Range(0,1)) = 0.5
        _Translucency("Light through", Range(0,2)) = 1
        _Blow("Blows by (m)", Range(0,2)) = 0.9
        _Still("Moves without wind (m)", Range(0,0.3)) = 0.04
        _Push("Pushed at", Vector) = (0,0,0,0)
    }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma exclude_renderers gles3 glcore
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "DreadGust.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST, _BaseMap_TexelSize, _Push; half4 _BaseColor; half _Smoothness, _Cutoff, _Translucency, _Blow, _Still;
    CBUFFER_END
    TEXTURE2D(_BaseMap); SAMPLER(hs_trilinear_repeat_aniso8_sampler);
    float3 HsMove(float3 p, half4 c)
    {
        float t = _Time.y; float4x4 m = GetObjectToWorldMatrix(); float3 org = m._m03_m13_m23, fwd = normalize(m._m02_m12_m22), side = normalize(m._m00_m10_m20); float x = dot(p - org, side), g = DreadGust(org, t), l = c.r;
        float wave = sin(x * 5.1 + p.y * 2.3 - t * 4.6 + c.g * 2) * 0.5 + sin(x * 2.2 - p.y * 3.4 - t * 3.1) * 0.5, out_ = l * l * (_Blow * g * (0.75 + 0.35 * wave) + _Still * wave) + l * _Blow * g * 0.25;
        if (_Push.w > 0) { float3 d = p - _Push.xyz; d.y *= 0.35; out_ += _Push.w * l * exp(-dot(d, d) * 5); }
        p += fwd * out_ + side * l * 0.05 * wave * (g + 0.2); p.y += min(out_ * out_ * 0.32, l * 1.2); return p;
    }
    half HsAlpha(float2 uv) { half a = SAMPLE_TEXTURE2D(_BaseMap, hs_trilinear_repeat_aniso8_sampler, uv).a; float2 d = uv * _BaseMap_TexelSize.zw; float mip = max(0, 0.5 * log2(max(dot(ddx(d), ddx(d)), dot(ddy(d), ddy(d))))); a *= 1 + mip * 0.25; return (a - _Cutoff) / max(fwidth(a), 1e-3) + 0.5; }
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
            #include_with_pragmas "Assets/Game/Rendering/Shaders/HsKeywords.hlsl"
            #define HS_PASS_FORWARD
            #include "Assets/Game/Rendering/Shaders/HsLit.hlsl"
            #include "DreadClothSurface.hlsl"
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
            #include "DreadClothSurface.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
