// Every bullet hole, splat and scorch mark of an atlas in one draw. Each decal is a box; the surface inside it is found from the depth buffer and painted into URP's decal buffer,
// so it takes lightmaps, shadows, wetness and reflections like the wall it is on. _GLASS draws on see-through panes instead, which are not in the depth buffer.
Shader "Hardscope/Fx/Decal"
{
    Properties { [NoScaleOffset] _BC("Colour", 2D) = "black" {} [NoScaleOffset] _N("Normal xy", 2D) = "grey" {} [NoScaleOffset] _MAS("MAS + coverage", 2D) = "black" {} }
    HLSLINCLUDE
    #pragma target 4.5
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    TEXTURE2D(_BC); TEXTURE2D(_N); TEXTURE2D(_MAS); SAMPLER(hs_trilinear_clamp_aniso4_sampler); float _HsFxTime;
    struct A { float3 p : POSITION; half4 c : COLOR; float4 r0 : TEXCOORD0; float4 r1 : TEXCOORD1; float4 r2 : TEXCOORD2; float4 uv : TEXCOORD3; float4 t : TEXCOORD4; };  // r = world to box rows, uv = offset + size, t = birth, life, grow seconds
    struct V { float4 cs : SV_POSITION; nointerpolation half4 c : COLOR; nointerpolation float4 r0 : TEXCOORD0; nointerpolation float4 r1 : TEXCOORD1; nointerpolation float4 r2 : TEXCOORD2; nointerpolation float4 uv : TEXCOORD3; nointerpolation float grow : TEXCOORD4; float3 ws : TEXCOORD5; };
    V Vert(A i)
    {
        V o; float age = _HsFxTime - i.t.x; bool on = i.t.y > 0 && age < i.t.y; o.ws = i.p; o.cs = on ? TransformWorldToHClip(i.p) : float4(2, 2, 2, 1); o.c = i.c; o.c.a *= saturate((i.t.y - age) / 3); o.r0 = i.r0; o.r1 = i.r1; o.r2 = i.r2; o.uv = i.uv;
        o.grow = i.t.z > 0 ? lerp(0.35, 1, saturate(sqrt(saturate(age / i.t.z)))) : 1; return o;
    }
    bool Local(V i, float3 ws, out float2 uv, out float3 q) { float4 h = float4(ws, 1); q = float3(dot(i.r0, h), dot(i.r1, h), dot(i.r2, h)); q.xy /= i.grow; uv = i.uv.xy + (q.xy * float2(1, 1) + 0.5) * i.uv.zw; return all(abs(q) < 0.5); }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Name "DBufferMesh" Tags { "LightMode"="DBufferMesh" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero OneMinusSrcAlpha ZWrite Off ZTest Greater Cull Front
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _DBUFFER_MRT3
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
            void Frag(V i, OUTPUT_DBUFFER(OutD))
            {
                float2 s = GetNormalizedScreenSpaceUV(i.cs); float depth = LoadSceneDepth(uint2(i.cs.xy)); float3 ws = ComputeWorldSpacePosition(s, depth, UNITY_MATRIX_I_VP), q; float2 uv; bool hit = Local(i, ws, uv, q);
                float3 z = normalize(i.r2.xyz), n = LoadSceneNormals(uint2(i.cs.xy)); half facing = saturate((dot(n, z) - 0.35) * 4); clip(hit && facing > 0 ? 1 : -1);
                // Mip from the size on screen, because uv jumps at depth edges.
                float eye = LinearEyeDepth(depth, _ZBufferParams), texel = eye * 2 / abs(UNITY_MATRIX_P._m11) / _ScreenParams.y * length(i.r0.xyz) * i.uv.z * 2048; float mip = max(0, log2(max(texel, 1e-4)) - 0.4);
                half4 bc = SAMPLE_TEXTURE2D_LOD(_BC, hs_trilinear_clamp_aniso4_sampler, uv, mip), m = SAMPLE_TEXTURE2D_LOD(_MAS, hs_trilinear_clamp_aniso4_sampler, uv, mip); half2 nm = SAMPLE_TEXTURE2D_LOD(_N, hs_trilinear_clamp_aniso4_sampler, uv, mip).rg * 2 - 1;
                half fade = i.c.a * facing, cover = m.b * fade; DecalSurfaceData d = (DecalSurfaceData)0; d.baseColor = half4(bc.rgb * i.c.rgb, bc.a * fade);
                float3 T = normalize(i.r0.xyz - n * dot(i.r0.xyz, n)), B = normalize(i.r1.xyz - n * dot(i.r1.xyz, n)); d.normalWS = half4(normalize(T * nm.x + B * nm.y + n * sqrt(saturate(1 - dot(nm, nm)) + 0.01)), cover); d.metallic = m.r; d.occlusion = m.g; d.smoothness = m.a; d.MAOSAlpha = cover;
                ENCODE_INTO_DBUFFER(d, OutD);
            }
            ENDHLSL
        }
    }
}
