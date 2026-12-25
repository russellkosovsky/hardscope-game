half4 Mask(float2 p) { return SAMPLE_TEXTURE2D(_Masks, ASMP, p); }
// How ready the paint is to come off here, 0-1. Two scales so flakes sit inside larger bare fields.
half Loose(float2 p) { return Mask(p / 3.1).r * 0.62 + Mask(p.yx / 1.07 + 0.31).r * 0.38; }
float2 Hash2(float2 p) { float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }

void HsSurface(HsInput i, inout SurfaceData s, inout float3 normalWS)
{
    // Metres along the wall and up it; ceilings use the ground plane.
    float3 n = i.normalWS; bool flat_ = abs(n.y) > 0.7; float3 t = flat_ ? float3(1, 0, 0) : normalize(float3(n.z, 0, -n.x) + float3(1e-5, 0, 0)), b = flat_ ? float3(0, 0, 1) : float3(0, 1, 0);
    float2 p = float2(dot(i.positionWS, t) + _Seed + floor(dot(n, float3(3.1, 0, 5.7)) * 2) * 3.7, flat_ ? i.positionWS.z : i.positionWS.y); float h = i.positionWS.y - _FloorY, down = _Height - h;
    half4 wide = Mask(p / 11.0), run = Mask(float2(p.x / 2.3, p.y / 9.0));
    half fromTop = flat_ ? 0 : saturate(1 - down / 2.6), fromFloor = flat_ ? 0 : exp(-max(h, 0) * 1.9);
    half leak = saturate(run.b * (0.35 + fromTop * 0.9) * saturate(wide.a * 2.6 - 0.75) * 1.8) * _Leaks; half damp = saturate(fromFloor * (0.5 + wide.a) + leak * 0.7);

    // Bare layer
    float2 su = p / _SubMeters; half3 sub = SAMPLE_TEXTURE2D(_SubMap, ASMP, su).rgb * _SubTint.rgb; half4 smas = SAMPLE_TEXTURE2D(_SubMas, ASMP, su); half3 sn = UnpackNormalScale(SAMPLE_TEXTURE2D(_SubBump, ASMP, su), 1.1);
    // Paint
    float2 pu = p / _PaintMeters; half3 pd = SAMPLE_TEXTURE2D(_PaintMap, ASMP, pu).rgb; half3 pn = UnpackNormalScale(SAMPLE_TEXTURE2D(_PaintBump, ASMP, pu), 0.7);
    half dado = flat_ || _DadoTop <= 0 ? 0 : 1 - smoothstep(-0.004, 0.004, h - _DadoTop); half band = flat_ || _DadoTop <= 0 ? 0 : 1 - smoothstep(0.016, 0.022, abs(h - _DadoTop - 0.02));
    half3 paint = lerp(_Upper.rgb, _Lower.rgb, dado); paint = lerp(paint, _Line.rgb, band); paint *= saturate(dot(pd, 0.333) * 1.55 + 0.22) * (0.86 + 0.28 * wide.a);
    half cracks = Mask(p / 2.2 + 0.13).g;

    half want = _Peel * (0.55 + 0.9 * wide.a) + _Rise * fromFloor + leak * 0.22; half level = 1 - want; const float e = 0.004;
    half l0 = Loose(p), lx = Loose(p + float2(e, 0)), ly = Loose(p + float2(0, e)); float w = max(fwidth(l0) * 0.9, 0.012);
    half bare = smoothstep(level - w, level + w, l0); half lip = saturate(1 - abs(l0 - level) / 0.05); float2 edge = float2(lx - l0, ly - l0) / e * lip * 0.055;
    half gap = smoothstep(level - 0.01, level + 0.05, l0) * (1 - smoothstep(level + 0.05, level + 0.12, l0)); // the shadow just under the paint's edge

    half3 albedo = lerp(paint, sub, bare); half smooth_ = lerp(lerp(0.30, 0.56, dado) * (0.75 + 0.5 * wide.a), smas.a * 0.7, bare); half ao = lerp(1, smas.g, bare) * (1 - 0.45 * gap); half2 slope = lerp(pn.xy / max(pn.z, 0.3), sn.xy / max(sn.z, 0.3), bare) - edge;
    albedo *= 1 - cracks * 0.6 * (1 - bare); slope *= 1 + cracks;

#ifdef _TILES
    if (!flat_ && h < _TileTop)
    {
        float2 g = float2(p.x, h) / _TileSize, c = floor(g), f = frac(g) - 0.5; float2 r = Hash2(c + 17), r2 = Hash2(c * 1.7 + 91); float2 aa = fwidth(g); float d = 0.5 - max(abs(f.x), abs(f.y)); half grout = 1 - smoothstep(0.012 - aa.x * 0.5, 0.022 + aa.y * 0.8, d);
        half lost = step(1 - _TileLost * (0.25 + 2.2 * saturate(wide.a * 1.8 - 0.5) + fromFloor * 0.6), r.x); half chip = step(0.86, r2.y) * step(0.62, Mask(p / 0.9).r) * step(d, 0.16);
        half3 tile = _TileColor.rgb * (0.86 + 0.16 * r.y) * lerp(1, half3(0.93, 0.88, 0.74), r2.x * r2.x * 0.7); half craze = Mask(p / 0.55).g * step(0.6, r2.x); tile *= 1 - craze * 0.35;
        half round_ = smoothstep(0.10, 0.02, d); float2 tilt = (r - 0.5) * 0.035 + float2(abs(f.x) > abs(f.y) ? sign(f.x) : 0, abs(f.x) > abs(f.y) ? 0 : sign(f.y)) * round_ * 0.28;
        half gone = saturate(lost + chip); half3 bed = sub * 0.8; half3 col = lerp(tile, half3(0.30, 0.28, 0.24), grout); albedo = lerp(col, bed, gone); smooth_ = lerp(lerp(0.88 - 0.22 * wide.a, 0.2, grout), 0.15, gone); slope = lerp(lerp(tilt, 0, grout), sn.xy + pn.xy, gone); ao = lerp(1 - 0.35 * grout, 0.75, gone); bare = gone;
    }
    half cap = flat_ ? 0 : smoothstep(0.0, 0.004, h - _TileTop) * (1 - smoothstep(0.046, 0.05, h - _TileTop)); albedo = lerp(albedo, half3(0.06, 0.075, 0.07), cap); smooth_ = lerp(smooth_, 0.8, cap);
#endif
    // Water, dirt and hands
    half dirt = saturate((fromFloor * 0.85 + 0.30 * saturate(wide.a * 1.6 - 0.5) + 0.35 * Mask(p / 5.3).a * saturate(1 - abs(h - 1.1))) * (0.5 + 0.8 * l0)) * _Grime;
    albedo *= lerp(1, half3(0.42, 0.33, 0.22), saturate(leak * 0.85)); albedo *= lerp(1, half3(0.30, 0.27, 0.22), dirt * 0.8); smooth_ = lerp(smooth_, lerp(smooth_, 0.62, 0.5), leak) * (1 - 0.45 * dirt); ao *= 1 - 0.25 * fromFloor;
    s.albedo = albedo; s.metallic = 0; s.smoothness = saturate(smooth_); s.occlusion = ao * i.color.a; normalWS = i.normalWS + t * slope.x + b * slope.y;
}
