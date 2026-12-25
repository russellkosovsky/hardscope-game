// Rear glass of every sight. A dot sight: clear, a breath of tint, a shine where it bends, and the red mark in it. A scope (_Deep): black from outside, and the picture opens from its middle. All numbers are set by WeaponPrefabs.Glass.
Shader "Hardscope/WeaponDot"
{
    Properties
    {
        _Tint ("Tint of the glass (a = how much it darkens)", Color) = (0.2, 0.3, 0.34, 0.06)
        _Coat ("Coating, colour of what it mirrors", Color) = (0.3, 0.48, 0.68, 1)
        _Dome ("How much the glass bends", Float) = 0.32
        _Wall ("Depth of the rim / radius", Float) = 0.4
        [HDR] _Mark ("Mark", Color) = (0.62, 0, 0, 1)
        [HDR] _Core ("Middle of the dot", Color) = (1.6, 0.2, 0.1, 1)
        _Dot ("Dot radius (mrad), 0 = none", Float) = 2.5
        _Ring ("Ring radius (mrad), 0 = none", Float) = 0
        _RingWidth ("Ring half width (mrad)", Float) = 0.8
        _Line ("Dark line around the mark (mrad)", Float) = 0.7
        _Square ("Square window: power of its outline, 0 = round", Float) = 0
        _Rim ("Where the dark ring begins (1 = edge)", Float) = 0.93
        _Deep ("Scope: how dark its ring is, 0 = a dot sight", Float) = 0
        _Lines ("Lines (mrad): half width, from, to, thick from", Vector) = (0, 0, 0, 0)
        _Step ("Holdover marks below the middle, every (mrad), 0 = none", Float) = 0
        _Ink ("Lines are 0 = black, 1 = lit like the mark", Float) = 0
        _Night ("Light the mark keeps in the dark", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Glass
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ PROBE_VOLUMES_L1
            // Forward+ keeps the reflection probes in one atlas and finds them through the light clusters. unity_SpecCube0 is never bound here.
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #define _REFLECTION_PROBE_BOX_PROJECTION 1
            #include "WeaponDot.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint, _Coat, _Mark, _Core; float4 _Lines; float _Dome, _Wall, _Dot, _Ring, _RingWidth, _Line, _Night, _Square, _Rim, _Deep, _Step, _Ink;
            CBUFFER_END
            float3 Bend(float2 disc, float3 face) { return normalize(face + (TransformObjectToWorldDir(float3(1, 0, 0), true) * disc.x + TransformObjectToWorldDir(float3(0, 1, 0), true) * disc.y) * _Dome); }

            V Glass(A i)
            {
                V o = Vert(i); float3 axis = Axis(), n = Bend(o.disc, dot(o.ws - GetCameraPositionWS(), axis) > 0 ? -axis : axis), here;
                #if defined(PROBE_VOLUMES_L1)
                float4 occlusion = 1; if (_EnableProbeVolumes) EvaluateAdaptiveProbeVolume(o.ws, n, n, 0xFFFFFFFFu, here, occlusion); else here = EvaluateAmbientProbe(n);
                #else
                here = EvaluateAmbientProbe(n);
                #endif
                // rgb: the light that falls on the glass. a: how bright the mark is, by the sky of the map, so that it does not jump in doorways.
                o.light = half4(max(here, 0), lerp(_Night, 1, saturate(Luminance(EvaluateAmbientProbe(float3(0, 1, 0))) * 1.5))); return o;
            }

            /// How far a direction (mrad from the middle) lies outside what is lit: dot, ring and its ticks. Nothing gets thinner than a pixel.
            float Outside(float2 m, float px)
            {
                float r = length(m), d = r - max(_Dot, px); if (_Ring > 0) d = min(d, abs(r - _Ring) - max(_RingWidth, px * 0.55));
                if (_Ink > 0) { float2 k = abs(m); float way = max(k.x, k.y); d = min(d, max(min(k.x, k.y) - max(_Lines.x, px * 0.55), max(_Lines.y - way, way - _Lines.z))); } return d;
            }
            /// The black cross of a scope with its holdover marks.
            half Cross(float2 m, float px)
            {
                float2 k = abs(m); float way = max(k.x, k.y), thin = max(_Lines.x, px * 0.55); half c = saturate(((way > _Lines.w ? thin * 3 : thin) - min(k.x, k.y)) / px + 0.5) * saturate((way - _Lines.y) / px + 0.5) * saturate((_Lines.z - way) / px + 0.5);
                if (_Step > 0) { float n = clamp(round(-m.y / _Step), 1, 4); c = max(c, saturate((thin - abs(m.y + n * _Step)) / px + 0.5) * saturate((_Step * (0.6 - 0.1 * n) - k.x) / px + 0.5)); } return c;
            }
            half3 Mirrored(float3 back, V i) { return CalculateIrradianceFromReflectionProbes(back, i.ws, 0.05h, GetNormalizedScreenSpaceUV(i.p)); }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 to = i.ws - GetCameraPositionWS(); float away = length(to); float3 ray = to / away, axis = Axis(), right = TransformObjectToWorldDir(float3(1, 0, 0), true), up = TransformObjectToWorldDir(float3(0, 1, 0), true); float along = dot(ray, axis); float2 slope = float2(dot(ray, right), dot(ray, up)) / along;
                half shut = _Deep > 0 ? Shut(i.hole, i.disc) : 0, hip = _Deep > 0 ? 0 : smoothstep(0.97, 0.92, along), mine = along > 0 ? 1 - shut : 0;

                // Clear glass. For an eye behind it there is a rim, as if the tube were only a few millimetres deep.
                half wall = _Deep > 0 || Through(ray, axis) ? smoothstep(_Rim, _Rim + 0.055, Rim(i.disc + slope * _Wall, _Square)) : 0; half3 c = lerp(i.light.rgb * _Tint.rgb * _Tint.a, i.light.rgb * 0.02h * (1 - _Deep), wall); half a = lerp(_Tint.a, 1, wall);

                // What it mirrors, and in a dark room at least a trace of the light the gun gets, or it would be a black hole. A head close behind the glass is in the way of the light, and nothing may shine across a target: aimed, only the edge is left.
                half edge = smoothstep(0.72, 0.97, Rim(i.disc, _Square)); float head = away / sqrt(away * away + 0.012); float3 face = along > 0 ? -axis : axis, n = Bend(i.disc, face), back = reflect(ray, n); half free = smoothstep(head + 0.15, head - 0.15, dot(back, -ray));
                half3 seen = Mirrored(back, i) * free, soft = seen / (1 + 0.35h * Max3(seen.r, seen.g, seen.b));
                c += max(soft, i.light.rgb * (0.2h + 0.35h * n.y) * hip) * _Coat.rgb * lerp(edge, 0.35h + 0.65h * edge, hip) * (1 - wall * _Deep);

                if (shut > 0)
                {
                    // An eyepiece from outside is black and deep: the wall of the tube behind the glass runs to a narrower ring that moves against the rim as the gun does. Both faces of the lens mirror what is around, the inner one upside down, but so little that only a lamp shows; the coating has a colour at the edge alone.
                    float r = length(i.disc + slope * 0.45), lip = (r - 0.74) * 32; half3 black = i.light.rgb * (0.004h + 0.012h * (smoothstep(0.74, 1.1, r) + 1.2h * exp(-lip * lip)) * (0.65h - 0.35h * i.disc.y));
                    float3 inner = reflect(ray, Bend(-i.disc * 1.4, face)); black += (seen * 0.05h + soft * (0.25h * edge * edge)) * _Coat.rgb + Mirrored(inner, i) * _Coat.brg * 0.025h; c = lerp(c, black, shut); a = lerp(a, 1, shut);
                }

                // The mark is collimated: it has a direction, not a place on the glass. Shots leave along the middle of the view, so an aimed sight shows exactly that, however kick, sway and breath push the gun about.
                float3 view = GetViewForwardDir(), aim = Aligned(axis, view) ? view : axis, off = ray / max(0.05, dot(ray, aim)) - aim; float2 m = float2(dot(off, right), dot(off, up)) * 1000; float px = max(length(fwidth(m)) * 0.7071, 1e-3);
                if (_Lines.x > 0 && _Ink == 0) { half k = Cross(m, px) * mine; c *= 1 - k; a = max(a, k); }
                if (_Dot > 0)
                {
                    // Lit, with a hot middle, and a dark line around it: red alone is lost in front of orange, white alone in front of the sky.
                    float d = Outside(m, px), r = length(m) / max(_Dot, px); half lit = saturate(0.5 - d / px) * mine, dark = saturate(0.5 - (d - max(_Line, px * 0.8)) / px) * mine * 0.92h;
                    c *= 1 - dark; a = max(a, dark); c = lerp(c, lerp(_Mark.rgb, _Core.rgb, smoothstep(0.48, -0.16, r)) * i.light.a, lit); a = max(a, lit);
                }
                return half4(c, a);
            }
            ENDHLSL
        }
    }
}
