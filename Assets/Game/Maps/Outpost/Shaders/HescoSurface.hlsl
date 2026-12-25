#if defined(HS_PASS_FORWARD) || defined(HS_PASS_NORMALS)
float Dice(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }
Varyings HescoVertex(Attributes v)
{
    Varyings o = HsVertex(v); float4x4 m = GetObjectToWorldMatrix(); float3 at = round(float3(m._m03, m._m13, m._m23) * 8) + 400; float cell = round(v.color.r * 8), kind = v.color.g;
    float a = Dice(at + cell * 17.3), b = Dice(at.zxy + cell * 5.7 + 11), c = Dice(at.yzx + cell * 9.1 + 23), batch = Dice(at + 71); float2 uv = v.uv, tile = float2(0.5, 0);
    if (kind < 0.25) { tile = b > 0.5 ? float2(0.5, 0.5) : float2(0, 0.5); if (a > 0.5) { uv.x = 1 - uv.x; o.tangentWS = -o.tangentWS; } } else if (kind < 0.75) tile = 0;
    // One batch of felt per delivery, bleached or soiled cell by cell, now and then a slightly greener one.
    half3 tint = lerp(half3(0.84, 0.835, 0.83), half3(1.12, 1.115, 1.10), c) * lerp(half3(0.975, 0.985, 1.01), half3(1.025, 1.005, 0.97), batch); if (frac(c * 7.3 + b) > 0.90) tint *= half3(0.95, 0.975, 0.92); if (kind > 0.75) tint = lerp(0.92, 1.06, c);
    o.uv = tile + clamp(uv, 0.002, 0.998) * 0.5; o.color = half4(tint, v.color.a); return o;
}
#endif

void HsSurface(HsInput i, inout SurfaceData s, inout float3 normalWS)
{
#ifdef HS_PASS_META
    float2 uv = i.uv * 0.5 + float2(0, 0.5); half3 tint = 1; half open = 1;
#else
    float2 uv = i.uv; half3 tint = i.color.rgb; half open = i.color.a;
#endif
    half3 c = SAMPLE_TEXTURE2D(_BaseMap, hs_trilinear_repeat_aniso8_sampler, uv).rgb; half4 m = SAMPLE_TEXTURE2D(_MetallicGlossMap, hs_trilinear_repeat_aniso8_sampler, uv); half3 n = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, hs_trilinear_repeat_aniso8_sampler, uv), _BumpScale);
    half3 d = SAMPLE_TEXTURE2D(_Detail, hs_trilinear_repeat_aniso8_sampler, uv * float2(10, 13)).rgb - 0.5; half felt = saturate(1 - m.r * 6);
    float2 q = abs(i.normalWS.x) > abs(i.normalWS.z) ? i.positionWS.zy : i.positionWS.xy; half up = saturate(i.normalWS.y * 2.5 - 1);
    half4 runs = SAMPLE_TEXTURE2D(_WorldNoise, hs_linear_repeat_sampler, q * float2(0.50, 0.17) + 0.31), blots = SAMPLE_TEXTURE2D(_WorldNoise, hs_linear_repeat_sampler, q / 4.7);
    half stain = saturate((runs.g - 0.54) * 1.7 + (blots.r - 0.5) * 1.5) * (1 - up) * felt, dust = saturate((blots.b - 0.42) * 2.2 + (runs.r - 0.5)) * 0.42 * (1 - up);
    c *= lerp(1, _Stain.rgb, stain * 0.7); c = lerp(c, _Dust.rgb * (0.35 + 0.65 * m.g), dust); c *= _BaseColor.rgb * tint * (1 + d.b * 0.5 * felt);
    float3 t = normalize(i.tangentWS.xyz + 1e-5), b = cross(i.normalWS, t) * i.tangentWS.w; n.xy += d.rg * 0.7 * felt; normalWS = i.normalWS * max(n.z, 0.3) + t * n.x + b * n.y;
    s.albedo = c; s.metallic = m.r * (1 - dust); s.smoothness = m.a; s.occlusion = m.g * open;
}
