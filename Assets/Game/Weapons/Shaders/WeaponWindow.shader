// The view through a sight. A real tube is long, so from where the eye sits it is mostly wall; with both eyes open nobody notices, on a screen it is a keyhole.
// Opened before the gun is drawn: everything of the gun behind the rear glass fails the depth test, and the picture of the world camera stays. In a scope only the picture in the eyepiece is opened, see Hole.
// Shut after it (second material, end of the opaque queue): muzzle flash and smoke are drawn later and belong into the picture.
Shader "Hardscope/WeaponWindow"
{
    Properties { _Shut ("Shut it again", Float) = 0 _Square ("Square window, as in WeaponDot", Float) = 0 _Deep ("Of a scope", Float) = 0 [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry-100" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            ZTest [_ZTest]
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "WeaponDot.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Shut, _Square, _Deep, _ZTest;
            CBUFFER_END
            half4 Frag(V i, out float depth : SV_Depth) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); clip(_Deep > 0 ? i.hole.z - 0.01 - distance(i.disc, i.hole.xy) : Through(normalize(i.ws - GetCameraPositionWS()), Axis()) ? 1 : -1);
                // The rim of the disc sits in the wall of the tube and keeps its depth. A hair behind the glass, so that the glass itself passes.
                if (_Shut > 0) { clip(0.96 - Rim(i.disc, _Square)); depth = UNITY_RAW_FAR_CLIP_VALUE; } else depth = lerp(i.p.z, UNITY_RAW_FAR_CLIP_VALUE, 0.001);
                return 0;
            }
            ENDHLSL
        }
    }
}
