#include "HsWater.hlsl"
float2 Waves(float2 uv) { float4 n = SAMPLE_TEXTURE2D(_WaveMap, sampler_WaveMap, uv); return UnpackNormal(n).xy; }
void HsSurface(HsInput i, inout SurfaceData s, inout float3 normalWS)
{
    float2 p = i.positionWS.xz; float t = _Time.y * _WaveSpeed; float3 toEye = _WorldSpaceCameraPos - i.positionWS; float dist = length(toEye);
    // Three crossing wave trains; the small ones fade with distance so the far water stays calm instead of sparkling.
    float m = _WaveMeters * 2; float2 q = float2(p.x * 0.8 - p.y * 0.6, p.x * 0.6 + p.y * 0.8);
    float2 w = Waves((p + float2(t, t * 0.6)) / m) + Waves((q - float2(t * 1.3, t * 0.4)) / (m * 0.57)) * 0.7 + Waves((p.yx + float2(-t, t * 1.8)) / (m * 0.21)) * 0.35 * saturate(1 - dist / 40);
    w *= _WaveStrength * rcp(1 + dist * 0.03);
#ifndef HS_PASS_META
    if (_HsRain.x > 0.001) w += HsRipple(p, _HsRain.y) * _HsRain.x * 0.28 * saturate(1 - dist / 25);
#endif
    normalWS = normalize(float3(w.x, 1, w.y));
    half4 n = SAMPLE_TEXTURE2D(_WorldNoise, sampler_WorldNoise, p / 3.1 + w * 0.05); half scum = saturate(((1 - i.color.r) * 1.5 + n.r - 1.0) * 5) * (0.55 + 0.45 * n.b);
    half facing = saturate(dot(normalWS, toEye / max(dist, 1e-3))); s.albedo = lerp(_ShallowColor.rgb, _DeepColor.rgb, facing * facing); s.albedo = lerp(s.albedo, half3(0.42, 0.41, 0.37), scum); s.smoothness = lerp(_Smoothness, 0.25, scum); s.metallic = 0; s.occlusion = 1;
}
