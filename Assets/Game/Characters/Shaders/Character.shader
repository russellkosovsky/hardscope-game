// Bodies: URP lit plus blood, dirt, burning, glowing eyes, missing limbs and a dissolve. Written by hand on top of URP's own lit passes (17.7).
Shader "Hardscope/Character"
{
    Properties
    {
        [MainTexture] _BaseMap("Base colour (A cut-out)", 2D) = "white" {}
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        [NoScaleOffset] _MasMap("R metal, G occlusion, B cloth / glow, A smoothness", 2D) = "white" {}
        [NoScaleOffset] _GrimeMap("R splash, G smear, B dirt, A noise", 2D) = "black" {}
        _GrimeOffset("Grime offset, tiling", Vector) = (0, 0, 1.5, 0)
        [MainColor] _BaseColor("Colour (A dissolves)", Color) = (1, 1, 1, 1)
        _ClothTint("Cloth tint", Color) = (1, 1, 1, 1)
        _SkinTint("Skin tint", Color) = (1, 1, 1, 1)
        [HDR] _GlowColor("Eye glow", Color) = (0, 0, 0, 1)
        [HDR] _BurnColor("Embers", Color) = (3, 0.7, 0.12, 1)
        _Cutoff("Cut-out", Range(0, 1)) = 0.4
        _Smoothness("Smoothness", Range(0, 1.5)) = 1
        _BumpScale("Normal strength", Range(0, 2)) = 1
        _Blood("Blood", Range(0, 1)) = 0
        _Dirt("Dirt", Range(0, 1)) = 0
        _Burn("Burn", Range(0, 1)) = 0
        _Wet("Wet", Range(0, 1)) = 0
        _Frost("Rime", Range(0, 1)) = 0
        _Fill("Light on the outline", Range(0, 3)) = 0
        _Lift("More of the light in dark places", Range(0, 1)) = 0
        _Matt("Cloth mirrors less", Range(0, 1)) = 0
        _Own("Cloth keeps its hue", Range(0, 1)) = 0
        _Gone("Missing parts", Float) = 0
        _Ash("Burnt away", Range(0, 1)) = 0
        [HideInInspector] _Metallic("", Float) = 0
        [HideInInspector] _OcclusionStrength("", Float) = 1
        [Toggle(_ALPHATEST_ON)] _AlphaClip("Cut-out", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "Queue" = "Geometry" }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull[_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #define _NORMALMAP 1
            #define _METALLICSPECGLOSSMAP 1
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _LIGHT_FALLOFF_QUADRATIC
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_REFLECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            // No _DBUFFER: tyre tracks and stains on the ground are boxes 0.8 m high and painted the legs up to a hard line across the thighs.
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _VOLUMETRIC_FOG
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _EXPOSURE
            #include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON
            #pragma multi_compile_fragment _ LIGHTMAP_BICUBIC_SAMPLING
            #pragma multi_compile_fragment _ REFLECTION_PROBE_ROTATION
            #pragma multi_compile _ USE_LEGACY_LIGHTMAPS
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include "CharacterInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            Varyings Vert(A i)
            {
                Attributes a = (Attributes)0; a.positionOS = i.positionOS; a.normalOS = i.normalOS; a.tangentOS = i.tangentOS; a.texcoord = i.uv; UNITY_TRANSFER_INSTANCE_ID(i, a);
                Varyings o = LitPassVertex(a); half soak; bool hidden = PartHidden(i.color, soak);
                if (PartOf(i.color) == EYE_PART) o.positionCS = EyeLight(i.positionOS.xyz, i.color); else if (hidden) o.positionCS = NOWHERE;
                o.tangentWS.w *= 1 + soak;      // the soak rides along with the tangent sign
                return o;
            }
            void Frag(Varyings i, out half4 color : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint layers : SV_Target1
            #endif
            )
            {
                Dissolve(i.positionCS); g_Far = FarGlow(i.positionCS.w); g_Soak = saturate(abs(i.tangentWS.w) - 1); i.tangentWS.w = i.tangentWS.w < 0 ? -1 : 1;
                g_Normal = i.normalWS; g_Tangent = i.tangentWS.xyz; g_Bitangent = cross(i.normalWS, i.tangentWS.xyz) * i.tangentWS.w; g_View = GetWorldSpaceNormalizeViewDir(i.positionWS); g_Away = i.positionCS.w * 2.1 / abs(UNITY_MATRIX_P._m11);
                LitPassFragment(i, color
                #ifdef _WRITE_RENDERING_LAYERS
                    , layers
                #endif
                );
                half3 fog = BlendDistanceFog(half3(0, 0, 0), i.positionCS); color.rgb = OwnHue(Lifted(max(color.rgb - fog - g_Rim, 0)) + g_Rim) + fog;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull[_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #define _NORMALMAP 1
            #define _METALLICSPECGLOSSMAP 1
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "CharacterInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct W { Varyings v; float2 uv : TEXCOORD9; };      // the holes of a burning body need the UVs in every pass
            W Vert(A i) { Attributes a = (Attributes)0; a.positionOS = i.positionOS; a.normalOS = i.normalOS; a.texcoord = i.uv; UNITY_TRANSFER_INSTANCE_ID(i, a); W o; o.v = ShadowPassVertex(a); o.uv = i.uv; HIDE_PART(i.color, o.v.positionCS) return o; }
            half4 Frag(W i) : SV_TARGET { Dissolve(i.v.positionCS); BurnAway(i.uv); return ShadowPassFragment(i.v); }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull[_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #define _NORMALMAP 1
            #define _METALLICSPECGLOSSMAP 1
            #pragma shader_feature_local _ALPHATEST_ON
            
            #include "CharacterInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct W { Varyings v; float2 uv : TEXCOORD9; };      // the holes of a burning body need the UVs in every pass
            W Vert(A i) { Attributes a = (Attributes)0; a.position = i.positionOS; a.texcoord = i.uv; UNITY_TRANSFER_INSTANCE_ID(i, a); W o; o.v = DepthOnlyVertex(a); o.uv = i.uv; HIDE_PART(i.color, o.v.positionCS) return o; }
            half Frag(W i) : SV_TARGET { Dissolve(i.v.positionCS); BurnAway(i.uv); return DepthOnlyFragment(i.v); }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On Cull[_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #define _NORMALMAP 1
            #define _METALLICSPECGLOSSMAP 1
            #pragma shader_feature_local _ALPHATEST_ON
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile _ _WRITE_SMOOTHNESS
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "CharacterInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct W { Varyings v; float2 uv : TEXCOORD9; };      // the holes of a burning body need the UVs in every pass
            W Vert(A i) { Attributes a = (Attributes)0; a.positionOS = i.positionOS; a.normal = i.normalOS; a.tangentOS = i.tangentOS; a.texcoord = i.uv; UNITY_TRANSFER_INSTANCE_ID(i, a); W o; o.v = DepthNormalsVertex(a); o.uv = i.uv; HIDE_PART(i.color, o.v.positionCS) return o; }
            void Frag(W i, out half4 n : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint layers : SV_Target1
            #endif
            )
            {
                Dissolve(i.v.positionCS); BurnAway(i.uv); DepthNormalsFragment(i.v, n
                #ifdef _WRITE_RENDERING_LAYERS
                    , layers
                #endif
                );
            }
            ENDHLSL
        }
    }
    FallBack Off
}
