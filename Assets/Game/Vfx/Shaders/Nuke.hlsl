// What the three shaders of the bomb share (NukeBlast.cs moves them). Metres of the simulation, Tools/vfx/nuke.
#ifndef HS_NUKE_INCLUDED
#define HS_NUKE_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
SAMPLER(hs_linear_clamp_sampler); SAMPLER(hs_linear_repeat_sampler);

/// What glows at this brightness temperature (1 = the young fireball): Wien's law, so white, yellow, orange and deep red follow by themselves.
float3 Burn(float t) { t = max(t, 0.05); return exp2(float3(11.2, 13.0, 15.2) - float3(4.9, 7.07, 9.7) / t); }
/// Light on a body that knows how much arrives from the right, left, above and front. l: where the light comes from as the picture sees it (right, up, towards the eye). Light from behind only shines through the thin edges.
half Arrives(half right, half left, half above, half front, half cover, half3 l) { half3 w = l * l; return (l.x > 0 ? right : left) * w.x + above * (l.y > 0 ? w.y : 0) + (l.z > 0 ? front : (1 - cover) * 0.9 + 0.05) * w.z; }
struct Around { half3 up, down, haze; };
/// The sky above, the ground below and the air near the horizon in this direction, from the map's own ambient light.
Around Surroundings(float3 away) { Around a; a.up = max(EvaluateAmbientProbe(float3(0, 1, 0)), 0); a.down = max(EvaluateAmbientProbe(float3(0, -1, 0)), 0); a.haze = max(EvaluateAmbientProbe(normalize(float3(away.x, 0.12, away.z))), 0); return a; }
#endif
