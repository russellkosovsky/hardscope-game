// Bullet stars on see-through panes, which the decal buffer cannot reach. Same mesh data as Hardscope/Fx/Decal.
Shader "Hardscope/Fx/GlassMark"
{
    Properties { [NoScaleOffset] _BC("Colour", 2D) = "black" {} [NoScaleOffset] _N("Normal xy", 2D) = "grey" {} [NoScaleOffset] _MAS("MAS", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back Offset -1, -1
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BC); SAMPLER(sampler_BC); float _HsFxTime;
            struct A { float3 p : POSITION; half4 c : COLOR; float4 r0 : TEXCOORD0; float4 r1 : TEXCOORD1; float4 r2 : TEXCOORD2; float4 uv : TEXCOORD3; float4 t : TEXCOORD4; };
            struct V { float4 cs : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            V Vert(A i)
            {
                V o; float age = _HsFxTime - i.t.x; float4 h = float4(i.p, 1); float3 q = float3(dot(i.r0, h), dot(i.r1, h), dot(i.r2, h)); o.uv = i.uv.xy + (q.xy + 0.5) * i.uv.zw; o.cs = i.t.y > 0 && age < i.t.y ? TransformWorldToHClip(i.p) : float4(2, 2, 2, 1);
                float3 n = normalize(i.r2.xyz); half3 l = EvaluateAmbientProbe(n) + _MainLightColor.rgb * (0.25 + 0.5 * abs(dot(n, _MainLightPosition.xyz))); o.c = half4(i.c.rgb * l, i.c.a * saturate((i.t.y - age) / 3)); return o;
            }
            half4 Frag(V i) : SV_Target { half4 t = SAMPLE_TEXTURE2D(_BC, sampler_BC, i.uv); return half4(t.rgb * i.c.rgb, t.a * i.c.a); }
            ENDHLSL
        }
    }
}
