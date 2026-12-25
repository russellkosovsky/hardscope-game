// What a surface looks like from half a metre: scratches, pores, fibres, threads. One small texture for everything (T_Grain, made by Tools/look/grain.py), one slice per kind.
// Full strength up to 1.5 m, gone at 3 m: nothing changes in the distance, and no pixel further away reads the texture.
// A shader takes part with #define HS_GRAIN, the texture _GrainMap and three numbers in its material buffer:
//   _Grain          0 none, 1 metal, 2 stone and plaster, 3 wood with fibres along U, 4 cloth, 5 wood with fibres along V
//   _GrainTile      above 0: repeats per unit of the mesh's own UVs. Below 0: repeats per metre, laid on along the axes of the world like _MAPPING_PLANAR
//   _GrainStrength  1 = as drawn
// Which material gets what: the table in Editor/CloseGrain.cs. Never by hand.
#ifdef HS_GRAIN
TEXTURE2D_ARRAY(_GrainMap);
float _HsGrainOff; // 1 = none, for comparing and measuring (GrainSpots.cs)
static half hsDirt = 0; // how much of another material lies on top here (WorldLit's second one: sand, dirt, moss): over wood and cloth that shows no fibres

void HsGrain(HsInput i, inout SurfaceData s, inout float3 normalWS)
{
    float3 dx = ddx(i.positionWS), dy = ddy(i.positionWS); float2 ux = ddx(i.uv), uy = ddy(i.uv);
    float away = distance(_WorldSpaceCameraPos, i.positionWS) * 1.85 / abs(UNITY_MATRIX_P._m11); // through a sight things are as near as they look
    half k = saturate(2 - away / 1.5) * _GrainStrength;
    UNITY_BRANCH if (_Grain > 0.5 && k > 0.01 && _HsGrainOff < 0.5)
    {
        float2 p, px, py; float3 t, b;
        if (_GrainTile > 0) { p = i.uv; px = ux; py = uy; t = normalize(i.tangentWS.xyz + 1e-5); b = cross(i.normalWS, t) * i.tangentWS.w; }
        else
        {
            float3 a = abs(i.normalWS), g = sign(i.normalWS), w = i.positionWS; b = float3(0, 1, 0);
            if (a.y >= max(a.x, a.z)) { p = float2(w.x, w.z * g.y); px = float2(dx.x, dx.z * g.y); py = float2(dy.x, dy.z * g.y); t = float3(1, 0, 0); b = float3(0, 0, g.y); }
            else if (a.x >= a.z) { p = float2(-w.z * g.x, w.y); px = float2(-dx.z * g.x, dx.y); py = float2(-dy.z * g.x, dy.y); t = float3(0, 0, -g.x); }
            else { p = float2(w.x * g.z, w.y); px = float2(dx.x * g.z, dx.y); py = float2(dy.x * g.z, dy.y); t = float3(g.z, 0, 0); }
        }
        float slice = _Grain - 1; if (slice > 1.5 && hsDirt > 0.5) slice = 1; if (slice > 3.5) { slice = 2; p = p.yx; px = px.yx; py = py.yx; float3 o = t; t = b; b = o; }
        // The mip level by hand: a plain read inside a branch is not allowed, and one with gradients was 0.1 ms dearer. A slanted view may be a little sharper than its longer side allows.
        float n = abs(_GrainTile), u = dot(px, px), v = dot(py, py), lod = 10 + log2(n) + 0.5 * log2(max(max(u, v) * 0.4, min(u, v)) + 1e-12); // 10 = 1024 texels
        half4 g = (SAMPLE_TEXTURE2D_ARRAY_LOD(_GrainMap, hs_trilinear_repeat_aniso8_sampler, p * n, slice, lod) * 255 - 128) / 127 * k;
        normalWS += (t * g.x + b * g.y) * saturate(1.25 - s.smoothness); // a glaze or a film of water fills the pores
        s.albedo *= 1 + g.z; s.smoothness = saturate(s.smoothness + g.w);
    }
}
#endif
