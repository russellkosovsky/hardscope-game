// The game's text. Letters are kept as a distance field: 0.5 on the outline, more inside. How sharp an edge may be is measured on the screen, pixel by pixel, so it fits at any size and slant.
// Our own work. Only the name and the names of the properties are not ours to choose: TextMeshPro looks the shader up by this name for every new font and sets these properties, used or not.
Shader "TextMeshPro/Mobile/Distance Field"
{
    Properties
    {
        [Header(Letters)] _FaceColor ("Colour", Color) = (1,1,1,1)
        _FaceDilate ("Bolder", Range(-1,1)) = 0
        _Sharpness ("Sharper", Range(-1,1)) = 0
        [Header(Shadow)] _UnderlayColor ("Colour", Color) = (0,0,0,.5)
        _UnderlayOffsetX ("To the right", Range(-1,1)) = 0
        _UnderlayOffsetY ("Up", Range(-1,1)) = 0
        _UnderlayDilate ("Larger", Range(-1,1)) = 0
        _UnderlaySoftness ("Softer", Range(0,1)) = 0
        [Header(Wear)] _GrainTex ("Wear map", 2D) = "gray" {}
        _Wear ("Wear", Range(0,1)) = 0
        _GrainScale ("Size (units)", Float) = 170
        [Header(Set by the font)] _MainTex ("Letters", 2D) = "white" {}
        _TextureWidth ("Width", float) = 512
        _TextureHeight ("Height", float) = 512
        _GradientScale ("Texels from 0 to 1", float) = 5
        _WeightNormal ("Weight", float) = 0
        _WeightBold ("Weight of bold", float) = .5
        _ScaleRatioA ("Room for bolder", float) = 1
        _ScaleRatioC ("Room for the shadow", float) = 1
        [Header(Set by the interface)] _ClipRect ("Visible part", vector) = (-32767, -32767, 32767, 32767)
        _Stencil ("Stencil", Float) = 0
        _StencilComp ("Comparison", Float) = 8
        _StencilOp ("Operation", Float) = 0
        _StencilReadMask ("Read mask", Float) = 255
        _StencilWriteMask ("Write mask", Float) = 255
        _CullMode ("Cull", Float) = 0
        _ColorMask ("Channels", Float) = 15
        // TextMeshPro asks for these, this shader does without them.
        [HideInInspector] _OutlineColor ("", Color) = (0,0,0,1)
        [HideInInspector] _OutlineWidth ("", Range(0,1)) = 0
        [HideInInspector] _OutlineSoftness ("", Range(0,1)) = 0
        [HideInInspector] _ScaleRatioB ("", float) = 1
        [HideInInspector] _ShaderFlags ("", float) = 0
        [HideInInspector] _ScaleX ("", float) = 1
        [HideInInspector] _ScaleY ("", float) = 1
        [HideInInspector] _PerspectiveFilter ("", Range(0,1)) = 0.875
        [HideInInspector] _VertexOffsetX ("", float) = 0
        [HideInInspector] _VertexOffsetY ("", float) = 0
        [HideInInspector] _MaskSoftnessX ("", float) = 0
        [HideInInspector] _MaskSoftnessY ("", float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull [_CullMode] ZWrite Off ZTest [unity_GUIZTestMode] Blend One OneMinusSrcAlpha ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex Place
            #pragma fragment Ink
            #pragma target 3.0
            #pragma shader_feature_local __ UNDERLAY_ON
            #pragma multi_compile __ UNITY_UI_CLIP_RECT
            #include "HsUi.cginc"
            sampler2D _MainTex, _GrainTex; float4 _FaceColor, _UnderlayColor;
            float _FaceDilate, _Sharpness, _UnderlayOffsetX, _UnderlayOffsetY, _UnderlayDilate, _UnderlaySoftness, _Wear, _GrainScale, _TextureWidth, _TextureHeight, _GradientScale, _WeightNormal, _WeightBold, _ScaleRatioA, _ScaleRatioC;
            struct Corner { float4 at : POSITION; float4 colour : COLOR; float4 letter : TEXCOORD0; };
            struct Point { float4 pos : SV_POSITION; float4 colour : COLOR; float2 letter : TEXCOORD0; float2 shadow : TEXCOORD1; float2 page : TEXCOORD2; float bolder : TEXCOORD3; };

            Point Place(Corner i)
            {
                Point o; o.pos = UnityObjectToClipPos(i.at); o.colour = HsColor(i.colour); o.page = i.at.xy; o.letter = i.letter.xy;
                o.shadow = i.letter.xy - float2(_UnderlayOffsetX, _UnderlayOffsetY) * _ScaleRatioC * _GradientScale / float2(_TextureWidth, _TextureHeight);
                // A minus sign on the letter's size means bold. Weights count in eighths of the field, the slider in halves.
                float weight = i.letter.w > 0 ? _WeightNormal : _WeightBold; o.bolder = (weight * 0.125 + _FaceDilate * 0.5) * _ScaleRatioA; return o;
            }

            /// How much of the field one pixel of the screen spans here: the area of a pixel on the letters, as a length.
            float PixelInField(float2 letter)
            {
                float2 t = letter * float2(_TextureWidth, _TextureHeight), x = ddx(t), y = ddy(t); return sqrt(abs(x.x * y.y - x.y * y.x) + 1e-8) / _GradientScale;
            }
            /// 0 outside, 1 inside, and an even slope of this width across the outline.
            float Inside(float field, float slope) { return saturate((field - 0.5) / slope + 0.5); }

            float4 Ink(Point i) : SV_Target
            {
                // Seven tenths of a pixel: crisp, and small print does not crawl.
                float slope = PixelInField(i.letter) * 0.7071 / (1 + _Sharpness), field = tex2D(_MainTex, i.letter).a + i.bolder, worn = 0;
                if (_Wear > 0)
                {
                    float3 g = tex2D(_GrainTex, i.page / _GrainScale).rgb; field += (g.r - 0.5) * 0.10 * _Wear; worn = smoothstep(0.80 - 0.16 * _Wear, 0.86 - 0.12 * _Wear, g.r + (g.g - 0.5) * 0.16);
                    i.colour.rgb *= 1 - 0.34 * _Wear * saturate((g.g - 0.42) * 1.6);
                }
                float4 face = i.colour * _FaceColor; float cover = Inside(field, slope) * (1 - worn); float4 c = float4(face.rgb, 1) * cover;
                #if UNDERLAY_ON
                float under = Inside(tex2D(_MainTex, i.shadow).a + i.bolder + _UnderlayDilate * _ScaleRatioC * 0.5, slope + _UnderlaySoftness * _ScaleRatioC); c += float4(_UnderlayColor.rgb, 1) * _UnderlayColor.a * under * (1 - cover);
                #endif
                return c * face.a * HsClip(i.page);
            }
            ENDCG
        }
    }
}
