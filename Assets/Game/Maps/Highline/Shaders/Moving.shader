// Everything solid that moves far away on HIGHLINE: cars on their rounds, a flock of birds, a helicopter. Placed by the vertex shader from the clock alone.
//   UV0.w = 0 car (vertex in the car's own space, UV2 = slot, UV3 = who), 1 bird (vertex x = along the wing, UV2 = place in the flock, number), 2 helicopter, 3 its rotor. Colour = paint, A = 1 painted by chance.
Shader "Hardscope/Highline/Moving"
{
    Properties { [NoScaleOffset] _WorldNoise("World noise", 2D) = "grey" {} [NoScaleOffset] _SkyMap("Sky", Cube) = "black" {} }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma exclude_renderers gles3 glcore
    #define FAR_MOVING
    #include "Far.hlsl"
    CBUFFER_START(UnityPerMaterial)
    half _Unused;
    CBUFFER_END
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+21" } Cull Off
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(FarV i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.n) * (front ? 1 : -1), view = normalize(i.ws - _WorldSpaceCameraPos); half3 c = i.c.rgb * Daylight(n, i.ws.y - STREET_Y) * (i.m.w < .5 ? 1.5 : 1) + Sky(reflect(view, n), 3) * (i.m.w < .5 ? .10 + .3 * pow(1 - saturate(-dot(view, n)), 4) : .02); return half4(ClampExposed(Air(c, i.ws, view) * GetPreExposureMultiplier()), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthFrag
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment NormalFrag
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
