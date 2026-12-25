void HsSurface(HsInput i, inout SurfaceData s, inout float3 normalWS)
{
    float2 uv = i.uv / _Metres; half3 c = SAMPLE_TEXTURE2D(_BaseMap, hs_trilinear_repeat_aniso8_sampler, uv).rgb * _BaseColor.rgb; half3 n = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, hs_trilinear_repeat_aniso8_sampler, uv), _BumpScale);
    float3 t = normalize(i.tangentWS.xyz + 1e-5), b = cross(i.normalWS, t) * i.tangentWS.w; normalWS = i.normalWS + t * n.x + b * n.y;
    half4 a = SAMPLE_TEXTURE2D(_WorldNoise, hs_linear_repeat_sampler, i.uv / 3.7), e = SAMPLE_TEXTURE2D(_WorldNoise, hs_linear_repeat_sampler, i.uv * float2(0.9, 0.16) + 0.4);
    half dirt = saturate((1 - i.color.r) * 1.3 + (a.r - 0.45) * 0.9 + (e.g - 0.55) * 0.7); c = lerp(c, _Dirt.rgb, dirt * 0.6); c *= 0.86 + 0.28 * a.b;
    s.albedo = c; s.smoothness = 0.12; s.occlusion = i.color.a;
    // The sun on the far side, and some of the bright sky and ground there, shine through the weave. The bake gets more of it (_Lights) than the cloth shows (_Through): as bright as it would have to be to light faces, the cloth would read as a lampshade.
    // Inside = towards the object's origin; not every curtain has its front face outside.
    float3 centre = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23); half side = dot(i.normalWS, i.positionWS - centre);
#ifdef HS_PASS_META
    half inner = 1; half3 through = _Lights.rgb, sun = _SunLight.rgb * saturate(dot(i.normalWS * (side < 0 ? -1 : 1), _SunDir.xyz)); // no main light while baking
#else
    half inner = saturate(0.5 - side * 2); half3 through = _Through.rgb, sun = _MainLightColor.rgb * saturate(dot(-i.normalWS, _MainLightPosition.xyz));
#endif
    s.emission = through * (sun * i.color.g + _Around.rgb) * inner * (1 - dirt * 0.6) * (0.75 + 0.5 * a.g);
}
