Shader "RenderMap/2D/WaterMirrorLit"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _ReflectionTex ("Mirror Reflection RT", 2D) = "black" {}
        _ShoreDataTex ("Shoreline Distance & Local ShoreY Map", 2D) = "white" {}
        _ShallowColor ("Shallow Water", Color) = (0.212, 0.737, 0.761, 1)
        _MidColor ("Mid Water", Color) = (0.125, 0.635, 0.667, 1)
        _DeepColor ("Deep Water", Color) = (0.094, 0.549, 0.596, 1)
        _FoamColor ("Foam / Sparkle", Color) = (0.925, 0.988, 1.000, 1)
        _CausticColor ("Caustic Glint", Color) = (0.494, 0.902, 0.925, 1)
        _MapSize ("Map World Size XY", Vector) = (40, 30, 0, 0)
        _ReflRect ("Reflection Bounds (minX, minY, width, height)", Vector) = (0, 6, 40, 12)
        _WaterfallPoolPos ("Waterfall Splash Pool XY", Vector) = (33.5, 18.2, 0, 0)
        _ReflectionStrength ("Reflection Strength", Range(0, 1)) = 0.52
        _WaveSpeed ("Wave Speed", Float) = 1.6
        _PPU ("Pixels Per Unit", Float) = 32.0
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
            TEXTURE2D(_ReflectionTex);
            SAMPLER(sampler_ReflectionTex);
            TEXTURE2D(_ShoreDataTex);
            SAMPLER(sampler_ShoreDataTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _ShallowColor;
                half4 _MidColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half4 _CausticColor;
                float4 _MapSize;
                float4 _ReflRect;
                float4 _WaterfallPoolPos;
                float _ReflectionStrength;
                float _WaveSpeed;
                float _PPU;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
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
                half4 mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                if (mask.a < 0.05) discard;

                float2 px = floor(input.worldXY * _PPU);
                float2 w = px / _PPU;
                float t = _Time.y * _WaveSpeed;

                // Sample automatic stepped shoreline SDF & local shore Y!
                float2 mapUV = saturate(w / max(float2(1, 1), _MapSize.xy));
                half4 shoreData = SAMPLE_TEXTURE2D(_ShoreDataTex, sampler_ShoreDataTex, mapUV);
                float shoreDistUnits = shoreData.r * 8.0; // encoded 0..8 tiles from nearest cliff/land
                float localShoreY = shoreData.g * _MapSize.y;

                // Smooth glass-calm crystal water depth gradient following stepped bays & coves!
                float depthT = saturate(shoreDistUnits / 5.5);
                half3 baseCol;
                if (depthT < 0.35)
                    baseCol = lerp(_ShallowColor.rgb, _MidColor.rgb, depthT / 0.35);
                else
                    baseCol = lerp(_MidColor.rgb, _DeepColor.rgb, (depthT - 0.35) / 0.65);

                // Waterfall splash cove concentric turquoise ripples around waterfall pool
                float2 dPool = (w - _WaterfallPoolPos.xy) * float2(1.0, 1.45);
                float rPool = length(dPool);
                if (rPool < 5.2 && _ReflectionStrength > 0.05)
                {
                    float poolGlow = saturate(1.0 - rPool / 5.2);
                    baseCol = lerp(baseCol, _ShallowColor.rgb, poolGlow * 0.45);
                    float ring = sin(rPool * 5.6 - t * 3.0);
                    if (rPool < 3.2 && ring > 0.78)
                        baseCol = lerp(baseCol, _FoamColor.rgb, saturate(1.0 - rPool / 3.2) * 0.72);
                    else if (ring > 0.86)
                        baseCol = lerp(baseCol, _CausticColor.rgb, poolGlow * 0.45);
                }

                // Live Per-Column Mirror Reflection (automatically flips around each stepped cliff's exact localShoreY!)
                if (_ReflectionStrength > 0.05 && w.y <= localShoreY + 0.08 && localShoreY > 2.5)
                {
                    float dy = max(0.0, localShoreY - w.y);
                    float ripplePx = round(sin(px.y * 0.34 + t * 1.9 + sin(px.x * 0.07)) * 2.0);
                    float2 reflUV;
                    reflUV.x = (w.x + ripplePx / _PPU - _ReflRect.x) / max(0.001, _ReflRect.z);
                    float mirroredY = localShoreY + dy * 0.88;
                    reflUV.y = (mirroredY - _ReflRect.y) / max(0.001, _ReflRect.w);

                    if (reflUV.x > 0.0 && reflUV.x < 1.0 && reflUV.y > 0.0 && reflUV.y < 1.0)
                    {
                        half4 refl = SAMPLE_TEXTURE2D(_ReflectionTex, sampler_ReflectionTex, reflUV);
                        float fade = pow(saturate(1.0 - dy / 4.6), 1.15) * _ReflectionStrength * refl.a;
                        half3 tintedRefl = refl.rgb * half3(0.80, 0.90, 1.08);
                        baseCol = lerp(baseCol, tintedRefl, fade);
                    }
                }

                // Crisp animated curved white shoreline foam hugging EVERY stepped bay, headland, pier & cove wall!
                float foamWave = sin(w.x * 2.5 + w.y * 2.1 + t * 1.1) * 0.04;
                if (shoreDistUnits < 0.13 + foamWave && shoreDistUnits > 0.001)
                {
                    baseCol = _FoamColor.rgb;
                }
                else if (shoreDistUnits < 0.24 + foamWave && shoreDistUnits > 0.001)
                {
                    baseCol = lerp(baseCol, _CausticColor.rgb, 0.65);
                }

                // Subtle pixel-art horizontal water sparkles
                float2 cell = floor(float2(px.x / 6.0, px.y / 3.0));
                float r = hash21(cell);
                float glint = sin(t * 2.2 + r * 42.0);
                if (r > 0.978 && glint > 0.84 && fmod(abs(px.y), 3.0) < 1.0)
                {
                    baseCol = lerp(baseCol, _FoamColor.rgb, 0.85);
                }

                SurfaceData2D surfaceData;
                InputData2D inputData;
                InitializeSurfaceData(baseCol * input.color.rgb, mask.a * input.color.a, half4(1,1,1,1), half3(0,0,1), surfaceData);
                InitializeInputData(input.uv, input.lightingUV, inputData);
                return CombinedShapeLightShared(surfaceData, inputData);
            }
            ENDHLSL
        }
    }
}
