void HsSurface(HsInput i, inout SurfaceData s, inout float3 normalWS)
{
    float2 uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; half4 c = SAMPLE_TEXTURE2D(_BaseMap, hs_trilinear_repeat_aniso8_sampler, uv) * _BaseColor, m = SAMPLE_TEXTURE2D(_MetallicGlossMap, hs_trilinear_repeat_aniso8_sampler, uv);
    half3 n = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, hs_trilinear_repeat_aniso8_sampler, uv), _BumpScale); float3 t = normalize(i.tangentWS.xyz + 1e-5), b = cross(i.normalWS, t) * i.tangentWS.w; normalWS = t * n.x + b * n.y + i.normalWS * n.z;
    s.albedo = c.rgb; s.metallic = m.r * _Metallic; s.occlusion = m.g; s.smoothness = m.a * _Smoothness;
#ifdef HS_PASS_FORWARD
    s.alpha = saturate(HsAlpha(i.uv)); clip(s.alpha - 0.02);
    Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS, false), true, false); s.emission = _Translucency * c.rgb * l.color * l.shadowAttenuation * saturate(-dot(i.normalWS, l.direction) * 0.8 + 0.2) * 0.35;
#endif
}
