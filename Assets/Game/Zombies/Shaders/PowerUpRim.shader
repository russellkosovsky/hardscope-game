// The line of light round a power-up: its own shape a finger's breadth larger, seen from inside, in its own colour. Far away it stays two pixels wide. The mesh has one normal per point (BuildZmArt.Rim), or it would tear at the edges.
Shader "Hardscope/Zombies/PowerUpRim"
{
    Properties { [HDR] _Own("Its own colour", Color) = (1,0.5,0.1,1) _Width("Width (m)", Float) = 0.009 _Back("Pushed back (m)", Float) = 0.05 _Pixels("At least, in pixels", Float) = 2 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+11" }
        Cull Front
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma exclude_renderers gles3 glcore
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Own; float _Width, _Pixels, _Back;
            CBUFFER_END
            float4 Vert(float4 p : POSITION, float3 n : NORMAL) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(p.xyz); ws -= GetWorldSpaceNormalizeViewDir(ws) * _Back; float pixel = 2 * TransformWorldToHClip(ws).w / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y); return TransformWorldToHClip(ws + TransformObjectToWorldNormal(n) * clamp(_Pixels * pixel, _Width, 0.05));
            }
            half4 Frag() : SV_Target { return half4(ClampExposed(_Own.rgb * GetPreExposureMultiplier()), 1); }
            ENDHLSL
        }
    }
    FallBack Off
}
