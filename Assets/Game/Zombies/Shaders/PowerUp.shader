// A power-up has to be known at a glance from the other end of a dark yard. So it brings its own light and is the same everywhere: a key lamp over the viewer's shoulder, a rim in its own colour, a gleam that runs over it. No light of the map reaches it, and no fog.
Shader "Hardscope/Zombies/PowerUp"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Colour", 2D) = "white" {} [NoScaleOffset] _BumpMap("Relief", 2D) = "bump" {} [NoScaleOffset] _MetallicGlossMap("Metal, occlusion, -, gloss", 2D) = "black" {}
        [HDR] _Own("Its own colour", Color) = (1,0.5,0.1,1) _Lamp("Key lamp", Range(0,4)) = 1
    }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma exclude_renderers gles3 glcore
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
    CBUFFER_START(UnityPerMaterial)
    half4 _Own; half _Lamp;
    CBUFFER_END
    TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_MetallicGlossMap);
    struct A { float4 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; };
    struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float4 t : TEXCOORD3; };
    V Vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.uv = i.uv; o.n = TransformObjectToWorldNormal(i.n); o.t = float4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale()); return o; }
    float3 Normal(V i) { float3 n = normalize(i.n), b = cross(n, i.t.xyz) * i.t.w; return normalize(mul(UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, i.uv)), float3x3(i.t.xyz, b, n))); }
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(V i) : SV_Target
            {
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb; half4 mas = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_BaseMap, i.uv); float3 n = Normal(i), v = GetWorldSpaceNormalizeViewDir(i.ws);
                // The studio travels with the viewer: up and to the side as they see it.
                float3 side = normalize(cross(float3(0, 1, 0), v)), up = cross(v, side), key = normalize(v * 0.55 + up * 0.75 + side * 0.55), r = reflect(-v, n); half nv = saturate(dot(n, v)), ao = mas.g;
                half3 lit = 0.10 + 1.05 * saturate(dot(n, key)) + 0.16 * saturate(dot(n, up) * 0.5 + 0.5) + _Own.rgb * 0.22 * saturate(-dot(n, up));
                half gloss = mas.a, soft = 1 - gloss; half3 f0 = lerp(0.04, c, mas.r), box = smoothstep(0.93 - 0.35 * soft, 0.99, dot(r, key)) * lerp(0.7, 3.4, gloss * gloss) + smoothstep(-0.3, 0.8, dot(r, up)) * 0.55 + 0.10 + 0.3 * saturate(dot(r, v));
                half fresnel = pow(1 - nv, 2.6); half3 o = (c * (1 - mas.r) * lit + (f0 + 0.35 * fresnel * gloss) * box) * ao * _Lamp + _Own.rgb * fresnel * 1.6;
                float at = dot(i.ws - TransformObjectToWorld(float3(0, 0, 0)), normalize(up + side * 0.6)), run = frac(_Time.y * 0.42) * 2.6 - 0.8; o += (_Own.rgb * 0.5 + 0.25) * exp(-pow((at - run) * 16, 2)) * (0.4 + 0.6 * nv);
                return half4(ClampExposed(o * GetPreExposureMultiplier()), 1);
            }
            ENDHLSL
        }
        Pass { Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            half Depth(V i) : SV_Target { return i.cs.z; }
            ENDHLSL }
        Pass { Name "DepthNormals" Tags { "LightMode"="DepthNormals" } HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Normals
            half4 Normals(V i) : SV_Target { float3 n = normalize(i.n); return half4(n, 0); }
            ENDHLSL }
    }
    FallBack Off
}
