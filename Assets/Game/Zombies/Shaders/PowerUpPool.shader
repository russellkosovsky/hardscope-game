// The light a power-up throws on the ground: a pool in its own colour with rings that run outward, laid on whatever is there (steps, rubble, the legs of the dead). Drawn on the inside of a box round it, from the picture's depth.
Shader "Hardscope/Zombies/PowerUpPool"
{
    Properties { [HDR] _Own("Its own colour", Color) = (1,0.5,0.1,1) _Pool("Pool", Float) = 0.6 _Ring("Rings", Float) = 0.7 _Radius("Radius (m)", Float) = 1.5 _Ground("Ground under the power-up (m)", Float) = 0.95 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-40" }
        Blend One One, Zero One ZWrite Off ZTest Always Cull Front
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma exclude_renderers gles3 glcore
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Own; float _Pool, _Ring, _Radius, _Ground;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 o : TEXCOORD0; };
            V Vert(float4 p : POSITION) { V v; v.o = TransformObjectToWorld(float3(0, 0, 0)) - float3(0, _Ground, 0); v.cs = TransformObjectToHClip(p.xyz); return v; }
            half4 Frag(V i) : SV_Target
            {
                float3 p = ComputeWorldSpacePosition(GetNormalizedScreenSpaceUV(i.cs), LoadSceneDepth(uint2(i.cs.xy)), UNITY_MATRIX_I_VP) - i.o; float r = length(p.xz) / _Radius; if (r >= 1) discard;
                float low = saturate(1 - abs(p.y) / 0.55), edge = (1 - r) * (1 - r), run = frac(_Time.y * 0.55), ring = exp(-pow((r - run) * _Radius * 14, 2)) * (1 - run) * (1 - r) + 0.55 * exp(-pow((r - 0.36) * _Radius * 26, 2));
                return half4(ClampExposed(_Own.rgb * (edge * _Pool + ring * _Ring) * low * low * GetPreExposureMultiplier()), 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
