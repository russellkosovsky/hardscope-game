// Puts a corner of a car, a bird or the helicopter where it belongs now. Included by Far.hlsl for Moving.shader.
#include "Paths.hlsl"
void Move(FarIn i, inout FarV o)
{
    float kind = i.m.w; float3 v = i.p.xyz, at, f; if (kind < .5)
    {
        float3 car; float brake; at = Drive(i.slot, i.who.xy, car, brake); float2 h = Heading(i.slot.z); f = float3(h.x, 0, h.y); if (car.x > .78 - i.slot.w * .05) v = 0; if (car.y > .85) { v.y *= 1.35; v.z *= 1.08; }
        if (i.c.a > .5) o.c.rgb = car.y > .85 ? half3(.5, .5, .5) : car.z < .16 ? half3(.62, .36, .02) : car.z < .42 ? half3(.50, .51, .52) : car.z < .66 ? half3(.03, .032, .036) : car.z < .8 ? half3(.18, .19, .2) : car.z < .9 ? half3(.30, .02, .015) : half3(.03, .07, .17);
    }
    else if (kind < 1.5) { at = Bird(i.slot, _Time.y, f); float flap = sin(_Time.y * (10 + frac(i.slot.w * .37) * 3) + i.slot.w * 2.4) * smoothstep(-.3, .5, sin(_Time.y * .7 + i.slot.w)); v.y += abs(v.x) * (flap * .75 + .12); }
    else { at = Heli(_Time.y, f); if (kind > 2.5) { float s, c; sincos(_Time.y * 31, s, c); v.xz = float2(c * v.x + s * v.z, c * v.z - s * v.x); } }
    float3 r = normalize(cross(float3(0, 1, 0), f)), u = cross(f, r); o.ws = at + r * v.x + u * v.y + f * v.z; o.n = normalize(r * i.n.x + u * i.n.y + f * i.n.z);
}
