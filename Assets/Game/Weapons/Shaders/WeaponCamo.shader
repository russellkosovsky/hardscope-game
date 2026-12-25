// A coat of paint over a gun: URP Lit with the pattern of a camo laid on in the gun's own space, so it neither stretches nor breaks at UV borders and does not swim when parts move.
// It chips to what is under it (_Wear, baked per gun by Tools/weapons/wear.py). All numbers come from GunPaint.cs, in slots of URP Lit's own constant buffer, so it batches with Lit.
Shader "Hardscope/WeaponCamo"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base colour", 2D) = "white" {}
        [MainColor] _BaseColor ("Pattern tint", Color) = (1, 1, 1, 1)
        _MetallicGlossMap ("MAS", 2D) = "white" {}
        _OcclusionMap ("Occlusion", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _DetailAlbedoMap ("Grain", 2D) = "linearGrey" {}
        _DetailNormalMap ("Grain normal", 2D) = "bump" {}
        _DetailMask ("Grain mask", 2D) = "white" {}
        [NoScaleOffset] _Camo ("Pattern: paint, chips or relief in alpha", 2D) = "grey" {}
        [NoScaleOffset] _Wear ("R chips, G takes paint, B rubbed, A dirt", 2D) = "black" {}
        _SpecColor ("Tiles per metre, gloss, metal, relief", Vector) = (3, 0.3, 0, 0)
        _EmissionColor ("Chipping, rubbing, play of gloss, dirt", Vector) = (1, 1, 0.2, 1)
        _Cutoff ("1 = place is stored in the mesh", Float) = 0
        _Smoothness ("Smoothness", Range(0, 1)) = 1
        _OcclusionStrength ("Occlusion strength", Range(0, 1)) = 1
        _BumpScale ("Normal strength", Float) = 1
        _DetailAlbedoMapScale ("Grain strength", Float) = 1
        _DetailNormalMapScale ("Grain normal strength", Float) = 0.14
        [HideInInspector] _Metallic ("", Float) = 1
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
            #pragma vertex CamoVertex
            #pragma fragment CamoFragment
            #define _NORMALMAP 1
            #define _METALLICSPECGLOSSMAP 1
            #define _OCCLUSIONMAP 1
            #define _DETAIL_MULX2 1
            #define REQUIRES_WORLD_SPACE_POS_INTERPOLATOR 1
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

            TEXTURE2D(_Camo); SAMPLER(sampler_Camo); TEXTURE2D(_Wear); SAMPLER(sampler_Wear);
            static float3 _At, _World; static half3 _Facing, _Normal; static half4 _Tangent;     // this pixel: place and facing on the gun, then in the world

            void CamoSurface(float2 uv, out SurfaceData s)
            {
                InitializeStandardLitSurfaceData(uv, s);                                              // the gun as it is, scratches and grain included
                half4 wear = SAMPLE_TEXTURE2D(_Wear, sampler_Wear, uv);
                float3 p = _At, px = ddx(p), py = ddy(p); half3 n = normalize(_Facing);

                // Laid round the gun like a sheet over a rod: up the left side, over the top, down the right. Only the underside, the right edge and the ends are cut, and those cuts wander.
                half wander = 0.09 * (sin(p.z * 61 + 2.0 * sin(p.y * 97)) + sin(p.z * 143 + p.x * 170));
                half2 turn = half2(n.y > wander - 0.42 ? 1 : -1, n.x > wander + 0.20 ? -1 : 1); bool end = abs(n.z) > 0.74 + wander;
                float3 U = end ? float3(1, 0, 0) : float3(0, 0, 1), V = end ? float3(0, 1, 0) : float3(turn, 0); float k = _SpecColor.x;
                float2 at = k * float2(dot(U, p), dot(V, p)) + float2(turn.y * 0.31, turn.x * 0.17) + (end ? 0.43 : 0), ax = k * float2(dot(U, px), dot(V, px)), ay = k * float2(dot(U, py), dot(V, py));
                half4 c = SAMPLE_TEXTURE2D_GRAD(_Camo, sampler_Camo, at, ax, ay);

                // Edges first, then what hands rub, then scratches. Under the paint is the gun's own finish, and at the very edge bare steel.
                half worn = wear.r * _EmissionColor.x + wear.b * _EmissionColor.y, chip = worn + (c.a - 0.5) * 0.9 * saturate(0.35 + 2 * worn), gone = smoothstep(0.55, 0.62, chip), rim = smoothstep(0.40, 0.56, chip);
                half steel = smoothstep(0.86, 1.1, chip) * saturate(s.metallic * 1.5) * wear.g;
                s.albedo = lerp(s.albedo, half3(0.40, 0.385, 0.36), steel * 0.85); s.smoothness = lerp(s.smoothness, 0.52, steel); s.metallic = lerp(s.metallic, 1, steel);

                half dirt = lerp(1, saturate(wear.a * 2), _EmissionColor.w), on = wear.g * (1 - gone);
                half3 paint = c.rgb * _BaseColor.rgb * dirt * (1 - 0.30 * rim) * (1 - 0.18 * wear.b);
                half gloss = saturate(_SpecColor.y + (c.a - 0.5) * _EmissionColor.z + 0.16 * wear.b - 0.25 * (1 - dirt));

                // Relief: threads and cuts of the pattern, and the thickness of the paint where it ends. Height to normal without tangents (Mikkelsen).
                float2 rise = -float2(ddx(gone), ddy(gone)) * wear.g * 0.00022;
                [branch] if (_SpecColor.w > 0)
                {
                    const float e = 1.0 / 1024; float2 g = (float2(SAMPLE_TEXTURE2D_GRAD(_Camo, sampler_Camo, at + float2(e, 0), ax, ay).a, SAMPLE_TEXTURE2D_GRAD(_Camo, sampler_Camo, at + float2(0, e), ax, ay).a) - c.a) / e;
                    rise += float2(dot(g, ax), dot(g, ay)) * _SpecColor.w * on * saturate(1.7 - 410 * max(length(ax), length(ay)));      // gone where a pixel covers four texels, or it glitters
                }
                float3 wx = ddx(_World), wy = ddy(_World), N = normalize(_Normal), r1 = cross(wy, N), r2 = cross(N, wx); float det = dot(wx, r1);
                float3 lean = -sign(det) * (rise.x * r1 + rise.y * r2) / max(abs(det), 1e-12), T = normalize(_Tangent.xyz); s.normalTS = normalize(s.normalTS + half3(clamp(float2(dot(lean, T), dot(lean, _Tangent.w * cross(N, T))), -1.2, 1.2), 0));

                s.albedo = lerp(s.albedo, paint, on); s.metallic = lerp(s.metallic, _SpecColor.z, on); s.smoothness = lerp(s.smoothness, gloss, on);
            }
            #define InitializeStandardLitSurfaceData CamoSurface
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            struct CamoIn { Attributes lit; float3 place : TEXCOORD3; float3 facing : TEXCOORD5; };
            struct CamoOut { Varyings lit; float3 place : TEXCOORD8; half3 facing : TEXCOORD9; };
            CamoOut CamoVertex(CamoIn i) { CamoOut o; o.lit = LitPassVertex(i.lit); bool stored = _Cutoff > 0.5; o.place = stored ? i.place : i.lit.positionOS.xyz; o.facing = (half3)(stored ? i.facing : i.lit.normalOS); return o; }
            void CamoFragment(CamoOut i, out half4 colour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint layers : SV_Target1
            #endif
            )
            {
                _At = i.place; _Facing = i.facing; _World = i.lit.positionWS; _Normal = (half3)i.lit.normalWS; _Tangent = i.lit.tangentWS;
                LitPassFragment(i.lit, colour
            #ifdef _WRITE_RENDERING_LAYERS
                    , layers
            #endif
                );
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
