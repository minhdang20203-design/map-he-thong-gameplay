Shader "RenderMap/2D/Layer1WaterWBLit"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _WaterDataTex ("Water SDF (R) + BridgeShadow (G)", 2D) = "black" {}
        _MapSize ("Map World Size XY", Vector) = (448, 320, 0, 0)
        _BankMode ("Bank Mode (0=OpenWater, 1=Bank)", Float) = 0.0
        _WaveSpeed ("Wave Drift Speed (px/sec)", Float) = 5.0
        _PPU ("Pixels Per Unit", Float) = 32.0
        _ShallowColor ("W-B Shallow (#36BCC2)", Color) = (0.211765, 0.737255, 0.760784, 1)
        _MidColor ("W-B Mid (#20A2AA)", Color) = (0.125490, 0.635294, 0.666667, 1)
        _DeepColor ("W-B Deep (#188C98)", Color) = (0.094118, 0.549020, 0.596078, 1)
        _FoamColor ("W-B Foam White (#ECFCFF)", Color) = (0.925490, 0.988235, 1.000000, 1)
        _ShimmerColor ("W-B Shimmer (#9CF0F4)", Color) = (0.611765, 0.941176, 0.956863, 1)
        _BridgeShadowColor ("Bridge Water Shadow (#136E7A)", Color) = (0.074510, 0.431373, 0.478431, 1)
        _V1Base ("V1 Base Earth (#C28E44)", Color) = (0.760784, 0.556863, 0.266667, 1)
        _V1Light ("V1 Light Cluster (#CA974C)", Color) = (0.792157, 0.592157, 0.298039, 1)
        _V1Warm ("V1 Warm Cluster (#B8843C)", Color) = (0.721569, 0.517647, 0.235294, 1)
        _Color ("Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode"="Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #pragma multi_compile_instancing

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color : COLOR;
                float2 worldXY : TEXCOORD2;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_WaterDataTex);
            SAMPLER(sampler_WaterDataTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _MapSize;
                float _BankMode;
                float _WaveSpeed;
                float _PPU;
                half4 _ShallowColor;
                half4 _MidColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half4 _ShimmerColor;
                half4 _BridgeShadowColor;
                half4 _V1Base;
                half4 _V1Light;
                half4 _V1Warm;
            CBUFFER_END

            float hash21(float2 p, float seed)
            {
                p = frac(p * float2(0.1031, 0.1030) + seed * 0.0137);
                p += dot(p, p.yx + 33.33);
                return frac((p.x + p.y) * p.x);
            }

            float vNoise(float2 p, float seed)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i, seed);
                float b = hash21(i + float2(1.0, 0.0), seed);
                float c = hash21(i + float2(0.0, 1.0), seed);
                float d = hash21(i + float2(1.0, 1.0), seed);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            half3 ComputeWorldWBWater(float2 px, float dRaw, float bridgeShad, bool includeShimmer)
            {
                float wobble = (vNoise(px * float2(0.085, 0.10), 601.0) - 0.5) * 3.8;
                float d = max(0.0, dRaw + wobble);

                half3 col;
                if (d < 26.0)
                    col = lerp(_ShallowColor.rgb, _MidColor.rgb, saturate(d / 26.0));
                else
                    col = lerp(_MidColor.rgb, _DeepColor.rgb, saturate((d - 26.0) / 64.0));

                // Sunlit diagonal turquoise bands across open lakes & rivers
                float sunBand = vNoise(float2(px.x * 0.020 + px.y * 0.010, px.y * 0.036), 709.0);
                if (sunBand > 0.56 && dRaw > 8.0)
                {
                    col = lerp(col, _ShallowColor.rgb, saturate((sunBand - 0.56) * 0.95));
                }

                // Pixel-snapped drifting horizontal sunlit wave sparkles (1px tall every 3px!)
                if (includeShimmer && dRaw > 7.0)
                {
                    float rowMod = floor(px.y - floor(px.y / 3.0) * 3.0);
                    if (rowMod < 0.5)
                    {
                        float rowG = floor(px.y / 3.0);
                        float drift = floor(_Time.y * _WaveSpeed);
                        float wv = vNoise(float2((px.x + drift) * 0.036, rowG * 0.58), 739.0);
                        if (wv > 0.835 && dRaw > 9.0)
                            col = _FoamColor.rgb;
                        else if (wv > 0.72)
                            col = lerp(col, _ShimmerColor.rgb, 0.62);
                    }
                }

                // Soft cool-teal cast shadow on water directly beneath wooden bridges!
                if (bridgeShad > 0.02)
                {
                    col = lerp(col, _BridgeShadowColor.rgb, saturate(bridgeShad * 0.38));
                }
                return col;
            }

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                SetUpSpriteInstanceProperties();

                float3 posWS = TransformObjectToWorld(input.positionOS);
                o.positionCS = TransformWorldToHClip(posWS);
                o.uv = input.uv;
                o.lightingUV = half2(ComputeScreenPos(o.positionCS / o.positionCS.w).xy);
                o.color = input.color * _Color * unity_SpriteColor;
                o.worldXY = posWS.xy;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (tex.a < 0.02)
                    discard;

                float2 px = floor(input.worldXY * _PPU);
                float2 mapUV = saturate(input.worldXY / max(float2(1.0, 1.0), _MapSize.xy));
                half4 wData = SAMPLE_TEXTURE2D(_WaterDataTex, sampler_WaterDataTex, mapUV);
                float dRaw = wData.r * 160.0;
                float bridgeShad = wData.g;

                half3 rgb = tex.rgb;

                if (_BankMode < 0.5)
                {
                    // Pure Open-Water tiles: 100% world-space seamless W-B Turquoise + live horizontal shimmer!
                    rgb = ComputeWorldWBWater(px, dRaw, bridgeShad, true);
                }
                else
                {
                    // Bank / Islet / Rapids tiles:
                    // 1) World-space V1 Earth mottling on any exposed dirt pixels (seamless with TM_Ground_V1Earth!)
                    float d0 = length(rgb - _V1Base.rgb);
                    float d1 = length(rgb - _V1Light.rgb);
                    float d2 = length(rgb - _V1Warm.rgb);
                    if (min(d0, min(d1, d2)) < 0.025)
                    {
                        float2 bpx = floor(px * 0.5) * 2.0;
                        float n = vNoise(bpx * float2(0.045, 0.055), 211.0) * 0.58
                                + vNoise(bpx * float2(0.115, 0.130), 223.0) * 0.28
                                + vNoise(px * 0.24, 229.0) * 0.14;
                        if (n > 0.59) rgb = _V1Light.rgb;
                        else if (n < 0.42) rgb = _V1Warm.rgb;
                        else rgb = _V1Base.rgb;
                    }
                    else
                    {
                        // 2) Seamlessly harmonize flat turquoise water pixels inside bank tiles with world-space depth & bridge shadow!
                        // Convert to approximate sRGB to isolate ONLY flat turquoise water body (never rocks, grass, foam, rapids or dark reflections!)
                        float3 srgb = pow(max(rgb, 0.0001), 1.0 / 2.2);
                        bool isFlatTurquoise = (srgb.r < 0.25 && srgb.g > 0.59 && srgb.b > 0.61 && (srgb.b - srgb.r) > 0.36);
                        if (isFlatTurquoise)
                        {
                            rgb = ComputeWorldWBWater(px, dRaw, bridgeShad, true);
                        }
                        else if (bridgeShad > 0.02 && srgb.b > srgb.r + 0.16 && srgb.g > srgb.r + 0.10)
                        {
                            // Subtle bridge cast shadow across bank shimmer/reflections too
                            rgb = lerp(rgb, _BridgeShadowColor.rgb, saturate(bridgeShad * 0.32));
                        }
                    }
                }

                SurfaceData2D surfaceData;
                InputData2D inputData;
                InitializeSurfaceData(rgb * input.color.rgb, tex.a * input.color.a, half4(1,1,1,1), half3(0,0,1), surfaceData);
                InitializeInputData(input.uv, input.lightingUV, inputData);
                return CombinedShapeLightShared(surfaceData, inputData);
            }
            ENDHLSL
        }
    }
}
