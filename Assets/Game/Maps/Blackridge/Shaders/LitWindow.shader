// A window of the asylum at night with somebody's light behind it, seen from outside: a room drawn by numbers with a lamp that lights it, curtains or a blind, and old dirty glass that glows by itself.
//   One quad per whole pane; broken panes have none, there the real room shows. The back is not drawn: from inside the panes stay dark.
//   UV0 = metres from the lower corner (left for whoever looks in), then 0..1 across the pane. UV1 = kind, own number, number of the pane, how often the lamp stutters.
//   UV2 = width and height of the window, height of its sill over the floor, depth of the room (kinds 4 and 5: how bright). UV3 = the lamp in the same metres (z into the room), how far it swings.
//   Kinds: 0 bare, 1 curtains, 2 blind, 3 a thin cloth with somebody standing behind it, 4 only the glow of the glass (the real room is behind it), 5 the same with curtains, 6 the gallery of the theatre with its audience.
//   _Life = seconds since the lamp caught (ZmPowerGrid). Whoever stands there is gone after the second flicker.
Shader "Hardscope/Blackridge/LitWindow"
{
    Properties { [HDR] _EmissionColor("Light", Color) = (2,1.3,0.7,1) [NoScaleOffset] _Noise("World noise", 2D) = "grey" {} [HideInInspector] _Life("Seconds since it came on", Float) = 1000 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+1" } Blend One OneMinusSrcAlpha, Zero OneMinusSrcAlpha ZWrite Off Cull Back
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma exclude_renderers gles3 glcore
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _EmissionColor; float _Life;
            CBUFFER_END
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 at : TEXCOORD0; float4 who : TEXCOORD1; float4 room : TEXCOORD2; float4 lamp : TEXCOORD3; };
            struct V { float4 cs : SV_POSITION; float4 at : TEXCOORD0; nointerpolation float4 who : TEXCOORD1; nointerpolation float4 room : TEXCOORD2; nointerpolation float4 lamp : TEXCOORD3; float3 ws : TEXCOORD4; nointerpolation float3 n : TEXCOORD5; };
            V Vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.at = i.at; o.who = i.who; o.room = i.room; o.lamp = i.lamp; return o; }

            float Rand(float x) { return frac(sin(x * 91.17 + 3.1) * 4373.13); }
            float In(float x, float a, float b, float w) { return smoothstep(a - w, a + w, x) * (1 - smoothstep(b - w, b + w, x)); }
            /// Somebody who only stands there, in a gown, arms hanging. p = metres from between the feet.
            half Figure(float2 p, float tall, float w)
            {
                p.x += .03 * sin(tall * 40); p.y *= 1.72 / tall; float x = abs(p.x); float half_ = p.y > 1.42 ? lerp(.23, .055, saturate((p.y - 1.42) / .07)) : p.y > 1.1 ? .235 : lerp(.27, .225, saturate(p.y / 1.1)); half body = (1 - smoothstep(half_ - w, half_ + w, x)) * (1 - smoothstep(1.50 - w, 1.52 + w, p.y));
                body *= 1 - .55 * In(x, .165, .178, .006) * In(p.y, .72, 1.28, .02); return max(body, 1 - smoothstep(1 - w * 8, 1 + w * 8, length((p - float2(.012, 1.60)) / float2(.098, .135))));
            }
            half4 Frag(V i) : SV_Target
            {
                int kind = round(i.who.x); float seed = i.who.y, t = _Time.y, soft = max(fwidth(i.at.x), .004); float2 size = i.room.xy, q = i.at.xy; float3 view = normalize(i.ws - _WorldSpaceCameraPos), side = cross(i.n, float3(0, 1, 0));
                // z runs into the room
                float3 d = float3(dot(view, side), view.y, max(-dot(view, i.n), 2e-3)); d.xy += abs(d.xy) < 1e-4 ? 1e-4 : 0; float3 o = float3(q, 0), lamp = i.lamp.xyz; lamp.xz += i.lamp.w * float2(sin(t * 1.9 + seed * 40), .35 * sin(t * 2.6 + seed * 9));
                bool gallery = kind == 6; float gone = gallery ? 1.75 : 1.5 + seed; half there = _Life < gone, lit = 1; if (kind == 3 || gallery) lit = _Life > gone - .06 && _Life < gone + .1 || _Life > gone + .24 && _Life < gone + .31 ? .05 : 1;
                if (i.who.w > 0) { float k = floor(t * 13 + seed * 50), long_ = floor(t * .55 + seed * 7); lit *= Rand(long_) < i.who.w && Rand(k) < .55 ? .22 : 1; }
                half4 grain = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(q.x * .55 + seed * 3.7, q.y * .31 + seed)), run = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(q.x * 1.9 + seed, q.y * .07));

                bool open_ = kind == 4 || kind == 5; half3 c = 0;
                // the room, where nobody could see the real one
                UNITY_BRANCH if (!open_)
                {
                float3 lo = float3(-.9 - 1.8 * Rand(seed), -i.room.z, 0), hi = float3(size.x + .9 + 1.8 * Rand(seed + .3), (gallery ? 4.4 : 3.55) - i.room.z, i.room.w); if (gallery) { lo.x = -4; hi.x = size.x + 4; }
                float3 far = ((d > 0 ? hi : lo) - o) / d; float e = min(far.x, min(far.y, far.z)); float3 p = o + d * e, n = e == far.y ? float3(0, -sign(d.y), 0) : e == far.z ? float3(0, 0, -1) : float3(-sign(d.x), 0, 0); float up = p.y - lo.y; float2 flat_ = e == far.x ? p.zy : p.xy;
                half3 paint = n.y > .5 ? half3(.17, .13, .10) : n.y < -.5 ? half3(.50, .48, .42) : up < 1.35 ? half3(.155, .19, .135) : half3(.58, .54, .43); half2 old = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, (n.y != 0 ? p.xz : flat_) * .23 + seed, 1).rg; paint *= .45 + .95 * old.r; if (n.y == 0) { paint *= 1 - .7 * In(up, 1.33, 1.41, .012); paint = lerp(paint, .30, smoothstep(.60, .72, old.g)); }
                if (n.z < -.5 && !gallery) { float door = lo.x + (hi.x - lo.x) * (.25 + .5 * Rand(seed + .7)); paint = lerp(paint, .012, In(p.x, door - .5, door + .5, .02) * step(up, 2.1)); }
                if (gallery && n.y == 0) paint = lerp(paint, half3(.13, .09, .06), step(.86, frac(flat_.x * .42 + .3)));
                float3 to = lamp - p; float r2 = dot(to, to); c = paint * (.16 + 3.4 * saturate(dot(n, to) / sqrt(r2) * .85 + .15) / (.5 + r2) * (1 + .35 * i.room.w));
                // the lamp itself, and the haze round it
                float along = dot(lamp - o, d), off = length(o + d * along - lamp); if (along > 0 && along < e + .1) c += (1 - smoothstep(.05, .05 + soft + along * .004, off)) * 5 + .30 / (1 + 90 * off * off);
                if (gallery) { half row = 0; for (int k = 0; k < 5; k++) { float z = .22 + .35 * Rand(k + seed), x = (k - 1.4) * .47 + .2 * Rand(k * 3.1 + seed); float2 s = (o + d * (z / d.z)).xy - float2(x, lo.y + .72); /* the upper step */ row = max(row, Figure(s, 1.62 + .2 * Rand(k + 5.3), .012)); } c = lerp(c, .004, row * there); }
                }

                // what hangs in the window glows through: light falls on it from behind
                half fall = saturate(1.15 - .45 * length(q - lamp.xy)) + .22, cloth = 0; half3 hang = 0; float fold = sin(q.x * 47 + 5 * grain.r + seed * 9) * .5 + .5;
                if (kind == 1 || kind == 5) { float w = size.x * (.17 + .13 * Rand(seed + .1)) * (1 - .35 * smoothstep(size.y, 0, q.y)), w2 = size.x * (.12 + .2 * Rand(seed + .6)); cloth = max(1 - smoothstep(w - .02, w + .02, q.x + .025 * sin(q.y * 7)), smoothstep(size.x - w2 - .02, size.x - w2 + .02, q.x + .02 * sin(q.y * 6 + 2))); hang = half3(.62, .33, .20) * (.45 + .75 * fold); }
                if (kind == 2) { float hem = size.y * (.30 + .42 * Rand(seed + .2)) + .035 * (q.x - .5 * size.x); cloth = smoothstep(hem - soft, hem + soft, q.y); hang = half3(.80, .66, .46) * (.82 + .3 * grain.g) * (1 - .55 * In(q.y - hem, .015, .05, .004)); }
                if (kind == 3) { cloth = .93; hang = half3(.86, .72, .52) * (.68 + .34 * fold) * (.85 + .3 * grain.b); half who = Figure(q - float2(size.x * (.42 + .2 * seed), -i.room.z + .02), 1.70, .035); hang *= 1 - .93 * who * there; }
                c = lerp(c, hang * fall, cloth);

                // the glass: forty years of dirt that scatters the lamp, thickest in the corners of each pane
                float2 edge = min(i.at.zw, 1 - i.at.zw); half dirt = saturate(.16 + .5 * i.who.z * i.who.z + .5 * exp(-min(edge.x, edge.y) * 9) + .75 * (grain.r - .42) + .5 * (run.g - .5)); half toward = saturate(dot(d, normalize(lamp - o))); half3 veil = (.20 + .55 * pow(toward, 10) + 1.1 * pow(toward, 90)) * fall * half3(1, .93, .82);
                half cover = open_ ? max(cloth * .9, .20 + .55 * dirt) : 1; c = open_ ? lerp(veil * (.5 + 1.1 * dirt), hang * fall, cloth * .9) * i.room.w : lerp(c * (1 - .35 * dirt), veil, dirt * .62);
                half on = saturate(dot(_EmissionColor.rgb, 1) * 2); cover *= on; return half4(MixVolumetricFog(c * _EmissionColor.rgb * (lit * GetPreExposureMultiplier()), cover, 1, true, i.cs), cover);
            }
            ENDHLSL
        }
    }
}
