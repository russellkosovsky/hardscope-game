// The world's shade for the shadow map of the first-person gun (GunShade.cs): what stands between the sun and the gun is read from the map the main camera has drawn.
Shader "Hidden/Hardscope/GunShadow"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZTest Always ZWrite On ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            // Middle and half width of the box; its axes, y down the map and z toward the sun. In w: of Right 1 / size, of Up what to believe where the player is in their own way (metres to a wall right beside them, or far below zero), of Light half the depth. Then the eye and where it looks.
            float4 _GunBox, _GunBoxRight, _GunBoxUp, _GunBoxLight, _GunEye, _GunAhead;

            float4 Vert(uint id : SV_VertexID) : SV_POSITION { return GetFullScreenTriangleVertexPosition(id); }
            float Hash(float2 p) { return frac(52.9829189 * frac(dot(p, float2(0.06711056, 0.00583715)))); }

            // Metres from here toward the sun to what is in its way, far below zero when nothing is.
            float Toward(float3 ws, float2 pixel)
            {
                int cascade = (int)ComputeCascadeIndex(ws); if (cascade > 3) return -1000;
                float4x4 toMap = _MainLightWorldToShadow[cascade]; float3 at = mul(toMap, float4(ws, 1)).xyz;
                // The world's map is five times coarser. Without the scatter its texels show as steps, with it the filter of the lit shader makes a soft edge of them.
                float2 scatter = float2(Hash(pixel), Hash(pixel.yx + 37)) - 0.5;
                float there = LOAD_TEXTURE2D(_MainLightShadowmapTexture, clamp(at.xy * _MainLightShadowmapSize.zw + scatter * 1.5, 0, _MainLightShadowmapSize.zw - 1)).r;
                return (there - at.z) / dot(toMap[2].xyz, _GunBoxLight.xyz);
            }
            // The player's body stands in the world's map for its shadow on the ground, and holds a gun of its own exactly here: a pillar around and below the eye, and what it reaches ahead.
            bool Player(float3 ws)
            {
                float3 d = ws - _GunEye.xyz; float3 body = float3(d.x, d.y - clamp(d.y, -1.7, 0.05), d.z), arms = d - _GunAhead.xyz * clamp(dot(d, _GunAhead.xyz), 0, 1.1);
                return dot(body, body) < 0.5 * 0.5 || dot(arms, arms) < 0.4 * 0.4;
            }

            float Frag(float4 p : SV_POSITION) : SV_Depth
            {
                float2 xy = (p.xy * _GunBoxRight.w * 2 - 1) * _GunBox.w; float3 ws = _GunBox.xyz + xy.x * _GunBoxRight.xyz + xy.y * _GunBoxUp.xyz; float toward = Toward(ws, p.xy);
                // The body must not darken the gun. Where the map shows it, nothing stands behind it toward the sun; what stands before it, a wall right beside the player, the physics knows.
                if (Player(ws + toward * _GunBoxLight.xyz)) toward = _GunBoxUp.w;
                #if UNITY_REVERSED_Z
                return saturate(0.5 + 0.5 * toward / _GunBoxLight.w);
                #else
                return saturate(0.5 - 0.5 * toward / _GunBoxLight.w);
                #endif
            }
            ENDHLSL
        }
    }
}
