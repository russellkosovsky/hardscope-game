#ifndef HARDSCOPE_CHARACTER_INPUT
#define HARDSCOPE_CHARACTER_INPUT
// Stands in for URP's LitInput.hlsl, so URP's own lit passes run on our surface: same getters, our own look.
#define _SPECULAR_SETUP 1      // we say ourselves how much a surface mirrors (cloth less than plastic)
#define UNIVERSAL_LIT_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceData.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreamingMacros.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Utils/NormalMap.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Utils/DetailMap.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Utils/ParallaxMap.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Utils/MetallicSpecGloss.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Utils/AlphaBlend.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Utils/OcclusionMap.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Utils/ClearCoat.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Utils/Emission.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/ParallaxMapping.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Utils/SurfaceType.hlsl"

CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST;
float4 _BaseMap_TexelSize;
float4 _GrimeOffset;     // xy: where this body reads the grime map, z: tiling
half4 _BaseColor;        // alpha 0..1 dissolves the body
half4 _ClothTint;
half4 _SkinTint;
half4 _GlowColor;
half4 _BurnColor;
half4 _SpecColor;
half _Cutoff;
half _Smoothness;
half _BumpScale;
half _Blood;
half _Dirt;
half _Burn;
half _Wet;
half _Frost;             // 0..1: rime over the whole body, thickest where the noise lies and on what looks up
half _Fill;             // weak, always-on light from behind and above: only the outline catches it, so nobody vanishes in a dark corner
half _Lift;             // dark places: this much more of the light that is really there, so light and shadow on the body stay
half _Matt;             // how much less cloth mirrors than plastic. Dark cloth turns pale otherwise: 4 % mirrored sky is as much as it reflects itself
half _Own;              // how much of its own hue the cloth keeps whatever the hue of the light
float _Gone;             // bit n set = part n is missing (1 head, 2 left arm, 3 right arm, 4 left leg, 5 right leg)
half _Metallic;
half _OcclusionStrength;
half _Ash;                // 0..1: this share of the body has burnt away
UNITY_TEXTURE_STREAMING_DEBUG_VARS;
CBUFFER_END

TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);
TEXTURE2D(_BumpMap);    SAMPLER(sampler_BumpMap);
TEXTURE2D(_MasMap);     SAMPLER(sampler_MasMap);
TEXTURE2D(_GrimeMap);   SAMPLER(sampler_GrimeMap);
UNITY_TEXTURE_STREAMING_DEBUG_VARS_FOR_TEX(_BaseMap);

half4 GetBaseColor()            { return half4(_BaseColor.rgb, 1); }
half4 GetSpecColor()            { return 0; }
half4 GetEmissionColor()        { return 0; }
half GetCutoff()                { return _Cutoff; }
half GetSmoothness()            { return _Smoothness; }
half GetMetallic()              { return 0; }
half GetBumpScale()             { return _BumpScale; }
half GetParallax()              { return 0; }
half GetOcclusionStrength()     { return 1; }
half GetClearCoatMask()         { return 0; }
half GetClearCoatSmoothness()   { return 0; }
half GetDetailAlbedoMapScale()  { return 1; }
half GetDetailNormalMapScale()  { return 1; }
float4 GetBaseMapST()           { return float4(1, 1, 0, 0); }
float4 GetBaseMapTexelSize()    { return _BaseMap_TexelSize; }
float4 GetDetailAlbedoMapST()   { return float4(1, 1, 0, 0); }
half4 SampleBaseMap(float2 uv)          { return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv); }
half4 SampleBumpMap(float2 uv)          { return SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv); }
half4 SampleEmissionMap(float2 uv)      { return 0; }
half4 SampleParallaxMap(float2 uv)      { return 0; }
half4 SampleOcclusionMap(float2 uv)     { return 1; }
half4 SampleDetailMask(float2 uv)       { return 1; }
half4 SampleDetailAlbedoMap(float2 uv)  { return 0.5; }
half4 SampleDetailNormalMap(float2 uv)  { return half4(0.5, 0.5, 1, 1); }
half4 SampleMetallicGlossMap(float2 uv) { return SAMPLE_TEXTURE2D(_MasMap, sampler_MasMap, uv); }
half4 SampleSpecGlossMap(float2 uv)     { return 0; }
half4 SampleClearCoatMap(float2 uv)     { return 0; }

// Burnt by the Nuke: holes grow along the clouds of the grime map until nothing is left. Fixed mip, so that depth, shadow and colour agree on every pixel.
half AshPattern(float2 uv)
{
    half a = SAMPLE_TEXTURE2D_LOD(_GrimeMap, sampler_GrimeMap, uv * 1.7 + _GrimeOffset.xy, 1).b, b = SAMPLE_TEXTURE2D_LOD(_GrimeMap, sampler_GrimeMap, uv * 5.3 + _GrimeOffset.yx, 1).a;
    return saturate((a * 0.62 + b * 0.38 - 0.13) / 0.74) * 0.98 + 0.02;
}
void BurnAway(float2 uv) { if (_Ash > 0) clip(AshPattern(uv) - _Ash); }

// Set by our fragment functions before the URP pass code asks for the surface.
static half g_Soak = 0;      // how close this pixel is to a stump
static half g_Far = 1;       // glow grows with distance: close up it must stay below 1 or it turns white, far away fog eats most of it
static half4 g_Cloth = 0;    // rgb: the unlit cloth, a: how much of its hue it keeps
// An enemy is slate in the golden sun as well as in the blue shade. Only the hue is held: how bright he is, the light decides.
half3 OwnHue(half3 lit) { const half3 w = half3(0.2126, 0.7152, 0.0722); return lerp(lit, g_Cloth.rgb * (dot(lit, w) / max(dot(g_Cloth.rgb, w), 0.001)), g_Cloth.a); }
half3 Lifted(half3 lit) { const half3 w = half3(0.2126, 0.7152, 0.0722); return lit * (1 + _Lift / (dot(lit, w) / max(dot(g_Cloth.rgb, w), 0.004) + 0.08)); }

// The outline of a body: from behind and above, the folds only take part a little. Far away, where an arm is a few pixels, it is wider.
static half3 g_Normal = half3(0, 1, 0), g_Tangent = 0, g_Bitangent = 0, g_View = half3(0, 1, 0); static half3 g_Rim = 0;
half Outline(half3 fold, float pixels)
{
    half3 n = normalize(normalize(g_Normal) + 0.3 * (fold.x * g_Tangent + fold.y * g_Bitangent)); half edge = 1 - saturate(dot(n, g_View));
    return pow(max(edge, 0.001), lerp(2.6, 1.5, saturate((pixels - 8) / 30))) * saturate(0.55 + 0.45 * n.y);
}
static float g_Away = 1;     // metres, as far as they look through this lens
half FarGlow(float metres) { return 1 + 8 * saturate((metres - 1) / 23); }

inline void InitializeStandardLitSurfaceData(float2 uv, out SurfaceData o)
{
    o = (SurfaceData)0;
    half4 base = SampleBaseMap(uv);
    half4 mas = SAMPLE_TEXTURE2D(_MasMap, sampler_MasMap, uv);
#if defined(_ALPHATEST_ON)
    clip(base.a - _Cutoff);
#endif
    half cloth = saturate(mas.b * 2.4) * step(mas.b, 0.55); half glow = saturate((mas.b - 0.6) * 3.5);
    half3 c = base.rgb * _BaseColor.rgb * lerp(_SkinTint.rgb, _ClothTint.rgb, cloth);
    half smooth = mas.a * _Smoothness, metal = mas.r, occ = mas.g;

    // One grime map does it all: R splashes, G smears, B fine dirt, A fine noise. Each body reads another corner of it.
    half4 g = SAMPLE_TEXTURE2D(_GrimeMap, sampler_GrimeMap, uv * _GrimeOffset.z + _GrimeOffset.xy);
    half dirt = saturate((g.b - (1 - _Dirt)) * 2.5 + _Dirt * 0.25);
    c = lerp(c, c * half3(0.42, 0.33, 0.24), dirt); smooth *= 1 - dirt * 0.5;
    half blood = saturate((max(g.r, g.g * 0.8) - (1 - _Blood)) * 5);
    half soak = saturate(g_Soak * 1.7 - 0.25 + (g.a - 0.5) * 0.8) * step(0.001, g_Soak); blood = max(blood * (1 - glow), soak);
    half thick = saturate(blood * 1.3 - 0.3);
    c = lerp(c, lerp(c * half3(0.34, 0.055, 0.04), half3(0.036, 0.003, 0.0025), thick), blood); smooth = lerp(smooth, 0.38 + 0.3 * g.a, thick); metal *= 1 - blood;
    smooth = lerp(smooth, max(smooth, 0.6), _Wet); c *= 1 - 0.25 * _Wet;

    // Charred skin that cracks open to embers: glowing lines along the edges of the dirt, gathered in patches, breathing. A coarser mip keeps them lines at arm's length too.
    half char_ = saturate(_Burn * 1.6 - g.a * 0.6); c = lerp(c, half3(0.018, 0.015, 0.013), char_); smooth = lerp(smooth, 0.22, char_);
    half rim = 0;
    if (_Frost > 0) { half rime = saturate(_Frost * 1.6 - 1.15 + 1.1 * g.a + 0.45 * saturate(normalize(g_Normal).y)); c = lerp(c * lerp(half3(1, 1, 1), half3(0.55, 0.80, 1.05), _Frost), half3(0.20, 0.42, 0.62) * (0.7 + 0.6 * g.b), rime * 0.72); smooth = lerp(smooth, 0.62, rime); metal *= 1 - rime; }
    if (_Ash > 0)
    {
        half left = AshPattern(uv) - _Ash; clip(left); rim = saturate(1 - left / (0.05 + 0.10 * _Ash)); half charred = saturate(1.35 - left * 3); c = lerp(c, half3(0.018, 0.015, 0.013), charred); smooth = lerp(smooth, 0.15, charred); metal *= 1 - charred; rim *= rim * 4;
    }
    g_Cloth = half4(c, cloth * _Own * (1 - thick) * (1 - char_));
    half crack = 0;
    if (_Burn > 0) { half4 e = SAMPLE_TEXTURE2D_BIAS(_GrimeMap, sampler_GrimeMap, uv * _GrimeOffset.z + _GrimeOffset.xy, 1.6); crack = saturate(1 - abs(e.b - 0.5) * 11); crack *= crack * smoothstep(0.34, 0.62, e.r) * _Burn * (0.75 + 0.25 * sin(_Time.y * 3 + e.r * 20)); }

    o.specular = lerp((0.04 * (1 - _Matt * cloth * (1 - thick))).xxx, c, metal); o.albedo = c * (0.96 * (1 - metal) / max(1 - max(o.specular.r, max(o.specular.g, o.specular.b)), 0.04));
    o.alpha = 1; o.metallic = metal; o.smoothness = smooth; o.occlusion = occ;
    o.normalTS = UnpackNormalScale(SampleBumpMap(uv), _BumpScale * (1 - 0.35 * thick));
    if (_Fill > 0) g_Rim = (c * 0.5 + half3(0.040, 0.046, 0.053)) * (_Fill * occ * (1 - thick) * Outline(o.normalTS, g_Away));
    o.emission = _GlowColor.rgb * half3(1, 0.4 + 0.6 * glow, 0.1 + 0.9 * glow) * (glow * g_Far) + _BurnColor.rgb * half3(crack + rim, crack * sqrt(crack) + rim * sqrt(rim) * 0.6, crack * crack + rim * rim * 0.3) + g_Rim;      // an ember is redder where it is weaker
}

// ---- vertex side. colour.r = part * 8: 1..5 head and limbs, 9..13 the stumps under them, 7 the light points in the eyes.
// colour.g = closeness to the cut under part colour.b * 8; for the light points g and b say which corner this is.
#define EYE_PART 7u
#define NOWHERE float4(0, 0, -10, 1)      // all three corners of a hidden triangle land here, outside the view

uint PartOf(half4 color) { return (uint)(color.r * 255.0 / 8.0 + 0.5); }
bool PartHidden(half4 color, out half soak)
{
    uint part = PartOf(color); soak = 0; if (part == EYE_PART) return true;
    uint gone = (uint)_Gone; bool stump = part >= 8; uint limb = stump ? part - 8 : part;
    bool missing = limb > 0 && (gone >> limb & 1u) != 0; uint cut = (uint)(color.b * 255.0 / 8.0 + 0.5); soak = !stump && cut > 0 && (gone >> cut & 1u) != 0 ? color.g : 0;
    return limb > 0 && missing != stump;
}
#define HIDE_PART(color, positionCS) { half s_; if (PartHidden(color, s_)) positionCS = NOWHERE; }

// From about 7 m the painted eyes are smaller than a pixel and their glow averages away. There two points of light take over:
// about two pixels wide however far off, but never wider than 7 cm, drawn just in front of the brow.
float4 EyeLight(float3 positionOS, half4 color)
{
    const float iris = 0.0065, least = 0.0019, most = 0.035;      // metres, share of half the screen height, metres
    float3 vs = TransformWorldToView(TransformObjectToWorld(positionOS)); float perMetre = abs(UNITY_MATRIX_P._m11) / max(0.01, -vs.z);
    bool on = iris * perMetre < least && ((uint)_Gone >> 1 & 1u) == 0 && dot(_GlowColor.rgb, half3(1, 1, 1)) > 0.01;
    vs *= 1 - 0.03 / max(0.1, length(vs)); vs.xy += (color.gb * 2 - 1) * min(least / perMetre, most);
    return on ? TransformWViewToHClip(vs) : NOWHERE;
}

void Dissolve(float4 positionCS)
{
    if (_BaseColor.a < 0.999) { uint2 p = (uint2)positionCS.xy & 3; const float bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 }; clip(_BaseColor.a - (bayer[p.y * 4 + p.x] + 0.5) / 16); }
}
#endif
