// Moonlight through a window with dust in it. The mesh is a box 0..1; its near side is the window (scale x wide, y high), the vertex shader pulls the rest along the light of the sun or moon, so the shaft always fits the patch on the floor.
// Inside it a few samples along the view, each looked up in the picture of the window: bars and soft edges are real, and one can stand in it.
Shader "Hardscope/Dread/Beam"
{
    Properties { [HDR] _Color("Colour", Color) = (0.6,0.75,1,1) _Length("Length (m)", Float) = 5.5 _Panes("Panes across, up", Vector) = (3,4,0,0) [NoScaleOffset] _Noise("Noise", 2D) = "grey" {} }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+8" }
        Blend One One ZWrite Off Cull Front ZTest Always
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "DreadGust.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color; float4 _Panes; float _Length;
            CBUFFER_END
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            float3 Way() { return -_MainLightPosition.xyz; }
            V Vert(float3 p : POSITION)
            {
                V o; float4x4 m = GetObjectToWorldMatrix(); float3 org = m._m03_m13_m23, fwd = normalize(m._m02_m12_m22); o.ws = mul(m, float4(p.x, p.y, 0, 1)).xyz + Way() * p.z * _Length; o.cs = dot(Way(), fwd) > 0.15 ? TransformWorldToHClip(o.ws) : float4(2, 2, 2, 1); return o;
            }
            half4 Frag(V i) : SV_Target
            {
                // The shaft in its own numbers: across, up, along
                float4x4 m = GetObjectToWorldMatrix(); float3 org = m._m03_m13_m23, X = m._m00_m10_m20, Y = m._m01_m11_m21, Z = normalize(m._m02_m12_m22), L = Way(); float w = length(X), h = length(Y), k = dot(L, Z);
                float3 eye = _WorldSpaceCameraPos, ray = i.ws - eye; float far_ = length(ray); ray /= far_; float cosv = max(0.01, dot(ray, -UNITY_MATRIX_V[2].xyz)); far_ = min(far_, LinearEyeDepth(LoadSceneDepth(uint2(i.cs.xy)), _ZBufferParams) / cosv);
                float3 a = eye - org; float za = dot(a, Z) / k, zd = dot(ray, Z) / k; float3 pa = a - L * za, pd = ray - L * zd; float3 q = float3(dot(pa, X) / (w * w), dot(pa, Y) / (h * h), za / _Length), d = float3(dot(pd, X) / (w * w), dot(pd, Y) / (h * h), zd / _Length);
                float3 lo = float3(-0.5, -0.5, 0), hi = float3(0.5, 0.5, 1), t0 = (lo - q) / d, t1 = (hi - q) / d, tn = min(t0, t1), tf = max(t0, t1); float s0 = max(max(tn.x, tn.y), max(tn.z, 0.0)), s1 = min(min(tf.x, tf.y), min(tf.z, far_)); if (s1 <= s0) discard;
                float sum = 0, jit = InterleavedGradientNoise(i.cs.xy, 0); const int N = 8;
                for (int j = 0; j < N; j++)
                {
                    float s = lerp(s0, s1, (j + jit) / N); float3 p = q + d * s; float soft = lerp(0.03, 0.16, p.z); float2 e = 0.5 - abs(p.xy); float edge = smoothstep(0, soft, e.x) * smoothstep(0, soft, e.y); float2 b = abs(frac((p.xy + 0.5) * _Panes.xy) - 0.5); float bars = lerp(0.25, 1, smoothstep(0.5, 0.5 - 0.10 - soft, b.x) * smoothstep(0.5, 0.5 - 0.08 - soft, b.y)); bars = lerp(bars, 0.8, saturate(p.z * 1.4));
                    float3 at = eye + ray * s; float n = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(at.x * 0.7 + at.z * 0.5, at.y) * 0.21 + _Time.y * float2(0.011, -0.017), 0).r; sum += edge * bars * (0.45 + 1.1 * n) * (1 - p.z) * (1 - p.z * 0.5) * smoothstep(0.2, 1.1, s);
                }
                return half4(_Color.rgb * _MainLightColor.rgb * (1 - exp(-sum / N * (s1 - s0) * 0.55)) * (1 - 0.7 * _HsStorm), 0);
            }
            ENDHLSL
        }
    }
}
