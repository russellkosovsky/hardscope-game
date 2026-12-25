void HsSurface(HsInput i, inout SurfaceData s, inout float3 normalWS)
{
    float2 d = Push(i.color); float3 along = float3(d.y, 0, -d.x), p = i.positionWS; float k = _Wind * (1 - i.color.r) * (dot(i.normalWS.xz, d) < 0 ? -1 : 1), e = .12;
    float a = (Wave(p + along * e, d, i.color.g) - Wave(p - along * e, d, i.color.g)) / (2 * e), b = (Wave(p + float3(0, e, 0), d, i.color.g) - Wave(p - float3(0, e, 0), d, i.color.g)) / (2 * e); normalWS = normalize(i.normalWS - (along * a + float3(0, b, 0)) * k);
    half4 c = SAMPLE_TEXTURE2D(_BaseMap, hs_trilinear_repeat_aniso8_sampler, i.uv * _BaseMap_ST.xy) * _BaseColor; half3 n = SAMPLE_TEXTURE2D(_WorldNoise, hs_linear_repeat_sampler, i.uv * .7 + i.color.g).rgb; s.albedo = c.rgb * (.84 + .3 * n.g); s.smoothness = _Smoothness; s.alpha = c.a * smoothstep(.36, .5, i.color.a + (n.b - .5) * .55 * step(i.color.a, .995));
#ifdef HS_PASS_FORWARD
    Light l = GetMainLight(TransformWorldToShadowCoord(p, false), true, false); s.emission = _Through.rgb * l.color * l.shadowAttenuation * saturate(-dot(normalWS, l.direction));
#endif
}
