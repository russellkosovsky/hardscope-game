// Everything small that hangs, falls, rises or swarms in the ruin: dust, ash, snow through a window, smoke, flames, embers, drops, flies, papers, breath.
// One mesh of cards, moved by the vertex shader alone: no particle system, nothing on the processor, and Unity leaves it out when its box is out of sight.
// Mesh (DreadBuilder.Cards): POSITION = three random numbers, uv = corner, uv2 = a fourth random number and the card's place in the row 0..1.
Shader "Hardscope/Dread/Air"
{
    Properties
    {
        _BaseMap("Sheet", 2D) = "white" {}
        [Enum(Drift,0,BlowIn,1,Rise,2,Drip,3,Swarm,4,Papers,5,Puff,6,Points,7)] _Kind("Kind", Float) = 0
        _Box("Size of the space (m)", Vector) = (8,4,8,0)
        _Flow("Movement (m/s), wobble (m)", Vector) = (0.02,-0.03,0.01,0.2)
        _Size("Card: from, to (m), grows by, longer by", Vector) = (0.01,0.02,1,1)
        _Life("Seconds: from, to; share that shows; share more in a gust", Vector) = (4,7,1,0)
        _Sheet("Columns, rows, pictures a second, one picture (-1 any)", Vector) = (4,4,0,0)
        _Turn("Turn: any angle, degrees a second", Vector) = (0,0,0,0)
        [HDR] _Color("Colour", Color) = (1,1,1,1)
        [HDR] _Hot("Hottest", Color) = (1,0.82,0.5,1)
        [HDR] _Warm("Middle", Color) = (1,0.42,0.09,1)
        [HDR] _Cool("Coolest", Color) = (0.7,0.09,0.01,1)
        _Heat("Heat", Float) = 0
        _Lit("Lit", Range(0,1)) = 1
        _Additive("Additive", Range(0,1)) = 0
        _Paper("Colour out of the sheet", Range(0,1)) = 0
        _Soft("Soft against walls (m)", Float) = 0.1
        _Near("Fade near the eye (m)", Float) = 0.3
        _Drop("Floor below the origin (m)", Float) = 0
        _T0("Puff: started at", Float) = -99
        _Level("Level", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Blend One OneMinusSrcAlpha, Zero OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_vertex _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_vertex _ PROBE_VOLUMES_L1
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "DreadGust.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _Box, _Flow, _Size, _Life, _Sheet, _Turn; half4 _Color, _Hot, _Warm, _Cool; float _Kind, _Heat, _Lit, _Additive, _Paper, _Soft, _Near, _Drop, _T0, _Level;
            CBUFFER_END
            struct A { float3 p : POSITION; float2 uv : TEXCOORD0; float2 d : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float4 uv : TEXCOORD0; half4 c : COLOR; half3 light : TEXCOORD1; half blend : TEXCOORD2; };
            float4 Hash(float4 p) { p = frac(p * float4(0.1031, 0.1030, 0.0973, 0.1099)); p += dot(p, p.wzxy + 33.33); return frac((p.xxyz + p.yzzw) * p.zywx); }
            float2 Cell(float f, float2 uv) { f = fmod(f, _Sheet.x * _Sheet.y); return float2((fmod(f, _Sheet.x) + uv.x) / _Sheet.x, 1 - (floor(f / _Sheet.x) + 1 - uv.y) / _Sheet.y); }

            V Vert(A i)
            {
                V o = (V)0; float4 s = float4(i.p, i.d.x); float n = i.d.y, t = _Time.y; int kind = (int)(_Kind + 0.5); float3 org = GetObjectToWorldMatrix()._m03_m13_m23; float3 os = 0; float a = 1, age = 0, grow = 1, longer = _Size.w; float2 e = i.uv - 0.5; bool on = n < _Life.z; bool flat_ = false, upright = false;
                float seconds = lerp(_Life.x, _Life.y, s.w), size = lerp(_Size.x, _Size.y, s.z * s.z); float4 r = s;
                if (kind == 0) // hangs in the room and drifts, comes in again on the other side
                {
                    float3 q = frac(s.xyz + _Flow.xyz * t * (0.6 + 0.8 * s.w) / _Box.xyz); os = (q - float3(0.5, 0, 0.5)) * _Box.xyz + _Flow.w * float3(sin(t * 0.7 + s.x * 40), 0.5 * sin(t * 0.5 + s.y * 40), cos(t * 0.6 + s.z * 40)); float3 d = min(q, 1 - q); a = smoothstep(0, 0.08, min(d.x, min(d.y, d.z)));
                }
                else if (kind == 1) // through a broken window: in with the gust, down in a curve, a moment on the floor
                {
                    float c = t / seconds + s.x * 7, k = floor(c), born = (k - s.x * 7) * seconds; age = c - k; r = Hash(float4(s.xyz * 31, k)); float g = DreadGust(org, born); on = n < _Life.z + _Life.w * g; float reach = _Box.z * (0.25 + 0.75 * r.z) * (0.45 + 0.7 * g), land = 0.62 + 0.25 * r.w, f = saturate(age / land);
                    os = float3((r.x - 0.5) * _Box.x * (1 + 0.7 * f), r.y * _Box.y, reach * (1 - pow(1 - f, 1.8))); os.y -= (os.y + _Drop - 0.01) * f * f; os += (1 - f * f) * _Flow.w * float3(sin(t * 2.1 + r.x * 40), 0.6 * sin(t * 1.7 + r.y * 40), cos(t * 1.9 + r.z * 40)) * min(1, age * 5); a = min(1, age * 9) * saturate((1 - age) * 7);
                }
                else if (kind == 2) // up from a place: flames, smoke, embers
                {
                    float c = t / seconds + s.x * 7, k = floor(c); age = c - k; r = Hash(float4(s.xyz * 31, k)); float w = r.x * 6.2832, rad = _Box.x * sqrt(r.y); float up = _Box.y * (0.6 + 0.4 * r.z) * (1 - pow(1 - age, 1.35)); os = float3(cos(w) * rad, up, sin(w) * rad);
                    os.xz += _Flow.xz * age * age * seconds + _Flow.w * age * float2(sin(t * 1.3 + r.z * 30), cos(t * 1.1 + r.w * 30)); grow = lerp(1, _Size.z, 1 - (1 - age) * (1 - age)); a = smoothstep(0, 0.18, age) * smoothstep(1, 0.45, age); upright = _Heat > 0 && _Sheet.z > 0;
                }
                else if (kind == 3) // a leak: a drop swells, falls, a ring on the floor. Cards come in pairs with the same numbers.
                {
                    float3 up = GetObjectToWorldMatrix()._m01_m11_m21; float H = _Box.y * length(up), P = seconds, x = frac(t / P + s.x) * P - 0.6, T = sqrt(2 * H / 9.81); os = float3((s.y - 0.5) * _Box.x, 0, (s.z - 0.5) * _Box.z); bool ring = frac(n * _Box.w + 0.25) > 0.5;
                    if (ring) { age = saturate((x - T) / 0.55); on = on && x > T && age < 1; flat_ = true; os.y = 0.012 / max(length(up), 0.01); size = lerp(0.02, _Size.y * 9, sqrt(age)); a = (1 - age) * (1 - age); longer = 1; }
                    else { float y = x > 0 ? H - 4.905 * x * x : H; on = on && y > 0; os.y = y / max(length(up), 0.01); size = _Size.x * (x > 0 ? 1 : smoothstep(-0.6, 0, x)); longer = x > 0 ? 1 + x * 14 : 1; upright = true; a = x > 0 ? 1 : 0.8; }
                }
                else if (kind == 4) // flies: wide lazy loops with sudden corners
                {
                    float w = t * (1.3 + s.w * 1.8) + s.x * 90; float3 c = float3(sin(w) + 0.45 * sin(w * 2.7 + s.y * 9), 0.55 * sin(w * 1.3 + s.z * 20) + 0.25 * sin(w * 3.9), cos(w * 0.9 + s.y * 30) + 0.45 * cos(w * 3.1)); float k = floor(w * 0.7); float3 jump = Hash(float4(s.xyz * 17, k)).xyz - 0.5, next = Hash(float4(s.xyz * 17, k + 1)).xyz - 0.5;
                    os = (c * 0.33 + lerp(jump, next, smoothstep(0.75, 1, frac(w * 0.7)))) * _Box.xyz * 0.5 + float3(0, _Box.y * 0.55, 0);
                }
                else if (kind == 6) // one breath, along +Z
                {
                    age = (t - _T0) / seconds; on = on && age > 0 && age < 1; age = saturate(age); float out_ = _Box.z * (1 - pow(1 - age, 2.2)) * (0.45 + 0.55 * s.x); os = float3((s.y - 0.5) * _Box.x * age, (s.w - 0.4) * _Box.y * age, out_) + _Flow.xyz * age * age; grow = lerp(1, _Size.z, sqrt(age)); a = smoothstep(0, 0.12, age) * (1 - age) * (1 - age);
                }
                else if (kind == 7) // small flames that stand where the mesh says: candles, a glowing beam
                { os = s.xyz * _Box.xyz; size = lerp(_Size.x, _Size.y, s.w) * (0.88 + 0.12 * sin(t * 9 + s.x * 70)); upright = true; }
                float3 ws, base;
                if (kind == 5) // sheets of paper on the floor: a gust gets under one edge
                {
                    float g = DreadGust(org + s.xyz * 6, t), l = smoothstep(0.32 + 0.45 * s.w, 0.75 + 0.3 * s.w, g + 0.12 * sin(t * 5 + s.x * 50)), yaw = s.y * 6.2832 + l * (0.7 * sin(t * 2.2 + s.z * 30)); float3 p = float3((s.x - 0.5) * _Box.x, 0.006 + n * 0.012, (s.z - 0.5) * _Box.z); float2 q = e * size * float2(1, 1);
                    float lift = l * saturate(e.y + 0.5) * (0.10 + 0.13 * s.y) * (1 + 0.35 * sin(t * 13 + s.z * 40 + e.x * 3)); float3 local = float3(q.x, lift + l * 0.03, q.y); float cs = cos(yaw), sn = sin(yaw); local.xz = float2(local.x * cs - local.z * sn, local.x * sn + local.z * cs); base = TransformObjectToWorld(p); ws = base + local + float3(sin(yaw), 0, cos(yaw)) * l * 0.12;
                }
                else
                {
                    base = TransformObjectToWorld(os); float3 look = normalize(_WorldSpaceCameraPos - base + 1e-5), up = UNITY_MATRIX_V[1].xyz, side = UNITY_MATRIX_V[0].xyz; if (upright) { up = float3(0, 1, 0); side = normalize(cross(up, look)); } if (flat_) { side = float3(1, 0, 0); up = float3(0, 0, 1); }
                    float turn = _Turn.x * (r.w - 0.5) + radians(_Turn.y) * (s.z - 0.5) * 2 * (kind == 0 ? t : age * seconds), cs = cos(turn), sn = sin(turn); float2 c = float2(e.x * cs - e.y * sn, e.x * sn + e.y * cs) * size * grow; ws = base + side * c.x + up * c.y * longer;
                }
                a *= _Level; o.cs = on && a > 0.001 ? TransformWorldToHClip(ws) : float4(2, 2, 2, 1); float f = _Sheet.w >= 0 ? _Sheet.w : floor(s.w * _Sheet.x * _Sheet.y * 0.999), run = _Sheet.z * t + s.y * 977; if (_Sheet.z > 0) f = floor(run); o.blend = _Sheet.z > 0 ? frac(run) : 0; o.uv = float4(Cell(f, i.uv), Cell(_Sheet.z > 0 ? f + 1 : f, i.uv));
                half3 L = 1;
                if (_Lit > 0 && on)
                {
                    float3 v = GetWorldSpaceNormalizeViewDir(base), nn = normalize(v + float3(0, 0.8, 0)), gi; Light m = GetMainLight(TransformWorldToShadowCoord(base, false), true, false); half3 sun = m.color * m.shadowAttenuation;
                    #if defined(PROBE_VOLUMES_L1)
                    float4 occ = 1; if (_EnableProbeVolumes) { EvaluateAdaptiveProbeVolume(base, nn, v, 0xFFFFFFFFu, gi, occ); sun *= occ.x; } else gi = EvaluateAmbientProbe(nn);
                    #else
                    gi = EvaluateAmbientProbe(nn);
                    #endif
                    L = max(gi, 0) + sun * (0.35 + 0.9 * pow(saturate(dot(-v, m.direction)), 6));
                    #if USE_CLUSTER_LIGHT_LOOP
                    InputData inputData = (InputData)0; inputData.positionWS = base; float4 h = TransformWorldToHClip(base); float2 sc = h.xy / max(h.w, 1e-3) * 0.5 + 0.5;
                    #if UNITY_UV_STARTS_AT_TOP
                    sc.y = 1 - sc.y;
                    #endif
                    inputData.normalizedScreenSpaceUV = saturate(sc);
                    LIGHT_LOOP_BEGIN(0)
                        Light b = GetAdditionalPerObjectLight(lightIndex, base); L += b.color * min(b.distanceAttenuation, 3) * (0.3 + 0.9 * pow(saturate(dot(-v, b.direction)), 5));
                    LIGHT_LOOP_END
                    #endif
                    L = lerp(1, L, _Lit);
                }
                o.light = L; float eye = o.cs.w; o.c = half4(_Color.rgb, _Color.a * a * saturate((eye - _Near * 0.3) / max(_Near, 0.001))); return o;
            }

            half4 Frag(V i) : SV_Target
            {
                half4 t = lerp(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy), SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.zw), i.blend); half cover = (_Heat > 0 || _Paper > 0 ? t.a : t.a * t.a) * i.c.a;
                if (_Soft > 0) cover *= saturate((LinearEyeDepth(LoadSceneDepth(uint2(i.cs.xy)), _ZBufferParams) - i.cs.w) / _Soft); clip(cover - 0.003);
                half3 c = i.c.rgb * lerp(1, t.rgb, _Paper) * i.light; if (_Heat > 0) { half h = t.g; c = c * (1 - saturate(h * 1.2)) + (h < 0.45 ? lerp(0, _Cool.rgb, h / 0.45) : h < 0.8 ? lerp(_Cool.rgb, _Warm.rgb, (h - 0.45) / 0.35) : lerp(_Warm.rgb, _Hot.rgb, (h - 0.8) / 0.2)) * h * h * _Heat; }
                c *= cover; cover *= 1 - _Additive; return half4(MixVolumetricFog(c, cover, 1, true, i.cs), cover); // whatever share covers must bring its own fog along: flames were black holes in the white of the storm
            }
            ENDHLSL
        }
    }
}
