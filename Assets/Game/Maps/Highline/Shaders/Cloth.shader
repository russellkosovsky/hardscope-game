// Cloth in the wind on HIGHLINE: debris nets, pennants, a loose tarpaulin. Gusts run along the cloth from the west; the light runs with them because the normal follows the wave.
//   Vertex colour: R = held (1 = tied, 0 = free), G = own rhythm, B = the way the wind pushes it (yaw / 360), A = whole (towards 0 it is frayed away).
Shader "Hardscope/Highline/Cloth"
{
    Properties
    {
        [MainTexture] _BaseMap("Base colour, alpha", 2D) = "white" {} [MainColor] _BaseColor("Tint", Color) = (1,1,1,1) [NoScaleOffset] _WorldNoise("World noise", 2D) = "grey" {}
        _Wind("Sway (m)", Range(0,1.5)) = 0.25 _Speed("Speed", Range(0.3,6)) = 1 _Lift("Lift", Range(0,1)) = 0 _Through("Light through", Color) = (0.2,0.2,0.2,1) _Smoothness("Smoothness", Range(0,1)) = 0.2
        [Toggle(_CLEAR)] _Clear("Seen through", Float) = 0 [HideInInspector] _Src("", Float) = 1 [HideInInspector] _Dst("", Float) = 0 [HideInInspector] _ZWrite("", Float) = 1
    }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma exclude_renderers gles3 glcore
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST; half4 _BaseColor, _Through; float _Wind, _Speed, _Lift; half _Smoothness;
    CBUFFER_END
    TEXTURE2D(_BaseMap); TEXTURE2D(_WorldNoise); SAMPLER(hs_trilinear_repeat_aniso8_sampler); SAMPLER(hs_linear_repeat_sampler);
    float2 Push(half4 c) { float y = c.b * 6.28319; return float2(sin(y), cos(y)); }
    float Wave(float3 p, float2 d, float own)
    {
        float t = _Time.y, a = dot(p.xz, float2(d.y, -d.x)) * (d.y < 0 ? -1 : 1), gust = .62 + .30 * sin(t * .7 - dot(p.xz, float2(.09, .05))) + .22 * sin(t * 1.7 - dot(p.xz, float2(.16, .1)) + 1.3), k = _Speed; own *= 6.28319;
        return gust * (.42 + .34 * sin(a * 1.7 * k - t * 3.1 * k + p.y * .8 + own) + .20 * sin(a * 3.4 * k - t * 5.3 * k - p.y * 1.9 + own * 2) + .10 * sin(a * 6.1 * k - t * 8.9 * k + p.y * 3.1 + own * 3));
    }
    float3 HsMove(float3 p, half4 c) { float2 d = Push(c); float w = Wave(p, d, c.g) * _Wind * (1 - c.r); p.xz += d * w; p.y += abs(w) * _Lift; return p; }
    half HsAlpha(float2 uv) { return 1; }
    #define HS_MOVE
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" } Cull Off
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } Blend [_Src] [_Dst], One OneMinusSrcAlpha ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma vertex HsVertex
            #pragma fragment ClothForward
            #pragma shader_feature_local_fragment _CLEAR
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include_with_pragmas "Assets/Game/Rendering/Shaders/HsKeywords.hlsl"
            #ifdef _CLEAR // What lies on the screen behind a net is not the net's. The declaration of the occlusion keyword has to stay: in variants without it Unity makes it a constant, and the include would make it a second time.
            #undef _DBUFFER_MRT3
            #ifdef _SCREEN_SPACE_OCCLUSION
            #undef _SCREEN_SPACE_OCCLUSION
            #define _SCREEN_SPACE_OCCLUSION 0
            #endif
            #undef _SCREEN_SPACE_REFLECTION_KEYWORD_DECLARED
            #endif
            #define HS_PASS_FORWARD
            #include "Assets/Game/Rendering/Shaders/HsLit.hlsl"
            #include "ClothSurface.hlsl"
            half4 ClothForward(Varyings v, bool front : SV_IsFrontFace) : SV_Target
            {
                half4 c = HsForward(v, front);
            #ifdef _CLEAR
                c.rgb = MixVolumetricFog(c.rgb, c.a, 0, false, v.positionCS);
            #endif
                return c;
            }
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
            #include "ClothSurface.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
