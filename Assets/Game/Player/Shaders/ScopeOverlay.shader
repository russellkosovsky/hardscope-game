// Everything in a scope that is not the world. Drawn from equations, so it is sharp at any resolution. Units: screen heights from the centre.
Shader "Hardscope/ScopeOverlay"
{
    Properties { [PerRendererData] _MainTex ("Unused", 2D) = "white" {} _Open ("Eye box, 0 shut 1 open", Float) = 1 _Eye ("Eye offset", Vector) = (0,0,0,0) _Style ("Reticle 0 mil-dot, 1 fine cross, 2 heavy", Float) = 0 _Fine ("High zoom", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial) float _Open, _Style, _Fine; float4 _Eye; CBUFFER_END
            V vert (A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.c = i.c; o.uv = i.uv; return o; }

            static const float R = 0.462;
            // Coverage of a shape from its signed distance, one pixel soft.
            float ink(float d, float px) { return saturate(0.5 - d / px); }
            float box(float2 p, float2 h) { float2 d = abs(p) - h; return max(d.x, d.y); }

            float reticle(float2 p, float px)
            {
                float2 a = abs(p); float thin = max(px * 0.62, _Style > 1.5 ? 0.00085 : _Style > 0.5 ? 0.00045 : 0.0006); float k = 0;
                float post = _Style > 1.5 ? 0.0058 : _Style > 0.5 ? 0.0026 : 0.0042; float from = _Style > 0.5 && _Style < 1.5 ? 0.3 : 0.2; float gap = _Style > 1.5 ? 0.012 : 0;
                k = max(k, ink(min(box(a - float2((R + gap) * 0.5, 0), float2((R - gap) * 0.5, thin)), box(a - float2(0, (R + gap) * 0.5), float2(thin, (R - gap) * 0.5))), px));
                // Heavy posts outside, tapered where they meet the fine cross.
                float2 q = float2(max(a.x, a.y), min(a.x, a.y)); if (!(_Style > 0.5 && p.y > 0 && a.y > a.x)) k = max(k, ink(max(q.y - post * saturate((q.x - from) / 0.012 + 0.25), from - q.x), px));
                float every = 0.036; float n = round(q.x / every);
                if (n >= 1 && n * every < from - 0.01)
                {
                    float2 c = float2(q.x - n * every, q.y);
                    if (_Style < 0.5) k = max(k, ink(length(c * float2(0.8, 1)) - 0.0031, px));
                    else k = max(k, ink(box(c, float2(thin, fmod(n, 2) < 0.5 ? 0.0085 : 0.0048)), px));
                }
                if (_Style > 1.5) k = max(k, ink(length(p) - max(0.0022, px), px));
                return k;
            }

            half4 frag (V i) : SV_Target
            {
                // Pixels are square whatever the canvas size, so the derivatives give the aspect ratio.
                float2 p = (i.uv - 0.5) * float2(abs(ddy(i.uv.y)) / max(abs(ddx(i.uv.x)), 1e-9), 1); float px = length(float2(ddx(p.x), ddy(p.y))) * 0.7071; float r = length(p);
                // Glass: clear in the middle, falling off toward the rim, with the eye-box shadow sliding across it.
                float shade = pow(saturate(r / R), 5) * 0.55; float2 e = p - _Eye.xy; float reach = lerp(0.02, 0.56, _Open);
                shade = max(shade, smoothstep(reach - 0.17, reach, length(e)));
                float cross = reticle(p, px); float3 color = 0; float alpha = max(shade, cross * 0.96);
                // A breath of coating colour just inside the rim.
                float coat = smoothstep(R - 0.05, R - 0.006, r) * (1 - shade); color += float3(0.03, 0.045, 0.06) * coat; alpha = max(alpha, coat * 0.3);
                // The tube: near black, with a thin worn edge that catches a little light from above.
                float inside = saturate(0.5 - (r - R) / max(px, 0.0012)); float ring = r - R; float2 n = p / max(r, 1e-4);
                float edge = exp(-pow((ring - 0.0045) / 0.0026, 2)); float lip = exp(-pow((ring - 0.021) / 0.007, 2)); float sky = 0.35 + 0.65 * saturate(n.y * 0.5 + 0.5);
                float3 tube = float3(0.0035, 0.0037, 0.004) + float3(0.05, 0.053, 0.058) * edge * sky + float3(0.011, 0.012, 0.013) * lip * sky; tube *= 1 - 0.7 * smoothstep(0.03, 0.2, ring);
                float3 rgb = lerp(tube, color, inside); float a = lerp(1, alpha, inside);
                return half4(rgb, a * i.c.a);
            }
            ENDHLSL
        }
    }
}
