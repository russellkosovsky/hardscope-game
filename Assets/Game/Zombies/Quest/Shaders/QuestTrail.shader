// What flies behind the ashes: the colour of the trail, bright along its middle.
Shader "Hardscope/Zombies/QuestTrail"
{
    Properties { _Bright("Brightness", Range(0,8)) = 2 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "IgnoreProjector"="True" }
        Blend One One ZWrite Off Cull Off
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
            half _Bright;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            V Vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); o.c = i.c; o.uv = i.uv; return o; }
            half4 Frag(V i) : SV_Target { half x = 1 - abs(i.uv.y - 0.5) * 2; return half4(ClampExposed(i.c.rgb * (i.c.a * x * x * _Bright) * GetPreExposureMultiplier()), 0); }
            ENDHLSL
        }
    }
    FallBack Off
}
