void HsSurface(HsInput i, inout SurfaceData s, inout float3 normalWS)
{
    // The wind has bent it: which way it faces now comes from the surface itself.
    half4 c = SAMPLE_TEXTURE2D(_BaseMap, hs_trilinear_repeat_aniso8_sampler, i.uv) * _BaseColor; float3 n = normalize(cross(ddy(i.positionWS), ddx(i.positionWS)) + 1e-9); if (dot(n, GetWorldSpaceNormalizeViewDir(i.positionWS)) < 0) n = -n; normalWS = normalize(lerp(dot(normalWS, n) < 0 ? -normalWS : normalWS, n, 0.8));
    s.albedo = c.rgb; s.metallic = 0; s.occlusion = 1; s.smoothness = _Smoothness;
#ifdef HS_PASS_FORWARD
    s.alpha = saturate(HsAlpha(i.uv)); clip(s.alpha - 0.02);
    Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS, false), true, false); s.emission = _Translucency * c.rgb * l.color * l.shadowAttenuation * saturate(-dot(normalWS, l.direction) * 0.8 + 0.2) * 0.4;
#endif
}
