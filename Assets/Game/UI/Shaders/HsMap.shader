// The minimap disc: the map picture turned under the player, reduced to calm greys; a 10 m grid where a map has no picture.
Shader "Hardscope/UI/Map"
{
    Properties { _MainTex ("", 2D) = "black" {} _MapTex ("Map", 2D) = "black" {} _View ("centre uv, half extent uv", Vector) = (0.5,0.5,0.2,0.2) _Rot ("cos sin", Vector) = (1,0,0,0) _World ("centre metres, half extent, has picture", Vector) = (0,0,25,0) }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "HsUi.cginc"
            sampler2D _MapTex; float4 _View, _Rot, _World;
            struct v2f { float4 pos : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(appdata_full i) { v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.uv = i.texcoord.xy * 2 - 1; o.c = i.color; return o; }
            float grid(float2 m, float step) { float2 g = abs(frac(m / step + 0.5) - 0.5) * step, w = fwidth(m); return max(saturate(1 - g.x / max(w.x, 1e-4)), saturate(1 - g.y / max(w.y, 1e-4))); }
            float4 frag(v2f i) : SV_Target
            {
                float l = length(i.uv); float disc = saturate((1 - l) / fwidth(l) + 0.5); float2 r = float2(i.uv.x * _Rot.x + i.uv.y * _Rot.y, -i.uv.x * _Rot.y + i.uv.y * _Rot.x); float3 ink = float3(0.006, 0.0075, 0.008);
                float3 col = ink; float a = 0.72;
                if (_World.w > 0.5)
                {
                    float2 uv = _View.xy + r * _View.zw; float4 t = tex2D(_MapTex, uv); float inside = all(uv > 0) * all(uv < 1); float g = dot(t.rgb, float3(0.3, 0.59, 0.11)); col = lerp(ink, lerp(ink, float3(0.36, 0.37, 0.36), saturate(g * 1.25)), inside * t.a); a = 0.86;
                }
                else { float2 m = _World.xy + r * _World.z; col = lerp(ink, float3(0.30, 0.31, 0.31), max(grid(m, 10) * 0.42, grid(m, 50) * 0.8)); }
                col *= 1 - 0.45 * smoothstep(0.55, 1, l); a *= disc * i.c.a; return float4(col * a, a);
            }
            ENDCG
        }
    }
}
