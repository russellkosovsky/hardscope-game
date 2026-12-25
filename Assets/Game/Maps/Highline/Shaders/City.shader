// The city below HIGHLINE: facades, roofs and streets drawn by numbers, so they are sharp through a scope and no two towers are alike. Its own simple light: no shadow maps, no lamps, no reflections of the screen.
//   UV0 = metres along and up the face, then width and height of the whole face. Colour R = what it is (0 offices in bands, 1 flats, 2 towers with fins, 3 old brick, +8 with a lit crown; 4 roof, 5 painted thing, 6 lit glass, 7 fan, 12 street), G = seed, B = share of lit windows, or: 1 = helipad (4), louvres (5), A = tone.
Shader "Hardscope/Highline/City"
{
    Properties { [NoScaleOffset] _WorldNoise("World noise", 2D) = "grey" {} [NoScaleOffset] _SkyMap("Sky", Cube) = "black" {} _Glow("Window light", Range(0,6)) = 4.2 }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma exclude_renderers gles3 glcore
    #include "Far.hlsl"
    CBUFFER_START(UnityPerMaterial)
    half _Glow;
    CBUFFER_END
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
            half3 Facade(FarV i, float3 n, float3 view, float up)
            {
                int kind = round(i.c.r * 255); bool crown = kind >= 8; if (crown) kind -= 8; float seed = floor(i.c.g * 255 + .5), share = i.c.b, tone = i.c.a, side = round(n.x * 2 + n.z + 3) * 7; bool office = kind == 0 || kind == 2;
                float2 cell = kind == 0 ? float2(3.0, 3.6) : kind == 1 ? float2(3.3, 3.0) : kind == 2 ? float2(2.3, 3.9) : float2(2.7, 3.5); cell.x *= .88 + .3 * frac(seed * .37); float2 count = max(1, round(i.m.zw / cell)); cell = i.m.zw / count;
                float2 q = i.m.xy / cell, id = floor(q), f = q - id, px = fwidth(q); float blur = max(px.x, px.y), far = saturate(blur * 2.2 - .7), near = saturate(1.7 - blur * 9); bool shop = id.y < 1, plant = id.y > count.y - 1.5 && frac(seed * .61) < .55;
                float4 r = shop ? float4(.05, .95, .08, .8) : kind == 0 ? float4(.03, .97, .31, .94) : kind == 1 ? float4(.2, .8, .28, .86) : kind == 2 ? float4(.23, .77, .05, .95) : float4(.27, .73, .22, .8);
                float win = lerp(Box(f.x, r.x, r.y, px.x) * Box(f.y, r.z, r.w, px.y), (r.y - r.x) * (r.w - r.z), far); if (kind != 2) win *= 1 - .75 * Box(f.x, .488, .512, px.x) * (1 - far); if (plant) win *= .12;
                // which windows are lit: offices by tenant and floor, homes one by one
                float2 h = Hash2(float3(id, seed + side)), g = Hash2(float3(id.y, seed, 3)); float zone = Hash(float3(floor(id.x / (3 + floor(g.y * 5))), id.y, seed + side + .5)), warm = office ? .34 : kind == 1 ? .48 : .6;
                float on = office ? zone < share && h.y > .07 : h.x < share; if (g.x < (office ? .26 : .12)) on = 0; if (office && g.x > .96) on = 1; if (shop) on = h.x < .75; float t = office ? zone / max(share, .01) : h.y;
                half3 lamp = t < warm ? half3(1, .62, .30) : t < .80 ? half3(1, .84, .62) : half3(.76, .89, 1); float power = .45 + .85 * frac(h.x * 17.3); if (shop) { lamp = lerp(half3(1, .7, .42), half3(.75, .9, 1), h.y); power = 1.3; }
                if (!office && !shop && frac(h.y * 31.7) < .09) { float k = _Time.y * 4 + h.x * 90, a = floor(k); lamp = half3(.26, .48, 1); power = .3 + .9 * lerp(Hash(float3(a, id)), Hash(float3(a + 1, id)), smoothstep(0, 1, k - a)); }
                half3 inside = .55;
                UNITY_BRANCH if (near > 0 && on > 0) // look into the room
                {
                    float wide = office ? 4 : 1; float3 d = float3(dot(view, normalize(cross(n, float3(0, 1, 0)))), view.y, max(1e-3, -dot(view, n))), room = float3(cell.x * wide, cell.y, office ? 8 : 4.6), o = float3(frac(q.x / wide) * room.x, f.y * cell.y, 0); d.xy += abs(d.xy) < 1e-3 ? 1e-3 : 0;
                    float3 z = ((d > 0 ? room : 0) - o) / d; float e = min(z.x, min(z.y, z.z)); float3 p = o + d * e; bool flat = e == z.y; half s = flat ? (d.y > 0 ? .8 + (office ? 2.4 * Box(frac(p.z / 2.4), .3, .55, .06) * Box(frac(p.x / 1.5), .1, .9, .06) : 1.6 * saturate(1 - length(p.xz - room.xz * .5) * 2.5)) : .2) : e == z.z ? .66 : .5;
                    if (!flat && p.y < .7 + .7 * Hash(float3(floor(p.x / .9 + p.z / 1.3), id)) * (office ? .5 : 1.6)) s *= .3; s *= 1.2 / (1 + p.z * .13); float hang = frac(h.x * 7.7) < .38 ? frac(h.y * 5.1) * .85 : 0; if (f.y > lerp(r.w, r.z, hang)) s = .42 * (.78 + .22 * step(.5, frac(f.y * cell.y * 8)));
                    float2 b = float2((f.x - .3 - .4 * h.y) * cell.x, f.y * cell.y - .1); if (frac(h.x * 53.1) < .08 && (length((b - float2(0, 1.62)) / float2(.11, .14)) < 1 || abs(b.x) < .23 - .05 * step(b.y, .85) && b.y < 1.46)) s *= .1; inside = lerp(.55, s, near);
                }
                half3 lit = lerp(on * lamp * power * inside, share * .4 * lerp(half3(1, .88, .72), half3(1, .7, .42), warm), far) * _Glow;
                // dark panes mirror the sky, each a little different
                float3 pane = normalize(n + (float3(h, frac(h.x * 9)) - .5) * .05 * (1 - far)), m = reflect(view, pane); half fresnel = (office ? .20 : .08) + .8 * pow(1 - saturate(-dot(view, pane)), 5); half3 glass = Sky(m, 2.5) * fresnel * lerp(.45, 1, saturate(up / 70)) + half3(.006, .009, .013);
                half3 dirt = Noise(float2(i.m.x / 40 + seed * .13, i.m.y / 90)).rgb, run = Noise(float2(i.m.x / 7 + seed * .31, i.m.y / 170)).rgb;
                half3 wall = kind == 0 ? lerp(half3(.05, .062, .08), half3(.20, .225, .25), tone) : kind == 1 ? lerp(half3(.15, .12, .095), half3(.33, .32, .30), tone) : kind == 2 ? lerp(half3(.10, .084, .07), half3(.29, .275, .25), tone) : lerp(half3(.17, .08, .055), half3(.22, .155, .11), tone);
                wall *= (.72 + .36 * dirt.r + .34 * (run.g - .5)) * (1 - .4 * Box(f.y, 0, .035, px.y) * (1 - far)); if (plant) wall *= .75 + .25 * step(.5, frac(i.m.y * 2.2)) * (1 - far) + .12 * far;
                if (kind == 1 && !shop && Hash(float3(id.x, seed, 9)) < .4) { float rail = Box(f.y, .02, .32, px.y) * Box(f.x, .06, .94, px.x) * (1 - far); win *= 1 - rail * .8; wall = lerp(wall, wall * (f.y < .09 ? 1.35 : .62 + .3 * step(.5, frac(f.x * 11))), rail); } // balconies
                half3 c = lerp(wall * Daylight(n, up), glass + lit, win); if (crown) c += (frac(seed * .43) < .5 ? half3(.55, .8, 1) : half3(1, .55, .25)) * Box(i.m.w - i.m.y, .5, 1.6, fwidth(i.m.y)) * 1.5; return c;
            }
            half3 Roof(FarV i, float3 view, float up)
            {
                float2 m = i.m.xy, px = fwidth(m); float w = max(px.x, px.y), fine = saturate(1.5 - w * 2); half3 a = Noise(m / 31 + i.c.g * 3).rgb, b = Noise(m / 7.3 + i.c.g).rgb; half t = i.c.a; half3 c = t < .4 ? half3(.125, .12, .115) : t < .7 ? half3(.20, .205, .205) : half3(.05, .05, .054);
                float2 lane = floor(float2(m.x / 1.05, m.y / 7.5)); c *= .74 + .5 * a.r + .22 * (b.g - .5) + (Hash(float3(lane, 5)) - .5) * .22 * fine; c *= 1 - .3 * fine * Box(frac(m.x / 1.05), 0, .05, w); if (Hash(float3(floor(m / 3.7), i.c.g * 9)) > .93) c *= .68; float2 e = min(m, i.m.zw - m); c *= .66 + .34 * saturate(min(e.x, e.y) / 1.7 + (b.r - .5) * .8);
                if (i.c.b > .9) { float2 p = m - i.m.zw * .5; float d = length(p); c = lerp(c, half3(.055, .085, .072) * (.7 + .6 * b.r), saturate((9.2 - d) / w + .5)); float ink = Box(d, 8.2, 8.7, w) + Box(abs(p.x), 1.5, 2.3, w) * saturate((3 - abs(p.y)) / w + .5) + Box(p.y, -.4, .4, w) * saturate((1.6 - abs(p.x)) / w + .5); c = lerp(c, half3(.44, .42, .35) * (.6 + .6 * b.g), saturate(ink) * .85); }
                half pool = smoothstep(.60, .70, a.g * .62 + b.r * .38) * step(t, .7); float3 n = normalize(float3((b.g - .5) * .03, 1, (b.r - .5) * .03)); return lerp(c * Daylight(float3(0, 1, 0), up), c * .5 * Daylight(float3(0, 1, 0), up) + Sky(reflect(view, n), 1) * (.05 + .95 * pow(1 - saturate(-dot(view, n)), 5)), pool);
            }
            half3 Street(float3 ws, float3 view)
            {
                const float2 B = float2(88, 108); float2 g = float2(ws.x, ws.z + 54), s = (frac(g / B + .5) - .5) * B, r = abs(s), px = fwidth(ws.xz); float w = max(px.x, px.y), in2 = min(r.x, r.y), fine = saturate(1.6 - w * 1.5); half3 a = Noise(ws.xz / 37).rgb, b = Noise(ws.xz / 6.1).rgb; bool road = in2 < 7;
                half3 c = road ? half3(.052, .053, .057) * (.6 + .5 * a.r + .4 * b.g) : in2 < 10.5 ? half3(.15, .146, .14) * (.7 + .4 * a.r) * (1 - .25 * fine * step(.92, frac(ws.x / 1.5)) - .25 * fine * step(.92, frac(ws.z / 1.5))) : lerp(half3(.035, .06, .025) * (.6 + .9 * b.r), half3(.13, .115, .095), Box(abs(frac((ws.x + ws.z) / 44) - .5) * 44, -1, 1.6, w) + Box(abs(frac((ws.x - ws.z) / 44) - .5) * 44, -1, 1.6, w));
                c = lerp(c, .3, Box(in2, 6.95, 7.2, w) * .8 * step(7, max(r.x, r.y)));
                float white = 0, yellow = 0; if (r.x < 7 && r.y > 12) { yellow = Box(r.x, .1, .28, w); white = Box(r.x, 3.4, 3.56, w) * step(frac(g.y / 6), .5) + Box(r.y, 12.1, 12.7, w) * step(s.x * s.y, 0) * step(.3, r.x); } else if (r.y < 7 && r.x > 12) { yellow = Box(r.y, .1, .28, w); white = Box(r.y, 3.4, 3.56, w) * step(frac(g.x / 6), .5) + Box(r.x, 12.1, 12.7, w) * step(0, s.x * s.y) * step(.3, r.y); }
                if (r.x < 6.6) white += Box(r.y, 7.9, 11.2, w) * Box(frac(ws.x / 1.2), .1, .6, w / 1.2); if (r.y < 6.6) white += Box(r.x, 7.9, 11.2, w) * Box(frac(ws.z / 1.2), .1, .6, w / 1.2); half wear = .45 + .5 * saturate(b.r * 1.6 - .2); c = lerp(c, half3(.55, .55, .52), saturate(white) * wear); c = lerp(c, half3(.5, .33, .06), saturate(yellow) * wear);
                // lamps on both kerbs, shop windows along the walls, a wet film that mirrors the open strip of sky
                float2 u = float2(r.x - 8.2, (frac(g.y / 27) - .5) * 27), v = float2((frac(g.x / 22) - .5) * 22, r.y - 8.2); float du = dot(u, u), dv = dot(v, v); half lamp = 1.5 * (exp(-du / 26) + exp(-dv / 26)) + .7 * (exp(-du / 170) + exp(-dv / 170));
                float lot = Hash(float3(floor(g / 9.5), 2)); half shop = exp(-max(0, 10.6 - in2) / 2.2) * step(.3, lot) * step(7, in2) * step(in2, 10.6); half3 light = half3(1, .54, .21) * lamp * 1.5 + lerp(half3(1, .7, .4), half3(.7, .88, 1), frac(lot * 7)) * shop * 2.2 + EvaluateAmbientProbe(float3(0, 1, 0)) * .5;
                return c * light + (road ? .035 + .03 * a.g : .01) * Sky(float3(-view.x, 1, -view.z), 4);
            }
            half4 Frag(FarV i) : SV_Target
            {
                float3 n = normalize(i.n), view = normalize(i.ws - _WorldSpaceCameraPos); float up = i.ws.y - STREET_Y; int kind = round(i.c.r * 255); half3 c;
                if (kind == 12) c = Street(i.ws, view); else if (kind < 4 || kind >= 8) c = Facade(i, n, view, up); else if (kind == 4) c = Roof(i, view, up);
                else
                {
                    float t = i.c.a * 8, w = fwidth(i.m.y); half3 b = Noise(i.m.xy / 5 + i.c.g).rgb; half3 p = t < 1 ? half3(.25, .262, .27) : t < 2 ? half3(.36, .36, .345) : t < 3 ? half3(.11, .115, .12) : t < 4 ? half3(.24, .12, .065) : t < 5 ? half3(.13, .2, .17) : t < 6 ? half3(.19, .188, .18) : t < 7 ? half3(.27, .17, .10) : half3(.055, .095, .032);
                    p *= .72 + .5 * b.r; if (i.c.b > .5 && n.y < .5) p *= lerp(.45 + .75 * step(.4, frac(i.m.y * 4)), .85, saturate(w * 6)); if (t >= 7) p *= .5 + 1.1 * Noise(i.m.xy / 1.7).g;
                    c = p * Daylight(n, up); if (t < 1) c += Sky(reflect(view, n), 4) * .10;
                    if (kind == 6) { float2 k = i.m.xy / float2(1.1, 1.3), fk = frac(k); float bar = Box(fk.x, .06, .94, fwidth(k.x)) * Box(fk.y, .06, .94, fwidth(k.y)); c = lerp(half3(.05, .05, .055), half3(1, .74, .46) * (.35 + .5 * Hash(float3(floor(k), i.c.g * 99))), bar) * _Glow * .7; }
                    if (kind == 7) { float d = length(i.m.xy), an = atan2(i.m.y, i.m.x) + _Time.y * (i.c.g > .4 ? 7 : 0); c = d > .92 ? half3(.34, .35, .36) * Daylight(n, up) : d < .2 ? .06 : lerp(.012, .075, step(.5, frac(an * .7958 - d * .5))) * EvaluateAmbientProbe(n) * 3; }
                }
                return half4(ClampExposed(Air(c, i.ws, view) * GetPreExposureMultiplier()), 1);
            }
            ENDHLSL
        }
        Pass { Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthFrag
            ENDHLSL }
        Pass { Name "DepthNormals" Tags { "LightMode"="DepthNormals" } HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment NormalFrag
            ENDHLSL }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
