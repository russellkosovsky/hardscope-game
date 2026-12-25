// Where the birds and the helicopter are at a given time; the solid things and their lamps ask the same question.
#ifndef HL_PATHS_INCLUDED
#define HL_PATHS_INCLUDED
/// A loose flock circles north of the site, dips below the working floor and comes up again. slot.xyz = place in the flock, w = number.
float3 BirdAt(float4 s, float t) { float a = t * .16 + s.x * .012; return float3(46 * cos(a), -7 + 13 * sin(a * 2 + .6), 74 + 40 * sin(a)) + s.xyz * (1 + .35 * sin(t * .31 + s.w)) + float3(sin(t * .9 + s.w * 1.7), sin(t * 1.3 + s.w * 2.9) * .7, cos(t * .8 + s.w)) * .9; }
float3 Bird(float4 s, float t, out float3 f) { float3 p = BirdAt(s, t); f = normalize(BirdAt(s, t + .1) - p); return p; }
/// Once a minute a helicopter crosses the north, 480 m away, from left to right.
float3 Heli(float t, out float3 f) { float a = frac(t / 62 + .55) * 2 - 1; f = normalize(float3(1, -.03, -.12)); return float3(a * 980, 38 - 20 * a * a + sin(t * .4) * 2, 480 + 90 * a * a); }
#endif
