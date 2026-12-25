// Light that falls out of the house at night, seen from the yard. No lamp behind it, no shadow map: it is worked out from where the lamp stands behind its window.
//   UV1.w = what it is. 0 halo round a lamp: position = lamp, UV0 = corner, radius, brightness. 1 beam: the hull of the light behind a window; UV1 = the lamp in the room, UV2 = middle of the window and length of the beam, UV3 = half width, half height, brightness, panes across; normal = out of the window.
//   2 glow over the roofs: a flat sheet, UV0 = corner, brightness. 3 the same light where it meets the ground, a flat sheet a hand above it, data as for a beam.
// Everything behind a wall fails the depth test before it costs anything. Two materials share it: M_LitAir adds light in the wet air, M_LitGround (_Ground 1, Blend DstColor One) makes the cobbles brighter, with the pattern of the panes.
Shader "Hardscope/Blackridge/LitAir"
{
    Properties { [HDR] _EmissionColor("Light", Color) = (1,0.6,0.3,1) [NoScaleOffset] _Noise("World noise", 2D) = "grey" {} _Ground("Lights the ground instead of the air", Float) = 0 _Src("Source blend", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+12" } Blend [_Src] One, Zero One ZWrite Off ZTest LEqual Cull Back
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma exclude_renderers gles3 glcore
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _EmissionColor; float _Ground, _Src;
            CBUFFER_END
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 a : TEXCOORD0; float4 b : TEXCOORD1; float4 c : TEXCOORD2; float4 d : TEXCOORD3; };
            struct V { float4 cs : SV_POSITION; float4 a : TEXCOORD0; nointerpolation float4 b : TEXCOORD1; nointerpolation float4 m : TEXCOORD2; nointerpolation float4 d : TEXCOORD3; float3 ws : TEXCOORD4; nointerpolation float3 n : TEXCOORD5; };
            V Vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.p.xyz); o.a = i.a; o.b = i.b; o.d = i.d; o.n = i.n; o.m = 0; float3 cam = _WorldSpaceCameraPos;
                if (i.b.w < .5) { float3 to = cam - o.ws; float far = length(to); to /= far; float3 x = normalize(cross(float3(0, 1, 0), to)), y = cross(to, x); o.ws += to * min(i.a.z * .25, far * .3) - (x * i.a.x - y * i.a.y) * i.a.z; }
                else if (i.b.w < 1.5 || i.b.w > 2.5)
                {
                    // the middle of the window seen from the lamp, and how far the eye is outside the beam: whoever steps into one does not see it go out like a lamp
                    float3 side = cross(i.n, float3(0, 1, 0)), m = i.c.xyz - i.b.xyz, e = cam - i.b.xyz; m = float3(dot(m, side), m.y, dot(m, i.n)); e = float3(dot(e, side), e.y, dot(e, i.n)); float2 off = abs(e.xy - m.xy * e.z / m.z) - i.d.xy * e.z / m.z; o.m = float4(m, i.c.w); o.a.x = saturate(max(max(off.x, off.y), max(m.z - e.z, e.z - m.z - i.c.w)) * .8);
                }
                o.cs = TransformWorldToHClip(o.ws); return o;
            }
            void Cut(float f, float g, inout float t0, inout float t1) { float t = -f / (abs(g) < 1e-5 ? 1e-5 : g); if (g > 0) t0 = max(t0, t); else t1 = min(t1, t); }
            half Rim(float2 u, float gone) { float blur = .10 + .42 * gone; half2 rim = smoothstep(1, 1 - blur * 2, abs(u)); return rim.x * rim.y; }
            half4 Frag(V i) : SV_Target
            {
                float3 cam = _WorldSpaceCameraPos; float4 cs = i.cs; half a = 0; float2 mid = i.m.xy / max(i.m.z, .01), wide = i.d.xy / max(i.m.z, .01); float3 side = cross(i.n, float3(0, 1, 0));
                if (_Ground > .5)
                {
                    // the light of a lamp on a level floor through a window with glazing bars: softer and weaker the farther out
                    float3 to = i.b.xyz - i.ws, p = float3(-dot(to, side), -to.y, -dot(to, i.n)); float gone = saturate((p.z - i.m.z) / i.m.w), r2 = dot(to, to); float2 u = (p.xy / p.z - mid) / wide, f = abs(frac((u * .5 + .5) * float2(i.d.w, i.d.w * 2)) - .5); half2 bar = smoothstep(.48 - .16 * gone, .52 + .1 * gone, f);
                    return half4(_EmissionColor.rgb * (Rim(u, gone) * (1 - .75 * saturate(bar.x + bar.y) * (1 - gone)) * to.y / sqrt(r2) * (1 - gone) * (1 - gone) * 9 / (4 + r2) * i.d.z), 0);
                }
                float eye = LinearEyeDepth(LoadSceneDepth(uint2(i.cs.xy)), _ZBufferParams);
                if (i.b.w < .5) { float r = length(i.a.xy); a = i.a.w * (pow(saturate(1 - r), 3) + .5 * pow(saturate(1 - r), 9)) * saturate((eye - i.cs.w) / (i.a.z * .35) + .3) * saturate(i.cs.w * .7 - .2); }
                else if (i.b.w < 1.5)
                {
                    float3 ray = i.ws - cam; float reach = length(ray); ray /= reach; float3 m = i.m.xyz, o = float3(dot(cam - i.b.xyz, side), cam.y - i.b.y, dot(cam - i.b.xyz, i.n)), d = float3(dot(ray, side), ray.y, dot(ray, i.n)); float2 lo = mid - wide, hi = mid + wide;
                    float t0 = reach, t1 = eye * reach / i.cs.w; Cut(m.z + i.m.w - o.z, -d.z, t0, t1); Cut(o.z - m.z, d.z, t0, t1); Cut(o.x - lo.x * o.z, d.x - lo.x * d.z, t0, t1); Cut(hi.x * o.z - o.x, hi.x * d.z - d.x, t0, t1); Cut(o.y - lo.y * o.z, d.y - lo.y * d.z, t0, t1); Cut(hi.y * o.z - o.y, hi.y * d.z - d.y, t0, t1); if (t1 <= t0) return 0;
                    half sum = 0; for (int k = 0; k < 3; k++) { float3 p = o + d * lerp(t0, t1, (k + .5) / 3); float gone = (p.z - m.z) / i.m.w; sum += Rim((p.xy / p.z - mid) / wide, gone) * (1 - gone) * (1 - gone) * m.z / p.z; } // smooth all the way: three looks along the ray are enough
                    float t = lerp(t0, t1, .4); float3 w = cam + ray * t; half mist = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(dot(w.xz, float2(.7, .4)), w.y) * .11 + _Time.y * float2(.011, -.024), 0).r; a = sum / 3 * min(t1 - t0, 3) * i.d.z * i.a.x * (.35 + 2.6 * mist * mist); float4 h = TransformWorldToHClip(w); cs = float4(i.cs.xy, h.z / h.w, h.w);
                }
                else { half n = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, i.ws.xy * .021 + _Time.y * float2(.003, -.002), 0).r; float2 u = saturate(1 - abs(i.a.xy)); a = i.a.w * u.x * u.x * (3 - 2 * u.x) * u.y * u.y * (.45 + 1.1 * n); }
                return half4(MixVolumetricFog(_EmissionColor.rgb * (a * GetPreExposureMultiplier()), 0, 2, true, cs), 0);
            }
            ENDHLSL
        }
    }
}
