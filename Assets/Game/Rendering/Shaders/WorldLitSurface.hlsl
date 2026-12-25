#include "HsWater.hlsl"
struct Tap { half3 albedo; half alpha; half4 mas; float3 slope; };  // slope: normal-map tilt already in world space

Tap SampleSet(TEXTURE2D_PARAM(bc, ss), TEXTURE2D(nm), TEXTURE2D(ms), float2 uv, float3 t, float3 b, half bump)
{
    Tap o; half4 c = SAMPLE_TEXTURE2D(bc, ss, uv); o.albedo = c.rgb; o.alpha = c.a; o.mas = SAMPLE_TEXTURE2D(ms, ss, uv); half3 n = UnpackNormalScale(SAMPLE_TEXTURE2D(nm, ss, uv), bump); o.slope = (t * n.x + b * n.y) / max(n.z, 0.25); return o;
}
void Mix(inout Tap a, Tap b, half k) { a.albedo = lerp(a.albedo, b.albedo, k); a.alpha = lerp(a.alpha, b.alpha, k); a.mas = lerp(a.mas, b.mas, k); a.slope = lerp(a.slope, b.slope, k); }

// uv scale: 'uvTiling' for mesh UVs, 'meters' for world mapping
Tap SampleMapped(TEXTURE2D_PARAM(bc, ss), TEXTURE2D(nm), TEXTURE2D(ms), HsInput i, float4 uvTiling, float meters, half bump)
{
#if defined(_MAPPING_PLANAR) || defined(_MAPPING_TRIPLANAR)
    float3 p = i.positionWS / max(meters, 0.01), sg = sign(i.normalWS), a = abs(i.normalWS);
    float2 ux = float2(-p.z * sg.x, p.y), uy = float2(p.x, p.z * sg.y), uz = float2(p.x * sg.z, p.y);
    float3 tx = float3(0, 0, -sg.x), tz = float3(sg.z, 0, 0);
    #ifdef _MAPPING_PLANAR
    if (a.y >= max(a.x, a.z)) return SampleSet(TEXTURE2D_ARGS(bc, ss), nm, ms, uy, float3(1, 0, 0), float3(0, 0, sg.y), bump);
    if (a.x >= a.z) return SampleSet(TEXTURE2D_ARGS(bc, ss), nm, ms, ux, tx, float3(0, 1, 0), bump);
    return SampleSet(TEXTURE2D_ARGS(bc, ss), nm, ms, uz, tz, float3(0, 1, 0), bump);
    #else
    float3 w = a * a; w *= w; w /= w.x + w.y + w.z; Tap r = SampleSet(TEXTURE2D_ARGS(bc, ss), nm, ms, uy, float3(1, 0, 0), float3(0, 0, sg.y), bump);
    Mix(r, SampleSet(TEXTURE2D_ARGS(bc, ss), nm, ms, ux, tx, float3(0, 1, 0), bump), w.x / max(w.x + w.y, 1e-4)); Mix(r, SampleSet(TEXTURE2D_ARGS(bc, ss), nm, ms, uz, tz, float3(0, 1, 0), bump), w.z); return r;
    #endif
#else
    float3 t = normalize(i.tangentWS.xyz + 1e-5), b = cross(i.normalWS, t) * i.tangentWS.w; return SampleSet(TEXTURE2D_ARGS(bc, ss), nm, ms, i.uv * uvTiling.xy + uvTiling.zw, t, b, bump);
#endif
}
half4 WorldNoise(float2 p) { return SAMPLE_TEXTURE2D(_WorldNoise, hs_linear_repeat_sampler, p); }
// Patches of about 'size' metres that do not visibly repeat: two rotated layers at unrelated scales. Roughly even 0-1 coverage.
half Patches(float2 p, float size) { float2 q = float2(p.x * 0.8 - p.y * 0.6, p.x * 0.6 + p.y * 0.8); half v = WorldNoise(p / (size * 2.4)).r * 0.6 + WorldNoise(q / (size * 1.53) + 0.37).r * 0.4; return saturate((v - 0.5) * 1.35 + 0.5); }
float2 NoisePlane(HsInput i) { float3 a = abs(i.normalWS); return a.y > 0.6 ? i.positionWS.xz : a.x > a.z ? i.positionWS.zy : i.positionWS.xy; }

void HsSurface(HsInput i, inout SurfaceData s, inout float3 normalWS)
{
    Tap m = SampleMapped(TEXTURE2D_ARGS(_BaseMap, hs_trilinear_repeat_aniso8_sampler), _BumpMap, _MetallicGlossMap, i, _BaseMap_ST, _MetersPerTile, _BumpScale); m.albedo *= _BaseColor.rgb; float2 np = NoisePlane(i); half4 macro = WorldNoise(np / 17.0);
#ifdef _LAYER2
    Tap k = SampleMapped(TEXTURE2D_ARGS(_BaseMap2, hs_trilinear_repeat_aniso8_sampler), _BumpMap2, _MetallicGlossMap2, i, float4(_MetersPerTile2.xx, 0, 0), _MetersPerTile2, _BumpScale); k.albedo *= _BaseColor2.rgb;
    half want = (1 - i.color.r) + _BlendUp * saturate(i.normalWS.y * 1.6 - 0.6) + _BlendNoise * (Patches(np, max(_BlendNoiseMeters, 0.1)) - 0.5) + _BlendBias;
    half low = 1 - dot(m.albedo, half3(0.3, 0.6, 0.1)) * m.mas.g; hsDirt = saturate((want * 1.4 - 0.7 + (low - 0.65) * 0.6) * _BlendSharp + 0.5) * saturate(want * 20); Mix(m, k, hsDirt);
#endif
    UNITY_BRANCH if (_DetailTile > 0) { half3 d = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormalMap, hs_trilinear_repeat_aniso8_sampler, i.uv * _DetailTile), _DetailNormalMapScale); float3 t = normalize(i.tangentWS.xyz + 1e-5); m.slope += (t * d.x + cross(i.normalWS, t) * i.tangentWS.w * d.y) / max(d.z, 0.25); }
    UNITY_BRANCH if (_InkRect.z > 0) // letters that stay sharp at arm's length: near by the distance to their edge, far away by the share of the pixel they cover
    {
        float2 q = (frac(i.uv) - _InkRect.xy) * _InkRect.zw, w = fwidth(i.uv) * _InkRect.zw * 1024; half2 k = SAMPLE_TEXTURE2D(_InkMap, hs_trilinear_repeat_aniso8_sampler, q).rg; half near = saturate((k.r - .5) / max(fwidth(k.r), 1e-3) + .5), inside = all(q > 0.004) && all(q < 0.996) ? 1 : 0;
        m.albedo = lerp(m.albedo, _InkColor.rgb * (.82 + .36 * macro.b), lerp(near, k.g, saturate(max(w.x, w.y) * 1.6 - .5)) * inside * .96);
    }
    m.albedo *= 1 + _Macro * (macro.r + macro.g - 1.0);
    half metal = m.mas.r * _Metallic, ao = lerp(1, m.mas.g, _OcclusionStrength) * i.color.a, smooth_ = saturate(m.mas.a * _Smoothness * (1 + _Macro * 0.6 * (macro.b - 0.5)));
#ifdef _EDGEWEAR
    half wear = saturate(((1 - i.color.g) * 1.5 + WorldNoise(np * 1.9).b * 0.9 - 1.1) * 7) * saturate((1 - i.color.g) * 8); m.albedo = lerp(m.albedo, _WearColor.rgb, wear); metal = lerp(metal, _WearMetallic, wear); smooth_ = lerp(smooth_, _WearSmoothness, wear);
#endif
#ifdef _WETNESS
    // 'depth' is how far the ground lies below the water, 0 at its edge. The outline follows broad hollows, then smaller ones, then the grain of the ground itself.
    float2 q = i.positionWS.xz; half flat_ = saturate((i.normalWS.y - 0.92) * 14) * step(0.001, _PuddleAmount), n2 = WorldNoise(q / _PuddleMeters * 1.3 + 0.37).r;
    half level = Patches(q, _PuddleMeters) * 0.9 + n2 * 0.1 + (WorldNoise(q / 2.3).g - 0.5) * 0.06 + (dot(m.albedo, half3(0.3, 0.6, 0.1)) - 0.25) * 0.10 - (1 - i.color.b) * 0.8, depth = lerp(0.10, 0.90, _PuddleAmount) - level;
    half rim = flat_ * smoothstep(-0.17, -0.02, depth), damp = saturate(_Wetness + rim * 0.7), porous = saturate((0.75 - smooth_) * 1.6) * (1 - metal);
    m.albedo *= lerp(1, 0.52 - 0.12 * rim, damp * porous); smooth_ = lerp(smooth_, max(smooth_, 0.80 - 0.18 * n2), damp * 0.85); m.slope *= 1 - 0.35 * damp;
    s.clearCoatMask = flat_ * smoothstep(0, 0.022, depth); s.clearCoatSmoothness = saturate(depth * 5); // for HsFlood
    #if !defined(HS_PASS_META)
    UNITY_BRANCH if (_HsRain.x * damp > 0.001 && HsOpenSky(i.positionWS)) { float2 r = HsRipple(q, _HsRain.y) * _HsRain.x * 0.10 * saturate((i.normalWS.y - 0.92) * 14) * damp * (1 - s.clearCoatMask); m.slope += float3(r.x, 0, r.y); }
    #endif
#endif
    normalWS = i.normalWS + m.slope;
    s.albedo = m.albedo; s.metallic = metal; s.smoothness = smooth_; s.occlusion = ao;
#ifdef _EMISSION
    s.emission = SAMPLE_TEXTURE2D(_EmissionMap, hs_trilinear_repeat_aniso8_sampler, i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw).rgb * _EmissionColor.rgb;
#endif
}

#ifdef HS_FLOOD
half4 NoiseLod(float2 p, float lod) { return SAMPLE_TEXTURE2D_LOD(_WorldNoise, hs_trilinear_repeat_aniso8_sampler, p, lod); }
// Standing water, laid over the ground and its decals. It has its own normal: a light breeze that comes in gusts, and rain rings. Ripples too small for the pixel turn into blur instead. Returns that blur as perceptual roughness.
half HsFlood(float3 positionWS, inout SurfaceData s, inout float3 normalWS)
{
    float2 p = positionWS.xz, dx = ddx(p), dy = ddy(p); half pool = s.clearCoatMask, deep = s.clearCoatSmoothness; if (pool < 0.004) return 0;
    float lod = 0.5 * log2(max(dot(dx, dx), dot(dy, dy)) + 1e-9) + 9, t = _Time.y; float2 a = float2(p.x * 0.92 + p.y * 0.39, p.y * 0.92 - p.x * 0.39), b = float2(p.x * 0.67 - p.y * 0.74, p.y * 0.67 + p.x * 0.74);
    half gust = 0.25 + 0.75 * smoothstep(0.35, 0.8, NoiseLod(p / 11 + t * 0.012, lod - 3).r); half2 w = NoiseLod(float2(a.x * 1.1 - t * 0.09, a.y * 0.42), lod).gb + NoiseLod(float2(b.x * 1.7 - t * 0.13, b.y * 0.7 + 0.4), lod + 0.6).gb - 1;
    float2 slope = (float2(0.92, 0.39) * w.x + float2(-0.39, 0.92) * w.y * 0.5) * (0.018 * gust); UNITY_BRANCH if (_HsRain.x > 0.001 && HsOpenSky(positionWS)) slope += HsRipple(p, _HsRain.y) * _HsRain.x * 0.32;
    s.albedo *= lerp(1, lerp(1, 0.65, deep) * _PuddleColor.rgb * 3.45, pool); s.smoothness = lerp(s.smoothness, 0.93, pool); s.metallic *= 1 - pool; s.occlusion = lerp(s.occlusion, 1, pool);
    normalWS = normalize(lerp(normalWS, float3(slope.x, 1, slope.y), pool)); return lerp(0.03, 0.10, saturate((lod - 1.5) * 0.2) * gust);
}
#endif
