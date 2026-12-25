// The wind in the ruined house: quiet, then a gust every eight seconds or so, a little later from room to room. Curtains, snow and papers share it.
#ifndef DREAD_GUST
#define DREAD_GUST
float _HsStorm; // 0 = an ordinary night, 1 = the snow storm runs through the house (HouseWeather)
float DreadGust(float3 at, float t)
{
    float s = dot(at.xz, float2(0.13, 0.17)), g = 0.5 + 0.5 * sin(t * 0.41 + s) * sin(t * 0.73 + s * 1.7 + 1.3); g *= 0.8 + 0.2 * sin(t * 2.3 + s * 3);
    g = 0.12 + 0.88 * g; return lerp(g * (0.35 + 0.65 * g), 0.75 + 0.25 * g, _HsStorm);
}
#endif
