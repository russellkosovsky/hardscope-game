// The shock wave itself, a ball that grows from the explosion until the eye is inside it: a thin bright rim against the sky, veils of mist in the damp layers behind it, and dust that jumps off everything it has just passed.
Shader "Hardscope/Fx/NukeShock"
{
    Properties { [NoScaleOffset] _WorldNoise("World noise", 2D) = "grey" {} _Dust("Dust", Color) = (0.55, 0.48, 0.40, 1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "PreviewType"="Plane" }
        Blend One OneMinusSrcAlpha, Zero OneMinusSrcAlpha ZWrite Off Cull Back
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include "Nuke.hlsl"
            TEXTURE2D(_WorldNoise);
            CBUFFER_START(UnityPerMaterial)
            half4 _Dust; float4 _Foot, _Away, _Wave; half4 _Glow; float4 _SunFrom; half4 _SunTint;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float3 ws : TEXCOORD1; half3 up : TEXCOORD2; half3 haze : TEXCOORD3; };
            V Vert(float4 p : POSITION) { V o; o.n = p.xyz; o.ws = _Foot.xyz + p.xyz * _Wave.x; o.cs = TransformWorldToHClip(o.ws); Around a = Surroundings(_Away.xyz); o.up = a.up; o.haze = a.haze; return o; }
            half4 Frag(V i) : SV_Target
            {
                float3 n = normalize(i.n), to = i.ws - _WorldSpaceCameraPos; float eye = i.cs.w; half face = saturate(-dot(n, normalize(to))), rim = saturate(1 - face / 0.13); float turn = atan2(n.x, n.z), R = _Wave.x;
                half4 w = SAMPLE_TEXTURE2D_LOD(_WorldNoise, hs_linear_repeat_sampler, float2(turn * 3, n.y * R / 160 + 0.3), 0), w2 = SAMPLE_TEXTURE2D_LOD(_WorldNoise, hs_linear_repeat_sampler, float2(turn * 11 + 0.4, n.y * R / 40), 0);
                // mist: the air behind the wave is thin and cold for a moment, where it is damp it turns white
                float h = n.y * R + (w.g - 0.5) * 22; half band = exp2(-pow((h - 118) / 9, 2)) + 0.85 * exp2(-pow((h - 176) / 13, 2)) + 0.7 * exp2(-pow((h - 246) / 8, 2)); half mist = saturate(_Wave.y * band * min(0.16 / max(face, 0.05), 1.6) * (0.35 + 1.1 * w2.r)); 
                half edge = _Wave.z * rim * rim * (0.6 + 0.4 * w.r);
                // what stands inside the ball and close behind its skin has just been hit
                float raw = LoadSceneDepth(uint2(i.cs.xy)), far = LinearEyeDepth(raw, _ZBufferParams); float3 hit = _WorldSpaceCameraPos + to * (far / eye); float since = R - length(hit - _Foot.xyz); half dust = far < 850 && since > 0 ? _Wave.w * exp2(-since / 5) * saturate(since * 1.5) * (0.35 + 0.9 * w2.g) : 0; dust = saturate(dust);
                half cover = 1 - (1 - mist) * (1 - edge * 0.35) * (1 - dust); clip(cover - 0.003); half3 white = i.up * 0.9 + _SunTint.rgb * 0.22 + _Glow.rgb * 0.35, c = (white * mist + (white * 1.15) * edge * 0.35 + _Dust.rgb * (i.up + _SunTint.rgb * 0.4 + _Glow.rgb) * dust) / max(mist + edge * 0.35 + dust, 1e-3);
                return half4(MixVolumetricFog(c * cover, cover, 1, true, i.cs), cover);
            }
            ENDHLSL
        }
    }
}
