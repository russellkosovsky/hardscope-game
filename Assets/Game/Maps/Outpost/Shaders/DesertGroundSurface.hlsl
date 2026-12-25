struct Ground { half3 c; half4 m; float2 n; };
Ground Tap(TEXTURE2D(t), TEXTURE2D(nm), TEXTURE2D(ms), float2 p, float2 dx, float2 dy, half bump)
{
    Ground g; g.c = SAMPLE_TEXTURE2D_GRAD(t, hs_trilinear_repeat_aniso8_sampler, p, dx, dy).rgb; g.m = SAMPLE_TEXTURE2D_GRAD(ms, hs_trilinear_repeat_aniso8_sampler, p, dx, dy);
    half3 n = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(nm, hs_trilinear_repeat_aniso8_sampler, p, dx, dy), bump); g.n = n.xy / max(n.z, 0.25); return g;
}
half Patch(float2 p, float size) { float2 q = float2(p.x * 0.8 - p.y * 0.6, p.x * 0.6 + p.y * 0.8); return SAMPLE_TEXTURE2D(_WorldNoise, hs_linear_repeat_sampler, p / (size * 5)).r * 0.6 + SAMPLE_TEXTURE2D(_WorldNoise, hs_linear_repeat_sampler, q / (size * 3.17) + 0.37).r * 0.4; }

void HsSurface(HsInput i, inout SurfaceData s, inout float3 normalWS)
{
    // Flat ground is mapped from above, the walls of the cut and cliffs from the side.
    float3 a = abs(i.normalWS); float2 p = i.positionWS.xz; float3 t = float3(1, 0, 0), b = float3(0, 0, 1);
    if (a.y < 0.55) { if (a.x > a.z) { p = i.positionWS.zy; t = float3(0, 0, 1); } else p = i.positionWS.xy; b = float3(0, 1, 0); }
    float2 dx = ddx(i.positionWS.xz), dy = ddy(i.positionWS.xz); if (a.y < 0.55) { dx = float2(length(ddx(i.positionWS)), 0); dy = float2(0, length(ddy(i.positionWS))); }
    half n1 = Patch(p, 3.1), n2 = Patch(p + 31.7, 11.0); half4 w = half4(1, i.color.r, i.color.g, i.color.b);
    w.x = max(0.12, i.color.a) + saturate((n1 - 0.5) * 2.5) * 0.9; w.yzw *= 1.6; w.z += saturate((n2 - 0.52) * 2.2) * (1 - i.color.a) * 0.8; w = saturate(w);
    // Two sizes of the same sand, traded by noise, hide the repeat.
    float ks = 1 / _Metres.x; float2 pr = float2(p.x * 0.78 - p.y * 0.62, p.x * 0.62 + p.y * 0.78) * 0.37; half swap = smoothstep(0.42, 0.58, n1);
    Ground g = Tap(_Sand, _SandN, _SandM, p * ks, dx * ks, dy * ks, _Bump.x), g2 = Tap(_Sand, _SandN, _SandM, pr * ks, dx * ks * 0.37, dy * ks * 0.37, _Bump.x);
    g2.n = float2(g2.n.x * 0.78 + g2.n.y * 0.62, -g2.n.x * 0.62 + g2.n.y * 0.78); g.c = lerp(g.c, g2.c, swap); g.m = lerp(g.m, g2.m, swap); g.n = lerp(g.n, g2.n, swap);
    Ground L[4]; L[0] = g; L[1] = g; L[2] = g; L[3] = g; half4 h = 0; h.x = w.x + g.m.b * 0.35;
    [branch] if (w.y > 0.02) { float k = 1 / _Metres.y; L[1] = Tap(_Road, _RoadN, _RoadM, p * k, dx * k, dy * k, _Bump.y); h.y = w.y * 1.25 + L[1].m.b * 0.35; }
    [branch] if (w.z > 0.02) { float k = 1 / _Metres.z; L[2] = Tap(_Stone, _StoneN, _StoneM, p * k, dx * k, dy * k, _Bump.z); h.z = w.z * 1.1 + L[2].m.b * 0.75; }
    [branch] if (w.w > 0.02) { float k = 1 / _Metres.w; L[3] = Tap(_Burn, _BurnN, _BurnM, p * k, dx * k, dy * k, _Bump.w); L[3].c *= _TintFourth.rgb; h.w = w.w * 1.5 + L[3].m.b * 0.45; }
    h *= step(0.02, w); half top = max(max(h.x, h.y), max(h.z, h.w)) - 0.28; h = max(h - top, 0); h /= dot(h, 1);
    half3 c = 0; half4 m = 0; float2 n = 0; [unroll] for (int k = 0; k < 4; k++) { c += L[k].c * h[k]; m += L[k].m * h[k]; n += L[k].n * h[k]; }
    half4 macro = SAMPLE_TEXTURE2D(_WorldNoise, hs_linear_repeat_sampler, p / 23.0); c *= _Tint.rgb * (1 + _Macro * (macro.r + macro.g + n2 - 1.5));
    normalWS = i.normalWS + t * n.x + b * n.y; s.albedo = c; s.metallic = 0; s.smoothness = saturate(m.a * 0.75); s.occlusion = m.g;
}
