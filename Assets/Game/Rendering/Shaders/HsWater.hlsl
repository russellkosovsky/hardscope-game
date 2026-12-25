// Rain rings on standing water. Returns a world xz slope.
#ifndef HS_WATER_INCLUDED
#define HS_WATER_INCLUDED
float2 HsHash2(float2 p) { float3 a = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); a += dot(a, a.yzx + 33.33); return frac((a.xx + a.yz) * a.zy); }
float2 HsRipple(float2 xz, float time)
{
    float2 sum = 0;
    for (int k = 0; k < 2; k++)
    {
        float2 p = xz * (k ? 5.3 : 3.1) + k * 7.7, c = floor(p), h = HsHash2(c + k * 19.0); float t = frac(time * (1.1 + 0.5 * h.x) + h.y); float2 seed = HsHash2(c + floor(time * (1.1 + 0.5 * h.x) + h.y) * 3.7);
        float2 d = p - c - (0.25 + 0.5 * seed); float r = length(d) + 1e-4, w = r - t * 0.45; sum += d / r * sin(w * 60) * exp(-w * w * 260) * (1 - t) * (1 - t) * smoothstep(0.5, 0.35, r);
    }
    return sum;
}
// Can rain fall on this point? RainWeather photographs the map's heights once from above; anything well below that surface has a roof over it. Only ask while _HsRain.x is above 0, otherwise there is no picture.
TEXTURE2D(_HsRoof); float4 _HsRoofRect, _HsRoofHeight; // rect = min xz, 1/size xz; height = top, range
bool HsOpenSky(float3 p)
{
    float2 u = (p.xz - _HsRoofRect.xy) * _HsRoofRect.zw; if (any(u < 0) || any(u > 1)) return true;
    uint w, h; _HsRoof.GetDimensions(w, h); return p.y > _HsRoofHeight.x - LOAD_TEXTURE2D_LOD(_HsRoof, uint2(u * float2(w - 1, h - 1)), 0).r * _HsRoofHeight.y - 0.4;
}
#endif
