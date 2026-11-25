Shader "RPGCore/URP2D ColorMask 8-Channel Unlit UI"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _ColorMaskTex ("Color Mask (_cm)", 2D) = "gray" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)

        [Header(8 Channel Color Mask Settings)]
        _UseColorMask ("Enable Color Mask (0 or 1)", Range(0, 1)) = 1
        _MaskTolerance ("Mask Match Tolerance", Range(0.05, 0.45)) = 0.25
        _MaskBlendStrength ("Recolor Strength", Range(0, 1)) = 1.0
        _LuminanceBoost ("Shading Luminance Boost", Range(0.5, 2.0)) = 1.15

        _ColorRed     ("Channel 1: Red (Accent / Scarf)", Color) = (0.85, 0.20, 0.20, 1)
        _ColorGreen   ("Channel 2: Green (Primary Outfit)", Color) = (0.22, 0.62, 0.32, 1)
        _ColorBlue    ("Channel 3: Blue (Secondary / Pants)", Color) = (0.20, 0.36, 0.78, 1)
        _ColorCyan    ("Channel 4: Cyan (Skin)", Color) = (0.92, 0.75, 0.62, 1)
        _ColorMagenta ("Channel 5: Magenta (Weapon / VFX)", Color) = (0.82, 0.32, 0.85, 1)
        _ColorYellow  ("Channel 6: Yellow (Trim / Gold)", Color) = (0.94, 0.78, 0.24, 1)
        _ColorBlack   ("Channel 7: Black (Hair / Dark)", Color) = (0.18, 0.14, 0.12, 1)
        _ColorWhite   ("Channel 8: White (Eyes / Highlight)", Color) = (0.96, 0.96, 0.96, 1)

        // Standard Unity UI Masking Properties (kept separate from _ColorMaskTex!)
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("UI Color Write Mask", Float) = 15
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
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "ColorMaskUI"

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            sampler2D _ColorMaskTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;

            half _UseColorMask;
            half _MaskTolerance;
            half _MaskBlendStrength;
            half _LuminanceBoost;

            fixed4 _ColorRed;
            fixed4 _ColorGreen;
            fixed4 _ColorBlue;
            fixed4 _ColorCyan;
            fixed4 _ColorMagenta;
            fixed4 _ColorYellow;
            fixed4 _ColorBlack;
            fixed4 _ColorWhite;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 ApplyColorMask8UI(fixed4 diffuse, fixed4 maskSample)
            {
                if (_UseColorMask < 0.5 || maskSample.a < 0.1)
                {
                    return diffuse;
                }

                half3 m = maskSample.rgb;
                half dRed     = distance(m, half3(1.0, 0.0, 0.0));
                half dGreen   = distance(m, half3(0.0, 1.0, 0.0));
                half dBlue    = distance(m, half3(0.0, 0.0, 1.0));
                half dCyan    = distance(m, half3(0.0, 1.0, 1.0));
                half dMagenta = distance(m, half3(1.0, 0.0, 1.0));
                half dYellow  = distance(m, half3(1.0, 1.0, 0.0));
                half dBlack   = distance(m, half3(0.0, 0.0, 0.0));
                half dWhite   = distance(m, half3(1.0, 1.0, 1.0));

                half bestDist = dRed;
                fixed3 targetColor = _ColorRed.rgb;

                if (dGreen < bestDist)   { bestDist = dGreen;   targetColor = _ColorGreen.rgb; }
                if (dBlue < bestDist)    { bestDist = dBlue;    targetColor = _ColorBlue.rgb; }
                if (dCyan < bestDist)    { bestDist = dCyan;    targetColor = _ColorCyan.rgb; }
                if (dMagenta < bestDist) { bestDist = dMagenta; targetColor = _ColorMagenta.rgb; }
                if (dYellow < bestDist)  { bestDist = dYellow;  targetColor = _ColorYellow.rgb; }
                if (dBlack < bestDist)   { bestDist = dBlack;   targetColor = _ColorBlack.rgb; }
                if (dWhite < bestDist)   { bestDist = dWhite;   targetColor = _ColorWhite.rgb; }

                if (bestDist > _MaskTolerance)
                {
                    return diffuse;
                }

                half lum = dot(diffuse.rgb, half3(0.299, 0.587, 0.114));
                fixed3 recolored = targetColor * saturate(lum * _LuminanceBoost);
                fixed3 finalRgb = lerp(diffuse.rgb, recolored, _MaskBlendStrength * maskSample.a);
                return fixed4(finalRgb, diffuse.a);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 diffuse = tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd;
                fixed4 maskSample = tex2D(_ColorMaskTex, IN.texcoord);
                fixed4 color = ApplyColorMask8UI(diffuse, maskSample) * IN.color;

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
            ENDCG
        }
    }
}
