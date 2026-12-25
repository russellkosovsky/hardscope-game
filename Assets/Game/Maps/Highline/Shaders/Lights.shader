// All small lamps of HIGHLINE's city in one mesh: they face the camera, never get smaller than a pixel or two, and shine in fog like lamps do. No real light among them.
//   Position = lamp (or its place on the car), UV0 = corner, radius of the lamp in metres, mode; UV2 = colour, w = own number; UV3 = slot of the car, UV4 = who.
//   Modes: 0 steady, 1 warning light that swells and dies away, 2 traffic light, 3 lamp on a car, 4 light of a car on the road, 5 lamp on the helicopter (number 0 steady, 1 red, 2 white flash), 6 steam.
Shader "Hardscope/Highline/Lights"
{
    Properties { [NoScaleOffset] _WorldNoise("World noise", 2D) = "grey" {} [NoScaleOffset] _SkyMap("Sky", Cube) = "black" {} _Power("Brightness", Range(0,20)) = 8 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" } Blend One One, Zero One ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma exclude_renderers gles3 glcore
            #pragma vertex LampVert
            #pragma fragment LampFrag
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include "Far.hlsl"
            #include "Paths.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half _Power;
            CBUFFER_END
            struct LampIn { float4 p : POSITION; float4 k : TEXCOORD0; float4 c : TEXCOORD2; float4 slot : TEXCOORD3; float4 who : TEXCOORD4; };
            struct LampV { float4 cs : SV_POSITION; float4 uv : TEXCOORD0; half3 c : TEXCOORD1; };
            LampV LampVert(LampIn i)
            {
                LampV o; float mode = i.k.w, r = i.k.z, t = _Time.y; float3 at = i.p.xyz, c = i.c.rgb; o.uv = float4(i.k.xy, mode, i.c.w);
                if (mode > 2.5 && mode < 4.5)
                {
                    float3 car; float brake; float3 p = Drive(i.slot, i.who.xy, car, brake); float2 h = Heading(i.slot.z); if (car.x > .78 - i.slot.w * .05) r = 0; float3 f = float3(h.x, 0, h.y), s = float3(h.y, 0, -h.x); at = p + s * at.x + float3(0, at.y, 0) + f * at.z;
                    if (mode < 3.5) { float facing = dot(normalize(_WorldSpaceCameraPos - at), f) * (i.c.w > .5 ? -1 : 1); c *= saturate(facing * 1.6 + .55) * (i.c.w > .5 ? .5 + brake : 1); }
                    else { o.cs = TransformWorldToHClip(at + (s * i.k.x + f * i.k.y * 2.2) * r); o.c = r > 0 ? c : 0; return o; }
                }
                if (mode > .5 && mode < 1.5) r *= 1.6; if (mode > .5 && mode < 1.5) c *= pow(saturate(.5 + .5 * sin(t * 2.1 + i.c.w * 6.2832)), 3) * 1.1 + .015;
                if (mode > 1.5 && mode < 2.5) { float n, s = Clock(i.c.w, n); c = s < 18 ? float3(.05, 1, .45) : s < 21.5 ? float3(1, .55, .03) : float3(1, .03, .015); }
                if (mode > 4.5 && mode < 5.5) { float3 f, p = Heli(t, f), s = normalize(cross(float3(0, 1, 0), f)); at = p + s * at.x + float3(0, at.y, 0) + f * at.z; float b = frac(t * .9); c *= i.c.w < .5 ? 1 : i.c.w < 1.5 ? smoothstep(.25, 0, abs(b - .5)) : step(b, .045) + step(abs(b - .13), .022); }
                if (mode > 5.5) { float a = frac(t / 9 + i.c.w); at += float3(9 * a * a + 2 * a, 15 * a, 7 * a * a) + sin(float3(3, 0, 5) * (a * 2 + i.c.w * 7)) * a * 1.5; r = 1.1 + 6.5 * a; c *= sin(sqrt(a) * 3.1416) * lerp(1, .35, a); }
                float3 to = _WorldSpaceCameraPos - at; float d = length(to); to /= d; float pixel = d * 2 / (UNITY_MATRIX_P._m11 < 0 ? -UNITY_MATRIX_P._m11 : UNITY_MATRIX_P._m11) / _ScreenParams.y, big = max(r, pixel * .95 * step(1e-4, r)); if (mode < 5.5) c *= max(r / max(big, 1e-3), .22);
                float3 x = normalize(cross(float3(0, 1, 0), to)), y = cross(to, x); float size = mode > 5.5 ? big : big * 4; o.cs = TransformWorldToHClip(at + to * min(r * 1.5 + .2, d * .3) + (x * i.k.x + y * i.k.y) * size); o.c = c; return o;
            }
            half4 LampFrag(LampV i) : SV_Target
            {
                float d = length(i.uv.xy); half a; if (i.uv.z > 5.5) { half2 n = Noise(i.uv.xy * .16 + i.uv.w * 3.7 + _Time.y * .012).rg; a = saturate(1 - d) * smoothstep(.25, .9, n.r * .6 + n.g * .4 + .35 * (1 - d)) * .05; }
                else if (i.uv.z > 3.5 && i.uv.z < 4.5) a = saturate(1 - d) * saturate(1 - d) * .06; else a = smoothstep(.30, .17, d) + pow(saturate(1 - d), 3) * .22; // glass and halo
                half3 c = i.c * a * _Power * GetPreExposureMultiplier(); return half4(MixVolumetricFog(c, 0, 2, true, i.cs), 0);
            }
            ENDHLSL
        }
    }
}
