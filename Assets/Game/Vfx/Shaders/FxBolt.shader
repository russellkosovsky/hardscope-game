// Electric arc along +Z, 1 m long (scale the object for length). The strip bends in the vertex shader and jumps to a new shape many times a second.
Shader "Hardscope/Fx/Bolt"
{
    Properties { [HDR] _Color("Colour", Color) = (4,6,12,1) _Width("Half width (m)", Float) = 0.035 _Bend("Bend (m)", Float) = 0.16 _Rate("Jumps per second", Float) = 26 _Life("Fade seconds, 0 = steady", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+30" }
        Blend One One ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color; float _Width, _Bend, _Rate, _Life;
            CBUFFER_END
            struct A { float3 p : POSITION; float2 uv : TEXCOORD0; };  // x = side -1..1, y = strand id, z = 0..1 along
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half b : TEXCOORD1; };
            float H(float n) { return frac(sin(n * 127.1) * 43758.5453) * 2 - 1; }
            float N(float x, float s) { float i = floor(x), f = frac(x); return lerp(H(i + s), H(i + 1 + s), f); }
            float3 Path(float z, float strand, float len, float seed) { float env = sin(saturate(z) * 3.14159) ; float2 o = float2(N(z * len * 1.3 + strand * 9, seed), N(z * len * 1.3 + strand * 17, seed + 40)) + 0.45 * float2(N(z * len * 5 + strand * 5, seed + 80), N(z * len * 5 + strand * 3, seed + 120)) + 0.22 * float2(N(z * len * 14, seed + 160 + strand), N(z * len * 14, seed + 200 + strand)); return float3(o * _Bend * pow(env, 0.6) * (1 + strand * 0.8) * min(1, len * 0.5), z); }
            V Vert(A i)
            {
                V o; float3 X = normalize(UNITY_MATRIX_M._m00_m10_m20), Y = normalize(UNITY_MATRIX_M._m01_m11_m21), Zv = UNITY_MATRIX_M._m02_m12_m22; float len = max(length(Zv), 0.01); float3 org = UNITY_MATRIX_M._m03_m13_m23; float seed = floor(_Time.y * _Rate + i.p.y * 0.37) + dot(org, 3.1);
                float3 a = Path(i.p.z, i.p.y, len, seed), b = Path(i.p.z + 0.01, i.p.y, len, seed); float3 pa = org + X * a.x + Y * a.y + Zv * a.z, pb = org + X * b.x + Y * b.y + Zv * b.z; float3 eye = _WorldSpaceCameraPos - pa; float3 side = normalize(cross(pb - pa, eye) + 1e-6);
                float w = max(_Width * (i.p.y > 0.5 ? 0.55 : 1), length(eye) * 0.002); o.cs = TransformWorldToHClip(pa + side * i.p.x * w); o.uv = float2(i.p.x, i.p.z); o.b = (i.p.y > 0.5 ? 0.45 : 1) * (0.6 + 0.4 * H(seed * 1.7 + i.p.y)); return o;
            }
            half4 Frag(V i) : SV_Target { half x = 1 - abs(i.uv.x); half core = smoothstep(0.72, 0.95, x), halo = x * x * x; half3 c = (_Color.rgb * halo * 0.5 + lerp(_Color.rgb, (half3)dot(_Color.rgb, 0.33), 0.35) * core) * max(i.b, 0.15); return half4(c, 0); }
            ENDHLSL
        }
    }
}
