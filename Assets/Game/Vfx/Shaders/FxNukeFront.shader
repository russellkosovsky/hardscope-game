// The dust that the shock wave drives before it: rings round the place of the explosion, seen from the eye. Mesh: x = way to the side -1..1, y = height 0..1, z = which ring.
// The pictures come from Tools/vfx/nuke (a bank of dust that boils towards the viewer), eight below each other; sideways they go on as their mirror image.
Shader "Hardscope/Fx/NukeFront"
{
    Properties { [NoScaleOffset] _WorldNoise("World noise", 2D) = "grey" {} [NoScaleOffset] _BaseMap("Surface across and up, light from above (root), cover", 2D) = "black" {} _Dust("Dust", Color) = (0.55, 0.48, 0.40, 1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "PreviewType"="Plane" }
        Blend One OneMinusSrcAlpha, Zero OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include "Nuke.hlsl"
            TEXTURE2D(_BaseMap); TEXTURE2D(_WorldNoise);
            CBUFFER_START(UnityPerMaterial)
            half4 _Dust; float4 _Foot, _Away, _Ring, _Grid, _Play; float4 _SunFrom; half4 _SunTint, _Glow;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float4 uv : TEXCOORD0; half4 lit : TEXCOORD1; half3 up : TEXCOORD2; half3 down : TEXCOORD3; half3 haze : TEXCOORD4; };
            V Vert(float4 p : POSITION)
            {
                V o = (V)0; float2 eye = _WorldSpaceCameraPos.xz, to = _Foot.xz - eye; float D = length(to); to /= D; float2 side = float2(to.y, -to.x);
                float r = _Ring.x - p.z * _Ring.y * (0.6 + 0.4 * p.z), sa, ca; sincos(p.x * _Ring.w, sa, ca); float s = D * sa, in2 = r * r - s * s, d = D * ca - sqrt(max(in2, 0)); // how far the near side of the ring is in this direction
                float2 way = to * ca + side * sa, at = eye + way * d; float turn = atan2(d * sa, D - d * ca), tall = _Ring.z * (1 + 0.35 * p.z) * (0.92 + 0.16 * sin(turn * r / 37 + p.z * 2.1)); o.cs = TransformWorldToHClip(float3(at.x, _Foot.y - 5 + p.y * (tall + 5), at.y));
                half seen = smoothstep(0, 0.25, in2 / (r * r)) * saturate((r - 20) / 60) * saturate((d - 1.5) / 7) * _Play.w; if (r < 1 || d < 0.5) o.cs = float4(0, 0, -10, 1);
                o.uv = float4(turn * r / _Play.z + p.z * 0.37, p.y, d, seen); float2 back = -way, right = float2(way.y, -way.x); o.lit = half4(dot(_SunFrom.xz, right), _SunFrom.y, dot(_SunFrom.xz, back), saturate(1 - d / 900));
                Around a = Surroundings(_Away.xyz); o.up = a.up; o.down = a.down; o.haze = a.haze; return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float u = frac(i.uv.x * 0.5) * 2; bool mirrored = u > 1; u = mirrored ? 2 - u : u; float2 q = clamp(float2(u, i.uv.y), float2(0.002, 0.006), float2(0.998, 0.99)); float n = _Play.x, k = floor(n);
                float2 c1 = float2(fmod(k, _Grid.x), _Grid.y - 1 - floor(k / _Grid.x)), k2 = min(k + 1, _Grid.x * _Grid.y - 1), c2 = float2(fmod(k2.x, _Grid.x), _Grid.y - 1 - floor(k2.x / _Grid.x));
                half4 t = lerp(SAMPLE_TEXTURE2D_LOD(_BaseMap, hs_linear_clamp_sampler, (c1 + q) * _Grid.zw, 0), SAMPLE_TEXTURE2D_LOD(_BaseMap, hs_linear_clamp_sampler, (c2 + q) * _Grid.zw, 0), n - k); half3 N = half3(t.rg * 2 - 1, 0); N.x *= (mirrored ? -0.65 : 0.65) * saturate(min(u, 1 - u) * 12); // no crease where the picture meets its mirror image
                N.z = sqrt(saturate(1 - dot(N.xy, N.xy)) + 0.02);
                half4 fine = SAMPLE_TEXTURE2D_LOD(_WorldNoise, hs_linear_repeat_sampler, i.uv.xy * float2(7.3, 2.3) + float2(0, _Play.x * 0.11), 0), finer = SAMPLE_TEXTURE2D_LOD(_WorldNoise, hs_linear_repeat_sampler, i.uv.xy * float2(29, 9) - float2(0, _Play.x * 0.3), 0); half near = saturate(1 - i.uv.z / 260); // close up the pictures have too few points: grain takes over
                half grain = lerp(1, 0.45 + 0.75 * fine.g + 0.4 * finer.r, 0.35 + 0.65 * near); half cover = saturate(t.a * (0.75 + 0.5 * fine.r) * 1.15) * i.uv.w * saturate((LinearEyeDepth(LoadSceneDepth(uint2(i.cs.xy)), _ZBufferParams) - i.cs.w) / 3) * saturate((i.cs.w - 0.4) / 5); clip(cover - 0.004); half open = t.b * t.b, sun = saturate(dot(N, i.lit.xyz) * 0.6 + 0.4); sun = lerp(sun * sun, 0.34, 0.5); // half of the light has been scattered through the dust, whichever side the sun is on
                half3 light = _SunTint.rgb * sun * (0.4 + 0.6 * open) + lerp(i.down * 0.6, i.up, saturate(N.y * 0.5 + 0.5)) * (0.35 + 0.65 * open) + _Glow.rgb * saturate(0.35 + 0.65 * N.y) * open;
                half3 c = lerp(i.haze, _Dust.rgb * light * grain, 0.30 + 0.55 * i.lit.w);
                return half4(MixVolumetricFog(c * cover, cover, 1, true, i.cs), cover);
            }
            ENDHLSL
        }
    }
}
