// Passes shared by every opaque Hardscope surface shader. Works with lightmaps, probe volumes, Forward+, SSAO, decals, SSR and volumetric fog.
// The including shader declares its UnityPerMaterial buffer and textures, then implements:
//   void HsSurface(HsInput i, inout SurfaceData s, inout float3 normalWS);
//   half HsAlpha(float2 uv);               only with HS_CUTOUT
//   half HsFlood(float3 positionWS, inout SurfaceData s, inout float3 normalWS);   only with HS_FLOOD: standing water over the finished surface; its share is s.clearCoatMask, it returns the blur of its mirror
//   float3 HsMove(float3 positionWS, half4 color);   only with HS_MOVE
#ifndef HS_LIT_INCLUDED
#define HS_LIT_INCLUDED
#ifdef HS_FLOOD
#define _SCREENSPACEREFLECTIONS_OFF // HsForward lays them on itself
#endif
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"

struct HsInput
{
    float2 uv; float3 positionWS; float3 normalWS; float4 tangentWS; half4 color; float4 positionCS;
};

#include "HsGrain.hlsl"
float4 _HsRain; // x = rain on open ground 0-1, y = seconds. Set by the weather component.

#if defined(HS_PASS_FORWARD) || defined(HS_PASS_NORMALS)
void HsSurface(HsInput i, inout SurfaceData s, inout float3 normalWS);
half HsFlood(float3 positionWS, inout SurfaceData s, inout float3 normalWS);

struct Attributes
{
    float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; float2 lightmapUV : TEXCOORD1; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct Varyings
{
    float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float4 tangentWS : TEXCOORD3; half4 color : COLOR;
#if defined(HS_PASS_FORWARD) && USE_LIGHTMAP_UV_INTERPOLATOR
    float2 lightmapUV : TEXCOORD4;
#endif
};

Varyings HsVertex(Attributes v)
{
    Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v);
    o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
#ifdef HS_MOVE
    o.positionWS = HsMove(o.positionWS, v.color);
#endif
    o.positionCS = TransformWorldToHClip(o.positionWS); o.uv = v.uv; o.color = v.color;
    o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.tangentWS = float4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
#if defined(HS_PASS_FORWARD) && USE_LIGHTMAP_UV_INTERPOLATOR
    o.lightmapUV = TransformLightmapUV(v.lightmapUV, unity_LightmapST);
#endif
    return o;
}

SurfaceData HsShade(Varyings v, bool front, out float3 normalWS)
{
    HsInput i; i.uv = v.uv; i.positionWS = v.positionWS; i.normalWS = normalize(v.normalWS) * (front ? 1 : -1); i.tangentWS = v.tangentWS; i.color = v.color; i.positionCS = v.positionCS;
    SurfaceData s = (SurfaceData)0; s.albedo = 0.5; s.occlusion = 1; s.alpha = 1; s.normalTS = half3(0, 0, 1); normalWS = i.normalWS;
    HsSurface(i, s, normalWS);
#if defined(HS_GRAIN) && defined(HS_PASS_FORWARD)
    HsGrain(i, s, normalWS);
#endif
    normalWS = normalize(normalWS); return s;
}
#endif

#ifdef HS_PASS_FORWARD
half4 HsForward(Varyings v, bool front : SV_IsFrontFace) : SV_Target
{
    float3 n; SurfaceData s = HsShade(v, front, n);
    InputData d = (InputData)0; d.positionWS = v.positionWS; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(v.positionWS);
    d.shadowCoord = MainLightShadowsAvailable() ? TransformWorldToShadowCoord(v.positionWS, false) : 0; d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(v.positionCS); d.preExposureMultiplier = GetPreExposureMultiplier();
#ifdef _DBUFFER
    ApplyDecalToSurfaceData(v.positionCS, s, d, false);
#endif
    GIParams g = (GIParams)0; g.positionWS = d.positionWS; g.normalWS = d.normalWS; g.viewDirWS = d.viewDirectionWS; g.positionSS = v.positionCS.xy;
#if USE_LIGHTMAP_UV_INTERPOLATOR
    g.staticLightmapUV = v.lightmapUV;
#endif
    InitializeBakedGI(g, d.bakedGI, d.shadowMask);
#ifdef HS_FLOOD
    // Water mirrors two per cent of what is above it and nearly everything towards the horizon, less in between than URP's general curve. So the lighting runs with a flat surrounding, which is then replaced.
    half pool = s.clearCoatMask, blur = HsFlood(v.positionWS, s, d.normalWS), nv = saturate(dot(d.normalWS, d.viewDirectionWS)), off = Pow4(1 - nv); half4 c = UniversalFragmentPBR(d, s, false, true, false, false, true, false, false);
    BRDFData b = InitializeBRDFData(s, false, false); half3 lit = EnvironmentBRDFSpecular(b, off), film = lerp(lit, 0.02 + 0.98 * off * (1 - nv), pool); float3 r = reflect(-d.viewDirectionWS, d.normalWS); r.y = max(r.y, 0.02 * pool);
    half mirror = lerp(b.perceptualRoughness, blur, pool); half3 around = GlossyEnvironmentReflection(normalize(r), d.positionWS, mirror, 1, d.normalizedScreenSpaceUV, true); half4 seen = GetScreenSpaceReflection(d.normalizedScreenSpaceUV, d.positionWS, mirror);
    around = lerp(around, seen.rgb * GetInvPreExposureMultiplier(), smoothstep(0.35, 1, seen.a)); // Ultra only, and only where the screen really holds what is mirrored
    c.rgb += (around * film - _GlossyEnvironmentColor.rgb * lit) * CreateAmbientOcclusionFactor(d, s, false).indirectAmbientOcclusion;
#else
    half4 c = UniversalFragmentPBR(d, s, false, true, false, false, true, false, true);
#endif
    return half4(ClampExposed(d.preExposureMultiplier * c.rgb), s.alpha);
}
#endif

#ifdef HS_PASS_NORMALS
half4 HsNormals(Varyings v, bool front : SV_IsFrontFace) : SV_Target
{
#ifdef HS_CUTOUT
    clip(HsAlpha(v.uv) - 0.5);
#endif
    float3 n; SurfaceData s = HsShade(v, front, n);
#ifdef HS_FLOOD
    HsFlood(v.positionWS, s, n);
#endif
    return half4(PackNormalWSToTexture(n), s.smoothness);
}
#endif

#ifdef HS_PASS_DEPTH
struct DepthAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct DepthVaryings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
float3 _LightDirection, _LightPosition;
DepthVaryings HsDepthVertex(DepthAttributes v)
{
    DepthVaryings o; UNITY_SETUP_INSTANCE_ID(v); float3 p = TransformObjectToWorld(v.positionOS.xyz); o.uv = v.uv;
#ifdef HS_MOVE
    p = HsMove(p, v.color);
#endif
#ifdef HS_PASS_SHADOW
    float3 n = TransformObjectToWorldNormal(v.normalOS);
    #if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 l = normalize(_LightPosition - p);
    #else
    float3 l = _LightDirection;
    #endif
    o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, l)));
#else
    o.positionCS = TransformWorldToHClip(p);
#endif
    return o;
}
half4 HsDepthFragment(DepthVaryings v) : SV_Target
{
#ifdef HS_CUTOUT
    clip(HsAlpha(v.uv) - 0.5);
#endif
    return v.positionCS.z;
}
#endif

#ifdef HS_PASS_META
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
void HsSurface(HsInput i, inout SurfaceData s, inout float3 normalWS);
struct MetaAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; half4 color : COLOR; };
struct MetaVaryings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; half4 color : COLOR; };
MetaVaryings HsMetaVertex(MetaAttributes v)
{
    MetaVaryings o; o.positionCS = UnityMetaVertexPosition(v.positionOS.xyz, v.uv1, v.uv2); o.uv = v.uv0; o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.color = v.color; return o;
}
half4 HsMetaFragment(MetaVaryings v) : SV_Target
{
    HsInput i; i.uv = v.uv; i.positionWS = v.positionWS; i.normalWS = normalize(v.normalWS); i.tangentWS = float4(1, 0, 0, 1); i.color = v.color; i.positionCS = 0;
    SurfaceData s = (SurfaceData)0; s.albedo = 0.5; s.occlusion = 1; s.alpha = 1; float3 n = i.normalWS; HsSurface(i, s, n);
    BRDFData b = InitializeBRDFData(s, false, false); UnityMetaInput m = (UnityMetaInput)0; m.Albedo = b.diffuse + b.specular * b.roughness * 0.5; m.Emission = s.emission; return UnityMetaFragment(m);
}
#endif
#endif
