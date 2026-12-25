// What the city shaders of HIGHLINE share: light far below without shadow maps or light clusters, the sky in glass, traffic by the clock.
#ifndef HL_FAR_INCLUDED
#define HL_FAR_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
#define STREET_Y -128.0
TEXTURE2D(_WorldNoise); TEXTURECUBE(_SkyMap); SAMPLER(hl_trilinear_repeat_sampler);

float Hash(float3 p) { p = frac(p * float3(.1031, .1030, .0973)); p += dot(p, p.yzx + 33.33); return frac((p.x + p.y) * p.z); }
float2 Hash2(float3 p) { p = frac(p * float3(.1031, .1030, .0973)); p += dot(p, p.yzx + 33.33); return frac((p.xx + p.yz) * p.zy); }
/// 1 between a and b, edges as soft as one pixel (w)
float Box(float x, float a, float b, float w) { w = max(w, 1e-4); return saturate((x - a) / w + .5) * saturate((b - x) / w + .5); }
half4 Noise(float2 p) { return SAMPLE_TEXTURE2D(_WorldNoise, hl_trilinear_repeat_sampler, p); }
/// The sky box, turned and lit like the one overhead (HighlineLayout.SkyTurn 244, SkyLight 1.15). Below the horizon there is only city.
half3 Sky(float3 d, half lod) { const float s = -0.8988, c = -0.4384; float3 v = float3(c * d.x + s * d.z, abs(d.y), -s * d.x + c * d.z); return SAMPLE_TEXTURECUBE_LOD(_SkyMap, hl_trilinear_repeat_sampler, v, lod).rgb * 1.15 * lerp(.22, 1, saturate(d.y * 5 + .6)); }
/// The air between us and the city takes the colour of the sky behind it: fire in the south, night in the north. The fog of the look has one colour for both, so it only does the last metres. Thin up to 300 m, and dark on a look down, where it lies in the shade of the houses; low down it glows from the streets.
half3 Air(half3 c, float3 ws, float3 view)
{
    float d = distance(ws, _WorldSpaceCameraPos); half3 sky = Sky(normalize(float3(view.x, max(.06, abs(view.y)), view.z)), 5) * lerp(.22, .75, saturate(1 + view.y * 2.2));
    return lerp(c, sky, 1 - exp(-pow(d / 1150, 1.5))) + half3(1, .48, .18) * .03 * exp((STREET_Y - ws.y) / 32) * (1 - exp(-d / 500));
}
/// Light on a surface: sky, less of it between the houses, the low sun only above the roofs, lamps from the street.
half3 Daylight(float3 n, float up) { half open = lerp(.30, .92, saturate(up / 75)); return EvaluateAmbientProbe(n) * open + _MainLightColor.rgb * saturate(dot(n, _MainLightPosition.xyz)) * smoothstep(30, 80, up) + half3(1, .52, .22) * .42 * exp(-up / 9) * saturate(1.2 - n.y); }

/// Cars wait in front of the crossing, go one block when it is green and wait again. slot: resting place x, z; heading (0 +z, 1 +x, 2 -z, 3 -x); place in the queue. who: block along the heading, lane.
float2 Heading(float h) { return h < .5 ? float2(0, 1) : h < 1.5 ? float2(1, 0) : h < 2.5 ? float2(0, -1) : float2(-1, 0); }
float Clock(float h, out float round) { float t = _Time.y / 44 + (fmod(h, 2) > .5 ? 0 : .5); round = floor(t); return (t - round) * 44; }
float3 Drive(float4 slot, float2 who, out float3 car, out float brake)
{
    float n, s = Clock(slot.z, n), L = fmod(slot.z, 2) > .5 ? 88 : 108, a = saturate((s - 1 - slot.w * 1.1) / (L / 7.5)); float2 at = slot.xy + Heading(slot.z) * (a - sin(a * 6.2832) * .15915) * L;
    float3 id = float3(who.x - n, who.y, slot.w); car = float3(Hash(id), Hash(id + 11.3), Hash(id + 27.1)); brake = a <= 0 || a > .62; return float3(at.x, STREET_Y, at.y);
}

struct FarIn { float4 p : POSITION; float3 n : NORMAL; float4 m : TEXCOORD0; float4 slot : TEXCOORD2; float4 who : TEXCOORD3; half4 c : COLOR; };
struct FarV { float4 cs : SV_POSITION; float4 m : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; nointerpolation half4 c : COLOR; };
#ifdef FAR_MOVING
#include "Moving.hlsl"
#endif
FarV Vert(FarIn i) { FarV o = (FarV)0; o.ws = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.m = i.m; o.c = i.c;
#ifdef FAR_MOVING
    Move(i, o);
#endif
    o.cs = TransformWorldToHClip(o.ws); return o; }
half4 DepthFrag(FarV i) : SV_Target { return i.cs.z; }
half4 NormalFrag(FarV i) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.n)), 0); }
#endif
