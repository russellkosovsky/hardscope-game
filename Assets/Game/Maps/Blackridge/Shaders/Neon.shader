// Gas letters: bent glass tubes in enamelled trays that catch their light. Without current grey glass on dark enamel, lit by moon and sky.
//   UV0 = 0 tray, 1 tube, 2 iron, 3 globe of opal glass; own number of the letter; how often it fails for a moment, for good.
Shader "Hardscope/Blackridge/Neon"
{
    Properties { [HDR] _EmissionColor("Gas", Color) = (6,0.9,0.3,1) _Enamel("Tray", Color) = (0.028,0.018,0.018,1) }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma exclude_renderers gles3 glcore
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
    CBUFFER_START(UnityPerMaterial)
    half4 _EmissionColor, _Enamel;
    CBUFFER_END
    struct A { float4 p : POSITION; float3 n : NORMAL; float4 a : TEXCOORD0; };
    struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float3 ws : TEXCOORD1; nointerpolation float4 a : TEXCOORD2; };
    V Vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.a = i.a; return o; }
    float Rand(float x) { return frac(sin(x * 91.17 + 3.1) * 4373.13); }
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+20" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(V i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.ws); half3 paint = i.a.x < .5 ? _Enamel.rgb : i.a.x < 1.5 ? half3(.05, .046, .046) : i.a.x < 2.5 ? half3(.05, .045, .04) : half3(.12, .115, .10); half3 c = paint * (EvaluateAmbientProbe(n) + _MainLightColor.rgb * saturate(dot(n, _MainLightPosition.xyz)) * .6);
                float t = _Time.y * 14 + i.a.y * 60; half k = i.a.z > 0 && Rand(floor(_Time.y * .7 + i.a.y * 9)) < i.a.z && Rand(floor(t)) < .6 ? .13 : 1; half facing = saturate(dot(n, v));
                c += _EmissionColor.rgb * k * (i.a.x < .5 ? .10 * (.4 + .6 * saturate(n.z)) : i.a.x < 1.5 ? .45 + .75 * facing * facing : i.a.x < 2.5 ? 0 : .5 + .6 * facing); return half4(ClampExposed(c * GetPreExposureMultiplier()), 1);
            }
            ENDHLSL
        }
        Pass { Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            half4 Depth(V i) : SV_Target { return i.cs.z; }
            ENDHLSL }
        Pass { Name "DepthNormals" Tags { "LightMode"="DepthNormals" } HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Normals
            half4 Normals(V i) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.n)), 0); }
            ENDHLSL }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
