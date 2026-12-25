// The Forge finish: URP Lit turned to dark etched steel. _EmissionMap is baked per weapon by Tools/weapons/forge.py: R = etched line, G = 0..1 along the gun, B = heat noise.
// Embers wander slowly along the etching. Same constant buffer as URP Lit, so it batches with it.
Shader "Hardscope/WeaponForge"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base colour", 2D) = "white" {}
        [MainColor] _BaseColor ("Steel tint", Color) = (0.30, 0.31, 0.34, 1)
        _MetallicGlossMap ("MAS", 2D) = "white" {}
        _OcclusionMap ("Occlusion", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _EmissionMap ("Etching", 2D) = "black" {}
        [HDR] _EmissionColor ("Ember", Color) = (1.7, 0.30, 0.04, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 1
        _OcclusionStrength ("Occlusion strength", Range(0, 1)) = 1
        _BumpScale ("Normal strength", Float) = 1
        [HideInInspector] _Metallic ("", Float) = 1
        [HideInInspector] _Cutoff ("", Float) = 0.5
        [HideInInspector] _SpecColor ("", Color) = (0.2, 0.2, 0.2, 1)
        [HideInInspector] _Cull ("", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex LitPassVertex
            #pragma fragment LitPassFragment
            #define _NORMALMAP 1
            #define _EMISSION 1
            #define _METALLICSPECGLOSSMAP 1
            #define _OCCLUSIONMAP 1
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _VOLUMETRIC_FOG
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _EXPOSURE
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"

            void ForgeSurface(float2 uv, out SurfaceData s)
            {
                InitializeStandardLitSurfaceData(uv, s);
                half4 etch = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uv);
                half lum = dot(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb, half3(0.3, 0.6, 0.1));
                // Blued steel: keeps the wear of the original paint as tone, loses its colour.
                s.albedo = _BaseColor.rgb * (0.25 + 1.6 * saturate(lum * 2)); s.metallic = lerp(s.metallic, 1, 0.75); s.smoothness = saturate(s.smoothness * 0.55 + 0.3);
                // The etching itself is bare brushed steel.
                s.albedo = lerp(s.albedo, half3(0.34, 0.32, 0.30), etch.r * 0.8); s.smoothness = lerp(s.smoothness, 0.42, etch.r); s.metallic = lerp(s.metallic, 1, etch.r);
                // Heat wanders through it: most lines stay cold, a few glow, and a slow wave runs to the muzzle.
                half heat = smoothstep(0.52, 0.85, etch.b + 0.10 * sin(_Time.y * 0.7 + etch.g * 9)); half wave = frac(etch.g * 0.7 + etch.b * 0.2 - _Time.y * 0.09); wave = smoothstep(0.7, 0.9, wave) * smoothstep(1.0, 0.93, wave);
                s.emission = _EmissionColor.rgb * etch.r * (0.012 + heat * 0.5 + wave * 0.35 * smoothstep(0.35, 0.6, etch.b));
            }
            #define InitializeStandardLitSurfaceData ForgeSurface
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
