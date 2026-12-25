// What the two shaders of a sight share: WeaponDot draws the rear glass, WeaponWindow takes the tube away behind it.
// Both sit on one pane: a disc of radius 1 or a square of half size 1 in its own space, +Z along the sight, away from the eye.
#ifndef HS_WEAPON_DOT_INCLUDED
#define HS_WEAPON_DOT_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

/// 1 at the rim. A round glass has square 0; the higher it is, the tighter the corners of a square one.
float Rim(float2 d, float square) { return square > 2 ? pow(max(pow(abs(d.x), square) + pow(abs(d.y), square), 1e-6), 1 / square) : length(d); }
float3 Axis() { return normalize(TransformObjectToWorldDir(float3(0, 0, 1), true)); }
/// Within 14 degrees: near enough to look through. From the hip it is twice that.
bool Aligned(float3 a, float3 b) { return dot(a, b) > 0.97; }
/// Only in a camera for the gun alone (player, replay), which sees 4 m far. Where one camera draws gun and world, a window would cut the world as well.
bool Alone() { return _ProjectionParams.z < 10; }
bool Through(float3 ray, float3 axis) { return Aligned(ray, axis) && Alone(); }

/// The picture in the eyepiece of a scope: xy its middle, z its size, in radii of the glass, 0 = shut. A scope lets the light out through a hole no larger than a pupil, close behind it: from beside its axis that is a small bright spot in black glass, and it opens as the eye comes behind it.
/// It leans toward the middle of the view: as soon as the glass is in front of the target, the target is in the picture.
float3 Hole()
{
    if (!Alone()) return 0;
    float3 eye = TransformWorldToObject(GetCameraPositionWS()), view = TransformWorldToObjectDir(GetViewForwardDir(), false); float2 at = eye.xy - view.xy * (eye.z / max(view.z, 1e-4)); float off = length(at);
    float size = 1.5 * pow(saturate(1 - max(off - 0.35, 0) / 4.2), 2.2) * smoothstep(0.965, 0.985, dot(Axis(), GetViewForwardDir()));
    return float3(at / max(off, 1e-4) * min(off, 0.7 * saturate(1 - size)), size);
}
/// 0 in the picture, 1 in the black around it.
half Shut(float3 hole, float2 disc) { return smoothstep(hole.z - min(0.35, hole.z * 0.7) - 1e-4, hole.z, distance(disc, hole.xy)); }

struct A { float4 v : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; float2 disc : TEXCOORD1; half4 light : TEXCOORD2; nointerpolation float3 hole : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
V Vert(A i)
{
    V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
    o.ws = TransformObjectToWorld(i.v.xyz); o.p = TransformWorldToHClip(o.ws); o.disc = i.v.xy; o.light = 0; o.hole = Hole(); return o;
}
#endif
