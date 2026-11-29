// UI version of GGO2026/Tile Outline, for tiles drawn with UI Images (TileImage): draws the sprite tinted by the
// vertex colour, plus a pixel outline around its opaque pixels. Outline colour and thickness are set on the material
// by TileImage from the palette. Supports UI masking (stencil) and RectMask2D clipping like the default UI shader.
// Like the board shader, the outline is measured in sprite texels and needs a transparent margin in the sprite.
Shader "GGO2026/UI Tile Outline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _OutlineColor ("Outline Color", Color) = (0.18, 0.133, 0.184, 1)
        _OutlineThickness ("Outline Thickness (pixels)", Range(0, 3)) = 2

        // Set by UI masks.
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #pragma vertex OutlineVertex
            #pragma fragment OutlineFragment
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 positionOS : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            half4 _Color;
            half4 _OutlineColor;
            float _OutlineThickness;
            float4 _ClipRect;

            Varyings OutlineVertex(Attributes input)
            {
                Varyings o;
                o.positionOS = input.positionOS;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                o.color = input.color * _Color;
                return o;
            }

            half4 Shade(Varyings input)
            {
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 fill = sprite * input.color;
                if (sprite.a > 0.5h || _OutlineThickness <= 0) return fill;

                // Any opaque texel within a rounded radius of this one makes it an outline texel.
                // The +1 keeps a 2px outline round: includes (2,1) but not the (2,2) corner.
                float limit = _OutlineThickness * _OutlineThickness + 1.0;

                // Read the size from the bound texture, which the canvas sets per draw.
                float textureWidth, textureHeight;
                _MainTex.GetDimensions(textureWidth, textureHeight);
                float2 texel = 1.0 / float2(textureWidth, textureHeight);

                half coverage = 0;
                [unroll] for (int y = -3; y <= 3; y++)
                {
                    [unroll] for (int x = -3; x <= 3; x++)
                    {
                        if (x * x + y * y <= limit)
                        {
                            float2 offset = float2(x, y) * texel;
                            coverage = max(coverage, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + offset).a);
                        }
                    }
                }

                half4 outline = _OutlineColor;
                outline.a *= step(0.5h, coverage) * input.color.a;
                return outline;
            }

            half4 OutlineFragment(Varyings input) : SV_Target
            {
                half4 colour = Shade(input);

                #ifdef UNITY_UI_CLIP_RECT
                float2 inside = step(_ClipRect.xy, input.positionOS.xy) * step(input.positionOS.xy, _ClipRect.zw);
                colour.a *= inside.x * inside.y;
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(colour.a - 0.001);
                #endif

                return colour;
            }
            ENDHLSL
        }
    }
}
