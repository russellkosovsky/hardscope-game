// What broken glass has in common, flying or still in its frame. Lit like the panes of the maps (URP/Lit, see-through): sun with its shadow, lamps, light probes and the mirror pictures of the place.
#ifndef HS_GLASS_INCLUDED
#define HS_GLASS_INCLUDED
// This game always runs with these (see ShaderStripper), so there is no need for variants.
#define _MAIN_LIGHT_SHADOWS_CASCADE
#define _ADDITIONAL_LIGHTS
#define _ADDITIONAL_LIGHT_SHADOWS
#define _SHADOWS_SOFT
#define _CLUSTER_LIGHT_LOOP
#define _REFLECTION_PROBE_BLENDING
#define _REFLECTION_PROBE_BOX_PROJECTION
#define _REFLECTION_PROBE_ATLAS
#define PROBE_VOLUMES_L1
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/VolumetricFog.hlsl"
float _HsFxTime; // Time.time, set by VfxService

/// Width of a pixel in metres at this place.
float HsPixel(float w) { return 2 * w / (_ScaledScreenParams.y * abs(UNITY_MATRIX_P._m11)); }

half4 HsGlassLight(float3 ws, float4 cs, float3 n, half3 albedo, half alpha, half smooth, half gain)
{
    float3 v = GetWorldSpaceNormalizeViewDir(ws); n = normalize(n); n *= dot(n, v) < 0 ? -1 : 1;
    SurfaceData s = (SurfaceData)0; s.albedo = albedo; s.alpha = alpha; s.smoothness = smooth; s.occlusion = 1; s.normalTS = half3(0, 0, 1);
    InputData d = (InputData)0; d.positionWS = ws; d.normalWS = n; d.viewDirectionWS = v; d.shadowCoord = MainLightShadowsAvailable() ? TransformWorldToShadowCoord(ws, false) : 0; d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(cs); d.preExposureMultiplier = GetPreExposureMultiplier();
    GIParams g = (GIParams)0; g.positionWS = ws; g.normalWS = n; g.viewDirWS = v; g.positionSS = cs.xy; InitializeBakedGI(g, d.bakedGI, d.shadowMask);
    half4 c = UniversalFragmentPBR(d, s, false, true, true, false, true, true, true); c.rgb = ClampExposed(d.preExposureMultiplier * c.rgb * gain);
    return half4(MixVolumetricFog(c.rgb, alpha, 0, true, cs), alpha);
}

/// The same numbers as GlassCut.Net in C#.
uint HsHash(uint i, uint j, uint seed) { uint h = i * 73856093u ^ j * 19349663u ^ seed * 83492791u; h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15; return h; }
float2 HsNetCorner(int2 k, int2 n, float2 size, uint seed)
{
    uint h = HsHash((uint)k.x, (uint)k.y, seed); float2 r = (float2(h & 0xFFFF, h >> 16) / 65535.0 - 0.5) * 0.72; r *= float2(k.x > 0 && k.x < n.x, k.y > 0 && k.y < n.y); return ((k + r) / n - 0.5) * size;
}
#endif
