// The cloth of a Domination flag: where the wind has it (a 3D texture, see Tools/bots/flag.py) and what is sewn on it.
static const float2 Size = float2(1.5, 1); // metres
float3 Flown(float2 g) { return SAMPLE_TEXTURE3D_LOD(_Wind, sampler_Wind, float3((g.x * 30 + .5) / 31, (g.y * 20 + .5) / 21, _Phase + _Time.y * _Pace), 0).xyz; }
float3 HsMove(float3 p, half4 c) { return TransformObjectToWorld(Flown(TransformWorldToObject(p).xy / Size)); }
#if defined(HS_PASS_FORWARD) || defined(HS_PASS_NORMALS)
half Edge(half a) { return saturate((a - .5) / max(fwidth(a), .002) + .5); }
void HsSurface(HsInput i, inout SurfaceData s, inout float3 normalWS)
{
    float2 g = i.uv, m = g * Size; float side = dot(i.normalWS, TransformObjectToWorldDir(float3(0, 0, -1))) > 0 ? 1 : -1; // which face we see: letter and emblem read the right way round on both
    float3 across = Flown(g + float2(.034, 0)) - Flown(g - float2(.034, 0)), up = Flown(g + float2(0, .05)) - Flown(g - float2(0, .05)), n = TransformObjectToWorldNormal(-side * cross(across, up));
    float2 t = m * 420, f = fwidth(t); half thread = saturate(1.7 - 1.7 * max(f.x, f.y)); n = normalize(n) + thread * .22 * (normalize(TransformObjectToWorldDir(across)) * cos(t.x * PI) * sin(t.y * PI) + normalize(TransformObjectToWorldDir(up)) * sin(t.x * PI) * cos(t.y * PI)); normalWS = normalize(n);
    half3 old = SAMPLE_TEXTURE2D(_Sides, hs_linear_clamp_sampler, float2((m.x - .235) * side, m.y - .5) / .40 + .5).rgb; half letter = dot(SAMPLE_TEXTURE2D(_Letters, hs_trilinear_clamp_aniso8_sampler, float2((m.x - .965) * side, m.y - .5) / .82 + .5).rgb, _Letter.rgb), worn = SAMPLE_TEXTURE2D(_Sides, hs_linear_clamp_sampler, g).b;
    float level = g.y - _Fill - .012 * sin(m.x * 19); half fresh = _Fill > 0 ? saturate(.5 - level / max(fwidth(level), 1e-4)) : 0; // the new colour comes up from below, as far as the ring on the HUD
    half4 field = lerp(_Old, _New, fresh); half emblem = lerp(dot(old.rg, _SideOld.xy), dot(old.rg, _SideNew.xy), fresh); half3 c = field.rgb * (m.x < .47 ? .62 : 1);
    half on = Edge(letter), sign = Edge(emblem); c *= 1 - .38 * (1 - on) * smoothstep(.36, .47, letter) - .30 * (1 - sign) * smoothstep(.30, .46, emblem); c = lerp(c, _Ink.rgb, max(on, sign * .92));
    float2 b = min(m, Size - m); float hem = min(b.x < .5 && m.x > .5 ? b.x : 1, b.y); c *= hem < .034 ? .60 : 1; c *= 1 - .35 * thread * step(abs(hem - .029), .0022) * step(.35, frac((m.x + m.y) * 90)); if (m.x < .05) c = _Ink.rgb * (abs(m.x - .046) < .003 ? .25 : .55); // hem with its stitches, canvas tape along the pole
    if (_Fill > 0 && _Fill < 1) c = lerp(c, _Ink.rgb, saturate((.011 - abs(level)) * 200) * .8);
    s.albedo = c * (.74 + .52 * worn) * lerp(1, .78 + .40 * (.5 + .5 * sin(t.x * PI) * sin(t.y * PI)), thread); s.smoothness = .22; s.alpha = 1;
#ifdef HS_PASS_FORWARD
    Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS, false), true, false); s.emission = s.albedo * s.albedo * _Through * l.color * l.shadowAttenuation * saturate(-dot(normalWS, l.direction)); // the sun through the cloth
#endif
}
#endif
