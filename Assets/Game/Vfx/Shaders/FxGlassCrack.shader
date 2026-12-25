// What is drawn on a pane that has been hit, and on the teeth it leaves in its frame. GlassInk (GlassSheet.cs) builds the mesh. texcoord0.x says what it is:
//   0 a crack     position on its middle line, tangent = the way it runs, w = side; texcoord0 = 0, metres from the hole, time it started, seed; texcoord1 = half its width, strength
//   1 broken edge normal = out of the edge
//   2 powder round a hole   texcoord0.yz = -1 to 1
//   3 the white net of safety glass   texcoord0 = 3, place on the pane in metres, columns + rows * 256; tangent = place of the hit, time it went white, time it lets go; texcoord1 = size, seed
Shader "Hardscope/Fx/GlassCrack"
{
    Properties { _Edge("Broken edge", Color) = (0.50, 0.78, 0.68, 0.75) _Crack("Crack", Color) = (0.92, 0.97, 0.95, 0.95) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
        Blend One OneMinusSrcAlpha, Zero OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include "HsGlass.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Edge, _Crack; CBUFFER_END
            struct A { float3 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; float4 a : TEXCOORD0; float4 b : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 a : TEXCOORD2; nointerpolation float4 t : TEXCOORD3; nointerpolation float4 b : TEXCOORD4; float2 line_ : TEXCOORD5; };

            V Vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.p); o.n = TransformObjectToWorldNormal(i.n); o.a = i.a; o.t = i.t; o.b = i.b; o.line_ = float2(i.t.w, i.b.y); o.cs = TransformWorldToHClip(o.ws);
                if (i.a.x < 0.5)
                {
                    float3 side = normalize(cross(o.n, i.t.xyz)); float pixel = HsPixel(o.cs.w), wide = max(i.b.x, 0.8 * pixel); o.line_.y *= max(sqrt(saturate(i.b.x / wide)), 0.22); o.ws += side * (i.t.w * wide); o.cs = TransformWorldToHClip(o.ws);
                    o.n = normalize(o.n * 0.6 + side * ((i.a.w - 0.5) * 2.4));
                }
                return o;
            }

            half4 Net(V i)
            {
                float2 at = i.a.yz, size = i.b.xy; int code = (int)(i.a.w + 0.5); int2 n = int2(code % 256, code / 256); uint seed = (uint)(i.b.z + 0.5); float since = _HsFxTime - i.t.z, pixel = max(HsPixel(i.cs.w), 1e-4); float ran = length(at - i.t.xy);
                if (ran > since * 60) return HsGlassLight(i.ws, i.cs, i.n, half3(0.55, 0.60, 0.58), 0.3, 0.93, 1);
                int2 home = clamp((int2)floor((at / size + 0.5) * n), 0, n - 1); int2 cell = home; float edge = 0; float2 c[16]; int x, y;
                for (y = 0; y < 4; y++) for (x = 0; x < 4; x++) c[y * 4 + x] = HsNetCorner(clamp(home + int2(x, y) - 1, 0, n), n, size, seed);
                float best = -1;
                for (y = 0; y < 3; y++) for (x = 0; x < 3; x++)
                {
                    float2 q[4] = { c[y * 4 + x], c[y * 4 + x + 1], c[y * 4 + x + 5], c[y * 4 + x + 4] }; float least = 1e3; for (int k = 0; k < 4; k++) { float2 d = q[(k + 1) & 3] - q[k]; float l = length(d); if (l > 1e-5) least = min(least, (d.x * (at.y - q[k].y) - d.y * (at.x - q[k].x)) / l); }
                    int2 who = home + int2(x, y) - 1; if (least > best && all(who >= 0) && all(who < n)) { best = least; cell = who; }
                }
                float2 m = (cell + 0.5) / n - 0.5; float leaves = 0.05 + length(m * size - i.t.xy) * 0.075 + (HsHash((uint)cell.x, (uint)cell.y, seed + 7) & 0xFF) / 255.0 * 0.07; if (_HsFxTime > i.t.w + leaves) discard;
                uint h = HsHash((uint)cell.x, (uint)cell.y, seed + 3); float3 u = normalize(cross(float3(0, 1, 0.01), i.n)), v = cross(i.n, u); float2 tilt = float2(h & 0xFF, h >> 8 & 0xFF) / 255.0 - 0.5;
                // Two sizes of cracks: round every die, and finer ones inside it that show close up. Far away both melt into white.
                float wide = 0.0009, near = saturate(1 - (best - wide) / max(pixel, 0.0006)); float2 fine = abs(frac(mul(float2x2(0.8, 0.6, -0.6, 0.8), at + tilt * 0.01) * 95 + tilt * 3) - 0.5); float hair = saturate(1 - (0.5 - max(fine.x, fine.y)) / max(95 * pixel, 0.10)) * 0.75; float melt = saturate(pixel * 260 - 0.35);
                float white = lerp(max(near, hair), 0.75, melt); white = max(white, 0.35 * saturate(1 - ran / 0.3) + 0.46 + 0.26 * ((h >> 20 & 0xFF) / 255.0));
                half4 c1 = HsGlassLight(i.ws, i.cs, i.n + (u * tilt.x + v * tilt.y) * lerp(0.3, 0.12, melt), lerp(half3(0.55, 0.62, 0.60), half3(0.93, 0.97, 0.96), white), lerp(0.34, 0.9, white), lerp(0.88, 0.55, white), 1.1); return c1;
            }

            half4 Frag(V i) : SV_Target
            {
                if (i.a.x > 2.5) return Net(i);
                if (i.a.x > 1.5)
                {
                    float2 q = i.a.yz; float r = length(q), turn = atan2(q.y, q.x) * 2.2 + i.a.w * 40; float ragged = 0.5 + 0.28 * sin(turn * 3) + 0.22 * sin(turn * 7 + 1.7); half a = smoothstep(0.24, 0.30, r) * (1 - smoothstep(0.30 + 0.2 * ragged, 0.45 + 0.5 * ragged, r)) * 0.75; clip(a - 0.01);
                    return HsGlassLight(i.ws, i.cs, i.n + float3(sin(turn * 5), sin(turn * 9), cos(turn * 4)) * 0.4, half3(0.9, 0.95, 0.94), a, 0.35, 1.1);
                }
                if (i.a.x > 0.5) return HsGlassLight(i.ws, i.cs, i.n, _Edge.rgb, _Edge.a, 0.7, 1.9);
                clip((_HsFxTime - i.a.z) * 14 - i.a.y); // Light on one side of the line and dark on the other, as the broken face bends what is behind it: so a crack shows on a bright pane as well as on a dark one.
                half dark = smoothstep(-0.15, 0.45, i.line_.x), a = _Crack.a * i.line_.y * (1 - i.line_.x * i.line_.x * 0.6) * lerp(1, 0.62, dark); return HsGlassLight(i.ws, i.cs, i.n, lerp(_Crack.rgb, 0.03, dark), a, 0.82, lerp(1.7, 0.6, dark));
            }
            ENDHLSL
        }
    }
}
