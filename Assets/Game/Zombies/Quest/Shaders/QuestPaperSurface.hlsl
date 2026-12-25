#ifndef HS_QUEST_PAPER_INCLUDED
#define HS_QUEST_PAPER_INCLUDED
void HsSurface(HsInput i, inout SurfaceData s, inout float3 normalWS)
{
    half4 c = Picture(i.uv); half3 col = c.rgb;
    if (_Blend > 0.001)
    {
        // The other picture as oil paint: broad strokes, brown varnish. It comes through in patches, dark ones first.
        float2 stroke = (float2(Noise(i.uv * float2(60, 90)), Noise(i.uv * float2(90, 60) + 7)) - 0.5) * 0.012; half3 p = SAMPLE_TEXTURE2D(_PlaceMap, hs_trilinear_clamp_aniso8_sampler, i.uv + stroke).rgb; p = p / (p + 0.35) * 1.15; half g = dot(p, half3(0.3, 0.59, 0.11)); p = lerp(g.xxx * half3(1.05, 0.82, 0.55), p * half3(1.05, 0.92, 0.72), 0.65) * (0.92 + 0.16 * Noise(i.uv * float2(180, 40)));
        col = lerp(col, p, smoothstep(0, 1, saturate(_Blend * 2 - Noise(i.uv * 4))));
    }
    if (_Sepia > 0.001) { half g = dot(col, half3(0.3, 0.59, 0.11)); g = g / (g + 0.22) * 1.2; float2 e = abs(i.uv - 0.5) * 2; col = lerp(col, g * half3(0.95, 0.76, 0.52) * (1 - 0.45 * dot(e, e) * 0.5) + 0.03, _Sepia); }
    col *= _BaseColor.rgb; s.smoothness = _Smoothness; s.emission = col * (_Floor * 0.35 + _Shine);
    if (_Burn > 0.0001 && _Burn < 0.9999) { float w = Whole(i.uv); half edge = saturate(1 - w * 14), char = saturate(1 - w * 5); col *= 1 - char * 0.95; s.emission = s.emission * (1 - char) + half3(1, 0.32, 0.06) * edge * edge * (2.5 + 2 * Noise(i.uv * 20 + _Time.y * 3)); }
    s.albedo = col; s.metallic = 0;
#ifdef HS_PASS_FORWARD
    s.alpha = HsAlpha(i.uv); clip(s.alpha - 0.02);
#endif
}
#endif
