// Pieces of broken glass in flight and on the ground. The mesh only counts: x = piece, y = corner, z = part (0 front, 1 back, 2 to 5 the corners of a side). Where a piece is follows from the clock and from what
// GlassPieces.cs worked out when it let go.
Shader "Hardscope/Fx/GlassPiece"
{
    Properties { _Edge("Broken edge", Color) = (0.50, 0.78, 0.68, 0.75) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+4" "RenderType"="Transparent" }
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
            struct Piece { float3 p0; float t0; float3 v0; float t1; float4 q0; float3 w0; float t2; float3 p1; float end; float3 v1; float thick; float4 q2; float3 w1; float slide; float kind, seed, burst, serial; uint c[8]; };
            struct Burst { float4 colour; float fade, smooth, serial, none; };
            StructuredBuffer<Piece> _Pieces; StructuredBuffer<Burst> _Bursts; half4 _Edge; uint _Corners;
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; nointerpolation half4 colour : TEXCOORD2; nointerpolation half4 look : TEXCOORD3; };

            float4 Turn(float3 w) { float a = length(w); if (a < 1e-5) return float4(0, 0, 0, 1); float s, c; sincos(a * 0.5, s, c); return float4(w / a * s, c); }
            float4 After(float4 a, float4 b) { return float4(a.w * b.xyz + b.w * a.xyz + cross(a.xyz, b.xyz), a.w * b.w - dot(a.xyz, b.xyz)); }
            float3 Spin(float4 q, float3 v) { float3 t = 2 * cross(q.xyz, v); return v + q.w * t + cross(q.xyz, t); }
            float2 Corner(uint c) { return float2((int)(c << 16) >> 16, (int)c >> 16) / 16383.0; }

            V Vert(float3 id : POSITION)
            {
                V o = (V)0; o.cs = float4(2, 2, 2, 1); Piece p = _Pieces[(uint)(id.x + 0.5)]; float age = _HsFxTime - p.t0; if (p.end <= 0 || age > p.end || age < 0 && p.kind > 0.5 && p.kind < 2.5) return o;
                Burst b = _Bursts[(uint)(p.burst + 0.5)]; float size = 1 - saturate((_HsFxTime - b.fade) / 1.2); if (size <= 0 || abs(b.serial - p.serial) > 0.5) return o;
                float t = max(age, 0), s = min(t, p.t2) - p.t1; float3 at; float4 q; const float3 g = float3(0, -4.905, 0);
                if (s < 0 || p.t2 <= p.t1) { at = p.p0 + p.v0 * t + g * t * t; q = After(Turn(p.w0 * t), p.q0); }
                else { at = p.p1 + p.v1 * s + g * s * s; q = After(Turn(p.w1 * (1 - s / (p.t2 - p.t1))), p.q2); float k = 1 - saturate((t - p.t2) / 0.3); at.xz += p.v1.xz / max(length(p.v1.xz), 1e-3) * p.slide * (1 - k * k); }
                uint corner = (uint)(id.y + 0.5), part = (uint)(id.z + 0.5); bool side = part > 1; bool far = part == 3 || part == 4; bool front = part == 0 || part == 2 || part == 3;
                float2 a = Corner(p.c[corner]), e = Corner(p.c[(corner + 1) % _Corners]), c = side && far ? e : a; float3 n = float3(0, 0, front ? 1 : -1);
                // The front is a little smaller than the back, so the broken edge is seen from the front too: as a line of at least half a pixel.
                float pixel = HsPixel(max(0.05, dot(at - _WorldSpaceCameraPos, -UNITY_MATRIX_V[2].xyz))); float r = length(c), inset = min(max(0.0016, 0.4 * pixel), 0.3 * r); if (front) c *= 1 - inset / max(r, 1e-4);
                if (side) { float2 d = e - a; float l = length(d); n = l > 1e-5 ? normalize(float3(d.y, -d.x, 0.35 * l) / l) : float3(0, 0, 1); }
                o.ws = at + Spin(q, float3(c, (front ? 0.5 : -0.5) * p.thick) * size); o.n = Spin(q, n); o.cs = TransformWorldToHClip(o.ws); o.colour = b.colour; o.look = half4(side, p.kind == 1 || p.kind == 3, p.seed, b.smooth); return o;
            }

            half4 Frag(V i) : SV_Target
            {
                half side = i.look.x, die = i.look.y; half3 body = lerp(i.colour.rgb, half3(0.70, 0.78, 0.76), die); half alpha = lerp(max(i.colour.a * 0.8, 0.22), 0.26 + 0.16 * i.look.z, die);
                return HsGlassLight(i.ws, i.cs, i.n, lerp(body, lerp(_Edge.rgb, half3(0.72, 0.84, 0.80), die), side), lerp(alpha, _Edge.a - 0.2 * die, side), lerp(i.look.w, 0.7, side), 1 + side * (0.9 - 0.4 * die) + die * 0.2);
            }
            ENDHLSL
        }
    }
}
