// The wave of the Zombies' Nuke, seen from inside its ball: whatever it has just reached flares up, and a wall of dust, light and thrown rain runs away from the player over the floor.
// A small ball around the eye carries the picture, so yard, rooms and stairs are all one draw; everything nearer than that ball (the gun) stays clean. NukeRing.cs moves it.
Shader "Hardscope/Fx/NukeRing"
{
    Properties { [NoScaleOffset] _WorldNoise("World noise", 2D) = "grey" {} _Dust("Dust", Color) = (0.50, 0.46, 0.41, 1) [HDR] _Hot("Light", Color) = (5, 3.1, 1.35, 1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "PreviewType"="Plane" }
        // Alpha is what is left of the picture behind, and more than 1 where the light passes: it brightens what is there instead of painting over it.
        Blend One SrcAlpha, Zero One ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Nuke.hlsl"
            TEXTURE2D(_WorldNoise);
            CBUFFER_START(UnityPerMaterial)
            half4 _Dust, _Hot; float4 _Centre, _Ring, _Air;
            CBUFFER_END
            // _Centre: xyz the middle, w the height of its floor. _Ring: metres from the middle, light, dust, seconds. _Air: thrown rain, haze left behind.
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 up : TEXCOORD1; };
            V Vert(float4 p : POSITION) { V o; o.ws = _WorldSpaceCameraPos + p.xyz; o.cs = TransformWorldToHClip(o.ws); o.up = max(EvaluateAmbientProbe(float3(0, 1, 0)), 0) + _MainLightColor.rgb * 0.15; return o; }
            half4 Noise(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_WorldNoise, hs_linear_repeat_sampler, uv, 0); }
            half4 Frag(V i) : SV_Target
            {
                float3 cam = _WorldSpaceCameraPos, way = normalize(i.ws - cam); float R = _Ring.x, t = _Ring.w; float eye = LinearEyeDepth(LoadSceneDepth(uint2(i.cs.xy)), _ZBufferParams), len = min(eye, 400) * length(i.ws - cam) / i.cs.w; float3 hit = cam + way * len;
                // what the wave has just reached (what it has yet to reach counts as 0 metres: far away the powers would overflow, and nothing times infinity is no number)
                half4 g = Noise(hit.xz * 0.09 + hit.y * 0.13), g2 = Noise(hit.xz * 0.47 + hit.yx * 0.31); float since = R - length(hit - _Centre.xyz) + (g.r - 0.5) * 2.2; half on = saturate(since * 3); since = max(since, 0);
                half light = _Ring.y * on * (exp2(-since / 0.45) + 0.12 * exp2(-since / 1.8)), dust = saturate(_Ring.z * on * exp2(-since / 2.2) * (0.15 + 0.75 * g2.g));
                // the wall itself, where the look goes through the skin of the ball before it meets anything
                float3 o = cam - _Centre.xyz; float b = dot(o, way), disc = b * b - dot(o, o) + R * R, s = -b + sqrt(max(disc, 0)); half veil = 0, shine = 0, rain = 0;
                if (disc > 0 && s > 0 && s < len)
                {
                    float3 p = cam + way * s, q = p - _Centre.xyz; float turn = atan2(q.x, q.z) * 0.1591549, h = p.y - _Centre.w; half4 w = Noise(float2(turn * 7, t * 0.35)), w2 = Noise(float2(turn * 26, h * 0.21 - t * 0.9));
                    half tall = 0.35 + 1.5 * w.r * w.r + 0.5 * w2.r, low = exp2(-max(h, 0) / tall), steep = min(1.6, 1 / max(0.35, abs(dot(way, q / max(R, 0.1))))), gap = saturate((len - s) * 1.5);
                    veil = saturate(_Ring.z * 1.25 * low * (0.25 + 1.1 * w2.g) * steep * gap); shine = _Ring.y * gap * (0.085 * exp2(-abs(h - 0.3) / 0.22) + 0.012 * exp2(-max(h, 0) / 1.1)) * (0.55 + 0.9 * w.g); half streak = Noise(float2(turn * 61, h * 0.055 - t * 0.7)).b; streak *= streak; streak *= streak; rain = _Air.x * streak * 2.2 * exp2(-max(h - 0.8, 0) / 2.2) * steep * gap;
                }
                half cover = 1 - (1 - veil) * (1 - dust); half3 c = (_Dust.rgb * i.up * 1.5 + _Hot.rgb * _Ring.y * 0.011) * cover + _Hot.rgb * (shine + light * 0.005) + (i.up * 1.3 + _Hot.rgb * _Ring.y * 0.008) * rain;
                return half4(c, (1 - cover) * (1 - 0.35 * saturate(rain)) * (1 + light));
            }
            ENDHLSL
        }
    }
}
