// Everything beyond the terminal of DRYDOCK: town, port, bridge and hills on the far shore. Walls, windows and trees are drawn by numbers, so they stay sharp through a scope and cost one draw call and no picture. Its own simple light: sun and sky, no shadow maps, no lamps.
//   UV0 = metres along and up the face, then width and height of the whole face. Colour R = what it is (Look in DrydockFar.cs), G = seed, B = share of lit windows, bands or trees, A = tone.
Shader "Hardscope/Drydock/Far"
{
    Properties { [NoScaleOffset] _WorldNoise("World noise", 2D) = "grey" {} [NoScaleOffset] _SkyMap("Sky", Cube) = "black" {} _Reach("Metres until the air has taken two thirds", Float) = 3000 }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma exclude_renderers gles3 glcore
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
    TEXTURE2D(_WorldNoise); TEXTURECUBE(_SkyMap); SAMPLER(hs_trilinear_repeat_sampler);
    CBUFFER_START(UnityPerMaterial)
    float _Reach;
    CBUFFER_END
    struct In { float4 p : POSITION; float3 n : NORMAL; float4 m : TEXCOORD0; half4 c : COLOR; };
    struct V2F { float4 cs : SV_POSITION; float4 m : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; nointerpolation half4 c : COLOR; };
    V2F Vert(In i) { V2F o; o.ws = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.m = i.m; o.c = i.c; o.cs = TransformWorldToHClip(o.ws); return o; }
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+20" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float Hash(float3 p) { p = frac(p * float3(.1031, .1030, .0973)); p += dot(p, p.yzx + 33.33); return frac((p.x + p.y) * p.z); }
            /// 1 between a and b, edges as soft as one pixel (w)
            float Box(float x, float a, float b, float w) { w = max(w, 1e-4); return saturate((x - a) / w + .5) * saturate((b - x) / w + .5); }
            half3 Noise(float2 p) { return SAMPLE_TEXTURE2D(_WorldNoise, hs_trilinear_repeat_sampler, p).rgb; }
            /// The sky box, turned and lit like the one overhead (BuildDrydock: SkyTurn 175, exposure 0.72).
            half3 Sky(float3 d, half lod) { const float s = .08716, c = -.99619; return SAMPLE_TEXTURECUBE_LOD(_SkyMap, hs_trilinear_repeat_sampler, float3(c * d.x + s * d.z, abs(d.y), -s * d.x + c * d.z), lod).rgb * 1.65; }
            half3 Paint(float seed, half tone)
            {
                half3 a[8] = { half3(.62, .60, .55), half3(.55, .43, .28), half3(.33, .17, .13), half3(.46, .46, .45), half3(.60, .52, .40), half3(.24, .29, .33), half3(.66, .64, .60), half3(.34, .22, .16) }; return a[(uint)seed % 8] * lerp(.45, .85, tone);
            }
            half4 Frag(V2F i) : SV_Target
            {
                int kind = round(i.c.r * 255); float seed = floor(i.c.g * 255 + .5); half share = i.c.b, tone = i.c.a; float3 n = normalize(i.n), view = normalize(i.ws - _WorldSpaceCameraPos); float2 m = i.m.xy, px = fwidth(m); float w = max(px.x, px.y);
                half3 big = Noise(m / 47 + seed * .137), run = Noise(float2(m.x / 9 + seed * .31, m.y / 150)); half3 c = Paint(seed, tone); half win = 0, glow = 0; float2 cell = 0, r0 = 0, r1 = 1;
                if (kind == 0) { cell = float2(3.4, 2.9); r0 = float2(.18, .28); r1 = float2(.82, .84); }
                else if (kind == 1) { cell = float2(2.7, 3.7); r0 = float2(.05, .30); r1 = float2(.95, .92); c = lerp(half3(.16, .18, .20), half3(.52, .50, .46), tone); }
                else if (kind == 2) { cell = float2(3.1, 3.6); r0 = float2(.32, .26); r1 = float2(.68, .74); }
                else if (kind == 11) { cell = float2(2.6, 2.8); r0 = float2(.30, .30); r1 = float2(.70, .76); }
                if (cell.x > 0) // windows: sharp when near, their average when they get smaller than a pixel
                {
                    float2 count = max(1, round(i.m.zw / cell)); cell = i.m.zw / count; float2 q = m / cell, id = floor(q), f = q - id, d = fwidth(q); float far = saturate(max(d.x, d.y) * 2.2 - .6); win = lerp(Box(f.x, r0.x, r1.x, d.x) * Box(f.y, r0.y, r1.y, d.y), (r1.x - r0.x) * (r1.y - r0.y), far);
                    if (id.y > count.y - .5 || id.x < 0 || id.x > count.x - .5) win = 0; float h = Hash(float3(id, seed + round(n.x * 3) * 7)); glow = win * (h < share); if (kind == 0 && frac(seed * .37) < .6) { half rail = Box(f.y, .0, .30, d.y) * Box(f.x, .08, .92, d.x) * (1 - far); c = lerp(c, c * .55 + .1, rail); } c *= 1 - .25 * Box(f.y, .94, 1, d.y) * (1 - far);
                }
                half wet = 0;
                if (kind == 3) { float rib = frac(m.x / 1.1); c *= .86 + .14 * lerp(step(.5, rib), .5, saturate(px.x * 1.6)); c = lerp(c, half3(.20, .10, .06), smoothstep(.55, .8, run.g) * .5); c *= 1 - .6 * Box(m.y, 0, 4.6, w) * Box(frac(m.x / 11), .3, .72, px.x / 11); c = lerp(c, half3(.55, .50, .40), Box(m.y, i.m.w - 1.5, i.m.w - .7, w) * step(.5, frac(seed * .29))); }
                else if (kind == 4) { half3 t = tone < .3 ? half3(.30, .12, .075) : tone < .6 ? half3(.13, .12, .115) : half3(.36, .35, .33); c = t * (.72 + .5 * big.r) * (.9 + .1 * lerp(step(.5, frac(m.y / .9)), .5, saturate(px.y * 1.8))); }
                else if (kind == 5) { half3 t[6] = { half3(.10, .17, .27), half3(.24, .13, .10), half3(.42, .41, .39), half3(.55, .33, .06), half3(.10, .22, .17), half3(.62, .60, .57) }; c = t[(uint)seed % 6] * lerp(.6, 1.1, tone) * (.8 + .3 * run.r); }
                else if (kind == 6) { c = half3(.46, .44, .41) * lerp(.6, 1.1, tone) * (.72 + .45 * run.r); c *= 1 - .18 * Box(frac(m.y / 6), 0, .06, px.y / 6); float top = (i.m.w - m.y) / max(4, i.m.w * .055); if (share > .1 && top < 5) c = lerp(half3(.62, .60, .56), half3(.52, .07, .035), step(1, fmod(top, 2)) < .5) * (.7 + .4 * run.g); c *= lerp(1, .45, saturate(1 - (i.m.w - m.y) / 5) * share); }
                else if (kind == 7) { c = half3(.60, .585, .55) * lerp(.7, 1.05, tone); c *= 1 - .22 * Box(frac(m.y / 2.4), 0, .07, px.y / 2.4) * (1 - saturate(px.y - .4)); c = lerp(c, half3(.26, .13, .07), smoothstep(.50, .78, run.g) * (.35 + .5 * tone)); }
                else if (kind == 9) { c = m.y < 2.4 ? half3(.30, .06, .04) : lerp(half3(.035, .045, .06), half3(.05, .10, .17), tone); c = lerp(c, half3(.25, .12, .06), smoothstep(.62, .82, run.g) * .6); }
                else if (kind == 10) { float2 q = m / float2(12.4, 2.6), id = floor(q); float h = Hash(float3(id, seed)); half3 t[6] = { half3(.028, .06, .13), half3(.40, .10, .03), half3(.03, .10, .06), half3(.45, .44, .41), half3(.17, .18, .19), half3(.19, .045, .03) }; c = t[(uint)(h * 5.99)] * (.75 + .3 * run.r); c *= lerp(1, .35, 1 - Box(frac(q.x), .012, .988, px.x / 12.4) * Box(frac(q.y), .05, .95, px.y / 2.6)); }
                else if (kind == 8)
                {
                    float3 q = i.ws / 210; half3 a = Noise(q.xz), b = Noise(q.xz * 5.3 + .4), e = Noise(float2(q.x + q.z, q.y * 2) * 31); half wood = saturate((a.r * .7 + b.r * .5 + share * .8 - .95) * 7), rock = saturate((.80 - n.y) * 5 + (b.g - .5) * 1.4); half3 field = lerp(half3(.115, .105, .05), half3(.17, .135, .07), saturate(a.g * 1.6 - .3)) * (.8 + .4 * b.b);
                    c = lerp(lerp(field, half3(.17, .16, .15) * (.6 + .7 * e.g), rock), half3(.026, .036, .022) * (.5 + 1.1 * e.r), wood); n = normalize(n + float3(b.r - .5, 0, b.g - .5) * .8 + (e - .5) * wood * 1.1); wet = -1;
                }
                if (wet == 0) c *= (.74 + .44 * big.r) * (kind == 5 || kind == 10 ? 1 : .80 + .34 * run.b);
                half open = wet < 0 ? 1 : lerp(.55, 1, saturate(i.ws.y / 26)); half3 light = EvaluateAmbientProbe(n) * open + _MainLightColor.rgb * saturate(dot(n, _MainLightPosition.xyz)) * smoothstep(-4, wet < 0 ? 1 : 14, i.ws.y);
                half3 pane = Sky(reflect(view, n), 2) * (.12 + .7 * pow(1 - saturate(-dot(view, n)), 4)) + .012; c = lerp(c * light, pane, win * .92) + glow * half3(1, .60, .28) * 1.6;
                // the air takes the colour of the sky behind the thing; the mist on the water comes from the fog of the look
                float d = distance(i.ws, _WorldSpaceCameraPos); return half4(lerp(Sky(normalize(float3(view.x, max(.05, view.y), view.z)), 4) * .7, c, exp(-pow(d / _Reach, 1.5))), 1);
            }
            ENDHLSL
        }
        Pass { Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(V2F i) : SV_Target { return i.cs.z; }
            ENDHLSL }
        Pass { Name "DepthNormals" Tags { "LightMode"="DepthNormals" } HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(V2F i) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.n)), 0); }
            ENDHLSL }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
