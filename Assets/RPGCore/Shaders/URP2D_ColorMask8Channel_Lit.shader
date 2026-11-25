Shader "RPGCore/URP2D ColorMask 8-Channel Lit"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [PerRendererData] _ColorMaskTex ("Color Mask (_cm)", 2D) = "gray" {}
        [PerRendererData] _NormalMap ("Normal Map (_n)", 2D) = "bump" {}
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

        [HideInInspector] _RendererColor ("RendererColor", Color) = (1, 1, 1, 1)
        [HideInInspector] _Flip ("Flip", Vector) = (1, 1, 1, 1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "CanUseSpriteAtlas" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        TEXTURE2D(_ColorMaskTex);
        SAMPLER(sampler_ColorMaskTex);
        TEXTURE2D(_NormalMap);
        SAMPLER(sampler_NormalMap);

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half4 _RendererColor;
            half _UseColorMask;
            half _MaskTolerance;
            half _MaskBlendStrength;
            half _LuminanceBoost;
            half4 _ColorRed;
            half4 _ColorGreen;
            half4 _ColorBlue;
            half4 _ColorCyan;
            half4 _ColorMagenta;
            half4 _ColorYellow;
            half4 _ColorBlack;
            half4 _ColorWhite;
        CBUFFER_END

        half4 ApplyColorMask8(half4 diffuse, half4 maskSample)
        {
            // Skip if color mask is disabled or mask pixel is transparent
            if (_UseColorMask < 0.5h || maskSample.a < 0.1h)
            {
                return diffuse;
            }

            half3 m = maskSample.rgb;

            // Compute squared Euclidean distances to the 8 corners of the RGB cube.
            // Note: unassigned default "gray" (0.5, 0.5, 0.5) has distance 0.866 > max tolerance 0.45,
            // so sprites without a _cm texture automatically stay uncolored!
            half dRed     = distance(m, half3(1.0h, 0.0h, 0.0h));
            half dGreen   = distance(m, half3(0.0h, 1.0h, 0.0h));
            half dBlue    = distance(m, half3(0.0h, 0.0h, 1.0h));
            half dCyan    = distance(m, half3(0.0h, 1.0h, 1.0h));
            half dMagenta = distance(m, half3(1.0h, 0.0h, 1.0h));
            half dYellow  = distance(m, half3(1.0h, 1.0h, 0.0h));
            half dBlack   = distance(m, half3(0.0h, 0.0h, 0.0h));
            half dWhite   = distance(m, half3(1.0h, 1.0h, 1.0h));

            half bestDist = dRed;
            half3 targetColor = _ColorRed.rgb;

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

            // Preserve grayscale pixel-art luminance shading while applying target swatch color
            half lum = dot(diffuse.rgb, half3(0.299h, 0.587h, 0.114h));
            half shadedFactor = saturate(lum * _LuminanceBoost);
            half3 recolored = targetColor * shadedFactor;

            half3 finalRgb = lerp(diffuse.rgb, recolored, _MaskBlendStrength * maskSample.a);
            return half4(finalRgb, diffuse.a);
        }
        ENDHLSL

        // Pass 1: URP 2D Lit Pass (works in Unity 2022.3 LTS URP 14 and Unity 6 URP 17)
        Pass
        {
            Name "Universal2D"
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex CombinedShapeLightVertex
            #pragma fragment CombinedShapeLightFragment

            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_0 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_1 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_2 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_3 __

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
                half2  lightingUV : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            #if USE_SHAPE_LIGHT_TYPE_0
            SHAPE_LIGHT(0)
            #endif
            #if USE_SHAPE_LIGHT_TYPE_1
            SHAPE_LIGHT(1)
            #endif
            #if USE_SHAPE_LIGHT_TYPE_2
            SHAPE_LIGHT(2)
            #endif
            #if USE_SHAPE_LIGHT_TYPE_3
            SHAPE_LIGHT(3)
            #endif

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            Varyings CombinedShapeLightVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                o.lightingUV = half2(ComputeScreenPos(o.positionCS / o.positionCS.w).xy);
                o.color = v.color * _Color * _RendererColor;
                return o;
            }

            half4 CombinedShapeLightFragment(Varyings i) : SV_Target
            {
                half4 diffuse = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half4 maskSample = SAMPLE_TEXTURE2D(_ColorMaskTex, sampler_ColorMaskTex, i.uv);
                half4 main = ApplyColorMask8(diffuse, maskSample) * i.color;

                SurfaceData2D surfaceData;
                InputData2D inputData;
                InitializeSurfaceData(main.rgb, main.a, surfaceData);
                InitializeInputData(i.uv, i.lightingUV, inputData);
                return CombinedShapeLightShared(surfaceData, inputData);
            }
            ENDHLSL
        }

        // Pass 2: URP 2D Normals Rendering Pass (for _NormalMap / _n lighting)
        Pass
        {
            Name "NormalsRendering"
            Tags { "LightMode" = "NormalsRendering" }

            HLSLPROGRAM
            #pragma vertex NormalsRenderingVertex
            #pragma fragment NormalsRenderingFragment

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/NormalsRenderingShared.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                float4 tangent    : TANGENT;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                half4  color       : COLOR;
                float2 uv          : TEXCOORD0;
                half3  normalWS    : TEXCOORD1;
                half3  tangentWS   : TEXCOORD2;
                half3  bitangentWS : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings NormalsRenderingVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                o.color = v.color * _Color * _RendererColor;
                o.normalWS = -GetViewForwardDir();
                o.tangentWS = TransformObjectToWorldDir(v.tangent.xyz);
                o.bitangentWS = cross(o.normalWS, o.tangentWS) * v.tangent.w;
                return o;
            }

            half4 NormalsRenderingFragment(Varyings i) : SV_Target
            {
                half4 mainTex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color;
                half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv));
                return NormalsRenderingShared(mainTex, normalTS, i.tangentWS, i.bitangentWS, i.normalWS);
            }
            ENDHLSL
        }

        // Pass 3: Fallback Unlit Pass (UniversalForward / Scene view without 2D renderer)
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings UnlitVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                o.color = v.color * _Color * _RendererColor;
                return o;
            }

            half4 UnlitFragment(Varyings i) : SV_Target
            {
                half4 diffuse = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half4 maskSample = SAMPLE_TEXTURE2D(_ColorMaskTex, sampler_ColorMaskTex, i.uv);
                return ApplyColorMask8(diffuse, maskSample) * i.color;
            }
            ENDHLSL
        }
    }

    Fallback "Sprites/Default"
}
